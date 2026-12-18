using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Entities.Core;

namespace DomCoreERP.ModulesEntities;

public class TaskManagementModule : Module, ICompanyTenancy
{
    public ICollection<TaskReview> TaskReviews { get; set; } = new List<TaskReview>();
    public ICollection<CompanyTask> CompanyTasks { get; set; } = new List<CompanyTask>();
}
