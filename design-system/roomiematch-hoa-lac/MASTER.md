# Design System Master File — RoomieMatch Hòa Lạc

> **NGUỒN GỐC:** Khởi tạo bằng engine BM25 từ [`nextlevelbuilder/ui-ux-pro-max-skill`](https://github.com/nextlevelbuilder/ui-ux-pro-max-skill) (`--lang vi --tokens css --preview`), sau đó hiệu chỉnh **bảng màu thương hiệu ấm (Vàng → Cam → Hồng/Magenta)** theo `Bao_Cao_Tong_Hop_Du_An_RoomieMatch.md` §2.4 và xác minh **100% cặp màu đạt chuẩn WCAG 2.1 AA (≥ 4.5:1)**.
>
> **QUY TẮC ÁP DỤNG:** Khi dựng một màn hình cụ thể, **luôn đọc file override trong `pages/` trước** (nếu có); phần còn lại kế thừa từ file `MASTER.md` này.

---

**Project:** RoomieMatch Hòa Lạc (ASP.NET Core 8 Razor Pages + Tailwind CSS v3 / Bootstrap 5.3 + HTMX)
**Token Files:** `tokens.json` (W3C DTCG JSON) · `tokens.css` (`:root` CSS Variables) · `preview.html`
**Icon Set (BẮT BUỘC):** **Phosphor Icons** hoặc **Lucide** (SVG thống nhất, **KHÔNG dùng emoji làm icon**)
**Target Viewports:** `375px` (Mobile-first cho SV quẹt thẻ) · `768px` · `1024px` · `1440px`

---

## 1. Bảng màu thương hiệu & Ngữ nghĩa (WCAG 2.1 AA Verified)

| Vai trò | Hex | CSS Variable | Tỷ lệ tương phản (verified) | Cách dùng |
| :--- | :--- | :--- | :---: | :--- |
| **Brand Amber** | `#F59E0B` | `--brand-amber` | `8.31:1` (chữ `#0F172A`) | Đầu gradient logo, nhãn **Tin VIP** |
| **Brand Orange** | `#EA580C` | `--brand-orange` | Decorative / Large | Giữa gradient logo & banner Hero |
| **Brand Rose** | `#E11D48` | `--brand-rose` | `4.70:1` (chữ `#FFFFFF`) | Cuối gradient logo, nút **Like / Match** |
| **Primary** | `#C2410C` | `--color-primary` | `5.18:1` (chữ `#FFFFFF`) | CTA chính (Đặt cọc, Đăng phòng, Tìm kiếm) |
| **Primary Hover** | `#9A3412` | `--color-primary-hover` | `7.31:1` (chữ `#FFFFFF`) | Hover nút chính |
| **Secondary** | `#BE123C` | `--color-secondary` | `6.29:1` (chữ `#FFFFFF`) | Nút phụ nhấn mạnh tương tác Match |
| **Trust Green** | `#047857` | `--color-trust-green` | `5.48:1` (`#FFFFFF`) / `5.21:1` (`#ECFDF5`) | **Green Flag**, Escrow giữ cọc an toàn, Đã ký hợp đồng |
| **Blue Tick** | `#0369A1` | `--color-blue-tick` | `5.57:1` (`#F0F9FF`) | Nhãn **Tích xanh RoomieMatch** (đã xác minh thực địa) |
| **Warning / PCCC** | `#92400E` | `--color-warning` | `6.84:1` (`#FFFBEB`) | Banner **Thông tin an toàn PCCC sơ bộ** (`EARS[SAAS-003]`), đếm ngược 48h |
| **Destructive** | `#DC2626` | `--color-destructive` | `4.83:1` (`#FFFFFF`) / `5.91:1` (`#FEF2F2` text `#B91C1C`) | **Red Flag**, Hard Block, Khiếu nại, lỗi form |
| **Background** | `#FFFBF5` | `--color-background` | — | Nền kem ấm thân thiện sinh viên |
| **Foreground** | `#1C1917` | `--color-foreground` | `16.96:1` | Chữ chính |
| **Card** | `#FFFFFF` | `--color-card` | — | Thẻ phòng, thẻ quẹt 2 mặt, card dashboard |
| **Muted Surface** | `#FEF3E7` | `--color-muted` | `6.97:1` (`#57534E`) | Vùng lọc, bảng phí, ô header bảng |
| **Muted Text** | `#57534E` | `--color-muted-foreground` | `7.40:1` | Nhãn phụ, metadata, placeholder rõ |
| **Border** | `#FED7AA` | `--color-border` | — | Viền card ấm; dùng `#E7E5E4` cho kẻ bảng |

**Brand Gradient (chỉ dùng cho Logo, Hero strip, Banner Mutual Match — không lạm dụng lên text nhỏ):**
```css
background: linear-gradient(135deg, #F59E0B 0%, #EA580C 52%, #E11D48 100%);
```

---

## 2. Typography (Chuẩn dấu tiếng Việt — `ui-ux-pro-max-skill --lang vi`)

- **Heading & UI:** `Be Vietnam Pro` (weights `400, 500, 600, 700, 800`) — tối ưu dấu thanh tiếng Việt, không bị dính dấu.
- **Body Fallback:** `Noto Sans`.
- **Mono (`tabular-nums` bắt buộc):** `JetBrains Mono` — dùng cho **mã phòng (`P201`)**, **mã VietQR**, **chỉ số điện/nước**, **giá tiền VNĐ**, **điểm % matching**, **đếm ngược 48h**.

| Cấp độ | Kích thước / Line-height | Weight | Sử dụng |
| :--- | :--- | :---: | :--- |
| Hero H1 | `clamp(2rem, 4vw, 3rem)` / `1.15` | `800` | Trang chủ `/` |
| Page H1 | `1.75rem (28px)` / `1.25` | `700` | Tiêu đề trang `/rooms`, `/landlord/dashboard` |
| Section H2 | `1.25rem (20px)` / `1.3` | `700` | Card header, block sections |
| Body | `0.9375rem–1rem (15–16px)` / `1.55` | `400` | Mô tả, bảng phí, điều khoản |
| Label / Badge | `0.75rem–0.8125rem (12–13px)` / `1.2` | `600` | Chip, Green/Red Flag, trạng thái phòng |

---

## 3. Phong cách thị giác & Quy tắc UX cốt lõi (từ `ui-ux-pro-max-skill`)

- **Style:** **Soft Vibrant Marketplace** — nền sáng ấm, bo góc nhất quán (`rounded-2xl` cho cards lớn, `rounded-lg` cho nút/input, `rounded-full` cho badge/chip), bóng đổ mềm có sắc ấm, khoảng thở thoáng (`space-y-4`, `p-6`).
- **Landing Pattern:** **Hero + Testimonials + CTA** (từ khảo sát `n=68` thật: *94,2% từng mâu thuẫn ở ghép · 48,5% ảnh khác thực tế · 100% miễn phí cho sinh viên*).
- **Quy tắc Form & Validation:**
  - Validate khi `onBlur` (chỉ khi ô đã có dữ liệu) và `onSubmit` — **không báo lỗi sớm khi đang gõ lần đầu**.
  - Hiển thị **Focusable Error Summary** (`role="alert" tabindex="-1"`) ở đầu form khi submit lỗi, kèm link nhảy tới từng trường; giữ nguyên dữ liệu người dùng đã nhập (trừ password).
- **Quy tắc Touch & Keyboard Accessibility:**
  - Vùng chạm trên mobile tối thiểu `44×44px`, khoảng cách giữa các nút `gap-2` (`≥ 8px`).
  - Mọi interactive element có `cursor: pointer`, `focus-visible:ring-2` rõ nét.
  - Badge số lượng/trạng thái động dùng `role="status" aria-atomic="true"` kèm ngữ cảnh rõ (ví dụ: *"3 phòng trống tại Tân Xã"*), không đọc số trống rỗng.
  - Tôn trọng `prefers-reduced-motion: reduce`.
- **Quy tắc Đặc thù RoomieMatch (Trust & Legal):**
  - **Nhãn PCCC sơ bộ (`EARS[SAAS-003]`):** Luôn đặt trong hộp `--color-warning-bg`, icon `shield-warning` SVG, ghi chính xác: *"Thông tin an toàn sơ bộ do chủ trọ/CTV ghi nhận"*. TUYỆT ĐỐI KHÔNG ghi "Đạt chuẩn PCCC pháp lý".
  - **Ẩn SĐT/Zalo (`EARS[MATCH-004]`):** Hiển thị khóa bảo mật rõ ràng trên thẻ ứng viên (*"Liên hệ được bảo vệ đến khi cả hai Mutual Match & đồng ý chia sẻ"*).
  - **Ẩn CCCD (`EARS[ESCROW-004]`):** Luôn mask dạng `*******1234` trên mọi bảng danh sách.

---

## 4. Anti-Patterns (CẤM SỬ DỤNG)

- ❌ Dùng emoji thay cho SVG icon (`🔥`, `✅`, `🏠`).
- ❌ Dùng màu chữ cam sáng `#F59E0B` hoặc `#EA580C` trực tiếp trên nền trắng cho chữ nhỏ (fail contrast < 4.5:1 — phải dùng `#C2410C`).
- ❌ Dùng hiệu ứng hover scale làm xô lệch layout (dùng `shadow` + `translateY(-2px)` trong `150–250ms`).
- ❌ Tự ý thêm bộ lọc tuyến bus hay sạc xe điện làm filter chính (Out of Scope).
- ❌ Tạo nút/banner thu phí sinh viên dưới bất kỳ hình thức nào.

---

## 5. Pre-Delivery UI Checklist (Áp dụng cho cả Dev 1, Dev 2, Dev 3)

- [ ] Đã import `design-system/roomiematch-hoa-lac/tokens.css`.
- [ ] Không có emoji làm icon (100% Phosphor/Lucide SVG; `aria-hidden="true"` cho icon trang trí, `aria-label` cho icon button).
- [ ] Có `cursor-pointer`, hover mượt `150–250ms`, `focus-visible:ring-2`, và `motion-reduce:transition-none`.
- [ ] Text thường đạt contrast ≥ `4.5:1`; giá tiền & chỉ số dùng `tabular-nums`.
- [ ] Có đủ 4 trạng thái UI: **Loading (Skeleton)** · **Empty State** · **Error State** · **Success Feedback**.
- [ ] Responsive mượt trên `375px`, `768px`, `1024px`, `1440px` (không tràn ngang trên mobile).
