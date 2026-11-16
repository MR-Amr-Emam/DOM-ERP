using System.ComponentModel.DataAnnotations;

using DomCoreERP.Core.Constants;

namespace DomCoreERP.Core.DTOS.Users;

public class CreateUserDto
{
    [Required, MaxLength(200)]
    public string FullName { get; set; } = null!;

    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = null!;

    [Required, MinLength(8), MaxLength(100)]
    public string Password { get; set; } = null!;

    [Phone, MaxLength(20)]
    public string? PhoneNumber { get; set; }

    // "CompanyAdmin" or "Employee". "SuperAdmin" is forbidden via API.
    [Required]
    [AllowedValues(Roles.CompanyAdmin, Roles.Employee)]
    public string Role { get; set; } = null!;

    // Only meaningful for SuperAdmin caller. CompanyAdmin's own CompanyId wins if provided.
    public Guid? CompanyId { get; set; }
}