//! App nguy hiểm trong máy (docs/rules/package-guard.md) [project đặt 27/12]: trang quản trị đặt các nhóm gói (Android: tên
//! gói, iOS: tên đường dẫn `scheme://`) riêng cho từng nền tảng, mỗi nhóm một lời nhắn và một lựa chọn cho vào game hay
//! không. Server gửi danh sách của nền tảng máy (gói PackageCheck, s2c 360) ngay sau Welcome, trước LoginNotice; client tự
//! so với máy và chỉ gửi lên tên gói khớp (PackageReport, c2s 360). Có nhóm không cho vào thì server từ chối đăng nhập và
//! vào game. Mỗi máy có gói khớp được ghi một dòng (`package_hits`) cho trang quản trị xem.

mod config;
mod messages;

pub use config::*;
pub use messages::PackageNotice;

#[cfg(test)]
mod tests;
