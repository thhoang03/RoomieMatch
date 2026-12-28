# CLAUDE.md — Project DNA & Memory (RoomieMatch .NET 8)
# Đọc AGENTS.md và .sdd/constitution.md trước để nắm toàn bộ luật dự án.

## MANUAL MEMORY (human-maintained)

### Architecture Decisions (ADR)
- **ADR-001 (ASP.NET Core 8 Modular Monolith):** Chọn kiến trúc Clean Architecture trong một solution `.NET 8` duy nhất thay vì Microservices vì nhóm chỉ có 5 sinh viên (1 CTO phụ trách kỹ thuật), cần triển khai nhanh, dễ debug và chi phí VPS thấp (~500k/tháng).
- **ADR-002 (2-Tier Explainable Matching Engine):** Chọn Rule-Based Hard Gates + Normalized Weighted Distance ($O(N)$, chạy trực tiếp bằng C# LINQ/in-memory) thay vì Black-box AI/LLM API vì: (1) giải thích được rõ lý do hợp/xung đột (Green/Red Flag), (2) zero hallucination, (3) chi phí API bằng 0 ở giai đoạn MVP.
- **ADR-003 (100% Free B2C / 100% Revenue from Landlords):** Mọi tính năng sinh viên đều miễn phí trọn đời. Doanh thu chỉ thu từ Chủ trọ (200k hoa hồng kết nối, 60k xác thực Tích xanh, 80k đẩy tin VIP). Không làm hoa hồng đối tác vận tải/internet để tránh rò rỉ dòng tiền và rủi ro chất lượng.
- **ADR-004 (SaaS-enabled Marketplace + 48h Escrow):** Chủ trọ cập nhật trạng thái phòng thật qua Dashboard quản lý mini để triệt tiêu tin ảo; sinh viên đặt cọc qua VietQR tạm giữ 48h trước khi ký E-Contract 3 bên để chống lừa cọc và chống chủ trọ "đi đêm".
- **ADR-005 (Dual-Profile Model):** Một người dùng sinh viên có thể mang trạng thái `SeekingRoomAndRoommate` (chưa có phòng) hoặc `HasRoomSeekingRoommate` (đã có phòng, cần người vào ở ghép — bắt buộc gắn kèm `RoomListingId`).

### Lessons Learned (từ Khảo sát thực địa n = 68 & Phản biện)
- **LESSON-001 (Bảng hỏi < 10 câu):** Chỉ 32,4% người dùng *"chắc chắn"* trả lời 10–15 câu hỏi thói quen; 80,9% chấp nhận nếu ngắn gọn. Do đó bài test onboarding giới hạn đúng **8 câu hỏi cốt lõi** (3 Hard Constraints + 5–6 Soft Axes).
- **LESSON-002 (Ưu tiên giá trị thiết thực):** 3 tính năng top đầu là *Minh bạch giá & phí (51,5%)*, *Hồ sơ thói quen (50,0%)*, *Điểm tương thích (48,5%)*, và *Video thực tế (39,7%)*. Không ưu tiên bộ lọc bus (8,8%) hay sạc xe điện (2,9%).
- **LESSON-003 (Pháp lý PCCC):** Không gắn nhãn "Đạt chuẩn PCCC pháp lý" do cơ quan nhà nước cấp; chỉ hiển thị **"Đã kiểm tra thông tin an toàn PCCC sơ bộ"** kèm checklist minh bạch (lối thoát hiểm, bình chữa cháy, cửa vân tay, ngày kiểm tra).
- **LESSON-004 (Bảo mật thông tin liên hệ):** Chỉ 22,1% chọn ẩn SĐT làm yếu tố hàng đầu, nhưng vẫn bắt buộc giữ cơ chế **ẩn SĐT/Zalo cho đến khi Mutual Match** như một rào cản bảo vệ quyền riêng tư theo Nghị định 13/2023/NĐ-CP.
- **LESSON-005 (Không đo diện tích bằng ảnh 0.5x):** Camera góc rộng làm méo phối cảnh; tuyệt đối không xây dựng tính năng AI đo $m^2$ từ ảnh. Dùng video walkthrough 15s không cắt ghép.

### Current Sprint Notes
- **Sprint 1 Focus:** Hoàn thiện 4 Spec lõi (`Auth/Dual-Profile`, `Matching Engine`, `Landlord SaaS`, `Escrow/E-Contract`) và dựng Solution `.NET 8`.
- **Blocked:** Chưa có tài khoản doanh nghiệp cổng thanh toán tự động -> MVP dùng VietQR tĩnh/động kèm xác nhận Admin (`ManualVerify` / Webhook mock).
- **Next:** Sau khi có bản chạy local với SQLite/PostgreSQL, thực hiện phỏng vấn xác nhận mức phí với 15–20 chủ trọ tại Tân Xã / Thạch Hòa.

---

## PATTERNS TO FOLLOW (.NET 8)
- **Result Pattern:** Các UseCase trả về `Result<T>` hoặc ném typed `DomainException` / `ValidationException` được map bởi `GlobalExceptionHandler` (`IExceptionHandler` trong .NET 8) sang `ProblemDetails`.
- **EF Core Configuration:** Tách mỗi Entity configuration ra class riêng kế thừa `IEntityTypeConfiguration<T>` trong `Infrastructure/Persistence/Configurations/`.
- **No N+1 Queries:** Luôn dùng `.AsNoTracking()` cho query đọc, và `.Include()` hoặc `.Select()` projection cho DTO.
- **Test Naming:** `MethodName_StateUnderTest_ExpectedBehavior` (ví dụ: `CalculateScore_SmokerWithNonSmoker_ReturnsZeroAndHardBlock`).

---

## AUTO MEMORY (AI Agent appends here)
- [Agent sẽ tự động ghi nhận bug patterns, EF Core migration notes, và quyết định kỹ thuật phát sinh tại đây sau mỗi sprint.]
