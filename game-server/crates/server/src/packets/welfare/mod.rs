//! Gói Phúc lợi (README.md, bảng giao thức; docs/rules/welfare.md).

use game_core::welfare::{Done, Gift, View};

use crate::prelude::*;

fn gift(cat: &Catalog, w: Writer, g: &Gift) -> Writer {
    g.items.iter().fold(
        w.u64(g.xu_khoa).u8(g.items.len() as u8),
        |w, &game_core::items::RewardItem { item: id, qty, .. }| {
            w.u32(id).str(&cat.item_name(id)).u16(qty)
        },
    )
}

pub(crate) fn info_body(cat: &Catalog, v: &View) -> Vec<u8> {
    let w = Writer::new()
        .str(&v.month)
        .u8(v.checked_today as u8)
        .u8(v.day)
        .u8(v.month_days)
        .u32(v.days)
        .u64(v.reset_at)
        .u8(v.gifts.len() as u8);
    let w = v.gifts.iter().fold(w, |w, g| gift(cat, w, g));
    v.parts
        .iter()
        .fold(w.u8(v.parts.len() as u8), |w, p| {
            let w = w
                .u8(p.part)
                .str(&crate::text::tr(&p.name))
                .str(&p.period)
                .u32(p.progress)
                .u8(p.rows.len() as u8);
            p.rows.iter().fold(w, |w, r| {
                gift(cat, w.u32(r.id).u32(r.need).u8(r.status), &r.gift)
            })
        })
        .into_bytes()
}

pub(crate) fn result_body(d: &Done) -> Vec<u8> {
    d.claimed
        .iter()
        .fold(
            Writer::new()
                .u8(d.what)
                .u8(d.ok as u8)
                .str(&crate::text::tr(&d.text))
                .u8(d.pick)
                .u8(d.claimed.len() as u8),
            |w, &id| w.u32(id),
        )
        .into_bytes()
}

pub(crate) fn dots_body(mask: u8) -> Vec<u8> {
    vec![mask]
}

pub mod client {
    use super::*;

    /// `part`: 1 mốc tháng, 2 thăng cấp, 3 online; `id` 0: mọi mốc nhận được.
    pub fn claim(part: u8, id: u32) -> Vec<u8> {
        Writer::new().u8(part).u32(id).into_bytes()
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct GiftInfo {
        pub xu_khoa: u64,
        /// `(mã, tên, số lượng)`.
        pub items: Vec<(u32, String, u16)>,
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct RowInfo {
        pub id: u32,
        pub need: u32,
        pub status: u8,
        pub gift: GiftInfo,
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct PartInfo {
        pub part: u8,
        pub name: String,
        pub period: String,
        pub progress: u32,
        pub rows: Vec<RowInfo>,
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct Info {
        pub month: String,
        pub checked_today: bool,
        pub day: u8,
        pub month_days: u8,
        pub days: u32,
        pub reset_at: u64,
        pub gifts: Vec<GiftInfo>,
        pub parts: Vec<PartInfo>,
    }

    impl Info {
        pub fn part(&self, part: u8) -> Option<&PartInfo> {
            self.parts.iter().find(|p| p.part == part)
        }

        pub fn statuses(&self, part: u8) -> Vec<u8> {
            self.part(part)
                .map(|p| p.rows.iter().map(|r| r.status).collect())
                .unwrap_or_default()
        }
    }

    fn read_gift(rd: &mut Reader) -> Option<GiftInfo> {
        let xu_khoa = rd.u64()?;
        let mut items = Vec::new();
        for _ in 0..rd.u8()? {
            items.push((rd.u32()?, rd.str()?, rd.u16()?));
        }
        Some(GiftInfo { xu_khoa, items })
    }

    pub fn read_info(payload: &[u8]) -> Option<Info> {
        let mut rd = Reader::new(payload);
        let (month, checked, day, month_days, days, reset_at) = (
            rd.str()?,
            rd.u8()?,
            rd.u8()?,
            rd.u8()?,
            rd.u32()?,
            rd.u64()?,
        );
        let mut gifts = Vec::new();
        for _ in 0..rd.u8()? {
            gifts.push(read_gift(&mut rd)?);
        }
        let mut parts = Vec::new();
        for _ in 0..rd.u8()? {
            let (part, name, period, progress) = (rd.u8()?, rd.str()?, rd.str()?, rd.u32()?);
            let mut rows = Vec::new();
            for _ in 0..rd.u8()? {
                rows.push(RowInfo {
                    id: rd.u32()?,
                    need: rd.u32()?,
                    status: rd.u8()?,
                    gift: read_gift(&mut rd)?,
                });
            }
            parts.push(PartInfo {
                part,
                name,
                period,
                progress,
                rows,
            });
        }
        rd.done().then_some(Info {
            month,
            checked_today: checked == 1,
            day,
            month_days,
            days,
            reset_at,
            gifts,
            parts,
        })
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct ResultInfo {
        pub what: u8,
        pub ok: bool,
        pub text: String,
        pub pick: u8,
        pub claimed: Vec<u32>,
    }

    pub fn read_result(payload: &[u8]) -> Option<ResultInfo> {
        let mut rd = Reader::new(payload);
        let (what, ok, text, pick) = (rd.u8()?, rd.u8()?, rd.str()?, rd.u8()?);
        let mut claimed = Vec::new();
        for _ in 0..rd.u8()? {
            claimed.push(rd.u32()?);
        }
        rd.done().then_some(ResultInfo {
            what,
            ok: ok == 1,
            text,
            pick,
            claimed,
        })
    }

    pub fn read_dots(payload: &[u8]) -> Option<u8> {
        let mut rd = Reader::new(payload);
        let m = rd.u8()?;
        rd.done().then_some(m)
    }
}

#[cfg(test)]
mod tests;
