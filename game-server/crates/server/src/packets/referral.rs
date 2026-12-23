//! Gói Mã giới thiệu (docs/rules/referral.md#gói) [project đặt]: Referral (c2s 300), ReferralState (s2c 300), ReferralInfo
//! (s2c 301).

use game_core::referral::ReferralRules;

use crate::prelude::*;
use crate::referral::View;

/// ReferralState: `u8 bật`.
pub(crate) fn state_body(rules: &ReferralRules) -> Vec<u8> {
    Writer::new().u8(rules.enabled as u8).into_bytes()
}

/// ReferralInfo; đang tắt thì chỉ `u8 0`.
pub(crate) fn info_body(v: &View) -> Vec<u8> {
    if !v.rules.enabled {
        return Writer::new().u8(0).into_bytes();
    }
    let refused = match &v.entry {
        Ok(()) => String::new(),
        Err(e) => crate::text::tr(e),
    };
    let w = Writer::new()
        .u8(1)
        .u16(v.rules.percent as u16)
        .u16(v.rules.invitee_percent as u16)
        .u32(v.rules.days)
        .u32(v.days_left)
        .str(&v.code)
        .str(v.inviter.as_deref().unwrap_or_default())
        .str(&refused)
        .u32(v.invited.total.min(u32::MAX as u64) as u32)
        .u64(v.invited.kim)
        .u8(v.invited.rows.len() as u8);
    v.invited
        .rows
        .iter()
        .fold(w, |w, p| w.str(&p.name).u16(p.level).u64(p.kim))
        .into_bytes()
}

pub mod client {
    use super::*;

    pub fn ask() -> Vec<u8> {
        Writer::new().u8(0).into_bytes()
    }

    pub fn enter(code: &str) -> Vec<u8> {
        Writer::new().u8(1).str(code).into_bytes()
    }

    /// ReferralState đã đọc: đang bật.
    pub fn state(payload: &[u8]) -> Option<bool> {
        let mut rd = Reader::new(payload);
        let on = rd.flag()?;
        rd.done().then_some(on)
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct Info {
        pub percent: u16,
        pub invitee_percent: u16,
        pub days: u32,
        pub days_left: u32,
        pub code: String,
        pub inviter: String,
        pub refused: String,
        pub invited: u32,
        pub kim: u64,
        pub rows: Vec<(String, u16, u64)>,
    }

    /// ReferralInfo đã đọc: `Some(None)` khi đang tắt.
    pub fn info(payload: &[u8]) -> Option<Option<Info>> {
        let mut rd = Reader::new(payload);
        let info = if rd.flag()? {
            Some(Info {
                percent: rd.u16()?,
                invitee_percent: rd.u16()?,
                days: rd.u32()?,
                days_left: rd.u32()?,
                code: rd.str()?,
                inviter: rd.str()?,
                refused: rd.str()?,
                invited: rd.u32()?,
                kim: rd.u64()?,
                rows: rd.list_u8(|rd| Some((rd.str()?, rd.u16()?, rd.u64()?)))?,
            })
        } else {
            None
        };
        rd.done().then_some(info)
    }
}
