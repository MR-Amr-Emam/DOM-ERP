namespace DomCoreERP.Core.DTOS.ActivityLogs;

public class ActivityLogFilterDto
{
    public string? EntityType { get; set; }       // "Invoice", "Product", "Auth", ...
    public string? Action { get; set; }           // "Created", "Issued", "Login", ...
    public Guid? ActorUserId { get; set; }        // logs by a specific user
    public Guid? EntityId { get; set; }           // all logs about a specific entity
    public DateTime? DateFrom { get; set; }
    public DateTime? DateTo { get; set; }
    public string? Search { get; set; }           // matches Description
}