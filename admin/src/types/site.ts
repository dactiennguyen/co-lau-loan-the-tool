/** Cài đặt trang web (khoá `site`, `[site]` của world.toml, `core::site::SiteRules`). */
export interface SiteRules {
  /** Tắt: trang web ẩn Đăng nhập, API từ chối đăng nhập mới. */
  login: boolean
  /** Tắt: trang web ẩn Đăng ký, API từ chối đăng ký (đăng ký trong game không đổi). */
  register: boolean
  /** Tắt: trang web ẩn mọi nút tải game và mục Tải game. */
  downloads: boolean
  /** Link tải từng nền tảng; trống: nút đó trên web ghi "Sắp ra mắt". */
  android_url: string
  ios_url: string
  pc_url: string
  mac_url: string
  /** Công tắc riêng từng nền tảng (thêm 26/12; server cũ chưa có, thiếu coi như bật). Tắt: nút ghi "Sắp ra mắt", link vẫn giữ. */
  android_show?: boolean
  ios_show?: boolean
  pc_show?: boolean
  mac_show?: boolean
  /** Bốn kênh ở thanh Cộng đồng ghim trên đầu trang web. `*_show` tắt: không hiện kênh; link trống: kênh ghi "Sắp ra mắt". */
  zalo_show: boolean
  zalo_url: string
  facebook_show: boolean
  facebook_url: string
  telegram_show: boolean
  telegram_url: string
  /** Kênh TikTok (thêm 25/12; server cũ chưa có hai ô này). Mặc định ẩn. */
  tiktok_show: boolean
  tiktok_url: string
  /** Hộp thông báo (modal) hiện mỗi lần vào trang chủ (cả khi tải lại trang). */
  notice_show: boolean
  /** Tiêu đề lớn của hộp. */
  notice_title: string
  /** Lời dưới tiêu đề; trống được. */
  notice_text: string
  /** Link của nút chính; trống: nút chính dẫn vào nhóm Zalo (khi nhóm đang hiện và có link). */
  notice_url: string
  /** Hai mốc đếm ngược ở đầu trang chủ (thêm 25/12; server cũ chưa có các ô này). Tới giờ mở thì trang web tự ẩn mốc. */
  countdown1_show: boolean
  /** Tên mốc, ví dụ "Open Test". */
  countdown1_title: string
  /** Giờ mở theo giờ Việt Nam, dạng `2026-12-27T12:00`; trống khi chưa đặt. */
  countdown1_at: string
  countdown2_show: boolean
  countdown2_title: string
  countdown2_at: string
}
