using DomCoreERP.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomCoreERP.ModulesEntities;

public class TaskReviewConfiguration : IEntityTypeConfiguration<TaskReview>
{
    public void Configure(EntityTypeBuilder<TaskReview> builder)
    {
        builder.HasOne<TaskManagementModule>(review => review.CompanyTm)
            .WithMany(module => module.TaskReviews)
            .HasForeignKey(review => review.CompanyTmId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne<Company>().WithMany()
            .HasForeignKey(review => review.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
