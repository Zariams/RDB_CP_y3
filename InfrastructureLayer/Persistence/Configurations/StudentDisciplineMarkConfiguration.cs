using DomainLayer.Entities;
using DomainLayer.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InfrastructureLayer.Persistence.Configurations;

public class StudentDisciplineMarkConfiguration : IEntityTypeConfiguration<StudentDisciplineMark>
{
    public void Configure(EntityTypeBuilder<StudentDisciplineMark> builder)
    {
        builder.ToTable("studentdisciplinemark");

        builder.HasKey(sdm => new { sdm.StudentId, sdm.DisciplineId, sdm.TryNumber });

        builder.Property(sdm => sdm.MarkHundred)
            .HasColumnType("tinyint");

        builder.Property(sdm => sdm.MarkNational)
            .IsRequired()
            .HasMaxLength(20)
            .HasConversion(
                v => v.Value,
                v => NationalMark.From(v));

        builder.Property(sdm => sdm.TryNumber)
            .HasColumnType("tinyint");

        builder.Property(sdm => sdm.EvaluationDate)
            .HasColumnType("date");

        builder.Property(sdm => sdm.StudentInitials)
            .HasColumnType("varbinary(200)");

        builder.Property(sdm => sdm.IsBestTry)
            .HasColumnType("bit");

        builder.HasOne(sdm => sdm.Student)
            .WithMany(s => s.DisciplineMarks)
            .HasForeignKey(sdm => sdm.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(sdm => sdm.Discipline)
            .WithMany(d => d.StudentDisciplineMarks)
            .HasForeignKey(sdm => sdm.DisciplineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(sdm => sdm.Teacher)
            .WithMany(t => t.StudentDisciplineMarks)
            .HasForeignKey(sdm => sdm.TeacherId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

