# PROMPTS_PLAYBOOK_DOTNET.md — Bộ Prompt Triển Khai RoomieMatch (.NET 8)

> Dựa trên **7 bước Hybrid Workflow (Chương 13.3)** và **10 Prompt Patterns (Chương 16.8)** trong cuốn *Playbook: Spec-Driven & Agent-Driven Development*.
> **Cách dùng:** Mở thư mục repo `.NET 8` mới (đã chép `AGENTS.md`, `CLAUDE.md` và `.sdd/`) trong Cursor / Claude Code / Antigravity / Copilot Agent Mode, rồi copy lần lượt từng Prompt dưới đây.

---

## GIAI ĐOẠN 1 — KHỞI TẠO NỀN TẢNG & AGENT PASS TEST (BƯỚC 1)

### Prompt 0A: Kiểm tra Agent đã đọc hiểu Hiến pháp dự án (B1 DoD)
```text
Đọc toàn bộ AGENTS.md, CLAUDE.md, .sdd/constitution.md và .sdd/constraints/business-and-safety.md.
Trả lời ngắn gọn 2 câu hỏi kiểm tra trước khi làm bất kỳ việc gì:
1. Tóm tắt dự án RoomieMatch và kiến trúc .NET 8 trong đúng 5 gạch đầu dòng.
2. Liệt kê tất cả các điều BỊ CẤM (Forbidden Patterns & Out of Scope) trong dự án này.
Chưa tạo file hoặc viết code.
```

### Prompt 0B: Khởi tạo Solution .NET 8 Clean Architecture (Plan Then Execute)
```text
Đọc AGENTS.md và .sdd/constitution.md.
Lập Execution Plan để khởi tạo solution `RoomieMatch.sln` bằng .NET 8 CLI với cấu trúc:
- src/RoomieMatch.Domain (Class Library — zero external dependencies)
- src/RoomieMatch.Application (Class Library — FluentValidation, MediatR hoặc Service pattern)
- src/RoomieMatch.Infrastructure (Class Library — EF Core 8, Npgsql/SQLite, BCrypt.Net-Next, Serilog)
- src/RoomieMatch.Web (ASP.NET Core 8 Web App: API Controllers + Razor Pages + Swagger + Global IExceptionHandler ProblemDetails)
- tests/RoomieMatch.UnitTests (xUnit, FluentAssertions, Moq)
- tests/RoomieMatch.IntegrationTests (xUnit, FluentAssertions, Microsoft.AspNetCore.Mvc.Testing)
- Directory.Build.props bật Nullable=enable, ImplicitUsings=enable, TreatWarningsAsErrors=true.

Liệt kê danh sách lệnh dotnet CLI và các file sẽ tạo. DỪNG và chờ tôi approve trước khi thực thi.
```

---

## GIAI ĐOẠN 2 — TRIỂN KHAI 4 CORE SPECS THEO HYBRID WORKFLOW (BƯỚC 2 → BƯỚC 5)

> **Quy tắc chung:** Không bao giờ nhảy thẳng vào code CORE. Luôn chạy theo nhịp: **Clarification (nếu cần) → Plan & Tasks (B3–B4) → Implement từng task (B5) → Validation Gate 4 lớp (B6)**.

### Prompt 1: Feature `feat-auth-dual-profile` (Plan → Tasks → Implement)
```text
Đọc .sdd/specs/feat-auth-dual-profile/SPEC.md, AGENTS.md và .sdd/constitution.md.

Bước 1 (Clarification & Plan):
1. Liệt kê ít nhất 3 điểm cần làm rõ hoặc giả định kỹ thuật trong SPEC.md (ví dụ: JWT vs Cookie cho Web+API, cơ chế mock OTP email ở dev).
2. Phân loại phần nào là CORE (Domain Entities, Auth, Lockout, BCrypt) và phần nào là SHELL (DTOs, Endpoints, Razor form).
3. Đề xuất file `TASKS.md` trong `.sdd/specs/feat-auth-dual-profile/TASKS.md` (mỗi task ≤ 4 giờ, kèm DoD).
DỪNG. Chờ tôi review và trả lời các câu hỏi làm rõ trước khi tạo code hoặc migration.
```

*(Sau khi bạn duyệt plan)*:
```text
Plan đã duyệt. Thực thi lần lượt các Task trong `.sdd/specs/feat-auth-dual-profile/TASKS.md`:
- Tuân thủ strict: BCrypt workFactor=12, lấy UserId từ ClaimsPrincipal, gắn comment `// EARS[AUTH-xxx]` tại từng rule, giới hạn bảng hỏi đúng 8 trường.
- Viết đầy đủ Unit Tests + Integration Tests theo mục 7 (Given-When-Then) của SPEC.md.
- Chạy `dotnet build` và `dotnet test` sau khi xong và báo cáo kết quả thực tế.
```

---

### Prompt 2: Feature `feat-matching-engine` (CORE Algorithm — Constrained Implementation)
```text
Đọc .sdd/specs/feat-matching-engine/SPEC.md và .sdd/constitution.md.

Hãy thiết kế và implement module Matching Engine với các ràng buộc nghiêm ngặt sau:
1. Toàn bộ logic Tầng 1 (Hard Constraints) và Tầng 2 (Soft Weighted Scoring + Green/Red Flags) PHẢI nằm trong `RoomieMatch.Domain/Matching/` dưới dạng pure C# class/methods, không phụ thuộc EF Core hay HTTP.
2. Gắn comment `// EARS[MATCH-001]` đến `// EARS[MATCH-006]` tương ứng tại từng hàm.
3. Trong API feed (`/api/v1/matching/feed`), bắt buộc mask `PhoneNumber = null`, `ZaloId = null`, `Email = null` nếu chưa đạt `MutualMatched`.
4. KHÔNG sử dụng bất kỳ thư viện AI/ML hay API LLM nào.

Trước khi viết code, trình bày Execution Plan và các file sẽ tạo/sửa. DỪNG chờ tôi approve.
```

---

### Prompt 3: Feature `feat-landlord-saas-listings` (SaaS Chủ trọ & Bộ lọc)
```text
Đọc .sdd/specs/feat-landlord-saas-listings/SPEC.md, .sdd/constraints/business-and-safety.md và AGENTS.md.

Lập `PLAN.md` và `TASKS.md` cho module Quản lý trọ & Tìm phòng Hòa Lạc, đảm bảo:
1. Dùng EF Core `IEntityTypeConfiguration<T>` đặt bảng/cột dạng `snake_case`.
2. Kiểm tra quyền sở hữu `BoardingHouse.LandlordId == currentUserId` trên mọi endpoint của Landlord (chống IDOR).
3. Khi Room chuyển sang `Occupied` hoặc `Reserved`, tự động cập nhật `IsPublishedToMarketplace = false` trong cùng DB transaction.
4. Hiển thị đúng disclaimer an toàn PCCC sơ bộ theo `EARS[SAAS-003]` — tuyệt đối không ghi "Chứng nhận đạt chuẩn PCCC pháp lý".
5. Không tạo bộ lọc tuyến bus hay sạc xe điện riêng lẻ (Out of Scope).

DỪNG chờ tôi approve trước khi implement.
```

---

### Prompt 4: Feature `feat-escrow-econtract` (CORE Financial State Machine — Guided Mode)
```text
Đọc .sdd/specs/feat-escrow-econtract/SPEC.md và .sdd/constitution.md.
Đây là module CRITICAL RISK (State Machine tiền cọc & Hợp đồng 3 bên). Yêu cầu chạy ở chế độ Guided (human-in-loop):

Bước 1 (Shadowing & Plan):
Giải thích chi tiết bằng lời trước khi tạo bất kỳ file nào:
1. State Machine hợp lệ cho `EscrowStatus` (những transition nào được phép, transition nào ném `ESCROW_INVALID_TRANSITION`).
2. Cách xử lý Optimistic Concurrency (`RowVersion` hoặc DB lock) khi 2 sinh viên đặt cọc cùng 1 phòng tại cùng một thời điểm.
3. Cấu trúc bảng `escrow_audit_logs` (immutable) và cách mask số CCCD trong API danh sách.
4. Công thức tự động ghi nhận `PlatformCommissionVnd = 200_000m` khi `EContract` đạt `FullySigned`, và `0m` khi `RefundedToStudent`.

DỪNG và chờ tôi confirm từng điểm trước khi tạo migration và code.
```

---

## GIAI ĐOẠN 3 — TRIỂN KHAI SHELL UI (ADD NHANH)

### Prompt 5: Xây dựng Giao diện Web (Razor Pages + Bootstrap 5 / Tailwind + HTMX)
```text
Đọc AGENTS.md và toàn bộ API endpoints hiện có trong `src/RoomieMatch.Web/`.
Xây dựng giao diện Web MVP (SHELL) bằng ASP.NET Core Razor Pages với phong cách trẻ trung, năng lượng ấm (màu chủ đạo Vàng-Cam-Hồng từ logo RoomieMatch) gồm 4 màn hình chính:
1. `/rooms` — Trang tìm phòng Hòa Lạc (lọc theo Tân Xã/Thạch Hòa/Phú Hữu/Bình Yên, giá, nhãn Kiểm tra an toàn sơ bộ, Tích xanh, xem video walkthrough 15s & bảng phí minh bạch).
2. `/matching` — Giao diện Thẻ quẹt 2 mặt (Mặt 1: Hồ sơ lối sống 8 tiêu chí + Điểm tương thích % + Radar Green/Red Flag; Mặt 2: Thông tin phòng thật đi kèm nếu là `HasRoomSeekingRoommate`; nút Pass / Like; ẩn SĐT đến khi Mutual Match).
3. `/landlord/dashboard` — Trang SaaS quản lý trọ cho chủ nhà (bảng phòng trống/đã thuê, nút 1-Click Publish, checklist an toàn sơ bộ, form tính tiền điện nước + nút "Copy hóa đơn gửi Zalo").
4. `/escrow/{roomId}` — Luồng giữ chỗ cọc VietQR 48h, xem trạng thái tạm giữ, và màn hình ký Hợp đồng điện tử 3 bên bằng OTP.

Liệt kê các Razor Pages/ViewModels sẽ tạo và confirm trước khi viết.
```

---

## GIAI ĐOẠN 4 — BỘ PROMPT KIỂM ĐỊNH, SỬA LỖI & TỐI ƯU (BƯỚC 6–7 & 10 PATTERNS)

### Prompt 6: Validation Gate L2 — Spec Compliance Check (Pattern #05)
```text
Đọc `.sdd/specs/[feature-name]/SPEC.md` và toàn bộ code vừa viết cho feature đó.
Thực hiện đối chiếu từng dòng:
1. Liệt kê tất cả mã `EARS[...]` trong SPEC.md và chỉ rõ file/dòng code đang implement + test case tương ứng.
2. Chỉ ra bất kỳ Acceptance Criteria hoặc Error Code nào trong bảng Error Matrix chưa được xử lý.
3. Kiểm tra xem có code nào đi chệch ra ngoài mục `8. Out of Scope` không.
Xuất báo cáo dạng bảng Pass/Fail trung thực.
```

### Prompt 7: Test Generation (Pattern #07)
```text
Viết bộ unit & integration tests xUnit + FluentAssertions cho `[Service/Module Name]`:
1. Đầy đủ Happy Paths cho mọi `EARS[...]`.
2. Mọi error codes trong Error Handling Matrix của SPEC.md.
3. Edge cases: null, chuỗi rỗng, giá trị biên (boundary values: 0, âm, max), và concurrent requests (nếu là Escrow).
Chạy `dotnet test --collect:"XPlat Code Coverage"` và báo cáo kết quả thực tế (không được bỏ qua hoặc làm yếu assertion).
```

### Prompt 8: Bug Hunt khi gặp lỗi (Pattern #06)
```text
Đây là error log / stack trace:
[DÁN LOG LỖI VÀO ĐÂY]

Đây là code liên quan:
[DÁN FILE / ĐOẠN CODE VÀO ĐÂY]

KHÔNG sửa code ngay. Trước tiên hãy:
1. Giải thích root cause chính xác của lỗi.
2. Đề xuất 2–3 phương án sửa kèm trade-offs (hiệu năng, độ phức tạp, rủi ro phá vỡ code khác).
Chờ tôi chọn phương án trước khi sửa.
```

### Prompt 9: Security Review trước khi Merge (Pattern #09)
```text
Kiểm tra toàn bộ `src/` với tư duy Security Auditor cho `.NET 8`:
1. Kiểm tra IDOR: Có endpoint nào nhận `userId` / `landlordId` từ body/query thay vì `ClaimsPrincipal` không?
2. Kiểm tra Privacy Masking: `PhoneNumber`, `ZaloId`, `Email`, `CCCD` có bị rò rỉ trong feed tìm bạn hoặc danh sách công khai không?
3. Kiểm tra SQL Injection (`FromSqlRaw` nối chuỗi), mass assignment (bind trực tiếp Entity thay vì DTO), thiếu `[Authorize(Roles = ...)]`.
4. Kiểm tra file upload validation (size, extension, MIME) và secrets hardcoded trong `appsettings.json`.
Báo cáo toàn bộ phát hiện kèm đường dẫn file và dòng code cụ thể.
```

### Prompt 10: Human-Led Refactoring & Documentation (Pattern #08 & #10)
```text
Đọc code trong `src/RoomieMatch.Application/` và `src/RoomieMatch.Web/`.
1. Tìm: (a) logic trùng lặp > 2 nơi, (b) method dài > 40 dòng, (c) file dài > 300 dòng, (d) magic numbers (ví dụ `200000`, `48`, `5`) chưa đưa vào Constants/Options. Đề xuất kế hoạch refactor không đổi hành vi, chờ tôi duyệt.
2. Cập nhật XML documentation comments cho public interfaces và kiểm tra Swagger/OpenAPI docs trên tất cả endpoints.
3. Ghi lại các quyết định hoặc bài học mới phát sinh vào mục `AUTO MEMORY` của `CLAUDE.md`.
```

---

## ESCAPE HATCH PROMPT (KHI AGENT KẸT > 3 VÒNG)
```text
DỪNG thực thi tự động. Bạn đã thử sửa lỗi này quá 3 lần mà test vẫn fail.
Hãy tóm tắt ngắn gọn: (1) bạn đã thử những gì, (2) giả thuyết lỗi còn lại là gì, (3) file và dòng code nào đang vướng.
Tôi sẽ can thiệp sửa tay phần này và ghi lại vào PLAN.md / CLAUDE.md trước khi tiếp tục các task sau.
```
