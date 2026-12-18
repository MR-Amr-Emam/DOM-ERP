using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Exception;
using DomCoreERP.Core.Services;
using DomCoreERP.ModulesEntities;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DomCoreERP.Modules.Purchasing;

public sealed class PurchasingModuleService : IPurchasingModuleService
{
	private readonly UserManager<User> _userManager;
	private readonly DomCoreContext _dbContext;
	private readonly ICurrentUserService _currentUser;
	private readonly IActivityLogger _activityLogger;

	public PurchasingModuleService(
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

	public async Task<PurchasingModule> CreateAsync(CreatePurchasingDto dto, CancellationToken cancellationToken = default)
	{
		EnsureSuperuser();
		if (dto is null)
			throw new ArgumentNullException(nameof(dto));

		var company = await _dbContext.Companies
			.FirstOrDefaultAsync(c => c.Id == dto.CompanyId, cancellationToken);
		if (company is null)
			throw new KeyNotFoundException($"Company '{dto.CompanyId}' was not found.");

		var module = new PurchasingModule
		{
			Id = company.Id,
			company = company,
			CreatedAt = DateTime.Now
		};

		await _dbContext.PurchasingModules.AddAsync(module, cancellationToken);
		await _dbContext.SaveChangesAsync(cancellationToken);
		return module;
	}

	public async Task<PurchasingModuleDto> GetByIdAsync(Guid id,
        CancellationToken cancellationToken = default,
        DateTime date=default)

	{
		EnsureSuperuser();

		var purchasing = await _dbContext.PurchasingModules
			.AsNoTracking()
			.Where(module => module.Id == id)
			.Select(module => new PurchasingModuleDto
			{
				Id = module.Id,
				CompanyId = module.company.Id,
				CompanyName = module.company.Name,
				CreatedAt = module.CreatedAt,
				TotalCost = module.PurchasingOrders.Where(order=>order.PurchaseDate>date).Sum(order => order.Price),
				Orders = module.PurchasingOrders
                .Where(order => order.PurchaseDate>=date)
                .OrderBy(order => order.PurchaseDate).Select(order => new PurchasingOrderMiniDto
				{
					ProductId = order.ProductId,
					ProductName = order.Product.Name,
					Price = order.Price,
					Supplier = order.Supplier,
					PurchaseDate = order.PurchaseDate
				}).ToList()
			})
			.FirstOrDefaultAsync(cancellationToken);

		if (purchasing is null)
			throw new KeyNotFoundException($"Purchasing module '{id}' was not found.");

		return purchasing;
	}

	public Task<List<PurchasingModule>> GetAllAsync(CancellationToken cancellationToken = default)
	{
		EnsureSuperuser();
		return _dbContext.PurchasingModules
			.AsNoTracking()
			.ToListAsync(cancellationToken);
	}

	public async Task DeleteAllAsync(CancellationToken cancellationToken = default)
	{
		EnsureSuperuser();
		var modules = await _dbContext.PurchasingModules.ToListAsync(cancellationToken);
		_dbContext.PurchasingModules.RemoveRange(modules);
		await _dbContext.SaveChangesAsync(cancellationToken);
	}

	public void EnsureSuperuser()
	{
		if (!_currentUser.IsSuperAdmin)
			throw new UnauthorizedAccessException("Only a superuser can create or view purchasing modules.");
	}
}
