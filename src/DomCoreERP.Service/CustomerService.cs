using DomCoreERP.Core;
using DomCoreERP.Core.Constants;
using DomCoreERP.Core.DTOS.Customers;
using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Exception;
using DomCoreERP.Core.Extensions;
using DomCoreERP.Core.Pagination;
using DomCoreERP.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace DomCoreERP.Service;

public class CustomerService : ICustomerService
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly IActivityLogger _activityLogger;


    public CustomerService(IUnitOfWork uow, ICurrentUserService currentUser,IActivityLogger activityLogger)
    {
        _uow = uow;
        _currentUser = currentUser;
        _activityLogger = activityLogger;
    }

    public async Task<PagedResult<CustomerListItemDto>> GetPagedAsync(
        CustomerFilterDto filter, PaginationArg pagination)
    {
        var query = _uow.Context.Set<Customer>().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(c => c.Name.Contains(s) || c.Phone.Contains(s));
        }

        if (filter.IsActive.HasValue)
            query = query.Where(c => c.IsActive == filter.IsActive.Value);

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(c => c.Name)
            .Skip((pagination.PageIndex - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .Select(c => new CustomerListItemDto
            {
                Id = c.Id,
                Name = c.Name,
                Phone = c.Phone,
                Email = c.Email,
                IsActive = c.IsActive,
                CreatedAt = c.CreatedAt,
            })
            .ToListAsync();

        return new PagedResult<CustomerListItemDto>
        {
            Items = items,
            PageIndex = pagination.PageIndex,
            PageSize = pagination.PageSize,
            TotalCount = totalCount,
        };
    }

    public async Task<CustomerDetailDto> GetByIdAsync(Guid id)
    {
        var customer = await _uow.Repository<Customer>().GetByIdAsync(id, asNoTracking: true);
        if (customer is null)
            throw new NotFoundException("Customer not found.");

        return ToDetail(customer);
    }

    public async Task<CustomerDetailDto> CreateAsync(CreateCustomerDto dto)
    {
        var companyId = _currentUser.ResolveCompanyIdForWrite(dto.CompanyId);

        // No uniqueness constraints — spec explicitly allows same name/phone across customers
        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            Name = dto.Name,
            Phone = dto.Phone,
            Email = dto.Email,
            Address = dto.Address,
            Notes = dto.Notes,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
        };

        _uow.Repository<Customer>().Add(customer);
        _activityLogger.Log(
            ActivityActions.Created,
            ActivityEntityTypes.Customer,
            customer.Id,
            $"Created customer '{customer.Name}' ({customer.Phone})",companyId:customer.CompanyId);
        await _uow.CompleteAsync();

        return ToDetail(customer);
    }

    public async Task<CustomerDetailDto> UpdateAsync(Guid id, UpdateCustomerDto dto)
    {
        var customer = await _uow.Repository<Customer>().GetByIdAsync(id);
        if (customer is null)
            throw new NotFoundException("Customer not found.");

        customer.Name = dto.Name;
        customer.Phone = dto.Phone;
        customer.Email = dto.Email;
        customer.Address = dto.Address;
        customer.Notes = dto.Notes;

        _uow.Repository<Customer>().Update(customer);
        _activityLogger.Log(
            ActivityActions.Updated,
            ActivityEntityTypes.Customer,
            customer.Id,
            $"Updated customer '{customer.Name}' ({customer.Phone})",companyId:customer.CompanyId);
        await _uow.CompleteAsync();

        return ToDetail(customer);
    }

    public async Task ActivateAsync(Guid id)
    {
        var customer = await _uow.Repository<Customer>().GetByIdAsync(id);
        if (customer is null)
            throw new NotFoundException("Customer not found.");

        if (customer.IsActive) return;

        customer.IsActive = true;
        _uow.Repository<Customer>().Update(customer);
        _activityLogger.Log(
            ActivityActions.Activated,
            ActivityEntityTypes.Customer,
            customer.Id,
            $"Activated customer '{customer.Name}'",companyId:customer.CompanyId);
        await _uow.CompleteAsync();
    }

    public async Task DeactivateAsync(Guid id)
    {
        var customer = await _uow.Repository<Customer>().GetByIdAsync(id);
        if (customer is null)
            throw new NotFoundException("Customer not found.");

        if (!customer.IsActive) return;

        customer.IsActive = false;
        _uow.Repository<Customer>().Update(customer);
        _activityLogger.Log(
            ActivityActions.Deactivated,
            ActivityEntityTypes.Customer,
            customer.Id,
            $"Deactivated customer '{customer.Name}'",companyId:customer.CompanyId);
        await _uow.CompleteAsync();
    }

    private static CustomerDetailDto ToDetail(Customer c) => new()
    {
        Id = c.Id,
        CompanyId = c.CompanyId,
        Name = c.Name,
        Phone = c.Phone,
        Email = c.Email,
        Address = c.Address,
        Notes = c.Notes,
        IsActive = c.IsActive,
        CreatedAt = c.CreatedAt,
        UpdatedAt = c.UpdatedAt,
    };
}