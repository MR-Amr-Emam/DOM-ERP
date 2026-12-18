namespace DomCoreERP.Modules.Purchasing;

public class PurchasingModuleDto
{
	public Guid Id { get; set; }
	public Guid CompanyId { get; set; }
	public required string CompanyName { get; set; }
	public DateTime CreatedAt { get; set; }
    public decimal TotalCost {get; set;}
    public ICollection<PurchasingOrderMiniDto> Orders {get; set;}
}
