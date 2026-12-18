using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Entities.Core;

namespace DomCoreERP.ModulesEntities;

public class CompanyTask : BaseEntity, ICompanyTenancy
{
    public Guid CompanyId { get; set; }
    public required string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid UserId { get; set; }
    public required User User { get; set; }
    public DateOnly TaskDate { get; set; }
    public Guid CompanyTmId { get; set; }
    public required TaskManagementModule CompanyTm { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool IsCompleted { get; set; }
}
