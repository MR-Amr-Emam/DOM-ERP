using System.Text.Json.Serialization;
using DomCoreERP.Core.Entities.Core;

namespace DomCoreERP.ModulesEntities;

public class MonthSalary : BaseEntity, ICompanyTenancy
{
    public Guid CompanyId { get; set; }
    public DateOnly SalaryDate { get; set; }
    public DateTime PaidAt { get; set; }
    public decimal Salary { get; set; }
    public decimal Deductions { get; set; }
    public required Guid EmployeeId { get; set; }

    [JsonIgnore]
    public Employee Employee { get; set; } = null!;
}
