using DomCoreERP.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomCoreERP.ModulesEntities;

public class MonthlySalaryConfiguration : IEntityTypeConfiguration<MonthSalary>
{
    public void Configure(EntityTypeBuilder<MonthSalary> builder)
    {
        builder.HasOne(mS => mS.Employee).WithMany(e => e.MonthSalaries).HasForeignKey(mS => mS.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Company>().WithMany()
            .HasForeignKey(ms => ms.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
