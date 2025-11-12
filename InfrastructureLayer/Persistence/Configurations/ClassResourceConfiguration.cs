using DomainLayer.Entities;
using DomainLayer.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace InfrastructureLayer.Persistence.Configurations;

public class ClassResourceConfiguration : IEntityTypeConfiguration<ClassResource>
{
    public void Configure(EntityTypeBuilder<ClassResource> builder)
    {
        builder.ToTable("classresource");

        builder.HasKey(cr => cr.Id);

        builder.Property(cr => cr.ResourceType)
            .IsRequired()
            .HasMaxLength(20)
            .HasConversion(
                v => v.Value,
                v => ResourceType.From(v));

        builder.Property(cr => cr.DisplayName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(cr => cr.FilePath)
            .HasMaxLength(500);

        builder.Property(cr => cr.Url)
            .HasMaxLength(500);

        builder.Property(cr => cr.ContentType)
            .HasMaxLength(100);

        builder.Property(cr => cr.UploadedAt)
            .IsRequired();

        builder.HasOne(cr => cr.Class)
            .WithMany(c => c.Resources)
            .HasForeignKey(cr => cr.ClassId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(cr => cr.Topic)
            .WithMany(t => t.Resources)
            .HasForeignKey(cr => cr.TopicId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(cr => cr.UploadedByTeacher)
            .WithMany()
            .HasForeignKey(cr => cr.UploadedByTeacherId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

