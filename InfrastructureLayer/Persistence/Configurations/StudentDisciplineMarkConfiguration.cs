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

        var encryptionKey = builder.Metadata.Model.FindAnnotation("EncryptionKey")?.Value as string;

        var studentInitials = builder.Property(sdm => sdm.StudentInitials)
            .HasColumnType("varbinary(200)");

        if (!string.IsNullOrWhiteSpace(encryptionKey))
        {
            var optionalConverter = new ValueConverter<string?, byte[]?>(
                value => MySqlAesEncryption.EncryptOptional(value, encryptionKey),
                value => MySqlAesEncryption.DecryptOptional(value, encryptionKey));

            studentInitials.HasConversion(optionalConverter);
        }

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

