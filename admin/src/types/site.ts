/** Cài đặt trang web (khoá `site`, `[site]` của world.toml, `core::site::SiteRules`). */
export interface SiteRules {
  /** Tắt: trang web ẩn Đăng nhập, API từ chối đăng nhập mới. */
  login: boolean
  /** Tắt: trang web ẩn Đăng ký, API từ chối đăng ký (đăng ký trong game không đổi). */
  register: boolean
  /** Tắt: trang web ẩn mọi nút tải game và mục Tải game. */
  downloads: boolean
  /** Link tải từng nền tảng; trống: trang web dùng link của bản build. */
  android_url: string
  ios_url: string
  pc_url: string
  mac_url: string
  zalo_show: boolean
  zalo_url: string
  facebook_show: boolean
  facebook_url: string
  /** Hộp thông báo (modal) hiện khi vào trang chủ, mỗi lần mở trang một lần. */
  notice_show: boolean
  /** Tiêu đề lớn của hộp. */
  notice_title: string
  /** Lời dưới tiêu đề; trống được. */
  notice_text: string
  /** Link của nút chính; trống: nút chính dẫn vào nhóm Zalo (khi nhóm đang hiện). */
  notice_url: string
}
