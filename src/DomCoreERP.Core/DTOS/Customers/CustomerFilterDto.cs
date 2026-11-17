namespace DomCoreERP.Core.DTOS.Customers;

public class CustomerFilterDto
{
    public string? Search { get; set; }       // matches Name or Phone
    public bool? IsActive { get; set; }
}