# SPEC: Authentication & Dual-Profile Onboarding (`feat-auth-dual-profile`)
- **Version:** 1.0.0 | **Status:** APPROVED (Locked for Sprint 1) | **Risk Level:** High (CORE)
- **Owner:** Hoàng (CTO) & Duy (CPO) | **Related Specs:** `feat-matching-engine`, `feat-landlord-saas-listings`

---

## 1. Context & Goal
- **Business Problem:** 91,2% sinh viên tìm bạn ở ghép gặp rào cản vì không biết người lạ có đáng tin hay thói quen ra sao, đồng thời chia làm 2 tệp (đã có phòng vs. chưa có phòng). Tuy nhiên, chỉ 32,4% sẵn sàng trả lời bảng hỏi dài 10–15 câu.
- **Feature Goal:** Cho phép đăng ký/đăng nhập theo 3 vai trò (`Student`, `Landlord`, `Admin`), xác thực email sinh viên Hòa Lạc (`@fpt.edu.vn`, `@vnu.edu.vn`) và thiết lập **Dual-Profile** kèm bài khảo sát thói quen đúng **8 câu hỏi** trong < 90 giây.
- **Success Metric:** Tỷ lệ hoàn thành onboarding ≥ 80% trên số user đăng ký; 0 lỗi rò rỉ SĐT trước khi match.

## 2. Actors & Roles
| Actor | Permissions |
| :--- | :--- |
| `Guest` | Đăng ký tài khoản mới, đăng nhập. |
| `Student` | Cập nhật Hồ sơ lối sống, chọn chế độ `SeekingRoomAndRoommate` hoặc `HasRoomSeekingRoommate` (gắn `RoomListingId`), ẩn SĐT mặc định. |
| `Landlord` | Đăng ký tài khoản chủ trọ, quản lý thông tin nhà trọ, không tham gia luồng quẹt roommate. |
| `Admin` | Xác minh tài khoản chủ trọ và badge sinh viên nếu dùng thẻ SV thủ công. |

**Actors Out of Scope:** Tài khoản doanh nghiệp chuyển đồ, tài khoản môi giới không sở hữu trọ.

## 3. Functional Requirements (EARS Notation)
- **`EARS[AUTH-001]` (Ubiquitous):** THE hệ thống SHALL mã hóa toàn bộ mật khẩu bằng `BCrypt.Net.BCrypt.HashPassword` với `workFactor = 12` trước khi lưu vào PostgreSQL/SQLite.
- **`EARS[AUTH-002]` (Event-driven):** WHEN người dùng đăng ký với vai trò `Student` và email kết thúc bằng `@fpt.edu.vn` hoặc `@vnu.edu.vn`, THE hệ thống SHALL gắn cờ `IsStudentVerified = true` sau khi xác nhận OTP/link email (hoặc đánh dấu `PendingVerification` trong môi trường dev nếu bật `UseMockEmailOtp = true`).
- **`EARS[AUTH-003]` (State-driven):** WHILE tài khoản bị khóa do nhập sai mật khẩu ≥ 5 lần liên tiếp trong 15 phút, THE hệ thống SHALL từ chối đăng nhập trong 15 phút tiếp theo và trả về `HTTP 423 Locked` (`AUTH_ACCOUNT_LOCKED`).
- **`EARS[AUTH-004]` (Event-driven):** WHEN sinh viên tạo hoặc cập nhật hồ sơ với chế độ `HasRoomSeekingRoommate`, THE hệ thống SHALL bắt buộc người dùng chọn `RoomListingId` hợp lệ (phòng đã tồn tại trong hệ thống) hoặc tạo nháp thông tin phòng đi kèm; nếu thiếu SHALL trả về `HTTP 400` (`DUAL_PROFILE_ROOM_REQUIRED`).
- **`EARS[AUTH-005]` (Ubiquitous):** THE hệ thống SHALL giới hạn bảng hỏi lối sống onboarding đúng **8 trường bắt buộc**:
  1. `GenderPreference` (Nam / Nữ / Không yêu cầu)
  2. `SmokingHabit` (Không hút & Không chịu khói / Không hút nhưng chấp nhận / Có hút)
  3. `PetPolicy` (Dị ứng hoặc Không nuôi / Chấp nhận thú cưng / Đang nuôi thú cưng)
  4. `SleepScheduleHour` (Giờ ngủ trung bình: `21`–`27` đại diện 21h–03h sáng)
  5. `CleanlinessLevel` (Thang `1`–`5`)
  6. `GuestAndPartnerPolicy` (Cấp `1`–`4`: 1=Không khách, 2=Ban ngày, 3=Ngủ lại có báo trước, 4=Thoải mái)
  7. `MaxMonthlyBudgetVnd` (Ngân sách tối đa/người: `1_000_000`–`5_000_000`)
  8. `NoiseTolerance` (Thang `1`–`5`: 1=Yên tĩnh tuyệt đối, 5=Thoải mái)
- **`EARS[AUTH-006]` (Unwanted behavior):** IF request cập nhật hồ sơ truyền `UserId` khác với `UserId` trong JWT/Cookie `ClaimsPrincipal`, THEN THE hệ thống SHALL bỏ qua `UserId` trong body (hoặc trả `HTTP 403 Forbidden`).

## 4. Non-Functional Requirements
- **Performance:** `POST /api/v1/auth/login` và `PUT /api/v1/profiles/lifestyle` có latency `P95 < 200ms`.
- **Security:** Token JWT (nếu dùng API) hết hạn sau 60 phút, Refresh Token 7 ngày; Cookie `HttpOnly`, `SameSite=Lax`, `Secure` ở Production. Không trả `PasswordHash` trong bất kỳ DTO nào.

## 5. Data Model (C# Entities — `RoomieMatch.Domain`)
```csharp
public enum UserRole { Student = 1, Landlord = 2, Admin = 3 }
public enum RoomieSearchMode { SeekingRoomAndRoommate = 1, HasRoomSeekingRoommate = 2 }

public sealed class AppUser
{
    public Guid Id { get; init; }
    public string Email { get; private set; } = default!;
    public string PasswordHash { get; private set; } = default!;
    public string FullName { get; private set; } = default!;
    public string PhoneNumber { get; private set; } = default!;
    public string? ZaloId { get; private set; }
    public UserRole Role { get; private set; }
    public bool IsStudentVerified { get; private set; }
    public int FailedLoginCount { get; private set; }
    public DateTimeOffset? LockoutEndUtc { get; private set; }
}

public sealed class StudentLifestyleProfile
{
    public Guid UserId { get; init; }
    public RoomieSearchMode SearchMode { get; private set; }
    public Guid? AttachedRoomListingId { get; private set; }
    public string Gender { get; private set; } = default!;
    public string PreferredRoommateGender { get; private set; } = default!;
    public int SmokingHabit { get; private set; }      // 0: No+Intolerant, 1: No+Tolerant, 2: Smoker
    public int PetPolicy { get; private set; }         // 0: Allergic/No, 1: Tolerant, 2: HasPet
    public int SleepScheduleHour { get; private set; } // 21..27
    public int CleanlinessLevel { get; private set; }  // 1..5
    public int GuestPolicyLevel { get; private set; }  // 1..4
    public int NoiseTolerance { get; private set; }    // 1..5
    public decimal MaxMonthlyBudgetVnd { get; private set; }
    public bool IsActiveForMatching { get; private set; }
}
```

## 6. Error Handling Matrix
| HTTP Status | Error Code | Condition |
| :---: | :--- | :--- |
| `400` | `VALIDATION_ERROR` | Sai định dạng email, mật khẩu < 8 ký tự, hoặc thang điểm ngoài phạm vi. |
| `400` | `DUAL_PROFILE_ROOM_REQUIRED` | Chọn `HasRoomSeekingRoommate` nhưng `AttachedRoomListingId == null`. |
| `401` | `AUTH_INVALID_CREDENTIALS` | Sai email hoặc mật khẩu. |
| `409` | `AUTH_EMAIL_EXISTS` | Email đã được đăng ký. |
| `423` | `AUTH_ACCOUNT_LOCKED` | Nhập sai mật khẩu ≥ 5 lần. |

## 7. Acceptance Criteria (Given-When-Then)
1. **Given** sinh viên nhập `manh@fpt.edu.vn`, mật khẩu hợp lệ và chọn `Student`, **When** gọi `POST /api/v1/auth/register`, **Then** trả `201 Created`, lưu `PasswordHash` dạng BCrypt và không trả `PasswordHash`/`PhoneNumber` ra public DTO.
2. **Given** sinh viên chọn `HasRoomSeekingRoommate` nhưng không đính kèm `AttachedRoomListingId`, **When** gọi `PUT /api/v1/profiles/lifestyle`, **Then** trả `400 Bad Request` với `DUAL_PROFILE_ROOM_REQUIRED`.
3. **Given** sinh viên nhập sai mật khẩu 5 lần, **When** thử đăng nhập lần thứ 6 đúng mật khẩu trong vòng 15 phút, **Then** trả `423 Locked`.

## 8. Out of Scope
- Đăng nhập Google/Facebook OAuth2 (dời sang Phase 2 sau MVP).
- Upload ảnh CCCD xác minh eKYC tự động bằng AI OCR.
