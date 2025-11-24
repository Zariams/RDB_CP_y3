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

        var encryptionKey = builder.Metadata.Model.FindAnnotation("EncryptionKey")?.Value as string;

        ValueConverter<string, byte[]>? requiredConverter = null;
        ValueConverter<string?, byte[]?>? optionalConverter = null;

        if (!string.IsNullOrWhiteSpace(encryptionKey))
        {
            requiredConverter = new ValueConverter<string, byte[]>(
                value => MySqlAesEncryption.EncryptRequired(value, encryptionKey),
                value => MySqlAesEncryption.DecryptRequired(value, encryptionKey));

            optionalConverter = new ValueConverter<string?, byte[]?>(
                value => MySqlAesEncryption.EncryptOptional(value, encryptionKey),
                value => MySqlAesEncryption.DecryptOptional(value, encryptionKey));
        }

        var firstName = builder.Property(s => s.FirstName)
            .HasColumnType("varbinary(200)");

        var lastName = builder.Property(s => s.LastName)
            .HasColumnType("varbinary(200)");

        var middleName = builder.Property(s => s.MiddleName)
            .HasColumnType("varbinary(200)");

        var phoneNumber = builder.Property(s => s.PhoneNumber)
            .HasColumnType("varbinary(200)");

        var email = builder.Property(s => s.Email)
            .HasColumnType("varbinary(200)");

        var ticketNumber = builder.Property(s => s.StudentTicketNumber)
            .HasColumnType("varbinary(200)");

        if (requiredConverter is not null)
        {
            firstName.HasConversion(requiredConverter);
            lastName.HasConversion(requiredConverter);
        }

        if (optionalConverter is not null)
        {
            middleName.HasConversion(optionalConverter);
            phoneNumber.HasConversion(optionalConverter);
            email.HasConversion(optionalConverter);
            ticketNumber.HasConversion(optionalConverter);
        }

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

