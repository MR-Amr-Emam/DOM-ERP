using DomCoreERP.Core.Entities;
using DomCoreERP.ModulesEntities;

using Microsoft.AspNetCore.Components.Web;

namespace DomCoreERP.Modules.TaskManagement;

public class TaskManagementDto
{
    public required Guid Id {get; set;}
    public required int Points {get; set;}
    public required Guid CompanyId {get; set;}
    public required string CompanyName {get; set;}
    public required bool IsActive {get; set;}
    public required ICollection<TaskReview> reviews {get; set;} = new List<TaskReview>();
    
}
