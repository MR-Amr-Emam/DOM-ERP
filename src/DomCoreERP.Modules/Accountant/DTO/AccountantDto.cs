using DomCoreERP.Core.Entities;
using DomCoreERP.ModulesEntities;

namespace DomCoreERP.Modules.Accountant;

public class AccountantDto
{
	public Guid Id {get; set;}
	public Guid CompanyId {get; set;}
	public required string CompanyName {get; set;}
	public Decimal Revenue {get; set;}
	public Decimal YearTax {get; set;}
	public Decimal MonthFixedCosts {get; set;}
	public Decimal PaidSalaries {get; set;}
	public Decimal UnPaidSalaries {get; set;}
	public required ICollection<EmployeeSalaryDto> Employees {get; set;}
}
