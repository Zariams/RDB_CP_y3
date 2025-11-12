using DomainLayer.Entities;
using DomainLayer.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InfrastructureLayer.Persistence.Configurations;

public class UniversityOrganizationConfiguration : IEntityTypeConfiguration<UniversityOrganization>
{
    public void Configure(EntityTypeBuilder<UniversityOrganization> builder)
    {
        builder.ToTable("universityorganization");

        builder.HasKey(uo => uo.Id);

        builder.Property(uo => uo.Id)
            .ValueGeneratedOnAdd();

        builder.Property(uo => uo.Name)
            .IsRequired()
            .HasMaxLength(75);

        builder.Property(uo => uo.Type)
            .HasConversion(
                type => type.Value,
                value => UniversityOrganizationType.From(value))
            .IsRequired()
            .HasMaxLength(20)
            .HasColumnName("TypeId");

        builder.HasOne(uo => uo.Parent)
            .WithMany(uo => uo.Children)
            .HasForeignKey(uo => uo.ParentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

