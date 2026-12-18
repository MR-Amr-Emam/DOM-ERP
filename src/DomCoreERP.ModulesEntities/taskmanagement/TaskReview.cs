using DomCoreERP.Core.Entities.Core;

namespace DomCoreERP.ModulesEntities;

public class TaskReview : BaseEntity, ICompanyTenancy
{
    public Guid CompanyId { get; set; }
    public decimal Score { get; set; }
    public DateOnly ReviewDate { get; set; }
    public string? Comment { get; set; }
    public Guid CompanyTmId { get; set; }
    public required TaskManagementModule CompanyTm { get; set; }
}
