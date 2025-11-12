using DomainLayer.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InfrastructureLayer.Persistence.Configurations;

public class CurriculumPlanConfiguration : IEntityTypeConfiguration<CurriculumPlan>
{
    public void Configure(EntityTypeBuilder<CurriculumPlan> builder)
    {
        builder.ToTable("curriculumplan");

        builder.HasKey(cp => cp.Id);

        builder.Property(cp => cp.Id)
            .ValueGeneratedOnAdd();

        builder.Property(cp => cp.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(cp => cp.TypeId)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(cp => cp.PlannedHours);

        builder.Property(cp => cp.EnrollYear);

        builder.HasOne(cp => cp.Parent)
            .WithMany(cp => cp.Children)
            .HasForeignKey(cp => cp.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(cp => cp.Speciality)
            .WithMany()
            .HasForeignKey(cp => cp.SpecialityId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(cp => cp.Discipline)
            .WithMany(d => d.CurriculumPlans)
            .HasForeignKey(cp => cp.DisciplineId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

