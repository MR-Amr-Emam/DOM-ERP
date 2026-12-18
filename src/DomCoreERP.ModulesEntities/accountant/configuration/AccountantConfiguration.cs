using DomCoreERP.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomCoreERP.ModulesEntities;

public class AccountantConfiguration : IEntityTypeConfiguration<AccountantModule>
{
    public void Configure(EntityTypeBuilder<AccountantModule> builder)
    {
        builder.HasOne<Company>(acc => acc.company).WithOne()
            .HasForeignKey<AccountantModule>(acc => acc.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
