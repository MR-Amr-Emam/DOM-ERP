using System.Net;
using System.Net.Http.Json;
using DomCoreERP.Core.DTOS.Customers;
using DomCoreERP.Core.DTOS.Inventory;
using DomCoreERP.Core.DTOS.Invoices;
using DomCoreERP.Core.DTOS.Payments;
using DomCoreERP.Core.DTOS.Products;
using DomCoreERP.Core.Enums;
using DomCoreERP.Core.Pagination;
using DomCoreERP.Tests.Fixture;
using DomCoreERP.Tests.Helpers;
using FluentAssertions;

namespace DomCoreERP.Tests.BusinessLogic;

[Collection("TestApi")]
public class ConcurrencyRetryTests
{
    private readonly TestWebApplicationFactory _factory;

    public ConcurrencyRetryTests(TestWebApplicationFactory factory) => _factory = factory;

    private async Task<(HttpClient client, ProductListItemDto product, CustomerListItemDto customer)> SetupCatalogAsync()
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(client, TestConstants.EmployeeAEmail, TestConstants.DemoPassword);
        client.WithToken(token);

        var products = await client.GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products?pageSize=100", TestAuth.JsonOptions);
        var customers = await client.GetFromJsonAsync<PagedResult<CustomerListItemDto>>(
            "/api/customers?pageSize=100", TestAuth.JsonOptions);

        return (client, products!.Items[0], customers!.Items[0]);
    }

    private async Task<InvoiceDetailDto> CreateAndIssueInvoiceAsync(
        HttpClient client, Guid customerId, Guid productId, decimal quantity)
    {
        var draftRes = await client.PostAsJsonAsync("/api/invoices", new
        {
            customerId,
            items = new[] { new { productId, quantity } },
            discount = 0m,
            tax = 0m,
        });
        draftRes.EnsureSuccessStatusCode();
        var draft = await draftRes.Content.ReadFromJsonAsync<InvoiceDetailDto>(TestAuth.JsonOptions);

        var issueRes = await client.PostAsync($"/api/invoices/{draft!.Id}/issue", null);
        issueRes.EnsureSuccessStatusCode();
        return (await issueRes.Content.ReadFromJsonAsync<InvoiceDetailDto>(TestAuth.JsonOptions))!;
    }

    [Fact]
    public async Task ConcurrentFullPayments_OnSameInvoice_OnlyOneSucceedsAndSecondGetsBadRequest()
    {
        // Exercises RetryService + DbUpdateConcurrencyException (Invoice.RowVersion) in PaymentService.RecordAsync:
        // Request 1 commits full payment; Request 2 hits a RowVersion conflict, retries, re-reads RemainingAmount = 0,
        // and is rejected with 400 BadRequest instead of double-paying or returning 500.
        var (client, product, customer) = await SetupCatalogAsync();
        var invoice = await CreateAndIssueInvoiceAsync(client, customer.Id, product.Id, quantity: 1m);

        var paymentPayload = new
        {
            invoiceId = invoice.Id,
            amount = invoice.Total,
            paymentMethod = "Cash",
        };

        var req1 = client.PostAsJsonAsync("/api/payments", paymentPayload);
        var req2 = client.PostAsJsonAsync("/api/payments", paymentPayload);
        var responses = await Task.WhenAll(req1, req2);

        responses.Count(r => r.StatusCode == HttpStatusCode.Created).Should().Be(1);
        responses.Count(r => r.StatusCode == HttpStatusCode.BadRequest).Should().Be(1);

        var updatedInvoice = await client.GetFromJsonAsync<InvoiceDetailDto>(
            $"/api/invoices/{invoice.Id}", TestAuth.JsonOptions);
        updatedInvoice!.Status.Should().Be(InvoiceStatus.Paid);
        updatedInvoice.PaidAmount.Should().Be(invoice.Total);
        updatedInvoice.RemainingAmount.Should().Be(0m);
    }

    [Fact]
    public async Task ConcurrentInvoiceIssues_ExceedingStock_PreservesExactStockAndRejectsOverflow()
    {
        // Exercises RetryService + Product.RowVersion in InvoiceService.IssueAsync:
        // Creates a product with a known stock (5) via manual adjustment, creates two drafts of qty 3 each,
        // and issues both concurrently. Only one can succeed (5 - 3 = 2 left); the second must fail with 400.
        var adminClient = _factory.CreateClient();
        var adminToken = await TestAuth.LoginAsync(adminClient, TestConstants.AdminAEmail, TestConstants.DemoPassword);
        adminClient.WithToken(adminToken);

        var createProdRes = await adminClient.PostAsJsonAsync("/api/products", new
        {
            name = $"Concurrency Item {Guid.NewGuid():N}",
            sku = $"CONC-{Guid.NewGuid():N}",
            sellingPrice = 25m,
            minimumStock = 1m,
        });
        createProdRes.EnsureSuccessStatusCode();
        var createdProd = await createProdRes.Content.ReadFromJsonAsync<ProductDetailDto>(TestAuth.JsonOptions);

        var adjRes = await adminClient.PostAsJsonAsync("/api/inventory/adjustments", new
        {
            productId = createdProd!.Id,
            quantity = 5m,
            notes = "Seed stock for concurrent issue test",
        });
        adjRes.EnsureSuccessStatusCode();

        var empClient = _factory.CreateClient();
        var empToken = await TestAuth.LoginAsync(empClient, TestConstants.EmployeeAEmail, TestConstants.DemoPassword);
        empClient.WithToken(empToken);

        var customers = await empClient.GetFromJsonAsync<PagedResult<CustomerListItemDto>>(
            "/api/customers?pageSize=100", TestAuth.JsonOptions);
        var customerId = customers!.Items[0].Id;

        async Task<Guid> CreateDraftIdAsync()
        {
            var res = await empClient.PostAsJsonAsync("/api/invoices", new
            {
                customerId,
                items = new[] { new { productId = createdProd.Id, quantity = 3m } },
                discount = 0m,
                tax = 0m,
            });
            res.EnsureSuccessStatusCode();
            var dto = await res.Content.ReadFromJsonAsync<InvoiceDetailDto>(TestAuth.JsonOptions);
            return dto!.Id;
        }

        var draft1Id = await CreateDraftIdAsync();
        var draft2Id = await CreateDraftIdAsync();

        var issueResponses = await Task.WhenAll(
            empClient.PostAsync($"/api/invoices/{draft1Id}/issue", null),
            empClient.PostAsync($"/api/invoices/{draft2Id}/issue", null));

        issueResponses.Count(r => r.IsSuccessStatusCode).Should().Be(1);
        issueResponses.Count(r => r.StatusCode == HttpStatusCode.BadRequest).Should().Be(1);

        var stock = await empClient.GetFromJsonAsync<StockDto>(
            $"/api/inventory/stock/{createdProd.Id}", TestAuth.JsonOptions);
        stock!.CurrentStock.Should().Be(2m,
            "only one 3-unit invoice should deduct from the initial 5 units");
    }

    [Fact]
    public async Task ConcurrentDraftCreations_AssignDistinctInvoiceNumbersViaRetry()
    {
        // Exercises RetryService on unique constraint / invoice number generation contention
        // when multiple draft invoices are created concurrently for the same company.
        var (client, product, customer) = await SetupCatalogAsync();

        var tasks = Enumerable.Range(0, 4).Select(_ => client.PostAsJsonAsync("/api/invoices", new
        {
            customerId = customer.Id,
            items = new[] { new { productId = product.Id, quantity = 1m } },
            discount = 0m,
            tax = 0m,
        }));

        var responses = await Task.WhenAll(tasks);
        responses.Should().OnlyContain(r => r.StatusCode == HttpStatusCode.Created);

        var createdInvoices = new List<InvoiceDetailDto>();
        foreach (var res in responses)
        {
            var dto = await res.Content.ReadFromJsonAsync<InvoiceDetailDto>(TestAuth.JsonOptions);
            createdInvoices.Add(dto!);
        }

        createdInvoices.Select(i => i.InvoiceNumber).Should().OnlyHaveUniqueItems(
            "concurrent invoice number generation must never produce duplicate invoice numbers");
    }
}
