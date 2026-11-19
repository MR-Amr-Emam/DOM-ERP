using DomCoreERP.Core;
using DomCoreERP.Core.DTOS.ActivityLogs;
using DomCoreERP.Core.DTOS.Invoices;
using DomCoreERP.Core.DTOS.Products;
using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Enums;
using DomCoreERP.Core.Exception;
using DomCoreERP.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace DomCoreERP.Service;

public class DashboardService : IDashboardService
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;

    public DashboardService(IUnitOfWork uow, ICurrentUserService currentUser)
    {
        _uow = uow;
        _currentUser = currentUser;
    }

    // ═════════════════════════════════════════════════════════════
    // SUPER ADMIN — system-wide
    // ═════════════════════════════════════════════════════════════
    public async Task<SuperAdminDashboardDto> GetSuperAdminAsync()
    {
        if (!_currentUser.IsSuperAdmin)
            throw new ForbiddenException("Only SuperAdmin can view system dashboard.");

        // Companies — grouped by status in 1 query.
        // IgnoreQueryFilters → system-wide even if SA is inside a workspace.
        var companyCounts = await _uow.Context.Set<Company>()
            .IgnoreQueryFilters()
            .GroupBy(c => c.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count);

        var totalCompanies = companyCounts.Values.Sum();
        var activeCompanies = companyCounts.GetValueOrDefault(CompanyStatus.Active, 0);
        var inactiveCompanies = companyCounts.GetValueOrDefault(CompanyStatus.Inactive, 0);

        var totalUsers = await _uow.Context.Set<User>()
            .IgnoreQueryFilters()
            .CountAsync();

        // Invoices — aggregate over non-cancelled. IgnoreQueryFilters for system view.
        var invoiceStats = await _uow.Context.Set<Invoice>()
            .IgnoreQueryFilters()
            .Where(i => i.Status != InvoiceStatus.Cancelled)
            .GroupBy(i => 1)
            .Select(g => new
            {
                Count = g.Count(),
                Total = g.Sum(i => i.Total),
                Collected = g.Sum(i => i.PaidAmount),
                Outstanding = g.Sum(i => i.RemainingAmount),
            })
            .FirstOrDefaultAsync();

        var recentActivity = await _uow.Context.Set<ActivityLog>()
            .IgnoreQueryFilters()   // system-wide — includes system logs (CompanyId = null)
            .AsNoTracking()
            .OrderByDescending(a => a.Timestamp)
            .Take(20)
            .Select(a => new ActivityLogDto
            {
                Id = a.Id,
                ActorUserId = a.ActorUserId,
                ActorName = a.ActorUser.FullName,
                ActorRole = a.ActorRole,
                CompanyId = a.CompanyId,
                CompanyName = a.Company != null ? a.Company.Name : null,
                Action = a.Action,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                Description = a.Description,
                Timestamp = a.Timestamp,
            })
            .ToListAsync();

        return new SuperAdminDashboardDto
        {
            TotalCompanies = totalCompanies,
            ActiveCompanies = activeCompanies,
            InactiveCompanies = inactiveCompanies,
            TotalUsers = totalUsers,
            TotalInvoices = invoiceStats?.Count ?? 0,
            TotalInvoiced = invoiceStats?.Total ?? 0m,
            TotalCollected = invoiceStats?.Collected ?? 0m,
            TotalOutstanding = invoiceStats?.Outstanding ?? 0m,
            RecentActivity = recentActivity,
        };
    }

    // ═════════════════════════════════════════════════════════════
    // COMPANY — scoped (via tenant filter)
    // ═════════════════════════════════════════════════════════════
    public async Task<CompanyDashboardDto> GetCompanyAsync()
    {
        var companyId = ResolveTargetCompanyId();

        var company = await _uow.Context.Set<Company>()
            .IgnoreQueryFilters()   // company itself isn't tenant-filtered anyway
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == companyId)
            ?? throw new NotFoundException("Company not found.");

        // Invoice aggregates — tenant filter applies automatically
        var invoiceStats = await _uow.Context.Set<Invoice>()
            .Where(i => i.Status != InvoiceStatus.Cancelled)
            .GroupBy(i => 1)
            .Select(g => new
            {
                Count = g.Count(),
                Total = g.Sum(i => i.Total),
                Collected = g.Sum(i => i.PaidAmount),
                Outstanding = g.Sum(i => i.RemainingAmount),
            })
            .FirstOrDefaultAsync();

        var totalCustomers = await _uow.Context.Set<Customer>()
            .CountAsync(c => c.IsActive);

        var totalProducts = await _uow.Context.Set<Product>()
            .CountAsync(p => p.IsActive);

        // Low-stock — most-under-minimum first
        var lowStockProducts = await _uow.Context.Set<Product>()
            .Where(p => p.IsActive && p.CurrentStock < p.MinimumStock)
            .OrderBy(p => p.CurrentStock - p.MinimumStock)
            .ThenBy(p => p.Name)
            .Take(10)
            .Select(p => new ProductListItemDto
            {
                Id = p.Id,
                Name = p.Name,
                SKU = p.SKU,
                SellingPrice = p.SellingPrice,
                CurrentStock = p.CurrentStock,
                MinimumStock = p.MinimumStock,
                IsActive = p.IsActive,
                IsLowStock = true,
                CreatedAt = p.CreatedAt,
            })
            .ToListAsync();

        var lowStockCount = await _uow.Context.Set<Product>()
            .CountAsync(p => p.IsActive && p.CurrentStock < p.MinimumStock);

        // Recent invoices — top 5
        var recentInvoices = await _uow.Context.Set<Invoice>()
            .AsNoTracking()
            .OrderByDescending(i => i.InvoiceDate)
            .Take(5)
            .Select(i => new InvoiceListItemDto
            {
                Id = i.Id,
                InvoiceNumber = i.InvoiceNumber,
                InvoiceDate = i.InvoiceDate,
                CustomerId = i.CustomerId,
                CustomerName = i.Customer.Name,
                Total = i.Total,
                PaidAmount = i.PaidAmount,
                RemainingAmount = i.RemainingAmount,
                Status = i.Status,
                ItemCount = i.Items.Count,
                CreatedAt = i.CreatedAt,
            })
            .ToListAsync();

        // Recent activity — top 10
        var recentActivity = await _uow.Context.Set<ActivityLog>()
            .AsNoTracking()
            .OrderByDescending(a => a.Timestamp)
            .Take(10)
            .Select(a => new ActivityLogDto
            {
                Id = a.Id,
                ActorUserId = a.ActorUserId,
                ActorName = a.ActorUser.FullName,
                ActorRole = a.ActorRole,
                CompanyId = a.CompanyId,
                CompanyName = a.Company != null ? a.Company.Name : null,
                Action = a.Action,
                EntityType = a.EntityType,
                EntityId = a.EntityId,
                Description = a.Description,
                Timestamp = a.Timestamp,
            })
            .ToListAsync();

        return new CompanyDashboardDto
        {
            CompanyId = company.Id,
            CompanyName = company.Name,
            TotalInvoices = invoiceStats?.Count ?? 0,
            TotalSales = invoiceStats?.Total ?? 0m,
            TotalCollected = invoiceStats?.Collected ?? 0m,
            TotalOutstanding = invoiceStats?.Outstanding ?? 0m,
            TotalCustomers = totalCustomers,
            TotalProducts = totalProducts,
            LowStockCount = lowStockCount,
            LowStockProducts = lowStockProducts,
            RecentInvoices = recentInvoices,
            RecentActivity = recentActivity,
        };
    }

    // ═════════════════════════════════════════════════════════════
    // EMPLOYEE — no financials
    // ═════════════════════════════════════════════════════════════
    public async Task<EmployeeDashboardDto> GetEmployeeAsync()
    {
        // Force employee context — this method is only called by the controller
        // for role = Employee. Service-level assertion as defense-in-depth.
        if (_currentUser.Role == null)
            throw new ForbiddenException("Not authenticated.");

        var totalProducts = await _uow.Context.Set<Product>()
            .CountAsync(p => p.IsActive);

        var lowStockCount = await _uow.Context.Set<Product>()
            .CountAsync(p => p.IsActive && p.CurrentStock < p.MinimumStock);

        var lowStockProducts = await _uow.Context.Set<Product>()
            .Where(p => p.IsActive && p.CurrentStock < p.MinimumStock)
            .OrderBy(p => p.CurrentStock - p.MinimumStock)
            .ThenBy(p => p.Name)
            .Take(10)
            .Select(p => new ProductListItemDto
            {
                Id = p.Id,
                Name = p.Name,
                SKU = p.SKU,
                SellingPrice = p.SellingPrice,
                CurrentStock = p.CurrentStock,
                MinimumStock = p.MinimumStock,
                IsActive = p.IsActive,
                IsLowStock = true,
                CreatedAt = p.CreatedAt,
            })
            .ToListAsync();

        // Recent invoices created in this company — top 5
        var recentInvoices = await _uow.Context.Set<Invoice>()
            .AsNoTracking()
            .OrderByDescending(i => i.InvoiceDate)
            .Take(5)
            .Select(i => new InvoiceListItemDto
            {
                Id = i.Id,
                InvoiceNumber = i.InvoiceNumber,
                InvoiceDate = i.InvoiceDate,
                CustomerId = i.CustomerId,
                CustomerName = i.Customer.Name,
                Total = i.Total,
                PaidAmount = i.PaidAmount,
                RemainingAmount = i.RemainingAmount,
                Status = i.Status,
                ItemCount = i.Items.Count,
                CreatedAt = i.CreatedAt,
            })
            .ToListAsync();

        return new EmployeeDashboardDto
        {
            TotalProducts = totalProducts,
            LowStockCount = lowStockCount,
            LowStockProducts = lowStockProducts,
            RecentInvoices = recentInvoices,
        };
    }

    // ═════════════════════════════════════════════════════════════
    // Helper
    // ═════════════════════════════════════════════════════════════
    private Guid ResolveTargetCompanyId()
    {
        // Admin/Employee → their CompanyId from JWT
        // SuperAdmin in workspace → ResolvedCompanyId from X-Company-Id header
        // SuperAdmin without workspace → both null → 400
        var companyId = _currentUser.CompanyId ?? _currentUser.ResolvedCompanyId;
        if (companyId is null)
            throw new ApiException(
                "No company context. SuperAdmin must set the 'X-Company-Id' header to view a company dashboard.",
                400);
        return companyId.Value;
    }
}