using System.Net;
using System.Net.Http.Json;
using DomCoreERP.Core.DTOS.Users;
using DomCoreERP.Core.Pagination;
using DomCoreERP.Tests.Fixture;
using DomCoreERP.Tests.Helpers;
using FluentAssertions;

namespace DomCoreERP.Tests.MultiTenancy;

[Collection("TestApi")]
public class UsersIsolationTests
{
    private readonly TestWebApplicationFactory _factory;
    public UsersIsolationTests(TestWebApplicationFactory factory) => _factory = factory;

    [Fact]
    public async Task AdminA_ListsUsers_SeesOnlyCompanyA()
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(client, TestConstants.AdminAEmail, TestConstants.DemoPassword);
        client.WithToken(token);

        var paged = await client.GetFromJsonAsync<PagedResult<UserListItemDto>>("/api/users", TestAuth.JsonOptions);

        paged!.TotalCount.Should().Be(6);
        paged.Items.Should().AllSatisfy(u => u.Email.Should().EndWith("@companya.com"));
    }

    [Fact]
    public async Task AdminA_CannotReadAdminB_ReturnsNotFound()
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(client, TestConstants.AdminAEmail, TestConstants.DemoPassword);
        client.WithToken(token);

        var adminBId = Guid.Parse("b1111111-1111-1111-1111-111111111111");
        var response = await client.GetAsync($"/api/users/{adminBId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AdminA_CannotCreateEmployeeInCompanyB()
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(client, TestConstants.AdminAEmail, TestConstants.DemoPassword);
        client.WithToken(token);

        var email = $"sneaky-{Guid.NewGuid():N}@companyb.com";
        var response = await client.PostAsJsonAsync("/api/users", new
        {
            fullName = "Sneaky Employee",
            email,
            password = "Test!1234",
            role = "Employee",
            companyId = TestConstants.CompanyB,
        });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Employee_CannotListUsers_ReturnsForbidden()
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(client, TestConstants.EmployeeAEmail, TestConstants.DemoPassword);
        client.WithToken(token);

        var response = await client.GetAsync("/api/users");
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
