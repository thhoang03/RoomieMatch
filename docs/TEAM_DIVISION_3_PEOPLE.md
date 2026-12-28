# PHÂN CÔNG NHIỆM VỤ CHO 3 THÀNH VIÊN (DEV 1 / DEV 2 / DEV 3)

> **Nguyên tắc phân chia:** Chia theo **Vertical Feature Slices** (mỗi người làm trọn Backend + DB Config + API + UI + Unit Test cho phân hệ của mình) nhằm **chạy song song tối đa** và **gần như zero Git merge conflict**. Toàn bộ UI dùng chung [`design-system/roomiematch-hoa-lac/`](../design-system/roomiematch-hoa-lac/MASTER.md).

---

## 1. Bảng phân vai & Phạm vi sở hữu (Ownership Matrix)

| Thành viên | Vai trò kỹ thuật | Phân hệ phụ trách | File Spec / Design Override | Tải ước tính |
| :--- | :--- | :--- | :--- | :---: |
| **DEV 1** | **Tech Lead — Foundation, Auth & Matching Core** | • Khởi tạo Git, `.sln`, `Directory.Build.props`, CI check<br>• Shared `AppDbContext`, `ICurrentUserService`, `GlobalExceptionHandler`, `_Layout.cshtml` + `tokens.css`<br>• Auth + Dual-Profile + Onboarding **8 câu**<br>• Thuật toán **Matching 2 tầng** + Swipe + Mutual Chat | • `.sdd/specs/feat-auth-dual-profile/SPEC.md`<br>• `.sdd/specs/feat-matching-engine/SPEC.md`<br>• `design-system/.../pages/matching.md` | **~34%** |
| **DEV 2** | **Marketplace & SaaS Engineer — Landlord & Listings** | • `BoardingHouse`, `Room`, `MonthlyBill` CRUD<br>• 1-Click Publish + đồng bộ `Vacant ↔ Occupied` atomic<br>• Upload Ảnh (≤ 5MB) & Video 15s (≤ 30MB) check magic bytes<br>• Tính tiền điện/nước + **Copy hóa đơn gửi Zalo**<br>• Landing `/`, Tìm phòng `/rooms`, Admin duyệt **Tích xanh** | • `.sdd/specs/feat-landlord-saas-listings/SPEC.md`<br>• `design-system/.../pages/rooms.md`<br>• `design-system/.../pages/landlord-dashboard.md` | **~33%** |
| **DEV 3** | **Transactions & QA Lead — Escrow 48h, E-Contract & Security Gate** | • State Machine **Escrow 48h** (`RowVersion` Optimistic Concurrency)<br>• Mã **VietQR** + Mock Webhook xác nhận CK<br>• Immutable `EscrowAuditLog` + Doanh thu hoa hồng (`200k`/`60k`/`80k`)<br>• **E-Contract 3 bên** ký OTP + xuất PDF + mask CCCD<br>• Admin đối soát `/admin/escrow` + **Full E2E & Security Audit (L1–L4)** | • `.sdd/specs/feat-escrow-econtract/SPEC.md`<br>• `design-system/.../pages/escrow.md` | **~33%** |

> **Gợi ý ghép với đội EXE101 hiện tại (5 người):** Hoàng (CTO) có thể giữ vai **Dev 1**, 2 thành viên code phụ (hoặc cặp đôi code + review UX) nhận **Dev 2** và **Dev 3**; Hương/Duy/Tuấn/Mạnh phụ trách duyệt copy pháp lý PCCC, test kịch bản thực tế `Given-When-Then` và phỏng vấn chủ trọ song song!

---

## 2. Ranh giới thư mục & Quy tắc Zero Merge Conflict

| Vùng code | Dev 1 | Dev 2 | Dev 3 |
| :--- | :---: | :---: | :---: |
| `src/RoomieMatch.Domain/` | `Common/`, `Users/`, `Matching/` | `Listings/` | `Transactions/` |
| `src/RoomieMatch.Application/` | `Common/`, `Auth/`, `Matching/` | `Listings/`, `Billing/` | `Escrow/`, `Contracts/Signing/` |
| `src/RoomieMatch.Infrastructure/` | `Auth/`, `Persistence/Configurations/User*.cs`, `Match*.cs` | `Storage/`, `Persistence/Configurations/Room*.cs`, `BoardingHouse*.cs`, `MonthlyBill*.cs` | `Payments/`, `Pdf/`, `Persistence/Configurations/Escrow*.cs`, `EContract*.cs` |
| `src/RoomieMatch.Web/Controllers/` | `Auth*`, `Profiles*`, `Matching*` | `Rooms*`, `Landlord*`, `AdminVerify*` | `Escrow*`, `Contracts*`, `AdminEscrow*` |
| `src/RoomieMatch.Web/Pages/` | `Shared/_Layout.cshtml`, `Auth/`, `Onboarding/`, `Matching/` | `Index.cshtml`, `Rooms/`, `Landlord/`, `Admin/Verify/` | `Escrow/`, `Contracts/`, `Admin/Escrow/` |
| `tests/` | `UnitTests/Users/`, `UnitTests/Matching/` | `UnitTests/Listings/`, `UnitTests/Billing/` | `UnitTests/Escrow/`, `IntegrationTests/Concurrency/` + Security Audit |

**2 file duy nhất dùng chung (chỉ sửa tối thiểu khi PR):**
1. `src/RoomieMatch.Infrastructure/Persistence/AppDbContext.cs` — mỗi người chỉ thêm dòng `DbSet<T>` của phân hệ mình (cấu hình Fluent API tự động nạp qua `modelBuilder.ApplyConfigurationsFromAssembly(...)`).
2. `src/RoomieMatch.Web/Program.cs` — mỗi người gọi đúng 1 extension method riêng: `builder.Services.AddAuthAndMatchingModule()`, `AddListingsModule()`, `AddEscrowModule()`.

**Shared Interfaces (Dev 1 đóng băng ở M0 — Ngày 2):**
```csharp
// src/RoomieMatch.Application/Contracts/ISharedContracts.cs
public interface ICurrentUserService { Guid? UserId { get; } string? Role { get; } }
public interface IRoomReadService { Task<RoomSummaryDto?> GetPublicRoomSummaryAsync(Guid roomId, CancellationToken ct); }
public interface IRoomReservationGuard { Task<bool> HasActiveEscrowAsync(Guid roomId, CancellationToken ct); }
```
*(Nhờ 3 interface này, Dev 1 làm Dual-Profile không cần đợi Dev 2 xong DB thật; Dev 2 khóa nút xóa phòng khi có cọc không cần đợi Dev 3 xong UI!)*

---

## 3. Lộ trình 4 Tuần & Các mốc đồng bộ (Sync Gates M0 → M4)

```mermaid
flowchart LR
    M0["M0 (Ngày 2)<br/>Dev 1 merge Foundation<br/>+ tokens.css + Interfaces"] --> P1["Tuần 1-2: Song song 3 nhánh<br/>• Dev 1: Auth + Matching<br/>• Dev 2: SaaS + Rooms + Billing<br/>• Dev 3: Escrow + E-Contract (Guided)"]
    P1 --> M1["M1 (Cuối Tuần 2)<br/>API Core Done + Unit Test ≥ 80%<br/>Swap Stub -> Service thật"]
    M1 --> P2["Tuần 3: Shell UI + Tích hợp<br/>• Dev 1: /auth, /onboarding, /matching<br/>• Dev 2: /, /rooms, /landlord, /admin/verify<br/>• Dev 3: /escrow, /contracts, /admin/escrow"]
    P2 --> M2["M2 (Cuối Tuần 3)<br/>Demo End-to-End Local<br/>(Tạo phòng -> Match -> Cọc -> Ký)"]
    M2 --> M3["M3 (Tuần 4)<br/>Dev 3 dẫn dắt Gate L1-L4<br/>Concurrency + Security + UX Audit"]
    M3 --> M4["M4 (Release MVP)<br/>Tag v1.0-mvp & Deploy"]
```

---

## 4. Chi tiết Checklist công việc theo từng tuần

### Tuần 1: Nền tảng & Core Domain
- **Dev 1 (Ngày 1–2, ưu tiên số 1):** `git init`, tạo `RoomieMatch.sln`, `Directory.Build.props`, copy `tokens.css` vào `wwwroot/css/`, cài NuGet chuẩn, tạo `ISharedContracts.cs`, `GlobalExceptionHandler` (`ProblemDetails`), `_Layout.cshtml` khung Brand Header/Footer. Merge vào `main` (**M0**).
- **Dev 1 (Ngày 3–7):** Implement `feat-auth-dual-profile` (`EARS[AUTH-001..006]`) + viết `MatchingEngine` thuần C# trong `Domain/Matching/` (`EARS[MATCH-001..003]`).
- **Dev 2 (Ngày 3–7):** *(Chờ M0 xong rồi pull `main`)* Tạo Entities `BoardingHouse`, `Room`, `MonthlyBill`, EF Configurations `snake_case`, Service `1-Click Publish`, `Vacant ↔ Occupied` atomic, công thức tính điện/nước + Zalo text template.
- **Dev 3 (Ngày 3–7):** *(Chờ M0 xong rồi pull `main`)* **Duyệt State Machine bằng chữ (Guided Mode)** với Tech Lead → tạo `EscrowTransaction`, `EscrowAuditLog`, `EContract`, `RowVersion` Optimistic Concurrency, `VietQrMockService`.

### Tuần 2: Application APIs + Unit Tests (≥ 80% Coverage)
- **Dev 1:** Hoàn tất `/api/v1/auth/*`, `/api/v1/profiles/lifestyle`, `/api/v1/matching/feed` (mask SĐT/Zalo!), `/swipe`, `/consent-contact`, internal chat. Chạy xUnit cover 100% biên điểm số.
- **Dev 2:** Hoàn tất `/api/v1/rooms` (sort VIP → Blue Tick → mới nhất), `LandlordRoomsController` (chống IDOR), `SafeMediaStorage` (magic bytes), `AdminVerifyController`. Thay stub `IRoomReadService`.
- **Dev 3:** Hoàn tất `/api/v1/escrow/*`, `/api/v1/contracts/*`, xuất HTML/PDF hợp đồng, mask CCCD `*******1234`. Thay stub `IRoomReservationGuard`. Viết **Concurrency Integration Test** (2 request đặt cọc cùng 1 phòng đồng thời → đúng 1 `201`, 1 `409`).

### Tuần 3: Giao diện UI/UX (theo `design-system/roomiematch-hoa-lac/`)
- **Dev 1:** `/auth/login`, `/auth/register`, `/onboarding` (8 câu < 90s), `/matching` (Thẻ quẹt 2 mặt + Radar Green/Red Flag + Keyboard `←`/`→`/`Space` + Chat).
- **Dev 2:** `/` (Landing Hero + Testimonials `n=68` + CTA), `/rooms`, `/rooms/{id}` (Video 15s + Bảng phí + Hộp PCCC sơ bộ `#FFFBEB`), `/landlord/dashboard` (KPI + Toggle + Copy Zalo), `/admin/verify`.
- **Dev 3:** `/escrow/{roomId}` (Stepper 5 bước + VietQR + Đếm ngược 48h + Khiếu nại), `/contracts/{id}` (Văn bản 3 bên ký OTP), `/admin/escrow` (Đối soát + Audit timeline immutable).

### Tuần 4: Validation Gate 4 Lớp (B6) & Chốt MVP
- **Tất cả 3 Dev:** Chạy `dotnet format --verify-no-changes`, `dotnet build`, `dotnet test --collect:"XPlat Code Coverage"`.
- **Dev 3 (chủ trì Audit) + Dev 1 (review):** Đối chiếu toàn bộ `EARS[...]` pass 100%, rà soát bảo mật **IDOR / Privacy Masking / SQLi / File Upload / Secrets**, kiểm tra UI Checklist từ `MASTER.md` (`375px` mobile không tràn ngang, 0 emoji icon, contrast ≥ 4.5:1).

---

## 5. Quy ước Git & Pull Request

- **Branch naming:**
  - Dev 1: `feat/foundation-init`, `feat/auth-dual-profile`, `feat/matching-engine`, `feat/ui-matching`
  - Dev 2: `feat/landlord-saas-api`, `feat/rooms-public-api`, `feat/ui-rooms-landlord`
  - Dev 3: `feat/escrow-state-machine`, `feat/econtract-otp`, `feat/ui-escrow-admin`, `chore/security-qa-gate`
- **Commit:** `[type]([scope]): [description]` (ví dụ: `feat(escrow): enforce RowVersion lock on room hold`).
- **PR Rule:** Mọi PR vào `main` cần ít nhất **1 người khác review** (Dev 1 review PR tiền tệ của Dev 3; Dev 3 review Privacy Masking của Dev 1 & IDOR của Dev 2).
- **Escape Hatch:** Nếu AI Agent sửa lỗi lặp quá **3 lần** không pass test → dừng agent, dùng Prompt Escape Hatch, sửa tay và ghi chú vào `CLAUDE.md`.
