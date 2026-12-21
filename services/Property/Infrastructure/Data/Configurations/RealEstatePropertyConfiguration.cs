using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Property.Core.Entities;

namespace Property.Infrastructure.Data.Configurations;

/// <summary>Table <c>property_properties</c>.</summary>
internal sealed class RealEstatePropertyConfiguration : IEntityTypeConfiguration<RealEstateProperty>
{
    public void Configure(EntityTypeBuilder<RealEstateProperty> property)
    {
        property.ToTable("property_properties");
        property.HasKey(p => p.Id);

        // Enums as text, so the table is readable in pgAdmin and adding a value needs no data change.
        property.Property(p => p.Status).HasConversion<string>().HasMaxLength(20);
        property.Property(p => p.Type).HasConversion<string>().HasMaxLength(20);
        property.Property(p => p.Heating).HasConversion<string>().HasMaxLength(20);
        property.Property(p => p.Condition).HasConversion<string>().HasMaxLength(20);

        property.Property(p => p.Title).HasMaxLength(PropertyDetails.MaxTitleLength);
        property.Property(p => p.Description).HasMaxLength(PropertyDetails.MaxDescriptionLength);
        property.Property(p => p.City).HasMaxLength(PropertyDetails.MaxPlaceLength);
        property.Property(p => p.Municipality).HasMaxLength(PropertyDetails.MaxPlaceLength);
        property.Property(p => p.Address).HasMaxLength(PropertyDetails.MaxAddressLength);

        // Up to 1,000,000 m² and 1,000,000,000 EUR with two decimals; rooms like 2.5.
        property.Property(p => p.AreaM2).HasPrecision(9, 2);
        property.Property(p => p.Rooms).HasPrecision(3, 1);
        property.Property(p => p.ExpectedPrice).HasPrecision(12, 2);
        property.Property(p => p.AgreedPrice).HasPrecision(12, 2);

        // PostgreSQL's xmin: two changes at once (the seller and an event) cannot overwrite each other.
        property.Property<uint>("Version").IsRowVersion();

        // The searches the next tickets need: by status (public list), city, seller ("mine") and broker.
        property.HasIndex(p => p.Status);
        property.HasIndex(p => p.City);
        property.HasIndex(p => p.SellerId);
        property.HasIndex(p => p.RepresentingBrokerId);
    }
}
