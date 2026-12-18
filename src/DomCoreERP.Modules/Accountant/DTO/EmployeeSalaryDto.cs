using DomCoreERP.Core.Entities;
using DomCoreERP.ModulesEntities;

namespace DomCoreERP.Modules.Accountant;

public class EmployeeSalaryDto
{
	public Guid Id {get; set;}
    public Guid userId {get;set;}
	public required string Email {get; set;}
	public Decimal PaidSalaries {get; set;}
	public Decimal UnPaidSalaries {get; set;}
}
