//! `Store`, `MemoryStore` (test), `PgStore`; bảng, transaction, thứ tự khoá: `docs/rules/storage.md`.

mod admin;
mod config;
mod friends;
mod mail;
mod market;
pub mod memory;
pub mod postgres;
mod ranking;
mod store;

pub use admin::{
    like_prefix, removed_mail, AdminStore, AuditEntry, AuditPage, ListingPage, QuestStep, Removed,
    SearchPage, SearchRow, AUDIT_MAX, LIST_MAX,
};
pub use config::{ConfigPage, ConfigStore, ConfigVersion, CONFIG_HISTORY_MAX};
pub use friends::FriendStore;
pub use game_core::model::name_key;
pub use mail::MailStore;
pub use market::MarketStore;
pub use memory::MemoryStore;
pub use postgres::PgStore;
pub use ranking::RankingStore;
pub use store::{BoxFuture, Store, StoreError, Update};
