using Microsoft.Extensions.Configuration;
using RoomieMatch.Application.Listings;
using RoomieMatch.Domain.Common;
using RoomieMatch.Domain.Listings;

namespace RoomieMatch.Infrastructure.Storage;

/// <summary>
/// Validates extension, MIME type, real magic bytes, and size limits before writing uploads
/// using server-generated filenames to prevent path traversal.
/// </summary>
public sealed class SafeMediaStorage : ISafeMediaStorage
{
    private const int HeaderBufferLength = 16;

    private static readonly Dictionary<string, (RoomMediaType MediaType, string CanonicalMime)> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            [".jpg"] = (RoomMediaType.Image, "image/jpeg"),
            [".jpeg"] = (RoomMediaType.Image, "image/jpeg"),
            [".png"] = (RoomMediaType.Image, "image/png"),
            [".webp"] = (RoomMediaType.Image, "image/webp"),
            [".mp4"] = (RoomMediaType.WalkthroughVideo, "video/mp4"),
            [".webm"] = (RoomMediaType.WalkthroughVideo, "video/webm")
        };

    private static readonly HashSet<string> AllowedImageMimes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp"
    };

    private static readonly HashSet<string> AllowedVideoMimes = new(StringComparer.OrdinalIgnoreCase)
    {
        "video/mp4", "video/webm"
    };

    private readonly string _uploadRootPath;

    public SafeMediaStorage(IConfiguration configuration)
    {
        var configured = configuration["Storage:UploadRootPath"];
        var basePath = string.IsNullOrWhiteSpace(configured)
            ? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "rooms")
            : configured;

        _uploadRootPath = Path.GetFullPath(basePath);
    }

    public async Task<SavedMediaResult> SaveAsync(MediaUploadRequest request, CancellationToken cancellationToken)
    {
        var (ext, mediaType, canonicalMime) = ValidateMetadata(request);
        var buffer = await ReadStreamBoundedAsync(request.Content, mediaType, cancellationToken);

        ValidateMagicBytes(buffer.AsSpan(0, Math.Min(buffer.Length, HeaderBufferLength)), ext, mediaType);

        Directory.CreateDirectory(_uploadRootPath);
        var safeFileName = $"{Guid.NewGuid():N}{ext}";
        var fullTargetPath = ResolveSafePath(safeFileName);

        await File.WriteAllBytesAsync(fullTargetPath, buffer, cancellationToken);

        return new SavedMediaResult(
            Url: $"/uploads/rooms/{safeFileName}",
            SafeFileName: safeFileName,
            ContentType: canonicalMime,
            SizeBytes: buffer.LongLength,
            MediaType: mediaType);
    }

    private static (string Ext, RoomMediaType MediaType, string CanonicalMime) ValidateMetadata(
        MediaUploadRequest request)
    {
        var sanitizedName = Path.GetFileName(request.OriginalFileName ?? string.Empty);
        if (string.IsNullOrWhiteSpace(sanitizedName) || sanitizedName.Contains("..", StringComparison.Ordinal))
        {
            throw new DomainException(ErrorCodes.ValidationError, "Tên tệp tải lên không hợp lệ.");
        }

        var ext = Path.GetExtension(sanitizedName).ToLowerInvariant();
        if (!AllowedExtensions.TryGetValue(ext, out var entry))
        {
            throw new DomainException(
                ErrorCodes.ValidationError,
                "Chỉ chấp nhận ảnh (jpg, jpeg, png, webp) hoặc video walkthrough 15s (mp4, webm).");
        }

        var declaredMime = (request.ContentType ?? string.Empty).Trim().ToLowerInvariant();
        var mimeAllowed = entry.MediaType == RoomMediaType.Image
            ? AllowedImageMimes.Contains(declaredMime)
            : AllowedVideoMimes.Contains(declaredMime);

        if (!mimeAllowed || !string.Equals(declaredMime, entry.CanonicalMime, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(ErrorCodes.ValidationError, "MIME type không khớp với phần mở rộng tệp.");
        }

        var maxBytes = entry.MediaType == RoomMediaType.Image
            ? ListingConstants.MaxImageSizeBytes
            : ListingConstants.MaxVideoSizeBytes;

        if (request.SizeBytes <= 0 || request.SizeBytes > maxBytes)
        {
            var limitMb = entry.MediaType == RoomMediaType.Image ? 5 : 30;
            throw new DomainException(ErrorCodes.ValidationError, $"Dung lượng tệp phải lớn hơn 0 và tối đa {limitMb} MB.");
        }

        return (ext, entry.MediaType, entry.CanonicalMime);
    }

    private static async Task<byte[]> ReadStreamBoundedAsync(
        Stream stream,
        RoomMediaType mediaType,
        CancellationToken cancellationToken)
    {
        var maxBytes = mediaType == RoomMediaType.Image
            ? ListingConstants.MaxImageSizeBytes
            : ListingConstants.MaxVideoSizeBytes;

        using var memory = new MemoryStream();
        var chunk = new byte[81920];
        long totalRead = 0;

        while (true)
        {
            var bytesRead = await stream.ReadAsync(chunk, cancellationToken);
            if (bytesRead == 0)
            {
                break;
            }

            totalRead += bytesRead;
            if (totalRead > maxBytes)
            {
                throw new DomainException(ErrorCodes.ValidationError, "Dung lượng thực tế vượt quá giới hạn cho phép.");
            }

            memory.Write(chunk, 0, bytesRead);
        }

        if (totalRead == 0)
        {
            throw new DomainException(ErrorCodes.ValidationError, "Nội dung tệp rỗng.");
        }

        return memory.ToArray();
    }

    private static void ValidateMagicBytes(ReadOnlySpan<byte> header, string ext, RoomMediaType mediaType)
    {
        var valid = mediaType == RoomMediaType.Image
            ? IsValidImageSignature(header, ext)
            : IsValidVideoSignature(header, ext);

        if (!valid)
        {
            throw new DomainException(
                ErrorCodes.ValidationError,
                "Định dạng thực tế (magic bytes) của tệp không khớp với phần mở rộng.");
        }
    }

    private static bool IsValidImageSignature(ReadOnlySpan<byte> header, string ext) => ext switch
    {
        ".jpg" or ".jpeg" => header.Length >= 3
            && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
        ".png" => header.Length >= 8
            && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
            && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
        ".webp" => header.Length >= 12
            && header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46
            && header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
        _ => false
    };

    private static bool IsValidVideoSignature(ReadOnlySpan<byte> header, string ext) => ext switch
    {
        ".mp4" => header.Length >= 8
            && header[4] == 0x66 && header[5] == 0x74 && header[6] == 0x79 && header[7] == 0x70,
        ".webm" => header.Length >= 4
            && header[0] == 0x1A && header[1] == 0x45 && header[2] == 0xDF && header[3] == 0xA3,
        _ => false
    };

    private string ResolveSafePath(string safeFileName)
    {
        var candidate = Path.GetFullPath(Path.Combine(_uploadRootPath, safeFileName));
        var normalizedRoot = _uploadRootPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            + Path.DirectorySeparatorChar;

        if (!candidate.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainException(ErrorCodes.ValidationError, "Phát hiện đường dẫn tệp không an toàn.");
        }

        return candidate;
    }
}
