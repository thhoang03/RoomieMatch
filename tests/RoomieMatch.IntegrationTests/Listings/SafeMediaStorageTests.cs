using System.Text;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using RoomieMatch.Application.Listings;
using RoomieMatch.Domain.Common;
using RoomieMatch.Domain.Listings;
using RoomieMatch.Infrastructure.Storage;

namespace RoomieMatch.IntegrationTests.Listings;

public sealed class SafeMediaStorageTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), $"roomiematch-storage-{Guid.NewGuid():N}");
    private readonly SafeMediaStorage _storage;

    public SafeMediaStorageTests()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Storage:UploadRootPath"] = _tempDir
            })
            .Build();

        _storage = new SafeMediaStorage(config);
    }

    public static byte[] ValidJpegBytes() => [0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10, 0x4A, 0x46, 0x49, 0x46];
    public static byte[] ValidPngBytes() => [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00];
    public static byte[] ValidWebpBytes() =>
        [0x52, 0x49, 0x46, 0x46, 0x24, 0x00, 0x00, 0x00, 0x57, 0x45, 0x42, 0x50];
    public static byte[] ValidMp4Bytes() =>
        [0x00, 0x00, 0x00, 0x18, 0x66, 0x74, 0x79, 0x70, 0x69, 0x73, 0x6F, 0x6D];
    public static byte[] ValidWebmBytes() =>
        [0x1A, 0x45, 0xDF, 0xA3, 0x01, 0x00, 0x00, 0x00];

    [Fact]
    public async Task SaveAsync_WithValidJpegAndTraversalName_ShouldStoreUnderSafeGuidFilename()
    {
        await using var stream = new MemoryStream(ValidJpegBytes());
        var result = await _storage.SaveAsync(
            new MediaUploadRequest(stream, "../../evil.jpg", "image/jpeg", stream.Length),
            CancellationToken.None);

        result.MediaType.Should().Be(RoomMediaType.Image);
        result.Url.Should().StartWith("/uploads/rooms/").And.EndWith(".jpg");
        result.SafeFileName.Should().NotContain("..").And.NotContain("evil");
        File.Exists(Path.Combine(_tempDir, result.SafeFileName)).Should().BeTrue();
    }

    [Fact]
    public async Task SaveAsync_WithValidPngWebpMp4Webm_ShouldSucceed()
    {
        var cases = new[]
        {
            (Data: ValidPngBytes(), Name: "room.png", Mime: "image/png", Type: RoomMediaType.Image),
            (Data: ValidWebpBytes(), Name: "room.webp", Mime: "image/webp", Type: RoomMediaType.Image),
            (Data: ValidMp4Bytes(), Name: "tour.mp4", Mime: "video/mp4", Type: RoomMediaType.WalkthroughVideo),
            (Data: ValidWebmBytes(), Name: "tour.webm", Mime: "video/webm", Type: RoomMediaType.WalkthroughVideo)
        };

        foreach (var item in cases)
        {
            await using var stream = new MemoryStream(item.Data);
            var saved = await _storage.SaveAsync(
                new MediaUploadRequest(stream, item.Name, item.Mime, stream.Length),
                CancellationToken.None);
            saved.MediaType.Should().Be(item.Type);
        }
    }

    [Fact]
    public async Task SaveAsync_WithFakeJpgMagicBytes_ShouldReject()
    {
        var fakeBytes = Encoding.UTF8.GetBytes("not-a-real-jpeg-image");
        await using var stream = new MemoryStream(fakeBytes);

        var act = () => _storage.SaveAsync(
            new MediaUploadRequest(stream, "fake.jpg", "image/jpeg", fakeBytes.Length),
            CancellationToken.None);

        var ex = await act.Should().ThrowAsync<DomainException>();
        ex.Which.Code.Should().Be(ErrorCodes.ValidationError);
    }

    [Fact]
    public async Task SaveAsync_WithOversizedImageAndVideo_ShouldReject()
    {
        var bigImage = new byte[ListingConstants.MaxImageSizeBytes + 1];
        bigImage[0] = 0xFF;
        bigImage[1] = 0xD8;
        bigImage[2] = 0xFF;
        await using (var imgStream = new MemoryStream(bigImage))
        {
            var act = () => _storage.SaveAsync(
                new MediaUploadRequest(imgStream, "big.jpg", "image/jpeg", bigImage.Length),
                CancellationToken.None);
            await act.Should().ThrowAsync<DomainException>();
        }

        var bigVideo = new byte[ListingConstants.MaxVideoSizeBytes + 1];
        bigVideo[4] = 0x66;
        bigVideo[5] = 0x74;
        bigVideo[6] = 0x79;
        bigVideo[7] = 0x70;
        await using (var vidStream = new MemoryStream(bigVideo))
        {
            var act = () => _storage.SaveAsync(
                new MediaUploadRequest(vidStream, "big.mp4", "video/mp4", bigVideo.Length),
                CancellationToken.None);
            await act.Should().ThrowAsync<DomainException>();
        }
    }

    [Fact]
    public async Task SaveAsync_WithMismatchedExtensionAndMime_ShouldReject()
    {
        await using var stream = new MemoryStream(ValidPngBytes());
        var act = () => _storage.SaveAsync(
            new MediaUploadRequest(stream, "photo.png", "image/jpeg", stream.Length),
            CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>();
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }
}
