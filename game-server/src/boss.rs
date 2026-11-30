//! Boss thế giới nhiều người, như Bạch Hổ Thống Lĩnh của game gốc (docs/app/events/17-bach-ho.md): mọi người
//! cùng đánh vào **một thanh máu**. Mỗi người vẫn đánh trận match-3 của riêng mình (`battle.rs`, một `Battle` mỗi
//! người), nhưng sát thương mỗi nước được trừ vào máu chung (`Pool::hit`). Máu chung về 0 thì boss chết với mọi
//! người: trận đang đánh của ai cũng thắng, quà chia theo sát thương (bậc theo cấp, ngưỡng, top, người kết liễu),
//! boss xuất hiện lại theo lịch. Thua trận của mình thì chỉ mình ra; sát thương đã gây vẫn tính.
//!
//! Quà đi bằng **thư** như game gốc ("Quà tham gia Bạch Hổ" của Hệ Thống, BH2): lúc boss chết mỗi người có quà
//! được một thư cho mỗi phần quà (tham gia, top, kết liễu), gửi từ đồng hồ của boss (`server/boss.rs`), dù người đó
//! đang đánh, đã ra trận hay đã thoát.
//!
//! Cấu hình là bảng `[[world_boss]]` của `data/world.toml` (một con quái `[[spawn]]` có máu chung). Ở đây chỉ có
//! luật (thuần, thời gian truyền vào bằng ms Unix để test được); nối với kết nối và gói tin ở `server/boss.rs` và
//! `server/fight.rs`. Mỗi boss một `Mutex<Pool>` trong `Bosses` (`Shared::bosses`); không giữ khoá qua `.await`.

use std::collections::HashMap;
use std::sync::{Mutex, MutexGuard};

use serde::Deserialize;
use tokio::sync::watch;

use crate::items::Grant;
use crate::mail::{MailItem, NewMail};
use crate::protocol::{Reader, Writer};
use crate::rules::Date;
use crate::world::{Catalog, REWARD_ITEMS_MAX, XU_MAX};

/// Máu chung phát cho người tham gia tối đa một lần mỗi khoảng này; giá trị cuối luôn được gửi (`Pool::tick`).
pub const HP_EVERY_MS: u64 = 300;
/// Gửi thư quà lỗi (database) thì thử lại sau khoảng này.
pub const PAYOUT_RETRY_MS: u64 = 5_000;
/// Số dòng tối đa mỗi bậc trong bảng công trạng (game gốc đọc tối đa 64 dòng, `s2c/1252`).
pub const BOARD_ROWS: usize = 64;
const DAY_MS: u64 = 86_400_000;
/// Giờ Việt Nam = UTC+7 (lịch boss theo giờ Việt Nam, như `Date::today_vn`).
const VN_MS: u64 = 7 * 3_600_000;

/// Phần thưởng: Xu, Xu khóa và vật phẩm `[mã, số lượng]` (vào thư đã khoá giao dịch, như quà của game gốc).
#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize)]
#[serde(default, deny_unknown_fields)]
pub struct Prize {
    pub xu: u64,
    pub xu_khoa: u64,
    pub items: Vec<(u32, u16)>,
}

impl Prize {
    pub fn is_empty(&self) -> bool {
        self.xu == 0 && self.xu_khoa == 0 && self.items.is_empty()
    }

    fn add(&mut self, other: &Prize) {
        self.xu = self.xu.saturating_add(other.xu);
        self.xu_khoa = self.xu_khoa.saturating_add(other.xu_khoa);
        self.items.extend(other.items.iter().copied());
    }

    /// Các dòng phần thưởng ("5000 Xu khóa", "1 Đá cấp 5").
    pub fn lines(&self, cat: &Catalog) -> Vec<String> {
        let money = [(self.xu, "Xu"), (self.xu_khoa, "Xu khóa")];
        money
            .iter()
            .filter(|(v, _)| *v > 0)
            .map(|(v, name)| format!("{v} {name}"))
            .chain(
                self.items
                    .iter()
                    .map(|&(item, qty)| format!("{qty} {}", cat.item_name(item))),
            )
            .collect()
    }
}

/// Một bậc theo cấp nhân vật (game gốc: "Bậc 2, Cấp 51 - 100, Ngưỡng 12.000"). Ai gây đủ `threshold` sát thương
/// mới có quà; bảng xếp hạng và top tính riêng từng bậc.
#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct BossTier {
    pub min_level: u16,
    /// Không khai: không giới hạn trên (game gốc: "Cấp 151+").
    #[serde(default = "no_cap")]
    pub max_level: u16,
    pub threshold: u64,
    /// Quà tham gia của bậc (đủ ngưỡng).
    #[serde(default = "participation")]
    pub reward: Prize,
}

fn no_cap() -> u16 {
    u16::MAX
}

/// Mã vật phẩm Đá cấp 5 trong `data/world.toml` (415 như mã của game gốc).
pub const STONE_5: u32 = 415;

/// Quà tham gia mặc định, như game gốc (BH2, bậc 2): 5.000 Xu khóa + 1 Đá cấp 5 (đã khoá). Các bậc khác là [Đoán]
/// (chỉ đo được bậc 2). Thế giới không có vật phẩm 415 thì phải khai `reward` cho từng bậc.
fn participation() -> Prize {
    Prize {
        xu: 0,
        xu_khoa: 5_000,
        items: vec![(STONE_5, 1)],
    }
}

/// Một boss có máu chung (`[[world_boss]]`).
#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct WorldBossDef {
    /// Con quái `[[spawn]]` là boss. Không ai giữ riêng nó: ai đứng gần cũng thách đấu được khi boss đang mở.
    pub spawn: u32,
    /// Máu chung. Game gốc giấu máu thật (`s2c/21` gửi -1, `s2c/1275` gửi phần nghìn), nên số này là cấu hình.
    pub hp: u32,
    /// Giờ xuất hiện mỗi ngày, "HH:MM" giờ Việt Nam (Bạch Hổ: "21:00"). Không khai thì boss luôn mở và xuất hiện lại
    /// `respawn_secs` (của spawn) sau khi chết.
    #[serde(default)]
    pub daily: Option<String>,
    /// Mở bao nhiêu phút mỗi ngày (khi có `daily`); hết giờ mà boss chưa chết thì boss tẩu thoát, không ai có quà.
    #[serde(default = "open_mins")]
    pub open_mins: u32,
    /// Số người đứng đầu mỗi bậc nhận `top_reward` (game gốc: top 5).
    #[serde(default = "top")]
    pub top: u8,
    /// Bậc theo cấp, tăng dần. Không khai thì như Bạch Hổ (BH2): 30–50 ngưỡng 3.000, 51–100 ngưỡng 12.000,
    /// 101–150 và 151+ ngưỡng 30.000. Thấp hơn bậc đầu thì không vào đánh được.
    #[serde(default = "bach_ho_tiers", rename = "tier")]
    pub tiers: Vec<BossTier>,
    /// Thêm cho top `top` mỗi bậc (đủ ngưỡng). Quà thật của game gốc chưa đo, mặc định không có.
    #[serde(default)]
    pub top_reward: Prize,
    /// Thêm cho người kết liễu, nếu đủ ngưỡng của bậc mình ("Người kết liễu phải gây đủ sát thương tối thiểu").
    #[serde(default)]
    pub killer_reward: Prize,
}

fn open_mins() -> u32 {
    60
}

fn top() -> u8 {
    5
}

/// Bốn bậc của Bạch Hổ, đọc từ `s2c/1275` thật (BH2, 21/11): cấp và ngưỡng [Đo]; quà [Đoán] ngoài bậc 2.
pub fn bach_ho_tiers() -> Vec<BossTier> {
    let t = |min_level, max_level, threshold| BossTier {
        min_level,
        max_level,
        threshold,
        reward: participation(),
    };
    vec![
        t(30, 50, 3_000),
        t(51, 100, 12_000),
        t(101, 150, 30_000),
        t(151, u16::MAX, 30_000),
    ]
}

impl WorldBossDef {
    /// Phút trong ngày của `daily` ("21:00" → 1260). `None` khi không khai; lỗi khi sai dạng.
    pub fn daily_minute(&self) -> Option<Result<u32, String>> {
        let s = self.daily.as_deref()?;
        let parsed = s.split_once(':').and_then(|(h, m)| {
            let (h, m) = (h.parse::<u32>().ok()?, m.parse::<u32>().ok()?);
            (h < 24 && m < 60 && s.len() == 5).then_some(h * 60 + m)
        });
        Some(parsed.ok_or(format!("daily \"{s}\" phải có dạng HH:MM")))
    }

    /// Bậc (từ 1) của nhân vật cấp `level`; `None` khi thấp hơn bậc đầu hay không thuộc bậc nào.
    pub fn tier_of(&self, level: u16) -> Option<u8> {
        self.tiers
            .iter()
            .position(|t| (t.min_level..=t.max_level).contains(&level))
            .map(|i| i as u8 + 1)
    }

    /// "51-100", "151+" như chữ trong thư quà của game gốc ("đủ ngưỡng tham gia của bậc 51-100").
    pub fn tier_range(&self, tier: u8) -> String {
        match self.tiers.get((tier as usize).wrapping_sub(1)) {
            Some(t) if t.max_level == u16::MAX => format!("{}+", t.min_level),
            Some(t) => format!("{}-{}", t.min_level, t.max_level),
            None => String::new(),
        }
    }

    /// "cấp 51–100", "cấp 151+".
    pub fn tier_label(&self, tier: u8) -> String {
        match self.tiers.get((tier as usize).wrapping_sub(1)) {
            Some(t) if t.max_level == u16::MAX => format!("cấp {}+", t.min_level),
            Some(t) => format!("cấp {}–{}", t.min_level, t.max_level),
            None => String::new(),
        }
    }
}

/// Kiểm `[[world_boss]]` (gọi từ `Catalog::problems`).
pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let mut seen = std::collections::HashSet::new();
    for b in &cat.world_bosses {
        let at = format!("world_boss {}", b.spawn);
        if !seen.insert(b.spawn) {
            out.push(format!("{at}: spawn bị khai hai lần"));
        }
        if cat.spawn(b.spawn).is_none() {
            out.push(format!("{at}: spawn {} không có", b.spawn));
        }
        if b.hp == 0 {
            out.push(format!("{at}: hp phải lớn hơn 0"));
        }
        if let Some(Err(e)) = b.daily_minute() {
            out.push(format!("{at}: {e}"));
        }
        if b.daily.is_some() && !(1..=1440).contains(&b.open_mins) {
            out.push(format!("{at}: open_mins phải từ 1 tới 1440"));
        }
        if b.tiers.is_empty() || b.tiers.len() > u8::MAX as usize {
            out.push(format!("{at}: phải có từ 1 tới 255 bậc"));
        }
        if b.tiers
            .iter()
            .any(|t| t.min_level == 0 || t.min_level > t.max_level)
            || b.tiers.windows(2).any(|w| w[0].max_level >= w[1].min_level)
        {
            out.push(format!(
                "{at}: bậc phải có 1 ≤ min_level ≤ max_level, tăng dần, không chồng nhau"
            ));
        }
        let prizes = b
            .tiers
            .iter()
            .map(|t| &t.reward)
            .chain([&b.top_reward, &b.killer_reward]);
        for p in prizes {
            if p.xu > XU_MAX || p.xu_khoa > XU_MAX {
                out.push(format!("{at}: quà quá {XU_MAX} Xu (Xu khóa)"));
            }
            if p.items.len() > REWARD_ITEMS_MAX {
                out.push(format!("{at}: quà quá {REWARD_ITEMS_MAX} loại vật phẩm"));
            }
            for &(item, qty) in &p.items {
                if cat.item(item).is_none() {
                    out.push(format!("{at}: quà vật phẩm {item} không có"));
                }
                if qty == 0 {
                    out.push(format!("{at}: quà vật phẩm {item} số lượng 0"));
                }
            }
        }
    }
}

/// Phiên kết thúc thế nào.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum End {
    /// Máu chung về 0.
    Killed,
    /// Hết giờ mà boss chưa chết: không ai có quà.
    Escaped,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Phase {
    /// Chưa có phiên nào từ lúc server chạy.
    Waiting,
    Open,
    Over(End),
}

/// Một người đã vào đánh trong phiên.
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
    /// Đang trong trận với boss.
    pub fighting: bool,
}

/// Máu chung như người tham gia thấy (gói BossHp).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Snapshot {
    pub session: u32,
    pub hp: u32,
    pub max_hp: u32,
    /// Số người đang trong trận với boss, số người đã vào đánh trong phiên.
    pub fighting: u16,
    pub players: u16,
}

/// Việc vừa xảy ra mà server phải báo (tin của server, gói Mobs, bảng kết quả). `Pool::tick` trả ra.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum Event {
    Opened {
        session: u32,
    },
    Ended {
        session: u32,
        end: End,
        /// Tên người kết liễu.
        killer: Option<String>,
        /// Người đứng đầu mỗi bậc có người đánh: `(tên, "cấp 51–100")`.
        leaders: Vec<(String, String)>,
    },
}

/// Quà của một người: danh hiệu ("Quà tham gia bậc 2 (cấp 51–100)", "Hạng 1 bậc 2", "Kết liễu"), tổng quà, và
/// từng phần quà (mỗi phần một thư).
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Award {
    pub titles: Vec<String>,
    pub prize: Prize,
    pub gifts: Vec<Gift>,
    /// Lúc phiên bắt đầu (ms Unix): cùng mã phiên và nhân vật làm khoá chống gửi trùng của thư, và ngày trong thư.
    pub started: u64,
}

/// Loại một phần quà boss.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum GiftKind {
    /// Đủ ngưỡng bậc mình.
    Join,
    /// Hạng `n` (từ 1) trong bậc.
    Top(u32),
    Killer,
}

/// Một phần quà boss: một thư.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Gift {
    pub kind: GiftKind,
    pub tier: u8,
    /// Khoảng cấp của bậc ("51-100", "151+").
    pub range: String,
    pub prize: Prize,
}

impl Gift {
    /// Thư của phần quà này. Thư tham gia đúng chữ game gốc (BH2): "Quà tham gia Bạch Hổ", "Bạn đã đánh Bạch Hổ
    /// Thống Lĩnh ngày 21/11/2026 đủ ngưỡng tham gia của bậc 51-100" (tiêu đề ở đây dùng cả tên boss); thư top và
    /// kết liễu là [Đoán] (game gốc chưa đo). Vật phẩm đã khoá giao dịch. Khoá chống trùng theo boss, lúc mở phiên,
    /// loại quà (người nhận đã nằm trong khoá của bảng thư).
    pub fn mail(&self, cat: &Catalog, spawn: u32, boss: &str, started: u64) -> NewMail {
        let d = Date::from_days(((started + VN_MS) / DAY_MS) as i64);
        let day = format!("{:02}/{:02}/{}", d.day, d.month, d.year);
        let (title, body, key) = match self.kind {
            GiftKind::Join => (
                format!("Quà tham gia {boss}"),
                format!(
                    "Bạn đã đánh {boss} ngày {day} đủ ngưỡng tham gia của bậc {}",
                    self.range
                ),
                "join".to_string(),
            ),
            GiftKind::Top(n) => (
                format!("Quà hạng {n} {boss}"),
                format!(
                    "Bạn đứng hạng {n} về sát thương ở bậc {} khi đánh {boss} ngày {day}",
                    self.range
                ),
                "top".to_string(),
            ),
            GiftKind::Killer => (
                format!("Quà kết liễu {boss}"),
                format!("Bạn đã kết liễu {boss} ngày {day}"),
                "kill".to_string(),
            ),
        };
        let mut m = NewMail::system(title, body).with_key(format!("boss:{spawn}:{started}:{key}"));
        m.xu = self.prize.xu;
        m.xu_khoa = self.prize.xu_khoa;
        m.items = self
            .prize
            .items
            .iter()
            .map(|&(item, qty)| MailItem::grant(cat, Grant::locked(item, qty)))
            .collect();
        m
    }
}

/// Kết quả một lần trừ máu (`Pool::hit`).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Hit {
    /// Sát thương thật sự trừ vào máu chung (không quá máu còn lại; 0 khi phiên đã hết).
    pub credited: u32,
    /// Máu chung sau lần trừ.
    pub hp: u32,
    /// Phiên đã hết (do lần trừ này hay trước đó).
    pub over: Option<End>,
    /// Lần trừ này giết boss (đúng một lần mỗi phiên).
    pub killed: bool,
    /// Máu mới phải phát ngay cho người tham gia (`None`: đang chờ theo `HP_EVERY_MS`).
    pub broadcast: Option<Snapshot>,
}

/// Vào đánh được: phiên, máu chung lúc vào.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Joined {
    pub session: u32,
    pub hp: u32,
    pub max_hp: u32,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum JoinError {
    /// Boss chưa xuất hiện (hay đã chết, đã tẩu thoát); lần xuất hiện sau (ms Unix).
    Closed { opens_at: u64 },
    /// Cấp thấp hơn bậc đầu.
    TooLow { min_level: u16 },
}

/// Trạng thái một boss thế giới.
pub struct Pool {
    pub def: WorldBossDef,
    respawn_ms: u64,
    pub session: u32,
    pub phase: Phase,
    /// Lúc phiên hiện tại (hay vừa hết) bắt đầu.
    pub started: u64,
    /// Lúc boss tẩu thoát (có lịch hằng ngày).
    ends: Option<u64>,
    /// Lần xuất hiện sau, khi đang đóng.
    pub next_open: u64,
    pub hp: u32,
    parts: HashMap<i64, Part>,
    seq: u64,
    killer: Option<i64>,
    /// Kết thúc của các phiên gần đây (trận còn đánh dở của phiên cũ biết phiên đó hết thế nào).
    log: Vec<(u32, End)>,
    /// Quà chưa gửi thư, theo (phiên, nhân vật).
    prizes: HashMap<(u32, i64), Award>,
    /// Lúc gửi thư quà của từng phiên (lúc boss chết; lần thử lại sau lỗi).
    payouts: Vec<(u32, u64)>,
    /// Lần phát máu gần nhất; có máu mới chưa phát.
    sent_at: Option<u64>,
    pending: bool,
    events: Vec<Event>,
    /// Phiên vừa hết gần nhất (0: chưa có). Kết nối đang đánh hay đang chờ quà chờ kênh này.
    tx: watch::Sender<u32>,
}

impl Pool {
    /// Boss theo `def`; `respawn_secs` của spawn dùng khi không có lịch hằng ngày. Có lịch thì đang trong giờ là mở
    /// ngay; không có lịch thì mở ngay.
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
            tx: watch::channel(0).0,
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

    /// Lần bắt đầu hằng ngày đầu tiên sau `now`.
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

    /// Nhận kênh báo phiên hết (giá trị là phiên vừa hết).
    pub fn subscribe(&self) -> watch::Receiver<u32> {
        self.tx.subscribe()
    }

    /// Mở, đóng theo giờ. Việc cần báo nằm trong `events` (lấy ra bằng `tick`).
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
            for (id, mut a) in awards(&self.def, self.parts.values(), killer) {
                a.started = self.started;
                self.prizes.insert((self.session, id), a);
            }
            // Gửi thư ngay ở nhịp sau của đồng hồ (`due_payouts`), cho mọi người.
            self.payouts.push((self.session, now));
        }
        let leaders = (1..=self.def.tiers.len() as u8)
            .filter_map(|t| {
                let top = ranked(self.parts.values(), t).into_iter().next()?;
                Some((top.name.clone(), self.def.tier_label(t)))
            })
            .collect();
        self.events.push(Event::Ended {
            session: self.session,
            end,
            killer: killer
                .and_then(|k| self.parts.get(&k))
                .map(|p| p.name.clone()),
            leaders,
        });
        self.tx.send_replace(self.session);
    }

    /// Phiên `session` đã hết thế nào; `None` khi còn đang đánh.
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

    /// Máu chung của phiên `session` (đang mở), hoặc phiên đó đã hết thế nào.
    pub fn hp_of(&mut self, session: u32, now: u64) -> Result<u32, End> {
        self.advance(now);
        match self.outcome(session) {
            None => Ok(self.hp),
            Some(e) => Err(e),
        }
    }

    /// Vào đánh (thách đấu boss): boss phải đang mở, cấp phải thuộc một bậc. Lần đầu trong phiên thì ghi bậc theo
    /// cấp lúc này.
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
        });
        p.fighting = true;
        Ok(Joined {
            session: self.session,
            hp: self.hp,
            max_hp: self.def.hp,
        })
    }

    /// Hết trận của `id` (thắng, thua, bỏ chạy, mất kết nối): không còn tính là đang đánh.
    pub fn leave(&mut self, session: u32, id: i64) {
        if session == self.session {
            if let Some(p) = self.parts.get_mut(&id) {
                p.fighting = false;
            }
        }
    }

    /// Người `id` gây `amount` sát thương trong phiên `session`. Trừ vào máu chung dưới khoá của boss: không quá máu
    /// còn lại, về 0 thì boss chết đúng một lần (lần trừ đó là người kết liễu). Phiên đã hết thì không trừ gì.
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

    /// Những người đã vào đánh trong phiên (nhận BossHp, bảng kết quả).
    pub fn recipients(&self) -> Vec<i64> {
        let mut v: Vec<i64> = self.parts.keys().copied().collect();
        v.sort_unstable();
        v
    }

    pub fn part(&self, id: i64) -> Option<&Part> {
        self.parts.get(&id)
    }

    /// Mỗi nhịp đồng hồ (`server/boss.rs`, 100 ms): mở, đóng theo giờ; máu đang chờ phát (đã qua `HP_EVERY_MS`
    /// từ lần phát trước); các việc cần báo.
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

    /// Gửi lại phần quà chưa gửi được từ lúc `at` (ms Unix): database đang lỗi thì không thử lại mỗi tick.
    pub fn retry_at(&mut self, session: u32, id: i64, a: Award, at: u64) {
        self.prizes.insert((session, id), a);
        match self.payouts.iter_mut().find(|p| p.0 == session) {
            Some(p) => p.1 = p.1.min(at),
            None => self.payouts.push((session, at)),
        }
    }

    /// Quà chưa gửi của các phiên đã tới giờ gửi (lúc boss chết, hay lần thử lại sau lỗi): lấy ra để gửi thư.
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

    /// Bảng công trạng (gói BossBoard) như người `viewer` thấy.
    pub fn board(&self, spawn: u32, viewer: i64) -> Board {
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
                        .take(BOARD_ROWS)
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

/// Người của bậc `tier` theo sát thương giảm dần (bằng nhau thì ai vào trước đứng trên). Người chưa gây sát thương
/// không có hạng (game gốc: "Bạn - chưa gây sát thương").
fn ranked<'a>(parts: impl Iterator<Item = &'a Part>, tier: u8) -> Vec<&'a Part> {
    let mut v: Vec<&Part> = parts.filter(|p| p.tier == tier && p.damage > 0).collect();
    v.sort_by_key(|p| (std::cmp::Reverse(p.damage), p.seq));
    v
}

/// Quà khi boss chết: ai đủ ngưỡng bậc mình có quà tham gia của bậc; top `top` mỗi bậc (đủ ngưỡng) thêm
/// `top_reward`; người kết liễu (đủ ngưỡng) thêm `killer_reward`. Người không có gì thì không có mục.
pub fn awards<'a>(
    def: &WorldBossDef,
    parts: impl Iterator<Item = &'a Part> + Clone,
    killer: Option<i64>,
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
            let mut give = |title: String, kind: GiftKind, prize: &Prize| {
                if !prize.is_empty() {
                    a.titles.push(title);
                    a.prize.add(prize);
                    a.gifts.push(Gift {
                        kind,
                        tier,
                        range: range.clone(),
                        prize: prize.clone(),
                    });
                }
            };
            give(
                format!("Quà tham gia bậc {tier} ({})", def.tier_label(tier)),
                GiftKind::Join,
                &t.reward,
            );
            if rank < def.top as usize {
                give(
                    format!("Hạng {} bậc {tier}", rank + 1),
                    GiftKind::Top(rank as u32 + 1),
                    &def.top_reward,
                );
            }
            if killer == Some(p.id) {
                give("Kết liễu".to_string(), GiftKind::Killer, &def.killer_reward);
            }
            if !a.prize.is_empty() {
                out.insert(p.id, a);
            }
        }
    }
    out
}

/// Mọi boss thế giới của server, mỗi con một khoá (`Shared::bosses`).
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

    /// Khoá boss của spawn `spawn` (không phải boss thế giới thì `None`). Đừng giữ qua `.await`.
    pub fn get(&self, spawn: u32) -> Option<MutexGuard<'_, Pool>> {
        self.pools
            .get(&spawn)
            .map(|m| m.lock().unwrap_or_else(|e| e.into_inner()))
    }

    pub fn is_boss(&self, spawn: u32) -> bool {
        self.pools.contains_key(&spawn)
    }

    /// Các spawn là boss thế giới, tăng dần.
    pub fn spawns(&self) -> Vec<u32> {
        let mut v: Vec<u32> = self.pools.keys().copied().collect();
        v.sort_unstable();
        v
    }
}

/// Một dòng của bảng công trạng.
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
    /// Số người đã gây sát thương trong bậc.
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

/// Bảng công trạng, như "Kết quả Bạch Hổ" (`s2c/1275`) của game gốc.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Board {
    pub spawn: u32,
    /// 0 đang diễn ra, 1 boss đã bị tiêu diệt, 2 boss đã tẩu thoát, 3 chưa có phiên nào.
    pub state: u8,
    pub session: u32,
    /// Lúc phiên bắt đầu, lần xuất hiện sau (ms Unix; 0 khi không có).
    pub started: u64,
    pub next_open: u64,
    pub hp: u32,
    pub max_hp: u32,
    pub killer: Option<Killer>,
    pub tiers: Vec<TierBoard>,
    pub me: Option<Mine>,
}

/// BossHp: `u32 mã spawn, u32 phiên, u32 HP, u32 HP tối đa, u16 số người đang đánh, u16 số người đã tham gia`.
pub fn hp_body(spawn: u32, s: &Snapshot) -> Vec<u8> {
    Writer::new()
        .u32(spawn)
        .u32(s.session)
        .u32(s.hp)
        .u32(s.max_hp)
        .u16(s.fighting)
        .u16(s.players)
        .into_bytes()
}

/// BossBoard: `u32 mã spawn, u8 trạng thái, u32 phiên, u64 lúc bắt đầu, u64 lần xuất hiện sau, u32 HP, u32 HP tối
/// đa, u64 mã người kết liễu (0: không có), str tên, u8 bậc, u64 sát thương, u8 n bậc`; mỗi bậc: `u8 bậc, u16 cấp
/// từ, u16 cấp tới (0: không giới hạn), u64 ngưỡng, u32 số người, u8 m dòng`; mỗi dòng: `u32 hạng, u64 mã nhân vật,
/// str tên, u16 cấp, u64 sát thương`; rồi `u8 bậc của mình (0: chưa đánh), u32 hạng (0: chưa gây sát thương), u64
/// sát thương, u8 đạt ngưỡng`.
pub fn board_body(b: &Board) -> Vec<u8> {
    let k = b.killer.as_ref();
    let mut w = Writer::new()
        .u32(b.spawn)
        .u8(b.state)
        .u32(b.session)
        .u64(b.started)
        .u64(b.next_open)
        .u32(b.hp)
        .u32(b.max_hp)
        .u64(k.map_or(0, |k| k.id as u64))
        .str(k.map_or("", |k| k.name.as_str()))
        .u8(k.map_or(0, |k| k.tier))
        .u64(k.map_or(0, |k| k.damage))
        .u8(b.tiers.len() as u8);
    for t in &b.tiers {
        w = w
            .u8(t.tier)
            .u16(t.min_level)
            .u16(t.max_level)
            .u64(t.threshold)
            .u32(t.count)
            .u8(t.rows.len() as u8);
        for r in &t.rows {
            w = w
                .u32(r.rank)
                .u64(r.id as u64)
                .str(&r.name)
                .u16(r.level)
                .u64(r.damage);
        }
    }
    let me = b.me.unwrap_or(Mine {
        tier: 0,
        rank: 0,
        damage: 0,
        reached: false,
    });
    w.u8(me.tier)
        .u32(me.rank)
        .u64(me.damage)
        .u8(me.reached as u8)
        .into_bytes()
}

/// BossReward: `u32 mã spawn, str tên boss, u8 n, n × str danh hiệu, u8 m, m × str phần thưởng` ("5000 Xu",
/// "2 Bình máu nhỏ").
pub fn reward_body(spawn: u32, boss: &str, titles: &[String], lines: &[String]) -> Vec<u8> {
    let w = Writer::new().u32(spawn).str(boss).u8(titles.len() as u8);
    let w = titles.iter().fold(w, |w, t| w.str(t)).u8(lines.len() as u8);
    lines.iter().fold(w, |w, l| w.str(l)).into_bytes()
}

/// Gói boss thế giới cho test và client thử.
pub mod client {
    use super::*;

    /// BossBoard (c2s): `u32 mã spawn`.
    pub fn ask_board(spawn: u32) -> Vec<u8> {
        spawn.to_be_bytes().to_vec()
    }

    /// BossHp: `(mã spawn, máu)`.
    pub fn hp(payload: &[u8]) -> Option<(u32, Snapshot)> {
        let mut rd = Reader::new(payload);
        let spawn = rd.u32()?;
        let s = Snapshot {
            session: rd.u32()?,
            hp: rd.u32()?,
            max_hp: rd.u32()?,
            fighting: rd.u16()?,
            players: rd.u16()?,
        };
        rd.done().then_some((spawn, s))
    }

    pub fn board(payload: &[u8]) -> Option<Board> {
        let mut rd = Reader::new(payload);
        let (spawn, state, session, started, next_open, hp, max_hp) = (
            rd.u32()?,
            rd.u8()?,
            rd.u32()?,
            rd.u64()?,
            rd.u64()?,
            rd.u32()?,
            rd.u32()?,
        );
        let (kid, kname, ktier, kdamage) = (rd.u64()? as i64, rd.str()?, rd.u8()?, rd.u64()?);
        let tiers = (0..rd.u8()?)
            .map(|_| {
                let (tier, min_level, max_level, threshold, count) =
                    (rd.u8()?, rd.u16()?, rd.u16()?, rd.u64()?, rd.u32()?);
                let rows = (0..rd.u8()?)
                    .map(|_| {
                        Some(Row {
                            rank: rd.u32()?,
                            id: rd.u64()? as i64,
                            name: rd.str()?,
                            level: rd.u16()?,
                            damage: rd.u64()?,
                        })
                    })
                    .collect::<Option<Vec<_>>>()?;
                Some(TierBoard {
                    tier,
                    min_level,
                    max_level,
                    threshold,
                    count,
                    rows,
                })
            })
            .collect::<Option<Vec<_>>>()?;
        let (tier, rank, damage, reached) = (rd.u8()?, rd.u32()?, rd.u64()?, rd.u8()? == 1);
        let b = Board {
            spawn,
            state,
            session,
            started,
            next_open,
            hp,
            max_hp,
            killer: (kid != 0).then_some(Killer {
                id: kid,
                name: kname,
                tier: ktier,
                damage: kdamage,
            }),
            tiers,
            me: (tier != 0).then_some(Mine {
                tier,
                rank,
                damage,
                reached,
            }),
        };
        rd.done().then_some(b)
    }

    /// BossReward: `(mã spawn, tên boss, danh hiệu, phần thưởng)`.
    pub fn reward(payload: &[u8]) -> Option<(u32, String, Vec<String>, Vec<String>)> {
        let mut rd = Reader::new(payload);
        let (spawn, boss) = (rd.u32()?, rd.str()?);
        let titles = (0..rd.u8()?)
            .map(|_| rd.str())
            .collect::<Option<Vec<_>>>()?;
        let lines = (0..rd.u8()?)
            .map(|_| rd.str())
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some((spawn, boss, titles, lines))
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use std::sync::Arc;

    /// 21/11/2026 21:00 giờ Việt Nam (14:00 UTC), giờ Bạch Hổ của BH2.
    const NINE_PM: u64 = 1_795_269_600_000;
    const MIN: u64 = 60_000;

    fn def(hp: u32) -> WorldBossDef {
        WorldBossDef {
            spawn: 9,
            hp,
            daily: None,
            open_mins: 60,
            top: 5,
            tiers: vec![
                BossTier {
                    min_level: 1,
                    max_level: 50,
                    threshold: 30,
                    reward: Prize {
                        xu: 100,
                        xu_khoa: 0,
                        items: vec![(1, 1)],
                    },
                },
                BossTier {
                    min_level: 51,
                    max_level: u16::MAX,
                    threshold: 50,
                    reward: Prize {
                        xu: 300,
                        xu_khoa: 0,
                        items: Vec::new(),
                    },
                },
            ],
            top_reward: Prize {
                xu: 1_000,
                xu_khoa: 0,
                items: Vec::new(),
            },
            killer_reward: Prize {
                xu: 0,
                xu_khoa: 0,
                items: vec![(2, 3)],
            },
        }
    }

    fn open_pool(hp: u32) -> Pool {
        Pool::new(def(hp), 30, NINE_PM)
    }

    #[test]
    fn hits_clamp_at_zero_and_the_boss_dies_once() {
        let mut p = open_pool(100);
        let s = p.join(1, "An", 10, NINE_PM).unwrap();
        assert_eq!(
            s,
            Joined {
                session: 1,
                hp: 100,
                max_hp: 100
            }
        );
        p.join(2, "Bình", 60, NINE_PM).unwrap();
        let h = p.hit(1, 1, 70, NINE_PM);
        assert_eq!((h.credited, h.hp, h.killed, h.over), (70, 30, false, None));
        // Lần trừ quá máu còn lại: chỉ tính phần còn lại, boss chết, người này kết liễu.
        let h = p.hit(1, 2, 45, NINE_PM + 1);
        assert_eq!(
            (h.credited, h.hp, h.killed, h.over),
            (30, 0, true, Some(End::Killed))
        );
        // Nước đến sau khi boss chết: không trừ gì, không chết lần nữa.
        let h = p.hit(1, 1, 50, NINE_PM + 2);
        assert_eq!(
            (h.credited, h.killed, h.over),
            (0, false, Some(End::Killed))
        );
        assert_eq!(p.hp_of(1, NINE_PM + 2), Err(End::Killed));
        assert_eq!(p.part(1).unwrap().damage, 70);
        assert_eq!(p.part(2).unwrap().damage, 30);
        let (events, _) = p.tick(NINE_PM + 3);
        let ended: Vec<_> = events
            .iter()
            .filter(|e| matches!(e, Event::Ended { .. }))
            .collect();
        assert_eq!(ended.len(), 1, "đúng một lần boss chết");
        assert!(matches!(
            ended[0],
            Event::Ended { end: End::Killed, killer: Some(k), .. } if k == "Bình"
        ));
        assert!(p.tick(NINE_PM + 4).0.is_empty());
        // Phiên đã hết: kênh báo phiên 1.
        assert_eq!(*p.subscribe().borrow(), 1);
        assert_eq!(
            p.join(3, "Cường", 10, NINE_PM + 5),
            Err(JoinError::Closed {
                opens_at: NINE_PM + 1 + 30_000
            })
        );
    }

    /// Nhiều luồng cùng đánh: tổng sát thương được tính đúng bằng máu, không âm, đúng một người kết liễu.
    #[test]
    fn concurrent_damage_is_atomic() {
        let mut cat = Catalog::sample();
        cat.world_bosses = vec![WorldBossDef {
            spawn: 1,
            ..def(10_007)
        }];
        let bosses = Arc::new(Bosses::new(&cat, NINE_PM));
        for id in 1..=8 {
            bosses
                .get(1)
                .unwrap()
                .join(id, &format!("P{id}"), 10, NINE_PM)
                .unwrap();
        }
        let threads: Vec<_> = (1..=8i64)
            .map(|id| {
                let b = bosses.clone();
                std::thread::spawn(move || {
                    let (mut credited, mut kills) = (0u64, 0);
                    for k in 0..1000 {
                        let h = b.get(1).unwrap().hit(1, id, 3 + id as u64, NINE_PM + k);
                        credited += h.credited as u64;
                        kills += h.killed as u32;
                    }
                    (credited, kills)
                })
            })
            .collect();
        let (total, kills) = threads
            .into_iter()
            .map(|t| t.join().unwrap())
            .fold((0, 0), |a, b| (a.0 + b.0, a.1 + b.1));
        assert_eq!(total, 10_007);
        assert_eq!(kills, 1);
        let pool = bosses.get(1).unwrap();
        assert_eq!(pool.hp, 0);
        let sum: u64 = (1..=8).map(|id| pool.part(id).unwrap().damage).sum();
        assert_eq!(sum, 10_007);
    }

    /// Máu chung phát tối đa mỗi `HP_EVERY_MS`; máu cuối luôn tới (nhịp đồng hồ), lúc boss chết phát ngay.
    #[test]
    fn hp_broadcasts_are_throttled_and_the_last_value_arrives() {
        let mut p = open_pool(1_000);
        p.join(1, "An", 10, NINE_PM).unwrap();
        let t = NINE_PM;
        assert_eq!(p.hit(1, 1, 10, t).broadcast.map(|s| s.hp), Some(990));
        assert_eq!(p.hit(1, 1, 10, t + 100).broadcast, None);
        assert_eq!(p.hit(1, 1, 10, t + 200).broadcast, None);
        assert_eq!(p.tick(t + 250).1, None, "chưa tới lúc");
        let s = p.tick(t + HP_EVERY_MS).1.unwrap();
        assert_eq!((s.hp, s.fighting, s.players), (970, 1, 1));
        assert_eq!(p.tick(t + 2 * HP_EVERY_MS).1, None, "không có gì mới");
        p.hit(1, 1, 10, t + 2 * HP_EVERY_MS + 1);
        p.hit(1, 1, 10, t + 2 * HP_EVERY_MS + 2);
        // Lần chết phát ngay dù chưa qua `HP_EVERY_MS`.
        let h = p.hit(1, 1, 5_000, t + 2 * HP_EVERY_MS + 3);
        assert_eq!(h.broadcast.map(|s| s.hp), Some(0));
        assert_eq!(p.tick(t + 10 * HP_EVERY_MS).1, None);
    }

    /// Quà theo sát thương: đủ ngưỡng bậc mình mới có; top mỗi bậc, người kết liễu thêm quà.
    #[test]
    fn rewards_follow_damage_tiers_top_and_killer() {
        let mut d = def(1_000);
        d.top = 1;
        let mut p = Pool::new(d, 30, NINE_PM);
        let t = NINE_PM;
        for (id, name, level) in [
            (1, "An", 10),
            (2, "Bình", 20),
            (3, "Cường", 60),
            (4, "Dũng", 70),
        ] {
            p.join(id, name, level, t).unwrap();
        }
        p.hit(1, 1, 40, t); // bậc 1, đủ ngưỡng 30
        p.hit(1, 2, 400, t); // bậc 1
        p.hit(1, 3, 20, t); // bậc 2, dưới ngưỡng 50
        p.hit(1, 4, 60, t); // bậc 2, hạng 1
        let h = p.hit(1, 1, 10_000, t + 1); // An kết liễu: còn 480
        assert!(h.killed);
        // Thư gửi ngay ở nhịp sau của đồng hồ, cho mọi người có quà.
        let due = p.due_payouts(t + 1);
        let get = |id| due.iter().find(|d| d.1 == id).map(|d| d.2.clone());
        let an = get(1).unwrap();
        assert_eq!(
            an.titles,
            ["Quà tham gia bậc 1 (cấp 1–50)", "Hạng 1 bậc 1", "Kết liễu"]
        );
        assert_eq!(
            an.prize,
            Prize {
                xu: 1_100,
                xu_khoa: 0,
                items: vec![(1, 1), (2, 3)]
            }
        );
        assert_eq!(
            an.gifts.iter().map(|g| g.kind).collect::<Vec<_>>(),
            [GiftKind::Join, GiftKind::Top(1), GiftKind::Killer],
            "mỗi phần quà một thư"
        );
        assert_eq!(an.started, NINE_PM);
        let binh = get(2).unwrap();
        assert_eq!(
            binh.titles,
            ["Quà tham gia bậc 1 (cấp 1–50)"],
            "hạng 2 bậc 1 khi top = 1: không có quà top"
        );
        assert_eq!(binh.prize.xu, 100);
        assert_eq!(get(3), None, "dưới ngưỡng");
        assert_eq!(get(4).unwrap().prize.xu, 1_300);
        assert_eq!(due.len(), 3);
        assert!(
            p.due_payouts(t + 10 * PAYOUT_RETRY_MS).is_empty(),
            "mỗi phần quà lấy ra một lần"
        );
        // Gửi lỗi: trả lại, thử lại sau `PAYOUT_RETRY_MS`.
        p.retry_at(1, 4, get(4).unwrap(), t + 1 + PAYOUT_RETRY_MS);
        assert!(p.due_payouts(t + 2).is_empty());
        assert_eq!(p.due_payouts(t + 1 + PAYOUT_RETRY_MS).len(), 1);
        // Thư quà tham gia đúng chữ game gốc; vật phẩm đã khoá; khoá chống trùng theo boss, phiên, loại quà.
        let cat = Catalog::sample();
        let m = an.gifts[0].mail(&cat, 9, "Bạch Hổ Thống Lĩnh", NINE_PM);
        assert_eq!(m.title, "Quà tham gia Bạch Hổ Thống Lĩnh");
        assert_eq!(
            m.body,
            "Bạn đã đánh Bạch Hổ Thống Lĩnh ngày 21/11/2026 đủ ngưỡng tham gia của bậc 1-50"
        );
        assert_eq!(m.key, Some(format!("boss:9:{NINE_PM}:join")));
        assert_eq!((m.xu, m.sender.as_str()), (100, crate::mail::SYSTEM));
        assert_eq!((m.items[0].item_id, m.items[0].locked), (1, true));
        let k = an.gifts[2].mail(&cat, 9, "Bạch Hổ Thống Lĩnh", NINE_PM);
        assert_eq!(k.title, "Quà kết liễu Bạch Hổ Thống Lĩnh");
        assert_eq!((k.items[0].item_id, k.items[0].qty), (2, 3));

        // Bảng công trạng như người xem thấy.
        let b = p.board(9, 3);
        assert_eq!((b.state, b.session, b.hp, b.max_hp), (1, 1, 0, 1_000));
        let k = b.killer.clone().unwrap();
        assert_eq!((k.name.as_str(), k.tier, k.damage), ("An", 1, 520));
        assert_eq!(b.tiers[0].rows[0].name, "An");
        assert_eq!(b.tiers[1].max_level, 0, "bậc cuối không giới hạn");
        assert_eq!(
            b.tiers[1]
                .rows
                .iter()
                .map(|r| (r.rank, r.name.as_str(), r.damage))
                .collect::<Vec<_>>(),
            [(1, "Dũng", 60), (2, "Cường", 20)]
        );
        assert_eq!(
            b.me,
            Some(Mine {
                tier: 2,
                rank: 2,
                damage: 20,
                reached: false
            })
        );
        assert_eq!(client::board(&board_body(&b)), Some(b));
    }

    /// Hết giờ mà boss chưa chết thì tẩu thoát, không ai có quà; boss xuất hiện lại theo lịch.
    #[test]
    fn a_daily_boss_opens_escapes_and_comes_back() {
        let mut d = def(1_000);
        d.daily = Some("21:00".into());
        // 20:00: chưa mở, lần tới 21:00 hôm nay.
        let mut p = Pool::new(d.clone(), 30, NINE_PM - 60 * MIN);
        assert_eq!(p.phase, Phase::Waiting);
        assert_eq!(
            p.join(1, "An", 10, NINE_PM - MIN),
            Err(JoinError::Closed { opens_at: NINE_PM })
        );
        let (events, _) = p.tick(NINE_PM);
        assert_eq!(events, [Event::Opened { session: 1 }]);
        p.join(1, "An", 10, NINE_PM + MIN).unwrap();
        p.hit(1, 1, 999, NINE_PM + MIN);
        // 22:00: tẩu thoát.
        assert_eq!(p.hp_of(1, NINE_PM + 60 * MIN), Err(End::Escaped));
        let (events, _) = p.tick(NINE_PM + 60 * MIN);
        assert!(matches!(
            events[..],
            [Event::Ended {
                end: End::Escaped,
                killer: None,
                ..
            }]
        ));
        assert!(p.due_payouts(NINE_PM + 120 * MIN).is_empty());
        assert_eq!(p.next_open, NINE_PM + 24 * 60 * MIN, "21:00 hôm sau");
        let (events, _) = p.tick(NINE_PM + 24 * 60 * MIN);
        assert_eq!(events, [Event::Opened { session: 2 }]);
        assert_eq!(p.hp, 1_000);
        assert!(p.part(1).is_none(), "phiên mới, bảng mới");
        // Server chạy lại giữa giờ: mở ngay, tẩu thoát đúng 22:00.
        let mut q = Pool::new(d, 30, NINE_PM + 30 * MIN);
        assert_eq!(q.phase, Phase::Open);
        assert!(
            q.tick(NINE_PM + 30 * MIN).0.is_empty(),
            "mở lúc chạy không báo"
        );
        assert_eq!(q.hp_of(1, NINE_PM + 60 * MIN - 1), Ok(1_000));
        assert_eq!(q.hp_of(1, NINE_PM + 60 * MIN), Err(End::Escaped));
    }

    /// Không có lịch: chết thì xuất hiện lại sau `respawn_secs`, phiên mới; trận còn đánh dở của phiên cũ biết phiên
    /// đó đã hết.
    #[test]
    fn without_a_schedule_the_boss_respawns() {
        let mut p = open_pool(10);
        p.join(1, "An", 10, NINE_PM).unwrap();
        assert!(p.hit(1, 1, 10, NINE_PM).killed);
        assert_eq!(p.board(9, 1).next_open, NINE_PM + 30_000);
        assert_eq!(p.hp_of(1, NINE_PM + 29_999), Err(End::Killed));
        let (events, _) = p.tick(NINE_PM + 30_000);
        assert_eq!(events[1..], [Event::Opened { session: 2 }]);
        assert_eq!(p.hp_of(1, NINE_PM + 30_001), Err(End::Killed));
        assert_eq!(p.hp_of(2, NINE_PM + 30_001), Ok(10));
        assert_eq!(p.hit(1, 1, 5, NINE_PM + 30_002).credited, 0);
        assert_eq!(
            p.join(2, "Bình", 0, NINE_PM + 30_003),
            Err(JoinError::TooLow { min_level: 1 })
        );
    }

    #[test]
    fn the_bach_ho_defaults_are_the_measured_tiers() {
        let d: WorldBossDef = toml::from_str("spawn = 1\nhp = 4000000\ndaily = \"21:00\"").unwrap();
        assert_eq!(d.daily_minute(), Some(Ok(21 * 60)));
        assert_eq!((d.open_mins, d.top), (60, 5));
        let tiers: Vec<_> = d
            .tiers
            .iter()
            .map(|t| (t.min_level, t.max_level, t.threshold))
            .collect();
        assert_eq!(
            tiers,
            [
                (30, 50, 3_000),
                (51, 100, 12_000),
                (101, 150, 30_000),
                (151, u16::MAX, 30_000)
            ]
        );
        assert_eq!(d.tier_of(29), None);
        assert_eq!(d.tier_of(68), Some(2));
        assert_eq!(d.tier_label(4), "cấp 151+");
        assert_eq!(
            (d.tier_range(2), d.tier_range(4)),
            ("51-100".into(), "151+".into())
        );
        // Quà tham gia như BH2 (bậc 2): 5.000 Xu khóa + 1 Đá cấp 5.
        assert_eq!(
            d.tiers[1].reward,
            Prize {
                xu: 0,
                xu_khoa: 5_000,
                items: vec![(STONE_5, 1)]
            }
        );
        let bad = WorldBossDef {
            daily: Some("9h".into()),
            ..d
        };
        assert!(bad.daily_minute().unwrap().is_err());
    }

    #[test]
    fn packets_read_back() {
        let s = Snapshot {
            session: 3,
            hp: 7,
            max_hp: 9,
            fighting: 2,
            players: 4,
        };
        assert_eq!(client::hp(&hp_body(11, &s)), Some((11, s)));
        let titles = vec!["Kết liễu".to_string()];
        let lines = vec!["5000 Xu".to_string()];
        assert_eq!(
            client::reward(&reward_body(11, "Bạch Hổ", &titles, &lines)),
            Some((11, "Bạch Hổ".into(), titles, lines))
        );
    }
}
