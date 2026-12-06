//! Kiểu và hàm dùng chung cho mọi nghiệp vụ: thời gian, ngày, mã hệ, phẩm chất, vị trí món.
//! Hàm chỉ vào đây khi từ ba nghiệp vụ trở lên dùng (docs/rules/code.md#hàm-dùng-chung).

pub mod date;
pub mod kinds;
pub mod text;
pub mod time;

pub use date::{days_in_month, Date};
pub use kinds::{Element, Gender, ItemPlace, Quality};
