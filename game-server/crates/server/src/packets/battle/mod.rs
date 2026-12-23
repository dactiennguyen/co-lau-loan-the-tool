//! Gói trận đấu (README.md, bảng giao thức).

use game_core::battle::rewards::Rewards;
use game_core::battle::{BattleResult, Blow, Cast, Fighter, Side, SkillUse, Turn};
use game_core::boss::{MapBosses, Phase};
use game_core::data::{BuffStat, MobDef};

use crate::prelude::*;

pub(crate) fn side_code(side: Side) -> u8 {
    match side {
        Side::Player => 0,
        Side::Mob => 1,
    }
}

pub(crate) fn result_code(r: BattleResult) -> u8 {
    match r {
        BattleResult::Lost => 0,
        BattleResult::Won => 1,
        BattleResult::Fled => 2,
    }
}

pub(crate) fn stat_code(s: BuffStat) -> u8 {
    match s {
        BuffStat::Attack => 0,
        BuffStat::Defense => 1,
        BuffStat::Evasion => 2,
    }
}

/// Số nước còn tác dụng gồm cả nước sắp tới.
pub(crate) fn fighter(w: Writer, b: &Battle, side: Side) -> Writer {
    let f: &Fighter = match side {
        Side::Player => &b.player,
        Side::Mob => &b.mob,
    };
    let fx: Vec<_> = b.effects.iter().filter(|e| e.side == side).collect();
    let w = w
        .u32(f.hp)
        .u32(f.max_hp)
        .u32(f.mp)
        .u32(f.max_mp)
        .u32(f.rage)
        .u8(fx.len() as u8);
    fx.iter().fold(w, |w, e| {
        w.u32(e.skill)
            .u8(stat_code(e.stat))
            .u8((e.amount < 0) as u8)
            .u32(e.amount.unsigned_abs().min(u32::MAX as u64) as u32)
            .u8(e.left)
    })
}

pub(crate) fn fighters(w: Writer, b: &Battle) -> Writer {
    fighter(fighter(w, b, Side::Player), b, Side::Mob)
}

pub(crate) fn board(w: Writer, b: &game_core::match3::Board) -> Writer {
    b.to_bytes().iter().fold(w, |w, &v| w.u8(v))
}

/// Boss thế giới: trạng thái 0 khi đang mở, 2 khi chưa xuất hiện, đã chết hay đã tẩu thoát.
/// Các con có ở khu `(map, zone)` và cấp map của châu khi là khu Công thành.
/// 12 châu: khu Công thành (khu từ `zones::ZONES` trở lên ở bản đồ của châu) chỉ có quái thủ thành, mang cấp map của
/// châu; khu thường không có quái thủ thành (docs/rules/clan.md#12-châu).
fn mobs_here(
    cat: &game_core::data::Catalog,
    map: u16,
    zone: u8,
) -> (Vec<(&game_core::data::SpawnDef, &MobDef)>, Option<u16>) {
    let siege = &cat.clan_siege;
    let chau_level = siege
        .chau_of_map(map)
        .filter(|_| siege.enabled() && game_core::zones::is_siege_zone(zone))
        .map(|c| c.level);
    let here = cat
        .spawns
        .iter()
        .filter(|s| s.map == map)
        .filter(|s| siege.is_guard(s.mob) == chau_level.is_some())
        .filter_map(|s| Some((s, cat.mob(s.mob)?)))
        .collect();
    (here, chau_level)
}

/// MobBosses (s2c 32): mã các loại quái boss trong các con của Mobs cùng khu, mỗi mã một lần, theo thứ tự gặp.
pub(crate) fn mob_bosses_body(shared: &Shared, map: u16, zone: u8) -> Vec<u8> {
    let cat = &shared.cat();
    let (here, _) = mobs_here(cat, map, zone);
    let mut ids: Vec<u32> = Vec::new();
    for (_, m) in here {
        if m.boss && !ids.contains(&m.id) {
            ids.push(m.id);
        }
    }
    let mut body = Writer::new().u16(ids.len() as u16);
    for id in ids {
        body = body.u32(id);
    }
    body.into_bytes()
}

pub(crate) fn mobs_body(shared: &Shared, map: u16, zone: u8) -> Vec<u8> {
    let cat = &shared.cat();
    let now = Instant::now();
    let now_ms = common::time::now_ms();
    let (here, chau_level) = mobs_here(cat, map, zone);
    let mut body = Writer::new().u16(here.len() as u16);
    for (s, m) in here {
        // Boss bản đồ đứng ở chỗ của lần xuất hiện này (bốc trong `spots` của [[map_boss]]).
        let (x, y) = shared
            .map_bosses
            .lock()
            .unwrap_or_else(|e| e.into_inner())
            .position(s.id, zone)
            .unwrap_or((s.x, s.y));
        body = body
            .u32(s.id)
            .u32(m.id)
            .str(&m.name)
            .u16(chau_level.unwrap_or(m.level))
            .u8(m.element)
            .u32(m.sprite)
            .u16(x)
            .u16(y)
            .u8(if MapBosses::is_map_boss(cat, s.id) {
                // Boss bản đồ: có con ở khu này thì đánh được (nhiều người cùng lúc), không thì như đang chờ xuất hiện.
                match shared
                    .map_bosses
                    .lock()
                    .unwrap_or_else(|e| e.into_inner())
                    .alive(s.id, zone)
                {
                    Some(_) => 0,
                    None => 2,
                }
            } else {
                match shared.bosses.get(s.id) {
                    Some(mut pool) => {
                        pool.advance(now_ms);
                        if pool.phase == Phase::Open {
                            0
                        } else {
                            2
                        }
                    }
                    None => shared.mobs.state(s.id, zone, now).code(),
                }
            });
    }
    body.into_bytes()
}

/// Kiểu trận cuối BattleStart: byte thứ hai của `s2c/22` gốc (docs/app/battle-screen.md#hết-giờ-lượt). 1 là trận tính giờ
/// (Bạch Hổ của game gốc; bản làm lại thêm quái Luyện Ngục): byte giây lượt của BattleStart là giây tới đòn đầu của quái.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub(crate) enum Kind {
    Normal = 0,
    Timed = 1,
    /// Người xem trận khiêu chiến (WatchStart; game gốc: byte 1 = 9 của `s2c/22` khi xem, DT1): client không nhận nước,
    /// nút "Thoát" (docs/app/battle-screen.md#nút-trong-trận-comgtsqad).
    Watch = 9,
}

pub(crate) fn start_body(
    spawn_id: u32,
    mob: &MobDef,
    battle: &Battle,
    turn_secs: u8,
    kind: Kind,
) -> Vec<u8> {
    let body = Writer::new()
        .u32(spawn_id)
        .u32(mob.id)
        .str(&mob.name)
        .u16(mob.level)
        .u8(mob.element)
        .u32(mob.sprite);
    let body = fighters(body, battle)
        .u8(turn_secs)
        .u8(side_code(battle.turn));
    board(body, &battle.board).u8(kind as u8).into_bytes()
}

/// Bảy số viên đã ăn theo thứ tự kiếm, tim, âm dương, đào, giọt, sao, vàng. `seq`: số thứ tự gói của trận
/// (docs/app/battle-screen.md#số-thứ-tự-gói-trận), client gửi lại trong nước kế tiếp.
pub(crate) fn turn_body(t: &Turn, b: &Battle, seq: u32) -> Vec<u8> {
    let mut w = Writer::new()
        .u8(side_code(t.side))
        .u8(t.mv.r1 as u8)
        .u8(t.mv.c1 as u8)
        .u8(t.mv.r2 as u8)
        .u8(t.mv.c2 as u8)
        .u16(t.spawns.len() as u16);
    w = t.spawns.iter().fold(w, |w, &v| w.u8(v as u8));
    w = t.cleared.iter().fold(w, |w, &n| w.u16(n as u16));
    w = w
        // Sát thương của đòn chưa chặn bằng máu còn lại (số nổi, như game gốc); máu thật nằm trong `fighters`.
        .u32(t.hit)
        // 1 hụt, 2 cản đòn (thú cưng; client cũ đọc khác 0 là hụt).
        .u8(if t.blocked { 2 } else { t.missed as u8 })
        .u8(t.crit as u8)
        .u8(t.doubled as u8)
        .u32(t.heal)
        .u32(t.mana)
        .u8(t.extra_turns)
        // Đối thủ của bên đi vừa hồi sinh: client hiện chữ "Hồi sinh" (docs/rules/battle.md#hồi-sinh).
        .u8(t.revived as u8);
    w = fighters(w, b);
    w = w.u8(if b.result.is_some() {
        255
    } else {
        side_code(b.turn)
    });
    w = match &t.reshuffled {
        Some(nb) => board(w.u8(1), nb),
        None => w.u8(0),
    };
    w.u32(t.crc).u32(seq).into_bytes()
}

/// Số viên đã ăn gồm viên bị phá và viên rơi theo chuỗi.
pub(crate) fn cast_body(
    side: Side,
    k: &SkillUse,
    name: &str,
    level: u8,
    c: &Cast,
    b: &Battle,
    seq: u32,
) -> Vec<u8> {
    let mode = match (c.fire, c.cells.is_empty()) {
        (true, _) => 2,
        (false, false) => 1,
        (false, true) => 0,
    };
    let mut w = Writer::new()
        .u8(side_code(side))
        .u32(k.id)
        .str(name)
        .u8(level)
        .u32(k.mp)
        .u8(mode)
        .u16(c.cells.len() as u16);
    w = c.cells.iter().fold(w, |w, &i| w.u8(i));
    w = w.u16(c.spawns.len() as u16);
    w = c.spawns.iter().fold(w, |w, &v| w.u8(v as u8));
    w = c.cleared.iter().fold(w, |w, &n| w.u16(n as u16));
    w = w
        .u32(c.hit)
        .u8(c.missed as u8)
        .u8(c.crit as u8)
        .u8(c.doubled as u8)
        .u32(c.heal)
        .u32(c.mana)
        .u8(c.extra_turns)
        .u32(c.drained)
        .u32(c.sapped)
        .u8(c.weakened as u8)
        .u8(c.revived as u8);
    w = fighters(w, b);
    w = w.u8(if b.result.is_some() {
        255
    } else {
        side_code(b.turn)
    });
    w = match &c.reshuffled {
        Some(nb) => board(w.u8(1), nb),
        None => w.u8(0),
    };
    w.u32(c.crc).u32(seq).into_bytes()
}

pub(crate) fn end_body(
    cat: &Catalog,
    result: BattleResult,
    rewards: &Rewards,
    drops: &[game_core::ground::Drop],
) -> Vec<u8> {
    let mut body = Writer::new()
        .u8(result_code(result))
        .u64(rewards.exp)
        .u64(rewards.xu)
        .u8(drops.len() as u8);
    for d in drops {
        let qty = d.qty.min(u16::MAX as u32) as u16;
        body = body
            .u32(d.item_id)
            .str(&crate::text::item_name(cat, d.item_id))
            .u16(qty);
    }
    body.u64(rewards.gold_bar).into_bytes()
}

pub(crate) fn item_body(item: u32, name: &str, hp: u32, mp: u32, b: &Battle, seq: u32) -> Vec<u8> {
    let body = Writer::new()
        .u8(side_code(Side::Player))
        .u32(item)
        .str(name)
        .u32(hp)
        .u32(mp);
    fighter(body, b, Side::Player).u32(seq).into_bytes()
}

/// BattleBlow: đòn theo đồng hồ của quái trong trận tính giờ (`next_secs` 0 khi hết trận).
pub(crate) fn blow_body(blow: &Blow, b: &Battle, next_secs: u32) -> Vec<u8> {
    let w = Writer::new()
        .u32(blow.hit)
        .u8(if blow.blocked { 2 } else { blow.missed as u8 })
        .u8(blow.crit as u8);
    let next = if b.result.is_some() {
        255
    } else {
        side_code(b.turn)
    };
    fighters(w, b)
        .u8(next)
        .u16(next_secs.min(u16::MAX as u32) as u16)
        .u8(blow.revived as u8)
        .into_bytes()
}

pub(crate) fn skip_body(side: Side, seq: u32) -> Vec<u8> {
    Writer::new().u8(side_code(side)).u32(seq).into_bytes()
}

pub mod client {
    use super::*;

    /// BattleItem: `(bên, mã vật phẩm, tên, HP hồi, nội lực hồi, chỉ số người chơi sau đó, số thứ tự gói)`.
    pub type BattleItem = (u8, u32, String, u32, u32, FighterInfo, u32);

    pub fn battle_item(payload: &[u8]) -> Option<BattleItem> {
        let mut rd = Reader::new(payload);
        let v = (
            rd.u8()?,
            rd.u32()?,
            rd.str()?,
            rd.u32()?,
            rd.u32()?,
            read_fighter(&mut rd)?,
            rd.u32()?,
        );
        rd.done().then_some(v)
    }

    /// BattleBlow: `(sát thương, hụt, chí mạng, người chơi, quái, lượt sau, giây tới đòn kế, người chơi vừa hồi sinh)`.
    pub type BattleBlow = (u32, u8, bool, FighterInfo, FighterInfo, u8, u16, bool);

    pub fn battle_blow(payload: &[u8]) -> Option<BattleBlow> {
        let mut rd = Reader::new(payload);
        let v = (
            rd.u32()?,
            rd.u8()?,
            rd.u8()? == 1,
            read_fighter(&mut rd)?,
            read_fighter(&mut rd)?,
            rd.u8()?,
            rd.u16()?,
            rd.u8()? == 1,
        );
        rd.done().then_some(v)
    }

    /// BattleSkip: `(bên mất lượt, số thứ tự gói)`.
    pub fn battle_skip(payload: &[u8]) -> Option<(u8, u32)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u8()?, rd.u32()?);
        rd.done().then_some(v)
    }

    /// Số thứ tự gói (4 byte cuối) của BattleTurn, BattleCast, BattleItem, BattleSkip; gói khác: None.
    pub fn battle_seq(opcode: u16, payload: &[u8]) -> Option<u32> {
        let tail = payload.len().checked_sub(4)?;
        matches!(
            opcode,
            s2c::BATTLE_TURN | s2c::BATTLE_CAST | s2c::BATTLE_ITEM | s2c::BATTLE_SKIP
        )
        .then(|| u32::from_be_bytes(payload[tail..].try_into().unwrap()))
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct CastInfo {
        pub side: u8,
        pub skill: u32,
        pub name: String,
        pub level: u8,
        pub mp: u32,
        /// 0 không đụng bàn, 1 phá ô, 2 biến thành kiếm lửa.
        pub mode: u8,
        pub cells: Vec<u8>,
        pub spawns: Vec<i16>,
        pub cleared: [u16; 7],
        pub damage: u32,
        pub missed: bool,
        pub crit: bool,
        pub doubled: bool,
        pub heal: u32,
        pub mana: u32,
        pub extra_turns: u8,
        /// HP hút được (đã cộng vào HP người dùng, không gồm trong `heal`).
        pub drained: u32,
        pub sapped: u32,
        pub weakened: bool,
        /// Đối thủ của bên dùng kỹ năng vừa hồi sinh.
        pub revived: bool,
        pub player: FighterInfo,
        pub foe: FighterInfo,
        /// Lượt sau: 0 người chơi, 1 quái, 255 hết trận.
        pub next: u8,
        pub reshuffled: Option<game_core::match3::Board>,
        pub crc: u32,
        pub seq: u32,
    }

    pub fn battle_cast(payload: &[u8]) -> Option<CastInfo> {
        let mut rd = Reader::new(payload);
        let (side, skill, name, level, mp, mode) = (
            rd.u8()?,
            rd.u32()?,
            rd.str()?,
            rd.u8()?,
            rd.u32()?,
            rd.u8()?,
        );
        let cells = rd.list_u16(|rd| rd.u8())?;
        let spawns = rd.list_u16(|rd| rd.u8().map(|v| v as i8 as i16))?;
        let mut cleared = [0u16; 7];
        for c in cleared.iter_mut() {
            *c = rd.u16()?;
        }
        let v = CastInfo {
            side,
            skill,
            name,
            level,
            mp,
            mode,
            cells,
            spawns,
            cleared,
            damage: rd.u32()?,
            missed: rd.u8()? == 1,
            crit: rd.u8()? == 1,
            doubled: rd.u8()? == 1,
            heal: rd.u32()?,
            mana: rd.u32()?,
            extra_turns: rd.u8()?,
            drained: rd.u32()?,
            sapped: rd.u32()?,
            weakened: rd.u8()? == 1,
            revived: rd.u8()? == 1,
            player: read_fighter(&mut rd)?,
            foe: read_fighter(&mut rd)?,
            next: rd.u8()?,
            reshuffled: if rd.u8()? == 1 {
                Some(read_board(&mut rd)?)
            } else {
                None
            },
            crc: rd.u32()?,
            seq: rd.u32()?,
        };
        rd.done().then_some(v)
    }

    /// Phá ô (`mode` 1) hay biến thành kiếm lửa (`mode` 2), rồi rơi viên mới; `true` nếu CRC khớp.
    pub fn replay_cast(board: &mut game_core::match3::Board, c: &CastInfo) -> bool {
        use game_core::match3::{destroy, piece, settle, ListRefill};
        let mut refill = ListRefill {
            list: &c.spawns,
            used: 0,
        };
        let cells: Vec<usize> = c.cells.iter().map(|&i| i as usize).collect();
        match c.mode {
            1 => {
                destroy(board, &cells, Some(&mut refill));
            }
            2 => {
                for &i in &cells {
                    if i < board.cells.len() {
                        board.cells[i] = piece::FIRE_SWORD;
                    }
                }
                settle(board, Some(&mut refill));
            }
            _ => {}
        }
        if let Some(b) = &c.reshuffled {
            *board = b.clone();
        }
        board.crc32() == c.crc
    }

    pub fn challenge(spawn: u32) -> Vec<u8> {
        spawn.to_be_bytes().to_vec()
    }

    /// BattleMove: `u8 r1, c1, r2, c2, u32 seq` (số thứ tự của gói trận mới nhất client nhận).
    pub fn battle_move(m: &game_core::match3::Move, seq: u32) -> Vec<u8> {
        let mut v = vec![m.r1 as u8, m.c1 as u8, m.r2 as u8, m.c2 as u8];
        v.extend(seq.to_be_bytes());
        v
    }

    /// BattleSkill: `u32 mã kỹ năng, u32 seq`.
    pub fn battle_skill(skill: u32, seq: u32) -> Vec<u8> {
        let mut v = skill.to_be_bytes().to_vec();
        v.extend(seq.to_be_bytes());
        v
    }

    /// UseItem trong trận: `u8 ô túi, u32 seq`.
    pub fn battle_use_item(slot: u8, seq: u32) -> Vec<u8> {
        let mut v = vec![slot];
        v.extend(seq.to_be_bytes());
        v
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct MobRow {
        pub spawn: u32,
        pub mob: u32,
        pub name: String,
        pub level: u16,
        pub element: u8,
        pub sprite: u32,
        pub x: u16,
        pub y: u16,
        /// 0 sẵn sàng, 1 đang bị đánh, 2 chưa hồi sinh.
        pub state: u8,
    }

    pub fn mobs(payload: &[u8]) -> Option<Vec<MobRow>> {
        let mut rd = Reader::new(payload);
        let rows = rd.list_u16(|rd| {
            Some(MobRow {
                spawn: rd.u32()?,
                mob: rd.u32()?,
                name: rd.str()?,
                level: rd.u16()?,
                element: rd.u8()?,
                sprite: rd.u32()?,
                x: rd.u16()?,
                y: rd.u16()?,
                state: rd.u8()?,
            })
        })?;
        rd.done().then_some(rows)
    }

    #[derive(Debug, Clone, Copy, PartialEq, Eq)]
    pub struct EffectInfo {
        pub skill: u32,
        /// 0 Tấn công, 1 P.Thủ, 2 Né tránh.
        pub stat: u8,
        pub amount: i64,
        /// Số nước còn tác dụng, kể cả nước sắp tới (đếm nước của cả hai bên).
        pub left: u8,
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct FighterInfo {
        pub hp: u32,
        pub max_hp: u32,
        pub mp: u32,
        pub max_mp: u32,
        pub rage: u32,
        pub effects: Vec<EffectInfo>,
    }

    fn read_fighter(rd: &mut Reader) -> Option<FighterInfo> {
        let (hp, max_hp, mp, max_mp, rage) =
            (rd.u32()?, rd.u32()?, rd.u32()?, rd.u32()?, rd.u32()?);
        let effects = rd.list_u8(|rd| {
            let (skill, stat, down, amount, left) =
                (rd.u32()?, rd.u8()?, rd.u8()?, rd.u32()?, rd.u8()?);
            let amount = amount as i64;
            Some(EffectInfo {
                skill,
                stat,
                amount: if down == 1 { -amount } else { amount },
                left,
            })
        })?;
        Some(FighterInfo {
            hp,
            max_hp,
            mp,
            max_mp,
            rage,
            effects,
        })
    }

    fn read_board(rd: &mut Reader) -> Option<game_core::match3::Board> {
        let mut b = game_core::match3::Board::empty();
        // Mã viên đều nhỏ hơn 128; 255 là ô trống (-1).
        for v in b.cells.iter_mut() {
            *v = rd.u8()? as i8 as i16;
        }
        Some(b)
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct BattleStart {
        pub spawn: u32,
        pub mob: u32,
        pub name: String,
        pub level: u16,
        pub element: u8,
        pub sprite: u32,
        pub player: FighterInfo,
        pub foe: FighterInfo,
        pub turn_secs: u8,
        /// 0 người chơi đi trước, 1 quái.
        pub first: u8,
        pub board: game_core::match3::Board,
        /// Kiểu trận (docs/app/battle-screen.md#hết-giờ-lượt).
        pub kind: u8,
    }

    pub fn battle_start(payload: &[u8]) -> Option<BattleStart> {
        let mut rd = Reader::new(payload);
        let v = BattleStart {
            spawn: rd.u32()?,
            mob: rd.u32()?,
            name: rd.str()?,
            level: rd.u16()?,
            element: rd.u8()?,
            sprite: rd.u32()?,
            player: read_fighter(&mut rd)?,
            foe: read_fighter(&mut rd)?,
            turn_secs: rd.u8()?,
            first: rd.u8()?,
            board: read_board(&mut rd)?,
            kind: rd.u8()?,
        };
        rd.done().then_some(v)
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct TurnInfo {
        /// 0 người chơi, 1 quái.
        pub side: u8,
        pub mv: game_core::match3::Move,
        pub spawns: Vec<i16>,
        pub cleared: [u16; 7],
        pub damage: u32,
        pub missed: bool,
        pub crit: bool,
        pub doubled: bool,
        pub heal: u32,
        pub mana: u32,
        pub extra_turns: u8,
        /// Đối thủ của bên đi vừa hồi sinh.
        pub revived: bool,
        pub player: FighterInfo,
        pub foe: FighterInfo,
        /// Lượt sau: 0 người chơi, 1 quái, 255 hết trận.
        pub next: u8,
        pub reshuffled: Option<game_core::match3::Board>,
        pub crc: u32,
        pub seq: u32,
    }

    pub fn battle_turn(payload: &[u8]) -> Option<TurnInfo> {
        let mut rd = Reader::new(payload);
        let side = rd.u8()?;
        let (r1, c1, r2, c2) = (rd.u8()?, rd.u8()?, rd.u8()?, rd.u8()?);
        let spawns = rd.list_u16(|rd| rd.u8().map(|v| v as i8 as i16))?;
        let mut cleared = [0u16; 7];
        for c in cleared.iter_mut() {
            *c = rd.u16()?;
        }
        let v = TurnInfo {
            side,
            mv: game_core::match3::Move::new(r1 as usize, c1 as usize, r2 as usize, c2 as usize),
            spawns,
            cleared,
            damage: rd.u32()?,
            missed: rd.u8()? == 1,
            crit: rd.u8()? == 1,
            doubled: rd.u8()? == 1,
            heal: rd.u32()?,
            mana: rd.u32()?,
            extra_turns: rd.u8()?,
            revived: rd.u8()? == 1,
            player: read_fighter(&mut rd)?,
            foe: read_fighter(&mut rd)?,
            next: rd.u8()?,
            reshuffled: if rd.u8()? == 1 {
                Some(read_board(&mut rd)?)
            } else {
                None
            },
            crc: rd.u32()?,
            seq: rd.u32()?,
        };
        rd.done().then_some(v)
    }

    pub fn replay(board: &mut game_core::match3::Board, t: &TurnInfo) -> bool {
        use game_core::match3::{settle, ListRefill};
        board.swap(&t.mv);
        let mut refill = ListRefill {
            list: &t.spawns,
            used: 0,
        };
        settle(board, Some(&mut refill));
        if let Some(b) = &t.reshuffled {
            *board = b.clone();
        }
        board.crc32() == t.crc
    }

    /// BattleEnd: `(kết quả 0 thua / 1 thắng / 2 bỏ chạy, EXP, Xu, [(mã, tên, số lượng)])`; điểm thanh vàng ở cuối gói
    /// đọc bằng [`battle_end_gold`].
    pub type BattleEnd = (u8, u64, u64, Vec<(u32, String, u16)>);

    pub fn battle_end(payload: &[u8]) -> Option<BattleEnd> {
        end(payload).map(|(e, _)| e)
    }

    /// Điểm thanh vàng của BattleEnd (giao thức 15; 0 khi thua, bỏ chạy, trận với người).
    pub fn battle_end_gold(payload: &[u8]) -> Option<u64> {
        end(payload).map(|(_, gold)| gold)
    }

    fn end(payload: &[u8]) -> Option<(BattleEnd, u64)> {
        let mut rd = Reader::new(payload);
        let (result, exp, xu) = (rd.u8()?, rd.u64()?, rd.u64()?);
        let items = rd.list_u8(|rd| Some((rd.u32()?, rd.str()?, rd.u16()?)))?;
        let gold = rd.u64()?;
        rd.done().then_some(((result, exp, xu, items), gold))
    }
}

#[cfg(test)]
mod tests;
