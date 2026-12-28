# BỘ PROMPT GEN CODE — DEV 2 (Marketplace & SaaS: Landlord, Listings & Billing)

> **Phạm vi sở hữu:** `feat-landlord-saas-listings` (`EARS[SAAS-001..006]`), `SafeMediaStorage`, `IRoomReadService` thật, UI Trang chủ `/`, `/rooms`, `/rooms/{id}`, `/landlord/dashboard`, `/admin/verify`.
> **Điều kiện bắt đầu:** Pull `main` sau khi Dev 1 đã merge **M0 (`feat/foundation-init`)**.

---

## Prompt 2.0 — Kiểm tra Agent hiểu Hiến pháp & Ranh giới Dev 2
```text
Bạn đang hỗ trợ DEV 2 (Marketplace & SaaS Engineer) xây dựng dự án RoomieMatch Hòa Lạc (.NET 8).
Hãy đọc toàn bộ:
- AGENTS.md
- CLAUDE.md
- .sdd/constitution.md
- .sdd/constraints/business-and-safety.md
- .sdd/specs/feat-landlord-saas-listings/SPEC.md
- docs/TEAM_DIVISION_3_PEOPLE.md
- design-system/roomiematch-hoa-lac/MASTER.md

Trả lời ngắn gọn 3 ý trước khi viết code:
1. Liệt kê phạm vi thư mục ĐƯỢC PHÉP sửa của Dev 2 (tuyệt đối không sửa code Auth/Matching của Dev 1 hay Escrow của Dev 3).
2. Nêu chính xác các quy định pháp lý PCCC (`EARS[SAAS-003]`), 3 mức phí B2B chuẩn, và danh sách Out of Scope cần tránh.
3. Nêu cách tích hợp với Dev 1 (`IRoomReadService`) và Dev 3 (`IRoomReservationGuard`).
Chưa tạo file hoặc viết code.
```

---

## Prompt 2.1 — CORE Schema & Domain (`BoardingHouse`, `Room`, `MonthlyBill`)
```text
Branch: `feat/landlord-saas-api`.
Đọc `.sdd/specs/feat-landlord-saas-listings/SPEC.md` và `.sdd/constitution.md`.

Lập Execution Plan (CHƯA viết code) cho Domain + Persistence của phân hệ Quản lý trọ:
1. `src/RoomieMatch.Domain/Listings/`:
   - Enums: `RoomStatus` (`Vacant`, `Reserved`, `Occupied`, `Maintenance`), `HoaLacArea` (`TanXa`, `ThachHoa`, `PhuHuu`, `BinhYen`).
   - Entities: `BoardingHouse` (kèm 4 cờ checklist PCCC sơ bộ + `DistanceToFptKm`), `Room` (giá thuê, cọc, điện/kWh, mô tả nước, dịch vụ, `WalkthroughVideoUrl`, `IsBlueTickVerified`, `SafetyInspectedAtUtc`, `VipBoostExpiresAtUtc`), `RoomMedia`, `MonthlyBill`.
   - Domain methods kiểm tra invariant: `PublishToMarketplace()` bắt buộc đủ chi phí minh bạch + ≥ 1 media (`EARS[SAAS-001]`), `ChangeStatus(...)` tự set `IsPublishedToMarketplace = false` khi rời `Vacant` (`EARS[SAAS-002]`), `MonthlyBill.Create(...)` chặn `New < Old` (`EARS[SAAS-004]`).
2. `src/RoomieMatch.Infrastructure/Persistence/Configurations/`: tách riêng từng file `IEntityTypeConfiguration<T>` (`snake_case`, index trên `area`, `status`, `is_published_to_marketplace`, `monthly_rent_vnd`). Chỉ thêm `DbSet<T>` vào `AppDbContext.cs`.
3. Implement `IRoomReadService` thật trong `Listings` để Dev 1 hiển thị Mặt 2 thẻ quẹt Dual-Profile.

KHÔNG thêm bộ lọc tuyến bus hay sạc xe điện riêng lẻ, KHÔNG thêm affiliate xe chuyển trọ/mạng.
DỪNG chờ tôi duyệt trước khi viết code và tạo migration.
```

*(Sau khi duyệt)*:
```text
Plan đã duyệt. Implement Domain + EF Core Configurations + Migration + `IRoomReadService` thật (gắn comment `// EARS[SAAS-001..004]`, method ≤ 40 dòng, file ≤ 300 dòng). Chạy `dotnet build` và `dotnet test` báo cáo kết quả.
```

---

## Prompt 2.2 — Safe Media Storage, Landlord SaaS API & Public Room Search
```text
Tiếp tục branch `feat/landlord-saas-api` (hoặc tạo `feat/rooms-public-api`).
Implement tầng Application + Infrastructure + API Controllers cho Dev 2:
1. `Infrastructure/Storage/SafeMediaStorage.cs`:
   - Kiểm tra đồng thời MIME type, phần mở rộng, **Magic bytes** thực tế và giới hạn dung lượng: Ảnh ≤ `5 MB` (`jpg/png/webp`), Video walkthrough 15s ≤ `30 MB` (`mp4/webm`). Chống path traversal tên file.
2. `LandlordRoomsController` (`[Authorize(Roles = "Landlord")]`):
   - Mọi thao tác đọc/sửa/xóa/publish/bill PHẢI kiểm tra `boardingHouse.LandlordId == _currentUser.UserId` (chống IDOR → trả `403 ROOM_FORBIDDEN_OWNER`, `// EARS[SAAS-006]`).
   - `POST /api/v1/landlord/rooms/{id}/publish` (1-Click Publish, `400 ROOM_MISSING_TRANSPARENT_FEES` nếu thiếu phí hoặc media).
   - `PATCH /api/v1/landlord/rooms/{id}/status`: gọi `IRoomReservationGuard.HasActiveEscrowAsync(id)` — nếu true và cố đổi `Occupied`/xóa → trả `409 ROOM_ACTIVE_ESCROW_EXISTS`. Khi chuyển `Occupied`/`Reserved` → tự tắt `IsPublishedToMarketplace` trong **cùng DB transaction** (`// EARS[SAAS-002]`).
   - `POST /api/v1/landlord/rooms/{id}/bills`: validate `New >= Old` (`400 BILL_INVALID_METER_READING`), tính `TotalAmountVnd` và trả sẵn chuỗi `ZaloMessageTemplate` để chủ trọ 1-click copy (`// EARS[SAAS-004]`).
3. `RoomsController` (Public, `.AsNoTracking()`, no N+1):
   - `GET /api/v1/rooms`: chỉ trả phòng `Vacant && IsPublishedToMarketplace`, lọc theo `area`, `minPrice`, `maxPrice`, `hasAc`, `hasWaterHeater`, `blueTickOnly`. Sắp xếp ưu tiên: (1) `IsVipBoosted` còn hạn → (2) `IsBlueTickVerified` → (3) `UpdatedAtUtc` mới nhất (`// EARS[SAAS-005]`). Phân trang `pageSize <= 50`.
   - `GET /api/v1/rooms/{id}`: trả bảng phí minh bạch + checklist an toàn sơ bộ kèm `SafetyDisclaimer = "Thông tin an toàn sơ bộ do chủ trọ/CTV ghi nhận"` (`// EARS[SAAS-003]`).
4. `AdminVerifyController` (`[Authorize(Roles = "Admin")]`):
   - `POST /api/v1/admin/rooms/{id}/verify-blue-tick` (bật `IsBlueTickVerified = true`, set `SafetyInspectedAtUtc`).
   - `POST /api/v1/admin/rooms/{id}/activate-vip` (cộng 30 ngày `VipBoostExpiresAtUtc`, gói `80.000đ`).
5. Đăng ký toàn bộ DI trong `AddListingsModule()`.

Đầy đủ FluentValidation + Swagger/OpenAPI annotations + ProblemDetails error codes. Chạy `dotnet build` sau khi hoàn tất.
```

---

## Prompt 2.3 — Unit & Integration Tests (`feat-landlord-saas-listings`)
```text
Viết bộ tests xUnit + FluentAssertions tại `tests/RoomieMatch.UnitTests/Listings/` và `tests/RoomieMatch.UnitTests/Billing/` (cộng Integration Test API với WebApplicationFactory):
1. Đầy đủ 3 kịch bản Given-When-Then trong `SPEC.md`.
2. Boundary & Error cases: thiếu giá điện/nước khi publish (`400`), `ElectricNew < ElectricOld` (`400`), Landlord A sửa phòng Landlord B (`403`), xóa/ẩn phòng đang có escrow (`409` mock `IRoomReservationGuard`), upload file giả đuôi `.jpg` (sai magic bytes) & file quá `5MB`/`30MB`.
3. Kiểm tra thứ tự sort VIP → Blue Tick → mới nhất và tự ẩn phòng khỏi `GET /api/v1/rooms` ngay sau khi chuyển `Occupied`.
4. Kiểm tra text `SafetyDisclaimer` khớp chính xác `EARS[SAAS-003]`, không chứa cụm "đạt chuẩn PCCC pháp lý".
Chạy `dotnet test --collect:"XPlat Code Coverage"` và báo cáo kết quả thực tế.
```

---

## Prompt 2.4 — SHELL UI: `/`, `/rooms`, `/rooms/{id}`, `/landlord/dashboard`, `/admin/verify`
```text
Branch: `feat/ui-rooms-landlord`.
Đọc kỹ:
- `design-system/roomiematch-hoa-lac/MASTER.md`
- `design-system/roomiematch-hoa-lac/pages/rooms.md`
- `design-system/roomiematch-hoa-lac/pages/landlord-dashboard.md`
- `src/RoomieMatch.Web/wwwroot/css/tokens.css`

Xây dựng 5 màn hình Razor Pages thuộc sở hữu Dev 2 (dùng `_Layout.cshtml` chung, KHÔNG sửa file Dev 1/Dev 3):
1. `/` (`Index.cshtml` — Pattern **Hero + Testimonials + CTA**):
   - Hero dùng `--gradient-brand`, tuyên ngôn giá trị RoomieMatch, số liệu thật khảo sát `n=68` (94,2% từng mâu thuẫn ở ghép, 48,5% ảnh khác thực tế, miễn phí 100% cho sinh viên), 2 CTA chính: **Tìm phòng xác thực** & **Tìm bạn ở ghép**.
   - Carousel/cards phản hồi (có nút prev/next + keyboard, không auto-rotate gây rối, tôn trọng `prefers-reduced-motion`).
2. `/rooms`:
   - Desktop: sidebar sticky 3 cột + grid 3 cột. Mobile `375px`: nút `Bộ lọc` mở drawer.
   - Filter CHỈ gồm: Khu vực Hòa Lạc (`Tân Xã`, `Thạch Hòa`, `Phú Hữu`, `Bình Yên`), khoảng giá, tiện ích cơ bản, toggle **Chỉ Tích xanh**. CẤM thêm filter bus/sạc xe điện.
   - Card hiển thị Badge `Tin VIP` (`#F59E0B`/`#0F172A`), `Tích xanh` (`#F0F9FF`/`#0369A1`), `Video 15s`, giá tiền `tabular-nums`, tóm tắt điện/nước/dịch vụ, khoảng cách ĐH FPT.
3. `/rooms/{id}`:
   - Video walkthrough 15s (`controls`, `preload="metadata"`), bảng phí minh bạch kẻ dòng `#E7E5E4`, **Hộp Checklist An toàn PCCC sơ bộ** nền `#FFFBEB` chữ `#92400E` đúng wording `EARS[SAAS-003]`, nút sticky **"Đặt cọc giữ chỗ an toàn 48h"** trỏ sang `/escrow/{roomId}`.
4. `/landlord/dashboard`:
   - 4 KPI cards trên cùng (Tổng phòng, Đang trống, Đang giữ cọc, Doanh thu tháng).
   - Bảng phòng real-time có Toggle **1-Click Publish**, khóa thao tác khi có escrow giữ chỗ kèm tooltip rõ ràng.
   - Form ghi điện/nước: preview tổng tiền real-time, **validate onBlur/onSubmit giữ nguyên input khi lỗi**, nút **"Copy hóa đơn gửi Zalo"** kèm feedback *"Đã sao chép!"* (`role="status"`).
   - Modal cập nhật Checklist an toàn sơ bộ + upload ảnh/video.
5. `/admin/verify`: Hàng đợi duyệt Tích xanh (`60.000đ`) + xem trước video 15s + nút cấp Tích xanh.

Tuân thủ 100% Pre-Delivery Checklist trong `MASTER.md` (SVG icons, zero emoji, contrast ≥ 4.5:1, responsive 375px–1440px, Loading/Empty/Error/Success states). Liệt kê các Razor Pages sẽ tạo và DỪNG chờ duyệt.
```

---

## Prompt 2.5 — Self-Check L2 Spec Compliance & Handover Gate (Dev 2)
```text
Kiểm tra toàn bộ code của Dev 2 (`feat-landlord-saas-listings`):
1. Lập bảng Pass/Fail đối chiếu `EARS[SAAS-001]` → `EARS[SAAS-006]`, các mã lỗi và wording PCCC sơ bộ.
2. Rà soát chống IDOR trên mọi action trong `LandlordRoomsController`, kiểm tra không có N+1 query trong `RoomsController`, không có tính năng Out of Scope.
3. Chạy `dotnet format --verify-no-changes`, `dotnet build`, `dotnet test`.
Báo cáo trung thực mọi lỗi còn tồn tại nếu có.
```
