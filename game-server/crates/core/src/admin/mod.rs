//! Lời của API quản trị: docs/rules/admin.md. Luật quản trị nằm ở `crates/admin`; core chỉ giữ enum lời để crate `i18n` kiểm
//! khoá như mọi nghiệp vụ khác.

mod messages;
pub use messages::{AdminError, AdminText};
