using DomCoreERP.Core.DTOS.ActivityLogs;

public class SuperAdminDashboardDto
{
    public int TotalCompanies { get; set; }
    public int ActiveCompanies { get; set; }
    public int InactiveCompanies { get; set; }

    public int TotalUsers { get; set; }

    public int TotalInvoices { get; set; }
    public decimal TotalInvoiced { get; set; }      // sum of Total
    public decimal TotalCollected { get; set; }     // sum of PaidAmount
    public decimal TotalOutstanding { get; set; }   // sum of RemainingAmount

    public List<ActivityLogDto> RecentActivity { get; set; } = new();
}