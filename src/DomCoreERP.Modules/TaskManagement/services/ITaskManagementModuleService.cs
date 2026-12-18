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
