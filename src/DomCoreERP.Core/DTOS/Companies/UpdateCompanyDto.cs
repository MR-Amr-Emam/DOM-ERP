using System.ComponentModel.DataAnnotations;

namespace DomCoreERP.Core.DTOS.Companies;

public class UpdateCompanyDto
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = null!;

    [MaxLength(1000)]
    public string? Description { get; set; }

    [EmailAddress, MaxLength(200)]
    public string? Email { get; set; }

    [Phone, MaxLength(30)]
    public string? Phone { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [MaxLength(500)]
    public string? LogoUrl { get; set; }
}