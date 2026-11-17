using DomCoreERP.Core.Constants;
using DomCoreERP.Core.DTOS.Products;
using DomCoreERP.Core.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DomCoreERP.API.Controllers;

[ApiController]
[Route("api/products")]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly IProductService _products;
    public ProductsController(IProductService products) => _products = products;

    // Any authenticated user — Employees view products
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ProductFilterDto filter, [FromQuery] PaginationArg pagination)
        => Ok(await _products.GetPagedAsync(filter, pagination));

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
        => Ok(await _products.GetByIdAsync(id));

    // CompanyAdmin + SuperAdmin only
    [HttpPost]
    [Authorize(Roles = Roles.SuperAdmin + "," + Roles.CompanyAdmin)]
    public async Task<IActionResult> Create([FromBody] CreateProductDto dto)
    {
        var created = await _products.CreateAsync(dto);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = Roles.SuperAdmin + "," + Roles.CompanyAdmin)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateProductDto dto)
        => Ok(await _products.UpdateAsync(id, dto));

    [HttpPatch("{id:guid}/activate")]
    [Authorize(Roles = Roles.SuperAdmin + "," + Roles.CompanyAdmin)]
    public async Task<IActionResult> Activate(Guid id)
    {
        await _products.ActivateAsync(id);
        return NoContent();
    }

    [HttpPatch("{id:guid}/deactivate")]
    [Authorize(Roles = Roles.SuperAdmin + "," + Roles.CompanyAdmin)]
    public async Task<IActionResult> Deactivate(Guid id)
    {
        await _products.DeactivateAsync(id);
        return NoContent();
    }
}