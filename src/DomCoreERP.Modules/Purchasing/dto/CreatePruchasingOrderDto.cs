namespace DomCoreERP.Modules.Purchasing;

public class CreatePruchasingOrderDto
{
    public Guid CompanyId {get; set;}
    public Guid ProductId {get; set;}
    public string Supplier {get; set;}
    public decimal Price {get; set;}
    public string Comment {get; set;}
    public DateTime PurchaseDate {get; set;}
}
