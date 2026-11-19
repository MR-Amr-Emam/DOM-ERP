using DomCoreERP.Core.DTOS.ActivityLogs;
using DomCoreERP.Core.DTOS.Invoices;
using DomCoreERP.Core.DTOS.Products;

public class CompanyDashboardDto
{
    public Guid CompanyId { get; set; }
    public string CompanyName { get; set; } = null!;

    public int TotalInvoices { get; set; }
    public decimal TotalSales { get; set; }           // sum of Total
    public decimal TotalCollected { get; set; }       // sum of PaidAmount
    public decimal TotalOutstanding { get; set; }     // sum of RemainingAmount

    public int TotalCustomers { get; set; }
    public int TotalProducts { get; set; }
    public int LowStockCount { get; set; }
    public List<ProductListItemDto> LowStockProducts { get; set; } = new();

    public List<InvoiceListItemDto> RecentInvoices { get; set; } = new();
    public List<ActivityLogDto> RecentActivity { get; set; } = new();
}