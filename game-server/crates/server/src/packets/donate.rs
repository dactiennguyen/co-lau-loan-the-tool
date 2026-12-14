//! Gói Donate trong game (docs/rules/donate.md#nút-donate-trong-game) [project đặt]: DonateButton (s2c 261), DonateInfo
//! (c2s 261, s2c 262). Không gói nào nói Ken hay khuyến mại.

use game_core::donate::{memo, DonateRules, AMOUNT_MAX};

use crate::prelude::*;

/// DonateButton: `u8 nền tảng đang hiện nút` (`DonateRules::button_mask`).
pub(crate) fn button_body(rules: &DonateRules) -> Vec<u8> {
    Writer::new().u8(rules.button_mask()).into_bytes()
}

/// DonateInfo của tài khoản `username`: ngân hàng, nội dung chuyển khoản, các mức tiền; donate đang đóng thì chỉ `u8 0`.
pub(crate) fn info_body(rules: &DonateRules, username: &str) -> Vec<u8> {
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
    rules.presets.iter().fold(w, |w, &p| w.u64(p)).into_bytes()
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
            })
        } else {
            None
        };
        rd.done().then_some(info)
    }
}
