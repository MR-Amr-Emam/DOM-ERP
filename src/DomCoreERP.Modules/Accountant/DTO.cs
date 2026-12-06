using DomCoreERP.Core.Entities;
using DomCoreERP.ModulesEntities;

namespace DomCoreERP.Modules.Accountant;

public class CreateAccountantDto
{
	public int Id { get; set; }
	public required Guid CompanyId { get; set; }
	public decimal Sales { get; set; }
}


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

public class CreateEmployeeDto
{
	public Guid userId {get; set;}
}

public class CreateMonthSalaryDto
{
	public DateOnly SalaryDate {get; set;}

	public decimal Salary {get; set;}
	public decimal Deductions {get; set;}
	public required Guid EmployeeId {get; set;}
}


public class EmployeeDto{
	public Guid Id {get; set;}
    public Guid userId {get;set;}
    public required User user {get; set;}
    public ICollection<MonthSalaryDto> MonthSalaries { get; set; } = new List<MonthSalaryDto>();
    
};

public class EmployeeSalaryDto
{
	public Guid Id {get; set;}
    public Guid userId {get;set;}
	public required string Email {get; set;}
	public Decimal PaidSalaries {get; set;}
	public Decimal UnPaidSalaries {get; set;}
}

public class MonthSalaryDto
{
	public Guid Id {get; set;}
    public DateOnly SalaryDate {get; set;}
    public DateTime PaidAt {get; set;}
    public decimal Salary { get; set; }
    public decimal Deductions { get; set; }
	public Guid? EmployeeId {get; set;}
};
