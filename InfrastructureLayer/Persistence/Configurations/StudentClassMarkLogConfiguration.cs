using DomainLayer.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InfrastructureLayer.Persistence.Configurations;

public class StudentClassMarkLogConfiguration : IEntityTypeConfiguration<StudentClassMarkLog>
{
    public void Configure(EntityTypeBuilder<StudentClassMarkLog> builder)
    {
        builder.ToTable("studentclassmark_log");

        builder.HasKey(log => log.LogId);

        builder.Property(log => log.LogId)
            .ValueGeneratedOnAdd();

        builder.Property(log => log.OperationType)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(log => log.OldMarkHundred)
            .HasColumnType("tinyint unsigned");

        builder.Property(log => log.NewMarkHundred)
            .HasColumnType("tinyint unsigned");

        builder.Property(log => log.OldEvaluationDate)
            .HasColumnType("date");

        builder.Property(log => log.NewEvaluationDate)
            .HasColumnType("date");

        builder.Property(log => log.ModifiedTime)
            .HasColumnType("datetime");

        builder.HasOne(log => log.Student)
            .WithMany()
            .HasForeignKey(log => log.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(log => log.Class)
            .WithMany()
            .HasForeignKey(log => log.ClassId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(log => log.ModifierTeacher)
            .WithMany()
            .HasForeignKey(log => log.ModifierTeacherId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

