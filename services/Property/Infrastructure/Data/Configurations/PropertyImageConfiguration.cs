using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Property.Core.Entities;

namespace Property.Infrastructure.Data.Configurations;

/// <summary>Table <c>property_images</c>: only the description of each image; the files are in <c>IImageStorage</c>.</summary>
internal sealed class PropertyImageConfiguration : IEntityTypeConfiguration<PropertyImage>
{
    public void Configure(EntityTypeBuilder<PropertyImage> image)
    {
        image.ToTable("property_images");
        image.HasKey(i => i.Id);

        // The id is made in code (Guid.CreateVersion7). Without this, EF takes a new image with an id for an existing row,
        // sends an UPDATE instead of an INSERT, and the save fails as a concurrency conflict.
        image.Property(i => i.Id).ValueGeneratedNever();
        image.Property(i => i.FileType).HasConversion<string>().HasMaxLength(10);
        image.Ignore(i => i.StorageKey);
        image.Ignore(i => i.ContentType);
        image.HasIndex(i => i.PropertyId);
    }
}
