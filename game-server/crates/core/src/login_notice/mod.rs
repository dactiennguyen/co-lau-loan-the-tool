//! Thông báo lúc vào game (docs/rules/login-notice.md) [project đặt 26/12]: hộp thông báo game hiện ở màn Đăng nhập, một
//! lần mỗi lần mở app (nội dung đổi thì hiện lại). Trang quản trị sửa bằng khoá `login_notice`; server gửi gói LoginNotice
//! (s2c 350) ngay sau Welcome: `game_server::handlers::auth`.

mod config;

pub use config::*;

#[cfg(test)]
mod tests;
