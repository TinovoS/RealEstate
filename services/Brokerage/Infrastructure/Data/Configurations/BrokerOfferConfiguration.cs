using Brokerage.Core.Entities;
using Brokerage.Core.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Brokerage.Infrastructure.Data.Configurations;

/// <summary>Table <c>brokerage_broker_offers</c>.</summary>
internal sealed class BrokerOfferConfiguration : IEntityTypeConfiguration<BrokerOffer>
{
    /// <summary>Name of the index that allows one pending offer per broker and property.</summary>
    public const string OnePendingOfferIndex = "IX_brokerage_broker_offers_one_pending";

    public void Configure(EntityTypeBuilder<BrokerOffer> offer)
    {
        offer.ToTable("brokerage_broker_offers");
        offer.HasKey(o => o.Id);

        // Made in code (Guid.CreateVersion7); without this EF would UPDATE a new offer instead of inserting it.
        offer.Property(o => o.Id).ValueGeneratedNever();
        offer.Property(o => o.Amount).HasPrecision(12, 2);
        offer.Property(o => o.Message).HasMaxLength(BrokerOffer.MaxMessageLength);
        offer.Property(o => o.BrokerName).HasMaxLength(BrokerOffer.MaxBrokerNameLength);
        offer.Property(o => o.Status).HasConversion<string>().HasMaxLength(20);

        // PostgreSQL's xmin: the broker withdrawing and the seller accepting (BR-3) cannot overwrite each other.
        offer.Property<uint>("Version").IsRowVersion();

        // Only properties Brokerage knows about; deleting one is not expected, so no cascade.
        offer.HasOne<OpenProperty>().WithMany().HasForeignKey(o => o.PropertyId).OnDelete(DeleteBehavior.Restrict);

        // The database also guards "one active offer": two requests at the same moment cannot both pass the check.
        offer.HasIndex(o => new { o.PropertyId, o.BrokerId })
            .IsUnique()
            .HasFilter($"\"Status\" = '{nameof(BrokerOfferStatus.Pending)}'")
            .HasDatabaseName(OnePendingOfferIndex);
        offer.HasIndex(o => o.BrokerId);
        offer.HasIndex(o => o.PropertyId); // the seller's list (the partial index above covers only pending offers)
    }
}
