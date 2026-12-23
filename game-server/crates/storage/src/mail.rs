//! Hòm thư trong `Store` (`docs/rules/mail.md`).

use game_core::data::Catalog;
use game_core::mail::send::{Draft, PostDone, Sent};
use game_core::mail::{Claim, Delete, Mail, NewMail, Pick};

use crate::{BoxFuture, StoreError};

pub trait MailStore: Send + Sync {
    /// `None` khi đã có thư cùng `key` (không gửi lại).
    fn send_mail(
        &self,
        to: i64,
        mail: NewMail,
        now: u64,
    ) -> BoxFuture<'_, Result<Option<Mail>, StoreError>>;
    fn mails(
        &self,
        character_id: i64,
        limit: usize,
    ) -> BoxFuture<'_, Result<Vec<Mail>, StoreError>>;
    fn open_mail(
        &self,
        character_id: i64,
        mail_id: u64,
    ) -> BoxFuture<'_, Result<Option<Mail>, StoreError>>;
    /// Thư của nhân vật có khoá chống trùng `key` (`NewMail::key`); `None` khi không có hay đã xoá. Server đọc lại thư
    /// vừa gửi cùng transaction nhân vật (`Player::outbox`) để có mã thư cho MailNew.
    fn mail_by_key<'a>(
        &'a self,
        character_id: i64,
        key: &'a str,
    ) -> BoxFuture<'a, Result<Option<Mail>, StoreError>>;
    fn has_unread(&self, character_id: i64) -> BoxFuture<'_, Result<bool, StoreError>>;
    /// Nhận quà (`claim`) trong một transaction với khoá dòng nhân vật và các dòng thư; thư nhận được thành đã đọc;
    /// thư người chơi gửi thì Thư đã gửi của người gửi thành "đã nhận" trong cùng transaction.
    fn claim_mail<'a>(
        &'a self,
        cat: &'a Catalog,
        character_id: i64,
        pick: Pick,
        now: u64,
    ) -> BoxFuture<'a, Result<Claim, StoreError>>;
    /// Thư còn quà nhận được (`Mail::claimable`) thì không xoá (`Delete::HasGift`).
    fn delete_mail(
        &self,
        character_id: i64,
        mail_id: u64,
        now: u64,
    ) -> BoxFuture<'_, Result<Delete, StoreError>>;
    /// Xóa hết: chỉ các thư không còn gì để nhận (`Mail::spent`). Trả số thư đã xoá.
    fn delete_spent_mails(
        &self,
        character_id: i64,
        now: u64,
    ) -> BoxFuture<'_, Result<u32, StoreError>>;
    /// Gửi thư người chơi (`mail::send`) trong một transaction: tìm người nhận theo tên (không phân biệt hoa
    /// thường), khoá dòng người gửi, lấy món và phí (`send::take`), thêm thư cho người nhận, ghi Thư đã gửi.
    fn send_player_mail<'a>(
        &'a self,
        cat: &'a Catalog,
        from: i64,
        draft: Draft,
        now: u64,
    ) -> BoxFuture<'a, Result<PostDone, StoreError>>;
    /// Thư đã gửi của `from`, mới trước, tối đa `limit` thư.
    fn sent_mails(&self, from: i64, limit: usize) -> BoxFuture<'_, Result<Vec<Sent>, StoreError>>;
}
