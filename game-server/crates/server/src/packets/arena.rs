//! Gói Khiêu chiến ở Đấu Trường (README.md, bảng giao thức; `docs/rules/arena.md`).

use game_core::arena::ranked::Status;
use game_core::arena::{Flags, Prize, PrizeRules};
use game_core::battle::Side;
use game_core::wallet::Currency;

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

/// DuelPrizeInvited: `invited` (thân DuelInvited) rồi `u8 loại tiền, u64 số mỗi bên góp, u64 người thắng nhận, u8 phí %`.
pub(crate) fn prize_invited_body(invited: Vec<u8>, prize: &Prize) -> Vec<u8> {
    let tail = Writer::new()
        .u8(prize.currency as u8)
        .u64(prize.stake)
        .u64(prize.payout())
        .u8(prize.fee_percent)
        .into_bytes();
    [invited, tail].concat()
}

/// DuelPrizeRules: `u8 loại tiền được chọn (bit 0 Xu, 1 Ken), u8 phí %, u64 Xu ít nhất, nhiều nhất, u64 Ken ít nhất, nhiều nhất,
/// u16 số trận mỗi ngày`.
pub(crate) fn prize_rules_body(r: &PrizeRules) -> Vec<u8> {
    Writer::new()
        .u8(r.allows(Currency::Xu) as u8 | (r.allows(Currency::Luong) as u8) << 1)
        .u8(r.fee_percent)
        .u64(r.xu_min)
        .u64(r.xu_max)
        .u64(r.ken_min)
        .u64(r.ken_max)
        .u16(r.per_day)
        .into_bytes()
}

/// BattleChat: `u64 mã người nói, u8 bên (theo phía người nhận: 0 bên dưới, 1 bên trên), str chữ`
/// (`docs/rules/arena.md#chat-trong-trận`).
pub(crate) fn battle_chat_body(from: i64, side: Side, text: &str) -> Vec<u8> {
    Writer::new()
        .u64(from as u64)
        .u8(side_code(side))
        .str(text)
        .into_bytes()
}

/// BattleChat trả người nói khi câu bị từ chối (trống, quá dài, quá nhanh): mã người nói 0, bên 0, lời từ chối. Không dùng
/// Notice vì Notice giữa trận là lời từ chối nước đi (client nhầm lý do).
pub(crate) fn battle_chat_refused_body(why: &str) -> Vec<u8> {
    battle_chat_body(0, Side::Player, why)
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

/// Một trận trong cửa sổ "Trận đang diễn ra" (như một trận của `s2c/1269` loại `0x67`, `com.mh.u.sqe`): hai bên, giây đã
/// đánh, số người xem, cờ "Không dùng kỹ năng" (client gốc vẽ dấu `ld_mark_noskill` theo `sqe.l`), rồi trận xếp hạng
/// và bậc (cặp `(xếpHạng, bậc)` của `0x67`/`0x68`, DT5; giao thức 8).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct MatchRow {
    pub id: u64,
    pub a_id: i64,
    pub a_name: String,
    pub a_level: u16,
    pub b_id: i64,
    pub b_name: String,
    pub b_level: u16,
    pub secs: u32,
    pub viewers: u16,
    pub no_skills: bool,
    /// Trận xếp hạng; `bracket` 1–4 (0 với khiêu chiến tự do).
    pub ranked: bool,
    pub bracket: u8,
}

fn match_row(w: Writer, m: &MatchRow) -> Writer {
    w.u64(m.id)
        .u64(m.a_id as u64)
        .str(&m.a_name)
        .u16(m.a_level)
        .u64(m.b_id as u64)
        .str(&m.b_name)
        .u16(m.b_level)
        .u32(m.secs)
        .u16(m.viewers)
        .u8(m.no_skills as u8)
        .u8(m.ranked as u8)
        .u8(m.bracket)
}

/// WatchList: `u8 mở cửa sổ, u16 n, n × trận`.
pub(crate) fn watch_list_body(open: bool, rows: &[MatchRow]) -> Vec<u8> {
    let n = rows.len().min(u16::MAX as usize);
    rows[..n]
        .iter()
        .fold(Writer::new().u8(open as u8).u16(n as u16), match_row)
        .into_bytes()
}

/// WatchMatch loại 0: trận mới hay vừa đổi (số người xem).
pub(crate) fn watch_upsert_body(m: &MatchRow) -> Vec<u8> {
    match_row(Writer::new().u8(WATCH_UPSERT), m).into_bytes()
}

/// WatchMatch loại 1: trận đã hết, bỏ khỏi danh sách.
pub(crate) fn watch_remove_body(id: u64) -> Vec<u8> {
    Writer::new().u8(WATCH_REMOVE).u64(id).into_bytes()
}

pub(crate) const WATCH_UPSERT: u8 = 0;
pub(crate) const WATCH_REMOVE: u8 = 1;

/// WatchStart cho người xem: `view` là trận nhìn từ phía người mời (`a`), `b` là người được mời. Phần sau
/// `giây còn lại của lượt` là đúng bố cục BattleStart với kiểu trận 9 (xem trận, như byte 1 = 9 của `s2c/22` DT1).
#[allow(clippy::too_many_arguments)]
pub(crate) fn watch_start_body(
    id: u64,
    a: &PlayerInfo,
    b: &PlayerInfo,
    no_skills: bool,
    secs: u32,
    turn_left: u8,
    view: &Battle,
    turn_secs: u8,
) -> Vec<u8> {
    let w = b
        .write(a.write(Writer::new().u64(id)))
        .u8(no_skills as u8)
        .u32(secs)
        .u8(turn_left)
        .u32(0)
        .u32(0)
        .str(&b.name)
        .u16(b.level)
        .u8(b.element)
        .u32(0);
    let w = fighters(w, view).u8(turn_secs).u8(side_code(view.turn));
    board(w, &view.board).u8(Kind::Watch as u8).into_bytes()
}

/// ArenaStatus: `u8 trong hàng, u32 giây đã chờ, u8 bậc, u32 điểm, u32 hạng, u16 hôm nay, u16 cần mỗi ngày, u16 tuần, u16 cần mỗi tuần,
/// u64 giờ mở, u64 giờ đóng, u8 đang mở` (như `s2c/1269 0x69`).
pub(crate) fn status_body(s: &Status) -> Vec<u8> {
    Writer::new()
        .u8(s.in_queue as u8)
        .u32(s.queued_secs)
        .u8(s.bracket.map_or(0, |b| b.id()))
        .u32(s.points)
        .u32(s.rank)
        .u16(s.today)
        .u16(s.daily)
        .u16(s.week)
        .u16(s.weekly)
        .u64(s.open)
        .u64(s.close)
        .u8(s.open_now as u8)
        .into_bytes()
}

/// ArenaMatchFound cho một bên: `u8 bậc`, đối thủ như một người của Players, `u32 điểm đối thủ, u32 điểm của mình`.
pub(crate) fn match_found_body(
    bracket: u8,
    foe: &PlayerInfo,
    foe_points: u32,
    my_points: u32,
) -> Vec<u8> {
    foe.write(Writer::new().u8(bracket))
        .u32(foe_points)
        .u32(my_points)
        .into_bytes()
}

pub mod client {
    pub use super::MatchRow;
    use super::*;

    /// DuelInvite: `str tên, u8 cho xem, u8 không dùng kỹ năng`.
    pub fn invite(name: &str, flags: Flags) -> Vec<u8> {
        Writer::new()
            .str(name)
            .u8(flags.watch as u8)
            .u8(flags.no_skills as u8)
            .into_bytes()
    }

    /// DuelInvite có phần thưởng: thêm `u8 loại tiền, u64 số mỗi bên góp`.
    pub fn invite_prize(name: &str, flags: Flags, currency: u8, stake: u64) -> Vec<u8> {
        let tail = Writer::new().u8(currency).u64(stake).into_bytes();
        [invite(name, flags), tail].concat()
    }

    /// DuelAnswer: `u64 mã lời mời, u8 đồng ý`.
    pub fn answer(id: u64, accept: bool) -> Vec<u8> {
        Writer::new().u64(id).u8(accept as u8).into_bytes()
    }

    /// BattleChat (c2s): `str chữ`.
    pub fn battle_chat(text: &str) -> Vec<u8> {
        Writer::new().str(text).into_bytes()
    }

    /// BattleChat (s2c): mã người nói, bên (0 dưới, 1 trên), chữ.
    pub fn battle_chat_said(payload: &[u8]) -> Option<(i64, u8, String)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u64()? as i64, rd.u8()?, rd.str()?);
        rd.done().then_some(v)
    }

    /// WatchList: `u8 lệnh` (0 làm mới, 1 đóng).
    pub fn watch_list(close: bool) -> Vec<u8> {
        vec![close as u8]
    }

    /// WatchStart: `u64 mã trận`.
    pub fn watch(id: u64) -> Vec<u8> {
        Writer::new().u64(id).into_bytes()
    }

    fn read_row(rd: &mut Reader) -> Option<MatchRow> {
        Some(MatchRow {
            id: rd.u64()?,
            a_id: rd.u64()? as i64,
            a_name: rd.str()?,
            a_level: rd.u16()?,
            b_id: rd.u64()? as i64,
            b_name: rd.str()?,
            b_level: rd.u16()?,
            secs: rd.u32()?,
            viewers: rd.u16()?,
            no_skills: rd.u8()? != 0,
            ranked: rd.u8()? != 0,
            bracket: rd.u8()?,
        })
    }

    pub fn status(payload: &[u8]) -> Option<Status> {
        let mut rd = Reader::new(payload);
        let s = Status {
            in_queue: rd.u8()? != 0,
            queued_secs: rd.u32()?,
            bracket: game_core::arena::ranked::Bracket::from_id(rd.u8()?),
            points: rd.u32()?,
            rank: rd.u32()?,
            today: rd.u16()?,
            daily: rd.u16()?,
            week: rd.u16()?,
            weekly: rd.u16()?,
            open: rd.u64()?,
            close: rd.u64()?,
            open_now: rd.u8()? != 0,
        };
        rd.done().then_some(s)
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct MatchFound {
        pub bracket: u8,
        pub foe_id: i64,
        pub foe_name: String,
        pub foe_level: u16,
        pub foe_points: u32,
        pub my_points: u32,
    }

    pub fn match_found(payload: &[u8]) -> Option<MatchFound> {
        let mut rd = Reader::new(payload);
        let bracket = rd.u8()?;
        let foe = crate::packets::players::client::read_player(&mut rd)?;
        let v = MatchFound {
            bracket,
            foe_id: foe.id,
            foe_name: foe.name,
            foe_level: foe.level,
            foe_points: rd.u32()?,
            my_points: rd.u32()?,
        };
        rd.done().then_some(v)
    }

    /// WatchList: cờ mở cửa sổ và các trận.
    pub fn watch_list_rows(payload: &[u8]) -> Option<(bool, Vec<MatchRow>)> {
        let mut rd = Reader::new(payload);
        let open = rd.u8()? != 0;
        let rows = rd.list_u16(read_row)?;
        rd.done().then_some((open, rows))
    }

    /// WatchMatch: `Ok(trận)` khi thêm hay đổi, `Err(mã)` khi bỏ.
    pub fn watch_match(payload: &[u8]) -> Option<Result<MatchRow, u64>> {
        let mut rd = Reader::new(payload);
        let v = match rd.u8()? {
            WATCH_UPSERT => Ok(read_row(&mut rd)?),
            WATCH_REMOVE => Err(rd.u64()?),
            _ => return None,
        };
        rd.done().then_some(v)
    }

    #[derive(Debug, Clone, PartialEq)]
    pub struct WatchStart {
        pub id: u64,
        pub a_id: i64,
        pub a_name: String,
        pub b_id: i64,
        pub b_name: String,
        pub no_skills: bool,
        pub secs: u32,
        pub turn_left: u8,
        /// Phần BattleStart nhìn từ phía người mời.
        pub start: crate::packets::battle::client::BattleStart,
    }

    pub fn watch_start(payload: &[u8]) -> Option<WatchStart> {
        let mut rd = Reader::new(payload);
        let id = rd.u64()?;
        let a = crate::packets::players::client::read_player(&mut rd)?;
        let b = crate::packets::players::client::read_player(&mut rd)?;
        let (no_skills, secs, turn_left) = (rd.u8()? != 0, rd.u32()?, rd.u8()?);
        let start = crate::packets::battle::client::battle_start(rd.rest())?;
        Some(WatchStart {
            id,
            a_id: a.id,
            a_name: a.name,
            b_id: b.id,
            b_name: b.name,
            no_skills,
            secs,
            turn_left,
            start,
        })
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

    /// DuelPrizeInvited: lời mời, rồi `(loại tiền, số mỗi bên góp, người thắng nhận, phí %)`.
    pub fn prize_invited(payload: &[u8]) -> Option<(Invited, (u8, u64, u64, u8))> {
        let (head, tail) = payload.split_at_checked(payload.len().checked_sub(18)?)?;
        let mut rd = Reader::new(tail);
        let prize = (rd.u8()?, rd.u64()?, rd.u64()?, rd.u8()?);
        Some((invited(head)?, prize))
    }

    /// DuelPrizeRules: `(loại tiền được chọn, phí %, [Xu ít nhất, nhiều nhất, Ken ít nhất, nhiều nhất], số trận mỗi ngày)`.
    pub fn prize_rules(payload: &[u8]) -> Option<(u8, u8, [u64; 4], u16)> {
        let mut rd = Reader::new(payload);
        let v = (
            rd.u8()?,
            rd.u8()?,
            [rd.u64()?, rd.u64()?, rd.u64()?, rd.u64()?],
            rd.u16()?,
        );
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
