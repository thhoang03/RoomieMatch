using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RoomieMatch.Domain.Listings;

namespace RoomieMatch.Infrastructure.Persistence.Configurations;

internal sealed class RoomMediaConfiguration : IEntityTypeConfiguration<RoomMedia>
{
    public void Configure(EntityTypeBuilder<RoomMedia> builder)
    {
        builder.ToTable("room_media");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.RoomId).IsRequired();
        builder.Property(x => x.MediaType).HasConversion<int>().IsRequired();
        builder.Property(x => x.Url).HasMaxLength(ListingConstants.MaxUrlLength).IsRequired();
        builder.Property(x => x.OriginalFileName).HasMaxLength(255).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(100).IsRequired();
        builder.Property(x => x.SizeBytes).IsRequired();
        builder.Property(x => x.DisplayOrder).IsRequired();

        builder.HasIndex(x => x.RoomId).HasDatabaseName("ix_room_media_room_id");
    }
}
