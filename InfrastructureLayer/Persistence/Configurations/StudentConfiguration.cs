using DomainLayer.Entities;
using DomainLayer.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InfrastructureLayer.Persistence.Configurations;

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("student");

        builder.HasKey(s => s.Id);

        builder.Property(s => s.Id)
            .ValueGeneratedOnAdd();

        builder.Property(s => s.FirstName)
            .HasColumnType("varbinary(200)");

        builder.Property(s => s.LastName)
            .HasColumnType("varbinary(200)");

        builder.Property(s => s.MiddleName)
            .HasColumnType("varbinary(200)");

        builder.Property(s => s.PhoneNumber)
            .HasColumnType("varbinary(200)");

        builder.Property(s => s.Email)
            .HasColumnType("varbinary(200)");

        builder.Property(s => s.StudentTicketNumber)
            .HasColumnType("varbinary(200)");

        builder.Property(s => s.EnrollYear)
            .IsRequired();

        builder.Property(s => s.AverageScore)
            .HasColumnType("float");

        builder.Property(s => s.ScoreCount)
            .HasColumnType("tinyint");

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

