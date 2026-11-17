using DomCoreERP.Core.Enums;

namespace DomCoreERP.Core.DTOS.Companies;

public class CompanyListItemDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!;
    public string? Email { get; set; }
    public CompanyStatus Status { get; set; }
    public int UserCount { get; set; }
    public DateTime CreatedAt { get; set; }
}