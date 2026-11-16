using System.ComponentModel.DataAnnotations;

namespace DomCoreERP.Core.DTOS.Accounts;

public class ChangePasswordDto
{
    [Required, MinLength(6), MaxLength(100)]
    public string OldPassword { get; set; } = null!;

    [Required, MinLength(8), MaxLength(100)]
    public string NewPassword { get; set; } = null!;
}