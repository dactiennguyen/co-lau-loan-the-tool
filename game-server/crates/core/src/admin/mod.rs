//! Lời của API quản trị: docs/rules/admin.md. Luật quản trị nằm ở `crates/admin`; core giữ enum lời để crate `i18n` kiểm
//! khoá như mọi nghiệp vụ khác, và luật thuần của hoàn đồ (`restore`).

mod messages;
pub mod perms;
pub mod restore;
pub use messages::{AdminError, AdminText};
