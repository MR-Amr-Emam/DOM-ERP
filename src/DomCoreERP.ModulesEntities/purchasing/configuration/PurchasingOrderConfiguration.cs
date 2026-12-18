using DomCoreERP.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomCoreERP.ModulesEntities;

public class PurchasingOrderConfiguration : IEntityTypeConfiguration<PurchasingOrder>
{
    public void Configure(EntityTypeBuilder<PurchasingOrder> builder)
    {
        builder.HasOne<PurchasingModule>(order => order.PurchasingModule)
            .WithMany(module => module.PurchasingOrders)
            .HasForeignKey(order => order.PurchasingModuleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Company>().WithMany()
            .HasForeignKey(order => order.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
