using System.Net;
using System.Net.Http.Json;
using DomCoreERP.Core.DTOS.Customers;
using DomCoreERP.Core.DTOS.Invoices;
using DomCoreERP.Core.DTOS.Products;
using DomCoreERP.Core.Enums;
using DomCoreERP.Core.Pagination;
using DomCoreERP.Tests.Fixture;
using DomCoreERP.Tests.Helpers;
using FluentAssertions;

namespace DomCoreERP.Tests.BusinessLogic;

[Collection("TestApi")]
public class PaymentTests
{
    private readonly TestWebApplicationFactory _factory;
    public PaymentTests(TestWebApplicationFactory factory) => _factory = factory;

    private async Task<(HttpClient client, Guid invoiceId, decimal total)> SetupIssuedInvoiceAsync()
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(client, TestConstants.EmployeeAEmail, TestConstants.DemoPassword);
        client.WithToken(token);

        var products = await client.GetFromJsonAsync<PagedResult<ProductListItemDto>>("/api/products", TestAuth.JsonOptions);
        var customers = await client.GetFromJsonAsync<PagedResult<CustomerListItemDto>>("/api/customers", TestAuth.JsonOptions);

        var draft = await client.PostAsJsonAsync("/api/invoices", new
        {
            customerId = customers!.Items[0].Id,
            items = new[] { new { productId = products!.Items[0].Id, quantity = 1m } },
            discount = 0m, tax = 0m,
        });
        var created = await draft.Content.ReadFromJsonAsync<InvoiceDetailDto>(TestAuth.JsonOptions);
        await client.PostAsync($"/api/invoices/{created!.Id}/issue", null);

        return (client, created.Id, created.Total);
    }

    [Fact]
    public async Task PartialPayment_UpdatesBalancesAndStatus()
    {
        var (client, invoiceId, total) = await SetupIssuedInvoiceAsync();
        var partial = Math.Round(total / 2, 2);

        await client.PostAsJsonAsync("/api/payments", new
        {
            invoiceId, amount = partial, paymentMethod = "Cash",
        });

        var invoice = await client.GetFromJsonAsync<InvoiceDetailDto>($"/api/invoices/{invoiceId}", TestAuth.JsonOptions);
        invoice!.PaidAmount.Should().Be(partial);
        invoice.RemainingAmount.Should().Be(total - partial);
        invoice.Status.Should().Be(InvoiceStatus.PartiallyPaid);
    }

    [Fact]
    public async Task FullPayment_MarksInvoicePaid()
    {
        var (client, invoiceId, total) = await SetupIssuedInvoiceAsync();

        await client.PostAsJsonAsync("/api/payments", new
        {
            invoiceId, amount = total, paymentMethod = "Cash",
        });

        var invoice = await client.GetFromJsonAsync<InvoiceDetailDto>($"/api/invoices/{invoiceId}", TestAuth.JsonOptions);
        invoice!.PaidAmount.Should().Be(total);
        invoice.RemainingAmount.Should().Be(0m);
        invoice.Status.Should().Be(InvoiceStatus.Paid);
    }

    [Fact]
    public async Task Overpayment_RejectedWith400()
    {
        var (client, invoiceId, total) = await SetupIssuedInvoiceAsync();

        var response = await client.PostAsJsonAsync("/api/payments", new
        {
            invoiceId, amount = total + 1m, paymentMethod = "Cash",
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CannotPayDraftInvoice_Returns400()
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(client, TestConstants.EmployeeAEmail, TestConstants.DemoPassword);
        client.WithToken(token);

        var products = await client.GetFromJsonAsync<PagedResult<ProductListItemDto>>("/api/products", TestAuth.JsonOptions);
        var customers = await client.GetFromJsonAsync<PagedResult<CustomerListItemDto>>("/api/customers", TestAuth.JsonOptions);

        var draft = await client.PostAsJsonAsync("/api/invoices", new
        {
            customerId = customers!.Items[0].Id,
            items = new[] { new { productId = products!.Items[0].Id, quantity = 1m } },
            discount = 0m, tax = 0m,
        });
        var created = await draft.Content.ReadFromJsonAsync<InvoiceDetailDto>(TestAuth.JsonOptions);

        var response = await client.PostAsJsonAsync("/api/payments", new
        {
            invoiceId = created!.Id, amount = 100m, paymentMethod = "Cash",
        });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task CannotCancelInvoiceWithPayments()
    {
        var (client, invoiceId, total) = await SetupIssuedInvoiceAsync();

        await client.PostAsJsonAsync("/api/payments", new
        {
            invoiceId, amount = Math.Round(total / 2, 2), paymentMethod = "Cash",
        });

        var adminClient = _factory.CreateClient();
        var adminToken = await TestAuth.LoginAsync(adminClient, TestConstants.AdminAEmail, TestConstants.DemoPassword);
        adminClient.WithToken(adminToken);

        var response = await adminClient.PostAsync($"/api/invoices/{invoiceId}/cancel", null);
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
}
