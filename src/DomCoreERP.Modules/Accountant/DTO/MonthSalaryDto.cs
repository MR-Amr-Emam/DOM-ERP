using DomCoreERP.Core.Entities;
using DomCoreERP.ModulesEntities;

namespace DomCoreERP.Modules.Accountant;

public class MonthSalaryDto
{
	public Guid Id {get; set;}
    public DateOnly SalaryDate {get; set;}
    public DateTime PaidAt {get; set;}
    public decimal Salary { get; set; }
    public decimal Deductions { get; set; }
	public Guid? EmployeeId {get; set;}
};
