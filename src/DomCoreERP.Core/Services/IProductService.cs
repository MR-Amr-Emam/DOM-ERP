using DomCoreERP.Core.DTOS.Products;
using DomCoreERP.Core.Pagination;

namespace DomCoreERP.Core.Services;

public interface IProductService
{
    Task<PagedResult<ProductListItemDto>> GetPagedAsync(ProductFilterDto filter, PaginationArg pagination);
    Task<ProductDetailDto> GetByIdAsync(Guid id);
    Task<ProductDetailDto> CreateAsync(CreateProductDto dto);
    Task<ProductDetailDto> UpdateAsync(Guid id, UpdateProductDto dto);
    Task ActivateAsync(Guid id);
    Task DeactivateAsync(Guid id);
}