using System.Net;
using System.Net.Http.Json;
using DomCoreERP.Core.DTOS.Accounts;
using DomCoreERP.Core.DTOS.ActivityLogs;
using DomCoreERP.Core.DTOS.Customers;
using DomCoreERP.Core.DTOS.Invoices;
using DomCoreERP.Core.DTOS.Payments;
using DomCoreERP.Core.DTOS.Products;
using DomCoreERP.Core.Pagination;
using DomCoreERP.Tests.Fixture;
using DomCoreERP.Tests.Helpers;
using FluentAssertions;

namespace DomCoreERP.Tests.MultiTenancy;

[Collection("TestApi")]
public class WorkspaceActorAndAuthTests
{
    private readonly TestWebApplicationFactory _factory;

    public WorkspaceActorAndAuthTests(TestWebApplicationFactory factory) => _factory = factory;

    private async Task<HttpClient> SuperAdminClientAsync()
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(
            client, TestConstants.SuperAdminEmail, TestConstants.SuperAdminPassword);
        return client.WithToken(token);
    }

    // Verifies SuperAdmin inside CompanyA workspace can record/read a payment and view company dashboard
    // without User query filters (CompanyId == null) dropping rows or failing joins.
    [Fact]
    public async Task SuperAdmin_InsideWorkspace_PreservesActorAcrossPaymentAndCompanyDashboard()
    {
        var client = await SuperAdminClientAsync();
        client.WithCompany(TestConstants.CompanyA);

        var customers = await client.GetFromJsonAsync<PagedResult<CustomerListItemDto>>(
            "/api/customers", TestAuth.JsonOptions);
        var products = await client.GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products", TestAuth.JsonOptions);

        var draftRes = await client.PostAsJsonAsync("/api/invoices", new
        {
            customerId = customers!.Items[0].Id,
            items = new[] { new { productId = products!.Items[0].Id, quantity = 1m } },
            discount = 0m,
            tax = 0m,
        });
        draftRes.EnsureSuccessStatusCode();
        var draft = await draftRes.Content.ReadFromJsonAsync<InvoiceDetailDto>(TestAuth.JsonOptions);

        (await client.PostAsync($"/api/invoices/{draft!.Id}/issue", null)).EnsureSuccessStatusCode();

        var paymentRes = await client.PostAsJsonAsync("/api/payments", new
        {
            invoiceId = draft.Id,
            amount = draft.Total,
            paymentMethod = "Cash",
        });
        paymentRes.EnsureSuccessStatusCode();
        var payment = await paymentRes.Content.ReadFromJsonAsync<PaymentDto>(TestAuth.JsonOptions);

        // GetById on Payment loads ReceivedByUser; must resolve SuperAdmin name
        var fetchedPayment = await client.GetFromJsonAsync<PaymentDto>(
            $"/api/payments/{payment!.Id}", TestAuth.JsonOptions);
        fetchedPayment!.ReceivedByName.Should().Be("Omar Abdo");

        // Company dashboard loads RecentActivity joining ActorUser; must not drop SuperAdmin log
        var dashboardRes = await client.GetAsync("/api/dashboard/company");
        dashboardRes.EnsureSuccessStatusCode();
    }

    // Verifies SuperAdmin with X-Company-Id header can still call /api/auth/me
    [Fact]
    public async Task SuperAdmin_WithWorkspaceHeader_CanCallAuthMe()
    {
        var client = await SuperAdminClientAsync();
        client.WithCompany(TestConstants.CompanyA);

        var profile = await client.GetFromJsonAsync<UserProfileDto>("/api/auth/me", TestAuth.JsonOptions);
        profile!.Email.Should().Be(TestConstants.SuperAdminEmail);
        profile.CompanyId.Should().BeNull();
    }

    // Verifies logout with a valid Bearer token records CompanyA on the Logout activity log
    [Fact]
    public async Task AdminA_Logout_LogsActivityUnderCompanyA()
    {
        var client = _factory.CreateClient();
        var loginRes = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = TestConstants.AdminAEmail,
            password = TestConstants.DemoPassword,
        });
        loginRes.EnsureSuccessStatusCode();
        var auth = await loginRes.Content.ReadFromJsonAsync<AuthResponseDto>(TestAuth.JsonOptions);

        client.WithToken(auth!.AccessToken);
        var logoutRes = await client.PostAsJsonAsync("/api/auth/logout", new
        {
            refreshToken = auth.RefreshToken,
        });
        logoutRes.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var adminClient = _factory.CreateClient();
        var adminToken = await TestAuth.LoginAsync(
            adminClient, TestConstants.AdminAEmail, TestConstants.DemoPassword);
        adminClient.WithToken(adminToken);

        var logs = await adminClient.GetFromJsonAsync<PagedResult<ActivityLogDto>>(
            "/api/activity-logs?action=Logout&entityType=Auth", TestAuth.JsonOptions);
        logs!.Items.Should().Contain(l => l.CompanyId == TestConstants.CompanyA);
    }

    // Verifies AdminA cannot create a user with an email already belonging to CompanyB
    [Fact]
    public async Task AdminA_CannotCreateUserWithCompanyBEmail_ReturnsConflict()
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(
            client, TestConstants.AdminAEmail, TestConstants.DemoPassword);
        client.WithToken(token);

        var res = await client.PostAsJsonAsync("/api/users", new
        {
            fullName = "Duplicate User",
            email = TestConstants.AdminBEmail,
            password = "Test!1234",
            role = "Employee",
        });

        res.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }
    [Fact]
public async Task AdminA_CannotProbeSAExistenceVia404orForbiddenDifference()
{
    var client = _factory.CreateClient();
    var token = await TestAuth.LoginAsync(client, TestConstants.AdminAEmail, TestConstants.DemoPassword);
    client.WithToken(token);

    var saId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    var fakeId = Guid.NewGuid();

    var saResponse = await client.PutAsJsonAsync($"/api/users/{saId}",
        new { fullName = "x", phoneNumber = "0" });
    var fakeResponse = await client.PutAsJsonAsync($"/api/users/{fakeId}",
        new { fullName = "x", phoneNumber = "0" });

    // Both must be the SAME status code — otherwise attacker learns which GUIDs exist
    saResponse.StatusCode.Should().Be(fakeResponse.StatusCode,
        "response code must not reveal whether a user exists");
    saResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
}

[Fact]
public async Task Login_CreatesActivityLogWithCorrectRole()
{
    var client = _factory.CreateClient();
    await TestAuth.LoginAsync(client, TestConstants.AdminAEmail, TestConstants.DemoPassword);

    var saClient = _factory.CreateClient();
    var saToken = await TestAuth.LoginAsync(saClient, TestConstants.SuperAdminEmail, TestConstants.SuperAdminPassword);
    saClient.WithToken(saToken);

    var logs = await saClient.GetFromJsonAsync<PagedResult<ActivityLogDto>>(
        "/api/activity-logs?entityType=Auth&action=Login&pageSize=5",
        TestAuth.JsonOptions);

    logs!.Items.Should().NotBeEmpty("login must be logged per spec");
    logs.Items.Should().Contain(l => l.ActorRole == "COMPANYADMIN" || l.ActorRole == "CompanyAdmin",
        "login must record the actor's real role, not 'System'");
}
}
