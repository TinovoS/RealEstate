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
        property.Property(p => p.Id).ValueGeneratedNever(); // made in code (Guid.CreateVersion7)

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

        // Images belong to the property (a foreign key inside the same service is allowed); deleting the property deletes them.
        // EF fills the private list "images"; the public Images is read-only.
        property.HasMany(p => p.Images)
            .WithOne()
            .HasForeignKey(image => image.PropertyId)
            .OnDelete(DeleteBehavior.Cascade);
        property.Navigation(p => p.Images)
            .HasField("images")
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        // The broker's cadastre check: at most one per property, in its own table, loaded with the property.
        property.OwnsOne(p => p.CadastreCheck, check =>
        {
            check.ToTable("property_cadastre_checks");
            check.WithOwner().HasForeignKey("PropertyId");
            check.HasKey("PropertyId");
            check.Property(c => c.OwnerName).HasMaxLength(CadastreCheckDetails.MaxOwnerNameLength);
            check.Property(c => c.Encumbrances).HasMaxLength(CadastreCheckDetails.MaxTextLength);
            check.Property(c => c.Note).HasMaxLength(CadastreCheckDetails.MaxTextLength);
            check.Property(c => c.PowerOfAttorneyNote).HasMaxLength(CadastreCheckDetails.MaxTextLength);
            check.Property(c => c.PowerOfAttorneyFileType).HasConversion<string>().HasMaxLength(10);
        });

        // The searches the next tickets need: by status (public list), city, seller ("mine") and broker.
        property.HasIndex(p => p.Status);
        property.HasIndex(p => p.City);
        property.HasIndex(p => p.SellerId);
        property.HasIndex(p => p.RepresentingBrokerId);
    }
}
