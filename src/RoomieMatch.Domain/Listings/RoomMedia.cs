using RoomieMatch.Domain.Common;

namespace RoomieMatch.Domain.Listings;

public sealed class RoomMedia : EntityBase
{
    private RoomMedia()
    {
    }

    public Guid RoomId { get; init; }
    public RoomMediaType MediaType { get; private set; }
    public string Url { get; private set; } = string.Empty;
    public string OriginalFileName { get; private set; } = string.Empty;
    public string ContentType { get; private set; } = string.Empty;
    public long SizeBytes { get; private set; }
    public int DisplayOrder { get; private set; }

    public static RoomMedia Create(
        Guid roomId,
        RoomMediaType mediaType,
        string url,
        string originalFileName,
        string contentType,
        long sizeBytes,
        int displayOrder = 0)
    {
        ValidateInput(roomId, mediaType, url, originalFileName, contentType, sizeBytes);

        return new RoomMedia
        {
            RoomId = roomId,
            MediaType = mediaType,
            Url = url.Trim(),
            OriginalFileName = originalFileName.Trim(),
            ContentType = contentType.Trim().ToLowerInvariant(),
            SizeBytes = sizeBytes,
            DisplayOrder = Math.Max(0, displayOrder)
        };
    }

    private static void ValidateInput(
        Guid roomId,
        RoomMediaType mediaType,
        string url,
        string originalFileName,
        string contentType,
        long sizeBytes)
    {
        if (roomId == Guid.Empty)
        {
            throw new DomainException(ErrorCodes.ValidationError, "RoomId không hợp lệ.");
        }

        if (!Enum.IsDefined(mediaType))
        {
            throw new DomainException(ErrorCodes.ValidationError, "Loại media không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(url) || url.Trim().Length > ListingConstants.MaxUrlLength)
        {
            throw new DomainException(ErrorCodes.ValidationError, "Đường dẫn media không hợp lệ.");
        }

        if (string.IsNullOrWhiteSpace(originalFileName) || string.IsNullOrWhiteSpace(contentType))
        {
            throw new DomainException(ErrorCodes.ValidationError, "Thông tin tệp media không đầy đủ.");
        }

        var maxBytes = mediaType == RoomMediaType.WalkthroughVideo
            ? ListingConstants.MaxVideoSizeBytes
            : ListingConstants.MaxImageSizeBytes;

        if (sizeBytes <= 0 || sizeBytes > maxBytes)
        {
            throw new DomainException(ErrorCodes.ValidationError, "Dung lượng tệp vượt quá giới hạn cho phép.");
        }
    }
}
