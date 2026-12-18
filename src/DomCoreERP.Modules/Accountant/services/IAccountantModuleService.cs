using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Services;
using DomCoreERP.ModulesEntities;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DomCoreERP.Modules.Accountant;

public interface IAccountantModuleService
{
    Task<AccountantModule> CreateAsync(CreateAccountantDto dto, CancellationToken cancellationToken = default);
    Task<AccountantDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<AccountantModule>> GetAllAsync(CancellationToken cancellationToken = default);
	Task DeleteAllAsync(CancellationToken cancellationToken = default);
    Task<Employee> CreateEmployeeAsync(CreateEmployeeDto dto);
	Task<List<EmployeeDto>> GetAllEmployeesAsync();
	Task DeleteAllEmployeesAsync();
	Task<List<MonthSalaryDto>> GetAllMonthSalariesAsync();
    Task<MonthSalary> CreateMonthSalaryAsync(CreateMonthSalaryDto dto);
    void EnsureSuperuser();
}
