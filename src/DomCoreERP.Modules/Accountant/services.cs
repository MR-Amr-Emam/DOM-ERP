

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


public sealed class AccountantModuleService: IAccountantModuleService
{
	private readonly UserManager<User> _userManager;
	private readonly DomCoreContext _dbContext;
	private readonly ICurrentUserService _currentUser;
	private readonly IActivityLogger _activityLogger;

	public AccountantModuleService(
		UserManager<User> userManager,
		DomCoreContext dbContext,
		ICurrentUserService currentUser,
		IActivityLogger activityLogger)
	{
		_userManager = userManager ?? throw new ArgumentNullException(nameof(userManager));
		_dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
		_currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
		_activityLogger = activityLogger ?? throw new ArgumentNullException(nameof(activityLogger));
	}

	public async Task<AccountantModule> CreateAsync(CreateAccountantDto dto, CancellationToken cancellationToken = default)
	{
		EnsureSuperuser();
		if (dto is null)
			throw new ArgumentNullException(nameof(dto));

		// var validationResults = new List<ValidationResult>();
		// if (!Validator.TryValidateObject(accDto, new ValidationContext(accDto), validationResults, validateAllProperties: true))
		// 	throw new ValidationException(string.Join(" ", validationResults.ConvertAll(result => result.ErrorMessage)));
		
        var company = await _dbContext.Companies.FirstOrDefaultAsync(c=>c.Id==dto.CompanyId);
        if(company is null) throw new ArgumentNullException(nameof(company));
		var module = new AccountantModule
		{
			Id = company.Id,
			company = company,
            CreatedAt = DateTime.Now
		};
        await _dbContext.AccountantModules.AddAsync(module);
        await _dbContext.SaveChangesAsync();
		return module;
	}

	public async Task<AccountantDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
	{

		EnsureSuperuser();

		var accountant = await _dbContext.AccountantModules
			.AsNoTracking()
			.Include(acc => acc.company)
			.FirstOrDefaultAsync(acc => acc.Id == id);
		if (accountant is null)
			throw new KeyNotFoundException($"Accountant module '{id}' was not found.");

		var revenue = await _dbContext.Products
			.Where(product => product.CompanyId == accountant.company.Id && product.IsActive)
			.SumAsync(product => (decimal?)product.SellingPrice) ?? 0m;
		
		var employeeDtos = await _dbContext.Employees
			.AsNoTracking()
			.Where(employee => employee.user.CompanyId == accountant.company.Id)
			.Select(employee => new EmployeeSalaryDto
			{
				Id = employee.Id,
				userId = employee.userId,
				Email = employee.user.Email ?? string.Empty,
				PaidSalaries = employee.MonthSalaries
					.Where(salary => salary.PaidAt != DateTime.Parse("0001-01-01T00:00:00"))
					.Sum(salary => (decimal?)salary.Salary) ?? 0m,
				UnPaidSalaries = employee.MonthSalaries
					.Where(salary => salary.PaidAt == DateTime.Parse("0001-01-01T00:00:00"))
					.Sum(salary => (decimal?)salary.Salary) ?? 0m
			})
			.ToListAsync();

		var paidSalaries = employeeDtos.Sum(employee => employee.PaidSalaries);
		var unpaidSalaries = employeeDtos.Sum(employee => employee.UnPaidSalaries);

		return new AccountantDto
		{
			CompanyId = accountant.company.Id,
			CompanyName = accountant.company.Name,
			Revenue = revenue,
			YearTax = accountant.YearTax,
			MonthFixedCosts = accountant.MonthFixedCosts,
			PaidSalaries = paidSalaries,
			UnPaidSalaries = unpaidSalaries,
			Employees = employeeDtos
		};
	}

	public Task<List<AccountantModule>> GetAllAsync(CancellationToken cancellationToken = default)
	{
		EnsureSuperuser();
		return _dbContext.AccountantModules.ToListAsync();
	}

	public async Task DeleteAllAsync(CancellationToken cancellationToken = default)
	{
		EnsureSuperuser();
		var modules = await _dbContext.AccountantModules.ToListAsync();
		_dbContext.AccountantModules.RemoveRange(modules);
		await _dbContext.SaveChangesAsync();
	}

	public async Task<List<EmployeeDto>> GetAllEmployeesAsync()
	{
		EnsureSuperuser();
		return await _dbContext.Employees
			.AsNoTracking()
			.Select(e => new EmployeeDto
			{
				Id = e.Id,
				userId = e.userId,
				user = e.user,
				MonthSalaries = e.MonthSalaries.Select(monthSalary => new MonthSalaryDto
				{
					Id = monthSalary.Id,
					SalaryDate = monthSalary.SalaryDate,
					Salary = monthSalary.Salary,
					Deductions = monthSalary.Deductions,
					PaidAt = monthSalary.PaidAt
				}).ToList()
			})
			.ToListAsync();
	}

    public async Task<Employee> CreateEmployeeAsync(CreateEmployeeDto dto)
    {
        EnsureSuperuser();
        if(dto is null) throw new ArgumentException("nullable dto");
        var user = await _dbContext.Users.FirstOrDefaultAsync(u=>u.Id==dto.userId);
        if(user is null) throw new ArgumentException("nullable user");
        var employee = new Employee
        {
            userId = dto.userId,
            user = user
        };
        await _dbContext.Employees.AddAsync(employee);
        await _dbContext.SaveChangesAsync();
        return employee;
    }

    public async Task DeleteAllEmployeesAsync()
	{
		EnsureSuperuser();
		var employees = await _dbContext.Employees.ToListAsync();
		_dbContext.Employees.RemoveRange(employees);
		await _dbContext.SaveChangesAsync();
	}
	public async Task<List<MonthSalaryDto>> GetAllMonthSalariesAsync()
	{
		EnsureSuperuser();
		var monthSalaries = await _dbContext.MonthSalaries.ToListAsync();
		return monthSalaries.Select(monthSalary => new MonthSalaryDto
		{
			Id = monthSalary.Id,
			SalaryDate = monthSalary.SalaryDate,
			Salary = monthSalary.Salary,
			Deductions = monthSalary.Deductions,
			EmployeeId = monthSalary.EmployeeId
		}).ToList();
	}

    public async Task<MonthSalary> CreateMonthSalaryAsync(CreateMonthSalaryDto dto)
    {
        EnsureSuperuser();
        if(dto is null) throw new ArgumentException("nullable dto");
        var employee = await _dbContext.Employees.FirstOrDefaultAsync(e=>e.Id==dto.EmployeeId);
        if(employee is null) throw new ArgumentException("nullable user");
        //DateOnly salaryDate = DateOnly(dto.SalaryDate);
        var monthSalary = new MonthSalary
        {
            SalaryDate = dto.SalaryDate,
            Salary = dto.Salary,
            Deductions = dto.Deductions,
            EmployeeId = dto.EmployeeId,
            Employee = employee
        };
        await _dbContext.MonthSalaries.AddAsync(monthSalary);
        await _dbContext.SaveChangesAsync();
        return monthSalary;
    }


	public void EnsureSuperuser()
	{
		if (!_currentUser.IsSuperAdmin)
			throw new UnauthorizedAccessException("Only a superuser can create or view accountant modules.");
	}
}


