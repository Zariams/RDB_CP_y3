using DomainLayer.Entities;
using DomainLayer.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InfrastructureLayer.Persistence.Configurations;

public class TeacherOccupationConfiguration : IEntityTypeConfiguration<TeacherOccupation>
{
    public void Configure(EntityTypeBuilder<TeacherOccupation> builder)
    {
        builder.ToTable("teacheroccupation");

        builder.HasKey(to => new { to.TeacherId, to.OrganizationId, to.OccupationType });

        builder.Property(to => to.OccupationType)
            .IsRequired()
            .HasMaxLength(20)
            .HasColumnName("OccupationTypeId")
            .HasConversion(
                v => v.Value,
                v => TeacherOccupationType.From(v));

        builder.Property(to => to.StartDate)
            .HasColumnType("date");

        builder.Property(to => to.EndDate)
            .HasColumnType("date");

        builder.HasOne(to => to.Teacher)
            .WithMany(t => t.Occupations)
            .HasForeignKey(to => to.TeacherId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(to => to.Organization)
            .WithMany(uo => uo.TeacherOccupations)
            .HasForeignKey(to => to.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

