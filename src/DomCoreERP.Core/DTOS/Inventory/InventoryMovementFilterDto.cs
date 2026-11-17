using DomCoreERP.Core.Enums;

namespace DomCoreERP.Core.DTOS.Inventory;

public class InventoryMovementFilterDto
{
    public Guid? ProductId { get; set; }
    public InventoryMovementType? MovementType { get; set; }
    public string? ReferenceType { get; set; }
    public DateTime? From { get; set; }        // CreatedAt >= From
    public DateTime? To { get; set; }          // CreatedAt <= To
    // [From,To] as Interval 
}