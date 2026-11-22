using System.Net;
using System.Net.Http.Json;
using DomCoreERP.Core.DTOS.Customers;
using DomCoreERP.Core.Pagination;
using DomCoreERP.Tests.Fixture;
using DomCoreERP.Tests.Helpers;
using FluentAssertions;

namespace DomCoreERP.Tests.MultiTenancy;

[Collection("TestApi")]
public class CustomersIsolationTests
{
    private readonly TestWebApplicationFactory _factory;
    public CustomersIsolationTests(TestWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task AdminA_ListsCustomers_SeesOnlyOwnCompany()
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(client, TestConstants.AdminAEmail, TestConstants.DemoPassword);
        client.WithToken(token);

        var paged = await client.GetFromJsonAsync<PagedResult<CustomerListItemDto>>("/api/customers", TestAuth.JsonOptions);

        paged!.TotalCount.Should().Be(2);
        var mohameds = paged.Items.Where(c => c.Name == "Mohamed Ahmed").ToList();
        mohameds.Should().HaveCount(1);
        paged.Items.Should().NotContain(c => c.Name == "Khaled Ibrahim");
    }

    [Fact]
    public async Task AdminA_CannotReadCompanyBCustomer_ReturnsNotFound()
    {
        var clientB = _factory.CreateClient();
        var tokenB = await TestAuth.LoginAsync(clientB, TestConstants.AdminBEmail, TestConstants.DemoPassword);
        clientB.WithToken(tokenB);
        var customersB = await clientB.GetFromJsonAsync<PagedResult<CustomerListItemDto>>("/api/customers", TestAuth.JsonOptions);
        var companyBCustomerId = customersB!.Items[0].Id;

        var clientA = _factory.CreateClient();
        var tokenA = await TestAuth.LoginAsync(clientA, TestConstants.AdminAEmail, TestConstants.DemoPassword);
        clientA.WithToken(tokenA);

        var response = await clientA.GetAsync($"/api/customers/{companyBCustomerId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Employee_CannotCreateCustomer_ReturnsForbidden()
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(client, TestConstants.EmployeeAEmail, TestConstants.DemoPassword);
        client.WithToken(token);

        var response = await client.PostAsJsonAsync("/api/customers", new
        {
            name = "Employee-Added",
            phone = $"0100{Random.Shared.Next(10000000, 99999999)}",
        });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
