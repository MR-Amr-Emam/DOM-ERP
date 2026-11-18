using DomCoreERP.Core.Constants;
using DomCoreERP.Core.DTOS.Invoices;
using DomCoreERP.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomCoreERP.API.Controllers;

[ApiController]
[Route("api/invoices")]
[Authorize]
public class InvoicesController : ControllerBase
{
    private readonly IInvoiceService _invoices;
    public InvoicesController(IInvoiceService invoices) => _invoices = invoices;

    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] InvoiceFilterDto filter,
        [FromQuery] PaginationArg pagination)
        => Ok(await _invoices.GetPagedAsync(filter, pagination));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
        => Ok(await _invoices.GetByIdAsync(id));

    // All roles can create drafts (Employees need this)
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateInvoiceDto dto)
    {
        var created = await _invoices.CreateDraftAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] CreateInvoiceDto dto)
        => Ok(await _invoices.UpdateDraftAsync(id, dto));

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _invoices.DeleteDraftAsync(id);
        return NoContent();
    }

    // Issue and cancel also allowed for employees (their core job)
    [HttpPost("{id:guid}/issue")]
    public async Task<IActionResult> Issue(Guid id)
        => Ok(await _invoices.IssueAsync(id));

    [HttpPost("{id:guid}/cancel")]
    [Authorize(Roles = Roles.SuperAdmin + "," + Roles.CompanyAdmin)]
    public async Task<IActionResult> Cancel(Guid id)
        => Ok(await _invoices.CancelAsync(id));
}