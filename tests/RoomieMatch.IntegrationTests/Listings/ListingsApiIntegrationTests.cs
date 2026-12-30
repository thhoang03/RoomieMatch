using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using RoomieMatch.Application.Billing;
using RoomieMatch.Application.Contracts;
using RoomieMatch.Application.Listings;
using RoomieMatch.Domain.Common;
using RoomieMatch.Domain.Listings;

namespace RoomieMatch.IntegrationTests.Listings;

public sealed class ListingsApiIntegrationTests : IClassFixture<ListingsApiFactory>
{
    private readonly ListingsApiFactory _factory;

    public ListingsApiIntegrationTests(ListingsApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task AcceptanceScenario1And2_PublishThenOccupy_ShouldAppearAndDisappearFromPublicFeed()
    {
        var landlordId = Guid.NewGuid();
        var landlordClient = _factory.CreateClientAs(landlordId, "Landlord");
        var publicClient = _factory.CreateClient();

        // Given landlord creates house + room P201 with complete transparent fees and valid image
        var house = await CreateHouseAsync(landlordClient, "Trọ Hòa Lạc AC1", HoaLacArea.TanXa);
        var room = await CreateRoomAsync(landlordClient, house.Id, "P201", rent: 3_100_000m);
        await UploadValidJpegAsync(landlordClient, room.Id);

        // When 1-Click Publish (SPEC AC #1)
        var publishResp = await landlordClient.PostAsync($"/api/v1/landlord/rooms/{room.Id}/publish", null);
        publishResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Then room appears on GET /api/v1/rooms and IRoomReadService returns summary
        var feed = await publicClient.GetFromJsonAsync<PagedResult<RoomListItemDto>>("/api/v1/rooms?pageSize=50");
        feed!.Items.Should().Contain(i => i.Id == room.Id && i.RoomCode == "P201");

        // EARS[SAAS-003]: Exact preliminary PCCC disclaimer
        var detail = await publicClient.GetFromJsonAsync<RoomDetailDto>($"/api/v1/rooms/{room.Id}");
        detail!.SafetyDisclaimer.Should().Be("Thông tin an toàn sơ bộ do chủ trọ/CTV ghi nhận");
        detail.SafetyDisclaimer.ToLowerInvariant().Should().NotContain("đạt chuẩn pccc pháp lý");

        using (var scope = _factory.Services.CreateScope())
        {
            var reader = scope.ServiceProvider.GetRequiredService<IRoomReadService>();
            var summary = await reader.GetPublicRoomSummaryAsync(room.Id, CancellationToken.None);
            summary.Should().NotBeNull();
            summary!.AreaName.Should().Be("Tân Xã");
        }

        // When landlord marks room Occupied (SPEC AC #2)
        var statusResp = await landlordClient.PatchAsJsonAsync(
            $"/api/v1/landlord/rooms/{room.Id}/status",
            new ChangeRoomStatusRequest(RoomStatus.Occupied));
        statusResp.StatusCode.Should().Be(HttpStatusCode.OK);

        // Then room disappears immediately from GET /api/v1/rooms and detail returns 404
        var feedAfter = await publicClient.GetFromJsonAsync<PagedResult<RoomListItemDto>>("/api/v1/rooms?pageSize=50");
        feedAfter!.Items.Should().NotContain(i => i.Id == room.Id);

        var detailAfter = await publicClient.GetAsync($"/api/v1/rooms/{room.Id}");
        detailAfter.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task AcceptanceScenario3_InvalidMeterReading_ShouldReturn400WithErrorCode()
    {
        var landlordClient = _factory.CreateClientAs(Guid.NewGuid(), "Landlord");
        var house = await CreateHouseAsync(landlordClient, "Trọ Bill Test", HoaLacArea.ThachHoa);
        var room = await CreateRoomAsync(landlordClient, house.Id, "B101", rent: 2_800_000m);

        // Invalid: ElectricNew (120) < ElectricOld (150)
        var badResp = await landlordClient.PostAsJsonAsync(
            $"/api/v1/landlord/rooms/{room.Id}/bills",
            new CreateMonthlyBillRequest(2026, 12, 150m, 120m, 10m, 12m, 20_000m));

        badResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var badCode = await ReadProblemCodeAsync(badResp);
        badCode.Should().Be(ErrorCodes.BillInvalidMeterReading);

        // Valid bill returns 201 + Zalo template
        var okResp = await landlordClient.PostAsJsonAsync(
            $"/api/v1/landlord/rooms/{room.Id}/bills",
            new CreateMonthlyBillRequest(2026, 12, 100m, 140m, 10m, 13m, 20_000m));

        okResp.StatusCode.Should().Be(HttpStatusCode.Created);
        var bill = await okResp.Content.ReadFromJsonAsync<MonthlyBillDto>();
        bill!.TotalAmountVnd.Should().Be(2_800_000m + 140_000m + 60_000m + 150_000m);
        bill.ZaloMessageTemplate.Should().Contain("B101");
    }

    [Fact]
    public async Task PublishRoom_WithoutFeesOrMedia_ShouldReturn400MissingTransparentFees()
    {
        var landlordClient = _factory.CreateClientAs(Guid.NewGuid(), "Landlord");
        var house = await CreateHouseAsync(landlordClient, "Trọ Thiếu Phí", HoaLacArea.PhuHuu);
        var roomResp = await landlordClient.PostAsJsonAsync(
            $"/api/v1/landlord/boarding-houses/{house.Id}/rooms",
            new CreateOrUpdateRoomRequest("M101", 20m, 2_500_000m, 2_500_000m, 0m, "", 0m, false, false, null));
        var room = await roomResp.Content.ReadFromJsonAsync<RoomDetailDto>();

        var publishResp = await landlordClient.PostAsync($"/api/v1/landlord/rooms/{room!.Id}/publish", null);
        publishResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ReadProblemCodeAsync(publishResp)).Should().Be(ErrorCodes.RoomMissingTransparentFees);
    }

    [Fact]
    public async Task Idor_LandlordAModifyingLandlordBRoom_ShouldReturn403ForbiddenOwner()
    {
        var landlordA = _factory.CreateClientAs(Guid.NewGuid(), "Landlord");
        var landlordB = _factory.CreateClientAs(Guid.NewGuid(), "Landlord");

        var houseB = await CreateHouseAsync(landlordB, "Trọ Chủ B", HoaLacArea.BinhYen);
        var roomB = await CreateRoomAsync(landlordB, houseB.Id, "B202", rent: 3_000_000m);

        var getResp = await landlordA.GetAsync($"/api/v1/landlord/rooms/{roomB.Id}");
        getResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await ReadProblemCodeAsync(getResp)).Should().Be(ErrorCodes.RoomForbiddenOwner);

        var patchResp = await landlordA.PatchAsJsonAsync(
            $"/api/v1/landlord/rooms/{roomB.Id}/status",
            new ChangeRoomStatusRequest(RoomStatus.Occupied));
        patchResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var billResp = await landlordA.PostAsJsonAsync(
            $"/api/v1/landlord/rooms/{roomB.Id}/bills",
            new CreateMonthlyBillRequest(2026, 12, 10m, 20m, 1m, 2m, 20_000m));
        billResp.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task ActiveEscrow_ShouldBlockManualOccupyAndDeleteWith409()
    {
        var landlord = _factory.CreateClientAs(Guid.NewGuid(), "Landlord");
        var house = await CreateHouseAsync(landlord, "Trọ Có Cọc", HoaLacArea.TanXa);
        var room = await CreateRoomAsync(landlord, house.Id, "E301", rent: 3_500_000m);

        _factory.ReservationGuard.SetActiveEscrow(room.Id, true);

        var statusResp = await landlord.PatchAsJsonAsync(
            $"/api/v1/landlord/rooms/{room.Id}/status",
            new ChangeRoomStatusRequest(RoomStatus.Occupied));
        statusResp.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ReadProblemCodeAsync(statusResp)).Should().Be(ErrorCodes.RoomActiveEscrowExists);

        var deleteResp = await landlord.DeleteAsync($"/api/v1/landlord/rooms/{room.Id}");
        deleteResp.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ReadProblemCodeAsync(deleteResp)).Should().Be(ErrorCodes.RoomActiveEscrowExists);

        _factory.ReservationGuard.SetActiveEscrow(room.Id, false);
        var deleteOk = await landlord.DeleteAsync($"/api/v1/landlord/rooms/{room.Id}");
        deleteOk.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task UploadMedia_WithFakeJpgOrOversizedImage_ShouldReturn400()
    {
        var landlord = _factory.CreateClientAs(Guid.NewGuid(), "Landlord");
        var house = await CreateHouseAsync(landlord, "Trọ Upload Test", HoaLacArea.TanXa);
        var room = await CreateRoomAsync(landlord, house.Id, "U101", rent: 2_900_000m);

        var fakeResp = await UploadFileAsync(landlord, room.Id, "fake.jpg", "image/jpeg", Encoding.UTF8.GetBytes("FAKE_CONTENT"));
        fakeResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var oversized = new byte[ListingConstants.MaxImageSizeBytes + 1];
        oversized[0] = 0xFF;
        oversized[1] = 0xD8;
        oversized[2] = 0xFF;
        var bigResp = await UploadFileAsync(landlord, room.Id, "big.jpg", "image/jpeg", oversized);
        bigResp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task SearchRooms_ShouldSortVipThenBlueTickThenNewest_AndEnforceAdminRole()
    {
        var landlord = _factory.CreateClientAs(Guid.NewGuid(), "Landlord");
        var admin = _factory.CreateClientAs(Guid.NewGuid(), "Admin");
        var publicClient = _factory.CreateClient();

        var house = await CreateHouseAsync(landlord, "Trọ Xếp Hạng", HoaLacArea.BinhYen);

        var oldNormal = await CreateRoomAsync(landlord, house.Id, "R1-OLD", rent: 4_100_000m);
        await UploadValidJpegAsync(landlord, oldNormal.Id);
        await landlord.PostAsync($"/api/v1/landlord/rooms/{oldNormal.Id}/publish", null);

        await Task.Delay(20);
        var blueTick = await CreateRoomAsync(landlord, house.Id, "R2-BLUE", rent: 4_150_000m);
        await UploadValidJpegAsync(landlord, blueTick.Id);
        await landlord.PostAsync($"/api/v1/landlord/rooms/{blueTick.Id}/publish", null);

        await Task.Delay(20);
        var newNormal = await CreateRoomAsync(landlord, house.Id, "R3-NEW", rent: 4_120_000m);
        await UploadValidJpegAsync(landlord, newNormal.Id);
        await landlord.PostAsync($"/api/v1/landlord/rooms/{newNormal.Id}/publish", null);

        await Task.Delay(20);
        var vip = await CreateRoomAsync(landlord, house.Id, "R4-VIP", rent: 4_180_000m);
        await UploadValidJpegAsync(landlord, vip.Id);
        await landlord.PostAsync($"/api/v1/landlord/rooms/{vip.Id}/publish", null);

        // Landlord cannot verify Blue Tick
        var forbiddenVerify = await landlord.PostAsync($"/api/v1/admin/rooms/{blueTick.Id}/verify-blue-tick", null);
        forbiddenVerify.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Admin verifies Blue Tick and activates VIP
        (await admin.PostAsync($"/api/v1/admin/rooms/{blueTick.Id}/verify-blue-tick", null))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await admin.PostAsJsonAsync($"/api/v1/admin/rooms/{vip.Id}/activate-vip", new ActivateVipRequest(30)))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await publicClient.GetFromJsonAsync<PagedResult<RoomListItemDto>>(
            "/api/v1/rooms?area=BinhYen&minPrice=4000000&maxPrice=4300000&pageSize=50");

        result!.Items.Select(i => i.RoomCode).Should().ContainInOrder("R4-VIP", "R2-BLUE", "R3-NEW", "R1-OLD");

        // PageSize > 50 rejected
        var badPage = await publicClient.GetAsync("/api/v1/rooms?pageSize=51");
        badPage.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    private static async Task<BoardingHouseDto> CreateHouseAsync(HttpClient client, string name, HoaLacArea area)
    {
        var resp = await client.PostAsJsonAsync("/api/v1/landlord/boarding-houses",
            new CreateBoardingHouseRequest(name, area, "Thôn 3 Hòa Lạc", 1.5m, new SafetyChecklistDto(true, true, true, false)));
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<BoardingHouseDto>())!;
    }

    private static async Task<RoomDetailDto> CreateRoomAsync(HttpClient client, Guid houseId, string code, decimal rent)
    {
        var resp = await client.PostAsJsonAsync(
            $"/api/v1/landlord/boarding-houses/{houseId}/rooms",
            new CreateOrUpdateRoomRequest(code, 25m, rent, rent, 3_500m, "100.000đ/người", 150_000m, true, true, null));
        resp.EnsureSuccessStatusCode();
        return (await resp.Content.ReadFromJsonAsync<RoomDetailDto>())!;
    }

    private static Task<HttpResponseMessage> UploadValidJpegAsync(HttpClient client, Guid roomId) =>
        UploadFileAsync(client, roomId, "room.jpg", "image/jpeg", SafeMediaStorageTests.ValidJpegBytes());

    private static async Task<HttpResponseMessage> UploadFileAsync(
        HttpClient client,
        Guid roomId,
        string fileName,
        string contentType,
        byte[] content)
    {
        using var form = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(content);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(fileContent, "file", fileName);
        form.Add(new StringContent("0"), "displayOrder");
        return await client.PostAsync($"/api/v1/landlord/rooms/{roomId}/media", form);
    }

    private static async Task<string?> ReadProblemCodeAsync(HttpResponseMessage response)
    {
        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        return doc.RootElement.TryGetProperty("code", out var codeEl) ? codeEl.GetString() : null;
    }
}
