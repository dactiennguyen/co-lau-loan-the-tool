//! Mã quà tặng trong `Store` (`docs/rules/giftcode.md`): nhận quà một bước (tổng lượt, mã của lô đã dùng chưa, khoá
//! thư theo nhân vật) và lô mã dùng một lần (migration 0028).

use game_core::giftcode::GiftCode;
use game_core::mail::{Mail, NewMail};

use crate::{BoxFuture, StoreError};

/// Một lần nhập mã đã qua luật thuần (`giftcode::redeem`); phần cần database kiểm cùng lúc với gửi thư.
#[derive(Debug, Clone)]
pub struct GiftClaim {
    pub to: i64,
    /// Thư quà; `key` bắt buộc (`gift:<MÃ>`, `giftcode::batch_key`): mỗi nhân vật một lần, và là thứ đếm tổng lượt.
    pub mail: NewMail,
    /// Tổng số nhân vật đã có khoá thư này tối đa; 0 là không giới hạn.
    pub max_uses: u32,
    /// Mã của lô cần đánh dấu đã dùng (mỗi mã một lần cả server).
    pub batch_code: Option<String>,
}

#[derive(Debug, Clone, PartialEq)]
pub enum Claimed {
    Sent(Mail),
    /// Nhân vật đã có khoá thư này.
    Used,
    /// Đủ `max_uses` rồi.
    SoldOut,
    /// Mã của lô đã có người dùng.
    Taken,
}

/// Một lô mã. `template.code` là tiền tố; `total`, `used` chỉ có khi đọc.
#[derive(Debug, Clone, PartialEq)]
pub struct GiftBatch {
    pub id: i64,
    pub name: String,
    pub template: GiftCode,
    /// Mỗi nhân vật chỉ một mã của lô (khoá thư `gift-batch:<lô>`), không thì mỗi mã một khoá.
    pub per_character: bool,
    pub disabled: bool,
    pub created_by: String,
    pub created_at: u64,
    pub total: u64,
    pub used: u64,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct BatchCode {
    pub code: String,
    pub used_by: Option<i64>,
    /// Tên hiện tại của người đã dùng (nhân vật còn).
    pub used_name: Option<String>,
    pub used_at: Option<u64>,
}

pub trait GiftStore: Send + Sync {
    /// Một bước, khoá theo khoá thư: nhân vật đã có khoá thì `Used`; đủ tổng lượt thì `SoldOut`; mã của lô đã dùng thì
    /// `Taken`; không thì gửi thư và đánh dấu mã của lô. Lỗi thì không đổi gì.
    fn claim_gift(&self, claim: GiftClaim, now: u64) -> BoxFuture<'_, Result<Claimed, StoreError>>;
    /// Thêm lô (bỏ qua `id`, `total`, `used`); trả lô đã có mã.
    fn gift_batch_insert(&self, batch: GiftBatch) -> BoxFuture<'_, Result<GiftBatch, StoreError>>;
    /// Thêm mã vào lô; mã đã có (ở bất kỳ lô nào) thì bỏ qua. Trả các mã đã thêm.
    fn gift_batch_add_codes(
        &self,
        batch: i64,
        codes: Vec<String>,
    ) -> BoxFuture<'_, Result<Vec<String>, StoreError>>;
    /// Mọi lô, mới trước, có `total`, `used`.
    fn gift_batches(&self) -> BoxFuture<'_, Result<Vec<GiftBatch>, StoreError>>;
    fn gift_batch(&self, id: i64) -> BoxFuture<'_, Result<Option<GiftBatch>, StoreError>>;
    /// Lô có mã `code` (đã chuẩn hoá) và dòng của mã đó.
    fn gift_batch_of_code<'a>(
        &'a self,
        code: &'a str,
    ) -> BoxFuture<'a, Result<Option<(GiftBatch, BatchCode)>, StoreError>>;
    /// Mã của lô theo thứ tự mã; `used` lọc đã dùng hay chưa; bỏ `offset`, tối đa `limit`. Trả cả tổng.
    fn gift_batch_codes(
        &self,
        batch: i64,
        used: Option<bool>,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'_, Result<(Vec<BatchCode>, u64), StoreError>>;
    /// `None` khi không có lô.
    fn gift_batch_set_disabled(
        &self,
        id: i64,
        disabled: bool,
    ) -> BoxFuture<'_, Result<Option<GiftBatch>, StoreError>>;
}
