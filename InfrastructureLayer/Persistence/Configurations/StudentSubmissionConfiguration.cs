using DomainLayer.Entities;
using DomainLayer.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InfrastructureLayer.Persistence.Configurations;

public class StudentSubmissionConfiguration : IEntityTypeConfiguration<StudentSubmission>
{
    public void Configure(EntityTypeBuilder<StudentSubmission> builder)
    {
        builder.ToTable("studentsubmission");

        builder.HasKey(ss => ss.Id);

        builder.Property(ss => ss.SubmittedAt)
            .IsRequired();

        builder.Property(ss => ss.SubmissionType)
            .IsRequired()
            .HasMaxLength(20)
            .HasConversion(
                v => v.Value,
                v => SubmissionType.From(v));

        builder.Property(ss => ss.TextAnswer)
            .HasColumnType("text");

        builder.HasOne(ss => ss.Student)
            .WithMany(s => s.Submissions)
            .HasForeignKey(ss => ss.StudentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ss => ss.Class)
            .WithMany(c => c.Submissions)
            .HasForeignKey(ss => ss.ClassId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(ss => new { ss.StudentId, ss.ClassId }).HasDatabaseName("IX_Submission_Student_Class");

        builder.HasMany(ss => ss.ClassMarks)
            .WithOne(cm => cm.Submission)
            .HasForeignKey(cm => cm.SubmissionId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

