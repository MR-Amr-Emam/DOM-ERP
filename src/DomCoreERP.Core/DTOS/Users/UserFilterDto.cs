namespace DomCoreERP.Core.DTOS.Users;

public class UserFilterDto
{
    public string? Search { get; set; }      // matches FullName or Email
    public string? Role { get; set; }        // "SuperAdmin", "CompanyAdmin", "Employee"
    public bool? IsActive { get; set; }
}