namespace DomCoreERP.Modules.Purchasing;

public class PurchasingOrderMiniDto
{
    public Guid ProductId {get; set;}
    public string ProductName {get; set;}
    public string Supplier {get; set;}
    public decimal Price {get; set;}
    public DateTime PurchaseDate {get; set;}
}
