using DomCoreERP.Core.Entities;
using DomCoreERP.ModulesEntities;

namespace DomCoreERP.Modules.Accountant;

public class CreateAccountantDto
{
	public int Id { get; set; }
	public required Guid CompanyId { get; set; }
	public decimal Sales { get; set; }
}
