using DomCoreERP.Core.Enums;

namespace DomCoreERP.Core.DTOS.Inventory;

public class StockDto
{
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = null!;
    public string SKU { get; set; } = null!;
    public decimal CurrentStock { get; set; }
    public decimal MinimumStock { get; set; }
    public bool IsLowStock { get; set; }
    public bool IsActive { get; set; }

    public DateTime? LastMovementAt { get; set; }
    public InventoryMovementType? LastMovementType { get; set; }
}