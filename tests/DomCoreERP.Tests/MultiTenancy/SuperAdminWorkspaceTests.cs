using System.Net.Http.Json;
using DomCoreERP.Core.DTOS.ActivityLogs;
using DomCoreERP.Core.DTOS.Products;
using DomCoreERP.Core.Pagination;
using DomCoreERP.Tests.Fixture;
using DomCoreERP.Tests.Helpers;
using FluentAssertions;

namespace DomCoreERP.Tests.MultiTenancy;

[Collection("TestApi")]
public class SuperAdminWorkspaceTests
{
    private readonly TestWebApplicationFactory _factory;
    public SuperAdminWorkspaceTests(TestWebApplicationFactory factory) => _factory = factory;

    private async Task<HttpClient> SuperAdminClientAsync()
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(
            client, TestConstants.SuperAdminEmail, TestConstants.SuperAdminPassword);
        return client.WithToken(token);
    }

    [Fact]
    public async Task SuperAdmin_NoHeader_SeesAllProducts()
    {
        var client = await SuperAdminClientAsync();
        var paged = await client.GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products?pageSize=100", TestAuth.JsonOptions);

        paged!.Items.Select(p => p.Name).Should().Contain(
            new[] { "iPhone 15", "AirPods Pro", "iPad Air", "Samsung S24", "Galaxy Buds" });
    }

    [Fact]
    public async Task SuperAdmin_HeaderCompanyA_SeesOnlyCompanyA()
    {
        var client = await SuperAdminClientAsync();
        client.WithCompany(TestConstants.CompanyA);

        var paged = await client.GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products?pageSize=100", TestAuth.JsonOptions);

        var names = paged!.Items.Select(p => p.Name).ToList();
        names.Should().Contain(new[] { "iPhone 15", "AirPods Pro", "iPad Air" });
        names.Should().NotContain(new[] { "Samsung S24", "Galaxy Buds" });
    }

    [Fact]
    public async Task SuperAdmin_HeaderCompanyB_SeesOnlyCompanyB()
    {
        var client = await SuperAdminClientAsync();
        client.WithCompany(TestConstants.CompanyB);

        var paged = await client.GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products?pageSize=100", TestAuth.JsonOptions);

        var names = paged!.Items.Select(p => p.Name).ToList();
        names.Should().Contain(new[] { "Samsung S24", "Galaxy Buds" });
        names.Should().NotContain(new[] { "iPhone 15", "AirPods Pro", "iPad Air" });
    }

    [Fact]
    public async Task SuperAdmin_InsideWorkspace_PreservesRealActorInActivityLog()
    {
        var client = await SuperAdminClientAsync();
        client.WithCompany(TestConstants.CompanyA);

        var uniqueName = $"Workspace Test Product {Guid.NewGuid():N}";
        var response = await client.PostAsJsonAsync("/api/products", new
        {
            name = uniqueName,
            sku = $"WS-{Guid.NewGuid():N}",
            sellingPrice = 10m,
            minimumStock = 1m,
        });
        response.EnsureSuccessStatusCode();

        var created = await response.Content.ReadFromJsonAsync<ProductDetailDto>(TestAuth.JsonOptions);

        // Query by EntityId directly — bypasses pagination AND filters to exactly the target
        var logs = await client.GetFromJsonAsync<PagedResult<ActivityLogDto>>(
            $"/api/activity-logs?entityId={created!.Id}",
            TestAuth.JsonOptions);

        var entry = logs!.Items.FirstOrDefault();

        entry.Should().NotBeNull(
            $"created.Id={created.Id}, created.CompanyId={created.CompanyId}, " +
            $"TotalCount={logs.TotalCount}, returned={logs.Items.Count}. " +
            $"If TotalCount=0, the log was never written; if TotalCount>0 but returned=0, " +
            $"the tenant filter is blocking it.");

        entry!.ActorRole.Should().Be("SUPERADMIN",
            "activity log must record the real actor's role, never the workspace's admin role");
        entry.ActorName.Should().Be("Omar Abdo");
        entry.CompanyId.Should().Be(TestConstants.CompanyA,
            "the log entry's company is the affected tenant");
    }

    [Fact]
    public async Task CompanyAdmin_CannotSeeSystemWideLogs()
    {
        var sa = await SuperAdminClientAsync();
        await sa.PostAsJsonAsync("/api/companies", new
        {
            name = $"SystemLogTest-{Guid.NewGuid():N}",
        });

        var adminClient = _factory.CreateClient();
        var adminToken = await TestAuth.LoginAsync(
            adminClient, TestConstants.AdminAEmail, TestConstants.DemoPassword);
        adminClient.WithToken(adminToken);

        var logs = await adminClient.GetFromJsonAsync<PagedResult<ActivityLogDto>>(
            "/api/activity-logs?entityType=Company", TestAuth.JsonOptions);

        logs!.Items.Should().NotContain(l => l.CompanyId == null,
            "system-wide logs (CompanyId = null) are SuperAdmin-only");
    }
}