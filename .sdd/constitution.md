# CONSTITUTION.md — Project Law (RoomieMatch .NET 8)
# Ratified: 2026-12-16 | Team: Nhóm 2 EXE101 (Hương, Duy, Hoàng, Tuấn, Mạnh) | Version: 1.0
# RULE: Mọi Spec, Code và quyết định kỹ thuật của cả con người lẫn AI Agent đều phải tuân thủ tài liệu này. Thay đổi Hiến pháp cần sự đồng thuận của cả nhóm.

---

## ARTICLE 1 — TECH STACK (IMMUTABLE)
- **Platform:** `.NET 8.0` (ASP.NET Core 8.0, C# 12).
- **Architecture:** Clean Architecture (`Domain` → `Application` → `Infrastructure` → `Web`).
- **Database:** PostgreSQL 16 (Production/Staging) qua `EF Core 8`; SQLite (Local Dev / Test nhanh). Không dùng NoSQL cho dữ liệu giao dịch.
- **Validation:** `FluentValidation` cho mọi Command/Request DTO.
- **UI:** Razor Pages / MVC / Blazor SSR + Bootstrap 5 hoặc Tailwind CSS (không chuyển sang SPA React/Angular giữa chừng nếu chưa sửa Hiến pháp).

## ARTICLE 2 — CORE VS. SHELL BOUNDARY (HYBRID SDD + ADD)
- **CORE (Bắt buộc Full Spec + Human Approval từng bước):**
  1. Database Schema & EF Core Migrations (`Infrastructure/Persistence`).
  2. Authentication, Role Authorization (Student / Landlord / Admin) & Privacy masking.
  3. 2-Tier Lifestyle Matching Engine (`Domain/Matching`).
  4. Escrow 48h & E-Contract State Machine (`Domain/Transactions`).
  5. API Contracts (`/api/v1/...`).
- **SHELL (Áp dụng Light Spec / Prompt + Agentic Execution + DoD):**
  1. Giao diện UI Razor/HTML/CSS (bộ lọc, thẻ quẹt 2 mặt, dashboard chủ trọ).
  2. CRUD cơ bản không chứa state machine tiền tệ.
  3. Unit/Integration Test scaffolding & Swagger documentation.

## ARTICLE 3 — CODING STANDARDS (.NET 8)
- Bật `<Nullable>enable</Nullable>` và `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` trong `Directory.Build.props` (hoặc từng `.csproj`).
- Độ dài tối đa 1 method: **40 dòng** (tách private helper hoặc service nhỏ nếu vượt quá).
- Độ dài tối đa 1 file: **300 dòng** (tách file theo feature/partial nếu vượt quá).
- Bắt buộc chạy `dotnet format --verify-no-changes` trước khi merge.
- Comment giải thích **TẠI SAO (WHY)** và gắn tag `// EARS[ID]`, không comment giải thích *cái gì*. Xóa sạch `TODO` trước khi tạo PR.

## ARTICLE 4 — SECURITY & DATA PRIVACY (NON-NEGOTIABLE)
- **Mật khẩu:** Hash bằng `BCrypt.Net-Next` (`WorkFactor = 12`). Không bao giờ lưu plain text hoặc MD5/SHA256 không salt.
- **Chống IDOR:** Không tin `userId` hoặc `landlordId` từ body/query. Luôn lấy từ `ClaimTypes.NameIdentifier` của phiên đăng nhập.
- **Bảo mật danh tính người thuê:** Trước khi hai người đạt trạng thái `MutualMatched`, mọi endpoint trả về hồ sơ ứng viên **PHẢI** gán `PhoneNumber = null`, `ZaloId = null`, `Email = null`.
- **SQL Injection:** Cấm tuyệt đối nối chuỗi SQL (`FromSqlRaw` với `$""`). Chỉ dùng EF LINQ hoặc `FromSqlInterpolated`.
- **Upload Video/Ảnh phòng:** Kiểm tra MIME type + Magic bytes + giới hạn dung lượng (Ảnh ≤ 5 MB, Video walkthrough 15s ≤ 30 MB).
- **Bảo vệ dữ liệu cá nhân:** Tuân thủ Nghị định 13/2023/NĐ-CP; ẩn/mã hóa số CCCD trong bảng hợp đồng điện tử khi trả ra API danh sách.

## ARTICLE 5 — TESTING & VALIDATION GATE (4 LAYERS)
Mọi PR merge vào `main` phải vượt qua **4 lớp kiểm tra (B6 Validation Gate)**:
- **L1 (Automated):** `dotnet build` + `dotnet test` pass 100% (coverage ≥ 80% trên `Domain` & `Application`), `dotnet format` sạch.
- **L2 (Spec Compliance):** Mọi câu `SHALL` trong `SPEC.md` của feature có code implement + tag `// EARS[...]`, không code tính năng ngoài `Out of Scope`.
- **L3 (Constitution & Security):** Không lộ secret, không N+1 query, không lỗi IDOR/SQLi.
- **L4 (Acceptance):** Kịch bản `Given-When-Then` chạy thông suốt trên bản local/staging.

## ARTICLE 6 — AI AGENT GOVERNANCE & ESCAPE HATCH
- Agent phải trình bày **Execution Plan** (B3) và dừng chờ người duyệt trước khi sửa file thuộc tầng **CORE**.
- Nếu Agent kẹt quá **3 vòng sửa lỗi** trên cùng một vấn đề → kích hoạt **Escape Hatch**: dừng agent, lập trình viên tự sửa tay, ghi log vào `PLAN.md` và cập nhật `CLAUDE.md`.
- Sau mỗi 3–5 task do Agent tạo, Tech Lead thực hiện **Human-Led Refactoring** để kiểm soát technical debt.
