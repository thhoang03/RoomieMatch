# BỘ PROMPT GEN CODE — DEV 1 (Tech Lead: Foundation, Auth & Matching Core)

> **Phạm vi sở hữu:** Khởi tạo Repo/Solution `.NET 8`, Shared Contracts (`M0`), `feat-auth-dual-profile`, `feat-matching-engine`, Layout thương hiệu `_Layout.cshtml`, UI `/auth/*`, `/onboarding`, `/matching`.
> **Cách dùng:** Copy tuần tự từng Prompt vào AI Agent (Cursor / Claude Code / Antigravity / Copilot Agent Mode). **KHÔNG bỏ qua bước DỪNG chờ duyệt ở tầng CORE.**

---

## Prompt 1.0 — Kiểm tra Agent hiểu Hiến pháp & Ranh giới Dev 1
```text
Bạn đang hỗ trợ DEV 1 (Tech Lead) xây dựng dự án RoomieMatch Hòa Lạc (.NET 8 Clean Architecture).
Hãy đọc toàn bộ:
- AGENTS.md
- CLAUDE.md
- .sdd/constitution.md
- .sdd/constraints/business-and-safety.md
- docs/SYSTEM_ARCHITECTURE.md
- docs/TEAM_DIVISION_3_PEOPLE.md
- design-system/roomiematch-hoa-lac/MASTER.md

Trả lời ngắn gọn 3 ý trước khi tạo bất kỳ file nào:
1. Tóm tắt kiến trúc .NET 8 Clean Architecture và quy tắc phụ thuộc giữa 4 tầng.
2. Liệt kê phạm vi thư mục ĐƯỢC PHÉP sửa của Dev 1 và những thư mục thuộc quyền Dev 2/Dev 3 mà bạn sẽ KHÔNG chạm vào.
3. Liệt kê tất cả Forbidden Patterns & Out of Scope của dự án.
Chưa viết code.
```

---

## Prompt 1.1 — Khởi tạo Solution & Mốc M0 (Shared Foundation)
```text
Nhiệm vụ (Branch: `feat/foundation-init`, Milestone M0):
Lập Execution Plan chi tiết để khởi tạo nền tảng dùng chung cho cả 3 Dev:
1. Chạy `git init` tại thư mục gốc dự án (nếu chưa có `.git/`), tạo `.gitignore` chuẩn `.NET` và kiểm tra SDK thực tế (`dotnet --list-sdks`, ghi rõ nếu máy dùng SDK 10 build target `net8.0` hoặc cần `global.json`).
2. Tạo `Directory.Build.props` bật `<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`, `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`.
3. Khởi tạo `RoomieMatch.sln` gồm:
   - `src/RoomieMatch.Domain` (Class Library — zero external deps)
   - `src/RoomieMatch.Application` (FluentValidation)
   - `src/RoomieMatch.Infrastructure` (EF Core 8, Npgsql + SQLite dev, BCrypt.Net-Next, Serilog)
   - `src/RoomieMatch.Web` (ASP.NET Core 8: API Controllers + Razor Pages + Swagger + IExceptionHandler ProblemDetails)
   - `tests/RoomieMatch.UnitTests` (xUnit, FluentAssertions, Moq)
   - `tests/RoomieMatch.IntegrationTests` (xUnit, FluentAssertions, Microsoft.AspNetCore.Mvc.Testing)
4. Tạo các contract đóng băng M0:
   - `RoomieMatch.Domain/Common/`: `EntityBase`, `DomainException`, `ErrorCodes`.
   - `RoomieMatch.Application/Contracts/ISharedContracts.cs`: `ICurrentUserService`, `IRoomReadService` (+ stub mặc định trả null), `IRoomReservationGuard` (+ stub mặc định trả false).
   - `RoomieMatch.Infrastructure/Persistence/AppDbContext.cs` dùng `modelBuilder.ApplyConfigurationsFromAssembly(...)` + convention `snake_case`.
   - 3 extension methods rỗng/stub: `AddAuthAndMatchingModule()`, `AddListingsModule()`, `AddEscrowModule()` gọi từ `Program.cs` để Dev 2/Dev 3 không conflict khi merge.
5. Copy `design-system/roomiematch-hoa-lac/tokens.css` vào `src/RoomieMatch.Web/wwwroot/css/tokens.css` và dựng `Pages/Shared/_Layout.cshtml` theo `MASTER.md` (font Be Vietnam Pro + Noto Sans + JetBrains Mono, header/footer chuẩn RoomieMatch, SVG icons Phosphor/Lucide, không dùng emoji, responsive 375px–1440px).

Liệt kê toàn bộ lệnh CLI và file sẽ tạo. DỪNG chờ tôi duyệt trước khi thực thi.
```

*(Sau khi duyệt, gửi tiếp)*:
```text
Plan M0 đã duyệt. Thực thi toàn bộ các bước trên, sau đó chạy `dotnet build` và `dotnet test` để xác nhận solution sạch 0 lỗi, 0 warning. Báo cáo kết quả thực tế.
```

---

## Prompt 1.2 — CORE `feat-auth-dual-profile` (Plan → Implement)
```text
Branch: `feat/auth-dual-profile`.
Đọc `.sdd/specs/feat-auth-dual-profile/SPEC.md` và `.sdd/constitution.md`.

Bước 1 (Plan — CHƯA viết code):
1. Đề xuất phương án Cookie Auth (Razor UI) + JWT/Bearer (API) dùng chung `ClaimTypes.NameIdentifier` và `ClaimTypes.Role`, kèm cờ dev `UseMockEmailOtp`.
2. Liệt kê tất cả file sẽ tạo/sửa (chỉ trong vùng của Dev 1: `Domain/Users`, `Application/Auth`, `Infrastructure/Auth`, `Configurations/AppUserConfiguration.cs`, `Configurations/StudentLifestyleProfileConfiguration.cs`, `AuthController`, `ProfilesController`).
3. Map đầy đủ `EARS[AUTH-001]` → `EARS[AUTH-006]` và các mã lỗi (`VALIDATION_ERROR`, `DUAL_PROFILE_ROOM_REQUIRED`, `AUTH_INVALID_CREDENTIALS`, `AUTH_EMAIL_EXISTS`, `AUTH_ACCOUNT_LOCKED`).
4. Thiết kế `TASKS.md` (mỗi task ≤ 4h).
DỪNG chờ tôi duyệt trước khi tạo code và migration.
```

*(Sau khi duyệt)*:
```text
Plan đã duyệt. Implement lần lượt `feat-auth-dual-profile`:
- BCrypt `workFactor = 12` (`// EARS[AUTH-001]`).
- Auto-flag `@fpt.edu.vn` / `@vnu.edu.vn` (`// EARS[AUTH-002]`).
- Lockout 5 lần sai / 15 phút trả `423 Locked` (`// EARS[AUTH-003]`).
- `HasRoomSeekingRoommate` bắt buộc `AttachedRoomListingId` hợp lệ qua `IRoomReadService` (`// EARS[AUTH-004]`).
- Bảng hỏi lối sống đúng **8 trường** + FluentValidation range check (`// EARS[AUTH-005]`).
- Không bao giờ tin `UserId` từ body (`// EARS[AUTH-006]`), không bao giờ trả `PasswordHash` ra DTO.
- Giữ mọi method ≤ 40 dòng, file ≤ 300 dòng.
- Viết xUnit + Integration Tests cho cả 3 kịch bản Given-When-Then và mọi error codes. Chạy `dotnet build` và `dotnet test`.
```

---

## Prompt 1.3 — CORE `feat-matching-engine` (Pure Domain Algorithm + API)
```text
Branch: `feat/matching-engine`.
Đọc `.sdd/specs/feat-matching-engine/SPEC.md` và `.sdd/constitution.md`.

Thiết kế Execution Plan cho module Matching 2 tầng với ràng buộc nghiêm ngặt:
1. Toàn bộ logic `MatchingEngine` PHẢI là pure C# (zero EF Core/HTTP/AI/LLM deps) đặt trong `src/RoomieMatch.Domain/Matching/`.
2. Thực thi chính xác:
   - `EARS[MATCH-001]`: Tầng 1 Hard Constraints 2 chiều (Gender, Smoking 0 vs 2, Pet 0 vs 2 → `IsHardBlocked = true, Score = 0`).
   - `EARS[MATCH-002]`: Tầng 2 Soft Scoring (Sleep 25%, Cleanliness 25%, Guest 20%, Budget 15%, Noise 15%, làm tròn số nguyên `0..100`).
   - `EARS[MATCH-003]`: `GreenFlags` khi `d_i <= 0.25`, `RedFlags` khi `d_i >= 0.65` kèm lý do tiếng Việt rõ ràng.
   - `EARS[MATCH-004]`: `GET /api/v1/matching/feed` BẮT BUỘC set `PhoneNumber = null`, `ZaloId = null`, `Email = null` khi chưa `MutualMatched`.
   - `EARS[MATCH-005]`: `POST /api/v1/matching/swipe` chống self-swipe (`400`), duplicate swipe (`409`), tự tạo `MatchPair` (`UserAId < UserBId`) khi Like 2 chiều.
   - `EARS[MATCH-006]`: `POST /api/v1/matching/{matchPairId}/consent-contact` chỉ reveal SĐT/Zalo khi CẢ HAI đồng ý; kèm API chat text nội bộ sau khi `MutualMatched` (không làm voice/video call).
3. Phân quyền chặn `Landlord` truy cập feed matching (`403 Forbidden`).

Trình bày Plan + danh sách file trước khi code. DỪNG chờ duyệt.
```

*(Sau khi duyệt)*:
```text
Plan đã duyệt. Implement `feat-matching-engine` + Unit Tests bao phủ mọi giá trị biên (giống nhau 100%, khác nhau tối đa, bất đối xứng smoking/pet/gender, self-swipe, duplicate swipe, masking SĐT trước & sau consent) + Integration Test performance (< 250ms với dataset mock). Chạy `dotnet build` và `dotnet test`.
```

---

## Prompt 1.4 — SHELL UI: `/auth/*`, `/onboarding`, `/matching` (theo `ui-ux-pro-max-skill`)
```text
Branch: `feat/ui-matching`.
Đọc kỹ:
- `design-system/roomiematch-hoa-lac/MASTER.md`
- `design-system/roomiematch-hoa-lac/pages/matching.md`
- `src/RoomieMatch.Web/wwwroot/css/tokens.css`

Xây dựng giao diện Razor Pages + Tailwind/Bootstrap + HTMX cho 4 màn hình thuộc sở hữu Dev 1 (KHÔNG sửa Pages của Dev 2/Dev 3):
1. `/auth/login` & `/auth/register`:
   - Form chuẩn UX: validate `onBlur` (khi đã nhập) + `onSubmit`, **Focusable Error Summary** (`role="alert" tabindex="-1"`) giữ nguyên dữ liệu đã nhập (trừ password), hiển thị rõ lỗi lockout 423.
2. `/onboarding` (Dual-Profile + đúng 8 câu < 90 giây):
   - Thanh tiến độ `Câu X / 8` + ước tính giây còn lại.
   - Bước đầu chọn `SeekingRoomAndRoommate` vs `HasRoomSeekingRoommate` (bật ô chọn `AttachedRoomListingId` khi chọn đã có phòng).
   - Mobile-first (`375px`), nút `Tiếp tục` sticky đáy ≥ `48px`.
3. `/matching` (Thẻ quẹt 2 mặt Dual-Profile):
   - Mặt 1: Hồ sơ 8 tiêu chí + điểm `%` (`JetBrains Mono`, `tabular-nums`) + chips **Green Flag** (`#ECFDF5`/`#047857`) & **Red Flag** (`#FEF2F2`/`#B91C1C`) + Privacy Banner ẩn SĐT/Zalo.
   - Mặt 2 (chỉ bật nếu `HasRoomSeekingRoommate`): thông tin phòng đi kèm lấy từ `IRoomReadService`.
   - Nút cố định **Pass**, **Lật thẻ**, **Like** (`>= 56x56px`, `gap-4`) hỗ trợ cả bàn phím (`←`, `→`, `Space`).
   - Modal **Mutual Match** dùng `--gradient-brand` dẫn sang màn hình chat nội bộ.
4. `/matching/chat/{matchPairId}`: Chat text nội bộ + nút **"Đồng ý chia sẻ SĐT/Zalo"** hai chiều.

Ràng buộc UI bắt buộc: 100% SVG icons (Phosphor/Lucide — cấm emoji), `cursor-pointer`, `focus-visible:ring-2`, `prefers-reduced-motion`, đủ 4 trạng thái Loading/Empty/Error/Success, không tràn ngang ở `375px`. Liệt kê Razor Pages sẽ tạo và DỪNG chờ duyệt.
```

---

## Prompt 1.5 — Self-Check L2 Spec Compliance & Handover Gate (Dev 1)
```text
Kiểm tra toàn bộ code của Dev 1 (M0, `feat-auth-dual-profile`, `feat-matching-engine`):
1. Lập bảng Pass/Fail đối chiếu từng mã `EARS[AUTH-001..006]` và `EARS[MATCH-001..006]` với file/dòng code + tên test case tương ứng.
2. Kiểm tra rò rỉ dữ liệu: `PasswordHash`, `PhoneNumber`, `ZaloId`, `Email` có xuất hiện trong feed trước khi Mutual Match + consent không?
3. Chạy `dotnet format --verify-no-changes`, `dotnet build`, và `dotnet test --collect:"XPlat Code Coverage"`.
Báo cáo kết quả thực tế (không bỏ qua test).
```
