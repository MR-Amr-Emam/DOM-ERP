using DomCoreERP.Core;
using DomCoreERP.Core.Constants;
using DomCoreERP.Core.DTOS.Inventory;
using DomCoreERP.Core.DTOS.Products;
using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Enums;
using DomCoreERP.Core.Exception;
using DomCoreERP.Core.Extensions;
using DomCoreERP.Core.Pagination;
using DomCoreERP.Core.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DomCoreERP.Service;

public class InventoryService : IInventoryService
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly IRetryService _retry;
    private readonly IActivityLogger _activityLogger;
    public InventoryService(IUnitOfWork uow, ICurrentUserService currentUser, IRetryService retry,IActivityLogger  activityLogger)
    {
        _uow = uow;
        _currentUser = currentUser;
        _retry = retry;
        _activityLogger= activityLogger;
    }

    public async Task<StockDto> GetStockAsync(Guid productId)
    {
        // Tenant filter → cross-company returns null → 404
        var product = await _uow.Repository<Product>().GetByIdAsync(productId, asNoTracking: true);
        if (product is null)
            throw new NotFoundException("Product not found.");

        // Last movement — correlated subquery
        var last = await _uow.Context.Set<InventoryMovement>()
            .AsNoTracking()
            .Where(m => m.ProductId == productId)
            .OrderByDescending(m => m.CreatedAt)
            .Select(m => new { m.CreatedAt, m.MovementType })
            .FirstOrDefaultAsync();

        return new StockDto
        {
            ProductId = product.Id,
            ProductName = product.Name,
            SKU = product.SKU,
            CurrentStock = product.CurrentStock,
            MinimumStock = product.MinimumStock,
            IsLowStock = product.CurrentStock < product.MinimumStock,
            IsActive = product.IsActive,
            LastMovementAt = last?.CreatedAt,
            LastMovementType = last?.MovementType,
        };
    }

    public async Task<PagedResult<InventoryMovementDto>> GetMovementsAsync(
        InventoryMovementFilterDto filter, PaginationArg pagination)
    {
        // Tenant filter applies automatically
        var query = _uow.Context.Set<InventoryMovement>().AsNoTracking();

        if (filter.ProductId.HasValue)
            query = query.Where(m => m.ProductId == filter.ProductId.Value);

        if (filter.MovementType.HasValue)
            query = query.Where(m => m.MovementType == filter.MovementType.Value);

        if (!string.IsNullOrWhiteSpace(filter.ReferenceType))
            query = query.Where(m => m.ReferenceType == filter.ReferenceType);

        if (filter.From.HasValue)
            query = query.Where(m => m.CreatedAt >= filter.From.Value);

        if (filter.To.HasValue)
            query = query.Where(m => m.CreatedAt <= filter.To.Value);

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(m => m.CreatedAt)
            .Skip((pagination.PageIndex - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .Select(m => new InventoryMovementDto
            {
                Id = m.Id,
                ProductId = m.ProductId,
                ProductName = m.Product.Name,
                ProductSKU = m.Product.SKU,
                MovementType = m.MovementType,
                Quantity = m.Quantity,
                PreviousStock = m.PreviousStock,
                NewStock = m.NewStock,
                ReferenceType = m.ReferenceType,
                ReferenceId = m.ReferenceId,
                Notes = m.Notes,
                CreatedBy = m.CreatedBy,
                CreatedByName = m.CreatedByUser.FullName,
                CreatedAt = m.CreatedAt,
            })
            .ToListAsync();

        return new PagedResult<InventoryMovementDto>
        {
            Items = items,
            PageIndex = pagination.PageIndex,
            PageSize = pagination.PageSize,
            TotalCount = totalCount,
        };
    }

    public async Task<PagedResult<ProductListItemDto>> GetLowStockAsync(PaginationArg pagination)
    {
        // Tenant filter applies automatically
        var query = _uow.Context.Set<Product>()
            .AsNoTracking()
            .Where(p => p.IsActive && p.CurrentStock < p.MinimumStock);

        var totalCount = await query.CountAsync();

        // Most-under-minimum first
        var items = await query
            .OrderBy(p => p.CurrentStock - p.MinimumStock)   // most negative first
            .ThenBy(p => p.Name)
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
                IsLowStock = true,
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

  public async Task<InventoryMovementDto> RecordAdjustmentAsync(RecordAdjustmentDto dto)
{
    if (!_currentUser.IsSuperAdmin && _currentUser.Role != Core.Constants.Roles.CompanyAdmin)
        throw new ForbiddenException("Only administrators can adjust inventory.");

    if (dto.Quantity == 0)
        throw new ApiException("Adjustment quantity cannot be zero.", 400);

    return await _retry.ExecuteOnConflictAsync(async () =>
    {
        _uow.Context.ChangeTracker.Clear();

        var product = await _uow.Repository<Product>().GetByIdAsync(dto.ProductId);
        if (product is null)
            throw new NotFoundException("Product not found.");

        var previousStock = product.CurrentStock;
        var newStock = previousStock + dto.Quantity;

        if (newStock < 0)
            throw new ApiException(
                $"Adjustment would result in negative stock " +
                $"(current {previousStock}, delta {dto.Quantity}, result {newStock}).", 400);

        product.CurrentStock = newStock;

        var movement = new InventoryMovement
        {
            Id = Guid.NewGuid(),
            CompanyId = product.CompanyId,
            ProductId = product.Id,
            MovementType = InventoryMovementType.Adjustment,
            Quantity = dto.Quantity,
            PreviousStock = previousStock,
            NewStock = newStock,
            ReferenceType = "ManualAdjustment",
            ReferenceId = null,
            Notes = dto.Notes,
            CreatedBy = _currentUser.UserId!.Value,
            CreatedAt = DateTime.UtcNow,
        };

        _uow.Repository<InventoryMovement>().Add(movement);
        _uow.Repository<Product>().Update(product);
        _activityLogger.Log(
            ActivityActions.Adjusted,
            ActivityEntityTypes.Inventory,
            movement.Id,
            $"Adjusted stock for '{product.Name}' by {dto.Quantity:N4}: {previousStock:N4} → {newStock:N4}. Reason: {dto.Notes}",
            companyId: product.CompanyId);
        await _uow.CompleteAsync();
        
        return new InventoryMovementDto
        {
            Id = movement.Id,
            ProductId = product.Id,
            ProductName = product.Name,
            ProductSKU = product.SKU,
            MovementType = movement.MovementType,
            Quantity = movement.Quantity,
            PreviousStock = movement.PreviousStock,
            NewStock = movement.NewStock,
            ReferenceType = movement.ReferenceType,
            ReferenceId = movement.ReferenceId,
            Notes = movement.Notes,
            CreatedBy = movement.CreatedBy,
            CreatedByName = await _uow.Context.Set<User>()
                .Where(u => u.Id == movement.CreatedBy)
                .Select(u => u.FullName)
                .FirstOrDefaultAsync() ?? string.Empty,
            CreatedAt = movement.CreatedAt,
        };
    });
}
  
}