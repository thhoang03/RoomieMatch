# Page Override: `/rooms` & `/rooms/{id}` (Tìm Phòng Hòa Lạc)
> Kế thừa từ `../MASTER.md`. Chỉ ghi nhận các quy tắc bổ sung/ghi đè riêng cho trang tìm phòng.

- **Layout:** Desktop `12-column` (`3 cols` sticky filter sidebar bên trái + `9 cols` grid `3 cột` thẻ phòng). Mobile `375px`: thanh lọc gom vào nút `Bộ lọc` mở Bottom Sheet/Drawer (không chiếm màn hình).
- **Filter Controls (STRICT — theo `EARS[SAAS-005]` & `business-and-safety.md`):**
  - Khu vực Hòa Lạc (chips/select): `Tất cả`, `Tân Xã`, `Thạch Hòa`, `Phú Hữu`, `Bình Yên`.
  - Khoảng giá/tháng (`1.000.000đ` – `5.000.000đ`), Tiện ích cơ bản (điều hòa/nóng lạnh), Toggle **Chỉ phòng Tích xanh**.
  - **CẤM** thêm filter tuyến bus hoặc trạm sạc xe điện riêng lẻ (Out of Scope).
- **Room Card Structure (`rounded-2xl bg-card border-border p-4`):**
  - Media header `16:10` kèm badge góc trái: **Tin VIP** (`#F59E0B` nền / `#0F172A` chữ) & **Tích xanh** (`#F0F9FF` / `#0369A1`), góc phải badge **Video 15s** (nếu có).
  - Giá thuê tháng (`JetBrains Mono`, `tabular-nums`, nổi bật `--color-primary`) + dòng phụ tóm tắt minh bạch (`Điện 3.500đ/kWh · Nước 100k · Dịch vụ 80k`).
  - Footer: khoảng cách tới ĐH FPT (`1,2 km`) + badge nhỏ *"Đã kiểm tra thông tin an toàn sơ bộ"* (nếu có `SafetyInspectedAtUtc`).
- **Trang chi tiết `/rooms/{id}`:**
  - Video walkthrough 15s player (`controls`, `preload="metadata"`, không autoplay).
  - **Bảng phí minh bạch** kẻ dòng `#E7E5E4`, căn phải mọi số tiền bằng `tabular-nums`.
  - **Hộp Checklist An toàn PCCC sơ bộ** nền `#FFFBEB`, chữ `#92400E`, ghi đúng wording pháp lý `EARS[SAAS-003]` + ngày khảo sát.
  - Sticky CTA: **"Đặt cọc giữ chỗ an toàn 48h"** (mở `/escrow/{roomId}`).
