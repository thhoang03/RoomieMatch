# BỘ PROMPT GEN CODE — DEV 3 (Transactions & QA Lead: Escrow 48h, E-Contract & Security Gate)

> **Phạm vi sở hữu:** `feat-escrow-econtract` (`EARS[ESCROW-001..006]`), `IRoomReservationGuard` thật, VietQR Mock/Webhook, HTML-to-PDF E-Contract, UI `/escrow/{roomId}`, `/contracts/{id}`, `/admin/escrow`, và **chủ trì Full-System E2E + Security Audit (L1–L4)**.
> **CẢNH BÁO MỨC RỦI RO CRITICAL:** Phân hệ tài chính bắt buộc chạy chế độ **Guided Mode** (giải thích State Machine + Concurrency trước khi code). Pull `main` sau **M0**.

---

## Prompt 3.0 — Kiểm tra Agent hiểu Hiến pháp & Guided Shadowing (Dev 3)
```text
Bạn đang hỗ trợ DEV 3 (Transactions & QA Lead) xây dựng module CRITICAL RISK: Cọc an toàn 48h (Escrow) & Hợp đồng điện tử 3 bên cho RoomieMatch Hòa Lạc (.NET 8).
Hãy đọc toàn bộ:
- AGENTS.md
- CLAUDE.md
- .sdd/constitution.md
- .sdd/constraints/business-and-safety.md
- .sdd/specs/feat-escrow-econtract/SPEC.md
- docs/SYSTEM_ARCHITECTURE.md
- docs/TEAM_DIVISION_3_PEOPLE.md
- design-system/roomiematch-hoa-lac/MASTER.md

KHÔNG tạo bất kỳ file nào. Giải thích chi tiết bằng lời 4 điểm để Tech Lead duyệt trước:
1. Bảng chuyển trạng thái hợp lệ cho `EscrowStatus` (`PendingPayment`, `Expired`, `EscrowHeld48h`, `Disputed`, `RefundedToStudent`, `CheckedInVerified`, `Disbursed`) và mọi transition phải ném `ESCROW_INVALID_TRANSITION` (`400`).
2. Chiến lược chống double-booking (Optimistic Concurrency `RowVersion` trên `EscrowTransaction`/`Room` + DB transaction cho cả PostgreSQL và SQLite test) khi 2 sinh viên đặt cọc cùng 1 phòng tại cùng mili-giây.
3. Cấu trúc bảng `escrow_audit_logs` bất biến (không Update/Delete) và cách mask CCCD `*******1234` trong mọi API danh sách.
4. Quy tắc tính doanh thu B2B: `200_000m` hoa hồng khi `EContract` `FullySigned` (+ `60_000m` nếu Tích xanh chưa thanh toán), `0m` khi `RefundedToStudent` hoặc `Expired`.

DỪNG chờ tôi confirm từng điểm.
```

---

## Prompt 3.1 — CORE Domain (`EscrowTransaction`, `EscrowAuditLog`, `EContract`) & Persistence
```text
Branch: `feat/escrow-state-machine`.
4 điểm shadowing đã được duyệt. Thực hiện tạo Domain + Persistence cho Dev 3:
1. `src/RoomieMatch.Domain/Transactions/`:
   - `EscrowStatus` enum, `EscrowTransaction` (có `RowVersion`, các method transition thuần domain: `MarkPaymentConfirmed`, `MarkExpired`, `OpenDispute`, `RefundToStudent`, `VerifyCheckIn`, `MarkDisbursed` — gắn `// EARS[ESCROW-001..006]`).
   - `EscrowAuditLog` (init-only properties, immutable record/entity).
   - `EContract` (`LandlordSigned`, `PrimaryStudentSigned`, `CoTenantSigned`, `IsFullySigned`, helper mask CCCD `*******1234`).
   - `RevenueLedgerEntry` ghi nhận 3 loại phí B2B chuẩn (`BookingCommission = 200_000m`, `BlueTickVerificationFee = 60_000m`, `VipListingBoostFee = 80_000m` — tuyệt đối không có phí sinh viên hay affiliate!).
   - Đưa mọi magic number (`200_000m`, `60_000m`, `80_000m`, `30` phút TTL, `48` giờ inspection) vào `EscrowPolicyConstants`.
2. `src/RoomieMatch.Infrastructure/Persistence/Configurations/`: tách file riêng `EscrowTransactionConfiguration.cs`, `EscrowAuditLogConfiguration.cs`, `EContractConfiguration.cs` (dạng `snake_case`, unique index `viet_qr_reference_code`, concurrency token `RowVersion`). Chỉ thêm `DbSet<T>` vào `AppDbContext.cs`.
3. Implement `IRoomReservationGuard` thật (kiểm tra phòng có escrow đang ở `PendingPayment`, `EscrowHeld48h`, `Disputed`, `CheckedInVerified`) để Dev 2 khóa nút sửa/xóa phòng.

Chạy `dotnet build` và kiểm tra 0 warning.
```

---

## Prompt 3.2 — VietQR, OTP Signing, HTML-to-PDF & Escrow/Contract APIs
```text
Tiếp tục `feat/escrow-state-machine` (và `feat/econtract-otp`).
Implement Application + Infrastructure + Controllers thuộc Dev 3:
1. `Infrastructure/Payments/VietQrService.cs`: sinh mã `VietQrReferenceCode` unique + URL ảnh VietQR chuẩn (hỗ trợ cấu hình `appsettings`/user-secrets, tuyệt đối không hardcode API key thật) + Mock webhook dev.
2. `Infrastructure/Pdf/ContractPdfGenerator.cs`: xuất hợp đồng điện tử 3 bên từ template HTML (có điều khoản rõ: *"RoomieMatch là nền tảng trung gian công nghệ bảo chứng cọc 48h; chủ trọ và người thuê chịu trách nhiệm pháp lý về tính xác thực CCCD"* theo `business-and-safety.md` §3).
3. `EscrowController`:
   - `POST /api/v1/escrow/hold` (`Student`): lấy `PrimaryStudentId` từ `ClaimsPrincipal`; khóa phòng bằng DB Transaction + `RowVersion`; nếu `DbUpdateConcurrencyException` hoặc `Room.Status != Vacant` → trả `409 ROOM_NOT_VACANT`; set `ExpiresAtUtc = Now + 30m`; ghi `EscrowAuditLog`.
   - `POST /api/v1/escrow/{id}/dispute` (`Student`): kiểm tra hạn 48h (`422 ESCROW_DEADLINE_EXPIRED`), validate ảnh/video bằng chứng.
   - `POST /api/v1/escrow/{id}/verify-checkin` (`Student`): chuyển `CheckedInVerified`, tự sinh `EContract` nháp cho 2 hoặc 3 bên.
4. `AdminEscrowController` (`[Authorize(Roles = "Admin")]`):
   - `POST /api/v1/admin/escrow/{id}/confirm-payment` → `EscrowHeld48h`, `InspectionDeadlineUtc = Now + 48h`, ẩn phòng khỏi sàn.
   - `POST /api/v1/admin/escrow/{id}/refund` → `RefundedToStudent`, mở `Room.Status = Vacant`, `PlatformCommissionVnd = 0`.
5. `ContractsController`:
   - `POST /api/v1/contracts/{id}/sign-otp`: chỉ người nằm trong hợp đồng mới được ký (`403 CONTRACT_FORBIDDEN_SIGNER`); khi đủ chữ ký → `FullySigned`, chuyển `Room.Status = Occupied`, `IsPublishedToMarketplace = false`, `Escrow.Status = Disbursed`, ghi nhận `RevenueLedgerEntry` `200_000m` (+ `60_000m` nếu Tích xanh chưa thanh toán), xuất file hợp đồng immutable.
   - `GET /api/v1/contracts`: danh sách trả **CCCD masked `*******1234`**.
   - `GET /api/v1/contracts/{id}/document`: kiểm tra quyền truy cập chỉ cho 2/3 bên trong hợp đồng hoặc `Admin`.
6. Đăng ký DI trong `AddEscrowModule()`.

Mọi chuyển trạng thái PHẢI ghi `EscrowAuditLog` trong cùng transaction. Chạy `dotnet build`.
```

---

## Prompt 3.3 — Concurrency, State Machine & Given-When-Then Tests
```text
Viết bộ test toàn diện tại `tests/RoomieMatch.UnitTests/Escrow/` và `tests/RoomieMatch.IntegrationTests/Concurrency/`:
1. Test ma trận toàn bộ transition hợp lệ và KHÔNG hợp lệ của `EscrowStatus` (`400 ESCROW_INVALID_TRANSITION`).
2. **Concurrency Test bắt buộc (AC #1):** Bắn đồng thời 2 (và 5) request `POST /api/v1/escrow/hold` vào cùng 1 phòng `Vacant` bằng `Task.WhenAll` → khẳng định **ĐÚNG 1 request** nhận `201 Created`, các request còn lại nhận `409 Conflict` (`ROOM_NOT_VACANT`).
3. Test luồng hoàn chỉnh Happy Path (AC #2): Hold → Confirm VietQR → VerifyCheckIn → ký OTP đủ 3 bên → `Room.Status == Occupied`, `PlatformCommissionVnd == 200_000m`, đủ bản ghi `EscrowAuditLog`.
4. Test luồng Dispute & Refund (AC #3): `EscrowHeld48h` → Dispute → Admin Refund → `RefundedToStudent`, `PlatformCommissionVnd == 0`, `Room.Status == Vacant`.
5. Test bảo mật: người ngoài không ký/tải PDF được (`403`), hết hạn 30p/48h (`422`), CCCD trong list bị mask `*******1234`.
Chạy `dotnet test --collect:"XPlat Code Coverage"` và báo cáo kết quả thực tế (coverage `Domain` & `Application` ≥ 80%).
```

---

## Prompt 3.4 — SHELL UI: `/escrow/{roomId}`, `/contracts/{id}`, `/admin/escrow`
```text
Branch: `feat/ui-escrow-admin`.
Đọc kỹ:
- `design-system/roomiematch-hoa-lac/MASTER.md`
- `design-system/roomiematch-hoa-lac/pages/escrow.md`
- `src/RoomieMatch.Web/wwwroot/css/tokens.css`

Xây dựng 3 màn hình Razor Pages thuộc sở hữu Dev 3 (dùng `_Layout.cshtml` chung):
1. `/escrow/{roomId}`:
   - Stepper tiến trình 5 bước rõ ràng (ngang desktop, dọc mobile `375px`).
   - Khung VietQR nền trắng viền `#E7E5E4`, font `JetBrains Mono` (`tabular-nums`) kèm nút Copy từng dòng (STK, Số tiền, Nội dung CK `VietQrReferenceCode`).
   - Đồng hồ đếm ngược 30p (chờ CK) hoặc **48h kiểm chứng phòng** (`#FFFBEB`/`#92400E`).
   - Khi `EscrowHeld48h`: 2 nút rõ ràng **"Phòng đúng mô tả — Xác nhận nhận phòng"** (`--color-trust-green`) & **"Khiếu nại phòng sai thực tế"** (mở modal upload ảnh/video).
2. `/contracts/{id}`:
   - Bố cục văn bản hợp đồng sạch (`max-width: 760px`), hiển thị rõ vai trò trung gian công nghệ của RoomieMatch, CCCD luôn mask `*******1234`.
   - Thẻ trạng thái ký OTP của 3 bên + form nhập OTP (validate chuẩn UX, focusable error summary).
3. `/admin/escrow`:
   - Bảng đối soát giao dịch (`Tiền cọc`, `Hoa hồng 200.000đ / 0đ`, trạng thái), nút Xác nhận VietQR / Hoàn cọc / Giải ngân (bắt buộc nhập ghi chú audit), và **Timeline `EscrowAuditLog` chỉ đọc**.

Tuân thủ 100% Pre-Delivery Checklist trong `MASTER.md` (SVG icons, zero emoji, contrast ≥ 4.5:1, responsive 375px–1440px, đủ Loading/Empty/Error/Success states). Liệt kê các Razor Pages sẽ tạo và DỪNG chờ duyệt.
```

---

## Prompt 3.5 — Validation Gate Toàn Hệ Thống (L1–L4 & Security Audit cho cả 3 Dev)
```text
Branch: `chore/security-qa-gate`.
Đóng vai Security Auditor & QA Lead kiểm tra TOÀN BỘ repo (`src/` và `tests/` của cả Dev 1, Dev 2, Dev 3):
1. **L1 Automated:** Chạy `dotnet format --verify-no-changes`, `dotnet build`, và `dotnet test --collect:"XPlat Code Coverage"`. Xác minh coverage `Domain` & `Application` ≥ 80%.
2. **L2 Spec Compliance:** Đối chiếu đủ 24 mã `EARS` (`AUTH-001..006`, `MATCH-001..006`, `SAAS-001..006`, `ESCROW-001..006`) + đảm bảo 0 tính năng ngoài `Out of Scope`.
3. **L3 Security & Privacy Audit (Nghị định 13/2023):**
   - Tìm mọi chỗ nhận `userId` / `landlordId` từ request body/query thay vì `ClaimsPrincipal` (IDOR).
   - Kiểm tra `PhoneNumber`, `ZaloId`, `Email`, `PasswordHash`, `CCCD` có bị rò rỉ trong DTO/ViewModel công khai không.
   - Quét `FromSqlRaw` nối chuỗi, `.Result`/`.Wait()`, `Console.WriteLine`, `TODO`/`HACK`, hardcoded secrets trong `appsettings.json`, thiếu `[Authorize(Roles = ...)]`.
4. **L4 UX Audit (`design-system/roomiematch-hoa-lac/MASTER.md`):**
   - Kiểm tra không còn emoji làm icon, không dùng sai nhãn PCCC, `tokens.css` được áp dụng đồng nhất, responsive `375px` không tràn ngang.
Xuất báo cáo bảng **Pass / Fail / Severity** kèm đường dẫn file + dòng code cụ thể. KHÔNG tự sửa code của Dev 1/Dev 2 nếu chưa tạo issue hoặc trao đổi.
```

---

## Prompt Escape Hatch (Dùng khi Agent kẹt > 3 vòng ở bất kỳ Dev nào)
```text
DỪNG thực thi tự động. Bạn đã thử sửa lỗi này quá 3 lần mà test vẫn fail.
Hãy tóm tắt ngắn gọn:
1. Bạn đã thử những gì?
2. Giả thuyết nguyên nhân gốc còn lại là gì?
3. File và dòng code nào đang vướng?
Tôi sẽ can thiệp sửa tay phần này và ghi lại vào CLAUDE.md trước khi tiếp tục.
```
