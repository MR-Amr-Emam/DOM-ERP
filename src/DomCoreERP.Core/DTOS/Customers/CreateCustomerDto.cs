using System.ComponentModel.DataAnnotations;

namespace DomCoreERP.Core.DTOS.Customers;

public class CreateCustomerDto
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = null!;

    [Required, MaxLength(30)]
    public string Phone { get; set; } = null!;

    [EmailAddress, MaxLength(200)]
    public string? Email { get; set; }

    [MaxLength(500)]
    public string? Address { get; set; }

    [MaxLength(2000)]
    public string? Notes { get; set; }

    public Guid? CompanyId { get; set; }    // SuperAdmin hint only
}