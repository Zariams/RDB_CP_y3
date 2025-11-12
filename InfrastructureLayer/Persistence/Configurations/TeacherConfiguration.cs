using DomainLayer.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InfrastructureLayer.Persistence.Configurations;

public class TeacherConfiguration : IEntityTypeConfiguration<Teacher>
{
    public void Configure(EntityTypeBuilder<Teacher> builder)
    {
        builder.ToTable("teacher");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Id)
            .ValueGeneratedOnAdd();

        builder.Property(t => t.FirstName)
            .IsRequired()
            .HasMaxLength(25);

        builder.Property(t => t.MiddleName)
            .IsRequired()
            .HasMaxLength(25);

        builder.Property(t => t.LastName)
            .IsRequired()
            .HasMaxLength(25);

        builder.Property(t => t.Phone)
            .IsRequired()
            .HasMaxLength(17);

        builder.Property(t => t.Email)
            .IsRequired()
            .HasMaxLength(50);
    }
}

