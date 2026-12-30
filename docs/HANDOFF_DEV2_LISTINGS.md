# HANDOFF — Dev 2 (`feat-landlord-saas-listings`)

- **Branch:** `feat/landlord-saas-api` (commit `6eb0e69`)
- **Ngày bàn giao:** 30/12/2026
- **Người thực hiện:** Dev 2 (Marketplace & SaaS)
- **Người nhận:** Dev 1 (Auth & Matching) · Dev 3 (Escrow, E-Contract & QA Lead)

---

## 1. Hành động bắt buộc cho Dev 1 & Dev 3 trước khi code
```powershell
git checkout main
git pull origin main
```
> **Quan trọng:** Phân hệ Listings đã thêm migration `20261230090525_AddListingsModule` và cập nhật `AppDbContextModelSnapshot.cs`. Vui lòng pull `main` mới nhất trước khi tạo bất kỳ EF Core migration nào tiếp theo để tránh lệch snapshot.

---

## 2. Điểm tích hợp kỹ thuật (Shared Contracts M0)

| Contract / Hook | Trạng thái | Ghi chú tích hợp |
| :--- | :--- | :--- |
| **`IRoomReadService`** | **Bản thật** (`RoomReadService`) | Đã thay `StubRoomReadService` bên trong `AddListingsModule()`. Chỉ trả `RoomSummaryDto` cho phòng `Status == Vacant && IsPublishedToMarketplace` (`.AsNoTracking()`, không N+1). **Dev 1 dùng thẳng cho Dual-Profile & mặt 2 thẻ quẹt.** |
| **`IRoomReservationGuard`** | **Đang dùng stub** (trả `false`) | `LandlordListingsService` đã gọi guard này khi xóa phòng hoặc đổi trạng thái rời `Vacant`. Khi Dev 3 xong, chỉ cần `services.Replace(ServiceDescriptor.Scoped<IRoomReservationGuard, ...>())` trong `AddEscrowModule()` — không cần sửa code Dev 2. |
| **`ICurrentUserService`** | **Đang dùng** | Toàn bộ endpoint `LandlordRoomsController` lấy `LandlordId` từ `ClaimsPrincipal` (`403 ROOM_FORBIDDEN_OWNER` khi sai chủ sở hữu). |
| **Route `/escrow/{roomId}`** | **Đã nối link chờ Dev 3** | Trang chi tiết `/rooms/{id}` có nút sticky **"Đặt cọc giữ chỗ an toàn 48h"** trỏ thẳng sang `/escrow/{roomId}`. |
| **Route `/auth/login`** | **Đã nối link chờ Dev 1** | `/landlord/dashboard` (`Landlord`) và `/admin/verify` (`Admin`) hiển thị hướng dẫn đăng nhập khi chưa có session. |

---

## 3. Phạm vi file đã sửa / tạo

- **2 file dùng chung (chỉ sửa tối thiểu):**
  - `src/RoomieMatch.Infrastructure/Persistence/AppDbContext.cs` — thêm 4 `DbSet<T>`: `BoardingHouses`, `Rooms`, `RoomMedia`, `MonthlyBills`.
  - `src/RoomieMatch.Infrastructure/DependencyInjection.cs` — đăng ký services trong `AddListingsModule()`.
- **Domain (`src/RoomieMatch.Domain/Listings/`):** `ListingEnums.cs`, `ListingConstants.cs`, `BoardingHouse.cs`, `Room.cs`, `RoomMedia.cs`, `MonthlyBill.cs`.
- **Application (`src/RoomieMatch.Application/`):** `Listings/` (DTOs, Interfaces, Validators), `Billing/BillingContracts.cs`.
- **Infrastructure (`src/RoomieMatch.Infrastructure/`):** `Storage/SafeMediaStorage.cs` (extension + MIME + magic bytes + 5MB/30MB + chống path traversal), `Listings/` (`LandlordListingsService`, `BillingService`, `RoomCatalogService`, `AdminVerifyService`, `RoomReadService`, `ListingsMapping`), `Persistence/Configurations/` (`BoardingHouse`, `Room`, `RoomMedia`, `MonthlyBill`), `Persistence/Migrations/20261230090525_AddListingsModule.cs`.
- **Web (`src/RoomieMatch.Web/`):**
  - Controllers: `LandlordRoomsController`, `RoomsController`, `AdminVerifyController`.
  - Razor Pages: `/`, `/rooms`, `/rooms/{id}`, `/landlord/dashboard` (đã nối nút **Lưu checklist** PCCC sơ bộ), `/admin/verify`.
  - Assets riêng: `wwwroot/css/listings.css`, `wwwroot/js/listings.js`, `wwwroot/js/landlord-dashboard.js`.
- **Tests:**
  - `tests/RoomieMatch.UnitTests/Listings/`, `tests/RoomieMatch.UnitTests/Billing/` (34 tests).
  - `tests/RoomieMatch.IntegrationTests/Listings/` (14 tests gồm `SafeMediaStorageTests` và `ListingsApiIntegrationTests`).

---

## 4. Trạng thái Validation Gate (L1–L4)

- **L1 (`dotnet format`, `build`, `test`):**
  - `dotnet format --verify-no-changes`: **PASS** (đã chạy trên máy local).
  - `dotnet build`: **0 Warning(s), 0 Error(s)** (`TreatWarningsAsErrors=true`).
  - `dotnet test`: **48/48 Passed** (`UnitTests`: 34/34, `IntegrationTests`: 14/14).
  - Code Coverage: `RoomieMatch.Domain` **81.81%** (UnitTests) · `RoomieMatch.Application` **89.45%** (IntegrationTests).
- **L2 (Spec EARS & Scope Guard):**
  - Đủ 6 mã `EARS[SAAS-001..006]` có comment trace trong code và test xác minh.
  - Không có tính năng Out of Scope (không filter tuyến bus/sạc xe điện, không affiliate, không Zalo ZNS tự động, không AI đo ảnh 0.5x, không thu phí sinh viên).
- **L3 (Security & Legal):**
  - Anti-IDOR kiểm tra trên cả 12 action của `LandlordRoomsController`.
  - Exact PCCC disclaimer (`EARS[SAAS-003]`): *"Thông tin an toàn sơ bộ do chủ trọ/CTV ghi nhận"* (không chứa cụm *"đạt chuẩn PCCC pháp lý"*).
  - Không có `TODO`, `HACK`, `Console.WriteLine`, `FromSqlRaw`, `.Result`/`.Wait()`.

---

## 5. Lưu ý còn lại cho Staging / Production & QA

1. **EF Core Migration cho PostgreSQL:** `20261230090525_AddListingsModule.cs` được sinh bằng provider dev `Sqlite` (`TEXT`/`INTEGER`); khi triển khai PostgreSQL (Npgsql), cần kiểm tra/sinh migration tương ứng.
2. **Tối ưu sort `GET /api/v1/rooms`:** hiện sort `VIP → Blue Tick → UpdatedAtUtc desc` sau projection để tương thích đồng nhất cả SQLite lẫn PostgreSQL (`DateTimeOffset`); với dữ liệu production lớn trên PostgreSQL nên tách nhánh `OrderBy` trực tiếp trên SQL.
3. **Điểm Dev 3 cần review:** chống IDOR trong `LandlordRoomsController.cs` + `LandlordListingsService.cs` + `BillingService.cs`.
