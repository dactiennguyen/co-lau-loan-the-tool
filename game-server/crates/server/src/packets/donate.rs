//! Gói Nạp Kim trong game (docs/rules/donate.md#nút-nạp-kim-trong-game) [project đặt]: DonateButton (s2c 261), DonateInfo
//! (c2s 261, s2c 262). DonateInfo có đuôi tỉ lệ Kim để cửa sổ ghi số Kim của từng mức tiền.

use game_core::donate::{memo, DonateRules, Promo, AMOUNT_MAX};

use crate::prelude::*;

/// DonateButton: `u8 nền tảng đang hiện nút` (`DonateRules::button_mask`).
pub(crate) fn button_body(rules: &DonateRules) -> Vec<u8> {
    Writer::new().u8(rules.button_mask()).into_bytes()
}

/// DonateInfo của tài khoản `username`: ngân hàng, nội dung chuyển khoản, các mức tiền, rồi đuôi Kim: `u32 Kim mỗi 1.000
/// đồng, u8 n × {u64 từ số tiền, u16 %}` (bậc thưởng), `u16 %, str tên` của đợt khuyến mại tài khoản đang được (`promo`,
/// 0 và rỗng khi không có). Đang đóng thì chỉ `u8 0`.
pub(crate) fn info_body(rules: &DonateRules, username: &str, promo: Option<&Promo>) -> Vec<u8> {
    if !rules.open() {
        return Writer::new().u8(0).into_bytes();
    }
    let b = &rules.bank;
    let w = Writer::new()
        .u8(1)
        .str(&b.name)
        .str(&b.bin)
        .str(&b.account_number)
        .str(&b.account_name)
        .str(&memo::fill(&rules.memo_template, username))
        .u64(rules.min_amount)
        .u64(rules.step_amount)
        .u64(AMOUNT_MAX)
        .u8(rules.presets.len() as u8);
    let w = rules.presets.iter().fold(w, |w, &p| w.u64(p));
    let w = w
        .u32(rules.kim_per_thousand.min(u32::MAX as u64) as u32)
        .u8(rules.bonus.len() as u8);
    let w = rules.bonus.iter().fold(w, |w, t| {
        w.u64(t.min_amount)
            .u16(t.percent.min(u16::MAX as u32) as u16)
    });
    let (percent, name) = promo.map_or((0, ""), |p| {
        (p.percent.min(u16::MAX as u32) as u16, p.name.as_str())
    });
    w.u16(percent).str(name).into_bytes()
}

pub mod client {
    use super::*;

    /// DonateButton đã đọc: các nền tảng hiện nút.
    pub fn button(payload: &[u8]) -> Option<u8> {
        let mut rd = Reader::new(payload);
        let mask = rd.u8()?;
        rd.done().then_some(mask)
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct Info {
        pub bank: String,
        pub bin: String,
        pub account_number: String,
        pub account_name: String,
        pub memo: String,
        pub min: u64,
        pub step: u64,
        pub max: u64,
        pub presets: Vec<u64>,
        pub kim_per_thousand: u32,
        /// Bậc thưởng: (từ số tiền, %).
        pub bonus: Vec<(u64, u16)>,
        /// Đợt khuyến mại tài khoản đang được: (%, tên); % 0 là không có.
        pub promo: (u16, String),
    }

    /// DonateInfo đã đọc: `Some(None)` khi donate đang đóng.
    pub fn info(payload: &[u8]) -> Option<Option<Info>> {
        let mut rd = Reader::new(payload);
        let info = if rd.flag()? {
            Some(Info {
                bank: rd.str()?,
                bin: rd.str()?,
                account_number: rd.str()?,
                account_name: rd.str()?,
                memo: rd.str()?,
                min: rd.u64()?,
                step: rd.u64()?,
                max: rd.u64()?,
                presets: rd.list_u8(|rd| rd.u64())?,
                kim_per_thousand: rd.u32()?,
                bonus: rd.list_u8(|rd| Some((rd.u64()?, rd.u16()?)))?,
                promo: (rd.u16()?, rd.str()?),
            })
        } else {
            None
        };
        rd.done().then_some(info)
    }
}
