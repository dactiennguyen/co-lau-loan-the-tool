//! Gói Tranh Bá Sứ Quân (docs/rules/clan.md#gói-tranh-bá) [project đặt]: ClanWar (c2s 310), ClanWarState (s2c 310),
//! ClanWarBoard (s2c 311). Giao thức 18.

use game_core::clan::war::{BoardRow, WarPhase};

use crate::prelude::*;

/// Số dòng tối đa mỗi bảng của ClanWarBoard.
pub(crate) const BOARD_ROWS: usize = 50;

/// Khu 255: không ở chiến trường.
pub(crate) const NO_ZONE: u8 = u8::MAX;

/// Trạng thái Tranh Bá của một người (ClanWarState).
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub(crate) struct StateView {
    pub(crate) phase: u8,
    pub(crate) phase_end: u64,
    pub(crate) open_at: u64,
    pub(crate) start_at: u64,
    pub(crate) switch_at: u64,
    pub(crate) end_at: u64,
    pub(crate) inside: bool,
    pub(crate) zone: Option<u8>,
    pub(crate) points: u32,
    pub(crate) streak: u16,
    pub(crate) damage: u64,
    pub(crate) wins: u32,
    pub(crate) losses: u32,
    pub(crate) protect_until: u64,
    pub(crate) clan: u32,
    pub(crate) clan_points: u32,
    pub(crate) clan_damage: u64,
    pub(crate) boss_rank: u16,
    pub(crate) pk_rank: u16,
    /// Giờ server lúc gửi (ms): client đếm ngược, đổi giai đoạn theo giờ này, không theo giờ máy. Không nằm trong
    /// ClanWarState (bản game giao thức 18 đầu tiên đọc đúng 93 byte, thừa byte là lỗi): gửi riêng bằng ClanWarClock ngay
    /// trước (`clock_body`), bản cũ bỏ qua gói lạ.
    pub(crate) now: u64,
}

impl StateView {
    pub(crate) fn closed() -> Self {
        StateView {
            phase: WarPhase::Closed.id(),
            ..StateView::default()
        }
    }
}

pub(crate) fn state_body(v: &StateView) -> Vec<u8> {
    Writer::new()
        .u8(v.phase)
        .u64(v.phase_end)
        .u64(v.open_at)
        .u64(v.start_at)
        .u64(v.switch_at)
        .u64(v.end_at)
        .u8(v.inside as u8)
        .u8(v.zone.unwrap_or(NO_ZONE))
        .u32(v.points)
        .u16(v.streak)
        .u64(v.damage)
        .u32(v.wins)
        .u32(v.losses)
        .u64(v.protect_until)
        .u32(v.clan)
        .u32(v.clan_points)
        .u64(v.clan_damage)
        .u16(v.boss_rank)
        .u16(v.pk_rank)
        .into_bytes()
}

/// ClanWarClock (s2c 312): `u64 giờ server lúc gửi` (ms Unix). Gửi ngay trước mỗi ClanWarState.
pub(crate) fn clock_body(now: u64) -> Vec<u8> {
    Writer::new().u64(now).into_bytes()
}

/// Một bảng của ClanWarBoard: các dòng đã xếp, sứ quân của người xem (0: không có).
pub(crate) struct BoardView<'a> {
    pub(crate) rows: &'a [BoardRow],
    pub(crate) mine: u32,
}

fn write_board(w: Writer, b: &BoardView) -> Writer {
    let shown = &b.rows[..b.rows.len().min(BOARD_ROWS)];
    let w = shown.iter().fold(w.u16(shown.len() as u16), |w, r| {
        w.u16(r.rank)
            .u32(r.clan)
            .str(&r.name)
            .u8(r.flag)
            .u64(r.value)
    });
    let me = b.rows.iter().find(|r| b.mine != 0 && r.clan == b.mine);
    w.u16(me.map_or(0, |r| r.rank))
        .u64(me.map_or(0, |r| r.value))
}

/// ClanWarBoard: `live` buổi đang chạy, `settled_at` lúc chốt (0: chưa); bảng Sát Thương Boss rồi Chiến PK.
pub(crate) fn board_body(live: bool, settled_at: u64, boss: &BoardView, pk: &BoardView) -> Vec<u8> {
    let w = Writer::new().u8(live as u8).u64(settled_at);
    let w = write_board(w, boss);
    write_board(w, pk).into_bytes()
}

pub mod client {
    use super::*;

    pub fn ask_state() -> Vec<u8> {
        Writer::new().u8(0).into_bytes()
    }

    pub fn ask_board() -> Vec<u8> {
        Writer::new().u8(1).into_bytes()
    }

    #[derive(Debug, Clone, Default, PartialEq, Eq)]
    pub struct State {
        pub phase: u8,
        pub phase_end: u64,
        pub open_at: u64,
        pub start_at: u64,
        pub switch_at: u64,
        pub end_at: u64,
        pub inside: bool,
        /// 255: không ở chiến trường.
        pub zone: u8,
        pub points: u32,
        pub streak: u16,
        pub damage: u64,
        pub wins: u32,
        pub losses: u32,
        pub protect_until: u64,
        pub clan: u32,
        pub clan_points: u32,
        pub clan_damage: u64,
        pub boss_rank: u16,
        pub pk_rank: u16,
    }

    pub fn state(payload: &[u8]) -> Option<State> {
        let mut rd = Reader::new(payload);
        let s = State {
            phase: rd.u8()?,
            phase_end: rd.u64()?,
            open_at: rd.u64()?,
            start_at: rd.u64()?,
            switch_at: rd.u64()?,
            end_at: rd.u64()?,
            inside: rd.flag()?,
            zone: rd.u8()?,
            points: rd.u32()?,
            streak: rd.u16()?,
            damage: rd.u64()?,
            wins: rd.u32()?,
            losses: rd.u32()?,
            protect_until: rd.u64()?,
            clan: rd.u32()?,
            clan_points: rd.u32()?,
            clan_damage: rd.u64()?,
            boss_rank: rd.u16()?,
            pk_rank: rd.u16()?,
        };
        rd.done().then_some(s)
    }

    /// ClanWarClock: giờ server lúc gửi (ms Unix).
    pub fn clan_war_clock(payload: &[u8]) -> Option<u64> {
        let mut rd = Reader::new(payload);
        let now = rd.u64()?;
        rd.done().then_some(now)
    }

    /// Một dòng bảng: hạng, mã sứ quân, tên, cờ, số.
    pub type Row = (u16, u32, String, u8, u64);

    #[derive(Debug, Clone, Default, PartialEq, Eq)]
    pub struct Table {
        pub rows: Vec<Row>,
        pub my_rank: u16,
        pub my_value: u64,
    }

    #[derive(Debug, Clone, Default, PartialEq, Eq)]
    pub struct Board {
        pub live: bool,
        pub settled_at: u64,
        pub boss: Table,
        pub pk: Table,
    }

    fn table(rd: &mut Reader) -> Option<Table> {
        let n = rd.u16()?;
        let mut rows = Vec::with_capacity(n as usize);
        for _ in 0..n {
            rows.push((rd.u16()?, rd.u32()?, rd.str()?, rd.u8()?, rd.u64()?));
        }
        Some(Table {
            rows,
            my_rank: rd.u16()?,
            my_value: rd.u64()?,
        })
    }

    pub fn board(payload: &[u8]) -> Option<Board> {
        let mut rd = Reader::new(payload);
        let b = Board {
            live: rd.flag()?,
            settled_at: rd.u64()?,
            boss: table(&mut rd)?,
            pk: table(&mut rd)?,
        };
        rd.done().then_some(b)
    }
}
