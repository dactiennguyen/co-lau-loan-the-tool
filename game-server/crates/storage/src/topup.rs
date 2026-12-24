//! Mốc nạp trong `Store` (docs/rules/topup.md): mốc đã nhận của từng nhân vật nằm trong `Welfare::topup` (`update_player`
//! ghi), tổng tiền nạp đọc từ bảng giao dịch (`DonateStore::donation_sum`); ở đây chỉ hỏi cả server ai còn quà của một đợt.

use crate::{BoxFuture, SpendNeed, StoreError};

pub trait TopupStore: Send + Sync {
    /// Các nhân vật có tổng tiền nạp (giao dịch tiền vào đã gửi quà) trong `[from, to)` đạt ít nhất một mốc trong `needs` mà
    /// chưa nhận ở đợt `event`: `(mã nhân vật, tổng tiền)`, theo mã nhân vật.
    fn topup_owed<'a>(
        &'a self,
        event: u64,
        from: u64,
        to: u64,
        needs: &'a [SpendNeed],
    ) -> BoxFuture<'a, Result<Vec<(i64, u64)>, StoreError>>;
}
