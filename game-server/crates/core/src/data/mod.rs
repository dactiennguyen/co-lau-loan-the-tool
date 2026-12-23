//! Dữ liệu thế giới (`data/world.toml`), đọc và kiểm hết lúc khởi động. Định dạng: docs/rules/world-data.md

mod catalog;
mod character;
mod check;
mod files;
mod items;
mod mobs;
mod npcs;
mod quests;
mod skills;

pub use catalog::*;
pub use character::*;
pub use check::*;
pub use items::*;
pub use mobs::*;
pub use npcs::*;
pub use quests::*;
pub use skills::*;

#[cfg(test)]
mod tests;
