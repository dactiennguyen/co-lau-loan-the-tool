//! Boss thế giới nhiều người (thời gian: ms Unix truyền vào). Luật: docs/rules/boss.md
//! Mỗi boss một `Mutex<Pool>` trong `Bosses`; không giữ khoá qua `.await`.

use std::collections::HashMap;
use std::sync::{Mutex, MutexGuard};

mod config;
mod history;
mod map;
mod messages;
pub mod vial;

pub use config::*;
pub use history::*;
pub use map::*;
pub use messages::{BossError, BossNotice, BossText};

use crate::common::Date;
use crate::data::Catalog;
use crate::mail::{MailItem, NewMail};
use crate::rng::Rng;

/// Giá trị cuối luôn được gửi (`Pool::tick`).
pub const HP_EVERY_MS: u64 = 300;
pub const PAYOUT_RETRY_MS: u64 = 5_000;
pub const BOARD_ROWS: usize = 64;
const DAY_MS: u64 = 86_400_000;
const VN_MS: u64 = 7 * 3_600_000;

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum End {
    Killed,
    Escaped,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Phase {
    Waiting,
    Open,
    Over(End),
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Part {
    pub id: i64,
    pub name: String,
    /// Cấp lúc vào đánh lần đầu trong phiên (bậc theo cấp này).
    pub level: u16,
    pub tier: u8,
    pub damage: u64,
    /// Thứ tự vào đánh: bằng sát thương thì ai vào trước đứng trên.
    pub seq: u64,
    pub fighting: bool,
    /// Bình Huyết Linh: sát thương dồn chưa thành bình, số bình đã làm đầy trong phiên ([`vial`]).
    pub vial_damage: u64,
    pub vials: u8,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Snapshot {
    pub session: u32,
    pub hp: u32,
    pub max_hp: u32,
    pub fighting: u16,
    pub players: u16,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub enum Event {
    Opened {
        session: u32,
    },
    Ended {
        session: u32,
        end: End,
        killer: Option<String>,
        /// Người đứng đầu mỗi bậc (`BossText::Leader…`).
        leaders: Vec<BossText>,
        /// Cả bảng của phiên để ghi lịch sử (server ghi ngoài khoá boss).
        record: Box<Record>,
    },
}

#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Award {
    /// Tên quà ở BossReward (`BossText::Title…`).
    pub titles: Vec<BossText>,
    pub prize: Prize,
    pub gifts: Vec<Gift>,
    /// Cùng mã phiên và nhân vật làm khoá chống gửi trùng của thư, và ngày trong thư.
    pub started: u64,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum GiftKind {
    Join,
    Top(u32),
    Killer,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Gift {
    pub kind: GiftKind,
    pub tier: u8,
    pub range: String,
    pub prize: Prize,
}

impl Gift {
    /// Tiêu đề và nội dung thư quà (server dịch); ngày là ngày mở phiên, giờ Việt Nam.
    pub fn mail_texts(&self, boss: &str, started: u64) -> (BossText, BossText) {
        let d = Date::from_days(((started + VN_MS) / DAY_MS) as i64);
        let (day, month, year) = (d.day, d.month, d.year);
        let boss = boss.to_string();
        match self.kind {
            GiftKind::Join => (
                BossText::MailJoinTitle { boss: boss.clone() },
                BossText::MailJoinBody {
                    boss,
                    day,
                    month,
                    year,
                    range: self.range.clone(),
                },
            ),
            GiftKind::Top(rank) => (
                BossText::MailTopTitle {
                    rank,
                    boss: boss.clone(),
                },
                BossText::MailTopBody {
                    rank,
                    range: self.range.clone(),
                    boss,
                    day,
                    month,
                    year,
                },
            ),
            GiftKind::Killer => (
                BossText::MailKillerTitle { boss: boss.clone() },
                BossText::MailKillerBody {
                    boss,
                    day,
                    month,
                    year,
                },
            ),
        }
    }

    /// Thư quà với người gửi (`MailText::Sender`), tiêu đề, nội dung đã dịch từ `mail_texts`. Khoá chống trùng: boss, lúc mở phiên, loại quà; người
    /// nhận đã nằm trong khoá của bảng thư.
    pub fn mail(
        &self,
        cat: &Catalog,
        spawn: u32,
        started: u64,
        sender: String,
        title: String,
        body: String,
    ) -> NewMail {
        let key = match self.kind {
            GiftKind::Join => "join",
            GiftKind::Top(_) => "top",
            GiftKind::Killer => "kill",
        };
        let mut m =
            NewMail::system(sender, title, body).with_key(format!("boss:{spawn}:{started}:{key}"));
        m.xu = self.prize.xu;
        m.xu_khoa = self.prize.xu_khoa;
        m.items = self
            .prize
            .items
            .iter()
            .map(|r| MailItem::grant(cat, r.grant()))
            .collect();
        m
    }
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Hit {
    /// Sát thương thật sự trừ vào máu chung (không quá máu còn lại; 0 khi phiên đã hết).
    pub credited: u32,
    pub hp: u32,
    pub over: Option<End>,
    pub killed: bool,
    /// Máu mới phải phát ngay cho người tham gia (`None`: đang chờ theo `HP_EVERY_MS`).
    pub broadcast: Option<Snapshot>,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Joined {
    pub session: u32,
    pub hp: u32,
    pub max_hp: u32,
    /// Tấn công, P.Thủ của boss theo bậc của người vào ([`BossTier`]).
    pub attack: u32,
    pub defense: u32,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum JoinError {
    Closed { opens_at: u64 },
    TooLow { min_level: u16 },
}

/// Câu từ chối đổi cấu hình boss thế giới khi đang mở phiên.
pub const BOSS_OPEN: &str = "Boss đang mở phiên, chờ phiên kết thúc rồi sửa";

pub struct Pool {
    pub def: WorldBossDef,
    respawn_ms: u64,
    pub session: u32,
    pub phase: Phase,
    pub started: u64,
    ends: Option<u64>,
    pub next_open: u64,
    pub hp: u32,
    parts: HashMap<i64, Part>,
    seq: u64,
    killer: Option<i64>,
    /// Kết thúc của các phiên gần đây (trận còn đánh dở của phiên cũ biết phiên đó hết thế nào).
    log: Vec<(u32, End)>,
    prizes: HashMap<(u32, i64), Award>,
    payouts: Vec<(u32, u64)>,
    sent_at: Option<u64>,
    pending: bool,
    events: Vec<Event>,
    /// 0: chưa có.
    ended: u32,
    on_end: Option<OnEnd>,
    /// Bốc ô ngẫu nhiên của quà.
    rng: Rng,
}

pub type OnEnd = Box<dyn Fn(u32) + Send + Sync>;

impl Pool {
    /// `respawn_secs` chỉ dùng khi không có lịch hằng ngày.
    pub fn new(def: WorldBossDef, respawn_secs: u32, now: u64) -> Pool {
        let mut p = Pool {
            def,
            respawn_ms: respawn_secs as u64 * 1000,
            session: 0,
            phase: Phase::Waiting,
            started: 0,
            ends: None,
            next_open: now,
            hp: 0,
            parts: HashMap::new(),
            seq: 0,
            killer: None,
            log: Vec::new(),
            prizes: HashMap::new(),
            payouts: Vec::new(),
            sent_at: None,
            pending: false,
            events: Vec::new(),
            ended: 0,
            on_end: None,
            rng: Rng::from_os(),
        };
        p.hp = p.def.hp;
        if p.minute().is_some() && p.window(now).is_none() {
            p.next_open = p.next_start_after(now);
        }
        p.advance(now);
        // Mở ngay lúc server chạy: chưa ai trong game, không cần báo.
        p.events.clear();
        p
    }

    fn minute(&self) -> Option<u64> {
        self.def
            .daily_minute()
            .and_then(Result::ok)
            .map(|m| m as u64 * 60_000)
    }

    /// Khung giờ hằng ngày `(bắt đầu, hết)` đang chứa `now`, nếu có (khung có thể vắt qua nửa đêm).
    fn window(&self, now: u64) -> Option<(u64, u64)> {
        let m = self.minute()?;
        let dur = self.def.open_mins as u64 * 60_000;
        let base = (now + VN_MS) / DAY_MS * DAY_MS;
        [base.checked_sub(DAY_MS), Some(base)]
            .into_iter()
            .flatten()
            .map(|day| (day + m).saturating_sub(VN_MS))
            .find(|&t0| t0 <= now && now < t0 + dur)
            .map(|t0| (t0, t0 + dur))
    }

    fn next_start_after(&self, now: u64) -> u64 {
        let m = self.minute().unwrap_or(0);
        let base = (now + VN_MS) / DAY_MS * DAY_MS;
        let t = (base + m).saturating_sub(VN_MS);
        if t > now {
            t
        } else {
            t + DAY_MS
        }
    }

    /// Lúc phiên đang mở hết giờ (boss tẩu thoát); `None` khi không mở hay mở không hạn.
    pub fn ends_at(&self) -> Option<u64> {
        self.ends
    }

    /// Gọi boss ra ngay (lệnh quản trị): lần `advance` tới mở phiên mới. `false` khi đang mở.
    pub fn open_now(&mut self, now: u64) -> bool {
        if self.phase == Phase::Open {
            return false;
        }
        self.next_open = now;
        true
    }

    pub fn last_ended(&self) -> u32 {
        self.ended
    }

    /// Đổi cấu hình (lệnh quản trị, docs/rules/admin.md#cấu-hình). Đang mở phiên thì từ chối, trừ `force` (lúc khởi
    /// động, chưa ai vào game): khi đó chưa ai đánh thì tính lại từ đầu như `Pool::new`. Không mở phiên: máu của phiên
    /// đã xong giữ nguyên (`open` lấy máu mới); đổi giờ mở hay số phút thì lần mở tới tính lại theo giờ mới (đang chờ
    /// mà giờ mới đang trong khung thì mở luôn; bỏ lịch hằng ngày thì mở ngay, hay sau `respawn_secs` nếu vừa xong
    /// phiên). `true` khi có đổi.
    pub fn set_def(&mut self, def: &WorldBossDef, now: u64, force: bool) -> Result<bool, String> {
        if *def == self.def {
            return Ok(false);
        }
        if self.phase == Phase::Open {
            if !force {
                return Err(format!("{}: {BOSS_OPEN}", self.def.spawn));
            }
            self.def = def.clone();
            if self.parts.is_empty() {
                self.phase = Phase::Waiting;
                self.ends = None;
                self.hp = self.def.hp;
                self.next_open = match self.minute() {
                    Some(_) if self.window(now).is_none() => self.next_start_after(now),
                    _ => now,
                };
                self.advance(now);
                self.events.clear();
            }
            return Ok(true);
        }
        let moved = def.daily != self.def.daily
            || (def.daily.is_some() && def.open_mins != self.def.open_mins);
        self.def = def.clone();
        let waiting = self.phase == Phase::Waiting;
        if waiting {
            self.hp = self.def.hp;
        }
        if moved {
            self.next_open = match self.minute() {
                Some(_) if waiting && self.window(now).is_some() => now,
                Some(_) => self.next_start_after(now),
                None if waiting => now,
                None => now + self.respawn_ms,
            };
        }
        Ok(true)
    }

    pub fn set_on_end(&mut self, f: OnEnd) {
        self.on_end = Some(f);
    }

    pub fn advance(&mut self, now: u64) {
        match self.phase {
            Phase::Waiting | Phase::Over(_) if now >= self.next_open => self.open(now),
            Phase::Open if self.ends.is_some_and(|e| now >= e) => self.end(End::Escaped, None, now),
            _ => {}
        }
    }

    fn open(&mut self, now: u64) {
        self.session += 1;
        self.phase = Phase::Open;
        self.started = now;
        self.ends = match self.minute() {
            Some(_) => Some(
                self.window(now)
                    .map_or(now + self.def.open_mins as u64 * 60_000, |w| w.1),
            ),
            None => None,
        };
        self.hp = self.def.hp;
        self.parts.clear();
        self.killer = None;
        self.sent_at = None;
        self.pending = false;
        self.events.push(Event::Opened {
            session: self.session,
        });
    }

    fn end(&mut self, end: End, killer: Option<i64>, now: u64) {
        self.phase = Phase::Over(end);
        self.killer = killer;
        self.ends = None;
        self.next_open = match self.minute() {
            Some(_) => self.next_start_after(now),
            None => now + self.respawn_ms,
        };
        self.log.push((self.session, end));
        if self.log.len() > 8 {
            self.log.remove(0);
        }
        if end == End::Killed {
            for (id, mut a) in awards(&self.def, self.parts.values(), killer, &mut self.rng) {
                a.started = self.started;
                self.prizes.insert((self.session, id), a);
            }
            self.payouts.push((self.session, now));
        }
        // Bậc cao trước, như s2c/45 gốc: "@LoveLove (51-100) và @thuthuy (30-50)".
        let leaders = (1..=self.def.tiers.len() as u8)
            .rev()
            .filter_map(|t| {
                let top = ranked(self.parts.values(), t).into_iter().next()?;
                let tier = &self.def.tiers[t as usize - 1];
                Some(leader(top.name.clone(), tier))
            })
            .collect();
        let record = Box::new(self.record(now));
        self.events.push(Event::Ended {
            session: self.session,
            end,
            killer: killer
                .and_then(|k| self.parts.get(&k))
                .map(|p| p.name.clone()),
            leaders,
            record,
        });
        self.ended = self.session;
        if let Some(f) = &self.on_end {
            f(self.session);
        }
    }

    pub fn outcome(&self, session: u32) -> Option<End> {
        if session == self.session {
            return match self.phase {
                Phase::Over(e) => Some(e),
                _ => None,
            };
        }
        Some(
            self.log
                .iter()
                .find(|(s, _)| *s == session)
                .map_or(End::Escaped, |l| l.1),
        )
    }

    pub fn hp_of(&mut self, session: u32, now: u64) -> Result<u32, End> {
        self.advance(now);
        match self.outcome(session) {
            None => Ok(self.hp),
            Some(e) => Err(e),
        }
    }

    /// Nhân vật `id` vừa đổi tên (docs/rules/profile.md): bảng công trạng của phiên đang chạy hiện tên mới.
    pub fn rename(&mut self, id: i64, name: &str) {
        if let Some(p) = self.parts.get_mut(&id) {
            p.name = name.to_string();
        }
    }

    pub fn join(&mut self, id: i64, name: &str, level: u16, now: u64) -> Result<Joined, JoinError> {
        self.advance(now);
        if self.phase != Phase::Open {
            return Err(JoinError::Closed {
                opens_at: self.next_open,
            });
        }
        let tier = match self.parts.get(&id) {
            Some(p) => p.tier,
            None => self.def.tier_of(level).ok_or(JoinError::TooLow {
                min_level: self.def.tiers.first().map_or(1, |t| t.min_level),
            })?,
        };
        self.seq += 1;
        let seq = self.seq;
        let p = self.parts.entry(id).or_insert_with(|| Part {
            id,
            name: name.to_string(),
            level,
            tier,
            damage: 0,
            seq,
            fighting: false,
            vial_damage: 0,
            vials: 0,
        });
        p.fighting = true;
        let (attack, defense) = self
            .def
            .tiers
            .get((tier as usize).wrapping_sub(1))
            .map_or_else(|| config::tier_stats(level), |t| (t.attack, t.defense));
        Ok(Joined {
            session: self.session,
            hp: self.hp,
            max_hp: self.def.hp,
            attack,
            defense,
        })
    }

    pub fn leave(&mut self, session: u32, id: i64) {
        if session == self.session {
            if let Some(p) = self.parts.get_mut(&id) {
                p.fighting = false;
            }
        }
    }

    pub fn hit(&mut self, session: u32, id: i64, amount: u64, now: u64) -> Hit {
        self.advance(now);
        if let Some(over) = self.outcome(session) {
            return Hit {
                credited: 0,
                hp: if session == self.session { self.hp } else { 0 },
                over: Some(over),
                killed: false,
                broadcast: None,
            };
        }
        let credited = amount.min(self.hp as u64) as u32;
        self.hp -= credited;
        if let Some(p) = self.parts.get_mut(&id) {
            p.damage += credited as u64;
        }
        let killed = self.hp == 0;
        if killed {
            self.end(End::Killed, Some(id), now);
        }
        let due = self.sent_at.is_none_or(|t| now >= t + HP_EVERY_MS);
        let broadcast = if credited > 0 && (killed || due) {
            self.sent_at = Some(now);
            self.pending = false;
            Some(self.snapshot())
        } else {
            self.pending |= credited > 0;
            None
        };
        Hit {
            credited,
            hp: self.hp,
            over: killed.then_some(End::Killed),
            killed,
            broadcast,
        }
    }

    /// Tiến độ làm đầy Bình Huyết Linh của `id` trong phiên `session`; `None` khi phiên đã qua hay chưa vào đánh.
    pub fn vial(&self, session: u32, id: i64) -> Option<vial::Progress> {
        if session != self.session {
            return None;
        }
        let p = self.parts.get(&id)?;
        let tier = self.def.tiers.get((p.tier as usize).wrapping_sub(1))?;
        Some(vial::Progress {
            damage: p.vial_damage,
            filled: p.vials,
            per: tier.vial_damage,
            max: self.def.vial_max,
        })
    }

    /// Ghi lại tiến độ sau [`vial::fill`]; phiên đã qua thì bỏ.
    pub fn set_vial(&mut self, session: u32, id: i64, v: &vial::Progress) {
        if session != self.session {
            return;
        }
        if let Some(p) = self.parts.get_mut(&id) {
            p.vial_damage = v.damage;
            p.vials = v.filled;
        }
    }

    pub fn snapshot(&self) -> Snapshot {
        let fighting = self.parts.values().filter(|p| p.fighting).count();
        Snapshot {
            session: self.session,
            hp: self.hp,
            max_hp: self.def.hp,
            fighting: fighting.min(u16::MAX as usize) as u16,
            players: self.parts.len().min(u16::MAX as usize) as u16,
        }
    }

    pub fn recipients(&self) -> Vec<i64> {
        let mut v: Vec<i64> = self.parts.keys().copied().collect();
        v.sort_unstable();
        v
    }

    pub fn part(&self, id: i64) -> Option<&Part> {
        self.parts.get(&id)
    }

    pub fn tick(&mut self, now: u64) -> (Vec<Event>, Option<Snapshot>) {
        self.advance(now);
        let due = self.sent_at.is_none_or(|t| now >= t + HP_EVERY_MS);
        let snap = if self.pending && due {
            self.pending = false;
            self.sent_at = Some(now);
            Some(self.snapshot())
        } else {
            None
        };
        (std::mem::take(&mut self.events), snap)
    }

    /// Database đang lỗi thì không thử lại mỗi tick.
    pub fn retry_at(&mut self, session: u32, id: i64, a: Award, at: u64) {
        self.prizes.insert((session, id), a);
        match self.payouts.iter_mut().find(|p| p.0 == session) {
            Some(p) => p.1 = p.1.min(at),
            None => self.payouts.push((session, at)),
        }
    }

    pub fn due_payouts(&mut self, now: u64) -> Vec<(u32, i64, Award)> {
        let due: Vec<u32> = self
            .payouts
            .iter()
            .filter(|p| now >= p.1)
            .map(|p| p.0)
            .collect();
        if due.is_empty() {
            return Vec::new();
        }
        self.payouts.retain(|p| now < p.1);
        let keys: Vec<(u32, i64)> = self
            .prizes
            .keys()
            .filter(|k| due.contains(&k.0))
            .copied()
            .collect();
        let mut out: Vec<_> = keys
            .into_iter()
            .filter_map(|k| Some((k.0, k.1, self.prizes.remove(&k)?)))
            .collect();
        out.sort_by_key(|x| (x.0, x.1));
        out
    }

    /// Theo từng bậc (thứ tự `def.tiers`): số người đủ ngưỡng quà tham gia và tổng sát thương của cả bậc, không cắt ở
    /// `BOARD_ROWS` như bảng (trang quản trị).
    pub fn tier_totals(&self) -> Vec<TierTotal> {
        (self.def.tiers.iter().enumerate())
            .map(|(i, t)| {
                let tier = i as u8 + 1;
                let parts = self.parts.values().filter(|p| p.tier == tier);
                parts.fold(TierTotal::default(), |mut a, p| {
                    a.reached += u32::from(p.damage > 0 && p.damage >= t.threshold);
                    a.damage += p.damage;
                    a
                })
            })
            .collect()
    }

    /// Cả bảng của phiên vừa hết (gọi trong `end`, sau khi đặt `phase`, `killer`).
    fn record(&self, now: u64) -> Record {
        let board = self.board_rows(self.def.spawn, 0, usize::MAX);
        Record {
            id: 0,
            spawn: self.def.spawn,
            session: self.session,
            started: self.started,
            ended: now,
            end: match self.phase {
                Phase::Over(e) => e,
                _ => End::Escaped,
            },
            hp: self.hp,
            max_hp: self.def.hp,
            participants: self.parts.len().min(u32::MAX as usize) as u32,
            killer: board.killer,
            tiers: board.tiers,
        }
    }

    pub fn board(&self, spawn: u32, viewer: i64) -> Board {
        self.board_rows(spawn, viewer, BOARD_ROWS)
    }

    fn board_rows(&self, spawn: u32, viewer: i64, limit: usize) -> Board {
        let state = match self.phase {
            Phase::Open => 0,
            Phase::Over(End::Killed) => 1,
            Phase::Over(End::Escaped) => 2,
            Phase::Waiting => 3,
        };
        let tiers = self
            .def
            .tiers
            .iter()
            .enumerate()
            .map(|(i, t)| {
                let tier = i as u8 + 1;
                let all = ranked(self.parts.values(), tier);
                TierBoard {
                    tier,
                    min_level: t.min_level,
                    max_level: if t.max_level == u16::MAX {
                        0
                    } else {
                        t.max_level
                    },
                    threshold: t.threshold,
                    count: all.len() as u32,
                    rows: all
                        .iter()
                        .take(limit)
                        .enumerate()
                        .map(|(k, p)| Row {
                            rank: k as u32 + 1,
                            id: p.id,
                            name: p.name.clone(),
                            level: p.level,
                            damage: p.damage,
                        })
                        .collect(),
                }
            })
            .collect();
        let killer = self
            .killer
            .and_then(|k| self.parts.get(&k))
            .map(|p| Killer {
                id: p.id,
                name: p.name.clone(),
                tier: p.tier,
                damage: p.damage,
            });
        let me = self.parts.get(&viewer).map(|p| {
            let rank = ranked(self.parts.values(), p.tier)
                .iter()
                .position(|q| q.id == viewer)
                .map_or(0, |i| i as u32 + 1);
            let threshold = self
                .def
                .tiers
                .get(p.tier as usize - 1)
                .map_or(0, |t| t.threshold);
            Mine {
                tier: p.tier,
                rank,
                damage: p.damage,
                reached: p.damage > 0 && p.damage >= threshold,
            }
        });
        Board {
            spawn,
            state,
            session: self.session,
            started: if self.session == 0 { 0 } else { self.started },
            next_open: if self.phase == Phase::Open {
                0
            } else {
                self.next_open
            },
            hp: if self.phase == Phase::Waiting {
                self.def.hp
            } else {
                self.hp
            },
            max_hp: self.def.hp,
            killer,
            tiers,
            me,
        }
    }
}

fn ranked<'a>(parts: impl Iterator<Item = &'a Part>, tier: u8) -> Vec<&'a Part> {
    let mut v: Vec<&Part> = parts.filter(|p| p.tier == tier && p.damage > 0).collect();
    v.sort_by_key(|p| (std::cmp::Reverse(p.damage), p.seq));
    v
}

/// Tên quà tham gia của bậc `tier` (từ 1).
fn join_title(tier: u8, t: &BossTier) -> BossText {
    match t.max_level {
        u16::MAX => BossText::TitleJoin {
            tier,
            min: t.min_level,
        },
        max => BossText::TitleJoinRange {
            tier,
            min: t.min_level,
            max,
        },
    }
}

/// Người đứng đầu bậc `t` trong lời báo boss chết.
fn leader(name: String, t: &BossTier) -> BossText {
    match t.max_level {
        u16::MAX => BossText::Leader {
            name,
            min: t.min_level,
        },
        max => BossText::LeaderRange {
            name,
            min: t.min_level,
            max,
        },
    }
}

pub fn awards<'a>(
    def: &WorldBossDef,
    parts: impl Iterator<Item = &'a Part> + Clone,
    killer: Option<i64>,
    rng: &mut Rng,
) -> HashMap<i64, Award> {
    let mut out: HashMap<i64, Award> = HashMap::new();
    for (i, t) in def.tiers.iter().enumerate() {
        let tier = i as u8 + 1;
        for (rank, p) in ranked(parts.clone(), tier).into_iter().enumerate() {
            if p.damage < t.threshold {
                continue;
            }
            let mut a = Award::default();
            let range = def.tier_range(tier);
            let mut give = |title: BossText, kind: GiftKind, prize: &Prize| {
                // Ô ngẫu nhiên bốc ở đây, một lần cho mỗi người: thư gửi lại (database lỗi) vẫn đúng món đã bốc.
                let prize = prize.rolled(rng);
                if !prize.is_empty() {
                    a.titles.push(title);
                    a.prize.add(&prize);
                    a.gifts.push(Gift {
                        kind,
                        tier,
                        range: range.clone(),
                        prize,
                    });
                }
            };
            give(join_title(tier, t), GiftKind::Join, &t.reward);
            if let Some(prize) = def.top_prize(rank + 1) {
                let title = BossText::TitleTop {
                    rank: rank as u32 + 1,
                    tier,
                };
                give(title, GiftKind::Top(rank as u32 + 1), prize);
            }
            if killer == Some(p.id) {
                give(BossText::TitleKiller, GiftKind::Killer, &def.killer_reward);
            }
            if !a.prize.is_empty() {
                out.insert(p.id, a);
            }
        }
    }
    out
}

#[derive(Default)]
pub struct Bosses {
    pools: HashMap<u32, Mutex<Pool>>,
}

impl Bosses {
    pub fn new(cat: &Catalog, now: u64) -> Bosses {
        let pools = cat
            .world_bosses
            .iter()
            .map(|b| {
                let respawn = cat.spawn(b.spawn).map_or(10, |s| s.respawn_secs);
                (b.spawn, Mutex::new(Pool::new(b.clone(), respawn, now)))
            })
            .collect();
        Bosses { pools }
    }

    pub fn with_on_end(cat: &Catalog, now: u64, mut on_end: impl FnMut(u32) -> OnEnd) -> Bosses {
        let mut b = Self::new(cat, now);
        for (&spawn, pool) in b.pools.iter_mut() {
            pool.get_mut()
                .unwrap_or_else(|e| e.into_inner())
                .set_on_end(on_end(spawn));
        }
        b
    }

    /// Nhân vật `id` vừa đổi tên: bảng công trạng mọi boss thế giới đang mở phiên hiện tên mới ([`Pool::rename`]).
    pub fn rename(&self, id: i64, name: &str) {
        for pool in self.pools.values() {
            pool.lock()
                .unwrap_or_else(|e| e.into_inner())
                .rename(id, name);
        }
    }

    pub fn get(&self, spawn: u32) -> Option<MutexGuard<'_, Pool>> {
        self.pools
            .get(&spawn)
            .map(|m| m.lock().unwrap_or_else(|e| e.into_inner()))
    }

    /// Các boss đang mở phiên mà `cat` đổi cấu hình (không đổi được lúc này).
    pub fn busy(&self, cat: &Catalog) -> Vec<u32> {
        let mut out: Vec<u32> = cat
            .world_bosses
            .iter()
            .filter(|d| {
                self.get(d.spawn)
                    .is_some_and(|p| p.phase == Phase::Open && p.def != **d)
            })
            .map(|d| d.spawn)
            .collect();
        out.sort_unstable();
        out
    }

    /// Đưa cấu hình mỗi phiên về như `cat` (`Pool::set_def`). Trả spawn đã đổi; lỗi là các boss đang mở (không đổi gì
    /// ở boss đó).
    pub fn reconfigure(&self, cat: &Catalog, now: u64, force: bool) -> (Vec<u32>, Vec<String>) {
        let (mut changed, mut errors) = (Vec::new(), Vec::new());
        for d in &cat.world_bosses {
            let Some(mut p) = self.get(d.spawn) else {
                continue;
            };
            match p.set_def(d, now, force) {
                Ok(true) => changed.push(d.spawn),
                Ok(false) => {}
                Err(e) => errors.push(e),
            }
        }
        changed.sort_unstable();
        (changed, errors)
    }

    pub fn is_boss(&self, spawn: u32) -> bool {
        self.pools.contains_key(&spawn)
    }

    pub fn spawns(&self) -> Vec<u32> {
        let mut v: Vec<u32> = self.pools.keys().copied().collect();
        v.sort_unstable();
        v
    }
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Row {
    pub rank: u32,
    pub id: i64,
    pub name: String,
    pub level: u16,
    pub damage: u64,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct TierBoard {
    pub tier: u8,
    pub min_level: u16,
    /// 0: không giới hạn trên.
    pub max_level: u16,
    pub threshold: u64,
    pub count: u32,
    pub rows: Vec<Row>,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Killer {
    pub id: i64,
    pub name: String,
    pub tier: u8,
    pub damage: u64,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Mine {
    pub tier: u8,
    /// 0: chưa gây sát thương.
    pub rank: u32,
    pub damage: u64,
    pub reached: bool,
}

#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct TierTotal {
    pub reached: u32,
    pub damage: u64,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Board {
    pub spawn: u32,
    /// 0 đang diễn ra, 1 boss đã bị tiêu diệt, 2 boss đã tẩu thoát, 3 chưa có phiên nào.
    pub state: u8,
    pub session: u32,
    /// 0 khi không có.
    pub started: u64,
    pub next_open: u64,
    pub hp: u32,
    pub max_hp: u32,
    pub killer: Option<Killer>,
    pub tiers: Vec<TierBoard>,
    pub me: Option<Mine>,
}

#[cfg(test)]
mod tests;
