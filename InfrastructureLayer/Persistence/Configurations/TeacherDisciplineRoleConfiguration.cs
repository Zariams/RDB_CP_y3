using DomainLayer.Entities;
using DomainLayer.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InfrastructureLayer.Persistence.Configurations;

public class TeacherDisciplineRoleConfiguration : IEntityTypeConfiguration<TeacherDisciplineRole>
{
    public void Configure(EntityTypeBuilder<TeacherDisciplineRole> builder)
    {
        builder.ToTable("teacherdisciplinerole");

        builder.HasKey(tdr => new { tdr.TeacherId, tdr.DisciplineId });

        builder.Property(tdr => tdr.Role)
            .IsRequired()
            .HasMaxLength(20)
            .HasColumnName("DisciplineRoleId")
            .HasConversion(
                v => v.Value,
                v => TeacherDisciplineRoleType.From(v));

        builder.HasOne(tdr => tdr.Teacher)
            .WithMany(t => t.DisciplineRoles)
            .HasForeignKey(tdr => tdr.TeacherId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(tdr => tdr.Discipline)
            .WithMany(d => d.TeacherRoles)
            .HasForeignKey(tdr => tdr.DisciplineId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

