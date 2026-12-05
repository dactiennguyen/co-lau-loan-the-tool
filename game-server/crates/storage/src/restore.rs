//! Hoàn đồ từ lịch sử (migration 0046, docs/rules/admin.md#hoàn-đồ): mỗi dòng lịch sử hoàn được một lần, thư hoàn gửi
//! trong cùng transaction với dòng `restores`. Món, tiền gửi: `core::admin::restore`.

use game_core::admin::restore::RestoreSource;
use game_core::mail::{Mail, NewMail};

use crate::{BoxFuture, StoreError};

/// Một lần hoàn.
#[derive(Debug, Clone, PartialEq)]
pub struct RestoreRecord {
    pub source: RestoreSource,
    pub row_id: u64,
    pub character_id: i64,
    pub at: u64,
    pub actor: String,
    pub reason: String,
    /// Mã thư đã gửi (điền khi ghi).
    pub mail_id: Option<u64>,
    /// `{items, xu, xuKhoa, luong, refundCost}` đã gửi.
    pub sent: serde_json::Value,
}

pub trait RestoreStore: Send + Sync {
    /// Một transaction: giữ dòng (`source`, `row_id`) rồi gửi `mail` cho `rec.character_id`. Dòng đã hoàn (hay khoá thư
    /// đã dùng) thì `None`, không gửi gì.
    fn restore_send(
        &self,
        rec: RestoreRecord,
        mail: NewMail,
    ) -> BoxFuture<'_, Result<Option<(RestoreRecord, Mail)>, StoreError>>;
    /// Các lần hoàn của những dòng `ids` (để hiện "đã hoàn" trên bảng lịch sử).
    fn restores_of<'a>(
        &'a self,
        source: RestoreSource,
        ids: &'a [u64],
    ) -> BoxFuture<'a, Result<Vec<RestoreRecord>, StoreError>>;
}
