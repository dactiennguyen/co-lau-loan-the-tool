//! Tranh Bá Sứ Quân trong `Store` (migration 0086, docs/rules/clan.md#tranh-bá-sứ-quân). Luật: `core::clan::war`; đồng hồ,
//! ghi, gửi thư: `game_server::handlers::clan::war`.

use game_core::clan::war::{WarClan, WarMail, WarPerson, WarResult};

use crate::{BoxFuture, StoreError};

/// Một thư quà đã gửi và lúc gửi (ms Unix).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct WarMailRow {
    pub mail: WarMail,
    pub sent_at: u64,
}

/// Sổ một tuần: mọi người, mọi sứ quân đã ghi.
pub type WarRows = (Vec<WarPerson>, Vec<WarClan>);

pub trait ClanWarStore: Send + Sync {
    /// Sổ của tuần `week`: mọi người, mọi sứ quân đã ghi.
    fn clan_war_load(&self, week: i64) -> BoxFuture<'_, Result<WarRows, StoreError>>;
    /// Ghi (thêm hay thay) các dòng người và sứ quân của tuần `week` trong một transaction.
    fn clan_war_save<'a>(
        &'a self,
        week: i64,
        people: &'a [WarPerson],
        clans: &'a [WarClan],
    ) -> BoxFuture<'a, Result<(), StoreError>>;
    /// Ghi kết quả đã chốt (thêm hay thay, kể cả dấu `mailed`).
    fn clan_war_settle<'a>(
        &'a self,
        result: &'a WarResult,
    ) -> BoxFuture<'a, Result<(), StoreError>>;
    /// Kết quả của tuần `week`; `None`: tuần mới nhất đã chốt. Cột JSON không đọc được là `StoreError` (có tên cột và
    /// tuần), không coi như rỗng.
    fn clan_war_result(
        &self,
        week: Option<i64>,
    ) -> BoxFuture<'_, Result<Option<WarResult>, StoreError>>;
    /// Các tuần đã chốt, mới trước, tối đa `limit`.
    fn clan_war_results(&self, limit: usize) -> BoxFuture<'_, Result<Vec<WarResult>, StoreError>>;
    /// Các tuần đã chốt mà chưa có dấu đã gửi xong thư quà (`mailed`), cũ trước, tối đa `limit`. Chỉ trả số tuần (không
    /// đọc cột JSON) để một tuần hỏng không chặn thư của tuần khác.
    fn clan_war_unmailed_weeks(&self, limit: usize) -> BoxFuture<'_, Result<Vec<i64>, StoreError>>;
    /// Ghi một thư quà đã gửi (đã có thì bỏ qua).
    fn clan_war_mailed<'a>(
        &'a self,
        mail: &'a WarMail,
        at: u64,
    ) -> BoxFuture<'a, Result<(), StoreError>>;
    /// Các tuần có sổ (người hay sứ quân) mà chưa có kết quả đã chốt, cũ trước.
    fn clan_war_open_weeks(&self) -> BoxFuture<'_, Result<Vec<i64>, StoreError>>;
    /// Thư quà đã gửi của tuần `week`, theo bảng, hạng, tên.
    fn clan_war_mails(&self, week: i64) -> BoxFuture<'_, Result<Vec<WarMailRow>, StoreError>>;
    /// Số thư quà đã gửi của từng tuần trong `weeks` (tuần chưa gửi thư nào không có dòng).
    fn clan_war_mail_counts<'a>(
        &'a self,
        weeks: &'a [i64],
    ) -> BoxFuture<'a, Result<Vec<(i64, u32)>, StoreError>>;
}
