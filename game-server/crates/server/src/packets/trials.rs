//! Gói Thập Nhị Ải (docs/rules/trials.md) [project đặt 30/12]: Trials (c2s 370), TrialInfo, TrialCharge (s2c 370, 371).

use game_core::data::Catalog;
use game_core::items::LOCK_SCALE;
use game_core::trials::{BlowDef, Card, Held, Run, Trial, TrialRules, FULL, LEVEL_MAX};
use game_core::welfare::next_reset;

use crate::prelude::*;

/// Tỉ lệ ra của một món quà: phần vạn.
const SHARE: u64 = 10_000;

fn held(w: Writer, list: &[Held]) -> Writer {
    list.iter()
        .fold(w.u8(list.len() as u8), |w, h| w.u8(h.card.id()).u8(h.level))
}

fn blow(w: Writer, b: &BlowDef, guards: u8, counters: u8) -> Writer {
    let (left, guard, counter) = b
        .swap
        .map_or((0, b.guard, b.counter), |s| (s.left, s.guard, s.counter));
    w.str(&b.name)
        .u8(u8_of(b.percent))
        .u8(b.guard_kind(b.guard))
        .u8(b.counter_kind(b.counter))
        .u8(left)
        .u8(b.guard_kind(guard))
        .u8(b.counter_kind(counter))
        .u8(b.trick.id())
        .u8(u8_of(b.trick_value))
        .u8(u8_of(b.guard_need(guards as u32)))
        .u8(u8_of(b.counter_need(counters as u32)))
}

fn u16_of(v: u32) -> u16 {
    v.min(u16::MAX as u32) as u16
}

fn u8_of(v: u32) -> u8 {
    v.min(u8::MAX as u32) as u8
}

/// Bố cục: `game_protocol::s2c::TRIAL_INFO`. `run`: lượt leo của hôm nay; `level`: cấp nhân vật, để biết bảng quà khi chưa leo.
pub(crate) fn info_body(
    cat: &Catalog,
    run: Option<&Run>,
    level: u16,
    open: bool,
    now: u64,
) -> Vec<u8> {
    let r = &cat.trials;
    let fresh = Run::new(level, common::Date::from_days(0), 0);
    let u = run.unwrap_or(&fresh);
    let mut w = Writer::new()
        .u8(open as u8)
        .u8(run.map_or(0, |u| u.phase as u8))
        .u16(u16_of(u.hp))
        .u8(u.cleared as u8)
        .u8(u.risky as u8 | (u.broken_off as u8) << 1)
        .u16(mob_hp(r, u))
        .u8(u.continues_left(r));
    let (card, level, hit) = u
        .spin
        .map_or((0, 0, false), |s| (s.card.id(), s.level, s.hit));
    w = held(held(w, &u.hand), &u.offer)
        .u8(card)
        .u8(level)
        .u8(hit as u8)
        .u8(r.card_every)
        .u8(u8_of(r.spin_percent))
        .u8(r.hand_max)
        .u8(u8_of(r.camp_heal))
        .u8(u8_of(r.risk_percent))
        .u8(u8_of(r.open_percent));
    w = r
        .camps
        .iter()
        .fold(w.u8(r.camps.len() as u8), |w, &c| w.u8(c));
    w = r.gates.iter().fold(w.u8(r.gates.len() as u8), |w, g| {
        let pace = r.pace(g);
        let w = w
            .str(&g.name)
            .u32(g.sprite)
            .u8(g.element)
            .u32(if g.continues > 0 { g.continue_kim } else { 0 })
            .u8(u8_of(g.fury))
            .u8(pace.charge_turns)
            .u8(1 + g.more.len() as u8);
        std::iter::once(&g.blow)
            .chain(&g.more)
            .fold(w, |w, b| blow(w, b, pace.guard_need, pace.counter_need))
    });
    w = Card::all().fold(w.u8(Card::all().count() as u8), |w, c| {
        (1..=LEVEL_MAX)
            .fold(w.u8(c.id()), |w, level| {
                w.u16(u16_of(r.cards.value(c, level)))
            })
            .u16(u16_of(r.cards.extra(c)))
    });
    let rows = r.gifts_for(u.level);
    w = w
        .u8(r.replays.saturating_sub(u.replays))
        .u8(rows.len() as u8);
    w = rows.iter().fold(w, |w, row| {
        let total: u64 = row.picks.iter().map(|k| k.weight as u64).sum();
        let w = w.u8(row.gate).u8(row.picks.len() as u8);
        row.picks.iter().fold(w, |w, k| {
            w.u32(k.item)
                .str(&crate::text::item_name(cat, k.item))
                .u32(k.min as u32)
                .u32(k.max as u32)
                .u8((k.lock() >= LOCK_SCALE) as u8)
                .u16((k.weight as u64 * SHARE / total.max(1)) as u16)
        })
    });
    u.gifts
        .iter()
        .fold(w.u8(u.claimed as u8).u8(u.gifts.len() as u8), |w, g| {
            w.u8(g.gate)
                .u32(g.item.item)
                .str(&crate::text::item_name(cat, g.item.item))
                .u32(g.item.qty as u32)
                .u8(g.item.locked as u8)
        })
        .u32(next_reset(now).saturating_sub(now).div_ceil(1000) as u32)
        .into_bytes()
}

/// Phần nghìn máu còn lại của sứ quân ải kế; còn máu thì ít nhất 1.
fn mob_hp(r: &TrialRules, u: &Run) -> u16 {
    let Some((hp, mob)) = u.mob_hp.zip(r.mob(u.gate(), u.risky)) else {
        return FULL as u16;
    };
    (hp as u64 * FULL as u64 / mob.hp.max(1) as u64).clamp(1, FULL as u64) as u16
}

/// Bố cục: `game_protocol::s2c::TRIAL_CHARGE`. Lấy luôn chuyện vừa xảy ra, để mỗi chuyện chỉ báo một lần.
pub(crate) fn charge_body(t: &mut Trial) -> Vec<u8> {
    let event = t.take_event();
    let flags = t.charge.is_some() as u8 | (t.stunned as u8) << 1 | (t.open as u8) << 2;
    let (b, percent, swap_left) = (t.blow().clone(), t.percent(), t.swap_left());
    let c = t.charge.unwrap_or(game_core::trials::Charge {
        total: 0,
        left: 0,
        guard: b.guard,
        counter: b.counter,
        guard_have: 0,
        counter_have: 0,
        fed: false,
        grown: 0,
        water: 0,
        aim: 0,
    });
    let zone = t.zone();
    let w = Writer::new()
        .u8(t.floor)
        .u8(flags)
        .u8(event as u8)
        .str(&b.name)
        .u8(u8_of(percent))
        .u8(b.trick.id())
        .u8(u8_of(b.trick_value))
        .u8(swap_left)
        .u8(c.left)
        .u8(c.total)
        .u8(t.rest)
        .u8(u8_of(t.open_percent))
        .u8(u8_of(t.stolen))
        .u32(zone as u32)
        .u32((zone >> 32) as u32)
        .u8(b.guard_kind(c.guard))
        .u8(u8_of(c.guard_have))
        .u8(u8_of(t.guard_need))
        .u8(b.counter_kind(c.counter))
        .u16(u16_of(c.counter_have))
        .u16(u16_of(t.counter_need))
        .u16(u16_of(t.piece))
        .u8(u8_of(t.thrift))
        .u32(t.shield);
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
        /// Giá mỗi lần đánh tiếp.
        pub kim: u32,
        /// Dưới bấy nhiêu % máu thì nổi giận; 0: không có.
        pub fury: u8,
        /// Số lượt tụ chiêu.
        pub turns: u8,
        pub blows: Vec<BlowRow>,
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct BlowRow {
        pub name: String,
        pub percent: u8,
        pub guard: u8,
        pub counter: u8,
        /// `(còn mấy lượt thì đổi, viên Đỡ, viên Phản)`.
        pub swap: (u8, u8, u8),
        /// `(Trick::id, số)`.
        pub trick: (u8, u8),
        /// Thanh Đỡ, thanh Phản cần bấy nhiêu.
        pub needs: (u8, u8),
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct Pick {
        pub item: u32,
        pub name: String,
        pub min: u32,
        pub max: u32,
        pub locked: bool,
        /// Phần vạn.
        pub share: u16,
    }

    /// `(ải, món, tên, số, khoá)`.
    pub type GotRow = (u8, u32, String, u32, bool);

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct Info {
        pub open: bool,
        pub state: u8,
        pub hp: u16,
        pub cleared: u8,
        /// 1 đang Liều, 2 trận rớt giữa chừng chưa đánh lại.
        pub flags: u8,
        /// Máu còn lại của sứ quân ải kế, phần nghìn.
        pub mob_hp: u16,
        /// Số lần còn được trả Kim đánh tiếp ở ải kế.
        pub continues: u8,
        pub hand: Vec<CardRow>,
        pub offer: Vec<CardRow>,
        /// `(thẻ, bậc sau khi quay, trúng)`; thẻ 0: không có lần quay nào.
        pub spin: (u8, u8, bool),
        /// Cứ mấy ải thì ra thẻ, % quay trúng.
        pub draws: (u8, u8),
        pub hand_max: u8,
        /// % Nghỉ quân, % Liều, % gấp thêm.
        pub numbers: [u8; 3],
        pub camps: Vec<u8>,
        pub gates: Vec<GateRow>,
        /// `(thẻ, số bậc 1–3, số phụ)`.
        pub cards: Vec<(u8, [u16; 3], u16)>,
        /// Còn được đánh lại bao nhiêu ải khi rớt mạng giữa trận.
        pub replays: u8,
        /// Quà có thể ra ở từng ải.
        pub gifts: Vec<(u8, Vec<Pick>)>,
        /// Đã nhận quà của lượt này.
        pub claimed: bool,
        /// Quà lượt này đang giữ.
        pub got: Vec<GotRow>,
        /// Giây còn lại tới 0:00.
        pub day_left: u32,
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct ChargeInfo {
        /// Tầng, từ 1.
        pub floor: u8,
        pub flags: u8,
        pub event: u8,
        pub name: String,
        pub percent: u8,
        /// `(Trick::id, số)`.
        pub trick: (u8, u8),
        /// Còn bấy nhiêu lượt thì hai thanh đổi loại viên; 0: không đổi.
        pub swap_left: u8,
        pub left: u8,
        pub total: u8,
        pub rest: u8,
        /// % gây thêm lúc sứ quân choáng.
        pub open_percent: u8,
        /// % sức đánh đang bị cướp.
        pub stolen: u8,
        /// Ô bàn của vùng pháo ngắm hay vùng ngập, bit thấp là ô đầu.
        pub zone: u64,
        /// `(loại viên, đã ăn, cần)`; Phản tính theo phần trăm viên.
        pub guard: (u8, u8, u8),
        pub counter: (u8, u16, u16),
        /// Một viên đúng loại tính bấy nhiêu phần trăm viên ở thanh Phản.
        pub piece: u16,
        /// % nội lực kỹ năng được bớt.
        pub thrift: u8,
        /// Khiên của người chơi.
        pub shield: u32,
        pub hand: Vec<CardRow>,
    }

    fn cards(rd: &mut Reader) -> Option<Vec<CardRow>> {
        rd.list_u8(|rd| Some((rd.u8()?, rd.u8()?)))
    }

    pub fn op(what: u8, a: u8, b: u8) -> Vec<u8> {
        vec![what, a, b]
    }

    /// Trả Kim đánh tiếp với giá đã đồng ý.
    pub fn resume(price: u32) -> Vec<u8> {
        Writer::new().u8(7).u8(0).u8(0).u32(price).into_bytes()
    }

    pub fn info(payload: &[u8]) -> Option<Info> {
        let mut rd = Reader::new(payload);
        let v = Info {
            open: rd.flag()?,
            state: rd.u8()?,
            hp: rd.u16()?,
            cleared: rd.u8()?,
            flags: rd.u8()?,
            mob_hp: rd.u16()?,
            continues: rd.u8()?,
            hand: cards(&mut rd)?,
            offer: cards(&mut rd)?,
            spin: (rd.u8()?, rd.u8()?, rd.flag()?),
            draws: (rd.u8()?, rd.u8()?),
            hand_max: rd.u8()?,
            numbers: [rd.u8()?, rd.u8()?, rd.u8()?],
            camps: rd.list_u8(|rd| rd.u8())?,
            gates: rd.list_u8(|rd| {
                Some(GateRow {
                    name: rd.str()?,
                    sprite: rd.u32()?,
                    element: rd.u8()?,
                    kim: rd.u32()?,
                    fury: rd.u8()?,
                    turns: rd.u8()?,
                    blows: rd.list_u8(|rd| {
                        Some(BlowRow {
                            name: rd.str()?,
                            percent: rd.u8()?,
                            guard: rd.u8()?,
                            counter: rd.u8()?,
                            swap: (rd.u8()?, rd.u8()?, rd.u8()?),
                            trick: (rd.u8()?, rd.u8()?),
                            needs: (rd.u8()?, rd.u8()?),
                        })
                    })?,
                })
            })?,
            cards: rd
                .list_u8(|rd| Some((rd.u8()?, [rd.u16()?, rd.u16()?, rd.u16()?], rd.u16()?)))?,
            replays: rd.u8()?,
            gifts: rd.list_u8(|rd| {
                let gate = rd.u8()?;
                let picks = |rd: &mut Reader| {
                    Some(Pick {
                        item: rd.u32()?,
                        name: rd.str()?,
                        min: rd.u32()?,
                        max: rd.u32()?,
                        locked: rd.flag()?,
                        share: rd.u16()?,
                    })
                };
                Some((gate, rd.list_u8(picks)?))
            })?,
            claimed: rd.flag()?,
            got: rd.list_u8(|rd| Some((rd.u8()?, rd.u32()?, rd.str()?, rd.u32()?, rd.flag()?)))?,
            day_left: rd.u32()?,
        };
        rd.done().then_some(v)
    }

    pub fn charge(payload: &[u8]) -> Option<ChargeInfo> {
        let mut rd = Reader::new(payload);
        let v = ChargeInfo {
            floor: rd.u8()?,
            flags: rd.u8()?,
            event: rd.u8()?,
            name: rd.str()?,
            percent: rd.u8()?,
            trick: (rd.u8()?, rd.u8()?),
            swap_left: rd.u8()?,
            left: rd.u8()?,
            total: rd.u8()?,
            rest: rd.u8()?,
            open_percent: rd.u8()?,
            stolen: rd.u8()?,
            zone: rd.u32()? as u64 | (rd.u32()? as u64) << 32,
            guard: (rd.u8()?, rd.u8()?, rd.u8()?),
            counter: (rd.u8()?, rd.u16()?, rd.u16()?),
            piece: rd.u16()?,
            thrift: rd.u8()?,
            shield: rd.u32()?,
            hand: cards(&mut rd)?,
        };
        rd.done().then_some(v)
    }
}
