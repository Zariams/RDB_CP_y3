using DomainLayer.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InfrastructureLayer.Persistence.Configurations;

public class StudentClassMarkConfiguration : IEntityTypeConfiguration<StudentClassMark>
{
    public void Configure(EntityTypeBuilder<StudentClassMark> builder)
    {
        builder.ToTable("studentclassmark");

        builder.HasKey(scm => new { scm.StudentId, scm.ClassId, scm.TryNumber });

        builder.Property(scm => scm.MarkHundred)
            .HasColumnType("tinyint unsigned");

        builder.Property(scm => scm.TryNumber)
            .HasColumnType("tinyint unsigned");

        builder.Property(scm => scm.EvaluationDate)
            .HasColumnType("date");

        builder.Property(scm => scm.IsBestTry)
            .HasColumnType("bit");

        builder.HasOne(scm => scm.Student)
            .WithMany(s => s.ClassMarks)
            .HasForeignKey(scm => scm.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(scm => scm.Class)
            .WithMany(c => c.StudentMarks)
            .HasForeignKey(scm => scm.ClassId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(scm => scm.Teacher)
            .WithMany(t => t.StudentClassMarks)
            .HasForeignKey(scm => scm.TeacherId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

