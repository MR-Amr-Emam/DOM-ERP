using System.ComponentModel.DataAnnotations;

namespace DomCoreERP.Core.DTOS.Accounts;

public class LoginDto
{
    [Required, EmailAddress, MaxLength(256)]
    public string Email { get; set; } = null!;

    [Required, MinLength(6), MaxLength(100)]
    public string Password { get; set; } = null!;
}