using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Entities.Core;

namespace DomCoreERP.ModulesEntities;


public class TaskType
{
    public string daily = "DAILY";
    public string monthly = "MONTHLY";

}


public class TaskManagementModule:Module
{
    public ICollection<TaskReview> TaskReviews {get; set;} = new List<TaskReview>();
    public ICollection<CompanyTask> CompanyTasks {get; set;} = new List<CompanyTask>();
}


public class CompanyTask:BaseEntity
{
    public required string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public Guid UserId { get; set; }
    public required User User {get; set;}
    public DateOnly TaskDate {get; set;}
    public Guid CompanyTmId {get; set;}
    public required TaskManagementModule CompanyTm {get; set;}
    public DateTime? CompletedAt { get; set; }
    public bool IsCompleted { get; set; }
}

public class TaskReview : BaseEntity
{
    public decimal Score {get; set;}
    public DateOnly ReviewDate {get;set;}
    public string? Comment {get; set;}
    public Guid CompanyTmId {get; set;}
    public required TaskManagementModule CompanyTm {get; set;}
}
