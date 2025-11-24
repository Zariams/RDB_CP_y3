using DomainLayer.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InfrastructureLayer.Persistence.Configurations;

public class TopicConfiguration : IEntityTypeConfiguration<Topic>
{
    public void Configure(EntityTypeBuilder<Topic> builder)
    {
        builder.ToTable("topic");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.Id)
            .ValueGeneratedOnAdd();

        builder.Property(t => t.Name)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(t => t.OrderNumber)
            .HasColumnType("tinyint unsigned");

        builder.HasOne(t => t.Discipline)
            .WithMany(d => d.Topics)
            .HasForeignKey(t => t.DisciplineId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

