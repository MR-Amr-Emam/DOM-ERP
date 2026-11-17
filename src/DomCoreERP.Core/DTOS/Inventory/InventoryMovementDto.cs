using DomCoreERP.Core.Enums;

namespace DomCoreERP.Core.DTOS.Inventory;

public class InventoryMovementDto
{
    public Guid Id { get; set; }
    public Guid ProductId { get; set; }
    public string ProductName { get; set; } = null!;
    public string ProductSKU { get; set; } = null!;

    public InventoryMovementType MovementType { get; set; }
    public decimal Quantity { get; set; }        // signed: +in / -out
    public decimal PreviousStock { get; set; }
    public decimal NewStock { get; set; }

    public string? ReferenceType { get; set; }   // "Invoice", "ManualAdjustment", "OpeningStock"
    public Guid? ReferenceId { get; set; }

    public string? Notes { get; set; }
    public Guid CreatedBy { get; set; }
    public string CreatedByName { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}