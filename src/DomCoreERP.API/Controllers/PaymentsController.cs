using DomCoreERP.Core.Constants;
using DomCoreERP.Core.DTOS.Payments;
using DomCoreERP.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomCoreERP.API.Controllers;

[ApiController]
[Route("api/payments")]
[Authorize]
public class PaymentsController : ControllerBase
{
    private readonly IPaymentService _payments;
    public PaymentsController(IPaymentService payments) => _payments = payments;

    // Any authenticated user — employees view their shift's payments
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] PaymentFilterDto filter,
        [FromQuery] PaginationArg pagination)
        => Ok(await _payments.GetPagedAsync(filter, pagination));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
        => Ok(await _payments.GetByIdAsync(id));

    // All roles can record — employees are the ones at the counter taking cash
    [HttpPost]
    public async Task<IActionResult> Record([FromBody] CreatePaymentDto dto)
    {
        var created = await _payments.RecordAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}