using DomainLayer.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InfrastructureLayer.Persistence.Configurations;

public class ClassSessionConfiguration : IEntityTypeConfiguration<ClassSession>
{
    public void Configure(EntityTypeBuilder<ClassSession> builder)
    {
        builder.ToTable("class");

        builder.HasKey(c => c.Id);

        builder.Property(c => c.Id)
            .ValueGeneratedOnAdd();

        builder.Property(c => c.ClassTypeId)
            .IsRequired()
            .HasMaxLength(16)
            .HasColumnName("ClassTypeId");

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(c => c.MaxMark)
            .IsRequired();

        builder.HasOne(c => c.Topic)
            .WithMany(t => t.Classes)
            .HasForeignKey(c => c.TopicId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(c => c.Discipline)
            .WithMany()
            .HasForeignKey(c => c.DisciplineId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

