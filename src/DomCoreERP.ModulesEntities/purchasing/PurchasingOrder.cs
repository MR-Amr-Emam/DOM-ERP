namespace DomCoreERP.ModulesEntities;

using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Entities.Core;

public class PurchasingOrder : BaseEntity, ICompanyTenancy
{
    public Guid CompanyId { get; set; }
    public Guid PurchasingModuleId { get; set; }
    public PurchasingModule PurchasingModule { get; set; }
    public Guid ProductId { get; set; }
    public Product Product { get; set; }
    public string Supplier { get; set; }
    public decimal Price { get; set; }
    public DateTime PurchaseDate { get; set; }
    public string Comment { get; set; }
}
