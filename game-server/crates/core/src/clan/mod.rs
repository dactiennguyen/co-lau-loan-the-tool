//! Sứ quân (bang hội, `docs/rules/clan.md`): luật thuần, không database, không gói tin.
//!
//! Cả các sứ quân nằm trong một [`Book`] (server giữ trong bộ nhớ, lưu bằng `ClanStore`). Mỗi lệnh đọc `Book` rồi trả một
//! [`Plan`]: các sứ quân phải ghi lại, xoá, thời gian chờ, tiền phải trừ của người làm. Server ghi `Plan` trong một
//! transaction rồi mới [`Book::apply`], nên lệnh từ chối hay ghi lỗi không đổi gì.

use std::collections::{BTreeMap, BTreeSet, HashMap};

use serde::{Deserialize, Serialize};
use strum::EnumIter;
use unicode_normalization::UnicodeNormalization;

use crate::action::GameError;
use crate::arena::ranked::week_of;
use crate::common::time::{DAY_MS, HOUR_MS, MINUTE_MS};
use crate::wallet::Currency;

mod admin;
pub use admin::Adjust;
pub mod base;
pub use base::ClanCore;
mod boss;
pub use boss::{BossHit, BossPayout, BossRun};
pub mod camp;
mod chat;
mod detail;
mod messages;
pub mod raid;
pub mod rules;
pub use rules::{BossReward, ClanRules};
pub mod siege;
pub mod sync;
pub mod war;
pub use camp::{CampRules, Supplies, SupplyDef, SupplyRow, TacticDef, TacticEffect, TacticRow};
pub use chat::{ChatLine, ChatText, CHAT_KEEP};
pub use detail::Detail;
pub use messages::{thousands, ClanError, ClanLabel, ClanLog, ClanMail, ClanNotice, ClanSay};
pub use raid::{
    Raid, RaidChallenge, RaidEnd, RaidEvent, RaidKind, RaidMail, RaidRules, RaidStatus, RaidTicket,
    RaidTurns, RaidWeek, RaidWin, GOAL_RAID,
};
pub use siege::{
    Board as SiegeBoard, BoardRow as SiegeBoardRow, ChauDef, Hold, Perks as SiegePerks,
    SiegeChallenge, SiegeMail, SiegePhase, SiegeRules, SiegeState, SiegeTick, SiegeTicket,
    SiegeWin,
};
pub use sync::{view_bonus, view_clan, view_raiding, view_tag, SharedView, TacticView};
pub use war::{ClanWarError, ClanWarNotice, WarRules};

/// Số cờ chọn được khi lập (0…7). [Đo gói, `sqm.d`]
pub const FLAGS: u8 = 8;
/// Độ dài tên (ký tự). [Đo code, `sqm.k/l`]
pub const NAME_MIN: usize = 4;
pub const NAME_MAX: usize = 14;
/// Cáo thị dài nhất (ký tự). [Đo code, `sqm.m`]
pub const NOTICE_MAX: usize = 150;
/// Cấp tối thiểu đặt được trong Cách nhận người. [Đo code, `sqbv`]
pub const MIN_LEVEL_LOW: u16 = 10;
pub const MIN_LEVEL_HIGH: u16 = 300;
/// Đơn hết hạn sau 48 giờ [Đo code]. Giữ cố định: client ghi sẵn "Đơn quá 48 giờ tự mất."
pub const APPLICATION_MS: u64 = 48 * HOUR_MS;
/// Rời rồi chờ 24 giờ [Đo code]; giải tán sau 24 giờ [Đo code]; nhận Chủ soái cần ở từ 3 ngày [Đo code]. Giữ cố định:
/// client ghi sẵn các số này trong hộp Rời, Giải tán, Nhường (câu của game gốc).
pub const LEAVE_WAIT_MS: u64 = 24 * HOUR_MS;
pub const DISBAND_MS: u64 = 24 * HOUR_MS;
pub const TRANSFER_DAYS: u64 = 3;
/// Cấp tối đa. [project đặt; Uy danh mở ở cấp 10, `docs/app/events/21-doanh-trai.md`]
pub const MAX_LEVEL: u8 = 10;
/// Mã mục tiêu "Thắng trận đánh quái" (`sqac.b(1)`). [Đo code]
pub const GOAL_WIN_BATTLES: u8 = 1;
/// Mã mục tiêu "Điểm năng động" (`sqac.b(2)`, câu "Đạt mục tiêu tuần: Điểm năng động" Đo gói 295). Mục tiêu và thưởng ở
/// `[clan_core]` (`goal_activity`, `goal_prestige`); game gốc một mẫu `(2, 1830, 1680, 26)` [Đo gói 313]: mục tiêu 1.680 ở
/// một sứ quân, cách tính mục tiêu CÒN MỞ.
pub const GOAL_ACTIVITY_POINTS: u8 = 2;
/// Nhật ký giữ 100 dòng. [Đo gói 321]
pub const LOGS_MAX: usize = 100;
/// Dòng mỗi trang danh sách. [project đặt]
pub const PAGE_SIZE: usize = 10;

/// Chức (`sqy.a(I)`). Số giữ đúng số trên gói của game gốc.
#[derive(
    Debug,
    Clone,
    Copy,
    Default,
    PartialEq,
    Eq,
    PartialOrd,
    Ord,
    Hash,
    Serialize,
    Deserialize,
    EnumIter,
)]
pub enum Role {
    #[default]
    Soldier = 0,
    Elite = 1,
    Commander = 2,
    Strategist = 3,
    Leader = 4,
}

impl Role {
    pub fn id(self) -> u8 {
        self as u8
    }

    pub fn from_id(id: u8) -> Option<Role> {
        Some(match id {
            0 => Role::Soldier,
            1 => Role::Elite,
            2 => Role::Commander,
            3 => Role::Strategist,
            4 => Role::Leader,
            _ => return None,
        })
    }

    /// Mời, xem và duyệt đơn, đổi Cách nhận người (`sqy.b`: Thống lĩnh trở lên).
    pub fn can_review(self) -> bool {
        self >= Role::Commander
    }

    /// Nâng cấp, sửa Cáo thị (`sqy.e`: Quân sư trở lên).
    pub fn can_manage(self) -> bool {
        self >= Role::Strategist
    }

    /// Trục xuất `target` (`sqy.a(r, đích)`).
    pub fn can_kick(self, target: Role) -> bool {
        match self {
            Role::Strategist => target < Role::Strategist,
            Role::Leader => target != Role::Leader,
            _ => false,
        }
    }

    /// Chức chọn được cho người đang giữ chức `self` trong hộp Đổi chức (`sqy.h`).
    pub fn choices(self) -> &'static [Role] {
        match self {
            Role::Soldier | Role::Elite => &[Role::Commander, Role::Strategist],
            Role::Commander => &[Role::Soldier, Role::Strategist],
            Role::Strategist => &[Role::Soldier, Role::Commander],
            Role::Leader => &[],
        }
    }
}

/// Cách nhận người (`sql.a(I)`).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Serialize, Deserialize, EnumIter)]
pub enum Admission {
    /// Đủ cấp là vào ngay.
    Auto = 0,
    /// Thống lĩnh trở lên duyệt đơn.
    Review = 1,
    /// Chỉ vào bằng lời mời.
    Closed = 2,
}

impl Admission {
    pub fn id(self) -> u8 {
        self as u8
    }

    pub fn from_id(id: u8) -> Option<Admission> {
        Some(match id {
            0 => Admission::Auto,
            1 => Admission::Review,
            2 => Admission::Closed,
            _ => return None,
        })
    }
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
pub struct Member {
    pub id: i64,
    pub name: String,
    pub level: u16,
    pub role: Role,
    pub joined_at: u64,
    /// Quân công tuần này (góp và các nguồn khác), tổng từ lúc vào.
    pub merit_week: u32,
    pub merit_total: u64,
    /// Quân công tuần này có từ góp (tối đa `donate_merit_week` của [`ClanCore`]).
    pub donated_week: u8,
    /// Thanh thế tuần này có từ trận thắng của người này (tối đa `win_prestige_week` của [`ClanCore`]).
    pub prestige_week: u32,
    /// Trận thắng tuần này (cột "Bạn góp" của mục tiêu tuần).
    pub wins_week: u64,
    /// Điểm năng động tuần này (cột "Bạn góp" của mục tiêu 2).
    #[serde(default)]
    pub activity_week: u64,
    /// Quân công đã tiêu ở Quân nhu (docs/rules/clan.md#quân-nhu): còn dùng được = `merit_total − merit_spent`.
    #[serde(default)]
    pub merit_spent: u64,
    /// Số món đã mua ở Quân nhu tuần này, theo mã mục (`[[clan_camp.supply]] row`).
    #[serde(default)]
    pub bought_week: BTreeMap<u32, u8>,
    /// Lượt Tiễu phỉ phá hết tuần này có người này đánh (cột "Bạn góp" của mục tiêu 3).
    #[serde(default)]
    pub raid_week: u64,
    /// Tuần (`week_of`) đã nhận quân công tham gia Tranh Bá Sứ Quân (`[clan_war] join_merit`): mỗi tuần một lần.
    #[serde(default)]
    pub war_week: i64,
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
pub struct Application {
    pub id: i64,
    pub name: String,
    pub level: u16,
    pub at: u64,
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
pub struct LogLine {
    pub at: u64,
    pub line: ClanLog,
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, Deserialize)]
pub struct Clan {
    pub id: u32,
    pub name: String,
    pub flag: u8,
    pub level: u8,
    /// Lúc đạt cấp hiện tại (xếp hạng cùng cấp).
    pub level_at: u64,
    pub prestige: u64,
    /// Quân lương (Xu).
    pub fund: u64,
    pub notice: String,
    pub admission: Admission,
    pub min_level: u16,
    pub created_at: u64,
    /// Lúc giải tán xong (ms); 0 khi không giải tán.
    pub disband_at: u64,
    pub unpaid_weeks: u8,
    /// Tuần đã tính (`arena::ranked::week_of`): khác tuần hiện tại thì sang tuần ([`Clan::settle`]).
    pub week: i64,
    /// Trận thắng cả sứ quân tuần này, đã thưởng mục tiêu tuần chưa.
    pub wins_week: u64,
    pub goal_done: bool,
    /// Điểm năng động cả sứ quân tuần này, đã thưởng mục tiêu 2 chưa.
    #[serde(default)]
    pub activity_week: u64,
    #[serde(default)]
    pub activity_done: bool,
    pub members: Vec<Member>,
    pub applications: Vec<Application>,
    /// Mới nhất trước.
    pub logs: Vec<LogLine>,
    /// Kênh chat sứ quân gần nhất, cũ trước, tối đa [`CHAT_KEEP`] dòng (gửi lúc vào game, `chat.rs`).
    #[serde(default)]
    pub chat: Vec<ChatLine>,
    /// Cấp Binh pháp theo mã (`[[clan_camp.tactic]] id`); không có là cấp 0 (docs/rules/clan.md#binh-pháp).
    #[serde(default)]
    pub tactics: BTreeMap<u8, u8>,
    /// Tiễu phỉ tuần này và lượt đang đánh (docs/rules/clan.md#tiễu-phỉ).
    #[serde(default)]
    pub raid: RaidWeek,
    /// Tranh hùng 12 châu: khởi binh tuần này, điểm, châu đang giữ (docs/rules/clan.md#12-châu).
    #[serde(default)]
    pub siege: SiegeState,
}

impl Clan {
    /// Quân số tối đa ở cấp hiện tại theo `r`.
    pub fn capacity(&self, r: &ClanCore) -> usize {
        r.capacity(self.level)
    }

    pub fn leader(&self) -> Option<&Member> {
        self.members.iter().find(|m| m.role == Role::Leader)
    }

    pub fn member(&self, id: i64) -> Option<&Member> {
        self.members.iter().find(|m| m.id == id)
    }

    fn member_mut(&mut self, id: i64) -> Option<&mut Member> {
        self.members.iter_mut().find(|m| m.id == id)
    }

    pub fn disbanding(&self) -> bool {
        self.disband_at > 0
    }

    /// Đủ quân số: chặn người mới vào. Quân số hạ dưới số người đang có thì không ai bị đuổi.
    pub fn full(&self, r: &ClanCore) -> bool {
        self.members.len() >= self.capacity(r)
    }

    /// Thành viên theo thứ tự gửi cho client: chức cao trước, quân công tuần giảm, tên.
    pub fn sorted_members(&self) -> Vec<&Member> {
        let mut v: Vec<&Member> = self.members.iter().collect();
        v.sort_by(|a, b| {
            b.role
                .cmp(&a.role)
                .then(b.merit_week.cmp(&a.merit_week))
                .then_with(|| a.name.to_lowercase().cmp(&b.name.to_lowercase()))
                .then(a.id.cmp(&b.id))
        });
        v
    }

    /// Đơn đang chờ, mới nhất trước.
    pub fn sorted_applications(&self) -> Vec<&Application> {
        let mut v: Vec<&Application> = self.applications.iter().collect();
        v.sort_by(|a, b| b.at.cmp(&a.at).then(a.id.cmp(&b.id)));
        v
    }

    fn log(&mut self, at: u64, line: ClanLog) {
        self.logs.insert(0, LogLine { at, line });
        self.logs.truncate(LOGS_MAX);
    }

    fn count(&self, role: Role) -> usize {
        self.members.iter().filter(|m| m.role == role).count()
    }

    /// Bỏ đơn quá hạn, sang tuần nếu `now` đã ở tuần sau tuần đang tính. `true` khi có đổi. Không bao giờ lùi tuần: `now`
    /// cũ hơn sổ (việc xếp hàng mang giờ lúc xảy ra, chạy sau khi sổ đã sang tuần) thì tuần giữ nguyên, không đặt lại số
    /// tuần và không trả duy trì lần nữa.
    pub fn settle(&mut self, r: &ClanCore, now: u64) -> bool {
        let before = self.applications.len();
        self.applications
            .retain(|a| a.at.saturating_add(APPLICATION_MS) > now);
        let mut changed = before != self.applications.len();
        let week = week_of(now);
        if week > self.week {
            self.new_week(r, week, now);
            changed = true;
        }
        changed
    }

    /// Sang tuần: phong và hạ Tinh binh theo quân công tuần vừa qua, đặt lại số tuần, trả duy trì.
    fn new_week(&mut self, r: &ClanCore, week: i64, now: u64) {
        let mut lines = Vec::new();
        for m in &mut self.members {
            match m.role {
                Role::Soldier if m.merit_week >= r.elite_merit => {
                    m.role = Role::Elite;
                    lines.push(ClanLog::Elite {
                        name: m.name.clone(),
                    });
                }
                Role::Elite if m.merit_week < r.elite_merit => {
                    m.role = Role::Soldier;
                    lines.push(ClanLog::Soldier {
                        name: m.name.clone(),
                    });
                }
                _ => {}
            }
            m.merit_week = 0;
            m.donated_week = 0;
            m.prestige_week = 0;
            m.wins_week = 0;
            m.activity_week = 0;
            m.bought_week.clear();
            m.raid_week = 0;
        }
        self.week = week;
        self.wins_week = 0;
        self.goal_done = false;
        self.activity_week = 0;
        self.activity_done = false;
        // Lượt đang đánh qua tuần mới vẫn đánh tiếp và tính vào tuần mới.
        self.raid.started = 0;
        self.raid.warlord_started = 0;
        self.raid.cleared = 0;
        self.raid.cleared_done = false;
        let fee = r.upkeep(self.level);
        if fee > 0 {
            if self.fund >= fee {
                self.fund -= fee;
                self.unpaid_weeks = 0;
                lines.push(ClanLog::UpkeepPaid { xu: fee });
            } else {
                self.unpaid_weeks = self.unpaid_weeks.saturating_add(1);
                lines.push(ClanLog::UpkeepMissed { xu: fee });
            }
        }
        for l in lines {
            self.log(now, l);
        }
    }

    fn add_member(&mut self, a: &Actor, role: Role, now: u64) {
        self.members.push(Member {
            id: a.id,
            name: a.name.clone(),
            level: a.level,
            role,
            joined_at: now,
            merit_week: 0,
            merit_total: 0,
            donated_week: 0,
            prestige_week: 0,
            wins_week: 0,
            activity_week: 0,
            merit_spent: 0,
            bought_week: BTreeMap::new(),
            raid_week: 0,
            war_week: 0,
        });
    }
}

/// Người làm lệnh (hay người được mời): mã, tên, cấp hiện tại.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Actor {
    pub id: i64,
    pub name: String,
    pub level: u16,
}

/// Tiền trừ của người làm, cùng transaction với việc ghi sứ quân.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Charge {
    pub currency: Currency,
    pub amount: u64,
}

/// Những gì một lệnh đổi. Server ghi (`ClanStore::clan_commit`) rồi mới [`Book::apply`].
#[derive(Debug, Clone, Default, PartialEq)]
pub struct Plan {
    /// Sứ quân ghi lại cả tài liệu (thêm hay sửa).
    pub save: Vec<Clan>,
    pub delete: Vec<u32>,
    /// `(nhân vật, chờ tới lúc ms)`; 0 là bỏ thời gian chờ.
    pub waits: Vec<(i64, u64)>,
    pub charge: Option<Charge>,
    pub notice: Option<ClanNotice>,
    /// Dòng hệ thống cho kênh chat của sứ quân.
    pub says: Vec<(u32, ClanSay)>,
    /// Nhân vật có thẻ sứ quân đổi (vào, rời, đổi chức, giải tán).
    pub tags: Vec<i64>,
}

impl Plan {
    fn saving(clan: Clan) -> Plan {
        Plan {
            save: vec![clan],
            ..Plan::default()
        }
    }

    fn notice(mut self, n: ClanNotice) -> Plan {
        self.notice = Some(n);
        self
    }

    pub fn is_empty(&self) -> bool {
        self.save.is_empty() && self.delete.is_empty() && self.waits.is_empty()
    }
}

/// Một trang danh sách sứ quân (`sqp`).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ListPage {
    pub page: u16,
    pub pages: u16,
    pub rows: Vec<ListRow>,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct ListRow {
    pub id: u32,
    pub name: String,
    pub flag: u8,
    pub level: u8,
    pub members: u8,
    pub capacity: u8,
    pub admission: Admission,
    pub min_level: u16,
    pub leader: String,
    pub applied: bool,
}

/// Một dòng tab Sứ quân của Bảng xếp hạng.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct RankRow {
    pub id: u32,
    pub name: String,
    pub level: u8,
    pub level_at: u64,
}

/// Thẻ sứ quân trên đầu một nhân vật (`s2c/1267`). `renown`: Uy danh của sứ quân đang có tác dụng (client vẽ cờ viền vàng,
/// Chủ soái có danh hiệu Danh tướng; docs/rules/clan.md#uy-danh).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Tag {
    pub clan: u32,
    pub name: String,
    pub flag: u8,
    pub role: Role,
    pub renown: bool,
}

/// Mọi sứ quân, thời gian chờ sau khi rời, chỉ mục nhân vật → sứ quân.
#[derive(Debug, Clone, Default)]
pub struct Book {
    clans: BTreeMap<u32, Clan>,
    waits: HashMap<i64, u64>,
    index: HashMap<i64, u32>,
    /// Sứ quân đổi trong bộ nhớ mà chưa ghi (trận thắng, cấp thành viên): việc nền ghi định kỳ.
    dirty: BTreeSet<u32>,
    /// Sứ quân có Uy danh đang có tác dụng ở lần [`Book::renown_sync`] trước (để biết thẻ của ai phải gửi lại).
    renown: BTreeSet<u32>,
    /// Bảng Binh pháp server đọc không khoá (`sync.rs`), chép lại mỗi lần [`Book::reindex`].
    view: sync::ViewSlot,
    /// Sứ quân chưa rõ đã ghi hay chưa sau lỗi kết nối (`sync.rs`): không ghi đè tới khi [`Book::resync`].
    suspect: BTreeSet<u32>,
    /// Luật chung đang chạy (`[clan_core]`, `base.rs`): server đặt bằng [`Book::set_core`].
    core: ClanCore,
}

/// Tên sau khi làm sạch: dạng NFC, bỏ cách hai đầu; 4–14 ký tự chữ hay số, một dấu cách giữa hai từ.
pub fn clean_name(raw: &str) -> Result<String, ClanError> {
    let name: String = raw.trim().nfc().collect();
    let bad = ClanError::BadName {
        min: NAME_MIN,
        max: NAME_MAX,
    };
    let n = name.chars().count();
    if !(NAME_MIN..=NAME_MAX).contains(&n) || name.contains("  ") {
        return Err(bad);
    }
    if !name.chars().all(|c| c == ' ' || c.is_alphanumeric()) {
        return Err(bad);
    }
    Ok(name)
}

fn wait_error(until: u64, now: u64) -> ClanError {
    let left = until.saturating_sub(now);
    let minutes = left.div_ceil(MINUTE_MS);
    ClanError::MustWait {
        hours: minutes / 60,
        minutes: minutes % 60,
    }
}

impl Book {
    pub fn load(clans: Vec<Clan>, waits: Vec<(i64, u64)>) -> Book {
        let mut b = Book {
            clans: clans.into_iter().map(|c| (c.id, c)).collect(),
            waits: waits.into_iter().collect(),
            ..Book::default()
        };
        b.reindex();
        b
    }

    /// Đặt luật chung `[clan_core]` đang chạy (lúc nạp sổ, mỗi lần quét nền, khi quản trị lưu khoá `clan_core`): lệnh sau
    /// đó dùng số mới. Không đổi gì trong sổ: hạ quân số hay số chức không đuổi, không hạ chức ai.
    pub fn set_core(&mut self, core: &ClanCore) {
        if self.core != *core {
            self.core = core.clone();
        }
    }

    pub fn core(&self) -> &ClanCore {
        &self.core
    }

    fn reindex(&mut self) {
        self.index = self
            .clans
            .values()
            .flat_map(|c| c.members.iter().map(move |m| (m.id, c.id)))
            .collect();
        self.publish();
    }

    pub fn clans(&self) -> impl Iterator<Item = &Clan> {
        self.clans.values()
    }

    pub fn clan(&self, id: u32) -> Option<&Clan> {
        self.clans.get(&id)
    }

    pub fn clan_of(&self, character: i64) -> Option<&Clan> {
        self.index.get(&character).and_then(|id| self.clans.get(id))
    }

    /// Mã thành viên đang ở sứ quân của `character` (cả chính người đó).
    pub fn mates(&self, character: i64) -> Vec<i64> {
        self.clan_of(character)
            .map(|c| c.members.iter().map(|m| m.id).collect())
            .unwrap_or_default()
    }

    /// Thẻ trên đầu `character` (`None` khi không ở sứ quân nào); Uy danh theo Binh pháp của `r`.
    pub fn tag(&self, r: &CampRules, character: i64) -> Option<Tag> {
        let c = self.clan_of(character)?;
        let m = c.member(character)?;
        Some(Tag {
            clan: c.id,
            name: c.name.clone(),
            flag: c.flag,
            role: m.role,
            renown: camp::renown(r, c),
        })
    }

    /// So Uy danh đang có tác dụng của mọi sứ quân với lần gọi trước (nghiên cứu Uy danh, thiếu lương, trả lại duy trì,
    /// quản trị đổi cấp): trả mã thành viên của các sứ quân vừa đổi để server gửi lại thẻ. Server gọi một lần lúc nạp sổ
    /// (bỏ kết quả) rồi sau mỗi lần sổ đổi.
    pub fn renown_sync(&mut self, r: &CampRules) -> Vec<i64> {
        let now: BTreeSet<u32> = self
            .clans
            .values()
            .filter(|c| camp::renown(r, c))
            .map(|c| c.id)
            .collect();
        let changed: Vec<i64> = self
            .clans
            .values()
            .filter(|c| now.contains(&c.id) != self.renown.contains(&c.id))
            .flat_map(|c| c.members.iter().map(|m| m.id))
            .collect();
        self.renown = now;
        changed
    }

    /// Lúc hết chờ sau khi rời (ms), 0 khi không phải chờ.
    pub fn wait_until(&self, character: i64, now: u64) -> u64 {
        self.waits
            .get(&character)
            .copied()
            .filter(|&t| t > now)
            .unwrap_or(0)
    }

    /// Mã các sứ quân `character` đang có đơn còn hạn.
    pub fn applied(&self, character: i64, now: u64) -> Vec<u32> {
        self.clans
            .values()
            .filter(|c| {
                c.applications
                    .iter()
                    .any(|a| a.id == character && a.at.saturating_add(APPLICATION_MS) > now)
            })
            .map(|c| c.id)
            .collect()
    }

    /// Ghi `plan` vào sổ (sau khi đã lưu được).
    pub fn apply(&mut self, plan: &Plan) {
        for c in &plan.save {
            self.dirty.remove(&c.id);
            self.clans.insert(c.id, c.clone());
        }
        for id in &plan.delete {
            self.dirty.remove(id);
            self.clans.remove(id);
        }
        for &(id, until) in &plan.waits {
            if until == 0 {
                self.waits.remove(&id);
            } else {
                self.waits.insert(id, until);
            }
        }
        self.reindex();
    }

    /// Sứ quân đổi trong bộ nhớ chưa ghi (bản sao để ghi).
    pub fn dirty(&self) -> Vec<Clan> {
        self.dirty
            .iter()
            .filter_map(|id| self.clans.get(id).cloned())
            .collect()
    }

    /// Việc nền: sang tuần, bỏ đơn quá hạn, giải tán các sứ quân tới giờ, kèm các sứ quân chưa ghi.
    pub fn tick(&self, now: u64) -> Plan {
        let mut plan = Plan::default();
        for c in self.clans.values() {
            // Chưa rõ database đang giữ bản nào: không ghi đè, không xoá (`sync.rs`).
            if self.suspect.contains(&c.id) {
                continue;
            }
            if c.disbanding() && c.disband_at <= now {
                plan.delete.push(c.id);
                plan.tags.extend(c.members.iter().map(|m| m.id));
                continue;
            }
            let mut c2 = c.clone();
            if c2.settle(&self.core, now) || self.dirty.contains(&c.id) {
                plan.save.push(c2);
            }
        }
        plan
    }

    /// Cấp, tên mới của một nhân vật (lúc vào game): đổi trong bộ nhớ, ghi cùng lần ghi sau.
    pub fn touch(&mut self, a: &Actor) {
        let Some(&id) = self.index.get(&a.id) else {
            return;
        };
        let Some(c) = self.clans.get_mut(&id) else {
            return;
        };
        if let Some(m) = c.member_mut(a.id) {
            if m.level != a.level || m.name != a.name {
                (m.level, m.name) = (a.level, a.name.clone());
                self.dirty.insert(id);
            }
        }
    }

    /// Tên mới của nhân vật `id` trong các đơn xin đang chờ ở mọi sứ quân (đổi tên): duyệt đơn dựng thành viên từ tên của đơn.
    /// Đổi trong bộ nhớ, ghi cùng lần ghi sau như [`Book::touch`].
    pub fn rename_applicant(&mut self, id: i64, name: &str) {
        for (clan, c) in self.clans.iter_mut() {
            let mut changed = false;
            for a in c.applications.iter_mut() {
                if a.id == id && a.name != name {
                    a.name = name.to_string();
                    changed = true;
                }
            }
            if changed {
                self.dirty.insert(*clan);
            }
        }
    }

    /// Một trận thắng quái của `character`: Thanh thế và mục tiêu tuần, đổi ngay trong bộ nhớ (việc nền ghi sau).
    /// Trả dòng chat khi vừa đạt mục tiêu tuần.
    pub fn battle_won(&mut self, character: i64, now: u64) -> Option<(u32, ClanSay)> {
        let id = *self.index.get(&character)?;
        if self.clans.get(&id)?.disbanding() {
            return None;
        }
        self.settle_in_place(id, now);
        let (cap, goal, reward) = (
            self.core.win_prestige_week,
            self.core.goal_wins,
            self.core.goal_prestige,
        );
        let c = self.clans.get_mut(&id)?;
        self.dirty.insert(id);
        let m = c.member_mut(character)?;
        m.wins_week += 1;
        let gain = m.prestige_week < cap;
        if gain {
            m.prestige_week += 1;
        }
        if gain {
            c.prestige += 1;
        }
        c.wins_week += 1;
        if c.wins_week >= goal && !c.goal_done {
            c.goal_done = true;
            c.prestige = c.prestige.saturating_add(reward);
            c.log(now, ClanLog::Goal { prestige: reward });
            return Some((id, ClanSay::Goal));
        }
        None
    }

    /// Mục tiêu tuần: `(mã, tiến độ, mục tiêu, bạn góp)`. Tiến độ không chặn ở mục tiêu, như game gốc (`(1, 221943,
    /// 840, …)`, `(2, 1830, 1680, 26)` Đo gói 313).
    pub fn goals(&self, character: i64) -> Vec<(u8, u64, u64, u64)> {
        let Some(c) = self.clan_of(character) else {
            return Vec::new();
        };
        let m = c.member(character);
        vec![
            (
                GOAL_WIN_BATTLES,
                c.wins_week,
                self.core.goal_wins,
                m.map_or(0, |m| m.wins_week),
            ),
            (
                GOAL_ACTIVITY_POINTS,
                c.activity_week,
                self.core.goal_activity,
                m.map_or(0, |m| m.activity_week),
            ),
            (
                GOAL_RAID,
                c.raid.cleared,
                raid::GOAL_RAID_TARGET,
                m.map_or(0, |m| m.raid_week),
            ),
        ]
    }

    /// `points` điểm năng động `character` vừa nhận: mục tiêu tuần 2, đổi ngay trong bộ nhớ (việc nền ghi sau). Trả dòng
    /// chat khi vừa đạt mục tiêu.
    pub fn activity(&mut self, character: i64, points: u32, now: u64) -> Option<(u32, ClanSay)> {
        let id = *self.index.get(&character)?;
        if self.clans.get(&id)?.disbanding() || points == 0 {
            return None;
        }
        self.settle_in_place(id, now);
        let (goal, reward) = (self.core.goal_activity, self.core.goal_prestige);
        let c = self.clans.get_mut(&id)?;
        self.dirty.insert(id);
        c.member_mut(character)?.activity_week += points as u64;
        c.activity_week += points as u64;
        if c.activity_week >= goal && !c.activity_done {
            c.activity_done = true;
            c.prestige = c.prestige.saturating_add(reward);
            c.log(now, ClanLog::Goal { prestige: reward });
            return Some((id, ClanSay::GoalActivity));
        }
        None
    }

    /// Trang `page` (từ 1) của danh sách, lọc theo tên chứa `query`.
    pub fn list(&self, query: &str, page: u16, viewer: i64, now: u64) -> ListPage {
        let q = query.trim().to_lowercase();
        let mut found: Vec<&Clan> = self
            .clans
            .values()
            .filter(|c| !c.disbanding() && (q.is_empty() || c.name.to_lowercase().contains(&q)))
            .collect();
        found.sort_by(|a, b| {
            b.level
                .cmp(&a.level)
                .then(b.prestige.cmp(&a.prestige))
                .then(a.id.cmp(&b.id))
        });
        let pages = found.len().div_ceil(PAGE_SIZE).max(1);
        let page = (page.max(1) as usize).min(pages);
        let applied = self.applied(viewer, now);
        let rows = found
            .iter()
            .skip((page - 1) * PAGE_SIZE)
            .take(PAGE_SIZE)
            .map(|c| ListRow {
                id: c.id,
                name: c.name.clone(),
                flag: c.flag,
                level: c.level,
                members: c.members.len().min(u8::MAX as usize) as u8,
                capacity: c.capacity(&self.core).min(u8::MAX as usize) as u8,
                admission: c.admission,
                min_level: c.min_level,
                leader: c.leader().map(|m| m.name.clone()).unwrap_or_default(),
                applied: applied.contains(&c.id),
            })
            .collect();
        ListPage {
            page: page as u16,
            pages: pages.min(u16::MAX as usize) as u16,
            rows,
        }
    }

    /// Tab Sứ quân của BXH: sứ quân không giải tán, cấp giảm, Thanh thế giảm, đạt cấp sớm trước, mã tăng.
    pub fn ranking(&self) -> Vec<RankRow> {
        let mut v: Vec<&Clan> = self.clans.values().filter(|c| !c.disbanding()).collect();
        v.sort_by(|a, b| {
            b.level
                .cmp(&a.level)
                .then(b.prestige.cmp(&a.prestige))
                .then(a.level_at.cmp(&b.level_at))
                .then(a.id.cmp(&b.id))
        });
        v.into_iter()
            .map(|c| RankRow {
                id: c.id,
                name: c.name.clone(),
                level: c.level,
                level_at: c.level_at,
            })
            .collect()
    }

    fn free(&self, a: i64, now: u64) -> Result<(), ClanError> {
        if self.index.contains_key(&a) {
            return Err(ClanError::AlreadyInClan);
        }
        let until = self.wait_until(a, now);
        if until > 0 {
            return Err(wait_error(until, now));
        }
        Ok(())
    }

    /// Bản sao đã tính tuần của sứ quân `actor` đang ở, và chức của người đó.
    fn mine(&self, actor: i64, now: u64) -> Result<(Clan, Role), ClanError> {
        let c = self.clan_of(actor).ok_or(ClanError::NotInClan)?;
        let role = c.member(actor).ok_or(ClanError::NotInClan)?.role;
        let mut c = c.clone();
        c.settle(&self.core, now);
        Ok((c, role))
    }

    fn other(&self, id: u32, now: u64) -> Result<Clan, ClanError> {
        let mut c = self.clans.get(&id).ok_or(ClanError::NoSuchClan)?.clone();
        c.settle(&self.core, now);
        Ok(c)
    }

    /// Bỏ đơn của `character` ở mọi sứ quân khác `except` (người đó vừa vào một sứ quân).
    fn drop_applications(&self, plan: &mut Plan, character: i64, except: u32, now: u64) {
        for c in self.clans.values() {
            if c.id != except && c.applications.iter().any(|a| a.id == character) {
                let mut c = c.clone();
                c.settle(&self.core, now);
                c.applications.retain(|a| a.id != character);
                plan.save.push(c);
            }
        }
    }

    fn next_id(&self) -> u32 {
        self.clans.keys().next_back().map_or(1, |id| id + 1)
    }

    /// Lập sứ quân mã `id` (server lấy từ `ClanStore::clan_next_id`: không bao giờ cấp lại mã đã dùng). Mã đã có trong sổ
    /// (sequence lùi) thì lấy lớn nhất + 1.
    pub fn create(
        &self,
        a: &Actor,
        raw: &str,
        flag: u8,
        id: u32,
        now: u64,
    ) -> Result<Plan, GameError> {
        self.free(a.id, now)?;
        let need = self.core.create_level;
        if a.level < need {
            return Err(ClanError::LevelTooLow { need }.into());
        }
        if flag >= FLAGS {
            return Err(ClanError::BadFlag.into());
        }
        let name = clean_name(raw)?;
        let key = name.to_lowercase();
        if self.clans.values().any(|c| c.name.to_lowercase() == key) {
            return Err(ClanError::NameTaken.into());
        }
        let id = if id == 0 || self.clans.contains_key(&id) {
            id.max(self.next_id())
        } else {
            id
        };
        let mut c = Clan {
            id,
            name: name.clone(),
            flag,
            level: 1,
            level_at: now,
            prestige: 0,
            fund: 0,
            notice: String::new(),
            admission: Admission::Review,
            min_level: MIN_LEVEL_LOW,
            created_at: now,
            disband_at: 0,
            unpaid_weeks: 0,
            week: week_of(now),
            wins_week: 0,
            goal_done: false,
            activity_week: 0,
            activity_done: false,
            members: Vec::new(),
            applications: Vec::new(),
            logs: Vec::new(),
            chat: Vec::new(),
            tactics: BTreeMap::new(),
            raid: RaidWeek::default(),
            siege: SiegeState::default(),
        };
        c.add_member(a, Role::Leader, now);
        c.log(
            now,
            ClanLog::Created {
                name: a.name.clone(),
            },
        );
        let mut plan = Plan::default();
        self.drop_applications(&mut plan, a.id, c.id, now);
        plan.save.push(c);
        plan.tags.push(a.id);
        plan.charge = Some(Charge {
            currency: Currency::Kim,
            amount: self.core.create_fee,
        });
        Ok(plan.notice(ClanNotice::Created { name }))
    }

    /// Xin vào; Tự duyệt thì vào ngay.
    pub fn apply_to(&self, a: &Actor, id: u32, now: u64) -> Result<Plan, GameError> {
        self.free(a.id, now)?;
        let mut c = self.other(id, now)?;
        if c.disbanding() {
            return Err(ClanError::Disbanding.into());
        }
        if c.admission == Admission::Closed {
            return Err(ClanError::Closed.into());
        }
        if a.level < c.min_level {
            return Err(ClanError::LevelTooLow { need: c.min_level }.into());
        }
        if c.full(&self.core) {
            return Err(ClanError::Full.into());
        }
        if c.admission == Admission::Auto {
            c.applications.retain(|x| x.id != a.id);
            c.add_member(a, Role::Soldier, now);
            c.log(
                now,
                ClanLog::Joined {
                    name: a.name.clone(),
                },
            );
            let name = c.name.clone();
            let mut plan = Plan::default();
            self.drop_applications(&mut plan, a.id, id, now);
            plan.says.push((
                id,
                ClanSay::Joined {
                    name: a.name.clone(),
                },
            ));
            plan.save.push(c);
            plan.tags.push(a.id);
            return Ok(plan.notice(ClanNotice::Joined { name }));
        }
        if c.applications.iter().any(|x| x.id == a.id) {
            return Err(ClanError::AlreadyApplied.into());
        }
        let max = self.core.applications_per_player as usize;
        if self.applied(a.id, now).len() >= max {
            return Err(ClanError::TooManyApplications { max }.into());
        }
        if c.applications.len() >= self.core.applications_per_clan as usize {
            return Err(ClanError::ClanApplicationsFull.into());
        }
        c.applications.push(Application {
            id: a.id,
            name: a.name.clone(),
            level: a.level,
            at: now,
        });
        let name = c.name.clone();
        Ok(Plan::saving(c).notice(ClanNotice::Applied { name }))
    }

    pub fn cancel_application(&self, actor: i64, id: u32, now: u64) -> Result<Plan, GameError> {
        let mut c = self.other(id, now)?;
        let before = c.applications.len();
        c.applications.retain(|x| x.id != actor);
        if before == c.applications.len() {
            return Err(ClanError::NotApplied.into());
        }
        let name = c.name.clone();
        Ok(Plan::saving(c).notice(ClanNotice::Cancelled { name }))
    }

    fn reviewer(&self, actor: i64, now: u64) -> Result<Clan, ClanError> {
        let (c, role) = self.mine(actor, now)?;
        if !role.can_review() {
            return Err(ClanError::NoRight);
        }
        Ok(c)
    }

    pub fn approve(&self, actor: i64, target: i64, now: u64) -> Result<Plan, GameError> {
        let mut c = self.reviewer(actor, now)?;
        let app = c
            .applications
            .iter()
            .find(|x| x.id == target)
            .cloned()
            .ok_or(ClanError::NoSuchApplication)?;
        if self.index.contains_key(&target) {
            // Người xin đã vào sứ quân khác: không duyệt; đơn còn đó tới khi từ chối hay hết hạn.
            return Err(ClanError::TargetInClan.into());
        }
        if c.full(&self.core) {
            return Err(ClanError::Full.into());
        }
        let by = c.member(actor).map(|m| m.name.clone()).unwrap_or_default();
        c.applications.retain(|x| x.id != target);
        let a = Actor {
            id: app.id,
            name: app.name.clone(),
            level: app.level,
        };
        c.add_member(&a, Role::Soldier, now);
        c.log(
            now,
            ClanLog::Approved {
                name: app.name.clone(),
                by,
            },
        );
        let mut plan = Plan::default();
        self.drop_applications(&mut plan, target, c.id, now);
        plan.says.push((
            c.id,
            ClanSay::Joined {
                name: app.name.clone(),
            },
        ));
        plan.save.push(c);
        plan.tags.push(target);
        Ok(plan.notice(ClanNotice::Approved { name: app.name }))
    }

    pub fn reject(&self, actor: i64, target: i64, now: u64) -> Result<Plan, GameError> {
        let mut c = self.reviewer(actor, now)?;
        let app = c
            .applications
            .iter()
            .find(|x| x.id == target)
            .cloned()
            .ok_or(ClanError::NoSuchApplication)?;
        c.applications.retain(|x| x.id != target);
        Ok(Plan::saving(c).notice(ClanNotice::Rejected { name: app.name }))
    }

    /// Kiểm một lời mời (không đổi gì; lời mời giữ ở server). Trả sứ quân của người mời.
    pub fn check_invite(&self, actor: i64, target: &Actor, now: u64) -> Result<&Clan, GameError> {
        let c = self.reviewer(actor, now)?;
        if target.id == actor {
            return Err(ClanError::NotSelf.into());
        }
        if self.index.contains_key(&target.id) {
            return Err(ClanError::TargetInClan.into());
        }
        if c.disbanding() {
            return Err(ClanError::Disbanding.into());
        }
        if c.full(&self.core) {
            return Err(ClanError::Full.into());
        }
        Ok(self.clans.get(&c.id).ok_or(ClanError::NoSuchClan)?)
    }

    /// Đồng ý lời mời của `inviter` (server đã kiểm lời mời còn hạn).
    pub fn accept_invite(
        &self,
        a: &Actor,
        id: u32,
        inviter: &str,
        now: u64,
    ) -> Result<Plan, GameError> {
        self.free(a.id, now)?;
        let mut c = self.other(id, now)?;
        if c.disbanding() {
            return Err(ClanError::Disbanding.into());
        }
        if c.full(&self.core) {
            return Err(ClanError::Full.into());
        }
        c.applications.retain(|x| x.id != a.id);
        c.add_member(a, Role::Soldier, now);
        c.log(
            now,
            ClanLog::JoinedInvite {
                name: a.name.clone(),
                by: inviter.to_string(),
            },
        );
        let name = c.name.clone();
        let mut plan = Plan::default();
        self.drop_applications(&mut plan, a.id, id, now);
        plan.says.push((
            id,
            ClanSay::Joined {
                name: a.name.clone(),
            },
        ));
        plan.save.push(c);
        plan.tags.push(a.id);
        Ok(plan.notice(ClanNotice::Joined { name }))
    }

    pub fn kick(&self, actor: i64, target: i64, now: u64) -> Result<Plan, GameError> {
        if actor == target {
            return Err(ClanError::NotSelf.into());
        }
        let (mut c, role) = self.mine(actor, now)?;
        let t = c.member(target).cloned().ok_or(ClanError::NoSuchMember)?;
        if !role.can_kick(t.role) {
            return Err(ClanError::NoRight.into());
        }
        let by = c.member(actor).map(|m| m.name.clone()).unwrap_or_default();
        c.members.retain(|m| m.id != target);
        c.log(
            now,
            ClanLog::Kicked {
                name: t.name.clone(),
                by,
            },
        );
        let mut plan = Plan::saving(c.clone());
        plan.says.push((
            c.id,
            ClanSay::Left {
                name: t.name.clone(),
            },
        ));
        plan.tags.push(target);
        Ok(plan.notice(ClanNotice::Kicked { name: t.name }))
    }

    pub fn set_role(&self, actor: i64, target: i64, to: Role, now: u64) -> Result<Plan, GameError> {
        if actor == target {
            return Err(ClanError::NotSelf.into());
        }
        let (mut c, role) = self.mine(actor, now)?;
        if role != Role::Leader {
            return Err(ClanError::NoRight.into());
        }
        let t = c.member(target).cloned().ok_or(ClanError::NoSuchMember)?;
        if !t.role.choices().contains(&to) {
            return Err(ClanError::BadRole.into());
        }
        let max = match to {
            Role::Strategist => Some(self.core.strategists_max as usize),
            Role::Commander => Some(self.core.commanders_max as usize),
            _ => None,
        };
        if let Some(max) = max.filter(|&max| c.count(to) >= max) {
            return Err(ClanError::RoleFull { max }.into());
        }
        if let Some(m) = c.member_mut(target) {
            m.role = to;
        }
        c.log(
            now,
            ClanLog::RoleSet {
                name: t.name.clone(),
                role: to,
            },
        );
        let mut plan = Plan::saving(c);
        plan.tags.push(target);
        Ok(plan.notice(ClanNotice::RoleSet {
            name: t.name,
            role: to,
        }))
    }

    pub fn transfer(&self, actor: i64, target: i64, now: u64) -> Result<Plan, GameError> {
        if actor == target {
            return Err(ClanError::NotSelf.into());
        }
        let (mut c, role) = self.mine(actor, now)?;
        if role != Role::Leader {
            return Err(ClanError::NoRight.into());
        }
        let t = c.member(target).cloned().ok_or(ClanError::NoSuchMember)?;
        if now < t.joined_at.saturating_add(TRANSFER_DAYS * DAY_MS) {
            return Err(ClanError::TransferTooNew {
                days: TRANSFER_DAYS,
            }
            .into());
        }
        let from = c.member(actor).map(|m| m.name.clone()).unwrap_or_default();
        for m in &mut c.members {
            if m.id == actor {
                m.role = Role::Soldier;
            } else if m.id == target {
                m.role = Role::Leader;
            }
        }
        c.log(
            now,
            ClanLog::Transferred {
                from,
                to: t.name.clone(),
            },
        );
        let mut plan = Plan::saving(c);
        plan.tags.extend([actor, target]);
        Ok(plan.notice(ClanNotice::Transferred { name: t.name }))
    }

    pub fn leave(&self, actor: i64, now: u64) -> Result<Plan, GameError> {
        let (mut c, role) = self.mine(actor, now)?;
        if role == Role::Leader {
            return Err(ClanError::LeaderCannotLeave.into());
        }
        let me = c.member(actor).cloned().ok_or(ClanError::NotInClan)?;
        c.members.retain(|m| m.id != actor);
        c.log(
            now,
            ClanLog::Left {
                name: me.name.clone(),
            },
        );
        let name = c.name.clone();
        let mut plan = Plan::saving(c.clone());
        plan.waits.push((actor, now.saturating_add(LEAVE_WAIT_MS)));
        plan.says.push((c.id, ClanSay::Left { name: me.name }));
        plan.tags.push(actor);
        Ok(plan.notice(ClanNotice::Left { name }))
    }

    fn leader_clan(&self, actor: i64, now: u64) -> Result<Clan, ClanError> {
        let (c, role) = self.mine(actor, now)?;
        if role != Role::Leader {
            return Err(ClanError::NoRight);
        }
        Ok(c)
    }

    /// Giải tán sau [`DISBAND_MS`]; `typed` phải đúng tên sứ quân.
    pub fn disband(&self, actor: i64, typed: &str, now: u64) -> Result<Plan, GameError> {
        let mut c = self.leader_clan(actor, now)?;
        if typed.trim() != c.name {
            return Err(ClanError::WrongName { name: c.name }.into());
        }
        if c.disbanding() {
            return Err(ClanError::Disbanding.into());
        }
        c.disband_at = now.saturating_add(DISBAND_MS);
        let by = c.member(actor).map(|m| m.name.clone()).unwrap_or_default();
        c.log(now, ClanLog::DisbandSet { name: by });
        Ok(Plan::saving(c).notice(ClanNotice::DisbandSet))
    }

    pub fn cancel_disband(&self, actor: i64, now: u64) -> Result<Plan, GameError> {
        let mut c = self.leader_clan(actor, now)?;
        if !c.disbanding() {
            return Err(ClanError::NotDisbanding.into());
        }
        c.disband_at = 0;
        let by = c.member(actor).map(|m| m.name.clone()).unwrap_or_default();
        c.log(now, ClanLog::DisbandCancelled { name: by });
        Ok(Plan::saving(c).notice(ClanNotice::DisbandCancelled))
    }

    fn manager(&self, actor: i64, now: u64) -> Result<Clan, ClanError> {
        let (c, role) = self.mine(actor, now)?;
        if !role.can_manage() {
            return Err(ClanError::NoRight);
        }
        Ok(c)
    }

    /// Cáo thị mới (rỗng là xoá). Chữ làm sạch như chat (`chat::squash`).
    pub fn set_notice(&self, actor: i64, text: &str, now: u64) -> Result<Plan, GameError> {
        let mut c = self.manager(actor, now)?;
        let text = crate::chat::squash(text);
        if text.chars().count() > NOTICE_MAX {
            return Err(ClanError::NoticeTooLong { max: NOTICE_MAX }.into());
        }
        c.notice = text;
        let by = c.member(actor).map(|m| m.name.clone()).unwrap_or_default();
        c.log(now, ClanLog::Notice { name: by });
        let id = c.id;
        let mut plan = Plan::saving(c);
        plan.says.push((id, ClanSay::NewNotice));
        Ok(plan.notice(ClanNotice::NoticeSaved))
    }

    pub fn set_admission(
        &self,
        actor: i64,
        admission: Admission,
        min_level: u16,
        now: u64,
    ) -> Result<Plan, GameError> {
        let mut c = self.reviewer(actor, now)?;
        if !(MIN_LEVEL_LOW..=MIN_LEVEL_HIGH).contains(&min_level) {
            return Err(ClanError::BadMinLevel {
                min: MIN_LEVEL_LOW,
                max: MIN_LEVEL_HIGH,
            }
            .into());
        }
        c.admission = admission;
        c.min_level = min_level;
        Ok(Plan::saving(c).notice(ClanNotice::AdmissionSaved))
    }

    /// Góp `xu` vào quân lương: quân công theo `xu_per_merit`, tối đa `donate_merit_week` mỗi tuần (`[clan_core]`).
    pub fn donate(&self, actor: i64, xu: u64, now: u64) -> Result<Plan, GameError> {
        let (mut c, _) = self.mine(actor, now)?;
        let r = &self.core;
        if xu < r.donate_min {
            return Err(ClanError::DonateTooSmall { min: r.donate_min }.into());
        }
        c.fund = c.fund.saturating_add(xu);
        let m = c.member_mut(actor).ok_or(ClanError::NotInClan)?;
        let room = r.donate_merit_week.saturating_sub(m.donated_week) as u64;
        let merit = (xu / r.xu_per_merit.max(1)).min(room) as u32;
        m.donated_week += merit as u8;
        m.merit_week = m.merit_week.saturating_add(merit);
        m.merit_total = m.merit_total.saturating_add(merit as u64);
        let name = m.name.clone();
        c.log(
            now,
            ClanLog::Donated {
                name: name.clone(),
                xu,
            },
        );
        let id = c.id;
        let mut plan = Plan::saving(c);
        plan.says.push((id, ClanSay::Donated { name, xu }));
        plan.charge = Some(Charge {
            currency: Currency::Xu,
            amount: xu,
        });
        Ok(plan.notice(ClanNotice::Donated { xu, merit }))
    }

    pub fn upgrade(&self, actor: i64, now: u64) -> Result<Plan, GameError> {
        let mut c = self.manager(actor, now)?;
        let (need, cost) = self.core.next_level(c.level).ok_or(ClanError::MaxLevel)?;
        if c.prestige < need {
            return Err(ClanError::NeedPrestige { need }.into());
        }
        if c.fund < cost {
            return Err(ClanError::NeedFund { need: cost }.into());
        }
        c.fund -= cost;
        c.level += 1;
        c.level_at = now;
        let by = c.member(actor).map(|m| m.name.clone()).unwrap_or_default();
        let level = c.level;
        c.log(
            now,
            ClanLog::Upgraded {
                name: by,
                level,
                cost,
            },
        );
        let id = c.id;
        let mut plan = Plan::saving(c);
        plan.says.push((id, ClanSay::LevelUp { level }));
        Ok(plan.notice(ClanNotice::Upgraded { level }))
    }
}

/// Luật chung mặc định (`[clan_core]` chưa sửa) cho các test.
#[cfg(test)]
fn def() -> ClanCore {
    ClanCore::default()
}

#[cfg(test)]
mod tests;
/// Chi tiết, lịch sử chat, mục tiêu 2, quản trị, mã từ sequence (đợt 2b).
#[cfg(test)]
mod tests_2b;
/// Luật chung `[clan_core]` sửa lúc chạy: hạ giới hạn không đuổi, không hạ chức ai.
#[cfg(test)]
mod tests_core;
/// Tiễu phỉ.
#[cfg(test)]
mod tests_raid;
/// Từ cấm, thưởng Bạch Hổ, quản trị trả lượt / huỷ giải tán / Binh pháp, bảng Binh pháp, ghi mơ hồ.
#[cfg(test)]
mod tests_rules;
/// 12 châu.
#[cfg(test)]
mod tests_siege;
/// Phỉ tướng, Hiệu triệu, Uy danh.
#[cfg(test)]
mod tests_warlord;
