//! Boss bản đồ máu chung (`[[map_boss]]`, docs/rules/boss.md#boss-bản-đồ): mỗi con đứng ở một khu, ai ở khu đó cũng
//! đánh vào cùng một thanh máu. Cấu hình đọc lại mỗi lần `sync` (admin đổi lúc chạy được). Thời gian: ms Unix truyền vào.

use std::collections::{BTreeMap, HashMap, HashSet};
use std::ops::RangeInclusive;

use serde::{Deserialize, Serialize};

use super::{BossText, DAY_MS, VN_MS};
use crate::battle::PctBlow;
use crate::common::Date;
use crate::data::{Catalog, REWARD_ITEMS_MAX, XU_MAX};
use crate::items::Grant;
use crate::mail::{MailItem, NewMail};
use crate::rng::Rng;
use crate::wallet::Currency;
use crate::zones::ZONES;

/// Khu mặc định: boss của game gốc báo "khu 0, 1, …, 9" [Đo 08-server-map-zone].
pub const DEFAULT_ZONES: u8 = 10;
pub const RESPAWN_MAX_SECS: u32 = 7 * 86_400;
/// Boss lang thang đang sống: mặc định cứ chừng này lại báo cả server "… vẫn đang …" (s2c/45 gốc báo định kỳ; nhịp gốc
/// chưa đo). Admin sửa trong khoảng `ROAM_REMIND_RANGE`, hay 0 để không nhắc.
pub const ROAM_REMIND_SECS: u32 = 600;
pub const ROAM_REMIND_RANGE: RangeInclusive<u32> = 60..=86_400;
/// Trận tính giờ với boss lang thang (chủ game 18/12): mặc định mỗi đòn 30–50% máu tối đa, 10% đòn đấm chết luôn.
pub const ROAM_BLOW_PCT: [u8; 2] = [30, 50];
pub const ROAM_KILL_PCT: u8 = 10;
/// Trận theo lượt (chủ game 19/12): boss đánh khi nước của nó ăn kiếm, khoảng 1/5 số nước theo mô phỏng.
pub const ROAM_TURN_BLOW_PCT: [u8; 2] = [10, 15];
pub const ROAM_TURN_KILL_PCT: u8 = 3;
/// Boss chết thì mỗi người gây từ chừng này sát thương được một phần quà admin đặt (`prizes`).
pub const ROAM_LOOT_MIN: u64 = 10_000;
/// Trần của `prizes`: số loại phần quà, tổng số phần (`count` cộng lại).
pub const ROAM_PRIZE_KINDS_MAX: usize = 50;
pub const ROAM_PRIZES_MAX: u32 = 500;

/// Cách đánh của boss lang thang, admin chọn từng con (chủ game 19/12).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Default, Serialize, Deserialize)]
#[serde(rename_all = "snake_case")]
pub enum RoamFight {
    /// Theo lượt như boss bản đồ thường.
    #[default]
    Turns,
    /// Trận tính giờ như Bạch Hổ.
    Timed,
}

impl RoamFight {
    fn is_default(&self) -> bool {
        *self == Self::default()
    }
}

/// Luật trận với boss lang thang, chốt lúc vào trận: admin đổi giữa chừng thì trận đang đánh giữ luật cũ.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct RoamRules {
    pub fight: RoamFight,
    pub blow: PctBlow,
}

/// Một món có thể ra trong một phần quà của boss lang thang. Mã tiền (Xu, Xu khóa, Kim) vào tiền của thư.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct RoamPick {
    pub item: u32,
    /// Vật phẩm tới 65.535, tiền tới `XU_MAX`.
    #[serde(default = "one_u64")]
    pub qty: u64,
    /// Trọng số bốc trong phần quà (cùng đơn vị với các món khác của phần đó).
    #[serde(default = "one")]
    pub weight: u32,
    /// Vật phẩm vào thư đã khoá giao dịch (tiền thì bỏ qua).
    #[serde(default = "yes")]
    pub locked: bool,
}

/// Một loại phần quà: `count` phần giống nhau, người nhận một phần được đúng một món trong `picks`, bốc theo `weight`.
#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct RoamPrize {
    #[serde(default = "one")]
    pub count: u32,
    pub picks: Vec<RoamPick>,
}

/// Bốc một món trong `picks` theo `weight`; mọi trọng số bằng 0 thì không có món nào.
fn roll(picks: &[RoamPick], rng: &mut Rng) -> Option<RoamPick> {
    let total: u64 = picks.iter().map(|p| p.weight as u64).sum();
    if total == 0 {
        return None;
    }
    let mut at = (rng.next_f64() * total as f64) as u64;
    picks
        .iter()
        .find(|p| {
            let hit = at < p.weight as u64;
            at -= (p.weight as u64).min(at);
            hit
        })
        .or_else(|| picks.iter().rev().find(|p| p.weight > 0))
        .copied()
}

fn one() -> u32 {
    1
}

fn one_u64() -> u64 {
    1
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct MapBossDef {
    /// `[[spawn]]` của con boss (quái `boss = true`).
    pub spawn: u32,
    #[serde(default = "yes")]
    pub enabled: bool,
    /// Máu chung mỗi con; không khai thì lấy `hp` của quái.
    #[serde(default)]
    pub hp: Option<u32>,
    /// Khu boss được xuất hiện; không khai thì khu 0–9.
    #[serde(default = "default_zones")]
    pub zones: Vec<u8>,
    /// Số con sống cùng lúc (mỗi con một khu khác nhau trong `zones`); 0 hay không khai: mọi khu của `zones`.
    #[serde(default)]
    pub count: u8,
    /// Một con chết thì bao lâu sau con mới xuất hiện; không khai thì `respawn_secs` của spawn.
    #[serde(default)]
    pub respawn_secs: Option<u32>,
    /// Chỗ đứng (x, y) bốc ngẫu nhiên mỗi lần một con xuất hiện; không khai thì x, y của spawn. Game gốc cho boss ra lại
    /// ở ô khác sau mỗi lần bị hạ (docs/app/mob-paths.md#boss).
    #[serde(default, skip_serializing_if = "Vec::is_empty")]
    pub spots: Vec<[u16; 2]>,
    /// Boss lang thang (docs/rules/boss.md#boss-lang-thang): mọi `[[map_boss]]` cùng tên `roam` là một con duy nhất của
    /// cả server, mỗi spawn là một bản đồ nó có thể đứng. Lúc nào cũng chỉ một con sống (ở một khu của một spawn, `count`
    /// bỏ qua); bị hạ thì sau `respawn_secs` của spawn vừa chết, con mới ra ở spawn khác (khi nhóm có hơn một spawn).
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub roam: Option<String>,
    /// Boss lang thang: đánh theo lượt (mặc định) hay tính giờ.
    #[serde(default, skip_serializing_if = "RoamFight::is_default")]
    pub fight: RoamFight,
    /// Boss lang thang, trận theo lượt: mỗi đòn trừ [ít, nhiều]% máu tối đa; không khai: [`ROAM_TURN_BLOW_PCT`].
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub turn_blow_pct: Option<[u8; 2]>,
    /// Boss lang thang, trận theo lượt: % đòn trừ hết máu; không khai: [`ROAM_TURN_KILL_PCT`].
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub turn_kill_pct: Option<u8>,
    /// Boss lang thang, trận tính giờ: mỗi đòn trừ [ít, nhiều]% máu tối đa; không khai: [`ROAM_BLOW_PCT`].
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub blow_pct: Option<[u8; 2]>,
    /// Boss lang thang, trận tính giờ: % đòn trừ hết máu; không khai: [`ROAM_KILL_PCT`].
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub kill_pct: Option<u8>,
    /// Boss lang thang: bao lâu nhắc "vẫn đang …" một lần khi còn sống, 0 là không nhắc; không khai: [`ROAM_REMIND_SECS`].
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub remind_secs: Option<u32>,
    /// Boss lang thang: các loại phần quà chia khi chết (docs/rules/boss.md#boss-lang-thang); trống thì không ai được gì.
    #[serde(default, skip_serializing_if = "Vec::is_empty")]
    pub prizes: Vec<RoamPrize>,
    /// Boss lang thang: sát thương tối thiểu để được chia quà; không khai: [`ROAM_LOOT_MIN`].
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub loot_min: Option<u64>,
    /// Boss lang thang: quà kết liễu, người hạ boss (đủ `loot_min`) được thêm một món bốc theo `weight`, ngoài phần quà
    /// chia; trống thì không có (chủ game 18/12).
    #[serde(default, skip_serializing_if = "Vec::is_empty")]
    pub last_hit: Vec<RoamPick>,
}

fn yes() -> bool {
    true
}

fn default_zones() -> Vec<u8> {
    (0..DEFAULT_ZONES).collect()
}

impl MapBossDef {
    /// Boss bản đồ thường (không lang thang) máu `hp` ở các khu `zones`, ra lại sau `respawn_secs`, đứng ở một trong
    /// `spots` (trống: chỗ của spawn). Tranh Bá dựng Đại Thú Vương bằng hàm này (`clan::war::WarRules::boss_def`).
    pub fn plain(
        spawn: u32,
        hp: u32,
        zones: Vec<u8>,
        respawn_secs: u32,
        spots: Vec<[u16; 2]>,
    ) -> MapBossDef {
        MapBossDef {
            spawn,
            enabled: true,
            hp: Some(hp),
            zones,
            count: 0,
            respawn_secs: Some(respawn_secs),
            spots,
            roam: None,
            fight: RoamFight::default(),
            turn_blow_pct: None,
            turn_kill_pct: None,
            blow_pct: None,
            kill_pct: None,
            remind_secs: None,
            prizes: Vec::new(),
            loot_min: None,
            last_hit: Vec::new(),
        }
    }

    /// Số con muốn có; boss lang thang luôn 1 (cả nhóm chung một con, `count` không dùng).
    pub fn count(&self) -> usize {
        if self.roam.is_some() {
            return 1;
        }
        match self.count {
            0 => self.zones.len(),
            n => (n as usize).min(self.zones.len()),
        }
    }

    pub fn max_hp(&self, cat: &Catalog) -> u32 {
        self.hp.unwrap_or_else(|| {
            cat.spawn(self.spawn)
                .and_then(|s| cat.mob(s.mob))
                .map_or(1, |m| m.hp)
                .max(1)
        })
    }

    /// Luật trận của boss lang thang; boss bản đồ thường `None` (theo lượt, đòn theo Tấn công).
    pub fn roam_rules(&self) -> Option<RoamRules> {
        self.roam.as_ref()?;
        let ([lo, hi], kill) = match self.fight {
            RoamFight::Turns => (
                self.turn_blow_pct.unwrap_or(ROAM_TURN_BLOW_PCT),
                self.turn_kill_pct.unwrap_or(ROAM_TURN_KILL_PCT),
            ),
            RoamFight::Timed => (
                self.blow_pct.unwrap_or(ROAM_BLOW_PCT),
                self.kill_pct.unwrap_or(ROAM_KILL_PCT),
            ),
        };
        Some(RoamRules {
            fight: self.fight,
            blow: PctBlow { lo, hi, kill },
        })
    }

    /// Nhịp nhắc khi boss lang thang còn sống; `None`: không nhắc.
    pub fn remind_ms(&self) -> Option<u64> {
        match self.remind_secs.unwrap_or(ROAM_REMIND_SECS) {
            0 => None,
            s => Some(s as u64 * 1_000),
        }
    }

    /// Tổng số phần quà (`count` cộng lại).
    pub fn prize_count(&self) -> u64 {
        self.prizes.iter().map(|p| p.count as u64).sum()
    }

    /// Sát thương tối thiểu để được chia quà (ít nhất 1: người không gây gì không được).
    pub fn loot_min(&self) -> u64 {
        self.loot_min.unwrap_or(ROAM_LOOT_MIN).max(1)
    }

    pub fn respawn_ms(&self, cat: &Catalog) -> u64 {
        let secs = self
            .respawn_secs
            .unwrap_or_else(|| cat.spawn(self.spawn).map_or(60, |s| s.respawn_secs));
        secs as u64 * 1_000
    }
}

pub fn map_problems(cat: &Catalog, out: &mut Vec<String>) {
    let mut seen = HashSet::new();
    for b in &cat.map_bosses {
        let at = format!("map_boss {}", b.spawn);
        if !seen.insert(b.spawn) {
            out.push(format!("{at}: spawn bị khai hai lần"));
        }
        match cat.spawn(b.spawn).and_then(|s| cat.mob(s.mob)) {
            None => out.push(format!("{at}: spawn {} không có", b.spawn)),
            Some(m) if !m.boss => out.push(format!("{at}: quái {} không phải boss", m.id)),
            Some(_) => {}
        }
        if cat.world_boss(b.spawn).is_some() {
            out.push(format!("{at}: spawn đã là world_boss"));
        }
        if b.hp == Some(0) {
            out.push(format!("{at}: hp phải lớn hơn 0"));
        }
        if b.zones.is_empty() {
            out.push(format!("{at}: zones không được trống"));
        }
        if b.zones.iter().any(|&z| z >= ZONES) {
            out.push(format!("{at}: khu phải nhỏ hơn {ZONES}"));
        }
        if b.zones.iter().collect::<HashSet<_>>().len() != b.zones.len() {
            out.push(format!("{at}: zones có khu trùng"));
        }
        if let Some(s) = cat.spawn(b.spawn) {
            for &[x, y] in &b.spots {
                if !cat.inside(s.map, x, y) {
                    out.push(format!("{at}: chỗ ({x}, {y}) nằm ngoài bản đồ {}", s.map));
                }
            }
        }
        if b.roam.as_deref().is_some_and(|r| r.trim().is_empty()) {
            out.push(format!("{at}: roam không được trống"));
        }
        for (key, blow) in [("blow_pct", b.blow_pct), ("turn_blow_pct", b.turn_blow_pct)] {
            if blow.is_some_and(|[lo, hi]| lo == 0 || lo > hi || hi > 100) {
                out.push(format!(
                    "{at}: {key} cần [ít, nhiều] với 1 ≤ ít ≤ nhiều ≤ 100"
                ));
            }
        }
        for (key, kill) in [("kill_pct", b.kill_pct), ("turn_kill_pct", b.turn_kill_pct)] {
            if kill.is_some_and(|k| k > 100) {
                out.push(format!("{at}: {key} phải từ 0 tới 100"));
            }
        }
        if b.remind_secs
            .is_some_and(|s| s != 0 && !ROAM_REMIND_RANGE.contains(&s))
        {
            out.push(format!(
                "{at}: remind_secs phải là 0 (không nhắc) hay từ {} tới {}",
                ROAM_REMIND_RANGE.start(),
                ROAM_REMIND_RANGE.end()
            ));
        }
        let roam_only = !b.fight.is_default()
            || b.blow_pct.is_some()
            || b.kill_pct.is_some()
            || b.turn_blow_pct.is_some()
            || b.turn_kill_pct.is_some()
            || b.remind_secs.is_some()
            || b.loot_min.is_some()
            || !b.prizes.is_empty()
            || !b.last_hit.is_empty();
        if b.roam.is_none() && roam_only {
            out.push(format!(
                "{at}: fight, blow_pct, kill_pct, turn_blow_pct, turn_kill_pct, remind_secs, loot_min, prizes, last_hit chỉ dùng cho boss lang thang (roam)"
            ));
        }
        prize_problems(cat, b, &at, out);
        if b.count as usize > b.zones.len() {
            out.push(format!("{at}: count lớn hơn số khu của zones"));
        }
        if b.respawn_secs
            .is_some_and(|s| s == 0 || s > RESPAWN_MAX_SECS)
        {
            out.push(format!(
                "{at}: respawn_secs phải từ 1 tới {RESPAWN_MAX_SECS}"
            ));
        }
    }
}

fn prize_problems(cat: &Catalog, b: &MapBossDef, at: &str, out: &mut Vec<String>) {
    if b.prizes.len() > ROAM_PRIZE_KINDS_MAX {
        out.push(format!(
            "{at}: prizes quá {ROAM_PRIZE_KINDS_MAX} loại phần quà"
        ));
    }
    let parts_max = ROAM_PRIZES_MAX as u64;
    if b.prizes.iter().any(|p| p.count == 0) || b.prize_count() > parts_max {
        out.push(format!(
            "{at}: prizes mỗi loại từ 1 phần, tổng không quá {ROAM_PRIZES_MAX} phần"
        ));
    }
    for (n, p) in b.prizes.iter().enumerate() {
        pick_problems(cat, &p.picks, &format!("{at}: phần quà {}", n + 1), out);
    }
    if !b.last_hit.is_empty() {
        pick_problems(cat, &b.last_hit, &format!("{at}: quà kết liễu"), out);
    }
}

/// Danh sách món của một phần quà (hay quà kết liễu): 1–`REWARD_ITEMS_MAX` món, có món tỉ lệ khác 0, món có thật, số lượng
/// trong khoảng.
fn pick_problems(cat: &Catalog, picks: &[RoamPick], at: &str, out: &mut Vec<String>) {
    if picks.is_empty() || picks.len() > REWARD_ITEMS_MAX {
        out.push(format!("{at}: cần từ 1 tới {REWARD_ITEMS_MAX} món"));
    }
    if picks.iter().all(|k| k.weight == 0) {
        out.push(format!("{at}: tỉ lệ các món đều bằng 0"));
    }
    for k in picks {
        let max = match Currency::of_item(k.item) {
            Some(_) => XU_MAX,
            None => u16::MAX as u64,
        };
        if cat.item(k.item).is_none() && Currency::of_item(k.item).is_none() {
            out.push(format!("{at}: vật phẩm {} không có", k.item));
        }
        if k.qty == 0 || k.qty > max {
            out.push(format!("{at}: vật phẩm {} số lượng từ 1 tới {max}", k.item));
        }
    }
}

/// Một con boss đang đứng ở một khu.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Instance {
    /// Đổi mỗi lần xuất hiện: trận của lần trước không trừ nhầm máu con mới.
    pub gen: u32,
    pub hp: u32,
    pub max_hp: u32,
    pub fighters: HashSet<i64>,
    /// Sát thương từng người đã trừ vào máu chung của lần xuất hiện này (chia đồ boss lang thang).
    pub damage: HashMap<i64, u64>,
    /// Chỗ đứng của lần xuất hiện này (một trong `spots`, hay x, y của spawn).
    pub x: u16,
    pub y: u16,
}

#[derive(Debug, Default)]
struct Boss {
    live: BTreeMap<u8, Instance>,
    /// Lúc các con đã chết xuất hiện lại (ms).
    pending: Vec<u64>,
    def: Option<MapBossDef>,
}

/// Một nhóm boss lang thang (`roam`).
#[derive(Debug, Default)]
struct Roam {
    /// Lúc con kế tiếp xuất hiện (ms); `None` khi đang có con sống hay chưa từng đồng bộ.
    pending: Option<u64>,
    /// Spawn của lần xuất hiện trước: lần sau tránh nó.
    last: Option<u32>,
    /// Lần báo gần nhất (ms); `None`: báo ngay ở nhịp kế ([`MapBosses::remind_soon`]).
    reminded: Option<u64>,
}

/// Thay đổi cần báo cho người chơi trong khu.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum Change {
    Spawned { spawn: u32, zone: u8 },
    Removed { spawn: u32, zone: u8 },
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct MapJoined {
    pub gen: u32,
    pub hp: u32,
    pub max_hp: u32,
    /// Boss lang thang: cách đánh, đòn theo % máu ([`MapBossDef::roam_rules`]).
    pub roam: Option<RoamRules>,
}

/// Phần chia của một người khi boss lang thang chết.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Share {
    pub id: i64,
    pub damage: u64,
    /// Món bốc được trong phần quà của người này; `None`: hết phần quà, không được gì.
    pub prize: Option<RoamPick>,
}

/// Đống đồ của một con boss lang thang vừa chết, chờ server gửi thư ([`MapBosses::take_loot`]).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct RoamLoot {
    pub spawn: u32,
    pub zone: u8,
    /// Mã lần xuất hiện, cùng lúc chết làm khoá chống gửi thư trùng.
    pub gen: u32,
    pub at: u64,
    /// Người đủ `loot_min`, sát thương nhiều đứng trước (kể cả người không được phần quà nào).
    pub shares: Vec<Share>,
    /// Quà kết liễu: người hạ boss và món bốc được; `None` khi không đặt quà kết liễu hay người hạ chưa đủ `loot_min`.
    pub last_hit: Option<(i64, RoamPick)>,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct MapHit {
    /// Phần sát thương thật sự trừ vào máu chung.
    pub credited: u32,
    pub hp: u32,
    /// Nước này hạ boss.
    pub killed: bool,
}

/// Mọi boss bản đồ; giữ trong một `Mutex` của server, không giữ qua `.await`.
pub struct MapBosses {
    bosses: HashMap<u32, Boss>,
    roams: HashMap<String, Roam>,
    loot: Vec<RoamLoot>,
    next_gen: u32,
    rng: Rng,
}

impl MapBosses {
    pub fn new(seed: u64) -> MapBosses {
        MapBosses {
            bosses: HashMap::new(),
            roams: HashMap::new(),
            loot: Vec::new(),
            next_gen: 1,
            rng: Rng::new(seed),
        }
    }

    /// Spawn này có khai `[[map_boss]]` (bật hay tắt): tắt thì vẫn là boss bản đồ nhưng không con nào xuất hiện, không
    /// thành quái thường đánh riêng có thưởng.
    pub fn is_map_boss(cat: &Catalog, spawn: u32) -> bool {
        cat.map_boss(spawn).is_some() || cat.clan_war.is_boss(spawn)
    }

    /// Theo cấu hình hiện tại: thêm con còn thiếu, bỏ con thừa hay ở khu không còn trong danh sách, xuất hiện lại
    /// các con đã đến giờ. Tắt hay bỏ khỏi cấu hình thì bỏ mọi con.
    pub fn sync(&mut self, cat: &Catalog, now: u64) -> Vec<Change> {
        self.sync_at(cat, now, now)
    }

    /// Như [`sync`](Self::sync), giờ của Tranh Bá theo `war_now` (đồng hồ của server, test đặt được): Đại Thú Vương chỉ có
    /// trong giai đoạn săn boss (docs/rules/clan.md#tranh-bá-sứ-quân).
    pub fn sync_at(&mut self, cat: &Catalog, now: u64, war_now: u64) -> Vec<Change> {
        let mut out = Vec::new();
        let war = cat
            .clan_war
            .boss_on(war_now)
            .then(|| cat.clan_war.boss_def());
        let wanted: HashMap<u32, &MapBossDef> = cat
            .map_bosses
            .iter()
            .filter(|b| b.enabled)
            .chain(war.as_ref())
            .map(|b| (b.spawn, b))
            .collect();
        let gone: Vec<u32> = self
            .bosses
            .keys()
            .filter(|s| !wanted.contains_key(s))
            .copied()
            .collect();
        for spawn in gone {
            if let Some(b) = self.bosses.remove(&spawn) {
                out.extend(
                    b.live
                        .into_keys()
                        .map(|zone| Change::Removed { spawn, zone }),
                );
            }
        }
        let mut spawns: Vec<u32> = wanted.keys().copied().collect();
        spawns.sort_unstable();
        for spawn in spawns {
            let def = wanted[&spawn];
            let max_hp = def.max_hp(cat);
            let home = cat.spawn(spawn).map_or((0, 0), |s| (s.x, s.y));
            let boss = self.bosses.entry(spawn).or_default();
            if boss.def.as_ref() != Some(def) {
                boss.def = Some(def.clone());
            }
            // Khu không còn trong danh sách.
            let outside: Vec<u8> = boss
                .live
                .keys()
                .filter(|z| !def.zones.contains(z))
                .copied()
                .collect();
            for zone in outside {
                boss.live.remove(&zone);
                out.push(Change::Removed { spawn, zone });
            }
            // Boss lang thang: cả nhóm một con, xử lý sau vòng này.
            if def.roam.is_some() {
                boss.pending.clear();
                continue;
            }
            let count = def.count();
            // Thừa: bỏ lượt chờ trước, rồi con không ai đánh ở khu cao nhất.
            while boss.live.len() + boss.pending.len() > count && !boss.pending.is_empty() {
                let last = boss
                    .pending
                    .iter()
                    .enumerate()
                    .max_by_key(|(_, t)| **t)
                    .map(|(i, _)| i);
                if let Some(i) = last {
                    boss.pending.swap_remove(i);
                }
            }
            while boss.live.len() > count {
                let idle = boss
                    .live
                    .iter()
                    .rev()
                    .find(|(_, i)| i.fighters.is_empty())
                    .map(|(z, _)| *z)
                    .or_else(|| boss.live.keys().next_back().copied());
                let Some(zone) = idle else { break };
                boss.live.remove(&zone);
                out.push(Change::Removed { spawn, zone });
            }
            // Thiếu (mới bật, tăng count): xuất hiện ngay.
            while boss.live.len() + boss.pending.len() < count {
                boss.pending.push(now);
            }
            // Đến giờ: xuất hiện ở một khu còn trống của danh sách.
            boss.pending.sort_unstable();
            while boss.pending.first().is_some_and(|&t| t <= now) {
                let free: Vec<u8> = def
                    .zones
                    .iter()
                    .filter(|z| !boss.live.contains_key(z))
                    .copied()
                    .collect();
                if free.is_empty() {
                    break;
                }
                boss.pending.remove(0);
                let zone = free[self.rng.below(free.len())];
                let (x, y) = match def.spots.len() {
                    0 => home,
                    n => {
                        let [x, y] = def.spots[self.rng.below(n)];
                        (x, y)
                    }
                };
                let gen = self.next_gen;
                self.next_gen = self.next_gen.wrapping_add(1).max(1);
                boss.live.insert(
                    zone,
                    Instance {
                        gen,
                        hp: max_hp,
                        max_hp,
                        fighters: HashSet::new(),
                        damage: HashMap::new(),
                        x,
                        y,
                    },
                );
                out.push(Change::Spawned { spawn, zone });
            }
        }
        self.sync_roams(cat, &wanted, now, &mut out);
        out
    }

    /// Mỗi nhóm `roam`: đúng một con sống; chưa có thì đến giờ cho ra ở một spawn khác lần trước, khu và chỗ ngẫu nhiên.
    fn sync_roams(
        &mut self,
        cat: &Catalog,
        wanted: &HashMap<u32, &MapBossDef>,
        now: u64,
        out: &mut Vec<Change>,
    ) {
        let mut groups: BTreeMap<String, Vec<u32>> = BTreeMap::new();
        for (&spawn, def) in wanted {
            if let Some(r) = &def.roam {
                groups.entry(r.clone()).or_default().push(spawn);
            }
        }
        self.roams.retain(|name, _| groups.contains_key(name));
        for (name, mut members) in groups {
            members.sort_unstable();
            let mut alive: Vec<(u32, u8)> = Vec::new();
            for s in &members {
                if let Some(b) = self.bosses.get(s) {
                    alive.extend(b.live.keys().map(|&z| (*s, z)));
                }
            }
            // Đổi cấu hình (gộp hai nhóm…) có thể để lại hơn một con: giữ con đầu, bỏ phần còn lại.
            for &(spawn, zone) in alive.iter().skip(1) {
                if let Some(b) = self.bosses.get_mut(&spawn) {
                    b.live.remove(&zone);
                }
                out.push(Change::Removed { spawn, zone });
            }
            let roam = self.roams.entry(name).or_default();
            if !alive.is_empty() {
                roam.pending = None;
                continue;
            }
            if *roam.pending.get_or_insert(now) > now {
                continue;
            }
            let others: Vec<u32> = members
                .iter()
                .copied()
                .filter(|&s| Some(s) != roam.last)
                .collect();
            let pool = if others.is_empty() { &members } else { &others };
            let spawn = pool[self.rng.below(pool.len())];
            let def = wanted[&spawn];
            let zone = def.zones[self.rng.below(def.zones.len())];
            let (x, y) = match def.spots.len() {
                0 => cat.spawn(spawn).map_or((0, 0), |s| (s.x, s.y)),
                n => {
                    let [x, y] = def.spots[self.rng.below(n)];
                    (x, y)
                }
            };
            let max_hp = def.max_hp(cat);
            let gen = self.next_gen;
            self.next_gen = self.next_gen.wrapping_add(1).max(1);
            self.bosses.entry(spawn).or_default().live.insert(
                zone,
                Instance {
                    gen,
                    hp: max_hp,
                    max_hp,
                    fighters: HashSet::new(),
                    damage: HashMap::new(),
                    x,
                    y,
                },
            );
            roam.pending = None;
            roam.last = Some(spawn);
            roam.reminded = Some(now);
            out.push(Change::Spawned { spawn, zone });
        }
    }

    /// Spawn này thuộc một nhóm boss lang thang.
    pub fn roams(&self, spawn: u32) -> bool {
        self.roam_of(spawn).is_some()
    }

    fn roam_of(&self, spawn: u32) -> Option<&str> {
        self.bosses.get(&spawn)?.def.as_ref()?.roam.as_deref()
    }

    /// Con đang sống (spawn, khu) của cả nhóm lang thang chứa `spawn`; boss thường thì của riêng spawn đó.
    pub fn live_in_group(&self, spawn: u32) -> Vec<(u32, u8)> {
        let Some(name) = self.roam_of(spawn) else {
            return self
                .zones_of(spawn)
                .into_iter()
                .map(|z| (spawn, z))
                .collect();
        };
        let mut out: Vec<(u32, u8)> = self
            .bosses
            .iter()
            .filter(|(_, b)| b.def.as_ref().and_then(|d| d.roam.as_deref()) == Some(name))
            .flat_map(|(&s, b)| b.live.keys().map(move |&z| (s, z)))
            .collect();
        out.sort_unstable();
        out
    }

    /// Lần gọi `reminders` kế tiếp báo ngay mọi boss lang thang đang sống (sau khi khởi động, con ra lúc `fresh`
    /// chưa được báo).
    pub fn remind_soon(&mut self) {
        for r in self.roams.values_mut() {
            r.reminded = None;
        }
    }

    /// Boss lang thang đang sống đã quá `remind_secs` từ lần báo trước: (spawn, khu) để báo "vẫn đang …".
    pub fn reminders(&mut self, now: u64) -> Vec<(u32, u8)> {
        let mut due = Vec::new();
        let mut live: Vec<(&u32, &Boss)> = self
            .bosses
            .iter()
            .filter(|(_, b)| !b.live.is_empty())
            .collect();
        live.sort_unstable_by_key(|(s, _)| **s);
        for (spawn, b) in live {
            let Some((d, name)) = b.def.as_ref().and_then(|d| Some((d, d.roam.as_ref()?))) else {
                continue;
            };
            let Some(r) = self.roams.get_mut(name) else {
                continue;
            };
            let due_now = match (r.reminded, d.remind_ms()) {
                (None, _) => true,
                (Some(at), Some(every)) => now.saturating_sub(at) >= every,
                (Some(_), None) => false,
            };
            if due_now {
                r.reminded = Some(now);
                due.extend(b.live.keys().map(|&z| (*spawn, z)));
            }
        }
        due
    }

    pub fn alive(&self, spawn: u32, zone: u8) -> Option<&Instance> {
        self.bosses.get(&spawn)?.live.get(&zone)
    }

    /// Chỗ đứng của con đang ở khu này.
    pub fn position(&self, spawn: u32, zone: u8) -> Option<(u16, u16)> {
        self.alive(spawn, zone).map(|i| (i.x, i.y))
    }

    /// Máu chung của con đang ở khu này (`None`: không có con nào).
    pub fn live_hp(&self, spawn: u32, zone: u8) -> Option<u64> {
        self.alive(spawn, zone).map(|i| i.hp as u64)
    }

    /// Các khu đang có con của spawn này.
    pub fn zones_of(&self, spawn: u32) -> Vec<u8> {
        self.bosses
            .get(&spawn)
            .map_or_else(Vec::new, |b| b.live.keys().copied().collect())
    }

    /// `None` khi khu này không có con nào (`BossError::NotHere`).
    pub fn join(&mut self, spawn: u32, zone: u8, id: i64) -> Option<MapJoined> {
        let b = self.bosses.get_mut(&spawn)?;
        let roam = b.def.as_ref().and_then(MapBossDef::roam_rules);
        let i = b.live.get_mut(&zone)?;
        i.fighters.insert(id);
        Some(MapJoined {
            gen: i.gen,
            hp: i.hp,
            max_hp: i.max_hp,
            roam,
        })
    }

    /// Đống đồ của các boss lang thang đã chết từ lần gọi trước.
    pub fn take_loot(&mut self) -> Vec<RoamLoot> {
        std::mem::take(&mut self.loot)
    }

    /// Máu chung của con `gen`; `None` khi con đó đã chết hay biến mất.
    pub fn hp_of(&self, spawn: u32, zone: u8, gen: u32) -> Option<u32> {
        self.alive(spawn, zone)
            .filter(|i| i.gen == gen)
            .map(|i| i.hp)
    }

    /// Người `id` trừ `amount` vào máu chung. Hạ boss thì con đó biến mất và hẹn giờ con mới; boss lang thang thì chia
    /// đống đồ ([`MapBosses::take_loot`]).
    #[allow(clippy::too_many_arguments)]
    pub fn hit(
        &mut self,
        cat: &Catalog,
        spawn: u32,
        zone: u8,
        gen: u32,
        id: i64,
        amount: u64,
        now: u64,
    ) -> Option<MapHit> {
        let boss = self.bosses.get_mut(&spawn)?;
        let i = boss.live.get_mut(&zone).filter(|i| i.gen == gen)?;
        let credited = amount.min(i.hp as u64) as u32;
        i.hp -= credited;
        if credited > 0 {
            *i.damage.entry(id).or_default() += credited as u64;
        }
        let hit = MapHit {
            credited,
            hp: i.hp,
            killed: i.hp == 0,
        };
        if hit.killed {
            let dead = boss.live.remove(&zone);
            // Định nghĩa của lần `sync` gần nhất (Đại Thú Vương không nằm trong `[[map_boss]]`).
            let def = boss.def.clone();
            let def = def.as_ref();
            let respawn = def.map_or(60_000, |d| d.respawn_ms(cat));
            match def.and_then(|d| d.roam.as_ref().map(|r| (d, r))) {
                Some((d, r)) => {
                    self.roams.entry(r.clone()).or_default().pending = Some(now + respawn);
                    let damage = dead.map(|i| i.damage).unwrap_or_default();
                    let shares = split(d, &damage, &mut self.rng);
                    let last_hit = shares
                        .iter()
                        .any(|s| s.id == id)
                        .then(|| roll(&d.last_hit, &mut self.rng))
                        .flatten()
                        .map(|p| (id, p));
                    self.loot.push(RoamLoot {
                        spawn,
                        zone,
                        gen,
                        at: now,
                        shares,
                        last_hit,
                    });
                }
                None => boss.pending.push(now + respawn),
            }
        }
        Some(hit)
    }

    pub fn leave(&mut self, spawn: u32, zone: u8, gen: u32, id: i64) {
        if let Some(i) = self
            .bosses
            .get_mut(&spawn)
            .and_then(|b| b.live.get_mut(&zone))
            .filter(|i| i.gen == gen)
        {
            i.fighters.remove(&id);
        }
    }

    /// Lúc con kế tiếp xuất hiện (ms), cho admin và lời báo.
    pub fn next_spawn(&self, spawn: u32) -> Option<u64> {
        if let Some(r) = self.roam_of(spawn) {
            return self.roams.get(r)?.pending;
        }
        self.bosses.get(&spawn)?.pending.iter().min().copied()
    }

    /// Số con đã chết đang chờ xuất hiện lại.
    pub fn pending(&self, spawn: u32) -> usize {
        if let Some(r) = self.roam_of(spawn) {
            return self
                .roams
                .get(r)
                .map_or(0, |r| r.pending.is_some() as usize);
        }
        self.bosses.get(&spawn).map_or(0, |b| b.pending.len())
    }

    /// "Ra ngay" của admin: mọi con đang chờ xuất hiện ở lần `sync` kế tiếp (còn khu trống). Trả số con đó.
    pub fn respawn_now(&mut self, spawn: u32) -> usize {
        if let Some(r) = self.roam_of(spawn).map(str::to_owned) {
            return match self.roams.get_mut(&r).and_then(|r| r.pending.as_mut()) {
                Some(t) => {
                    *t = 0;
                    1
                }
                None => 0,
            };
        }
        let Some(b) = self.bosses.get_mut(&spawn) else {
            return 0;
        };
        b.pending.iter_mut().for_each(|t| *t = 0);
        b.pending.len()
    }
}

impl RoamLoot {
    /// Tiêu đề và nội dung thư của người hạng `rank` (từ 1); ngày là ngày boss chết, giờ Việt Nam.
    pub fn mail_texts(&self, boss: &str, rank: usize, share: &Share) -> (BossText, BossText) {
        let d = Date::from_days(((self.at + VN_MS) / DAY_MS) as i64);
        (
            BossText::MailRoamTitle {
                boss: boss.to_string(),
            },
            BossText::MailRoamBody {
                boss: boss.to_string(),
                rank,
                players: self.shares.len(),
                damage: share.damage,
                day: d.day,
                month: d.month,
                year: d.year,
            },
        )
    }

    /// Thư của một phần chia: tiền (Xu, Xu khóa, Kim) vào tiền của thư, vật phẩm vào món của thư (như quà boss thế giới).
    /// Khoá chống trùng theo spawn, lần xuất hiện, lúc chết và người. Không được phần quà nào thì không có thư.
    pub fn mail(
        &self,
        cat: &Catalog,
        share: &Share,
        sender: &str,
        title: &str,
        body: &str,
    ) -> Option<NewMail> {
        let p = share.prize?;
        let key = format!("roam:{}:{}:{}:{}", self.spawn, self.gen, self.at, share.id);
        Some(pick_mail(cat, p, key, sender, title, body))
    }

    /// Tiêu đề và nội dung thư quà kết liễu (như thư kết liễu Bạch Hổ).
    pub fn last_hit_texts(&self, boss: &str) -> (BossText, BossText) {
        let d = Date::from_days(((self.at + VN_MS) / DAY_MS) as i64);
        (
            BossText::MailKillerTitle {
                boss: boss.to_string(),
            },
            BossText::MailKillerBody {
                boss: boss.to_string(),
                day: d.day,
                month: d.month,
                year: d.year,
            },
        )
    }

    /// Thư quà kết liễu của người hạ boss; khoá riêng, không trùng khoá thư phần quà chia của cùng người.
    pub fn last_hit_mail(
        &self,
        cat: &Catalog,
        sender: &str,
        title: &str,
        body: &str,
    ) -> Option<(i64, NewMail)> {
        let (id, p) = self.last_hit?;
        let key = format!("roam:{}:{}:{}:{}:last", self.spawn, self.gen, self.at, id);
        Some((id, pick_mail(cat, p, key, sender, title, body)))
    }
}

/// Thư một món: tiền (Xu, Xu khóa, Kim) vào tiền của thư, vật phẩm vào món của thư.
fn pick_mail(
    cat: &Catalog,
    p: RoamPick,
    key: String,
    sender: &str,
    title: &str,
    body: &str,
) -> NewMail {
    let mut m = NewMail::system(sender, title, body).with_key(key);
    match Currency::of_item(p.item) {
        Some(Currency::Xu) => m.xu = p.qty,
        Some(Currency::XuKhoa) => m.xu_khoa = p.qty,
        Some(Currency::Kim) => m.kim = p.qty,
        None => {
            let g = Grant {
                locked: p.locked,
                ..Grant::new(p.item, p.qty.min(u16::MAX as u64) as u16)
            };
            m.items = vec![MailItem::grant(cat, g)];
        }
    }
    m
}

/// Chia quà khi boss lang thang chết: người gây từ `loot_min` sát thương mỗi người được tối đa một phần quà. Đủ phần thì ai
/// cũng được; thiếu phần thì bốc người theo trọng số sát thương (không lặp). Mỗi người được bốc một phần còn lại trong các
/// phần của `prizes` (bốc đều theo phần, loại nhiều phần dễ ra hơn), rồi một món trong phần đó theo `weight`.
/// docs/rules/boss.md#boss-lang-thang
fn split(def: &MapBossDef, damage: &HashMap<i64, u64>, rng: &mut Rng) -> Vec<Share> {
    let min = def.loot_min();
    let mut shares: Vec<Share> = damage
        .iter()
        .filter(|(_, &d)| d >= min)
        .map(|(&id, &damage)| Share {
            id,
            damage,
            prize: None,
        })
        .collect();
    shares.sort_unstable_by(|a, b| b.damage.cmp(&a.damage).then(a.id.cmp(&b.id)));
    let mut slots: Vec<usize> = def
        .prizes
        .iter()
        .enumerate()
        .flat_map(|(i, p)| std::iter::repeat_n(i, p.count as usize))
        .collect();
    let mut winners: Vec<usize> = (0..shares.len()).collect();
    if winners.len() > slots.len() {
        let mut left = std::mem::take(&mut winners);
        let mut total: u64 = left.iter().map(|&i| shares[i].damage).sum();
        while winners.len() < slots.len() {
            let mut at = (rng.next_f64() * total as f64) as u64;
            let k = left
                .iter()
                .position(|&i| {
                    let hit = at < shares[i].damage;
                    at -= shares[i].damage.min(at);
                    hit
                })
                .unwrap_or(left.len() - 1);
            let i = left.swap_remove(k);
            total -= shares[i].damage;
            winners.push(i);
        }
    }
    for (n, &w) in winners.iter().enumerate() {
        let j = n + rng.below(slots.len() - n);
        slots.swap(n, j);
        shares[w].prize = roll(&def.prizes[slots[n]].picks, rng);
    }
    shares
}

#[cfg(test)]
mod tests;
