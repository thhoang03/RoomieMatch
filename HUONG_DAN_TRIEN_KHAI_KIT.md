# HƯỚNG DẪN TRIỂN KHAI BỘ KIT SDD + ADD CHO ROOMIEMATCH (.NET 8)

Tài liệu này hướng dẫn cách sử dụng toàn bộ bộ file `.md` và bộ Prompt vừa sinh ra dựa trên cuốn *Playbook: Spec-Driven & Agent-Driven Development* để xây dựng Web/App **RoomieMatch** trên nền tảng **.NET 8**.

---

## 1. CẤU TRÚC THƯ MỤC CHUẨN KHI TẠO REPO MỚI

Khi bạn tạo thư mục code mới cho dự án (ví dụ `C:\Projects\RoomieMatch`), hãy chép bộ file `.md` từ kit này vào đúng vị trí như Chương 13.4 của Playbook khuyến nghị:

```text
RoomieMatch/
├── AGENTS.md                                      # Bộ quy tắc & ngữ cảnh chung cho mọi AI Agent
├── CLAUDE.md                                      # Bộ nhớ dự án (ADR + Lessons Learned từ khảo sát n=68)
├── .sdd/
│   ├── constitution.md                            # Luật bất biến của dự án (.NET 8, Security, Core/Shell)
│   ├── constraints/
│   │   └── business-and-safety.md                 # Ràng buộc kinh doanh (B2B 100%, PCCC, Out of Scope)
│   └── specs/
│       ├── feat-auth-dual-profile/
│       │   └── SPEC.md                            # Spec: Auth + Dual-Profile + Bảng hỏi 8 câu
│       ├── feat-matching-engine/
│       │   └── SPEC.md                            # Spec: Thuật toán Matching 2 tầng + Red/Green Flag
│       ├── feat-landlord-saas-listings/
│       │   └── SPEC.md                            # Spec: SaaS Chủ trọ + Tích xanh + Lọc phòng Hòa Lạc
│       └── feat-escrow-econtract/
│           └── SPEC.md                            # Spec: Cọc an toàn 48h VietQR + E-Contract 3 bên
├── PROMPTS_PLAYBOOK_DOTNET.md                     # Bộ 10+ Prompt chuẩn từ lúc Init đến Security Review
├── RoomieMatch.sln                                # (Sẽ được AI sinh từ Prompt 0B)
├── src/
│   ├── RoomieMatch.Domain/
│   ├── RoomieMatch.Application/
│   ├── RoomieMatch.Infrastructure/
│   └── RoomieMatch.Web/
└── tests/
    ├── RoomieMatch.UnitTests/
    └── RoomieMatch.IntegrationTests/
```

---

## 2. MA TRẬN QUYẾT ĐỊNH CORE & SHELL CHO ROOMIEMATCH (CHƯƠNG 13.1–13.2)

| Phân hệ / Tính năng | Phân loại | Spec Depth | Mức tự chủ Agent | Lý do |
| :--- | :---: | :---: | :---: | :--- |
| **DB Schema & EF Core Migrations** | **CORE** | Full Spec | Guided | Sai schema phải rollback/migrate lại dữ liệu thật. |
| **Auth, Role & Privacy Masking (ẩn SĐT)** | **CORE** | Full Spec | Guided | Rò rỉ SĐT/CCCD vi phạm Nghị định 13 & mất niềm tin nữ sinh. |
| **2-Tier Matching Engine (`Domain`)** | **CORE** | Full Spec | Agentic + Gates | Trái tim USP của sản phẩm; mọi hệ số & flag phải chính xác tuyệt đối. |
| **Escrow 48h & E-Contract State Machine** | **CORE** | Full Spec | Guided (từng bước) | Liên quan trực tiếp đến tiền cọc 2–3 triệu & hoa hồng 200k; cấm double-booking. |
| **Landlord SaaS Billing & Publish Toggle** | **CORE/SHELL** | Full Spec | Agentic + Gates | Đồng bộ `Vacant` ↔ `Occupied` phải atomic trong DB. |
| **Giao diện Razor / Thẻ quẹt / Dashboard** | **SHELL** | Prompt + DoD | Agentic | Sửa CSS/HTML nhanh, verify trực tiếp trên trình duyệt. |
| **Trang xuất hóa đơn text copy gửi Zalo** | **SHELL** | Light / Prompt | Agentic | Không có rủi ro thanh toán tự động, sửa nhanh theo feedback chủ trọ. |

---

## 3. QUY TRÌNH THỰC CHIẾN ĐỀ XUẤT CHO NHÓM 5 SINH VIÊN

1. **Bước 1 — Setup & Agent Pass Test (Ngày 1):**
   - Tạo repo Git mới, copy `.sdd/`, `AGENTS.md`, `CLAUDE.md` vào root.
   - Chạy **Prompt 0A** để xác nhận AI Agent hiểu đúng luật, sau đó chạy **Prompt 0B** để tạo solution `.NET 8`.
2. **Bước 2 — Implement Core theo đúng thứ tự phụ thuộc (Tuần 1–2):**
   - Chạy **Prompt 1** (`feat-auth-dual-profile`) → duyệt Plan → chạy code + `dotnet test`.
   - Chạy **Prompt 2** (`feat-matching-engine`) → kiểm thử chặt bằng xUnit tất cả biên điểm số và Hard Blocks.
   - Chạy **Prompt 3** (`feat-landlord-saas-listings`) → kiểm thử tính tiền điện/nước & đồng bộ ẩn/hiện phòng.
   - Chạy **Prompt 4** (`feat-escrow-econtract`) → **bắt buộc dùng chế độ Guided** để duyệt State Machine & Concurrency trước khi code.
3. **Bước 3 — Lắp ghép Shell UI & Demo MVP (Tuần 3):**
   - Chạy **Prompt 5** để dựng giao diện Razor Pages + Bootstrap/Tailwind.
4. **Bước 4 — Validation Gate 4 Lớp trước khi Demo / Pitching (Tuần 4):**
   - Chạy lần lượt **Prompt 6** (Spec Compliance Check), **Prompt 7** (Test Coverage ≥ 80%), và **Prompt 9** (Security Review — đặc biệt check IDOR và ẩn SĐT).
   - Nếu có bug lặp > 3 lần không tự sửa được, dùng ngay **Escape Hatch Prompt** để giữ kiểm soát codebase.
