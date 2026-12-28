# SPEC: 2-Tier Lifestyle Matching Engine & Swipe (`feat-matching-engine`)
- **Version:** 1.0.0 | **Status:** APPROVED (Locked for Sprint 1) | **Risk Level:** High (CORE)
- **Owner:** Hoàng (CTO) & Duy (CPO) | **Related Specs:** `feat-auth-dual-profile`, `feat-landlord-saas-listings`

---

## 1. Context & Goal
- **Business Problem:** 94,2% sinh viên từng ở ghép gặp mâu thuẫn (chủ yếu do giờ ngủ/thức 35,3%, vệ sinh 35,3%, riêng tư 32,4%, tiền bạc 27,9%). Các kênh hiện tại không có cơ chế chấm điểm hay cảnh báo xung đột trước khi ở chung.
- **Feature Goal:** Xây dựng bộ máy tính điểm tương thích 2 tầng minh bạch (**Explainable Rule-Based + Weighted Distance**) trong `RoomieMatch.Domain`, sinh tự động **Green Flags / Red Flags** và quản lý luồng quẹt thẻ (`Like` / `Pass`) → `MutualMatched` mở khóa chat nội bộ.
- **Success Metric:** Thời gian tính điểm cho danh sách 500 ứng viên `< 50ms` (`P95`), 100% điểm số có giải trình rõ từng trục, 0% rò rỉ SĐT trước khi `MutualMatched`.

## 2. Actors & Roles
| Actor | Permissions |
| :--- | :--- |
| `Student` (đã hoàn thành 8 câu hỏi) | Xem feed thẻ quẹt 2 mặt (Người + Phòng nếu có), gửi `Like`/`Pass`, xem danh sách đã `MutualMatched`, nhắn tin nội bộ. |
| `System (Domain Engine)` | Lọc Hard Constraints, tính Soft Score `[0..100]`, phát hiện Red/Green Flags, tạo bản ghi `MatchPair`. |

**Actors Out of Scope:** `Landlord` không được xem feed hồ sơ cá nhân của sinh viên tìm bạn ở ghép.

## 3. Functional Requirements (EARS Notation)
- **`EARS[MATCH-001]` (Ubiquitous — Tầng 1 Hard Constraints):** THE `MatchingEngine` SHALL loại bỏ hoàn toàn (`IsHardBlocked = true`, `Score = 0`) mọi cặp ứng viên $(A, B)$ vi phạm ít nhất 1 trong 3 điều kiện cứng:
  1. Không khớp `Gender`/`PreferredRoommateGender` hai chiều (trừ khi chọn `"Any"`).
  2. Một bên có `SmokingHabit == 0` (Không chịu khói thuốc) và bên kia có `SmokingHabit == 2` (Có hút thuốc).
  3. Một bên có `PetPolicy == 0` (Dị ứng/Cấm thú cưng) và bên kia có `PetPolicy == 2` (Đang nuôi thú cưng).
- **`EARS[MATCH-002]` (Ubiquitous — Tầng 2 Soft Weighted Scoring):** WHERE cặp $(A, B)$ vượt qua Tầng 1, THE `MatchingEngine` SHALL tính điểm tương thích $S(A, B) \in [0, 100]$ (làm tròn số nguyên) theo công thức khoảng cách chuẩn hóa với tổng trọng số = $100\%$:
  - `SleepScheduleHour` (trọng số **$25\%$**): $d_1 = \min(|s_A - s_B| / 4.0, 1.0)$
  - `CleanlinessLevel` (trọng số **$25\%$**): $d_2 = |c_A - c_B| / 4.0$
  - `GuestPolicyLevel` (trọng số **$20\%$**): $d_3 = |g_A - g_B| / 3.0$
  - `MaxMonthlyBudgetVnd` (trọng số **$15\%$**): $d_4 = \min(|b_A - b_B| / 1\_500\_000, 1.0)$
  - `NoiseTolerance` (trọng số **$15\%$**): $d_5 = |n_A - n_B| / 4.0$
  - Công thức: $S(A, B) = \text{Round}\big(100 \times (1 - \sum_{i=1}^{5} w_i \cdot d_i)\big)$.
- **`EARS[MATCH-003]` (Event-driven — Radar Green/Red Flags):** WHEN tính điểm cặp $(A, B)$, THE `MatchingEngine` SHALL sinh mảng `GreenFlags` cho các trục có độ lệch chuẩn hóa $d_i \le 0.25$ và `RedFlags` cho các trục có $d_i \ge 0.65$ (ví dụ: *"Lệch giờ ngủ > 2.5 tiếng"*, *"Khác biệt mức độ sạch sẽ ≥ 3 bậc"*).
- **`EARS[MATCH-004]` (State-driven — Privacy Masking):** WHILE trạng thái của cặp $(A, B)$ chưa đạt `MutualMatched`, THE hệ thống SHALL trả về `PhoneNumber = null`, `ZaloId = null`, `Email = null` trong mọi API feed quẹt thẻ.
- **`EARS[MATCH-005]` (Event-driven — Swipe & Mutual Match):** WHEN $A$ gửi `POST /api/v1/matching/swipe` với `Action = Like` tới $B$, THE hệ thống SHALL:
  - Lưu `SwipeAction(Actor=A, Target=B, Action=Like)`.
  - Kiểm tra nếu đã tồn tại `SwipeAction(Actor=B, Target=A, Action=Like)` → tạo/cập nhật `MatchPair` thành `MutualMatched` và mở kênh chat nội bộ giữa $A$ và $B$, trả về `{ isMutualMatch: true, matchPairId }`.
- **`EARS[MATCH-006]` (Event-driven — Contact Reveal):** WHEN hai người đã ở trạng thái `MutualMatched` và cả hai chủ động nhấn *"Chia sẻ liên hệ"* (`ConsentShareContact`), THE hệ thống SHALL cho phép hiển thị `PhoneNumber`/`ZaloId` trong phòng chat của cặp đó.

## 4. Non-Functional Requirements
- **Performance:** `GET /api/v1/matching/feed?limit=20` phản hồi `P95 < 250ms` với 2.000 profiles.
- **Determinism:** `CalculateCompatibility(A, B)` là hàm thuần túy (pure function) trong `RoomieMatch.Domain`, có tính đối xứng $S(A, B) = S(B, A)$ (trừ trường hợp lọc cứng 1 chiều bất đối xứng phải kiểm tra cả $A \to B$ và $B \to A$).

## 5. Data Model (`RoomieMatch.Domain`)
```csharp
public enum SwipeType { Pass = 0, Like = 1 }
public enum MatchStatus { Pending = 0, MutualMatched = 1, Unmatched = 2 }

public sealed record CompatibilityResult(
    int Score,
    bool IsHardBlocked,
    string? HardBlockReason,
    IReadOnlyList<string> GreenFlags,
    IReadOnlyList<string> RedFlags);

public sealed class SwipeDecision
{
    public Guid Id { get; init; }
    public Guid ActorUserId { get; init; }
    public Guid TargetUserId { get; init; }
    public SwipeType Action { get; private set; }
    public DateTimeOffset CreatedAtUtc { get; init; }
}

public sealed class MatchPair
{
    public Guid Id { get; init; }
    public Guid UserAId { get; init; } // UserAId < UserBId để chống trùng cặp
    public Guid UserBId { get; init; }
    public int CompatibilityScoreSnapshot { get; private set; }
    public MatchStatus Status { get; private set; }
    public bool UserAConsentShareContact { get; private set; }
    public bool UserBConsentShareContact { get; private set; }
}
```

## 6. Error Handling Matrix
| HTTP Status | Error Code | Condition |
| :---: | :--- | :--- |
| `400` | `MATCH_SELF_SWIPE` | `ActorUserId == TargetUserId`. |
| `400` | `MATCH_PROFILE_INCOMPLETE` | Người dùng chưa hoàn thành 8 câu hỏi lối sống. |
| `404` | `MATCH_TARGET_NOT_FOUND` | `TargetUserId` không tồn tại hoặc đã ẩn hồ sơ. |
| `409` | `MATCH_ALREADY_SWIPED` | Đã quẹt ứng viên này trước đó (tránh duplicate swipe). |

## 7. Acceptance Criteria (Given-When-Then)
1. **Given** sinh viên A không chịu khói thuốc (`SmokingHabit=0`) và sinh viên B hút thuốc (`SmokingHabit=2`), **When** chạy `CalculateCompatibility(A, B)`, **Then** `IsHardBlocked == true`, `Score == 0`, và B không xuất hiện trên feed của A.
2. **Given** A và B giống nhau hoàn toàn trên 5 trục mềm và qua Tầng 1, **When** chạy `CalculateCompatibility(A, B)`, **Then** `Score == 100`, `RedFlags` rỗng, `GreenFlags` chứa đủ các tiêu chí khớp.
3. **Given** B đã `Like` A trước đó, **When** A gọi `POST /api/v1/matching/swipe` với `Like` cho B, **Then** trả `200 OK` với `isMutualMatch = true`, tạo `MatchPair` trạng thái `MutualMatched` và `PhoneNumber` vẫn bị ẩn cho tới khi có consent.

## 8. Out of Scope
- Huấn luyện Machine Learning / Embedding Vector bằng GPU hay gọi API OpenAI/LLM trong luồng matching.
- Gọi điện/Video call trong app.
