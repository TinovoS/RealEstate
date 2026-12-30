using Brokerage.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brokerage.Infrastructure.Data.Configurations;

/// <summary>Table <c>brokerage_contracts</c>.</summary>
internal sealed class RepresentationContractConfiguration : IEntityTypeConfiguration<RepresentationContract>
{
    /// <summary>Name of the index that allows one contract per property.</summary>
    public const string OneContractPerPropertyIndex = "IX_brokerage_contracts_PropertyId";

    public void Configure(EntityTypeBuilder<RepresentationContract> contract)
    {
        contract.ToTable("brokerage_contracts");
        contract.HasKey(c => c.Id);

        // Made in code (Guid.CreateVersion7); without this EF would UPDATE a new contract instead of inserting it.
        contract.Property(c => c.Id).ValueGeneratedNever();
        contract.Property(c => c.AgreedPrice).HasPrecision(12, 2);
        contract.Property(c => c.SellerEmail).HasMaxLength(OpenProperty.MaxEmailLength);
        contract.Property(c => c.BrokerEmail).HasMaxLength(OpenProperty.MaxEmailLength);

        contract.HasOne<OpenProperty>().WithMany().HasForeignKey(c => c.PropertyId).OnDelete(DeleteBehavior.Restrict);
        contract.HasOne<BrokerOffer>().WithMany().HasForeignKey(c => c.OfferId).OnDelete(DeleteBehavior.Restrict);

        // One contract per property, also when the broker confirms twice at the same moment.
        contract.HasIndex(c => c.PropertyId).IsUnique().HasDatabaseName(OneContractPerPropertyIndex);
        contract.HasIndex(c => c.OfferId).IsUnique();
        contract.HasIndex(c => c.SellerId);
        contract.HasIndex(c => c.BrokerId);
    }
}
