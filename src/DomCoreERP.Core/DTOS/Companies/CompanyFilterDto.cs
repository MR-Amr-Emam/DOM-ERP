using DomCoreERP.Core.Enums;

namespace DomCoreERP.Core.DTOS.Companies;

public class CompanyFilterDto
{
    public string? Search { get; set; }       // matches Name or Email
    public CompanyStatus? Status { get; set; }
}