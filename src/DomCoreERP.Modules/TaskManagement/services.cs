using DomCoreERP.ModulesEntities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Win32;

namespace DomCoreERP.Modules.TaskManagement;

public interface ITaskManagementModuleService
{
	Task<TaskManagementModule> CreateAsync(CreateTaskManagementDto dto, CancellationToken cancellationToken = default);
	Task<List<TaskManagementModule>> GetAllAsync(CancellationToken cancellationToken = default);
	Task<TaskManagementDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task DeleteAllAsync(CancellationToken cancellationToken = default);
	Task<List<CompanyTask>> GetAllCompanyTasksAsync(CancellationToken cancellationToken = default);
    Task<CompanyTask> CreateCompanyTaskAsync(CreateCompanyTaskDto task, CancellationToken cancellationToken = default);
	Task<List<TaskReview>> GetAllTaskReviewsAsync(CancellationToken cancellationToken = default);
	Task<TaskReview> CreateTaskReviewAsync(CreateTaskReviewDto task, CancellationToken cancellationToken = default);
	
}

[Authorize(Roles = "SuperAdmin")]
public sealed class TaskManagementModuleService : ITaskManagementModuleService
{
	private readonly DomCoreContext _dbContext;

	public TaskManagementModuleService(DomCoreContext dbContext)
	{
		_dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
	}

	public async Task<TaskManagementModule> CreateAsync(
		CreateTaskManagementDto dto,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(dto);

		var company = await _dbContext.Companies
			.FirstOrDefaultAsync(company => company.Id == dto.CompanyId, cancellationToken);
		if (company is null)
			throw new KeyNotFoundException($"Company '{dto.CompanyId}' was not found.");

		var module = new TaskManagementModule
		{
            points = dto.Points,
			companyId = company.Id,
			company = company
		};

		await _dbContext.TaskManagementModules.AddAsync(module, cancellationToken);
		await _dbContext.SaveChangesAsync(cancellationToken);
		return module;
	}

	public Task<List<TaskManagementModule>> GetAllAsync(CancellationToken cancellationToken = default)
	{
		return _dbContext.TaskManagementModules
            .Include(tm=>tm.company)
			.AsNoTracking()
			.ToListAsync(cancellationToken);
	}

	public async Task<TaskManagementDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
	{
		return await _dbContext.TaskManagementModules
			.AsNoTracking()
			.Where(module => module.Id == id)
			.Select(module => new TaskManagementDto
			{
				Id = module.Id,
				Points = module.points,
				CompanyId = module.companyId,
				IsActive = module.IsActive,
				CompanyName = module.company.Name,
				reviews = module.TaskReviews.ToList()
			})
			.FirstOrDefaultAsync(cancellationToken)
			?? throw new KeyNotFoundException($"Task management module '{id}' was not found.");
	}

	public async Task DeleteAllAsync(CancellationToken cancellationToken = default)
	{
		var modules = await _dbContext.TaskManagementModules.ToListAsync(cancellationToken);
		_dbContext.TaskManagementModules.RemoveRange(modules);
		await _dbContext.SaveChangesAsync(cancellationToken);
	}

	public Task<List<CompanyTask>> GetAllCompanyTasksAsync(CancellationToken cancellationToken = default)
	{
		return _dbContext.CompanyTasks
			.AsNoTracking()
			.ToListAsync(cancellationToken);
	}

	public async Task<CompanyTask> CreateCompanyTaskAsync(
		CreateCompanyTaskDto dto,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(dto);

		var companyTaskData = await (
			from user in _dbContext.Users
			where user.Id == dto.UserId
			join module in _dbContext.TaskManagementModules
				on user.CompanyId equals module.companyId into modules
			from module in modules.DefaultIfEmpty()
			select new { user, module })
			.SingleOrDefaultAsync(cancellationToken)
			?? throw new KeyNotFoundException($"User '{dto.UserId}' was not found.");

		if (companyTaskData.module is null)
			throw new KeyNotFoundException($"Task management module for user '{dto.UserId}' was not found.");

		var task = new CompanyTask
		{
			Title = dto.Title,
			Description = dto.Description,
            TaskDate = dto.TaskDate,
			UserId = companyTaskData.user.Id,
			User = companyTaskData.user,
			CompanyTmId = companyTaskData.module.Id,
			CompanyTm = companyTaskData.module,
		};

		await _dbContext.CompanyTasks.AddAsync(task, cancellationToken);
		await _dbContext.SaveChangesAsync(cancellationToken);
		return task;
	}

	public  Task<List<TaskReview>> GetAllTaskReviewsAsync(CancellationToken cancellationToken = default)
	{
		return _dbContext.TaskReviews
		        .AsNoTracking()
		        .ToListAsync(cancellationToken);
	}

	public async Task<TaskReview> CreateTaskReviewAsync(
		CreateTaskReviewDto dto,
		CancellationToken cancellationToken = default)
	{
		ArgumentNullException.ThrowIfNull(dto);
        var companyTm = await _dbContext.TaskManagementModules.SingleOrDefaultAsync(tm=>tm.Id==dto.CompanyTmId)
        ?? throw new KeyNotFoundException($"Task management module with Id '{dto.CompanyTmId}' was not found.");
        
        var review = new TaskReview
        {
            ReviewDate = dto.ReviewDate,
            Comment = dto.Comment,
            CompanyTmId = dto.CompanyTmId,
            CompanyTm = companyTm
        };
		review.Score = await CalculateReviewScoreAsync(review, cancellationToken);

		await _dbContext.TaskReviews.AddAsync(review, cancellationToken);
		await _dbContext.SaveChangesAsync(cancellationToken);
		return review;
	}

    private async Task<decimal> CalculateReviewScoreAsync(
		TaskReview review,
		CancellationToken cancellationToken = default)
    {
        var tasks = await _dbContext.CompanyTasks
			.Where(task => task.CompanyTmId == review.CompanyTmId &&
				task.TaskDate == review.ReviewDate)
			.ToListAsync(cancellationToken);

		if (tasks.Count == 0)
			return 0m;

		var completedTasks = tasks.Count(task => task.IsCompleted);
		return (decimal)completedTasks / tasks.Count;

    }
}

