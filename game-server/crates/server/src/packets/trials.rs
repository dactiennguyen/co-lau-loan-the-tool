//! Gói Thập Nhị Ải (docs/remake/thap-nhi-ai-plan.md) [project đặt 30/12]: Trials (c2s 370), TrialInfo, TrialCharge (s2c 370, 371).

use game_core::trials::{Card, Held, Run, Trial, TrialRules};

use crate::prelude::*;

fn held(w: Writer, list: &[Held]) -> Writer {
    list.iter()
        .fold(w.u8(list.len() as u8), |w, h| w.u8(h.card.id()).u8(h.level))
}

fn u16_of(v: u32) -> u16 {
    v.min(u16::MAX as u32) as u16
}

fn u8_of(v: u32) -> u8 {
    v.min(u8::MAX as u32) as u8
}

/// Bố cục: `game_protocol::s2c::TRIAL_INFO`.
pub(crate) fn info_body(r: &TrialRules, run: Option<&Run>, open: bool) -> Vec<u8> {
    let fresh = Run::new(1);
    let u = run.unwrap_or(&fresh);
    let mut w = Writer::new()
        .u8(open as u8)
        .u8(run.map_or(0, |u| u.phase as u8))
        .u16(u16_of(u.hp))
        .u8(u.cleared as u8)
        .u8(u.risky as u8);
    w = held(held(w, &u.hand), &u.offer)
        .u8(r.hand_max)
        .u8(u8_of(r.camp_heal))
        .u8(u8_of(r.risk_percent))
        .u8(r.charge_turns)
        .u8(r.guard_need)
        .u8(r.counter_need)
        .u8(u8_of(r.open_percent));
    w = r
        .camps
        .iter()
        .fold(w.u8(r.camps.len() as u8), |w, &c| w.u8(c));
    w = r.gates.iter().fold(w.u8(r.gates.len() as u8), |w, g| {
        let b = &g.blow;
        let (left, guard, counter) = b
            .swap
            .map_or((0, b.guard, b.counter), |s| (s.left, s.guard, s.counter));
        w.str(&g.name)
            .u32(g.sprite)
            .u8(g.element)
            .str(&b.name)
            .u8(u8_of(b.percent))
            .u8(b.guard.index() as u8)
            .u8(b.counter.index() as u8)
            .u8(left)
            .u8(guard.index() as u8)
            .u8(counter.index() as u8)
    });
    Card::all()
        .fold(w.u8(Card::all().count() as u8), |w, c| {
            let extra = match c {
                Card::LastStand => r.cards.last_stand_below,
                _ => 0,
            };
            w.u8(c.id())
                .u16(u16_of(r.cards.value(c, 1)))
                .u16(u16_of(r.cards.value(c, 2)))
                .u16(u16_of(extra))
        })
        .into_bytes()
}

/// Bố cục: `game_protocol::s2c::TRIAL_CHARGE`. Lấy luôn chuyện vừa xảy ra, để mỗi chuyện chỉ báo một lần.
pub(crate) fn charge_body(t: &mut Trial) -> Vec<u8> {
    let event = t.take_event();
    let flags = t.charge.is_some() as u8 | (t.stunned as u8) << 1 | (t.open as u8) << 2;
    let c = t.charge.unwrap_or(game_core::trials::Charge {
        left: 0,
        guard: t.blow.guard,
        counter: t.blow.counter,
        guard_have: 0,
        counter_have: 0,
    });
    let w = Writer::new()
        .u8(flags)
        .u8(event as u8)
        .str(&t.blow.name)
        .u8(u8_of(t.blow.percent))
        .u8(c.left)
        .u8(t.charge_turns)
        .u8(t.rest)
        .u8(c.guard.index() as u8)
        .u8(u8_of(c.guard_have))
        .u8(u8_of(t.guard_need))
        .u8(c.counter.index() as u8)
        .u16(u16_of(c.counter_have))
        .u16(u16_of(t.counter_need));
    held(w, &t.hand).into_bytes()
}

pub mod client {
    use super::*;

    /// `(thẻ, bậc)`.
    pub type CardRow = (u8, u8);

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct GateRow {
        pub name: String,
        pub sprite: u32,
        pub element: u8,
        pub blow: String,
        pub percent: u8,
        pub guard: u8,
        pub counter: u8,
        /// `(còn mấy lượt thì đổi, viên Đỡ, viên Phản)`.
        pub swap: (u8, u8, u8),
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct Info {
        pub open: bool,
        pub state: u8,
        pub hp: u16,
        pub cleared: u8,
        pub risky: bool,
        pub hand: Vec<CardRow>,
        pub offer: Vec<CardRow>,
        pub hand_max: u8,
        /// % Nghỉ quân, % Liều, lượt tụ chiêu, viên Đỡ, viên Phản, % gấp thêm.
        pub numbers: [u8; 6],
        pub camps: Vec<u8>,
        pub gates: Vec<GateRow>,
        /// `(thẻ, bậc 1, bậc 2, số phụ)`.
        pub cards: Vec<(u8, u16, u16, u16)>,
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct ChargeInfo {
        pub flags: u8,
        pub event: u8,
        pub name: String,
        pub percent: u8,
        pub left: u8,
        pub total: u8,
        pub rest: u8,
        /// `(loại viên, đã ăn, cần)`; Phản tính theo phần trăm viên.
        pub guard: (u8, u8, u8),
        pub counter: (u8, u16, u16),
        pub hand: Vec<CardRow>,
    }

    fn cards(rd: &mut Reader) -> Option<Vec<CardRow>> {
        rd.list_u8(|rd| Some((rd.u8()?, rd.u8()?)))
    }

    pub fn op(what: u8, a: u8, b: u8) -> Vec<u8> {
        vec![what, a, b]
    }

    pub fn info(payload: &[u8]) -> Option<Info> {
        let mut rd = Reader::new(payload);
        let v = Info {
            open: rd.flag()?,
            state: rd.u8()?,
            hp: rd.u16()?,
            cleared: rd.u8()?,
            risky: rd.flag()?,
            hand: cards(&mut rd)?,
            offer: cards(&mut rd)?,
            hand_max: rd.u8()?,
            numbers: [rd.u8()?, rd.u8()?, rd.u8()?, rd.u8()?, rd.u8()?, rd.u8()?],
            camps: rd.list_u8(|rd| rd.u8())?,
            gates: rd.list_u8(|rd| {
                Some(GateRow {
                    name: rd.str()?,
                    sprite: rd.u32()?,
                    element: rd.u8()?,
                    blow: rd.str()?,
                    percent: rd.u8()?,
                    guard: rd.u8()?,
                    counter: rd.u8()?,
                    swap: (rd.u8()?, rd.u8()?, rd.u8()?),
                })
            })?,
            cards: rd.list_u8(|rd| Some((rd.u8()?, rd.u16()?, rd.u16()?, rd.u16()?)))?,
        };
        rd.done().then_some(v)
    }

    pub fn charge(payload: &[u8]) -> Option<ChargeInfo> {
        let mut rd = Reader::new(payload);
        let v = ChargeInfo {
            flags: rd.u8()?,
            event: rd.u8()?,
            name: rd.str()?,
            percent: rd.u8()?,
            left: rd.u8()?,
            total: rd.u8()?,
            rest: rd.u8()?,
            guard: (rd.u8()?, rd.u8()?, rd.u8()?),
            counter: (rd.u8()?, rd.u16()?, rd.u16()?),
            hand: cards(&mut rd)?,
        };
        rd.done().then_some(v)
    }
}
