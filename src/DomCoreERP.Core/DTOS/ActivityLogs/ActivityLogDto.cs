namespace DomCoreERP.Core.DTOS.ActivityLogs;

public class ActivityLogDto
{
    public Guid Id { get; set; }

    public Guid ActorUserId { get; set; }
    public string ActorName { get; set; } = null!;
    public string ActorRole { get; set; } = null!;

    public Guid? CompanyId { get; set; }
    public string? CompanyName { get; set; }

    public string Action { get; set; } = null!;
    public string EntityType { get; set; } = null!;
    public Guid? EntityId { get; set; }
    public string? Description { get; set; }

    public DateTime Timestamp { get; set; }
}