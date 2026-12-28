# Business & Safety Constraints — RoomieMatch Hòa Lạc
# Layer 2 Constraints (Đọc trước khi thiết kế hoặc implement bất kỳ tính năng nào)

## 1. RÀNG BUỘC MÔ HÌNH KINH DOANH & TÀI CHÍNH
- **Sinh viên miễn phí 100%:** Hệ thống KHÔNG ĐƯỢC thu bất kỳ khoản phí nào từ tài khoản `Student` (không thu phí quẹt thẻ, không thu phí chat, không thu phí hợp đồng ở ghép).
- **100% doanh thu từ Chủ nhà trọ (B2B):** Chỉ hỗ trợ ghi nhận 3 loại phí chuẩn cho tài khoản `Landlord`:
  1. `BookingCommission`: **200.000 VNĐ** / phòng chốt cọc thành công.
  2. `BlueTickVerificationFee`: **60.000 VNĐ** / phòng xác thực thực địa (CTV kiểm tra & quay video).
  3. `VipListingBoostFee`: **80.000 VNĐ** / gói / 30 ngày đẩy tin ưu tiên.
- **Không tích hợp đối tác liên kết (Affiliate):** Tuyệt đối không tạo module hoa hồng xe chuyển trọ, lắp mạng Internet hay bán nội thất trong hệ thống.

## 2. RÀNG BUỘC PHẠM VI ĐỊA LÝ & MVP
- **Khu vực mặc định:** Cụm Đô thị ĐH Hòa Lạc gồm 4 xã trọng điểm thuộc huyện Thạch Thất, Hà Nội: `Tân Xã`, `Thạch Hòa`, `Phú Hữu`, `Bình Yên` (kèm bán kính tới `ĐH FPT Hòa Lạc` và `ĐHQGHN Hòa Lạc`).
- **Bảng hỏi lối sống tinh gọn:** Tối đa **8 câu hỏi** trong luồng onboarding (3 điều kiện lọc cứng + 5–6 trục thói quen mềm) để không gây drop-off (chỉ 32,4% khảo sát sẵn sàng làm bài test dài).

## 3. RÀNG BUỘC AN TOÀN PCCC & PHÁP LÝ
- **Cách hiển thị nhãn an toàn:** Không được viết *"Phòng đạt chuẩn PCCC theo quy định nhà nước"* nếu không có văn bản thẩm duyệt của cơ quan Công an PCCC. Hệ thống chỉ hiển thị nhãn **"Đã kiểm tra thông tin an toàn sơ bộ"** đi kèm ngày khảo sát và các hạng mục checklist cụ thể (`Có bình chữa cháy`, `Có lối thoát hiểm thứ 2`, `Có khóa vân tay/camera`, `Có quy định sạc xe điện an toàn`).
- **Vai trò nền tảng:** Điều khoản sử dụng và màn hình E-Contract phải ghi rõ RoomieMatch là nền tảng trung gian công nghệ bảo chứng cọc 48h và cung cấp mẫu thỏa thuận; chủ trọ và người thuê chịu trách nhiệm pháp lý về tính xác thực giấy tờ nhân thân (CCCD).

## 4. RÀNG BUỘC CHỐNG SCOPE CREEP (OUT OF SCOPE TOÀN DỰ ÁN MVP)
Các tính năng sau bị **cấm implement** trong giai đoạn MVP để giữ đúng lộ trình tinh gọn:
- AI tự đo diện tích $m^2$ qua ảnh chụp phòng trọ (do lỗi méo góc rộng 0.5x).
- Bộ lọc tuyến xe buýt (Bus 107/74) và bộ lọc trạm sạc xe điện riêng lẻ (chỉ gộp thành 1 checkbox trong mục ghi chú an toàn nếu cần, không làm bộ lọc tìm kiếm chính).
- Chat bằng giọng nói/video call tích hợp (chỉ dùng text chat nội bộ).
- Thanh toán thẻ tín dụng quốc tế (chỉ hỗ trợ VietQR chuyển khoản ngân hàng nội địa).
