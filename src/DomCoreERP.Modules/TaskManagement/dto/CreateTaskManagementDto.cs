using DomCoreERP.Core.Entities;
using DomCoreERP.ModulesEntities;

using Microsoft.AspNetCore.Components.Web;

namespace DomCoreERP.Modules.TaskManagement;

public class CreateTaskManagementDto
{
    public required int Points;
    public required Guid CompanyId;

}
