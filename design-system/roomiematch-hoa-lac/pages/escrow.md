# Page Override: `/escrow/{roomId}`, `/contracts/{id}`, `/admin/escrow`
> Kế thừa từ `../MASTER.md`. Thiết kế hướng **Financial Trust & Zero Ambiguity** (không sặc sỡ; ưu tiên chữ sắc nét, số `tabular-nums`, trạng thái rõ ràng).

- **Stepper Tiến trình 5 bước (ngang trên desktop, dọc trên mobile):**
  1. `Giữ chỗ (30p)` → 2. `Tạm giữ cọc 48h (VietQR)` → 3. `Xác nhận nhận phòng` → 4. `Ký E-Contract 3 bên (OTP)` → 5. `Hoàn tất & Giải ngân`.
- **Màn hình VietQR (`/escrow/{roomId}`):**
  - Khung mã QR nền trắng tinh (`padding: 16px`), viền `#E7E5E4`, kèm nút copy từng dòng: *Số tài khoản · Số tiền · Nội dung chuyển khoản (`VietQrReferenceCode` font `Mono`)*.
  - Đồng hồ đếm ngược 30 phút (chờ CK) hoặc **48 giờ kiểm chứng phòng** (`warning-bg` `#FFFBEB` / chữ `#92400E`).
  - Khi đang `EscrowHeld48h`: 2 nút đối lập rõ ràng — **"Phòng đúng mô tả — Xác nhận nhận phòng"** (`--color-trust-green`) và **"Khiếu nại phòng sai thực tế"** (viền `--color-destructive`, mở modal đính kèm ảnh/video).
- **Màn hình E-Contract 3 bên (`/contracts/{id}`):**
  - Bố cục mô phỏng văn bản hợp đồng sạch (`max-width: 760px`, nền trắng, lề rộng), ghi rõ vai trò trung gian công nghệ theo `business-and-safety.md` §3.
  - Mọi số **CCCD hiển thị dạng mask `*******1234`** (`Mono`).
  - Bảng trạng thái ký OTP của 3 bên (*Chủ trọ · Người thuê chính · Người ở ghép nếu có*).
- **Admin `/admin/escrow`:** Bảng đối soát hiển thị rõ `Tiền cọc`, `Hoa hồng (200.000đ khi giải ngân / 0đ khi hoàn cọc)`, nút xác nhận VietQR & giải quyết khiếu nại (bắt buộc nhập lý do vào `EscrowAuditLog`), timeline audit **chỉ đọc (immutable)**.
