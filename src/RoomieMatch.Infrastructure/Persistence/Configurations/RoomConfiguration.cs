using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoomieMatch.Domain.Listings;

namespace RoomieMatch.Infrastructure.Persistence.Configurations;

internal sealed class RoomConfiguration : IEntityTypeConfiguration<Room>
{
    public void Configure(EntityTypeBuilder<Room> builder)
    {
        builder.ToTable("rooms");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.BoardingHouseId).IsRequired();
        builder.Property(x => x.RoomCode).HasMaxLength(ListingConstants.MaxRoomCodeLength).IsRequired();
        builder.Property(x => x.Status).HasConversion<int>().IsRequired();
        builder.Property(x => x.IsPublishedToMarketplace).IsRequired();

        builder.Property(x => x.AreaSqm).HasPrecision(8, 2).IsRequired();
        builder.Property(x => x.MonthlyRentVnd).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.DepositAmountVnd).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.ElectricityRatePerKwh).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.WaterFeeDescription).HasMaxLength(ListingConstants.MaxWaterFeeDescriptionLength).IsRequired();
        builder.Property(x => x.ServiceFeeVnd).HasPrecision(18, 2).IsRequired();

        builder.Property(x => x.HasAc).IsRequired();
        builder.Property(x => x.HasWaterHeater).IsRequired();
        builder.Property(x => x.WalkthroughVideoUrl).HasMaxLength(ListingConstants.MaxUrlLength);
        builder.Property(x => x.IsBlueTickVerified).IsRequired();
        builder.Property(x => x.SafetyInspectedAtUtc);
        builder.Property(x => x.VipBoostExpiresAtUtc);

        builder.HasMany(x => x.MediaItems)
            .WithOne()
            .HasForeignKey(m => m.RoomId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.MediaItems).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => new { x.BoardingHouseId, x.RoomCode })
            .IsUnique()
            .HasDatabaseName("ux_rooms_boarding_house_id_room_code");

        builder.HasIndex(x => x.Status).HasDatabaseName("ix_rooms_status");
        builder.HasIndex(x => x.IsPublishedToMarketplace).HasDatabaseName("ix_rooms_is_published_to_marketplace");
        builder.HasIndex(x => x.MonthlyRentVnd).HasDatabaseName("ix_rooms_monthly_rent_vnd");
        builder.HasIndex(x => new { x.Status, x.IsPublishedToMarketplace, x.MonthlyRentVnd })
            .HasDatabaseName("ix_rooms_marketplace_filter");
    }
}
