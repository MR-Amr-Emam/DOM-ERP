using DomCoreERP.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomCoreERP.ModulesEntities;

public class CompanyTaskConfiguration : IEntityTypeConfiguration<CompanyTask>
{
    public void Configure(EntityTypeBuilder<CompanyTask> builder)
    {
        builder.HasOne(task => task.CompanyTm).WithMany(module => module.CompanyTasks)
            .HasForeignKey(task => task.CompanyTmId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(task => task.User).WithMany()
            .HasForeignKey(task => task.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Company>().WithMany()
            .HasForeignKey(task => task.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
