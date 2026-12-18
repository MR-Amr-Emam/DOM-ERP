using DomCoreERP.Core.Entities;
using DomCoreERP.ModulesEntities;

namespace DomCoreERP.Modules.Accountant;

public class EmployeeDto{
	public Guid Id {get; set;}
    public Guid userId {get;set;}
    public required User user {get; set;}
    public ICollection<MonthSalaryDto> MonthSalaries { get; set; } = new List<MonthSalaryDto>();
    
};
