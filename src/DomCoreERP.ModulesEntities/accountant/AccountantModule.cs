using DomCoreERP.Core.Entities.Core;
using DomCoreERP.Core.Enums;

namespace DomCoreERP.ModulesEntities;

public class AccountantModule : Module, ICompanyTenancy
{
    public decimal YearTax { get; set; }
    public decimal MonthFixedCosts { get; set; }
}
