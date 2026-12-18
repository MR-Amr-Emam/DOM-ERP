using DomCoreERP.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomCoreERP.ModulesEntities;

public class TaskManagementConfiguration : IEntityTypeConfiguration<TaskManagementModule>
{
    public void Configure(EntityTypeBuilder<TaskManagementModule> builder)
    {
        builder.HasOne<Company>(tm => tm.company).WithOne()
            .HasForeignKey<TaskManagementModule>(tm => tm.CompanyId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
