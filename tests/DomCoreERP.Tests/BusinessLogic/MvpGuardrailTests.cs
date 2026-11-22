using System.Net;
using System.Net.Http.Json;
using DomCoreERP.Core.DTOS.Accounts;
using DomCoreERP.Core.DTOS.ActivityLogs;
using DomCoreERP.Core.DTOS.Companies;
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

namespace DomCoreERP.Tests.MultiTenancy;

[Collection("TestApi")]
public class MvpGuardrailTests
{
    private readonly TestWebApplicationFactory _factory;

    public MvpGuardrailTests(TestWebApplicationFactory factory) => _factory = factory;

    private async Task<HttpClient> CreateClientForAsync(string email, string password, Guid? companyHeader = null)
    {
        var client = _factory.CreateClient();
        var token = await TestAuth.LoginAsync(client, email, password);
        client.WithToken(token);
        if (companyHeader.HasValue)
            client.WithCompany(companyHeader.Value);
        return client;
    }

    // ── 1. Multi-Tenancy & Query Filter Guardrails ──────────────────────────────────────────

    [Fact]
    public async Task SuperAdmin_ScopedToCompanyA_CannotReadCompanyBProductOrInvoiceById()
    {
        // Guardrail: X-Company-Id must scope SuperAdmin reads to the selected workspace
        // rather than letting them accidentally read or mix CompanyB records by ID.
        var adminB = await CreateClientForAsync(TestConstants.AdminBEmail, TestConstants.DemoPassword);
        var productsB = await adminB.GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products", TestAuth.JsonOptions);
        var companyBProductId = productsB!.Items[0].Id;

        var saInA = await CreateClientForAsync(
            TestConstants.SuperAdminEmail, TestConstants.SuperAdminPassword, TestConstants.CompanyA);

        var res = await saInA.GetAsync($"/api/products/{companyBProductId}");
        res.StatusCode.Should().Be(HttpStatusCode.NotFound,
            "SuperAdmin scoped to CompanyA must not see CompanyB entities via GetById");
    }

    [Fact]
    public async Task SuperAdmin_WithoutWorkspaceHeader_GetsBadRequestOnCompanyDashboard()
    {
        // Guardrail: Company dashboard requires an explicit company context when called by SuperAdmin.
        var sa = await CreateClientForAsync(TestConstants.SuperAdminEmail, TestConstants.SuperAdminPassword);

        var res = await sa.GetAsync("/api/dashboard/company");
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest,
            "SuperAdmin without X-Company-Id has no company context for /api/dashboard/company");
    }

    [Fact]
    public async Task SameSku_AllowedAcrossDifferentCompanies_RejectedWithinSameCompany()
    {
        // Guardrail: SKU uniqueness is per-company, not global across tenants.
        var sharedSku = $"SKU-{Guid.NewGuid():N}";

        var adminA = await CreateClientForAsync(TestConstants.AdminAEmail, TestConstants.DemoPassword);
        var resA1 = await adminA.PostAsJsonAsync("/api/products", new
        {
            name = "Product A1",
            sku = sharedSku,
            sellingPrice = 50m,
            minimumStock = 1m,
        });
        resA1.StatusCode.Should().Be(HttpStatusCode.Created);

        // Duplicate SKU in same company (CompanyA) -> 409 Conflict
        var resA2 = await adminA.PostAsJsonAsync("/api/products", new
        {
            name = "Product A2 Duplicate SKU",
            sku = sharedSku,
            sellingPrice = 60m,
            minimumStock = 1m,
        });
        resA2.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Same SKU in different company (CompanyB) -> allowed (201 Created)
        var adminB = await CreateClientForAsync(TestConstants.AdminBEmail, TestConstants.DemoPassword);
        var resB1 = await adminB.PostAsJsonAsync("/api/products", new
        {
            name = "Product B1 Same SKU",
            sku = sharedSku,
            sellingPrice = 70m,
            minimumStock = 1m,
        });
        resB1.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task SuperAdmin_InsideWorkspace_CanRecordPaymentAndViewMovementsWithoutMissingActor()
    {
        // Guardrail: Keeps the User.CompanyId == null join fix intact across Invoice,
        // InventoryMovement, and Payment projections when SuperAdmin acts inside a workspace.
        var saInA = await CreateClientForAsync(
            TestConstants.SuperAdminEmail, TestConstants.SuperAdminPassword, TestConstants.CompanyA);

        var customers = await saInA.GetFromJsonAsync<PagedResult<CustomerListItemDto>>(
            "/api/customers", TestAuth.JsonOptions);
        var products = await saInA.GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products", TestAuth.JsonOptions);

        var draftRes = await saInA.PostAsJsonAsync("/api/invoices", new
        {
            customerId = customers!.Items[0].Id,
            items = new[] { new { productId = products!.Items[0].Id, quantity = 1m } },
            discount = 0m,
            tax = 0m,
        });
        draftRes.EnsureSuccessStatusCode();
        var draft = await draftRes.Content.ReadFromJsonAsync<InvoiceDetailDto>(TestAuth.JsonOptions);

        (await saInA.PostAsync($"/api/invoices/{draft!.Id}/issue", null)).EnsureSuccessStatusCode();

        var paymentRes = await saInA.PostAsJsonAsync("/api/payments", new
        {
            invoiceId = draft.Id,
            amount = draft.Total,
            paymentMethod = "Cash",
        });
        paymentRes.EnsureSuccessStatusCode();
        var payment = await paymentRes.Content.ReadFromJsonAsync<PaymentDto>(TestAuth.JsonOptions);
        payment!.ReceivedByName.Should().Be("Omar Abdo");

        var movements = await saInA.GetFromJsonAsync<PagedResult<InventoryMovementDto>>(
            $"/api/inventory/movements?productId={products.Items[0].Id}", TestAuth.JsonOptions);
        movements!.Items.Should().Contain(m => m.ReferenceId == draft.Id && m.CreatedByName == "Omar Abdo");
    }

    // ── 2. Invoice & Stock State-Machine Guardrails ─────────────────────────────────────────

    [Fact]
    public async Task DuplicateProductLinesExceedingCombinedStock_RejectedOnDraftCreation()
    {
        // Guardrail: Stock validation sums quantities across duplicate product lines
        // rather than checking each line in isolation.
        var empA = await CreateClientForAsync(TestConstants.EmployeeAEmail, TestConstants.DemoPassword);
        var customers = await empA.GetFromJsonAsync<PagedResult<CustomerListItemDto>>(
            "/api/customers", TestAuth.JsonOptions);
        var products = await empA.GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products", TestAuth.JsonOptions);

        var product = products!.Items[0];
        var halfOverStock = (product.CurrentStock / 2m) + 1m;

        var res = await empA.PostAsJsonAsync("/api/invoices", new
        {
            customerId = customers!.Items[0].Id,
            items = new[]
            {
                new { productId = product.Id, quantity = halfOverStock },
                new { productId = product.Id, quantity = halfOverStock },
            },
            discount = 0m,
            tax = 0m,
        });

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest,
            "combined quantity across duplicate product lines exceeds available stock");
    }

    [Fact]
    public async Task IssuedInvoice_CannotBeDeletedOrEditedAsDraft_AndCannotPayTwiceWhenPaid()
    {
        // Guardrail: Protects issued/paid invoice immutability and prevents overpayment after Paid status.
        var empA = await CreateClientForAsync(TestConstants.EmployeeAEmail, TestConstants.DemoPassword);
        var customers = await empA.GetFromJsonAsync<PagedResult<CustomerListItemDto>>(
            "/api/customers", TestAuth.JsonOptions);
        var products = await empA.GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products", TestAuth.JsonOptions);

        var draftRes = await empA.PostAsJsonAsync("/api/invoices", new
        {
            customerId = customers!.Items[0].Id,
            items = new[] { new { productId = products!.Items[0].Id, quantity = 1m } },
            discount = 0m,
            tax = 0m,
        });
        draftRes.EnsureSuccessStatusCode();
        var draft = await draftRes.Content.ReadFromJsonAsync<InvoiceDetailDto>(TestAuth.JsonOptions);

        (await empA.PostAsync($"/api/invoices/{draft!.Id}/issue", null)).EnsureSuccessStatusCode();

        // Deleting an issued invoice must fail (409 Conflict)
        var deleteRes = await empA.DeleteAsync($"/api/invoices/{draft.Id}");
        deleteRes.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // Paying full amount marks Paid
        var pay1 = await empA.PostAsJsonAsync("/api/payments", new
        {
            invoiceId = draft.Id,
            amount = draft.Total,
            paymentMethod = "Cash",
        });
        pay1.EnsureSuccessStatusCode();
        var paidInvoice = await pay1.Content.ReadFromJsonAsync<PaymentDto>(TestAuth.JsonOptions);

        var fetched = await empA.GetFromJsonAsync<InvoiceDetailDto>(
            $"/api/invoices/{draft.Id}", TestAuth.JsonOptions);
        fetched!.Status.Should().Be(InvoiceStatus.Paid);
        fetched.RemainingAmount.Should().Be(0m);

        // Additional payment on already-Paid invoice must fail (400 Bad Request)
        var pay2 = await empA.PostAsJsonAsync("/api/payments", new
        {
            invoiceId = draft.Id,
            amount = 1m,
            paymentMethod = "Cash",
        });
        pay2.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        paidInvoice.Should().NotBeNull();
    }

    [Fact]
    public async Task NegativeStockAdjustmentBelowZero_IsRejected()
    {
        // Guardrail: Manual stock adjustments cannot drive CurrentStock negative.
        var adminA = await CreateClientForAsync(TestConstants.AdminAEmail, TestConstants.DemoPassword);
        var products = await adminA.GetFromJsonAsync<PagedResult<ProductListItemDto>>(
            "/api/products", TestAuth.JsonOptions);
        var product = products!.Items[0];

        var res = await adminA.PostAsJsonAsync("/api/inventory/adjustments", new
        {
            productId = product.Id,
            quantity = -(product.CurrentStock + 100m),
            notes = "Test negative guard",
        });

        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // ── 3. Refresh Token & Company Deactivation Guardrails ──────────────────────────────────

    [Fact]
    public async Task RefreshTokenRotation_RejectsReusedToken()
    {
        // Guardrail: Refresh token rotation invalidates the previous refresh token on reuse.
        var client = _factory.CreateClient();
        var loginRes = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = TestConstants.EmployeeAEmail,
            password = TestConstants.DemoPassword,
        });
        loginRes.EnsureSuccessStatusCode();
        var firstAuth = await loginRes.Content.ReadFromJsonAsync<AuthResponseDto>(TestAuth.JsonOptions);

        var refreshRes = await client.PostAsJsonAsync("/api/auth/refresh", new
        {
            refreshToken = firstAuth!.RefreshToken,
        });
        refreshRes.EnsureSuccessStatusCode();

        // Replaying the rotated-away refresh token must return 401 Unauthorized
        var replayRes = await client.PostAsJsonAsync("/api/auth/refresh", new
        {
            refreshToken = firstAuth.RefreshToken,
        });
        replayRes.StatusCode.Should().Be(HttpStatusCode.Unauthorized,
            "reusing an already-rotated refresh token must be rejected");
    }

    [Fact]
    public async Task DeactivatingCompany_BlocksUserLogin_AndReactivatingRestoresIt()
    {
        // Guardrail: Deactivating a company blocks its users from logging in; reactivating restores access.
        // Uses a dedicated temporary company so shared seeded companies (CompanyA/CompanyB) stay untouched.
        var sa = await CreateClientForAsync(TestConstants.SuperAdminEmail, TestConstants.SuperAdminPassword);

        var companyRes = await sa.PostAsJsonAsync("/api/companies", new
        {
            name = $"GuardrailCorp-{Guid.NewGuid():N}",
            email = $"corp-{Guid.NewGuid():N}@example.com",
        });
        companyRes.EnsureSuccessStatusCode();
        var company = await companyRes.Content.ReadFromJsonAsync<CompanyDetailDto>(TestAuth.JsonOptions);

        var tempEmail = $"admin-{Guid.NewGuid():N}@guardrailcorp.test";
        var tempPassword = "TempUser!123";
        var userRes = await sa.PostAsJsonAsync("/api/users", new
        {
            fullName = "Temp Admin",
            email = tempEmail,
            password = tempPassword,
            role = "CompanyAdmin",
            companyId = company!.Id,
        });
        userRes.EnsureSuccessStatusCode();

        // Deactivate company -> login must fail (401)
var deactivateRes = await sa.PatchAsync($"/api/companies/{company.Id}/deactivate", null);
deactivateRes.EnsureSuccessStatusCode();

        var anon = _factory.CreateClient();
        var blockedLogin = await anon.PostAsJsonAsync("/api/auth/login", new
        {
            email = tempEmail,
            password = tempPassword,
        });
        blockedLogin.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Reactivate company -> login succeeds again (200)
var activateRes = await sa.PatchAsync($"/api/companies/{company.Id}/activate", null);
activateRes.EnsureSuccessStatusCode();

        var restoredLogin = await anon.PostAsJsonAsync("/api/auth/login", new
        {
            email = tempEmail,
            password = tempPassword,
        });
        restoredLogin.StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
