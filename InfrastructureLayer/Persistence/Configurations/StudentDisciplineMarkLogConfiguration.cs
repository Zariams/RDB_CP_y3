using DomainLayer.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InfrastructureLayer.Persistence.Configurations;

public class StudentDisciplineMarkLogConfiguration : IEntityTypeConfiguration<StudentDisciplineMarkLog>
{
    public void Configure(EntityTypeBuilder<StudentDisciplineMarkLog> builder)
    {
        builder.ToTable("studentdisciplinemark_log");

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

        builder.Property(log => log.OldMarkNational)
            .HasMaxLength(20);

        builder.Property(log => log.NewMarkNational)
            .HasMaxLength(20);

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

        builder.HasOne(log => log.Discipline)
            .WithMany()
            .HasForeignKey(log => log.DisciplineId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(log => log.ModifierTeacher)
            .WithMany()
            .HasForeignKey(log => log.ModifierTeacherId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

