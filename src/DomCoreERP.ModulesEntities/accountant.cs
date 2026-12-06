using DomCoreERP.Core.Entities.Core;
using DomCoreERP.Core.Enums;
using DomCoreERP.Core.Entities;

using System.Xml;
using System.Text.Json.Serialization;

namespace DomCoreERP.ModulesEntities;

public class Module : BaseEntity
{
    public int points {get; set;} = 0;
    public bool IsActive {get; set;} = false;
    public string InActiveCause {get; set;} = "";

    public ICollection<ActivityLog> ActivityLogs { get; set; } = new List<ActivityLog>();
    public Guid companyId {get; set;}
    public required Company company {get; set;}
}


public class AccountantModule : Module
{
    public Decimal YearTax {get; set; }
    public Decimal MonthFixedCosts {get; set; }
    // Navigation
    
}


public class MonthSalary:BaseEntity
{
    public DateOnly SalaryDate {get; set;}
    public DateTime PaidAt {get; set;}

    public decimal Salary { get; set; }
    public decimal Deductions { get; set; }
    public required Guid EmployeeId {get; set;}
    [JsonIgnore]
    public Employee Employee {get; set;}
    
};

public class Employee:BaseEntity{
    public Guid userId {get;set;}
    public required User user {get; set;}
    public ICollection<MonthSalary> MonthSalaries { get; set; } = new List<MonthSalary>();
    
};