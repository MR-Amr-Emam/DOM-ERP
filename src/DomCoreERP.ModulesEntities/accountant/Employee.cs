using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Entities.Core;

namespace DomCoreERP.ModulesEntities;

public class Employee : BaseEntity, ICompanyTenancy
{
    public Guid CompanyId { get; set; }
    public Guid userId { get; set; }
    public required User user { get; set; }
    public ICollection<MonthSalary> MonthSalaries { get; set; } = new List<MonthSalary>();
}
