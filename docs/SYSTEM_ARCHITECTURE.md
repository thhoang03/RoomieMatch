# SYSTEM ARCHITECTURE — RoomieMatch Hòa Lạc (.NET 8 + Design System)

> **Mục tiêu:** Tài liệu kiến trúc tổng thể duy nhất (Single Source of Truth) hợp nhất cả 4 Spec lõi (`feat-auth-dual-profile`, `feat-matching-engine`, `feat-landlord-saas-listings`, `feat-escrow-econtract`) và Design System [`design-system/roomiematch-hoa-lac/`](../design-system/roomiematch-hoa-lac/MASTER.md) sinh từ `nextlevelbuilder/ui-ux-pro-max-skill`.

---

## 1. Lưu ý môi trường thực tế (Environment Pre-check)

Kết quả kiểm tra máy hiện tại trước khi khởi tạo solution:
- **SDK đang cài:** `.NET SDK 10.0.401` (CHƯA có `.NET 8.0 SDK` riêng). Nhóm cần thống nhất 1 trong 2:
  - *(Khuyến nghị đúng Hiến pháp):* Cài `.NET 8.0 SDK (LTS)` và chốt `global.json` (`"version": "8.0.x", "rollForward": "latestFeature"`).
  - *(Dự phòng nếu dùng .NET 10 SDK để build `net8.0`):* Giữ `<TargetFramework>net8.0</TargetFramework>` kèm test runtime `net8.0` được cài sẵn trên cả 3 máy.
- **Công cụ có sẵn:** Node `v24.14.1`, npm `11.11.0`, Python `3.14.3`, Git `2.53.0`.
- **Git Repo:** Thư mục dự án hiện **chưa có `.git/` riêng** (`git status` đang leo lên `C:\Users\Admin`). **Dev 1 bắt buộc chạy `git init` ngay tại thư mục dự án** trước khi tạo branch.

---

## 2. Kiến trúc tổng thể (Clean Architecture — Modular Monolith)

```mermaid
flowchart TB
    subgraph Web["src/RoomieMatch.Web [SHELL]"]
        UI["Razor Pages + Tailwind CSS v3 / Bootstrap 5 + HTMX<br/>(design-system/roomiematch-hoa-lac/tokens.css)"]
        API["REST API Controllers (/api/v1/...) + Swagger + IExceptionHandler (ProblemDetails)"]
    end

    subgraph App["src/RoomieMatch.Application [CORE/SHELL]"]
        AuthUC["Auth & Dual-Profile Services + FluentValidation"]
        MatchUC["Matching Feed & Swipe Services + Privacy Masking"]
        SaasUC["Landlord SaaS, Room Search & Billing Services"]
        EscrowUC["Escrow 48h, E-Contract & Commission Services"]
        Ports["Interfaces: ICurrentUserService, IRoomReadService, IRoomReservationGuard, IVietQrService, IPdfGenerator"]
    end

    subgraph Domain["src/RoomieMatch.Domain [CORE — Zero External Deps]"]
        Users["AppUser, StudentLifestyleProfile"]
        Match["MatchingEngine (2-Tier Pure C#), SwipeDecision, MatchPair"]
        Listings["BoardingHouse, Room, MonthlyBill"]
        Tx["EscrowTransaction (State Machine), EscrowAuditLog, EContract"]
    end

    subgraph Infra["src/RoomieMatch.Infrastructure [CORE]"]
        EF["EF Core 8 + PostgreSQL 16 (Prod) / SQLite (Dev & Tests)<br/>snake_case + IEntityTypeConfiguration<T>"]
        Sec["BCrypt.Net-Next (WorkFactor=12) + Cookie/JWT + Magic-Byte File Validator"]
        Adapters["VietQR Mock/Generator + HTML-to-PDF + Serilog"]
    end

    UI --> App
    API --> App
    Infra --> App
    App --> Domain
```

**Dependency Rule (bất biến theo `AGENTS.md`):** `Domain` không tham chiếu bất kỳ package hay project nào. `Application` chỉ tham chiếu `Domain`. `Infrastructure` và `Web` tham chiếu `Application`.

---

## 3. Cấu trúc thư mục chuẩn (Tối ưu tránh xung đột Git cho 3 Dev)

```text
RoomieMatch/
├── Directory.Build.props                    # Nullable=enable, ImplicitUsings=enable, TreatWarningsAsErrors=true
├── RoomieMatch.sln
├── design-system/roomiematch-hoa-lac/       # [SHARED UX/UI] tokens.css, tokens.json, MASTER.md, pages/*.md
├── docs/                                    # Kiến trúc, chia việc 3 người & prompt theo từng dev
├── .sdd/                                    # Hiến pháp, constraints & 4 SPEC.md (Locked)
├── src/
│   ├── RoomieMatch.Domain/
│   │   ├── Common/                          # [Dev 1] DomainException, EntityBase, ErrorCodes
│   │   ├── Users/                           # [Dev 1] AppUser, StudentLifestyleProfile, UserRole
│   │   ├── Matching/                        # [Dev 1] MatchingEngine, CompatibilityResult, SwipeDecision, MatchPair
│   │   ├── Listings/                        # [Dev 2] BoardingHouse, Room, MonthlyBill, HoaLacArea, RoomStatus
│   │   └── Transactions/                    # [Dev 3] EscrowTransaction, EscrowStatus, EscrowAuditLog, EContract
│   ├── RoomieMatch.Application/
│   │   ├── Common/                          # [Dev 1] Result<T>, ICurrentUserService, IUnitOfWork
│   │   ├── Contracts/                       # [SHARED FROZEN M0] IRoomReadService, IRoomReservationGuard
│   │   ├── Auth/                            # [Dev 1] Register, Login, Lockout, Dual-Profile (8 câu)
│   │   ├── Matching/                        # [Dev 1] Feed, Swipe, ConsentShareContact, Internal Chat
│   │   ├── Listings/                        # [Dev 2] BoardingHouse/Room CRUD, 1-Click Publish, Public Filter, Verify
│   │   ├── Billing/                         # [Dev 2] MonthlyBill Calculator + Zalo Copy Template
│   │   ├── Escrow/                          # [Dev 3] Hold, ConfirmVietQr, Dispute, Refund, Disburse
│   │   └── Contracts/Signing/               # [Dev 3] EContract 3-Party OTP + CCCD Masking
│   ├── RoomieMatch.Infrastructure/
│   │   ├── Persistence/
│   │   │   ├── AppDbContext.cs              # [Shared — chỉ thêm DbSet theo phân hệ]
│   │   │   ├── Configurations/              # Mỗi Entity 1 file riêng (IEntityTypeConfiguration<T>)
│   │   │   └── Migrations/
│   │   ├── Auth/                            # [Dev 1] BCryptPasswordHasher, Cookie/JwtService
│   │   ├── Storage/                         # [Dev 2] SafeMediaStorage (MIME + Magic Bytes + Size limit)
│   │   ├── Payments/                        # [Dev 3] VietQrReferenceGenerator + MockWebhook
│   │   └── Pdf/                             # [Dev 3] ContractPdfGenerator (HTML -> PDF)
│   └── RoomieMatch.Web/
│       ├── wwwroot/css/tokens.css           # Copy từ design-system/roomiematch-hoa-lac/tokens.css
│       ├── Controllers/                     # AuthController, ProfilesController, MatchingController [Dev 1]
│       │                                    # RoomsController, LandlordRoomsController, AdminVerifyController [Dev 2]
│       │                                    # EscrowController, ContractsController, AdminEscrowController [Dev 3]
│       └── Pages/
│           ├── Shared/_Layout.cshtml        # [Dev 1] Brand Shell + Nav + tokens.css
│           ├── Auth/, Onboarding/, Matching/ # [Dev 1]
│           ├── Index.cshtml, Rooms/, Landlord/, Admin/Verify/ # [Dev 2]
│           └── Escrow/, Contracts/, Admin/Escrow/             # [Dev 3]
└── tests/
    ├── RoomieMatch.UnitTests/               # Tách folder Users/, Matching/, Listings/, Escrow/
    └── RoomieMatch.IntegrationTests/        # WebApplicationFactory + SQLite In-Memory + Concurrency Tests
```

---

## 4. Mô hình dữ liệu tổng thể (Database ERD — `snake_case`)

```mermaid
erDiagram
    app_users ||--o| student_lifestyle_profiles : "has (Student)"
    app_users ||--o{ boarding_houses : "owns (Landlord)"
    app_users ||--o{ swipe_decisions : "actor/target"
    boarding_houses ||--o{ rooms : "contains"
    rooms ||--o{ student_lifestyle_profiles : "attached_room_id (Dual-Profile)"
    rooms ||--o{ monthly_bills : "billed_monthly"
    rooms ||--o{ escrow_transactions : "reserved_by"
    escrow_transactions ||--|| e_contracts : "generates"
    escrow_transactions ||--o{ escrow_audit_logs : "immutable_log"
    match_pairs ||--o{ chat_messages : "unlocks_after_mutual"

    app_users {
        uuid id PK
        string email UK
        string password_hash "BCrypt wf=12"
        string phone_number "Masked until MutualMatch+Consent"
        string zalo_id "Masked until MutualMatch+Consent"
        int role "1=Student, 2=Landlord, 3=Admin"
        bool is_student_verified
        int failed_login_count
        timestamp lockout_end_utc
    }
    student_lifestyle_profiles {
        uuid user_id PK,FK
        int search_mode "1=SeekingBoth, 2=HasRoom"
        uuid attached_room_listing_id FK
        int smoking_habit "0..2"
        int pet_policy "0..2"
        int sleep_schedule_hour "21..27"
        int cleanliness_level "1..5"
        int guest_policy_level "1..4"
        int noise_tolerance "1..5"
        decimal max_monthly_budget_vnd
    }
    boarding_houses {
        uuid id PK
        uuid landlord_id FK
        int area "1=TanXa,2=ThachHoa,3=PhuHuu,4=BinhYen"
        decimal distance_to_fpt_km
        bool has_fire_extinguisher
        bool has_second_exit
        bool has_fingerprint_lock
        bool has_safe_ev_charging_area
    }
    rooms {
        uuid id PK
        uuid boarding_house_id FK
        string room_code
        int status "1=Vacant,2=Reserved,3=Occupied,4=Maintenance"
        bool is_published_to_marketplace
        decimal monthly_rent_vnd
        decimal deposit_amount_vnd
        decimal electricity_rate_per_kwh
        string water_fee_description
        decimal service_fee_vnd
        string walkthrough_video_url
        bool is_blue_tick_verified
        timestamp safety_inspected_at_utc
        timestamp vip_boost_expires_at_utc
    }
    escrow_transactions {
        uuid id PK
        uuid room_id FK
        uuid primary_student_id FK
        uuid co_tenant_student_id FK
        uuid landlord_id FK
        decimal deposit_amount_vnd
        decimal platform_commission_vnd "200000 or 0"
        int status "1..7"
        string viet_qr_reference_code UK
        timestamp inspection_deadline_utc
        bytea row_version "Optimistic Concurrency"
    }
    e_contracts {
        uuid id PK
        uuid escrow_transaction_id FK
        string landord_id_card_masked "*******1234 in list"
        bool landlord_signed
        bool primary_student_signed
        bool co_tenant_signed
        timestamp fully_signed_at_utc
        string document_url
    }
```

---

## 5. Sơ đồ State Machine Cọc An Toàn 48h (`EARS[ESCROW-001..006]`)

```mermaid
stateDiagram-v2
    [*] --> PendingPayment : "EARS[ESCROW-001] Hold Room (RowVersion lock, Room->Reserved, 30m TTL)"
    PendingPayment --> Expired : "Quá 30 phút chưa CK (Room->Vacant)"
    PendingPayment --> EscrowHeld48h : "EARS[ESCROW-002] Admin/Webhook xác nhận VietQR (+48h deadline)"
    EscrowHeld48h --> Disputed : "SV khiếu nại kèm ảnh/video"
    Disputed --> RefundedToStudent : "EARS[ESCROW-003] Admin xác minh sai thực tế (Commission=0, Room->Vacant)"
    Disputed --> CheckedInVerified : "Admin bác khiếu nại / hai bên đồng ý"
    EscrowHeld48h --> CheckedInVerified : "SV xác nhận phòng đúng mô tả"
    CheckedInVerified --> Disbursed : "EARS[ESCROW-004..005] E-Contract đủ chữ ký OTP (Room->Occupied, Commission=200.000đ)"
    RefundedToStudent --> [*]
    Disbursed --> [*]
    Expired --> [*]
```

---

## 6. Danh mục API & Ma trận Truy vết `EARS[...]` (100% Coverage)

| Module | Endpoint (`kebab-case`, `/api/v1/...`) | Role | Mã `EARS` | Owner |
| :--- | :--- | :---: | :--- | :---: |
| Auth | `POST /api/v1/auth/register` | Guest | `AUTH-001`, `AUTH-002` | Dev 1 |
| Auth | `POST /api/v1/auth/login` | Guest | `AUTH-003` | Dev 1 |
| Profile | `PUT /api/v1/profiles/lifestyle` | Student | `AUTH-004`, `AUTH-005`, `AUTH-006` | Dev 1 |
| Matching | `GET /api/v1/matching/feed?limit=20` | Student | `MATCH-001..004` | Dev 1 |
| Matching | `POST /api/v1/matching/swipe` | Student | `MATCH-005` | Dev 1 |
| Matching | `POST /api/v1/matching/{matchPairId}/consent-contact` | Student | `MATCH-006` | Dev 1 |
| Public | `GET /api/v1/rooms?area=&minPrice=&maxPrice=&blueTick=` | Public | `SAAS-003`, `SAAS-005` | Dev 2 |
| Public | `GET /api/v1/rooms/{id}` | Public | `SAAS-001`, `SAAS-003` | Dev 2 |
| Landlord | `POST/PUT /api/v1/landlord/boarding-houses` | Landlord | `SAAS-003`, `SAAS-006` | Dev 2 |
| Landlord | `POST /api/v1/landlord/rooms/{id}/publish` | Landlord | `SAAS-001`, `SAAS-002`, `SAAS-006` | Dev 2 |
| Landlord | `PATCH /api/v1/landlord/rooms/{id}/status` | Landlord | `SAAS-002`, `SAAS-006` | Dev 2 |
| Landlord | `POST /api/v1/landlord/rooms/{id}/bills` | Landlord | `SAAS-004`, `SAAS-006` | Dev 2 |
| Admin | `POST /api/v1/admin/rooms/{id}/verify-blue-tick` | Admin | `SAAS-003` | Dev 2 |
| Escrow | `POST /api/v1/escrow/hold` | Student | `ESCROW-001`, `ESCROW-006` | Dev 3 |
| Escrow | `POST /api/v1/admin/escrow/{id}/confirm-payment` | Admin | `ESCROW-002`, `ESCROW-006` | Dev 3 |
| Escrow | `POST /api/v1/escrow/{id}/dispute` | Student | `ESCROW-003`, `ESCROW-006` | Dev 3 |
| Escrow | `POST /api/v1/admin/escrow/{id}/refund` | Admin | `ESCROW-003`, `ESCROW-006` | Dev 3 |
| Escrow | `POST /api/v1/escrow/{id}/verify-checkin` | Student | `ESCROW-004`, `ESCROW-006` | Dev 3 |
| Contract | `POST /api/v1/contracts/{id}/sign-otp` | Student/Landlord | `ESCROW-004`, `ESCROW-005`, `ESCROW-006` | Dev 3 |
| Contract | `GET /api/v1/contracts/{id}/document` | Contract Parties | `ESCROW-004` | Dev 3 |

---

## 7. Ràng buộc bất biến (Check trước mọi PR)

1. **B2C Miễn phí 100% / B2B 100%:** Chỉ 3 khoản thu từ Chủ trọ: `200.000đ` hoa hồng chốt cọc · `60.000đ` Tích xanh · `80.000đ/30 ngày` Tin VIP.
2. **Chống Scope Creep:** Không AI đo diện tích ảnh 0.5x · Không bộ lọc bus / trạm sạc xe điện riêng · Không voice/video call · Không cổng thanh toán quốc tế · Không affiliate xe chuyển trọ/mạng.
3. **Bảo mật Nghị định 13/2023:** Ẩn SĐT/Zalo/Email cho đến `MutualMatched` + consent; ẩn CCCD `*******1234`; chống IDOR (`ClaimTypes.NameIdentifier`); BCrypt wf=12; EF Core parameterized queries.
4. **Giới hạn Code (`constitution.md` Article 3):** Method ≤ 40 dòng, File ≤ 300 dòng, `TreatWarningsAsErrors=true`, `dotnet format --verify-no-changes`, test coverage ≥ 80% trên `Domain` & `Application`.
