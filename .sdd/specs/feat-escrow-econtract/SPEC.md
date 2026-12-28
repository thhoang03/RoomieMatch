# SPEC: 48h Safe Escrow Deposit & 3-Party E-Contract (`feat-escrow-econtract`)
- **Version:** 1.0.0 | **Status:** APPROVED (Locked for Sprint 1) | **Risk Level:** Critical (CORE — Financial State Machine)
- **Owner:** Hoàng (CTO) & Hương (CEO) | **Related Specs:** `feat-landlord-saas-listings`, `feat-matching-engine`

---

## 1. Context & Goal
- **Business Problem:** Sinh viên sợ bị lừa mất cọc cho nick ảo/phòng không đúng mô tả (23,5% sợ nhất trước khi thuê); đồng thời RoomieMatch cần tránh bị chủ trọ và khách "đi đêm" qua mặt sàn để thu đúng hoa hồng **200.000đ/phòng** từ chủ trọ.
- **Feature Goal:** Quản lý toàn trình khép kín qua State Machine chặt chẽ: `HoldRequested` → `EscrowHeld48h` (qua VietQR) → `CheckedInVerified` → `EContractSigned` → `DisbursedToLandlord` (trừ 200.000đ hoa hồng) HOẶC `RefundedToStudent` nếu phòng sai thực tế.
- **Success Metric:** Zero duplicate transitions (chống race condition khi 2 người cọc cùng 1 phòng), 100% chuyển trạng thái có bản ghi `EscrowAuditLog`.

## 2. Actors & Roles
| Actor | Permissions |
| :--- | :--- |
| `Student` (1 hoặc 2 người ghép cặp) | Tạo yêu cầu giữ chỗ cọc, xem mã VietQR, bấm xác nhận *"Phòng đúng mô tả"* hoặc *"Khiếu nại sai thực tế"* trong vòng 48h, ký E-Contract bằng OTP. |
| `Landlord` | Xác nhận đồng ý cho thuê, ký E-Contract bằng OTP, nhận giải ngân tiền cọc (đã khấu trừ phí hoa hồng 200.000đ). |
| `Admin` | Xác nhận tiền vào tài khoản VietQR trung gian (MVP), xử lý tranh chấp nếu sinh viên khiếu nại sai mô tả, bấm giải ngân/hoàn cọc. |

## 3. Functional Requirements (EARS Notation)
- **`EARS[ESCROW-001]` (Event-driven — Khóa phòng chống double-booking):** WHEN sinh viên tạo yêu cầu đặt cọc cho `RoomId` ở trạng thái `Vacant`, THE hệ thống SHALL sử dụng Optimistic Concurrency (`RowVersion` / DB Transaction) để chuyển `Room.Status` sang `Reserved` và sinh `EscrowTransaction` ở trạng thái `PendingPayment` (hết hạn sau 30 phút nếu chưa chuyển khoản).
- **`EARS[ESCROW-002]` (Event-driven — Tạm giữ cọc 48h):** WHEN Admin hoặc Payment Webhook xác nhận đã nhận đủ `DepositAmountVnd` qua VietQR, THE hệ thống SHALL chuyển `EscrowTransaction` sang `EscrowHeld48h`, thiết lập `InspectionDeadlineUtc = Now + 48 hours`, và ẩn phòng khỏi sàn.
- **`EARS[ESCROW-003]` (State-driven — Hoàn cọc khi sai thực tế):** WHILE giao dịch đang ở `EscrowHeld48h`, IF sinh viên gửi khiếu nại kèm bằng chứng ảnh/video phòng sai cam kết và Admin xác minh đúng, THEN THE hệ thống SHALL chuyển trạng thái sang `RefundedToStudent`, mở lại `Room.Status = Vacant`, và không thu hoa hồng chủ trọ.
- **`EARS[ESCROW-004]` (Event-driven — Ký Hợp đồng điện tử 3 bên):** WHEN sinh viên xác nhận nhận phòng (`CheckedInVerified`), THE hệ thống SHALL tạo `EContract` (gồm Chủ trọ + Người thuê chính + Người ở ghép nếu có), yêu cầu đủ chữ ký OTP từ các bên tham gia, và xuất file HTML/PDF hợp đồng lưu trữ immutable.
- **`EARS[ESCROW-005]` (Event-driven — Giải ngân & Khấu trừ hoa hồng):** WHEN `EContract` đạt trạng thái `FullySigned`, THE hệ thống SHALL:
  1. Chuyển `Room.Status` sang `Occupied` và `IsPublishedToMarketplace = false`.
  2. Chuyển `EscrowTransaction` sang `ReadyForDisbursement` / `Disbursed`.
  3. Tạo bản ghi doanh thu `LandlordCommissionFee = 200_000m` VNĐ (cộng thêm `60_000m` nếu có sử dụng gói xác thực Tích xanh chưa thanh toán).
- **`EARS[ESCROW-006]` (Ubiquitous — Audit Trail):** THE hệ thống SHALL ghi một bản ghi `EscrowAuditLog(TransactionId, FromStatus, ToStatus, ActorUserId, Note, TimestampUtc)` cho mọi lần chuyển trạng thái mà không được phép xóa hoặc sửa log.

## 4. Non-Functional Requirements
- **Concurrency & Idempotency:** Hai request đặt cọc đồng thời vào cùng 1 phòng `Vacant` chỉ được phép thành công đúng **1 request**; request thứ hai bắt buộc nhận `HTTP 409 Conflict` (`ROOM_NOT_VACANT`).
- **Security:** Số CCCD trong `EContract` phải được mã hóa hoặc mask (`*******1234`) trong các API danh sách; link tải PDF hợp đồng chỉ cho phép các bên liên quan có mặt trong hợp đồng truy cập.

## 5. Data Model (`RoomieMatch.Domain`)
```csharp
public enum EscrowStatus
{
    PendingPayment = 1,
    Expired = 2,
    EscrowHeld48h = 3,
    Disputed = 4,
    RefundedToStudent = 5,
    CheckedInVerified = 6,
    Disbursed = 7
}

public sealed class EscrowTransaction
{
    public Guid Id { get; init; }
    public Guid RoomId { get; init; }
    public Guid PrimaryStudentId { get; init; }
    public Guid? CoTenantStudentId { get; init; }
    public Guid LandlordId { get; init; }
    public decimal DepositAmountVnd { get; private set; }
    public decimal PlatformCommissionVnd { get; private set; } // Default: 200_000m
    public EscrowStatus Status { get; private set; }
    public string VietQrReferenceCode { get; private set; } = default!;
    public DateTimeOffset? InspectionDeadlineUtc { get; private set; }
    public byte[] RowVersion { get; set; } = default!;
}

public sealed class EContract
{
    public Guid Id { get; init; }
    public Guid EscrowTransactionId { get; init; }
    public DateOnly StartDate { get; private set; }
    public int DurationMonths { get; private set; }
    public bool LandlordSigned { get; private set; }
    public bool PrimaryStudentSigned { get; private set; }
    public bool CoTenantSigned { get; private set; }
    public DateTimeOffset? FullySignedAtUtc { get; private set; }
    public string? DocumentUrl { get; private set; }
}
```

## 6. Error Handling Matrix
| HTTP Status | Error Code | Condition |
| :---: | :--- | :--- |
| `400` | `ESCROW_INVALID_TRANSITION` | Gọi chuyển trạng thái sai luồng state machine (ví dụ chưa cọc đã đòi giải ngân). |
| `403` | `CONTRACT_FORBIDDEN_SIGNER` | Người ký không phải chủ trọ hoặc sinh viên trong giao dịch. |
| `409` | `ROOM_NOT_VACANT` | Phòng đã có người giữ chỗ hoặc đã thuê. |
| `422` | `ESCROW_DEADLINE_EXPIRED` | Quá hạn 30 phút thanh toán hoặc sai thời hạn khiếu nại. |

## 7. Acceptance Criteria (Given-When-Then)
1. **Given** phòng P201 ở trạng thái `Vacant`, **When** 2 sinh viên A và C gửi `POST /api/v1/escrow/hold` đồng thời, **Then** đúng 1 người nhận `201 Created` và `Room.Status` chuyển thành `Reserved`; người còn lại nhận `409 Conflict` (`ROOM_NOT_VACANT`).
2. **Given** giao dịch ở trạng thái `CheckedInVerified` và hợp đồng 3 bên đã đủ chữ ký OTP, **When** hệ thống hoàn tất ký, **Then** `Room.Status` trở thành `Occupied`, `PlatformCommissionVnd == 200_000m` và `EscrowAuditLog` ghi đủ toàn bộ lịch sử chuyển trạng thái.
3. **Given** giao dịch ở trạng thái `EscrowHeld48h` và Admin duyệt khiếu nại phòng sai thực tế, **When** hoàn cọc, **Then** `Status == RefundedToStudent`, `PlatformCommissionVnd == 0`, và `Room.Status` trở lại `Vacant`.

## 8. Out of Scope
- Tích hợp cổng thanh toán tự động VNPAY/MoMo/Chứng thư số CA VNPT (MVP dùng VietQR + OTP xác nhận nội bộ + HTML-to-PDF).
- Tự động gia hạn hợp đồng và thu tiền thuê phòng hàng tháng qua ví điện tử.
