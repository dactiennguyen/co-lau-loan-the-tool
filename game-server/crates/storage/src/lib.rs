//! `Store`, `MemoryStore` (test), `PgStore`; bảng, transaction, thứ tự khoá: `docs/rules/storage.md`.

mod mail;
mod market;
pub mod memory;
pub mod postgres;
mod ranking;
mod store;

pub use game_core::model::name_key;
pub use mail::MailStore;
pub use market::MarketStore;
pub use memory::MemoryStore;
pub use postgres::PgStore;
pub use ranking::RankingStore;
pub use store::{BoxFuture, Store, StoreError, Update};
