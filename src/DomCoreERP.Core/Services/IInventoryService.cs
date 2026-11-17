using DomCoreERP.Core.DTOS.Inventory;
using DomCoreERP.Core.DTOS.Products;
using DomCoreERP.Core.Pagination;

namespace DomCoreERP.Core.Services;

public interface IInventoryService
{
    Task<StockDto> GetStockAsync(Guid productId);
    Task<PagedResult<InventoryMovementDto>> GetMovementsAsync(
        InventoryMovementFilterDto filter, PaginationArg pagination);
    Task<PagedResult<ProductListItemDto>> GetLowStockAsync(PaginationArg pagination);

    /// <summary>
    /// Admin-only manual adjustment. Atomic: updates Product.CurrentStock (RowVersion-guarded)
    /// AND inserts an InventoryMovement with the reason, in one SaveChanges.
    /// </summary>
    Task<InventoryMovementDto> RecordAdjustmentAsync(RecordAdjustmentDto dto);
}