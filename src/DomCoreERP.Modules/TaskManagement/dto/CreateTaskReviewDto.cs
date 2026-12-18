using DomCoreERP.Core.Entities;
using DomCoreERP.ModulesEntities;

using Microsoft.AspNetCore.Components.Web;

namespace DomCoreERP.Modules.TaskManagement;

public class CreateTaskReviewDto
{
    public required DateOnly ReviewDate {get; set;}
    public string? Comment {get; set;}
    public required Guid CompanyTmId {get; set;}
}
