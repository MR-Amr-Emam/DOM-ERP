using System.Net;
using System.Net.Http.Json;
using DomCoreERP.Core.DTOS.Customers;
using DomCoreERP.Core.DTOS.Invoices;
using DomCoreERP.Core.DTOS.Products;
using DomCoreERP.Core.Pagination;
using DomCoreERP.Tests.Fixture;
using DomCoreERP.Tests.Helpers;
using FluentAssertions;

namespace DomCoreERP.Tests.MultiTenancy;

[Collection("TestApi")]
public class InvoicesAndPaymentsIsolationTests
{
    private readonly TestWebApplicationFactory _factory;
    public InvoicesAndPaymentsIsolationTests(TestWebApplicationFactory factory) => _factory = factory;

    private async Task<(HttpClient client, Guid invoiceId)> CreateAndIssueInvoiceForAAsync()
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(client, TestConstants.EmployeeAEmail, TestConstants.DemoPassword);
        client.WithToken(token);

        var customers = await client.GetFromJsonAsync<PagedResult<CustomerListItemDto>>("/api/customers", TestAuth.JsonOptions);
        var products = await client.GetFromJsonAsync<PagedResult<ProductListItemDto>>("/api/products", TestAuth.JsonOptions);

        var invoice = await client.PostAsJsonAsync("/api/invoices", new
        {
            customerId = customers!.Items[0].Id,
            items = new[] { new { productId = products!.Items[0].Id, quantity = 1m } },
            discount = 0m,
            tax = 0m,
        });
        invoice.EnsureSuccessStatusCode();
        var created = await invoice.Content.ReadFromJsonAsync<InvoiceDetailDto>(TestAuth.JsonOptions);

        await client.PostAsync($"/api/invoices/{created!.Id}/issue", null);

        return (client, created.Id);
    }

    [Fact]
    public async Task AdminB_ListsInvoices_DoesNotSeeCompanyAInvoices()
    {
        var (_, companyAInvoiceId) = await CreateAndIssueInvoiceForAAsync();

        var clientB = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(clientB, TestConstants.AdminBEmail, TestConstants.DemoPassword);
        clientB.WithToken(token);

        var invoices = await clientB.GetFromJsonAsync<PagedResult<InvoiceListItemDto>>("/api/invoices", TestAuth.JsonOptions);
        invoices!.Items.Should().NotContain(i => i.Id == companyAInvoiceId);
    }

    [Fact]
    public async Task AdminB_CannotReadCompanyAInvoiceById_ReturnsNotFound()
    {
        var (_, companyAInvoiceId) = await CreateAndIssueInvoiceForAAsync();

        var clientB = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(clientB, TestConstants.AdminBEmail, TestConstants.DemoPassword);
        clientB.WithToken(token);

        var response = await clientB.GetAsync($"/api/invoices/{companyAInvoiceId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AdminB_CannotPayCompanyAInvoice_ReturnsNotFound()
    {
        var (_, companyAInvoiceId) = await CreateAndIssueInvoiceForAAsync();

        var clientB = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(clientB, TestConstants.AdminBEmail, TestConstants.DemoPassword);
        clientB.WithToken(token);

        var response = await clientB.PostAsJsonAsync("/api/payments", new
        {
            invoiceId = companyAInvoiceId,
            amount = 100m,
            paymentMethod = "Cash",
        });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AdminA_CannotUseCompanyBCustomerInInvoice()
    {
        var clientB = _factory.CreateClient();
        var tokenB = await TestAuth.LoginAsync(clientB, TestConstants.AdminBEmail, TestConstants.DemoPassword);
        clientB.WithToken(tokenB);
        var customersB = await clientB.GetFromJsonAsync<PagedResult<CustomerListItemDto>>("/api/customers", TestAuth.JsonOptions);
        var companyBCustomerId = customersB!.Items[0].Id;

        var clientA = _factory.CreateClient();
        var tokenA = await TestAuth.LoginAsync(clientA, TestConstants.EmployeeAEmail, TestConstants.DemoPassword);
        clientA.WithToken(tokenA);
        var productsA = await clientA.GetFromJsonAsync<PagedResult<ProductListItemDto>>("/api/products", TestAuth.JsonOptions);

        var response = await clientA.PostAsJsonAsync("/api/invoices", new
        {
            customerId = companyBCustomerId,
            items = new[] { new { productId = productsA!.Items[0].Id, quantity = 1m } },
            discount = 0m, tax = 0m,
        });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AdminA_CannotUseCompanyBProductInInvoice()
    {
        var clientB = _factory.CreateClient();
        var tokenB = await TestAuth.LoginAsync(clientB, TestConstants.AdminBEmail, TestConstants.DemoPassword);
        clientB.WithToken(tokenB);
        var productsB = await clientB.GetFromJsonAsync<PagedResult<ProductListItemDto>>("/api/products", TestAuth.JsonOptions);
        var companyBProductId = productsB!.Items[0].Id;

        var clientA = _factory.CreateClient();
        var tokenA = await TestAuth.LoginAsync(clientA, TestConstants.EmployeeAEmail, TestConstants.DemoPassword);
        clientA.WithToken(tokenA);
        var customersA = await clientA.GetFromJsonAsync<PagedResult<CustomerListItemDto>>("/api/customers", TestAuth.JsonOptions);

        var response = await clientA.PostAsJsonAsync("/api/invoices", new
        {
            customerId = customersA!.Items[0].Id,
            items = new[] { new { productId = companyBProductId, quantity = 1m } },
            discount = 0m, tax = 0m,
        });

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
