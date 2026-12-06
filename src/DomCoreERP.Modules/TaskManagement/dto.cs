
using DomCoreERP.Core.Entities;
using DomCoreERP.ModulesEntities;

using Microsoft.AspNetCore.Components.Web;

namespace DomCoreERP.Modules.TaskManagement;

public class CreateTaskManagementDto
{
    public required int Points;
    public required Guid CompanyId;

}

public class TaskManagementDto
{
    public required Guid Id {get; set;}
    public required int Points {get; set;}
    public required Guid CompanyId {get; set;}
    public required string CompanyName {get; set;}
    public required bool IsActive {get; set;}
    public required ICollection<TaskReview> reviews {get; set;} = new List<TaskReview>();
    
}

public class CreateCompanyTaskDto
{
    public required string Title {get; set;}
    public string? Description {get; set;}
    public required Guid UserId {get; set;}
    public required DateOnly TaskDate {get; set;}

}

public class CreateTaskReviewDto
{
    public required DateOnly ReviewDate {get; set;}
    public string? Comment {get; set;}
    public required Guid CompanyTmId {get; set;}
}
