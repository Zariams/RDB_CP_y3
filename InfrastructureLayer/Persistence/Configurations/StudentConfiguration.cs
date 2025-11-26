using DomainLayer.Entities;
using DomainLayer.ValueObjects;
using InfrastructureLayer.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace InfrastructureLayer.Persistence.Configurations;

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("student");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Id)
            .ValueGeneratedOnAdd();

        // NOTE: No ValueConverter and no HasColumnType configured
        // This allows raw SQL queries (which return strings from AES_DECRYPT) 
        // to map directly to string properties without type conversion issues.
        //
        // For writes, encryption must be handled via:
        // 1. Raw SQL with AES_ENCRYPT (preferred)
        // 2. Repository overrides that encrypt before saving
        // 3. Stored procedures that handle encryption
        //
        // EF Core will infer the column type from the database schema.
        // Raw SQL queries return decrypted strings which map directly to string properties.
        builder.Property(s => s.FirstName);
        builder.Property(s => s.LastName);
        builder.Property(s => s.MiddleName);
        builder.Property(s => s.PhoneNumber);
        builder.Property(s => s.Email);
        builder.Property(s => s.StudentTicketNumber);

        builder.Property(s => s.EnrollYear)
            .IsRequired();

        builder.Property(s => s.AverageScore)
            .HasColumnType("float");

        builder.Property(s => s.ScoreCount)
            .HasColumnType("tinyint unsigned");

        builder.Property(s => s.Gender)
            .HasMaxLength(8)
            .HasConversion(
                v => v.HasValue ? v.Value.Value : null,
                v => v == null ? null : Gender.From(v));

        builder.HasOne(s => s.Group)
            .WithMany(u => u.Students)
            .HasForeignKey(s => s.GroupId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.Speciality)
            .WithMany()
            .HasForeignKey(s => s.SpecialityId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

