using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Entities.Core;

namespace DomCoreERP.ModulesEntities;

public interface ICompanyTenancy
{
    Guid CompanyId { get; set; }
}

public class Module : BaseEntity
{
    public int points {get; set;} = 0;
    public bool IsActive {get; set;} = false;
    public string InActiveCause {get; set;} = "";

    public ICollection<ActivityLog> ActivityLogs { get; set; } = new List<ActivityLog>();
    public Guid CompanyId {get; set;}
    public required Company company {get; set;}
}