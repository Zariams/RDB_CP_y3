using DomainLayer.Entities;
using DomainLayer.ValueObjects;
using InfrastructureLayer.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace InfrastructureLayer.Persistence.Configurations;

public class StudentDisciplineMarkConfiguration : IEntityTypeConfiguration<StudentDisciplineMark>
{
    public void Configure(EntityTypeBuilder<StudentDisciplineMark> builder)
    {
        builder.ToTable("studentdisciplinemark");

        builder.HasKey(sdm => new { sdm.StudentId, sdm.DisciplineId, sdm.TryNumber });

        builder.Property(sdm => sdm.MarkHundred)
            .HasColumnType("tinyint unsigned");

        builder.Property(sdm => sdm.MarkNational)
            .IsRequired()
            .HasMaxLength(20)
            .HasConversion(
                v => v.Value,
                v => NationalMark.From(v));

        builder.Property(sdm => sdm.TryNumber)
            .HasColumnType("tinyint unsigned");

        builder.Property(sdm => sdm.EvaluationDate)
            .HasColumnType("date");

        // NOTE: No ValueConverter for StudentInitials (like Student properties)
        // This allows raw SQL queries (which return decrypted strings from AES_DECRYPT) 
        // to map directly to string properties without type conversion issues.
        //
        // For writes, encryption must be handled via:
        // 1. Raw SQL with AES_ENCRYPT (preferred)
        // 2. Repository overrides that encrypt before saving
        // 3. Stored procedures that handle encryption
        //
        // EF Core will infer the column type from the database schema.
        // Raw SQL queries return decrypted strings which map directly to string properties.
        builder.Property(sdm => sdm.StudentInitials);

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

