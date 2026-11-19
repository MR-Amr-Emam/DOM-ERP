
namespace DomCoreERP.Core.Services;

public interface IDashboardService
{
    Task<SuperAdminDashboardDto> GetSuperAdminAsync();
    Task<CompanyDashboardDto> GetCompanyAsync();
    Task<EmployeeDashboardDto> GetEmployeeAsync();
}