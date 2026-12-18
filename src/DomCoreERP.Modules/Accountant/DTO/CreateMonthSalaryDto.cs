using DomCoreERP.Core.Entities;
using DomCoreERP.ModulesEntities;

namespace DomCoreERP.Modules.Accountant;

public class CreateMonthSalaryDto
{
	public DateOnly SalaryDate {get; set;}

	public decimal Salary {get; set;}
	public decimal Deductions {get; set;}
	public required Guid EmployeeId {get; set;}
}
