using DomCoreERP.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomCoreERP.ModulesEntities;

public class PurchasingModuleConfiguration : IEntityTypeConfiguration<PurchasingModule>
{
    public void Configure(EntityTypeBuilder<PurchasingModule> builder)
    {
        builder.HasOne<Company>(pm => pm.company).WithOne()
            .HasForeignKey<PurchasingModule>(pm => pm.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
