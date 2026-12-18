using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Exception;
using DomCoreERP.Core.Services;
using DomCoreERP.ModulesEntities;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DomCoreERP.Modules.Purchasing;

public interface IPurchasingModuleService
{
	Task<PurchasingModule> CreateAsync(CreatePurchasingDto dto, CancellationToken cancellationToken = default);
	Task<PurchasingModuleDto> GetByIdAsync(Guid id, CancellationToken cancellationToken = default, DateTime date=default);
	Task<List<PurchasingModule>> GetAllAsync(CancellationToken cancellationToken = default);
	Task DeleteAllAsync(CancellationToken cancellationToken = default);
	void EnsureSuperuser();
}
