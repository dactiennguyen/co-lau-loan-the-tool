//! Trang web của game (docs/rules/site.md) [project đặt]: bật tắt đăng nhập, đăng ký và mục tải game, link tải từng nền
//! tảng, link Zalo, Facebook, Telegram, hộp thông báo hiện khi vào trang chủ, mốc đếm ngược ở đầu trang chủ. Trang quản trị
//! sửa bằng khoá `site`; API công khai trả cho trang web ở `GET /api/v1/site` (`crates/public/src/site.rs`).

mod config;

pub use config::*;

#[cfg(test)]
mod tests;
