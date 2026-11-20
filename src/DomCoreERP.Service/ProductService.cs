using DomCoreERP.Core;
using DomCoreERP.Core.Constants;
using DomCoreERP.Core.DTOS.Products;
using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Exception;
using DomCoreERP.Core.Extensions;
using DomCoreERP.Core.Pagination;
using DomCoreERP.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace DomCoreERP.Service;

public class ProductService : IProductService
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly IActivityLogger _activityLogger;

    public ProductService(IUnitOfWork uow, ICurrentUserService currentUser , IActivityLogger activityLogger)
    {
        _uow = uow;
        _currentUser = currentUser;
        _activityLogger = activityLogger;
    }

    public async Task<PagedResult<ProductListItemDto>> GetPagedAsync(
        ProductFilterDto filter, PaginationArg pagination)
    {
        // Tenant filter applies automatically via DomCoreContext
        var query = _uow.Context.Set<Product>().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(p => p.Name.Contains(s) || p.SKU.Contains(s));
        }

        if (filter.IsActive.HasValue)
            query = query.Where(p => p.IsActive == filter.IsActive.Value);

        if (filter.LowStockOnly.HasValue)
        {
            if (filter.LowStockOnly.Value)
                query = query.Where(p => p.CurrentStock < p.MinimumStock);
            else
                query = query.Where(p => p.CurrentStock >= p.MinimumStock);
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(p => p.Name)
            .Skip((pagination.PageIndex - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .Select(p => new ProductListItemDto
            {
                Id = p.Id,
                Name = p.Name,
                SKU = p.SKU,
                SellingPrice = p.SellingPrice,
                CurrentStock = p.CurrentStock,
                MinimumStock = p.MinimumStock,
                IsActive = p.IsActive,
                IsLowStock = p.CurrentStock < p.MinimumStock,
                CreatedAt = p.CreatedAt,
            })
            .ToListAsync();

        return new PagedResult<ProductListItemDto>
        {
            Items = items,
            PageIndex = pagination.PageIndex,
            PageSize = pagination.PageSize,
            TotalCount = totalCount,
        };
    }

    public async Task<ProductDetailDto> GetByIdAsync(Guid id)
    {
        // Tenant filter → cross-company returns null → 404 (not 403 — don't leak existence)
        var product = await _uow.Repository<Product>().GetByIdAsync(id, asNoTracking: true);
        if (product is null)
            throw new NotFoundException("Product not found.");

        return ToDetail(product);
    }

    public async Task<ProductDetailDto> CreateAsync(CreateProductDto dto)
    {
        var companyId = _currentUser.ResolveCompanyIdForWrite(dto.CompanyId);

        // SKU unique within company
        var existing = await _uow.Repository<Product>().GetEntityByConditionAsync(
            p => p.CompanyId == companyId && p.SKU == dto.SKU,
            asNoTracking: true);

        if (existing is not null)
            throw new ConflictException($"SKU '{dto.SKU}' already exists in this company.");

        var product = new Product
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            Name = dto.Name,
            SKU = dto.SKU,
            Description = dto.Description,
            PurchasePrice = dto.PurchasePrice,
            SellingPrice = dto.SellingPrice,
            CurrentStock = 0m,              // always 0 — stock arrives via InventoryService
            MinimumStock = dto.MinimumStock,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };

        _uow.Repository<Product>().Add(product);
        
        _activityLogger.Log(
            ActivityActions.Created,
            ActivityEntityTypes.Product,
            product.Id,
            $"Created product '{product.Name}' (SKU: {product.SKU})",
            companyId:product.CompanyId);
        
        await _uow.CompleteAsync();

        return ToDetail(product);
    }

    public async Task<ProductDetailDto> UpdateAsync(Guid id, UpdateProductDto dto)
    {
        var product = await _uow.Repository<Product>().GetByIdAsync(id);
        if (product is null)
            throw new NotFoundException("Product not found.");

        // SKU uniqueness — only if changed
        if (!string.Equals(product.SKU, dto.SKU, StringComparison.Ordinal))
        {
            var conflict = await _uow.Repository<Product>().GetEntityByConditionAsync(
                p => p.CompanyId == product.CompanyId && p.SKU == dto.SKU && p.Id != id,
                asNoTracking: true);

            if (conflict is not null)
                throw new ConflictException($"SKU '{dto.SKU}' already exists in this company.");
        }

        // Note: CurrentStock is NEVER touched here — UpdateProductDto has no such field
        product.Name = dto.Name;
        product.SKU = dto.SKU;
        product.Description = dto.Description;
        product.PurchasePrice = dto.PurchasePrice;
        product.SellingPrice = dto.SellingPrice;
        product.MinimumStock = dto.MinimumStock;

        _uow.Repository<Product>().Update(product);
        _activityLogger.Log(
            ActivityActions.Updated,
            ActivityEntityTypes.Product,
            product.Id,
            $"Updated product '{product.Name}' (SKU: {product.SKU})",companyId:product.CompanyId);
        await _uow.CompleteAsync();

        return ToDetail(product);
    }

    public async Task ActivateAsync(Guid id)
    {
        var product = await _uow.Repository<Product>().GetByIdAsync(id);
        if (product is null)
            throw new NotFoundException("Product not found.");

        if (product.IsActive) return;   // idempotent

        product.IsActive = true;
        _uow.Repository<Product>().Update(product);
        _activityLogger.Log(
            ActivityActions.Activated,
            ActivityEntityTypes.Product,
            product.Id,
            $"Activated product '{product.Name}' (SKU: {product.SKU})",companyId:product.CompanyId);
        await _uow.CompleteAsync();
    }

    public async Task DeactivateAsync(Guid id)
    {
        var product = await _uow.Repository<Product>().GetByIdAsync(id);
        if (product is null)
            throw new NotFoundException("Product not found.");

        if (!product.IsActive) return;  // idempotent

        product.IsActive = false;
        _uow.Repository<Product>().Update(product);
        _activityLogger.Log(
            ActivityActions.Deactivated,
            ActivityEntityTypes.Product,
            product.Id,
            $"Deactivated product '{product.Name}' (SKU: {product.SKU})",companyId:product.CompanyId);
        await _uow.CompleteAsync();
    }

    private static ProductDetailDto ToDetail(Product p) => new()
    {
        Id = p.Id,
        CompanyId = p.CompanyId,
        Name = p.Name,
        SKU = p.SKU,
        Description = p.Description,
        PurchasePrice = p.PurchasePrice,
        SellingPrice = p.SellingPrice,
        CurrentStock = p.CurrentStock,
        MinimumStock = p.MinimumStock,
        IsActive = p.IsActive,
        IsLowStock = p.CurrentStock < p.MinimumStock,
        CreatedAt = p.CreatedAt,
        UpdatedAt = p.UpdatedAt,
    };
}