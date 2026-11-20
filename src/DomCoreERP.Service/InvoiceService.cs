using DomCoreERP.Core;
using DomCoreERP.Core.Constants;
using DomCoreERP.Core.DTOS.Invoices;
using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Enums;
using DomCoreERP.Core.Exception;
using DomCoreERP.Core.Extensions;
using DomCoreERP.Core.Pagination;
using DomCoreERP.Core.Services;
using Microsoft.EntityFrameworkCore;

namespace DomCoreERP.Service;

public class InvoiceService : IInvoiceService
{
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUserService _currentUser;
    private readonly IRetryService _retry;
    private readonly IActivityLogger _activityLogger;  

    public InvoiceService(
        IUnitOfWork uow,
        ICurrentUserService currentUser,
        IRetryService retry,
        IActivityLogger activityLogger)
    {
        _uow = uow;
        _currentUser = currentUser;
        _retry = retry;
        _activityLogger = activityLogger;
    }

    // ─────────────────────────────────────────────────────────────
    // LIST
    // ─────────────────────────────────────────────────────────────
    public async Task<PagedResult<InvoiceListItemDto>> GetPagedAsync(
        InvoiceFilterDto filter, PaginationArg pagination)
    {
        var query = _uow.Context.Set<Invoice>().AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search.Trim();
            query = query.Where(i =>
                i.InvoiceNumber.Contains(s) ||
                i.Customer.Name.Contains(s));
        }

        if (filter.Status.HasValue)
            query = query.Where(i => i.Status == filter.Status.Value);

        if (filter.CustomerId.HasValue)
            query = query.Where(i => i.CustomerId == filter.CustomerId.Value);

        if (filter.DateFrom.HasValue)
            query = query.Where(i => i.InvoiceDate >= filter.DateFrom.Value);

        if (filter.DateTo.HasValue)
            query = query.Where(i => i.InvoiceDate <= filter.DateTo.Value);

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(i => i.InvoiceDate)
            .Skip((pagination.PageIndex - 1) * pagination.PageSize)
            .Take(pagination.PageSize)
            .Select(i => new InvoiceListItemDto
            {
                Id = i.Id,
                InvoiceNumber = i.InvoiceNumber,
                InvoiceDate = i.InvoiceDate,
                CustomerId = i.CustomerId,
                CustomerName = i.Customer.Name,
                Total = i.Total,
                PaidAmount = i.PaidAmount,
                RemainingAmount = i.RemainingAmount,
                Status = i.Status,
                ItemCount = i.Items.Count,
                CreatedAt = i.CreatedAt,
            })
            .ToListAsync();

        return new PagedResult<InvoiceListItemDto>
        {
            Items = items,
            PageIndex = pagination.PageIndex,
            PageSize = pagination.PageSize,
            TotalCount = totalCount,
        };
    }

    // ─────────────────────────────────────────────────────────────
    // GET BY ID
    // ─────────────────────────────────────────────────────────────
    public async Task<InvoiceDetailDto> GetByIdAsync(Guid id)
    {
        var invoice = await _uow.Repository<Invoice>().GetByIdAsync(id, true, i => i.Items,
            i => i.Customer, i => i.CreatedByUser);
        
        if (invoice is null)
            throw new NotFoundException("Invoice not found.");

        return ToDetail(invoice);
    }

    // ─────────────────────────────────────────────────────────────
    // CREATE DRAFT
    // ─────────────────────────────────────────────────────────────
public async Task<InvoiceDetailDto> CreateDraftAsync(CreateInvoiceDto dto)
{
    if (dto.Items is null || dto.Items.Count == 0)
        throw new ApiException("Invoice must contain at least one item.", 400);

    Guid companyId = _currentUser.ResolveCompanyIdForWrite(dto.CompanyId);

    // ── 1. Validate Customer & Products ONCE (no need to re-run on invoice# retry) ──
    Customer? customer = await _uow.Context.Set<Customer>()
        .AsNoTracking()
        .FirstOrDefaultAsync(c => c.Id == dto.CustomerId && c.CompanyId == companyId);

    if (customer is null)
        throw new NotFoundException("Customer not found.");
    if (!customer.IsActive)
        throw new ApiException("Cannot create an invoice for an inactive customer.", 400);
    
    var createdByName = await _uow.Context.Set<User>()
        .AsNoTracking()
        .Where(u => u.Id == _currentUser.UserId)
        .Select(u => u.FullName)
        .FirstOrDefaultAsync() ?? string.Empty;

    List<Guid> productIds = dto.Items.Select(x => x.ProductId).Distinct().ToList();
    Dictionary<Guid, Product> products = await _uow.Context.Set<Product>()
        .AsNoTracking()
        .Where(p => p.CompanyId == companyId && productIds.Contains(p.Id))
        .ToDictionaryAsync(p => p.Id);

    Dictionary<Guid, decimal> requestedByProduct = dto.Items
        .GroupBy(x => x.ProductId)
        .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

    foreach ((Guid productId, decimal totalQty) in requestedByProduct)
    {
        if (!products.TryGetValue(productId, out Product? product))
            throw new NotFoundException($"Product {productId} not found.");
        if (!product.IsActive)
            throw new ApiException($"Product '{product.Name}' is inactive.", 400);
        if (product.CurrentStock < totalQty)
            throw new ApiException(
                $"Insufficient stock for '{product.Name}': available {product.CurrentStock}, requested {totalQty}.", 400);
    }

    // ── 2. Build items & totals in memory ──
    DateTime now = DateTime.UtcNow;
    decimal subtotal = 0m;
    List<InvoiceItem> items = new List<InvoiceItem>(dto.Items.Count);

    foreach (CreateInvoiceItemDto itemDto in dto.Items)
    {
        Product product = products[itemDto.ProductId];
        decimal lineTotal = Math.Round(product.SellingPrice * itemDto.Quantity, 2, MidpointRounding.AwayFromZero);
        subtotal += lineTotal;

        items.Add(new InvoiceItem
        {
            Id = Guid.NewGuid(),
            ProductId = product.Id,
            ProductName = product.Name,
            ProductCode = product.SKU,
            UnitPrice = product.SellingPrice,
            Quantity = itemDto.Quantity,
            LineTotal = lineTotal,
            CreatedAt = now,
        });
    }

    if (dto.Discount > subtotal)
        throw new ApiException($"Discount ({dto.Discount}) cannot exceed subtotal ({subtotal}).", 400);

    decimal total = Math.Round(subtotal - dto.Discount + dto.Tax, 2, MidpointRounding.AwayFromZero);

    // ── 3. Retry ONLY the invoice number generation + insert on unique key collision ──
    return await _retry.ExecuteOnConflictAsync(async () =>
    {
        _uow.Context.ChangeTracker.Clear();

        string invoiceNumber = await GenerateInvoiceNumberAsync(companyId);

        Invoice invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            InvoiceNumber = invoiceNumber,
            CustomerId = customer.Id,
            InvoiceDate = now,
            Subtotal = subtotal,
            Discount = dto.Discount,
            Tax = dto.Tax,
            Total = total,
            PaidAmount = 0m,
            RemainingAmount = total,
            Status = InvoiceStatus.Draft,
            Notes = dto.Notes,
            CreatedBy = _currentUser.UserId!.Value,
            CreatedAt = now,
            Items = items,
        };

        _uow.Repository<Invoice>().Add(invoice);

        _activityLogger.Log(                                                              
        ActivityActions.Created,
        ActivityEntityTypes.Invoice,
        invoice.Id,
        $"Created draft {invoice.InvoiceNumber} for '{customer.Name}' (Total: {total:N2})",
        companyId:invoice.CompanyId);

        await _uow.CompleteAsync();

        invoice.Customer = customer;
        return ToDetail(invoice,createdByName);
    });
}
    // ─────────────────────────────────────────────────────────────
    // UPDATE DRAFT
    // ─────────────────────────────────────────────────────────────
   public async Task<InvoiceDetailDto> UpdateDraftAsync(Guid id, CreateInvoiceDto dto)
{
    var invoice = await _uow.Context.Set<Invoice>()
        .Include(i => i.Items)
        .FirstOrDefaultAsync(i => i.Id == id);

    if (invoice is null)
        throw new NotFoundException("Invoice not found.");

    if (invoice.Status != InvoiceStatus.Draft)
        throw new ConflictException("Only Draft invoices can be updated.");

    // 1. Validate Customer (ensure same company as the invoice)
    var customer = await _uow.Context.Set<Customer>()
        .AsNoTracking()
        .FirstOrDefaultAsync(c => c.Id == dto.CustomerId && c.CompanyId == invoice.CompanyId);

    if (customer is null)
        throw new NotFoundException("Customer not found.");
    if (!customer.IsActive)
        throw new ApiException("Cannot assign an inactive customer.", 400);
    
    var createdByName = await _uow.Context.Set<User>()
        .AsNoTracking()
        .Where(u => u.Id == invoice.CreatedBy)
        .Select(u => u.FullName)
        .FirstOrDefaultAsync() ?? string.Empty;

    // 2. Fetch all products in 1 query (scoped to invoice's company)
    var productIds = dto.Items.Select(x => x.ProductId).Distinct().ToList();
    var products = await _uow.Context.Set<Product>()
        .AsNoTracking()
        .Where(p => p.CompanyId == invoice.CompanyId && productIds.Contains(p.Id))
        .ToDictionaryAsync(p => p.Id);

    // 3. Validate combined stock per product
    var requestedByProduct = dto.Items
        .GroupBy(x => x.ProductId)
        .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

    foreach (var (productId, totalQty) in requestedByProduct)
    {
        if (!products.TryGetValue(productId, out var product))
            throw new NotFoundException($"Product {productId} not found.");
        if (!product.IsActive)
            throw new ApiException($"Product '{product.Name}' is inactive.", 400);
        if (product.CurrentStock < totalQty)
            throw new ApiException(
                $"Insufficient stock for '{product.Name}': available {product.CurrentStock}, requested {totalQty}.", 400);
    }

    // 4. Remove old items & explicitly mark new items as Added
    _uow.Context.Set<InvoiceItem>().RemoveRange(invoice.Items);

    decimal subtotal = 0m;
    var newItems = new List<InvoiceItem>(dto.Items.Count);
    var now = DateTime.UtcNow;

    foreach (var itemDto in dto.Items)
    {
        var product = products[itemDto.ProductId];
        var lineTotal = Math.Round(product.SellingPrice * itemDto.Quantity, 2, MidpointRounding.AwayFromZero);
        subtotal += lineTotal;

        newItems.Add(new InvoiceItem
        {
            Id = Guid.NewGuid(),
            InvoiceId = invoice.Id,
            ProductId = product.Id,
            ProductName = product.Name,
            ProductCode = product.SKU,
            UnitPrice = product.SellingPrice,
            Quantity = itemDto.Quantity,
            LineTotal = lineTotal,
            CreatedAt = now,
        });
    }

    if (dto.Discount > subtotal)
        throw new ApiException($"Discount ({dto.Discount}) cannot exceed subtotal ({subtotal}).", 400);

    var total = Math.Round(subtotal - dto.Discount + dto.Tax, 2, MidpointRounding.AwayFromZero);
    if (total < invoice.PaidAmount)
        throw new ApiException($"Total ({total}) cannot be less than already paid amount ({invoice.PaidAmount}).", 400);

    // 5. Update scalar fields (do NOT call .Update(invoice) — it is already tracked!)
    invoice.CustomerId = customer.Id;
    invoice.Subtotal = subtotal;
    invoice.Discount = dto.Discount;
    invoice.Tax = dto.Tax;
    invoice.Total = total;
    invoice.RemainingAmount = total - invoice.PaidAmount;
    invoice.Notes = dto.Notes;
    invoice.UpdatedAt = DateTime.UtcNow;

    _activityLogger.Log(                                                              
    ActivityActions.Updated,
    ActivityEntityTypes.Invoice,
    invoice.Id,
    $"Updated draft {invoice.InvoiceNumber} (Total: {total:N2})",companyId:invoice.CompanyId);


    await _uow.Context.Set<InvoiceItem>().AddRangeAsync(newItems);
    await _uow.CompleteAsync();

    // Map in-memory without an extra DB round-trip
    invoice.Customer = customer;
    invoice.Items = newItems;
    // don't add a SaveChangesAsync after this point in this method.
    // because EF will try to add the newItems again ,
    // we can use  _uow.Context.Entry(invoice).State = EntityState.Detached;   // stops tracking
    return ToDetail(invoice,createdByName);
}
    // ─────────────────────────────────────────────────────────────
    // DELETE DRAFT
    // ─────────────────────────────────────────────────────────────
    public async Task DeleteDraftAsync(Guid id)
    {
        var invoice = await _uow.Repository<Invoice>().GetByIdAsync(id);
        if (invoice is null)
            throw new NotFoundException("Invoice not found.");

        if (invoice.Status != InvoiceStatus.Draft)
            throw new ConflictException(
                "Only Draft invoices can be deleted. Use cancel for issued invoices.");

        // Items cascade-delete with the invoice (FK Cascade)
        _uow.Repository<Invoice>().DeletePermanently(invoice);

        _activityLogger.Log(                                                             
    ActivityActions.Deleted,
    ActivityEntityTypes.Invoice,
    invoice.Id,
    $"Deleted draft {invoice.InvoiceNumber}",companyId:invoice.CompanyId);


        await _uow.CompleteAsync();
    }

    // ─────────────────────────────────────────────────────────────
    // ISSUE  ── the atomic stock deduction
    // ─────────────────────────────────────────────────────────────
public async Task<InvoiceDetailDto> IssueAsync(Guid id)
{
    var invoiceId = await _retry.ExecuteOnConflictAsync(async () =>
    {
        _uow.Context.ChangeTracker.Clear();

        var invoice = await _uow.Context.Set<Invoice>()
            .Include(i => i.Items)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (invoice is null)
            throw new NotFoundException("Invoice not found.");
        if (invoice.Status != InvoiceStatus.Draft)
            throw new ConflictException("Only Draft invoices can be issued.");
        if (invoice.Items.Count == 0)
            throw new ApiException("Cannot issue an invoice with no items.", 400);

        // ── ALL products in ONE query — TRACKED (for CurrentStock + RowVersion) ──
        var productIds = invoice.Items.Select(x => x.ProductId).Distinct().ToList();
        var products = await _uow.Context.Set<Product>()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        // ── Validate active status & COMBINED quantity per product ──
        var requestedByProduct = invoice.Items
            .GroupBy(x => x.ProductId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Quantity));

        foreach (var (productId, totalQty) in requestedByProduct)
        {
            if (!products.TryGetValue(productId, out var product))
                throw new NotFoundException($"Product {productId} no longer exists.");
            if (!product.IsActive)
                throw new ApiException($"Product '{product.Name}' is inactive.", 400);
            if (product.CurrentStock < totalQty)
                throw new ApiException(
                    $"Insufficient stock for '{product.Name}': available {product.CurrentStock}, needed {totalQty}.", 400);
        }

        // ── Deduct stock + movements ──
        var now = DateTime.UtcNow;
        var userId = _currentUser.UserId!.Value;

        foreach (var item in invoice.Items)
        {
            var product = products[item.ProductId];
            var previous = product.CurrentStock;
            product.CurrentStock -= item.Quantity;

            _uow.Repository<InventoryMovement>().Add(new InventoryMovement
            {
                Id = Guid.NewGuid(),
                CompanyId = product.CompanyId,
                ProductId = product.Id,
                MovementType = InventoryMovementType.Sale,
                Quantity = -item.Quantity,
                PreviousStock = previous,
                NewStock = product.CurrentStock,
                ReferenceType = "Invoice",
                ReferenceId = invoice.Id,
                CreatedBy = userId,
                CreatedAt = now,
            });
        }

        invoice.Status = InvoiceStatus.Issued;

        _activityLogger.Log(                                                        
        ActivityActions.Issued,
        ActivityEntityTypes.Invoice,
        invoice.Id,
        $"Issued {invoice.InvoiceNumber} (Total: {invoice.Total:N2})",companyId:invoice.CompanyId);


        await _uow.CompleteAsync();

        return invoice.Id;
    });

    return await GetByIdAsync(invoiceId);
}    // ─────────────────────────────────────────────────────────────
    // CANCEL  ── restore stock
    // ─────────────────────────────────────────────────────────────
public async Task<InvoiceDetailDto> CancelAsync(Guid id)
{
    var invoiceId = await _retry.ExecuteOnConflictAsync(async () =>
    {
        _uow.Context.ChangeTracker.Clear();

        var invoice = await _uow.Context.Set<Invoice>()
            .Include(i => i.Items)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (invoice is null)
            throw new NotFoundException("Invoice not found.");

        if (invoice.Status == InvoiceStatus.Cancelled)
            return invoice.Id;

        if (invoice.Status == InvoiceStatus.Draft)
            throw new ConflictException("Draft invoices cannot be cancelled. Delete them instead.");

        if (invoice.PaidAmount > 0)
            throw new ConflictException(
                "Cannot cancel an invoice with recorded payments. Refund payments first.");

        // ── ALL products in ONE query — TRACKED ──
        var productIds = invoice.Items.Select(x => x.ProductId).Distinct().ToList();
        var products = await _uow.Context.Set<Product>()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        // ── Restore stock + movements ──
        var now = DateTime.UtcNow;
        var userId = _currentUser.UserId!.Value;

        foreach (var item in invoice.Items)
        {
            if (!products.TryGetValue(item.ProductId, out var product))
                continue;

            var previous = product.CurrentStock;
            product.CurrentStock += item.Quantity;

            _uow.Repository<InventoryMovement>().Add(new InventoryMovement
            {
                Id = Guid.NewGuid(),
                CompanyId = product.CompanyId,
                ProductId = product.Id,
                MovementType = InventoryMovementType.CancellationRestore,
                Quantity = item.Quantity,
                PreviousStock = previous,
                NewStock = product.CurrentStock,
                ReferenceType = "Invoice",
                ReferenceId = invoice.Id,
                Notes = $"Restored from cancelled invoice {invoice.InvoiceNumber}",
                CreatedBy = userId,
                CreatedAt = now,
            });
        }

        invoice.Status = InvoiceStatus.Cancelled;

        _activityLogger.Log(                                                              
    ActivityActions.Cancelled,
    ActivityEntityTypes.Invoice,
    invoice.Id,
    $"Cancelled {invoice.InvoiceNumber} (Total: {invoice.Total:N2}). Stock restored.",companyId:invoice.CompanyId);


        await _uow.CompleteAsync();

        return invoice.Id;
    });

    return await GetByIdAsync(invoiceId);
}    // ─────────────────────────────────────────────────────────────
    // Helpers
    // ─────────────────────────────────────────────────────────────
    private async Task<string> GenerateInvoiceNumberAsync(Guid companyId)
    {
        var year = DateTime.UtcNow.Year;
        var prefix = $"INV-{year}-";

        var last = await _uow.Context.Set<Invoice>()
            .AsNoTracking()
            .Where(i => i.CompanyId == companyId && i.InvoiceNumber.StartsWith(prefix))
            .OrderByDescending(i => i.InvoiceNumber.Length)   // ← length first
            .ThenByDescending(i => i.InvoiceNumber)           // ← then alpha within same length
            .Select(i => i.InvoiceNumber)
            .FirstOrDefaultAsync();

        var next = last is null
            ? 1
            : int.Parse(last.Substring(prefix.Length)) + 1;

        return $"{prefix}{next:D4}";
    }

    private static InvoiceDetailDto ToDetail(Invoice invoice, string? createdByName = null)
    {
        return new InvoiceDetailDto
        {
            Id = invoice.Id,
            CompanyId = invoice.CompanyId,
            InvoiceNumber = invoice.InvoiceNumber,
            InvoiceDate = invoice.InvoiceDate,
            CustomerId = invoice.CustomerId,
            CustomerName = invoice.Customer?.Name ?? string.Empty,
            CustomerPhone = invoice.Customer?.Phone ?? string.Empty,
            Items = invoice.Items.Select(it => new InvoiceItemDto
            {
                Id = it.Id,
                ProductId = it.ProductId,
                ProductName = it.ProductName,
                ProductCode = it.ProductCode,
                UnitPrice = it.UnitPrice,
                Quantity = it.Quantity,
                LineTotal = it.LineTotal,
            }).ToList(),
            Subtotal = invoice.Subtotal,
            Discount = invoice.Discount,
            Tax = invoice.Tax,
            Total = invoice.Total,
            PaidAmount = invoice.PaidAmount,
            RemainingAmount = invoice.RemainingAmount,
            Status = invoice.Status,
            Notes = invoice.Notes,
            CreatedBy = invoice.CreatedBy,
            // Fallback chain: explicit param > nav property > empty
            CreatedByName = createdByName ?? invoice.CreatedByUser?.FullName ?? string.Empty,
            CreatedAt = invoice.CreatedAt,
            UpdatedAt = invoice.UpdatedAt,
        };
    }
}