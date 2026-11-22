using System.Net;
using System.Net.Http.Json;
using DomCoreERP.Core.DTOS.Products;
using DomCoreERP.Core.Pagination;
using DomCoreERP.Tests.Fixture;
using DomCoreERP.Tests.Helpers;
using FluentAssertions;

namespace DomCoreERP.Tests.MultiTenancy;

[Collection("TestApi")]
public class ProductsIsolationTests
{
    private readonly TestWebApplicationFactory _factory;

    public ProductsIsolationTests(TestWebApplicationFactory factory) => _factory = factory;

    private static readonly string[] CompanyASeededProducts = { "iPhone 15", "AirPods Pro", "iPad Air" };
    private static readonly string[] CompanyBSeededProducts = { "Samsung S24", "Galaxy Buds" };

    [Fact]
    public async Task AdminA_ListsProducts_SeesOnlyCompanyA()
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(client, TestConstants.AdminAEmail, TestConstants.DemoPassword);
        client.WithToken(token);

        var paged = await client.GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products?pageSize=100", TestAuth.JsonOptions);

        var names = paged!.Items.Select(p => p.Name).ToList();
        names.Should().Contain(CompanyASeededProducts);
        names.Should().NotContain(CompanyBSeededProducts);
    }

    [Fact]
    public async Task AdminB_ListsProducts_SeesOnlyCompanyB()
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(client, TestConstants.AdminBEmail, TestConstants.DemoPassword);
        client.WithToken(token);

        var paged = await client.GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products?pageSize=100", TestAuth.JsonOptions);

        var names = paged!.Items.Select(p => p.Name).ToList();
        names.Should().Contain(CompanyBSeededProducts);
        names.Should().NotContain(CompanyASeededProducts);
    }

    [Fact]
    public async Task AdminA_CannotReadCompanyBProduct_ReturnsNotFound()
    {
        var clientB = _factory.CreateClient();
        var tokenB = await TestAuth.LoginAsync(clientB, TestConstants.AdminBEmail, TestConstants.DemoPassword);
        clientB.WithToken(tokenB);
        var companyBProducts = await clientB.GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products?pageSize=100", TestAuth.JsonOptions);
        var companyBProductId = companyBProducts!.Items[0].Id;

        var clientA = _factory.CreateClient();
        var tokenA = await TestAuth.LoginAsync(clientA, TestConstants.AdminAEmail, TestConstants.DemoPassword);
        clientA.WithToken(tokenA);

        var response = await clientA.GetAsync($"/api/products/{companyBProductId}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AdminA_CannotCreateProductInCompanyB_BySettingDtoCompanyId()
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(client, TestConstants.AdminAEmail, TestConstants.DemoPassword);
        client.WithToken(token);

        var response = await client.PostAsJsonAsync("/api/products", new
        {
            name = "Sneaky Product",
            sku = $"SNEAK-{Guid.NewGuid():N}",
            sellingPrice = 100m,
            minimumStock = 1m,
            companyId = TestConstants.CompanyB,
        });

        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var created = await response.Content.ReadFromJsonAsync<ProductDetailDto>(TestAuth.JsonOptions);
        created!.CompanyId.Should().Be(TestConstants.CompanyA,
            "DTO CompanyId must be ignored for non-SA callers");
    }

    [Fact]
    public async Task AdminA_CannotSpoofXCompanyIdHeader_ToSeeCompanyB()
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(client, TestConstants.AdminAEmail, TestConstants.DemoPassword);
        client.WithToken(token).WithCompany(TestConstants.CompanyB);

        var paged = await client.GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products?pageSize=100", TestAuth.JsonOptions);

        var names = paged!.Items.Select(p => p.Name).ToList();
        names.Should().Contain(CompanyASeededProducts, "X-Company-Id must be ignored for non-SA users");
        names.Should().NotContain(CompanyBSeededProducts);
    }

    [Fact]
    public async Task Employee_CannotCreateProduct_ReturnsForbidden()
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(client, TestConstants.EmployeeAEmail, TestConstants.DemoPassword);
        client.WithToken(token);

        var response = await client.PostAsJsonAsync("/api/products", new
        {
            name = "Employee Product",
            sku = $"EMP-{Guid.NewGuid():N}",
            sellingPrice = 10m,
            minimumStock = 0m,
        });

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}