using System.Net;
using System.Net.Http.Json;
using DomCoreERP.Core.DTOS.Customers;
using DomCoreERP.Core.DTOS.Inventory;
using DomCoreERP.Core.DTOS.Invoices;
using DomCoreERP.Core.DTOS.Products;
using DomCoreERP.Core.Pagination;
using DomCoreERP.Tests.Fixture;
using DomCoreERP.Tests.Helpers;
using FluentAssertions;

namespace DomCoreERP.Tests.BusinessLogic;

[Collection("TestApi")]
public class InvoiceTests
{
    private readonly TestWebApplicationFactory _factory;
    public InvoiceTests(TestWebApplicationFactory factory) => _factory = factory;

    private async Task<(HttpClient client, ProductListItemDto product, CustomerListItemDto customer)> SetupAsync()
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(client, TestConstants.EmployeeAEmail, TestConstants.DemoPassword);
        client.WithToken(token);

        var products = await client.GetFromJsonAsync<PagedResult<ProductListItemDto>>("/api/products", TestAuth.JsonOptions);
        var customers = await client.GetFromJsonAsync<PagedResult<CustomerListItemDto>>("/api/customers", TestAuth.JsonOptions);

        return (client, products!.Items[0], customers!.Items[0]);
    }

    [Fact]
    public async Task CreateDraft_CalculatesTotalsCorrectly()
    {
        var (client, product, customer) = await SetupAsync();

        var response = await client.PostAsJsonAsync("/api/invoices", new
        {
            customerId = customer.Id,
            items = new[] { new { productId = product.Id, quantity = 2m } },
            discount = 50m,
            tax = 25m,
        });
        response.EnsureSuccessStatusCode();

        var invoice = await response.Content.ReadFromJsonAsync<InvoiceDetailDto>(TestAuth.JsonOptions);
        var expectedSubtotal = product.SellingPrice * 2;
        invoice!.Subtotal.Should().Be(expectedSubtotal);
        invoice.Total.Should().Be(expectedSubtotal - 50m + 25m);
        invoice.PaidAmount.Should().Be(0m);
        invoice.RemainingAmount.Should().Be(invoice.Total);
        invoice.Status.Should().Be(DomCoreERP.Core.Enums.InvoiceStatus.Draft);
    }

    [Fact]
    public async Task CreateDraft_DoesNotDeductStock()
    {
        var (client, product, customer) = await SetupAsync();

        var stockBefore = await client.GetFromJsonAsync<StockDto>($"/api/inventory/stock/{product.Id}", TestAuth.JsonOptions);

        await client.PostAsJsonAsync("/api/invoices", new
        {
            customerId = customer.Id,
            items = new[] { new { productId = product.Id, quantity = 1m } },
            discount = 0m, tax = 0m,
        });

        var stockAfter = await client.GetFromJsonAsync<StockDto>($"/api/inventory/stock/{product.Id}", TestAuth.JsonOptions);
        stockAfter!.CurrentStock.Should().Be(stockBefore!.CurrentStock);
    }

    [Fact]
    public async Task IssueInvoice_DeductsStock()
    {
        var (client, product, customer) = await SetupAsync();
        var stockBefore = await client.GetFromJsonAsync<StockDto>($"/api/inventory/stock/{product.Id}", TestAuth.JsonOptions);

        var draft = await client.PostAsJsonAsync("/api/invoices", new
        {
            customerId = customer.Id,
            items = new[] { new { productId = product.Id, quantity = 2m } },
            discount = 0m, tax = 0m,
        });
        var created = await draft.Content.ReadFromJsonAsync<InvoiceDetailDto>(TestAuth.JsonOptions);

        await client.PostAsync($"/api/invoices/{created!.Id}/issue", null);

        var stockAfter = await client.GetFromJsonAsync<StockDto>($"/api/inventory/stock/{product.Id}", TestAuth.JsonOptions);
        stockAfter!.CurrentStock.Should().Be(stockBefore!.CurrentStock - 2m);
    }

    [Fact]
    public async Task CreateDraft_RejectsQuantityOverStock()
    {
        var (client, product, customer) = await SetupAsync();

        var response = await client.PostAsJsonAsync("/api/invoices", new
        {
            customerId = customer.Id,
            items = new[] { new { productId = product.Id, quantity = 99999m } },
            discount = 0m, tax = 0m,
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CancelIssuedInvoice_RestoresStock()
    {
        var (client, product, customer) = await SetupAsync();
        var stockBefore = (await client.GetFromJsonAsync<StockDto>(
            $"/api/inventory/stock/{product.Id}", TestAuth.JsonOptions))!.CurrentStock;

        var draft = await client.PostAsJsonAsync("/api/invoices", new
        {
            customerId = customer.Id,
            items = new[] { new { productId = product.Id, quantity = 2m } },
            discount = 0m, tax = 0m,
        });
        var created = await draft.Content.ReadFromJsonAsync<InvoiceDetailDto>(TestAuth.JsonOptions);

        (await client.PostAsync($"/api/invoices/{created!.Id}/issue", null)).EnsureSuccessStatusCode();

        var adminClient = _factory.CreateClient();
        var adminToken = await TestAuth.LoginAsync(adminClient, TestConstants.AdminAEmail, TestConstants.DemoPassword);
        adminClient.WithToken(adminToken);
        (await adminClient.PostAsync($"/api/invoices/{created.Id}/cancel", null)).EnsureSuccessStatusCode();

        var stockAfter = await client.GetFromJsonAsync<StockDto>($"/api/inventory/stock/{product.Id}", TestAuth.JsonOptions);
        stockAfter!.CurrentStock.Should().Be(stockBefore);
    }
}
