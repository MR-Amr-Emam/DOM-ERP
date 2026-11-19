public class EmployeeDashboardDto
{
    public int TotalProducts { get; set; }
    public int LowStockCount { get; set; }
    public List<ProductListItemDto> LowStockProducts { get; set; } = new();
    public List<InvoiceListItemDto> RecentInvoices { get; set; } = new();
}