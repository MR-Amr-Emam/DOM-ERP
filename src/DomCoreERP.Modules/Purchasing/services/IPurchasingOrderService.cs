using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Exception;
using DomCoreERP.Core.Services;
using DomCoreERP.ModulesEntities;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DomCoreERP.Modules.Purchasing;

public interface IPurchasingOrderService
{
	Task<PurchasingOrder> CreateAsync(CreatePruchasingOrderDto OrderDto, CancellationToken cancellationToken = default);
	Task<PurchasingOrder> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
	Task<List<PurchasingOrder>> GetAllAsync(CancellationToken cancellationToken = default);
	Task DeleteAllAsync(CancellationToken cancellationToken = default);
	void EnsureSuperuser();
}
