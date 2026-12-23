//! Tranh Bá Sứ Quân (docs/rules/clan.md#tranh-bá-sứ-quân): mỗi tuần một buổi ở chiến trường riêng chia khu. Giai đoạn 1
//! cả khu đánh Đại Thú Vương máu chung, sát thương cộng cho sứ quân của người đánh; giai đoạn 2 (Tàn Sát) bấm Khiêu chiến
//! người khác sứ quân là vào trận ngay, thắng cộng điểm PK và Liên Trảm. Hết giờ chốt hai bảng sứ quân (Sát Thương Boss,
//! Chiến PK), mỗi thành viên đủ điều kiện của sứ quân có hạng nhận thư quà theo hạng.
//!
//! Luật thuần ở đây: lịch và giai đoạn, chia khu, điểm, xếp hạng, ai được quà, thư. Sổ của buổi đang chạy là [`WarBook`]
//! (server giữ trong bộ nhớ, ghi database qua `ClanWarStore` để khởi động lại giữa buổi không mất điểm).

use std::collections::{BTreeMap, BTreeSet};

use serde::{Deserialize, Serialize};

use crate::action::Translate;
use crate::arena::ranked::week_of;
use crate::common::time::DAY_MS;
use crate::data::Catalog;
use crate::mail::{MailItem, MailText, NewMail};
use crate::zones::ZonesError;

mod config;
mod messages;

pub use config::{problems, RankPrize, StreakStep, WarRules, WarTier, RANK_MAX, ZONES_MAX};
pub use messages::{ClanWarError, ClanWarLabel, ClanWarMail, ClanWarNotice, ClanWarSay};

/// Giai đoạn của buổi (gói ClanWarState).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
pub enum WarPhase {
    /// Tắt, hay chưa tới giờ mở cửa của tuần.
    Closed = 0,
    /// Mở cửa, chưa bắt đầu (vào đứng chờ).
    Open = 1,
    /// Giai đoạn 1: Săn Boss.
    Boss = 2,
    /// Giai đoạn 2: Tàn Sát.
    Slaughter = 3,
    /// Buổi tuần này đã hết giờ.
    Over = 4,
}

impl WarPhase {
    pub fn id(self) -> u8 {
        self as u8
    }
}

impl WarRules {
    /// Giai đoạn lúc `now`.
    pub fn phase(&self, now: u64) -> WarPhase {
        if !self.enabled {
            return WarPhase::Closed;
        }
        let week = week_of(now);
        if now >= self.end_at(week) {
            WarPhase::Over
        } else if now >= self.switch_at(week) {
            WarPhase::Slaughter
        } else if now >= self.start_at(week) {
            WarPhase::Boss
        } else if now >= self.open_at(week) {
            WarPhase::Open
        } else {
            WarPhase::Closed
        }
    }

    /// Lúc giai đoạn hiện tại hết (ms): Closed / Over là lúc mở cửa kế tiếp.
    pub fn phase_end(&self, now: u64) -> u64 {
        let week = week_of(now);
        match self.phase(now) {
            WarPhase::Closed if now < self.open_at(week) => self.open_at(week),
            WarPhase::Closed | WarPhase::Over => self.open_at(week + 1),
            WarPhase::Open => self.start_at(week),
            WarPhase::Boss => self.switch_at(week),
            WarPhase::Slaughter => self.end_at(week),
        }
    }

    /// Đang nhận người vào: từ giờ mở cửa tới trước `entry_end_minute`.
    pub fn entry_open(&self, now: u64) -> bool {
        let week = week_of(now);
        self.enabled && now >= self.open_at(week) && now < self.entry_end_at(week)
    }

    /// Boss ra (giai đoạn 1).
    pub fn boss_on(&self, now: u64) -> bool {
        self.phase(now) == WarPhase::Boss
    }

    /// Khiêu chiến mở trận ngay (giai đoạn 2).
    pub fn slaughter(&self, now: u64) -> bool {
        self.phase(now) == WarPhase::Slaughter
    }

    /// Còn được ở chiến trường (mở cửa tới hết giờ).
    pub fn running(&self, now: u64) -> bool {
        matches!(
            self.phase(now),
            WarPhase::Open | WarPhase::Boss | WarPhase::Slaughter
        )
    }

    /// Định nghĩa boss bản đồ của Đại Thú Vương (máu chung mỗi khu `0..zones`) cho `boss::MapBosses`.
    pub fn boss_def(&self) -> crate::boss::MapBossDef {
        crate::boss::MapBossDef::plain(
            self.boss_spawn,
            self.boss_hp,
            (0..self.zones.min(ZONES_MAX)).collect(),
            self.boss_respawn_secs,
            self.boss_spots.clone(),
        )
    }

    /// Điểm Liên Trảm của trận thắng liên tiếp thứ `streak`.
    pub fn streak_points(&self, streak: u16) -> u32 {
        self.streak_bonus
            .iter()
            .rev()
            .find(|s| s.from <= streak)
            .map_or(0, |s| s.points)
    }
}

/// Người chơi ở một khu chiến trường lúc chọn khu: tổng số người (kể cả chỗ đang giữ) và số người của sứ quân mình.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct ZoneLoad {
    pub total: u16,
    pub clan: u16,
}

/// Chọn khu khi vào: khu cũ (`prev`) nếu còn chỗ cho mình, không thì bốc (`roll`) một khu còn chỗ và sứ quân mình chưa đủ
/// `clan_zone_max`. `loads[z]` không tính chính mình.
pub fn pick_zone(
    r: &WarRules,
    loads: &[ZoneLoad],
    prev: Option<u8>,
    roll: u64,
) -> Result<u8, ZonesError> {
    let zones = (r.zones.min(ZONES_MAX) as usize).min(loads.len());
    let fits = |l: &ZoneLoad| l.total < r.zone_max as u16 && l.clan < r.clan_zone_max as u16;
    if let Some(z) = prev.filter(|&z| (z as usize) < zones) {
        if fits(&loads[z as usize]) {
            return Ok(z);
        }
    }
    let open: Vec<u8> = (0..zones)
        .filter(|&z| fits(&loads[z]))
        .map(|z| z as u8)
        .collect();
    if open.is_empty() {
        return Err(
            if loads[..zones].iter().any(|l| l.total < r.zone_max as u16) {
                ZonesError::WarClanFull
            } else {
                ZonesError::WarFull
            },
        );
    }
    Ok(open[(roll % open.len() as u64) as usize])
}

/// Vì sao trận thắng không tính điểm.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum NoPoints {
    /// Đã thắng đối thủ này `same_foe_max` trận.
    SameFoe,
    /// Hai người cùng máy.
    SameDevice,
    /// Người thua bỏ chạy, rớt mạng hay treo máy trước `min_turns_for_points` lượt.
    EarlyExit,
}

impl NoPoints {
    /// Lý do ghi lịch sử (`history::clan_war_fight`).
    pub fn key(self) -> &'static str {
        match self {
            NoPoints::SameFoe => "same_foe",
            NoPoints::SameDevice => "same_device",
            NoPoints::EarlyExit => "early_exit",
        }
    }
}

/// Trận Tàn Sát hết thế nào (cho điểm, `score_win`).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum WarEnd {
    /// Người thua bị hạ trên bàn cờ.
    Beaten,
    /// Người thua bỏ chạy, rớt mạng hay lỡ đủ lượt; `turns` là số lượt cả hai bên cùng đã đi (nước, kỹ năng; không tính
    /// lượt lỡ) lúc đó.
    GaveUp { turns: u16 },
}

impl WarEnd {
    /// Người thua bỏ trận sớm: chưa đủ `min_turns_for_points` lượt (0 = không xét).
    pub fn early(self, r: &WarRules) -> bool {
        match self {
            WarEnd::Beaten => false,
            WarEnd::GaveUp { turns } => turns < r.min_turns_for_points,
        }
    }
}

/// Điểm của một trận thắng (`score_win`).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct WinScore {
    /// Tổng điểm (0 khi không tính).
    pub points: u32,
    /// Phần Liên Trảm, phần Chấm Dứt Liên Trảm trong `points`.
    pub streak_bonus: u32,
    pub end_bonus: u32,
    /// Chuỗi của người thắng, người thua sau trận.
    pub streak: u16,
    pub loser_streak: u16,
    /// `Some`: trận không tính điểm, chuỗi người thắng không đổi; chuỗi người thua không đổi (`SameFoe`, `SameDevice`)
    /// hay về 0 (`EarlyExit`: bỏ trận vẫn là thua, không giữ chuỗi bằng cách bỏ chạy; server cũng không cho miễn PK).
    pub void: Option<NoPoints>,
}

/// Điểm trận thắng: người thắng đang có chuỗi `streak`, người thua `loser_streak`; `beaten` là số trận người thắng đã
/// thắng người thua trong buổi (trước trận này); `end` trận hết thế nào.
pub fn score_win(
    r: &WarRules,
    streak: u16,
    loser_streak: u16,
    beaten: u32,
    same_device: bool,
    end: WarEnd,
) -> WinScore {
    let void = if end.early(r) {
        Some(NoPoints::EarlyExit)
    } else if same_device && !r.same_device_points {
        Some(NoPoints::SameDevice)
    } else if beaten >= r.same_foe_max {
        Some(NoPoints::SameFoe)
    } else {
        None
    };
    if let Some(v) = void {
        return WinScore {
            points: 0,
            streak_bonus: 0,
            end_bonus: 0,
            streak,
            loser_streak: if v == NoPoints::EarlyExit {
                0
            } else {
                loser_streak
            },
            void,
        };
    }
    let streak = streak.saturating_add(1);
    let streak_bonus = r.streak_points(streak);
    let end_bonus = if loser_streak >= r.end_streak_min {
        r.end_streak_points
    } else {
        0
    };
    WinScore {
        points: r
            .win_points
            .saturating_add(streak_bonus)
            .saturating_add(end_bonus),
        streak_bonus,
        end_bonus,
        streak,
        loser_streak: 0,
        void: None,
    }
}

/// Chuỗi này báo kênh chiến trường.
pub fn announces(r: &WarRules, streak: u16) -> bool {
    r.announce_every > 0 && streak > 0 && streak.is_multiple_of(r.announce_every)
}

/// Một người trong buổi (lưu database theo tuần).
#[derive(Debug, Clone, Default, PartialEq, Eq, Serialize, Deserialize)]
pub struct WarPerson {
    pub character: i64,
    /// Sứ quân lúc có điểm gần nhất.
    pub clan: u32,
    pub name: String,
    pub points: u32,
    pub damage: u64,
    pub streak: u16,
    pub best_streak: u16,
    pub wins: u32,
    pub losses: u32,
    /// Số trận đã thắng từng đối thủ.
    pub beaten: BTreeMap<i64, u32>,
    /// Khu đã vào (vào lại về khu này nếu còn chỗ).
    pub zone: Option<u8>,
}

/// Một sứ quân trong buổi.
#[derive(Debug, Clone, Default, PartialEq, Eq, Serialize, Deserialize)]
pub struct WarClan {
    pub clan: u32,
    pub name: String,
    pub flag: u8,
    pub damage: u64,
    /// Lúc đạt số sát thương / điểm hiện tại (bằng nhau thì ai đạt trước xếp trên).
    pub damage_at: u64,
    pub points: u32,
    pub points_at: u64,
    /// Thành viên đủ điều kiện nhận quà (mã, tên) chụp lần gần nhất trong tuần của buổi ([`WarBook::refresh_eligible`]):
    /// chốt sau khi sứ quân đã sang tuần mới (quân công tuần về 0) thì gửi quà theo bản chụp này.
    #[serde(default)]
    pub eligible: Vec<(i64, String)>,
}

/// Sứ quân của một người lúc có điểm: mã, tên, cờ.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ClanTag {
    pub id: u32,
    pub name: String,
    pub flag: u8,
}

/// Hai bảng.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
pub enum Board {
    Boss = 0,
    Pk = 1,
}

impl Board {
    pub const ALL: [Board; 2] = [Board::Boss, Board::Pk];

    pub fn id(self) -> u8 {
        self as u8
    }

    pub fn from_id(id: u8) -> Option<Board> {
        Board::ALL.into_iter().find(|b| b.id() == id)
    }

    pub fn label(self) -> ClanWarLabel {
        match self {
            Board::Boss => ClanWarLabel::BoardBoss,
            Board::Pk => ClanWarLabel::BoardPk,
        }
    }

    pub fn prizes(self, r: &WarRules) -> &[RankPrize] {
        match self {
            Board::Boss => &r.boss_prizes,
            Board::Pk => &r.pk_prizes,
        }
    }
}

/// Một dòng bảng xếp hạng sứ quân.
#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
pub struct BoardRow {
    pub rank: u16,
    pub clan: u32,
    pub name: String,
    pub flag: u8,
    pub value: u64,
    pub at: u64,
}

/// Xếp hạng: chỉ sứ quân có `value` > 0; nhiều trước, bằng nhau thì đạt trước (`at` nhỏ) trước, rồi mã nhỏ trước.
pub fn rank(rows: impl IntoIterator<Item = (u32, String, u8, u64, u64)>) -> Vec<BoardRow> {
    let mut v: Vec<_> = rows.into_iter().filter(|r| r.3 > 0).collect();
    v.sort_by(|a, b| b.3.cmp(&a.3).then(a.4.cmp(&b.4)).then(a.0.cmp(&b.0)));
    v.into_iter()
        .enumerate()
        .map(|(i, (clan, name, flag, value, at))| BoardRow {
            rank: (i + 1).min(u16::MAX as usize) as u16,
            clan,
            name,
            flag,
            value,
            at,
        })
        .collect()
}

/// Kết quả một trận Tàn Sát ([`WarBook::record_win`]).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct WinRecord {
    pub score: WinScore,
    /// Số trận người thắng đã thắng người thua tính tới trận này (kể cả trận không điểm vì cùng máy / cùng đối thủ; trận
    /// người thua bỏ sớm không đếm).
    pub beaten: u32,
}

/// Sổ của buổi tuần `week`: từng người, từng sứ quân; ghi lại phần đã đổi (`take_dirty`).
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct WarBook {
    pub week: i64,
    pub people: BTreeMap<i64, WarPerson>,
    pub clans: BTreeMap<u32, WarClan>,
    dirty_people: BTreeSet<i64>,
    dirty_clans: BTreeSet<u32>,
}

impl WarBook {
    pub fn new(week: i64) -> WarBook {
        WarBook {
            week,
            ..WarBook::default()
        }
    }

    /// Sổ đọc từ database.
    pub fn load(week: i64, people: Vec<WarPerson>, clans: Vec<WarClan>) -> WarBook {
        WarBook {
            week,
            people: people.into_iter().map(|p| (p.character, p)).collect(),
            clans: clans.into_iter().map(|c| (c.clan, c)).collect(),
            ..WarBook::default()
        }
    }

    pub fn person(&self, id: i64) -> Option<&WarPerson> {
        self.people.get(&id)
    }

    /// Nhân vật `id` vừa đổi tên (docs/rules/profile.md): người đã có trong buổi mang tên mới (ghi cùng lần ghi sau).
    pub fn rename(&mut self, id: i64, name: &str) {
        if let Some(p) = self.people.get_mut(&id) {
            p.name = name.to_string();
            self.dirty_people.insert(id);
        }
    }

    fn person_mut(&mut self, id: i64, name: &str, clan: u32) -> &mut WarPerson {
        self.dirty_people.insert(id);
        let p = self.people.entry(id).or_insert_with(|| WarPerson {
            character: id,
            ..WarPerson::default()
        });
        p.name = name.to_string();
        p.clan = clan;
        p
    }

    fn clan_mut(&mut self, tag: &ClanTag) -> &mut WarClan {
        self.dirty_clans.insert(tag.id);
        let c = self.clans.entry(tag.id).or_insert_with(|| WarClan {
            clan: tag.id,
            ..WarClan::default()
        });
        c.name = tag.name.clone();
        c.flag = tag.flag;
        c
    }

    /// Ghi khu đã vào của một người.
    pub fn entered(&mut self, id: i64, name: &str, tag: &ClanTag, zone: u8) {
        self.person_mut(id, name, tag.id).zone = Some(zone);
    }

    /// Cộng sát thương boss cho người và sứ quân.
    pub fn add_damage(&mut self, id: i64, name: &str, tag: &ClanTag, amount: u64, now: u64) {
        if amount == 0 {
            return;
        }
        let p = self.person_mut(id, name, tag.id);
        p.damage = p.damage.saturating_add(amount);
        let c = self.clan_mut(tag);
        c.damage = c.damage.saturating_add(amount);
        c.damage_at = now;
    }

    /// Một trận Tàn Sát: người thắng `(id, tên, sứ quân)` hạ người thua; tính điểm, chuỗi, cộng cho sứ quân người thắng.
    pub fn record_win(
        &mut self,
        r: &WarRules,
        (winner, winner_name, winner_clan): (i64, &str, &ClanTag),
        (loser, loser_name, loser_clan): (i64, &str, &ClanTag),
        same_device: bool,
        end: WarEnd,
        now: u64,
    ) -> WinRecord {
        let streak = self.people.get(&winner).map_or(0, |p| p.streak);
        let loser_streak = self.people.get(&loser).map_or(0, |p| p.streak);
        let beaten = self
            .people
            .get(&winner)
            .and_then(|p| p.beaten.get(&loser).copied())
            .unwrap_or(0);
        let score = score_win(r, streak, loser_streak, beaten, same_device, end);
        let w = self.person_mut(winner, winner_name, winner_clan.id);
        w.wins = w.wins.saturating_add(1);
        // Người thua bỏ trận sớm: không đếm vào `same_foe_max`, không thì bỏ chạy vài lần là các trận thắng thật sau đó
        // với người này cũng hết điểm.
        let beaten = if score.void == Some(NoPoints::EarlyExit) {
            beaten
        } else {
            let n = w.beaten.entry(loser).or_default();
            *n = n.saturating_add(1);
            *n
        };
        w.points = w.points.saturating_add(score.points);
        w.streak = score.streak;
        w.best_streak = w.best_streak.max(w.streak);
        let l = self.person_mut(loser, loser_name, loser_clan.id);
        l.losses = l.losses.saturating_add(1);
        l.streak = score.loser_streak;
        if score.points > 0 {
            let c = self.clan_mut(winner_clan);
            c.points = c.points.saturating_add(score.points);
            c.points_at = now;
        }
        WinRecord { score, beaten }
    }

    /// Người đã tham gia buổi (có sát thương boss hay đã đánh xong một trận Tàn Sát) và sứ quân lúc đó: `(nhân vật, sứ quân)`.
    pub fn participants(&self) -> impl Iterator<Item = (i64, u32)> + '_ {
        self.people
            .values()
            .filter(|p| p.damage > 0 || p.wins > 0 || p.losses > 0)
            .map(|p| (p.character, p.clan))
    }

    pub fn board(&self, board: Board) -> Vec<BoardRow> {
        rank(self.clans.values().map(|c| {
            let (value, at) = match board {
                Board::Boss => (c.damage, c.damage_at),
                Board::Pk => (c.points as u64, c.points_at),
            };
            (c.clan, c.name.clone(), c.flag, value, at)
        }))
    }

    /// Phần đã đổi từ lần gọi trước (server ghi database).
    pub fn take_dirty(&mut self) -> (Vec<WarPerson>, Vec<WarClan>) {
        let people = std::mem::take(&mut self.dirty_people)
            .into_iter()
            .filter_map(|id| self.people.get(&id).cloned())
            .collect();
        let clans = std::mem::take(&mut self.dirty_clans)
            .into_iter()
            .filter_map(|id| self.clans.get(&id).cloned())
            .collect();
        (people, clans)
    }

    /// Khu `id` đang đứng (đổi sau khi thua về chỗ xuất phát hay vào tạm khu khác); chưa có trong sổ thì bỏ qua.
    pub fn set_zone(&mut self, id: i64, zone: u8) {
        if let Some(p) = self.people.get_mut(&id) {
            if p.zone != Some(zone) {
                p.zone = Some(zone);
                self.dirty_people.insert(id);
            }
        }
    }

    /// Đưa lại phần chưa ghi được (lần ghi lỗi): lần sau ghi lại.
    pub fn mark_dirty(&mut self, people: &[WarPerson], clans: &[WarClan]) {
        self.dirty_people.extend(people.iter().map(|p| p.character));
        self.dirty_clans.extend(clans.iter().map(|c| c.clan));
    }

    pub fn is_dirty(&self) -> bool {
        !self.dirty_people.is_empty() || !self.dirty_clans.is_empty()
    }

    /// Chụp lại thành viên đủ điều kiện của mỗi sứ quân trong sổ từ sổ sứ quân `clans`, chỉ khi sứ quân còn và đang giữ quân
    /// công của đúng tuần buổi (sang tuần mới hay đã giải tán thì giữ bản chụp cũ). Sứ quân có bản chụp đổi thì ghi lại.
    pub fn refresh_eligible(&mut self, r: &WarRules, clans: &super::Book) {
        let week = self.week;
        for (id, c) in self.clans.iter_mut() {
            let Some(live) = clans.clan(*id).filter(|l| l.week == week) else {
                continue;
            };
            let now = recipients(r, live, week);
            if now != c.eligible {
                c.eligible = now;
                self.dirty_clans.insert(*id);
            }
        }
    }

    /// Mọi thư quà của bảng `boss`, `pk` (đã xếp hạng) theo bản chụp người đủ điều kiện của từng sứ quân.
    pub fn mails(&self, r: &WarRules, boss: &[BoardRow], pk: &[BoardRow]) -> Vec<WarMail> {
        let mut out = Vec::new();
        for (board, rows) in [(Board::Boss, boss), (Board::Pk, pk)] {
            for row in rows {
                if prize_of(r, board, row.rank).is_none() {
                    continue;
                }
                let Some(c) = self.clans.get(&row.clan) else {
                    continue;
                };
                for (character, name) in &c.eligible {
                    out.push(WarMail {
                        week: self.week,
                        board,
                        rank: row.rank,
                        clan: row.clan,
                        clan_name: row.name.clone(),
                        character: *character,
                        name: name.clone(),
                    });
                }
            }
        }
        out
    }
}

/// Kết quả đã chốt của một tuần (lưu database; BXH tab Tranh Bá đọc tuần gần nhất).
#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
pub struct WarResult {
    pub week: i64,
    pub settled_at: u64,
    pub boss: Vec<BoardRow>,
    pub pk: Vec<BoardRow>,
    /// Đã gửi xong mọi thư quà.
    pub mailed: bool,
    /// Thư quà chụp lúc chốt (người nhận, hạng): gửi theo danh sách này, không đọc lại quân công lúc gửi.
    #[serde(default)]
    pub pending: Vec<WarMail>,
}

impl WarResult {
    pub fn board(&self, board: Board) -> &[BoardRow] {
        match board {
            Board::Boss => &self.boss,
            Board::Pk => &self.pk,
        }
    }
}

/// Thành viên vào sứ quân lúc `joined_at`, quân công tuần `merit` được quà của buổi hết lúc `end_at`: vào trước giờ hết ít
/// nhất `stay_days` ngày và quân công ≥ `min_merit`.
pub fn eligible(r: &WarRules, joined_at: u64, merit: u32, end_at: u64) -> bool {
    joined_at.saturating_add(r.stay_days * DAY_MS) <= end_at && merit >= r.min_merit
}

/// Thành viên của `clan` được quà buổi tuần `week` (quân công của tuần khác tuần sổ sứ quân đang giữ là 0).
pub fn recipients(r: &WarRules, clan: &super::Clan, week: i64) -> Vec<(i64, String)> {
    let end_at = r.end_at(week);
    clan.members
        .iter()
        .filter(|m| {
            let merit = if clan.week == week { m.merit_week } else { 0 };
            eligible(r, m.joined_at, merit, end_at)
        })
        .map(|m| (m.id, m.name.clone()))
        .collect()
}

impl super::Book {
    /// Quân công tham gia Tranh Bá tuần `week` (`[clan_war] join_merit`): mỗi thành viên trong `by_clan` (sứ quân → người đã
    /// tham gia) còn ở sứ quân đó và chưa nhận tuần này được `merit` quân công. Sứ quân đã sang tuần khác thì bỏ qua (quân
    /// công tuần đã về 0, buổi đó hết rồi). Trả kế hoạch ghi và những người vừa được cộng.
    pub fn war_merit(
        &self,
        week: i64,
        merit: u32,
        by_clan: &BTreeMap<u32, Vec<i64>>,
        now: u64,
    ) -> (super::Plan, Vec<i64>) {
        let mut plan = super::Plan::default();
        let mut granted = Vec::new();
        if merit == 0 {
            return (plan, granted);
        }
        for (id, ids) in by_clan {
            let Some(mut c) = self.clan(*id).cloned() else {
                continue;
            };
            c.settle(&self.core, now);
            if c.week != week {
                continue;
            }
            let mut changed = false;
            for m in c.members.iter_mut() {
                if m.war_week == week || !ids.contains(&m.id) {
                    continue;
                }
                m.merit_week = m.merit_week.saturating_add(merit);
                m.merit_total = m.merit_total.saturating_add(merit as u64);
                m.war_week = week;
                granted.push(m.id);
                changed = true;
            }
            if changed {
                plan.save.push(c);
            }
        }
        (plan, granted)
    }
}

/// Quà của hạng `rank` ở bảng `board`; `None` khi không có dòng hay dòng trống.
pub fn prize_of(r: &WarRules, board: Board, rank: u16) -> Option<&RankPrize> {
    board
        .prizes(r)
        .iter()
        .find(|p| p.covers(rank))
        .filter(|p| !p.is_empty())
}

/// Một thư quà: khoá chống gửi hai lần.
#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
pub struct WarMail {
    pub week: i64,
    pub board: Board,
    pub rank: u16,
    pub clan: u32,
    pub clan_name: String,
    pub character: i64,
    pub name: String,
}

impl WarMail {
    pub fn key(&self) -> String {
        format!(
            "clan-war:{}:{}:{}",
            self.week,
            self.board.id(),
            self.character
        )
    }
}

/// Thư "Thưởng Tranh Bá Sứ Quân" của Hệ Thống; `None` khi hạng không còn quà (admin vừa sửa).
pub fn reward_mail(cat: &Catalog, m: &WarMail, text: Translate) -> Option<NewMail> {
    let prize = prize_of(&cat.clan_war, m.board, m.rank)?;
    let body = ClanWarMail::Body {
        clan: m.clan_name.clone(),
        board: text(&m.board.label()),
        rank: m.rank,
    };
    let mut mail = NewMail::system(
        text(&MailText::Sender),
        text(&ClanWarMail::Title),
        text(&body),
    );
    mail.xu = prize.xu;
    mail.xu_khoa = prize.xu_khoa;
    mail.items = prize
        .items
        .iter()
        .map(|r| MailItem::grant(cat, r.grant()))
        .collect();
    Some(mail.clamped().with_key(m.key()))
}

/// Câu cảnh báo khi giờ Tranh Bá chồng giờ Công thành cùng ngày (`key`: khoá đang lưu).
fn overlap_warning(cat: &Catalog, key: &str) -> Option<String> {
    let r = &cat.clan_war;
    r.overlaps_siege(&cat.clan_siege).then(|| {
        format!(
            "{key}: giờ Tranh Bá ({}–{}) chồng giờ Công thành ({}–{}) cùng ngày: người đang ở khu Công thành không vào \
             Tranh Bá được",
            hhmm(r.open_minute),
            hhmm(r.end_minute),
            hhmm(cat.clan_siege.start_minute),
            hhmm(cat.clan_siege.end_minute)
        )
    })
}

/// Cảnh báo khi lưu khoá `clan_siege` ở admin: Tranh Bá đang bật mà giờ Công thành mới chồng giờ Tranh Bá (không chặn lưu).
pub fn siege_warnings(cat: &Catalog) -> Vec<String> {
    if !cat.clan_war.enabled {
        return Vec::new();
    }
    overlap_warning(cat, "clan_siege").into_iter().collect()
}

/// Cảnh báo khi lưu khoá `clan_war` ở admin (không chặn lưu).
pub fn warnings(cat: &Catalog) -> Vec<String> {
    let r = &cat.clan_war;
    let mut out: Vec<String> = overlap_warning(cat, "clan_war").into_iter().collect();
    if r.enabled && r.boss_prizes.is_empty() && r.pk_prizes.is_empty() {
        out.push("clan_war: chưa đặt quà hạng nào, hết giờ không gửi thư".into());
    }
    out
}

fn hhmm(minute: u16) -> String {
    format!("{:02}:{:02}", minute / 60, minute % 60)
}

#[cfg(test)]
mod tests;
