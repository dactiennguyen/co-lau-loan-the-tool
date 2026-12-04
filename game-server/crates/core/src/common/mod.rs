//! Kiểu và hàm dùng chung cho mọi nghiệp vụ: thời gian, mã hệ, phẩm chất, vị trí món.
//! Hàm chỉ vào đây khi từ ba nghiệp vụ trở lên dùng (docs/rules/code.md#hàm-dùng-chung).

pub mod kinds;
pub mod time;

pub use kinds::{Element, ItemPlace, Quality};
