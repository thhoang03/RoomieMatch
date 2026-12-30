using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoomieMatch.Domain.Listings;

namespace RoomieMatch.Infrastructure.Persistence.Configurations;

internal sealed class BoardingHouseConfiguration : IEntityTypeConfiguration<BoardingHouse>
{
    public void Configure(EntityTypeBuilder<BoardingHouse> builder)
    {
        builder.ToTable("boarding_houses");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.LandlordId).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(ListingConstants.MaxBoardingHouseNameLength).IsRequired();
        builder.Property(x => x.Area).HasConversion<int>().IsRequired();
        builder.Property(x => x.AddressDetail).HasMaxLength(ListingConstants.MaxAddressDetailLength).IsRequired();
        builder.Property(x => x.DistanceToFptKm).HasPrecision(5, 2).IsRequired();

        // EARS[SAAS-003]: Preliminary safety checklist columns.
        builder.Property(x => x.HasFireExtinguisher).IsRequired();
        builder.Property(x => x.HasSecondExit).IsRequired();
        builder.Property(x => x.HasFingerprintLock).IsRequired();
        builder.Property(x => x.HasSafeEvChargingArea).IsRequired();

        builder.HasMany(x => x.Rooms)
            .WithOne(r => r.BoardingHouse)
            .HasForeignKey(r => r.BoardingHouseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(x => x.Rooms).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(x => x.LandlordId).HasDatabaseName("ix_boarding_houses_landlord_id");
        builder.HasIndex(x => x.Area).HasDatabaseName("ix_boarding_houses_area");
    }
}
