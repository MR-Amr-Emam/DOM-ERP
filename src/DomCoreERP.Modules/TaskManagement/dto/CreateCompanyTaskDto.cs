using DomCoreERP.Core.Entities;
using DomCoreERP.ModulesEntities;

using Microsoft.AspNetCore.Components.Web;

namespace DomCoreERP.Modules.TaskManagement;

public class CreateCompanyTaskDto
{
    public required string Title {get; set;}
    public string? Description {get; set;}
    public required Guid UserId {get; set;}
    public required DateOnly TaskDate {get; set;}

}
