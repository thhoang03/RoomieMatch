# Page Override: `/matching` & `/onboarding` (Hồ sơ 8 câu & Thẻ quẹt 2 mặt)
> Kế thừa từ `../MASTER.md`. Mobile-first (`375px` ưu tiên số 1).

## `/onboarding` (Bài khảo sát đúng 8 câu — < 90 giây)
- **Progress Bar:** Hiển thị rõ `Câu X / 8` + ước tính `~60 giây còn lại` (theo `LESSON-001` giữ drop-off thấp).
- **Bước chọn Dual-Profile đầu tiên (`EARS[AUTH-004]`):** 2 thẻ radio lớn có icon SVG:
  - *"Chưa có phòng — Tìm cả phòng & bạn"* (`SeekingRoomAndRoommate`)
  - *"Đã có phòng — Tìm bạn vào ở ghép"* (`HasRoomSeekingRoommate` → bắt buộc hiện ô chọn `RoomListingId` hoặc tạo nháp phòng!).
- **Không hiển thị quá 2 câu hỏi/màn hình trên mobile**; nút `Tiếp tục` sticky ở đáy (`min-height: 48px`).

## `/matching` (Thẻ quẹt 2 mặt Dual-Profile)
- **Card Container:** Chiều rộng tối đa `420px` căn giữa màn hình, hiệu ứng **flip 3D mượt (`220ms`)** hoặc **2 tab rõ ràng** (*Mặt 1: Hồ sơ lối sống* | *Mặt 2: Phòng đang có* — chỉ bật tab Mặt 2 khi ứng viên ở chế độ `HasRoomSeekingRoommate`).
- **Accessibility bắt buộc (không chỉ hỗ trợ kéo/vuốt!):** Nút bấm **Pass (`X`)**, **Lật mặt thẻ**, và **Like (`Heart`)** luôn hiển thị cố định dưới thẻ (`min-size: 56×56px`, `gap-4`, hỗ trợ phím `←` / `→` / `Space`!). Tôn trọng `prefers-reduced-motion`.
- **Điểm tương thích & Radar Flags (`EARS[MATCH-002..003]`):**
  - Vòng/Badge điểm `%` nổi bật (`JetBrains Mono`, `tabular-nums`).
  - **Green Flags:** Chip nền `#ECFDF5`, chữ `#047857`, icon `check-circle`.
  - **Red Flags:** Chip nền `#FEF2F2`, chữ `#B91C1C`, icon `warning-circle`.
- **Privacy Banner (`EARS[MATCH-004]`):** Khối khóa nhỏ nền `#FEF3E7`: *"SĐT & Zalo được ẩn cho tới khi cả hai Mutual Match và chủ động bật Chia sẻ liên hệ."*
- **Modal Mutual Match:** Dùng `--gradient-brand`, hiệu ứng fade nhẹ (`250ms`), 2 nút: **Nhắn tin ngay** / **Tiếp tục khám phá**.
