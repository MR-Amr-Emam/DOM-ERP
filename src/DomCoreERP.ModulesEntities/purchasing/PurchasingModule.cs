namespace DomCoreERP.ModulesEntities;

using DomCoreERP.Core.Entities;
using DomCoreERP.Core.Entities.Core;

public class PurchasingModule : Module, ICompanyTenancy
{
    public ICollection<PurchasingOrder> PurchasingOrders { get; set; }
}
