//! Gói Khiêu chiến ở Đấu Trường (README.md, bảng giao thức; `docs/rules/arena.md`).

use game_core::arena::Flags;

use super::battle::{board, fighters, side_code, Kind};
use crate::prelude::*;
use crate::presence::PlayerInfo;

/// DuelInvited: `u64 mã lời mời, u64 mã người mời, str tên, u16 cấp, u32 thắng, u32 thua, u8 cho xem,
/// u8 không dùng kỹ năng, u16 giây còn lại` (như `s2c/17` của game gốc).
#[allow(clippy::too_many_arguments)]
pub(crate) fn invited_body(
    id: u64,
    from: i64,
    name: &str,
    level: u16,
    wins: u32,
    losses: u32,
    flags: Flags,
    secs: u16,
) -> Vec<u8> {
    Writer::new()
        .u64(id)
        .u64(from as u64)
        .str(name)
        .u16(level)
        .u32(wins)
        .u32(losses)
        .u8(flags.watch as u8)
        .u8(flags.no_skills as u8)
        .u16(secs)
        .into_bytes()
}

/// DuelRefused: `str tên người từ chối` (như `s2c/16`).
pub(crate) fn refused_body(name: &str) -> Vec<u8> {
    Writer::new().str(name).into_bytes()
}

/// DuelStart cho một người: `view` là trận nhìn từ phía người đó (mình là bên 0, `Battle::mirrored` cho người được mời),
/// `foe` là đối thủ. Phần sau cờ là đúng bố cục BattleStart (mã spawn 0, mã quái 0, hình 0).
pub(crate) fn start_body(
    id: u64,
    foe: &PlayerInfo,
    flags: Flags,
    view: &Battle,
    turn_secs: u8,
) -> Vec<u8> {
    let w = foe
        .write(Writer::new().u64(id))
        .u8(flags.no_skills as u8)
        .u8(flags.watch as u8)
        .u32(0)
        .u32(0)
        .str(&foe.name)
        .u16(foe.level)
        .u8(foe.element)
        .u32(0);
    let w = fighters(w, view).u8(turn_secs).u8(side_code(view.turn));
    board(w, &view.board).u8(Kind::Normal as u8).into_bytes()
}

pub mod client {
    use super::*;

    /// DuelInvite: `str tên, u8 cho xem, u8 không dùng kỹ năng`.
    pub fn invite(name: &str, flags: Flags) -> Vec<u8> {
        Writer::new()
            .str(name)
            .u8(flags.watch as u8)
            .u8(flags.no_skills as u8)
            .into_bytes()
    }

    /// DuelAnswer: `u64 mã lời mời, u8 đồng ý`.
    pub fn answer(id: u64, accept: bool) -> Vec<u8> {
        Writer::new().u64(id).u8(accept as u8).into_bytes()
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct Invited {
        pub id: u64,
        pub from: i64,
        pub name: String,
        pub level: u16,
        pub wins: u32,
        pub losses: u32,
        pub flags: Flags,
        pub secs: u16,
    }

    pub fn invited(payload: &[u8]) -> Option<Invited> {
        let mut rd = Reader::new(payload);
        let v = Invited {
            id: rd.u64()?,
            from: rd.u64()? as i64,
            name: rd.str()?,
            level: rd.u16()?,
            wins: rd.u32()?,
            losses: rd.u32()?,
            flags: Flags {
                watch: rd.u8()? != 0,
                no_skills: rd.u8()? != 0,
            },
            secs: rd.u16()?,
        };
        rd.done().then_some(v)
    }

    pub fn refused(payload: &[u8]) -> Option<String> {
        let mut rd = Reader::new(payload);
        let name = rd.str()?;
        rd.done().then_some(name)
    }

    #[derive(Debug, Clone, PartialEq)]
    pub struct DuelStart {
        pub id: u64,
        pub foe_id: i64,
        pub foe_name: String,
        pub flags: Flags,
        /// Phần BattleStart: đọc bằng `battle_start`.
        pub start: crate::packets::battle::client::BattleStart,
    }

    /// Phần người chơi đọc như một người của Players; giữ mã và tên.
    pub fn duel_start(payload: &[u8]) -> Option<DuelStart> {
        let mut rd = Reader::new(payload);
        let id = rd.u64()?;
        let foe = crate::packets::players::client::read_player(&mut rd)?;
        let flags = Flags {
            no_skills: rd.u8()? != 0,
            watch: rd.u8()? != 0,
        };
        let start = crate::packets::battle::client::battle_start(rd.rest())?;
        Some(DuelStart {
            id,
            foe_id: foe.id,
            foe_name: foe.name,
            flags,
            start,
        })
    }
}
