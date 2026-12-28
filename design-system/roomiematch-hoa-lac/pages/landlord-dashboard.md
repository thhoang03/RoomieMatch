# Page Override: `/landlord/dashboard` & `/admin/verify` (SaaS Chủ Trọ)
> Kế thừa từ `../MASTER.md`. Ưu tiên mật độ thông tin rõ ràng (Desktop `1024–1440px`), thao tác 1-Click.

- **Layout:** Top Summary Strip gồm **4 KPI Cards** (Tổng phòng, Đang trống, Đang giữ cọc Escrow, Doanh thu tháng này — `tabular-nums`).
- **Bảng Quản lý phòng Real-time (`EARS[SAAS-002]`):**
  - Cột: `Mã phòng (Mono)` | `Diện tích & Giá` | `Trạng thái` (Pill: `Vacant` xanh `#047857` / `Reserved` vàng `#92400E` / `Occupied` xám `#57534E`) | `Hiển thị sàn (Toggle 1-Click Publish)` | `Tích xanh / VIP` | `Thao tác`.
  - Khi phòng có cọc Escrow giữ chỗ → **khóa nút đổi sang `Occupied` / xóa** và hiện tooltip giải thích `ROOM_ACTIVE_ESCROW_EXISTS`.
- **Drawer / Modal Checklist An toàn sơ bộ (`EARS[SAAS-003]`):** 4 checkbox rõ ràng + ghi chú ngày cập nhật; hiển thị hộp disclaimer chuẩn `#FFFBEB`.
- **Form Ghi điện/nước & Hóa đơn gửi Zalo (`EARS[SAAS-004]`):**
  - Hiển thị chỉ số tháng trước (read-only `Mono`), nhập chỉ số mới → preview tức thì `Tổng tiền = Tiền phòng + Điện + Nước + Dịch vụ`.
  - Validate `New >= Old` (`onBlur` + `onSubmit`), giữ nguyên input khi lỗi.
  - Nút **"Copy hóa đơn gửi Zalo"** kèm feedback trạng thái *"Đã sao chép!"* trong 2 giây (`role="status"`).
- **Admin `/admin/verify`:** Queue duyệt Tích xanh (`60.000đ`) + khung xem trước video 15s (check ≤ 30 MB) + nút **Cấp Tích xanh** ghi `SafetyInspectedAtUtc`.
