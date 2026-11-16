using System.ComponentModel.DataAnnotations;

namespace DomCoreERP.Core.DTOS.Accounts;

public class RefreshTokenRequestDto
{
    [Required]
    public string RefreshToken { get; set; } = null!;
}