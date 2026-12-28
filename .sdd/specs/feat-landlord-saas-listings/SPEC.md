# SPEC: Landlord SaaS Dashboard & Verified Room Listings (`feat-landlord-saas-listings`)
- **Version:** 1.0.0 | **Status:** APPROVED (Locked for Sprint 1) | **Risk Level:** Medium-High (CORE Schema + SHELL UI)
- **Owner:** Tuấn (COO) & Hoàng (CTO) | **Related Specs:** `feat-escrow-econtract`, `feat-matching-engine`

---

## 1. Context & Goal
- **Business Problem:** 48,5% sinh viên gặp ảnh khác thực tế, 41,2% dính phí phát sinh và thiếu thông tin an toàn PCCC; đồng thời tin rao trên Facebook thường là phòng đã cho thuê từ lâu ("phòng ma").
- **Feature Goal:** Cung cấp cho Chủ trọ công cụ **SaaS quản lý phòng mini** (quản lý trạng thái phòng real-time, ghi chỉ số điện/nước tạo hóa đơn hàng tháng, điền checklist thông tin an toàn sơ bộ, **1-Click đẩy phòng trống lên sàn** kèm video 15s và bảng phí minh bạch) — giúp sinh viên tìm phòng chính xác theo bộ lọc Hòa Lạc.
- **Success Metric:** Trạng thái `Vacant` ↔ `Occupied` đồng bộ tức thì (`< 1s`), 100% tin đăng công khai có đủ giá thuê + giá điện/nước + phí dịch vụ + trạng thái kiểm tra an toàn.

## 2. Actors & Roles
| Actor | Permissions |
| :--- | :--- |
| `Landlord` | Tạo/sửa khu trọ (`BoardingHouse`) & từng phòng (`Room`), bật/tắt `IsPublishedToMarketplace`, cập nhật `RoomStatus`, ghi hóa đơn điện/nước, gửi yêu cầu xác thực Tích xanh (`60.000đ`) hoặc gói Đẩy tin VIP (`80.000đ/tháng`). |
| `Admin / CTV` | Kiểm duyệt thực địa, upload video walkthrough 15s, bật cờ `IsBlueTickVerified = true` kèm `SafetyInspectedAtUtc`. |
| `Student / Guest` | Tìm kiếm & lọc phòng công khai (`Tân Xã`, `Thạch Hòa`, `Phú Hữu`, `Bình Yên`, khoảng giá, có điều hòa/nóng lạnh, trạng thái Tích xanh). |

## 3. Functional Requirements (EARS Notation)
- **`EARS[SAAS-001]` (Ubiquitous):** THE hệ thống SHALL yêu cầu mọi `RoomListing` khi bật `IsPublishedToMarketplace = true` phải có đầy đủ các trường chi phí minh bạch: `MonthlyRentVnd`, `DepositAmountVnd`, `ElectricityRatePerKwh`, `WaterFeeDescription`, `InternetAndServiceFeeVnd`, `AreaSqm`, và ít nhất 1 media (ảnh hoặc link/file video walkthrough 15s).
- **`EARS[SAAS-002]` (Event-driven):** WHEN chủ trọ chuyển trạng thái phòng từ `Vacant` sang `Occupied` hoặc `Reserved` trên Dashboard quản lý, THE hệ thống SHALL tự động ẩn phòng đó khỏi kết quả tìm kiếm công khai (`IsPublishedToMarketplace = false`) trong cùng transaction database.
- **`EARS[SAAS-003]` (Ubiquitous — PCCC Disclaimer):** THE hệ thống SHALL hiển thị thông tin an toàn PCCC dưới dạng checklist sơ bộ (`HasFireExtinguisher`, `HasSecondExit`, `HasFingerprintLock`, `HasSafeEvChargingArea`) kèm nhãn chữ chính xác *"Thông tin an toàn sơ bộ do chủ trọ/CTV ghi nhận"* — KHÔNG hiển thị nhãn *"Chứng nhận đạt chuẩn PCCC pháp lý"*.
- **`EARS[SAAS-004]` (Event-driven — Tính tiền điện nước tháng):** WHEN chủ trọ nhập chỉ số `ElectricOld`, `ElectricNew`, `WaterOld`, `WaterNew` cho phòng `Occupied`, THE hệ thống SHALL kiểm tra `New >= Old`, tự động tính `TotalAmountVnd = MonthlyRent + ElectricCost + WaterCost + ServiceFee` và tạo bản ghi `MonthlyBill` để chủ trọ copy nội dung gửi Zalo cho khách.
- **`EARS[SAAS-005]` (Event-driven — Lọc & Xếp hạng tin VIP):** WHEN người dùng truy vấn `GET /api/v1/rooms`, THE hệ thống SHALL chỉ trả về phòng có `Status == Vacant` và `IsPublishedToMarketplace == true`, sắp xếp ưu tiên theo thứ tự: (1) `IsVipBoosted` còn hạn → (2) `IsBlueTickVerified` → (3) `UpdatedAtUtc` mới nhất.
- **`EARS[SAAS-006]` (Unwanted behavior):** IF chủ trọ cố sửa/xóa phòng thuộc `LandlordId` khác, THEN THE hệ thống SHALL từ chối với `HTTP 403 Forbidden`.

## 4. Non-Functional Requirements
- **Performance:** `GET /api/v1/rooms` hỗ trợ phân trang (`page`, `pageSize <= 50`), latency `P95 < 200ms`.
- **Upload Limits:** Ảnh tối đa 5 MB (`image/jpeg`, `image/png`, `image/webp`); Video walkthrough tối đa 30 MB (`video/mp4`, `video/webm`).

## 5. Data Model (`RoomieMatch.Domain`)
```csharp
public enum RoomStatus { Vacant = 1, Reserved = 2, Occupied = 3, Maintenance = 4 }
public enum HoaLacArea { TanXa = 1, ThachHoa = 2, PhuHuu = 3, BinhYen = 4 }

public sealed class BoardingHouse
{
    public Guid Id { get; init; }
    public Guid LandlordId { get; init; }
    public string Name { get; private set; } = default!;
    public HoaLacArea Area { get; private set; }
    public string AddressDetail { get; private set; } = default!;
    public decimal DistanceToFptKm { get; private set; }
    public bool HasFireExtinguisher { get; private set; }
    public bool HasSecondExit { get; private set; }
    public bool HasFingerprintLock { get; private set; }
    public bool HasSafeEvChargingArea { get; private set; }
}

public sealed class Room
{
    public Guid Id { get; init; }
    public Guid BoardingHouseId { get; init; }
    public string RoomCode { get; private set; } = default!; // e.g., "P201"
    public RoomStatus Status { get; private set; }
    public bool IsPublishedToMarketplace { get; private set; }
    public decimal AreaSqm { get; private set; }
    public decimal MonthlyRentVnd { get; private set; }
    public decimal DepositAmountVnd { get; private set; }
    public decimal ElectricityRatePerKwh { get; private set; }
    public string WaterFeeDescription { get; private set; } = default!;
    public decimal ServiceFeeVnd { get; private set; }
    public string? WalkthroughVideoUrl { get; private set; }
    public bool IsBlueTickVerified { get; private set; }
    public DateTimeOffset? SafetyInspectedAtUtc { get; private set; }
    public DateTimeOffset? VipBoostExpiresAtUtc { get; private set; }
}
```

## 6. Error Handling Matrix
| HTTP Status | Error Code | Condition |
| :---: | :--- | :--- |
| `400` | `ROOM_MISSING_TRANSPARENT_FEES` | Đẩy lên sàn khi thiếu giá thuê, tiền cọc hoặc giá điện/nước. |
| `400` | `BILL_INVALID_METER_READING` | Chỉ số điện/nước mới nhỏ hơn chỉ số cũ. |
| `403` | `ROOM_FORBIDDEN_OWNER` | Thao tác trên nhà trọ không thuộc quyền sở hữu. |
| `409` | `ROOM_ACTIVE_ESCROW_EXISTS` | Không thể xóa/chuyển `Occupied` thủ công khi phòng đang có cọc Escrow giữ chỗ. |

## 7. Acceptance Criteria (Given-When-Then)
1. **Given** chủ trọ tạo phòng P201 đầy đủ chi phí minh bạch và bấm `1-Click Publish`, **When** gọi `POST /api/v1/landlord/rooms/{id}/publish`, **Then** phòng xuất hiện trên `GET /api/v1/rooms`.
2. **Given** phòng P201 đang hiển thị công khai, **When** chủ trọ đổi trạng thái sang `Occupied`, **Then** phòng biến mất khỏi `GET /api/v1/rooms` ngay lập tức.
3. **Given** chủ trọ nhập `ElectricNew = 120` và `ElectricOld = 150`, **When** gọi `POST /api/v1/landlord/rooms/{id}/bills`, **Then** trả `400 Bad Request` (`BILL_INVALID_METER_READING`).

## 8. Out of Scope
- Gửi tin nhắn Zalo ZNS tự động thật (MVP chỉ sinh sẵn đoạn text hóa đơn + nút "Copy gửi Zalo" để tiết kiệm chi phí 2,4 triệu/năm ở giai đoạn thử nghiệm).
- Bản đồ Google Maps API trả phí tính đường đi thực tế (dùng `DistanceToFptKm` nhập và kiểm chứng khi khảo sát).
