using Brokerage.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brokerage.Infrastructure.Data.Configurations;

/// <summary>Table <c>brokerage_open_properties</c>: a copy of the properties open for broker offers.</summary>
internal sealed class OpenPropertyConfiguration : IEntityTypeConfiguration<OpenProperty>
{
    public void Configure(EntityTypeBuilder<OpenProperty> property)
    {
        property.ToTable("brokerage_open_properties");
        property.HasKey(p => p.PropertyId);

        // The id comes from the Property service, the database must not make one.
        property.Property(p => p.PropertyId).ValueGeneratedNever();
        property.Property(p => p.Title).HasMaxLength(OpenProperty.MaxTitleLength);
        property.Property(p => p.City).HasMaxLength(OpenProperty.MaxCityLength);
        property.Property(p => p.SellerEmail).HasMaxLength(OpenProperty.MaxEmailLength);
        property.HasIndex(p => p.SellerId);

        // PostgreSQL's xmin: two offers accepted at the same moment cannot both win.
        property.Property<uint>("Version").IsRowVersion();
    }
}
