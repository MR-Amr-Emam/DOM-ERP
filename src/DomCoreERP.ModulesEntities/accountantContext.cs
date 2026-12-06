using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace DomCoreERP.ModulesEntities;

public class AccountantConfiguration : IEntityTypeConfiguration<AccountantModule>
{
    public void Configure(EntityTypeBuilder<AccountantModule> builder)
    {
        // Relationships
        builder.HasOne(acc => acc.company).WithOne().HasForeignKey<AccountantModule>(acc=>acc.companyId);
    }
}


public class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> builder)
    {


        // Relationships
        builder.HasOne(e => e.user).WithOne().HasForeignKey<Employee>(e=>e.userId);
    }
}

public class MonthlySalaryConfiguration : IEntityTypeConfiguration<MonthSalary>
{
    public void Configure(EntityTypeBuilder<MonthSalary> builder)
    {


        // Relationships
        builder.HasOne(mS => mS.Employee).WithMany(e=>e.MonthSalaries).HasForeignKey(mS => mS.EmployeeId);
    }
}

public class TaskManagementConfiguration : IEntityTypeConfiguration<TaskManagementModule>
{
    public void Configure(EntityTypeBuilder<TaskManagementModule> builder)
    {


        // Relationships
        builder.HasOne(tM=> tM.company).WithOne()
        .HasForeignKey<TaskManagementModule>(tm => tm.companyId);
    }
}

public class CompanyTaskConfiguration : IEntityTypeConfiguration<CompanyTask>
{
    public void Configure(EntityTypeBuilder<CompanyTask> builder)
    {


        // Relationships
        builder.HasOne(ct => ct.CompanyTm).WithMany(tm => tm.CompanyTasks)
        .HasForeignKey(ct => ct.CompanyTmId);

        builder.HasOne(ct => ct.User).WithMany()
        .HasForeignKey(ct => ct.UserId);
    }
}


public class TaskReviewConfiguration : IEntityTypeConfiguration<TaskReview>
{
    public void Configure(EntityTypeBuilder<TaskReview> builder)
    {


        // Relationships
        builder.HasOne(tr => tr.CompanyTm).WithMany(tm=>tm.TaskReviews)
        .HasForeignKey(tr => tr.CompanyTmId);

    }
}
