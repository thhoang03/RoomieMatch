# AGENTS.md — Project Context & Rules for AI Agents
# Version: 1.0 | Updated: 2026-12-16 | Project: RoomieMatch Hòa Lạc (.NET 8)

> **BẮT BUỘC ĐỌC TRƯỚC KHI CODE:** Mọi AI Agent (Cursor, Claude Code, Copilot, Cline, Antigravity) phải đọc file này, `CLAUDE.md`, và `.sdd/constitution.md` trước khi lập kế hoạch hoặc chỉnh sửa bất kỳ dòng code nào.

---

## 1. PROJECT OVERVIEW
- **Name:** RoomieMatch Hòa Lạc
- **Type:** Full-stack Web Application (SaaS-enabled Marketplace + End-to-End Rental Transaction Platform)
- **Domain:** PropTech / Co-living / Student Shared Housing (Beachhead: Khu đô thị ĐH Hòa Lạc — ĐH FPT & ĐHQGHN)
- **Stage:** MVP Development (Sprint 1 — Core Foundation)
- **Users:**
  - **Sinh viên / Người thuê (B2C — Miễn phí 100% trọn đời):** Tìm phòng trọ đã xác thực + tìm bạn ở ghép tương thích lối sống (Dual-Profile + Swipe/Match).
  - **Chủ nhà trọ (B2B — Nguồn thu 100%):** Quản lý phòng trống real-time, checklist thông tin an toàn PCCC sơ bộ, 1-click đẩy tin, xác thực Tích xanh, nhận cọc & ký hợp đồng điện tử.
  - **Admin / CTV Xác thực:** Duyệt phòng, cập nhật nhãn "Tích xanh RoomieMatch", đối soát giao dịch cọc Escrow.

---

## 2. TECH STACK (STRICT — DO NOT DEVIATE)
- **Runtime & SDK:** `.NET 8.0` (LTS), C# 12 (`<Nullable>enable</Nullable>`, `<ImplicitUsings>enable</ImplicitUsings>`)
- **Backend Framework:** ASP.NET Core 8.0 (Clean Architecture / Modular Monolith: Web API + Razor Pages hoặc Blazor SSR/Interactive)
- **ORM & Database:** Entity Framework Core 8.0 + PostgreSQL 16 (`Npgsql.EntityFrameworkCore.PostgreSQL`); dùng SQLite (`Microsoft.EntityFrameworkCore.Sqlite`) chỉ cho local quick-dev/in-memory integration tests nếu được cấu hình trong `appsettings.Development.json`.
- **Authentication & Authorization:** ASP.NET Core Cookie Authentication (cho Razor/Web UI) hoặc JWT Bearer (cho API) + `BCrypt.Net-Next` (work factor = 12).
- **Validation:** `FluentValidation.AspNetCore` trên mọi DTO/Command đầu vào.
- **API Docs:** `Swashbuckle.AspNetCore` (Swagger / OpenAPI 3.0) bắt buộc cho mọi API endpoint.
- **Logging:** `Serilog.AspNetCore` (structured logging).
- **Testing:** `xUnit` + `FluentAssertions` + `Moq` (Unit Tests) + `Microsoft.AspNetCore.Mvc.Testing` (`WebApplicationFactory` Integration Tests).
- **Frontend Styling:** Bootstrap 5.3 hoặc Tailwind CSS v3 + HTMX/Vanilla JS (hạn chế SPA phức tạp để tối ưu tốc độ đội ngũ sinh viên).

---

## 3. ARCHITECTURE PRINCIPLES (CORE & SHELL MODEL)
Áp dụng **Clean Architecture** phân tách rõ **CORE (SDD bắt buộc)** và **SHELL (ADD linh hoạt)**:

```text
src/
├── RoomieMatch.Domain/          # [CORE] Entities, ValueObjects, Enums, Matching Engine (Pure C#, zero external deps)
├── RoomieMatch.Application/     # [CORE/SHELL] UseCases, DTOs, Validators, Interfaces (IMatchingService, IEscrowService)
├── RoomieMatch.Infrastructure/  # [CORE] EF Core DbContext, Migrations, Repositories, BCrypt, VietQR/Storage Adapters
├── RoomieMatch.Web/             # [SHELL] Controllers / Minimal APIs / Razor Pages, Middleware, ProblemDetails, UI
└── tests/
    ├── RoomieMatch.UnitTests/
    └── RoomieMatch.IntegrationTests/
```

- **Dependency Rule:** `Domain` không phụ thuộc layer nào. `Application` chỉ phụ thuộc `Domain`. `Infrastructure` và `Web` phụ thuộc `Application`.
- **No Fat Controllers:** Controllers / PageModels chỉ nhận request, gọi FluentValidation, điều phối Application Service, và trả HTTP status code chuẩn (`200`, `201`, `400`, `401`, `403`, `404`, `409`, `500` với RFC 7807 `ProblemDetails`).
- **No Raw SQL String Concatenation:** 100% truy vấn qua EF Core LINQ hoặc `FromSqlInterpolated` parameterized.
- **EARS Traceability:** Mọi business rule quan trọng trong code `Domain` / `Application` phải gắn comment trace tới mã yêu cầu spec (ví dụ: `// EARS[MATCH-001]: Hard constraint filter`).

---

## 4. FILE NAMING & CONVENTIONS
- **C# Classes, Methods, Properties, Interfaces:** `PascalCase` (`MatchingEngineService.cs`, `IMatchingService`, `CalculateCompatibilityScore()`).
- **Local variables, parameters:** `camelCase` (`userId`, `roomListing`).
- **Private fields:** `_camelCase` (`_dbContext`).
- **API Routes:** `kebab-case` dưới prefix `/api/v1/` (ví dụ: `/api/v1/matching/candidates`, `/api/v1/escrow-deposits`).
- **Database Tables & Columns:** `snake_case` (ví dụ: `user_profiles`, `room_listings`, `escrow_transactions`) thông qua cấu hình convention EF Core.

---

## 5. FORBIDDEN PATTERNS (VIOLATION = REJECT PR)
1. **NEVER** lưu password, connection string production, JWT secret hoặc VietQR API key trực tiếp trong code hoặc commit lên Git (chỉ dùng `dotnet user-secrets` hoặc Environment Variables).
2. **NEVER** bỏ qua FluentValidation hoặc trust `UserId` từ Request Body (luôn lấy `UserId` từ `ClaimsPrincipal` sau khi xác thực).
3. **NEVER** làm lộ số điện thoại, Zalo ID hoặc link Facebook cá nhân của người tìm ở ghép trong API response khi trạng thái match chưa là `MutualMatched`.
4. **NEVER** dùng `.Result` hoặc `.Wait()` trên `Task` (tránh deadlock; luôn dùng `async/await` kèm `CancellationToken`).
5. **NEVER** tự ý thêm tính năng ngoài `Out of Scope` của Spec (không thêm đo diện tích bằng AI ảnh 0.5x, không thêm bộ lọc tuyến bus/sạc xe điện, không thêm hoa hồng đối tác vận tải/internet).
6. **NEVER** để `Console.WriteLine` trong code chính thức — dùng `ILogger<T>` / Serilog.

---

## 6. DEFINITION OF DONE (PER TASK)
- [ ] `dotnet build` pass với 0 errors và 0 warnings nghiêm trọng.
- [ ] `dotnet test` pass 100% (không skip test, không hạ thấp assertion).
- [ ] Unit tests bao phủ happy path, error cases và boundary values cho logic mới (mục tiêu ≥ 80% trên `Domain` & `Application`).
- [ ] Mọi câu `SHALL` trong `SPEC.md` tương ứng đều có code + comment `// EARS[ID]` và test xác minh.
- [ ] Swagger/OpenAPI annotations đầy đủ cho endpoint mới.
- [ ] Không còn comment `// TODO` hoặc `// HACK` trong code commit.

---

## 7. GIT & WORKFLOW CONVENTIONS
- **Branches:** `feat/[feature-name]` | `fix/[bug-name]` | `spec/[feature-name]` | `chore/[task]`
- **Commits:** `[type]([scope]): [description]` (ví dụ: `feat(matching): implement 2-tier compatibility scoring engine`)
- **Hybrid Rule:** Không viết code cho thành phần `CORE` trước khi `SPEC.md` và `PLAN.md` được Tech Lead/Human duyệt. Nếu agent sửa lỗi lặp > 3 lần không qua → kích hoạt **Escape Hatch** (dừng agent, sửa tay, ghi chú vào `PLAN.md` và cập nhật `CLAUDE.md`).

---

## 8. CURRENT SPRINT CONTEXT
- **Sprint:** Sprint 1 — Foundation & Core MVP
- **Focus:** Dựng khung Clean Architecture `.NET 8`, Auth + Dual-Profile (8 câu thói quen), Thuật toán Matching 2 tầng, Quản lý phòng Chủ trọ (SaaS mini), và Luồng Cọc Escrow 48h + E-Contract.
- **Active Specs:**
  - `.sdd/specs/feat-auth-dual-profile/SPEC.md`
  - `.sdd/specs/feat-matching-engine/SPEC.md`
  - `.sdd/specs/feat-landlord-saas-listings/SPEC.md`
  - `.sdd/specs/feat-escrow-econtract/SPEC.md`
