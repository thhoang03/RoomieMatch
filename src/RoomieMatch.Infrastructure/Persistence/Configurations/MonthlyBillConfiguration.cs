using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoomieMatch.Domain.Listings;

namespace RoomieMatch.Infrastructure.Persistence.Configurations;

internal sealed class MonthlyBillConfiguration : IEntityTypeConfiguration<MonthlyBill>
{
    public void Configure(EntityTypeBuilder<MonthlyBill> builder)
    {
        builder.ToTable("monthly_bills");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RoomId).IsRequired();
        builder.Property(x => x.BillingYear).IsRequired();
        builder.Property(x => x.BillingMonth).IsRequired();

        builder.Property(x => x.MonthlyRentVnd).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.ElectricOld).HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.ElectricNew).HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.ElectricityRatePerKwh).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.ElectricCostVnd).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.WaterOld).HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.WaterNew).HasPrecision(12, 2).IsRequired();
        builder.Property(x => x.WaterRatePerUnitVnd).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.WaterCostVnd).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.ServiceFeeVnd).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.TotalAmountVnd).HasPrecision(18, 2).IsRequired();
        builder.Property(x => x.ZaloMessageTemplate).HasMaxLength(1000).IsRequired();

        builder.HasOne<Room>()
            .WithMany()
            .HasForeignKey(x => x.RoomId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.RoomId, x.BillingYear, x.BillingMonth })
            .IsUnique()
            .HasDatabaseName("ux_monthly_bills_room_period");
    }
}
