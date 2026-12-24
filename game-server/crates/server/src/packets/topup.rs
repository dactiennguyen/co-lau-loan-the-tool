//! Gói Mốc nạp (README.md, bảng giao thức; docs/rules/topup.md#gói): cùng khuôn với gói Mốc tiêu Kim, số là tiền đồng.

use game_core::data::Catalog;
use game_core::model::Topup;
use game_core::topup::{self, TopupRules, TopupText};

pub(crate) use super::spend::off_body;

/// TopupInfo của một nhân vật lúc `now`, khi tài khoản đã nạp `total` đồng trong đợt: như SpendInfo (`super::spend::info_body`),
/// `u64` tổng là số tiền đã nạp, `u32` của mốc là số tiền cần.
pub(crate) fn info_body(
    cat: &Catalog,
    rules: &TopupRules,
    t: &Topup,
    total: u64,
    now: u64,
) -> Vec<u8> {
    super::spend::view_body(
        cat,
        topup::view(rules, t, total, now).as_ref(),
        &crate::text::tr(&TopupText::Note),
    )
}

pub mod client {
    use crate::packets::spend::client::{spend_claim, spend_info, SpendInfo};

    /// TopupClaim: mã mốc, 0 là mọi mốc nhận được.
    pub fn topup_claim(id: u32) -> Vec<u8> {
        spend_claim(id)
    }

    /// TopupInfo cùng khuôn với SpendInfo.
    pub fn topup_info(payload: &[u8]) -> Option<SpendInfo> {
        spend_info(payload)
    }
}
