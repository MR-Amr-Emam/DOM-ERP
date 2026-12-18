using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Exception;
using DomCoreERP.Core.Services;
using DomCoreERP.ModulesEntities;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DomCoreERP.Modules.Purchasing;

public sealed class PurchasingOrderService : IPurchasingOrderService
{
	private readonly UserManager<User> _userManager;
	private readonly DomCoreContext _dbContext;
	private readonly ICurrentUserService _currentUser;
	private readonly IActivityLogger _activityLogger;

	public PurchasingOrderService(
		UserManager<User> userManager,
		DomCoreContext dbContext,
		ICurrentUserService currentUser,
		IActivityLogger activityLogger)
	{
		_userManager = userManager ?? throw new ArgumentNullException(nameof(userManager));
		_dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
		_currentUser = currentUser ?? throw new ArgumentNullException(nameof(currentUser));
		_activityLogger = activityLogger ?? throw new ArgumentNullException(nameof(activityLogger));
	}

	public async Task<PurchasingOrder> CreateAsync(CreatePruchasingOrderDto orderDto, CancellationToken cancellationToken = default)
	{
		EnsureSuperuser();
		if (orderDto is null)
			throw new ArgumentNullException(nameof(orderDto));

        var moduleId = await _dbContext.PurchasingModules.Select(module=>module.Id)
        .FirstOrDefaultAsync(
            id=> id==orderDto.CompanyId);
        if(moduleId == Guid.Empty) throw new NotFoundException(nameof(PurchasingModule));

        var order = new PurchasingOrder
        {
            CompanyId = orderDto.CompanyId,
            PurchasingModuleId = moduleId,
            ProductId = orderDto.ProductId,
            Supplier = orderDto.Supplier,
            Price = orderDto.Price,
            Comment = orderDto.Comment,
            PurchaseDate = orderDto.PurchaseDate
        };

		await _dbContext.PurchasingOrders.AddAsync(order, cancellationToken);
		await _dbContext.SaveChangesAsync(cancellationToken);
		return order;
	}

	public async Task<PurchasingOrder> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
	{
		EnsureSuperuser();

		var purchaseOrder = await _dbContext.PurchasingOrders
			.AsNoTracking()
			.FirstOrDefaultAsync(order => order.Id == id, cancellationToken);
		if (purchaseOrder is null)
			throw new KeyNotFoundException($"Purchase order '{id}' was not found.");

		return purchaseOrder;
	}

	public Task<List<PurchasingOrder>> GetAllAsync(CancellationToken cancellationToken = default)
	{
		EnsureSuperuser();
		return _dbContext.PurchasingOrders
			.AsNoTracking()
			.ToListAsync(cancellationToken);
	}

	public async Task DeleteAllAsync(CancellationToken cancellationToken = default)
	{
		EnsureSuperuser();
		var purchaseOrders = await _dbContext.PurchasingOrders.ToListAsync(cancellationToken);
		_dbContext.PurchasingOrders.RemoveRange(purchaseOrders);
		await _dbContext.SaveChangesAsync(cancellationToken);
	}

	public void EnsureSuperuser()
	{
		if (!_currentUser.IsSuperAdmin)
			throw new UnauthorizedAccessException("Only a superuser can create or view purchase orders.");
	}
}
