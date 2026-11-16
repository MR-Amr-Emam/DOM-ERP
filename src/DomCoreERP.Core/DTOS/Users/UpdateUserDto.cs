using System.ComponentModel.DataAnnotations;

namespace DomCoreERP.Core.DTOS.Users;

public class UpdateUserDto
{
    [Required, MaxLength(200)]
    public string FullName { get; set; } = null!;

    [Phone, MaxLength(20)]
    public string? PhoneNumber { get; set; }
}