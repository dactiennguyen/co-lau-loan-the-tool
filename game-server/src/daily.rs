//! Nhiệm vụ hằng ngày, như game gốc (docs/app/events/14-npc.md#nhiệm-vụ-hàng-ngày): nhận ở Hương Lão Trần Bá
//! (NPC 102, Làng Thanh Khê), tối đa `per_day` lượt mỗi ngày (hủy vẫn tính lượt), ngày tính theo giờ Việt Nam
//! (`Date::today_vn`, sang ngày mới lúc 0 giờ). Mỗi lần giữ một nhiệm vụ; làm xong thì về NPC chọn "Hoàn thành
//! nhiệm vụ" để nhận thưởng.
//!
//! Cấu hình ở bảng `[daily]` của `data/world.toml`. Mục tiêu và phần thưởng tính theo cấp nhân vật **lúc nhận**,
//! rồi giữ nguyên tới khi trả (lưu cùng tiến độ). Tiến độ do server tự đếm: Xu khóa nhặt từ đồ quái rơi
//! (`ground.rs`), bình dùng trong trận, boss hay quái bị hạ. Hàm ở đây chỉ đổi `Player` và ghi việc đã xảy ra vào `Outcome::daily`; server chạy
//! chúng trong `Store::update_player`, nên tiến độ, EXP, Xu khóa lưu cùng một transaction.

use serde::Deserialize;

use crate::characters;
use crate::protocol::{Reader, Writer};
use crate::quests::Outcome;
use crate::rules::Date;
use crate::stats;
use crate::store::{DailyQuest, Player};
use crate::world::{near, Catalog, MobDef, ID_MAX, NAME_MAX, TALK_RANGE, TEXT_MAX, XU_MAX};

/// Việc chọn trong menu nhiệm vụ ngày (`c2s` DailyAction).
pub const ACCEPT: u8 = 0;
pub const COMPLETE: u8 = 1;
pub const CANCEL: u8 = 2;

/// Loại nhiệm vụ ngày. Mỗi loại là một việc server đếm được.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize)]
#[serde(rename_all = "snake_case")]
pub enum DailyKind {
    /// "Nhặt xu": cộng Xu khóa nhặt từ đồ quái rơi trên đất, như game gốc (NP1: mỗi lần nhặt Xu khóa của quái thì
    /// tiến độ tăng đúng số đó; nhặt đồ khác không tính).
    Xu,
    /// "Sử dụng vật phẩm": mỗi lần dùng bình trong trận.
    UseItem,
    /// "Tiêu diệt Boss": thắng một trận với quái `boss = true`.
    Boss,
    /// Thắng một trận với quái bất kỳ còn cho thưởng (không cao hơn quái quá `reward_max_gap` cấp). Không có trong
    /// dữ liệu đã ghi của game gốc; project thêm để cấu hình được.
    Kill,
    /// "Nâng cấp trang bị": mỗi lần nâng cấp thành công ở Pháp sư (`smith.rs`).
    Upgrade,
}

/// Một loại nhiệm vụ ngày.
#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct DailyDef {
    /// Mã gửi trong gói (game gốc: 113 Nhặt xu, 116 Sử dụng vật phẩm).
    pub id: u32,
    pub name: String,
    /// Mẫu câu, `%d` là chỗ của "tiến độ/mục tiêu": "Sử dụng %d vật phẩm trong trận đấu".
    pub text: String,
    pub kind: DailyKind,
    /// Mục tiêu = `count + per_level × cấp lúc nhận`.
    pub count: u32,
    #[serde(default)]
    pub per_level: u32,
    /// Tắt thì không ai nhận được loại này.
    #[serde(default = "yes")]
    pub enabled: bool,
}

fn yes() -> bool {
    true
}

impl DailyDef {
    /// Mục tiêu cho nhân vật cấp `level`.
    pub fn target(&self, level: u16) -> u32 {
        let t = self.count as u64 + self.per_level as u64 * level as u64;
        t.min(i32::MAX as u64) as u32
    }

    /// Câu hiện trong tab Phụ: "Sử dụng 1/3 vật phẩm trong trận đấu".
    pub fn describe(&self, progress: u32, target: u32) -> String {
        self.text.replacen("%d", &format!("{progress}/{target}"), 1)
    }
}

/// Một mốc phần thưởng: nhân vật ở bậc cấp `level` nhận `exp` EXP và `xu` **Xu khóa** (như game gốc: "590 xu khóa";
/// tên trường giữ là `xu`).
#[derive(Debug, Clone, Copy, PartialEq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct DailyReward {
    pub level: u16,
    pub exp: u64,
    pub xu: u64,
}

/// Bảng `[daily]` của `data/world.toml`. Không khai thì không có nhiệm vụ ngày.
#[derive(Debug, Clone, Deserialize)]
#[serde(default, deny_unknown_fields)]
pub struct DailyRules {
    /// NPC nhận và trả nhiệm vụ (game gốc: 102 Hương Lão Trần Bá). 0 là không có nhiệm vụ ngày.
    pub npc: u32,
    /// Số lượt mỗi ngày (game gốc: 3; hủy vẫn tính lượt).
    pub per_day: u8,
    /// Phần thưởng tính theo bậc cấp: cấp lúc nhận làm tròn xuống bội số của `reward_step` (ít nhất một bậc).
    pub reward_step: u16,
    /// Các mốc phần thưởng theo bậc cấp, tăng dần. Bậc nằm giữa hai mốc thì nội suy thẳng; ngoài khoảng thì kéo dài
    /// theo đoạn gần nhất (không âm).
    pub rewards: Vec<DailyReward>,
    #[serde(rename = "quest")]
    pub quests: Vec<DailyDef>,
}

impl Default for DailyRules {
    fn default() -> Self {
        Self {
            npc: 0,
            per_day: 3,
            reward_step: 10,
            rewards: Vec::new(),
            quests: Vec::new(),
        }
    }
}

impl DailyRules {
    pub fn quest(&self, id: u32) -> Option<&DailyDef> {
        self.quests.iter().find(|q| q.id == id)
    }

    /// Phần thưởng `(EXP, Xu)` cho nhân vật nhận nhiệm vụ ở cấp `level`.
    pub fn reward(&self, level: u16) -> (u64, u64) {
        let step = self.reward_step.max(1);
        let tier = (level / step * step).max(step) as f64;
        let pts = &self.rewards;
        let (a, b) = match pts.len() {
            0 => return (0, 0),
            1 => return (pts[0].exp, pts[0].xu),
            n => {
                let i = pts
                    .windows(2)
                    .position(|w| tier <= w[1].level as f64)
                    .unwrap_or(n - 2);
                (pts[i], pts[i + 1])
            }
        };
        let t = (tier - a.level as f64) / (b.level as f64 - a.level as f64);
        let lerp = |x: u64, y: u64| {
            let v = x as f64 + (y as f64 - x as f64) * t;
            (v.round().max(0.0) as u64).min(XU_MAX)
        };
        (lerp(a.exp, b.exp), lerp(a.xu, b.xu))
    }
}

/// Chỗ sai của bảng `[daily]` (gọi từ `Catalog::problems`).
pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let d = &cat.daily;
    if d.npc != 0 && cat.npc(d.npc).is_none() {
        out.push(format!("daily: NPC {} không có", d.npc));
    }
    if !(1..=100).contains(&d.per_day) {
        out.push("daily: per_day phải từ 1 tới 100".into());
    }
    if d.reward_step == 0 {
        out.push("daily: reward_step phải lớn hơn 0".into());
    }
    if d.rewards.windows(2).any(|w| w[0].level >= w[1].level) {
        out.push("daily: rewards phải theo level tăng dần, không trùng".into());
    }
    for r in &d.rewards {
        if r.exp > XU_MAX || r.xu > XU_MAX {
            out.push(format!(
                "daily: phần thưởng bậc {} quá lớn (tối đa {XU_MAX})",
                r.level
            ));
        }
    }
    let mut seen = std::collections::HashSet::new();
    for q in &d.quests {
        let at = format!("nhiệm vụ ngày {}", q.id);
        if !seen.insert(q.id) {
            out.push(format!("{at}: mã bị trùng"));
        }
        if q.id > ID_MAX {
            out.push(format!("{at}: mã {} lớn hơn {ID_MAX}", q.id));
        }
        if q.name.trim().is_empty() || q.name.chars().count() > NAME_MAX {
            out.push(format!("{at}: tên phải có, tối đa {NAME_MAX} ký tự"));
        }
        if !q.text.contains("%d") || q.text.chars().count() > TEXT_MAX {
            out.push(format!(
                "{at}: text phải có %d (chỗ của tiến độ), tối đa {TEXT_MAX} ký tự"
            ));
        }
        if q.count == 0 && q.per_level == 0 {
            out.push(format!("{at}: mục tiêu bằng 0 (count và per_level)"));
        }
        if q.count as u64 + q.per_level as u64 * cat.max_level() as u64 > i32::MAX as u64 {
            out.push(format!("{at}: mục tiêu quá lớn"));
        }
    }
    if d.npc != 0 {
        if !d.quests.iter().any(|q| q.enabled) {
            out.push("daily: có NPC nhưng không có nhiệm vụ nào bật".into());
        }
        if d.rewards.is_empty() {
            out.push("daily: có NPC nhưng không có mốc phần thưởng nào (rewards)".into());
        }
    }
}

/// Việc đã xảy ra với nhiệm vụ ngày, server gửi thành gói DailyQuest (`news_body`).
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum News {
    /// Không còn giữ nhiệm vụ (vừa hủy).
    None,
    /// Nhiệm vụ đang giữ (vừa nhận, hoặc lúc vào game).
    Quest(DailyQuest),
    /// Vừa trả: tên nhiệm vụ và các dòng phần thưởng (đã cộng vào nhân vật).
    Done { name: String, rewards: Vec<String> },
    /// Tiến độ vừa đổi.
    Progress { progress: u32, target: u32 },
}

/// Menu nhiệm vụ ngày của NPC.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Menu {
    pub npc: u32,
    pub taken: u8,
    pub per_day: u8,
    /// Các việc chọn được, theo thứ tự hiện: `(việc, chữ)`.
    pub actions: Vec<(u8, &'static str)>,
}

impl Menu {
    pub fn text(&self) -> String {
        format!(
            "Hôm nay con đã nhận {}/{} nhiệm vụ hàng ngày.",
            self.taken, self.per_day
        )
    }
}

/// Số lượt đã nhận hôm nay (sang ngày khác thì về 0).
pub fn taken_today(p: &Player, today: Date) -> u8 {
    if p.daily.day == Some(today) {
        p.daily.taken
    } else {
        0
    }
}

/// Đứng gần NPC nhiệm vụ ngày.
fn at_npc(cat: &Catalog, p: &Player, npc_id: u32) -> Result<(), String> {
    let d = &cat.daily;
    if d.npc == 0 || npc_id != d.npc {
        return Err("NPC này không giao nhiệm vụ hàng ngày".into());
    }
    let npc = cat
        .npc(npc_id)
        .ok_or_else(|| format!("Không có NPC {npc_id}"))?;
    let c = &p.character;
    if npc.map != c.map {
        return Err(format!(
            "Hãy đến {} để gặp {}",
            cat.map_name(npc.map),
            npc.name
        ));
    }
    if !near(c.x, c.y, npc.x, npc.y, TALK_RANGE) {
        return Err(format!("Hãy lại gần {} để nói chuyện", npc.name));
    }
    Ok(())
}

/// Menu "Nhiệm vụ hàng ngày" của NPC, như game gốc: chưa giữ nhiệm vụ thì Nhận nhiệm vụ; đang giữ thì Hủy nhiệm vụ
/// hiện tại, và Hoàn thành nhiệm vụ đứng trước khi đã đủ tiến độ.
pub fn menu(cat: &Catalog, p: &Player, npc_id: u32, today: Date) -> Result<Menu, String> {
    at_npc(cat, p, npc_id)?;
    let actions = match p.daily.quest {
        None => vec![(ACCEPT, "Nhận nhiệm vụ")],
        Some(q) if q.progress >= q.target => vec![
            (COMPLETE, "Hoàn thành nhiệm vụ"),
            (CANCEL, "Hủy nhiệm vụ hiện tại"),
        ],
        Some(_) => vec![(CANCEL, "Hủy nhiệm vụ hiện tại")],
    };
    Ok(Menu {
        npc: npc_id,
        taken: taken_today(p, today),
        per_day: cat.daily.per_day,
        actions,
    })
}

/// Chọn loại nhiệm vụ cho lượt thứ `slot` trong ngày `today` của nhân vật: bốc đều trong các loại đang bật, theo
/// mã nhân vật, ngày và lượt. Hủy rồi nhận lại là lượt khác nên ra loại khác bốc lại, không chọn lại được lượt cũ.
fn pick<'a>(cat: &'a Catalog, p: &Player, today: Date, slot: u8) -> Option<&'a DailyDef> {
    let on: Vec<_> = cat.daily.quests.iter().filter(|q| q.enabled).collect();
    if on.is_empty() {
        return None;
    }
    let day = today.year as u64 * 10_000 + today.month as u64 * 100 + today.day as u64;
    let mut rng = crate::rng::Rng::new(
        (p.character.id as u64).wrapping_mul(0x9E37_79B9_7F4A_7C15) ^ (day << 8) ^ slot as u64,
    );
    Some(on[rng.below(on.len())])
}

/// Chọn một việc trong menu nhiệm vụ ngày: nhận, hoàn thành (nhận thưởng) hay hủy.
pub fn act(
    cat: &Catalog,
    p: &mut Player,
    npc_id: u32,
    action: u8,
    today: Date,
    out: &mut Outcome,
) -> Result<(), String> {
    at_npc(cat, p, npc_id)?;
    let d = &cat.daily;
    match action {
        ACCEPT => {
            if p.daily.quest.is_some() {
                return Err("Con đang làm một nhiệm vụ hàng ngày rồi.".into());
            }
            let taken = taken_today(p, today);
            if taken >= d.per_day {
                return Err(format!(
                    "Hôm nay con đã nhận đủ {}/{} nhiệm vụ hàng ngày.",
                    taken, d.per_day
                ));
            }
            let def = pick(cat, p, today, taken).ok_or("Hiện chưa có nhiệm vụ hàng ngày nào")?;
            let level = p.character.level;
            let q = DailyQuest {
                quest_id: def.id,
                level,
                progress: 0,
                target: def.target(level),
            };
            p.daily.day = Some(today);
            p.daily.taken = taken + 1;
            p.daily.quest = Some(q);
            out.notices
                .push("Nhận nhiệm vụ hàng ngày thành công.".into());
            out.daily.push(News::Quest(q));
        }
        CANCEL => {
            if p.daily.quest.take().is_none() {
                return Err("Con chưa nhận nhiệm vụ hàng ngày nào.".into());
            }
            out.daily.push(News::None);
            out.notices.push("Hủy nhiệm vụ thành công".into());
        }
        COMPLETE => {
            let q = p
                .daily
                .quest
                .ok_or("Con chưa nhận nhiệm vụ hàng ngày nào.")?;
            let name = d.quest(q.quest_id).map_or_else(
                || format!("Nhiệm vụ ngày #{}", q.quest_id),
                |def| def.name.clone(),
            );
            if q.progress < q.target {
                let what = d.quest(q.quest_id).map_or_else(
                    || format!("{}/{}", q.progress, q.target),
                    |def| def.describe(q.progress, q.target),
                );
                return Err(format!("Nhiệm vụ chưa xong: {what}"));
            }
            let (exp, xu) = d.reward(q.level);
            let mut lines = Vec::new();
            if exp > 0 {
                lines.push(format!("{exp} kinh nghiệm"));
                if characters::gain_exp(&mut p.character, exp, cat) > 0 {
                    stats::refill(cat, p);
                    out.notices.push(format!("Lên cấp {}!", p.character.level));
                }
            }
            if xu > 0 {
                // Như s2c/1195 loại 2 của game gốc: "590 xu khóa".
                lines.push(format!("{xu} xu khóa"));
                crate::wallet::gain(&mut p.character, crate::wallet::Currency::XuKhoa, xu);
            }
            p.daily.quest = None;
            out.character_changed = true;
            out.daily.push(News::Done {
                name,
                rewards: lines,
            });
        }
        other => return Err(format!("Không có việc {other} trong menu nhiệm vụ ngày")),
    }
    Ok(())
}

/// Cộng `add` vào tiến độ nếu nhiệm vụ đang giữ là loại `kind` (tối đa bằng mục tiêu).
fn advance(cat: &Catalog, p: &mut Player, kind: DailyKind, add: u64, out: &mut Outcome) {
    let Some(q) = p.daily.quest.as_mut() else {
        return;
    };
    if add == 0 || q.progress >= q.target {
        return;
    }
    if cat.daily.quest(q.quest_id).map(|d| d.kind) != Some(kind) {
        return;
    }
    q.progress = (q.progress as u64 + add).min(q.target as u64) as u32;
    out.daily.push(News::Progress {
        progress: q.progress,
        target: q.target,
    });
}

/// Thắng quái `mob`; `rewarded` là trận còn cho thưởng (không cao hơn quái quá `reward_max_gap` cấp). Tiêu diệt Boss
/// cộng 1 khi quái là boss, loại `kill` cộng 1 khi còn thưởng.
pub fn battle_won(cat: &Catalog, p: &mut Player, mob: &MobDef, rewarded: bool, out: &mut Outcome) {
    if mob.boss {
        advance(cat, p, DailyKind::Boss, 1, out);
    }
    if rewarded {
        advance(cat, p, DailyKind::Kill, 1, out);
    }
}

/// Vừa nhặt `amount` Xu khóa quái rơi trên đất: Nhặt xu cộng đúng số đó.
pub fn picked_xu_khoa(cat: &Catalog, p: &mut Player, amount: u64, out: &mut Outcome) {
    advance(cat, p, DailyKind::Xu, amount, out);
}

/// Vừa dùng một bình trong trận.
pub fn used_item(cat: &Catalog, p: &mut Player, out: &mut Outcome) {
    advance(cat, p, DailyKind::UseItem, 1, out);
}

/// Vừa nâng cấp thành công một trang bị ở Pháp sư.
pub fn upgraded(cat: &Catalog, p: &mut Player, out: &mut Outcome) {
    advance(cat, p, DailyKind::Upgrade, 1, out);
}

/// DailyMenu: `u32 mã NPC, str tên NPC, str lời, u8 đã nhận hôm nay, u8 tối đa, u8 n, n × {u8 việc, str chữ}`.
pub fn menu_body(cat: &Catalog, m: &Menu) -> Vec<u8> {
    let name = cat.npc(m.npc).map_or("", |n| n.name.as_str());
    m.actions
        .iter()
        .fold(
            Writer::new()
                .u32(m.npc)
                .str(name)
                .str(&m.text())
                .u8(m.taken)
                .u8(m.per_day)
                .u8(m.actions.len() as u8),
            |w, (a, label)| w.u8(*a).str(label),
        )
        .into_bytes()
}

/// DailyQuest, như `s2c/1195` của game gốc: `u8 loại`; 0 không giữ nhiệm vụ; 1 `u32 mã, str tên, str mẫu (%d),
/// u32 tiến độ, u32 mục tiêu`; 2 vừa trả: `str tên, u8 n, n × str phần thưởng`; 3 tiến độ: `u32 tiến độ, u32 mục
/// tiêu`.
pub fn news_body(cat: &Catalog, n: &News) -> Vec<u8> {
    match n {
        News::None => vec![0],
        News::Quest(q) => {
            let (name, text) = cat
                .daily
                .quest(q.quest_id)
                .map_or((String::new(), String::new()), |d| {
                    (d.name.clone(), d.text.clone())
                });
            Writer::new()
                .u8(1)
                .u32(q.quest_id)
                .str(&name)
                .str(&text)
                .u32(q.progress)
                .u32(q.target)
                .into_bytes()
        }
        News::Done { name, rewards } => rewards
            .iter()
            .fold(
                Writer::new().u8(2).str(name).u8(rewards.len() as u8),
                |w, l| w.str(l),
            )
            .into_bytes(),
        News::Progress { progress, target } => {
            Writer::new().u8(3).u32(*progress).u32(*target).into_bytes()
        }
    }
}

/// Gói client dựng sẵn và hàm đọc gói server, cho test và client thử.
pub mod client {
    use super::*;

    pub fn menu(npc: u32) -> Vec<u8> {
        Writer::new().u32(npc).into_bytes()
    }

    pub fn action(npc: u32, action: u8) -> Vec<u8> {
        Writer::new().u32(npc).u8(action).into_bytes()
    }

    /// Menu đọc được từ DailyMenu.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct MenuInfo {
        pub npc: u32,
        pub name: String,
        pub text: String,
        pub taken: u8,
        pub per_day: u8,
        pub actions: Vec<(u8, String)>,
    }

    pub fn read_menu(payload: &[u8]) -> Option<MenuInfo> {
        let mut rd = Reader::new(payload);
        let (npc, name, text, taken, per_day) =
            (rd.u32()?, rd.str()?, rd.str()?, rd.u8()?, rd.u8()?);
        let mut actions = Vec::new();
        for _ in 0..rd.u8()? {
            actions.push((rd.u8()?, rd.str()?));
        }
        rd.done().then_some(MenuInfo {
            npc,
            name,
            text,
            taken,
            per_day,
            actions,
        })
    }

    /// DailyQuest đọc được.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub enum QuestInfo {
        None,
        Quest {
            id: u32,
            name: String,
            text: String,
            progress: u32,
            target: u32,
        },
        Done {
            name: String,
            rewards: Vec<String>,
        },
        Progress {
            progress: u32,
            target: u32,
        },
    }

    pub fn read_quest(payload: &[u8]) -> Option<QuestInfo> {
        let mut rd = Reader::new(payload);
        let q = match rd.u8()? {
            0 => QuestInfo::None,
            1 => QuestInfo::Quest {
                id: rd.u32()?,
                name: rd.str()?,
                text: rd.str()?,
                progress: rd.u32()?,
                target: rd.u32()?,
            },
            2 => {
                let name = rd.str()?;
                let mut rewards = Vec::new();
                for _ in 0..rd.u8()? {
                    rewards.push(rd.str()?);
                }
                QuestInfo::Done { name, rewards }
            }
            3 => QuestInfo::Progress {
                progress: rd.u32()?,
                target: rd.u32()?,
            },
            _ => return None,
        };
        rd.done().then_some(q)
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::store::{Character, Daily};

    const DAY: Date = Date {
        year: 2026,
        month: 11,
        day: 29,
    };
    const NEXT: Date = Date {
        year: 2026,
        month: 11,
        day: 30,
    };

    /// Thế giới mẫu: Hương Lão (102) ở Làng Khởi Đầu, ba loại nhiệm vụ đang bật và Nâng cấp trang bị đang tắt.
    fn cat() -> Catalog {
        Catalog::sample()
    }

    /// Nhân vật cấp `level` đứng cạnh Hương Lão.
    fn player(cat: &Catalog, level: u16) -> Player {
        let n = cat.npc(cat.daily.npc).unwrap();
        Player {
            character: Character {
                id: 7,
                element: 1,
                level,
                hp: 60,
                map: n.map,
                x: n.x + 40,
                y: n.y,
                ..Default::default()
            },
            ..Default::default()
        }
    }

    fn accept(cat: &Catalog, p: &mut Player, today: Date) -> Result<Outcome, String> {
        let mut out = Outcome::default();
        act(cat, p, cat.daily.npc, ACCEPT, today, &mut out).map(|()| out)
    }

    fn hold(cat: &Catalog, p: &mut Player, kind: DailyKind) {
        let def = cat.daily.quests.iter().find(|q| q.kind == kind).unwrap();
        p.daily.quest = Some(DailyQuest {
            quest_id: def.id,
            level: p.character.level,
            progress: 0,
            target: def.target(p.character.level),
        });
    }

    #[test]
    fn rewards_follow_the_measured_tiers() {
        // Số đo game gốc (nhật ký app): cấp 31–36 → 727 EXP, 590 Xu khóa; cấp 45–47 → 993, 700; cấp 81–85 →
        // 1.740, 1.010.
        let d = &Catalog::builtin().daily;
        for lv in [31, 32, 33, 36, 39] {
            assert_eq!(d.reward(lv), (727, 590), "cấp {lv}");
        }
        assert_eq!(d.reward(45), (993, 700));
        assert_eq!(d.reward(47), (993, 700));
        assert_eq!(d.reward(85), (1740, 1010));
        // Giữa hai mốc: nội suy theo bậc (bậc 60 nằm giữa 40 và 80).
        assert_eq!(d.reward(60), (1367, 855));
        // Ngoài khoảng: kéo dài theo đoạn gần nhất, cấp thấp ít nhất là bậc 10.
        assert_eq!(d.reward(1), d.reward(10));
        let (e10, x10) = d.reward(10);
        assert!(e10 > 0 && e10 < 727 && x10 > 0 && x10 < 590, "{e10} {x10}");
        let (e100, x100) = d.reward(100);
        assert!(e100 > 1740 && x100 > 1010);
    }

    #[test]
    fn coin_target_grows_with_the_level() {
        // Game gốc: Nhặt xu cần 500 + 50 × cấp Xu khóa (cấp 31: 2.050, 32: 2.100, 44: 2.700, 45: 2.750, 70: 4.000).
        let d = DailyDef {
            id: 113,
            name: "Nhặt xu".into(),
            text: "Thu thập %d xu khóa từ đánh quái".into(),
            kind: DailyKind::Xu,
            count: 500,
            per_level: 50,
            enabled: true,
        };
        for (lv, t) in [(31, 2050), (32, 2100), (44, 2700), (45, 2750), (70, 4000)] {
            assert_eq!(d.target(lv), t);
        }
        assert_eq!(
            d.describe(218, 2100),
            "Thu thập 218/2100 xu khóa từ đánh quái"
        );
    }

    #[test]
    fn three_per_day_cancel_still_counts_and_midnight_resets() {
        let cat = cat();
        let mut p = player(&cat, 12);
        let m = menu(&cat, &p, 102, DAY).unwrap();
        assert_eq!(
            (m.text(), m.actions.clone()),
            (
                "Hôm nay con đã nhận 0/3 nhiệm vụ hàng ngày.".to_string(),
                vec![(ACCEPT, "Nhận nhiệm vụ")]
            )
        );
        for n in 1..=3u8 {
            let out = accept(&cat, &mut p, DAY).unwrap();
            assert_eq!(out.notices, ["Nhận nhiệm vụ hàng ngày thành công."]);
            assert!(matches!(out.daily[..], [News::Quest(_)]));
            assert_eq!(
                menu(&cat, &p, 102, DAY).unwrap().actions,
                [(CANCEL, "Hủy nhiệm vụ hiện tại")]
            );
            assert_eq!(
                accept(&cat, &mut p, DAY).unwrap_err(),
                "Con đang làm một nhiệm vụ hàng ngày rồi."
            );
            // Hủy: không còn nhiệm vụ, nhưng lượt vẫn tính.
            let mut out = Outcome::default();
            act(&cat, &mut p, 102, CANCEL, DAY, &mut out).unwrap();
            assert_eq!(out.daily, [News::None]);
            assert_eq!(out.notices, ["Hủy nhiệm vụ thành công"]);
            assert_eq!(taken_today(&p, DAY), n);
        }
        assert_eq!(
            accept(&cat, &mut p, DAY).unwrap_err(),
            "Hôm nay con đã nhận đủ 3/3 nhiệm vụ hàng ngày."
        );
        // Sang ngày (0 giờ giờ Việt Nam): lại được 3 lượt.
        assert_eq!(menu(&cat, &p, 102, NEXT).unwrap().taken, 0);
        accept(&cat, &mut p, NEXT).unwrap();
        assert_eq!((p.daily.day, p.daily.taken), (Some(NEXT), 1));
    }

    #[test]
    fn the_npc_must_be_the_daily_one_and_near() {
        let cat = cat();
        let mut p = player(&cat, 5);
        assert_eq!(
            menu(&cat, &p, 1, DAY).unwrap_err(),
            "NPC này không giao nhiệm vụ hàng ngày"
        );
        p.character.x += 400;
        assert!(menu(&cat, &p, 102, DAY)
            .unwrap_err()
            .starts_with("Hãy lại gần"));
        assert!(accept(&cat, &mut p, DAY).is_err());
        assert_eq!(p.daily, Daily::default(), "từ chối thì không tốn lượt");
    }

    #[test]
    fn progress_counts_only_the_held_kind_and_stops_at_the_target() {
        let cat = cat();
        let mob = cat.mob(1).unwrap().clone();
        let mut boss = mob.clone();
        boss.boss = true;

        let mut p = player(&cat, 10);
        hold(&cat, &mut p, DailyKind::UseItem);
        let mut out = Outcome::default();
        battle_won(&cat, &mut p, &boss, true, &mut out);
        picked_xu_khoa(&cat, &mut p, 40, &mut out);
        assert!(
            out.daily.is_empty(),
            "thắng trận, nhặt Xu khóa không tính cho Sử dụng vật phẩm"
        );
        for _ in 0..5 {
            used_item(&cat, &mut p, &mut out);
        }
        assert_eq!(
            out.daily,
            [1, 2, 3].map(|n| News::Progress {
                progress: n,
                target: 3
            })
        );

        let mut p = player(&cat, 10);
        hold(&cat, &mut p, DailyKind::Xu);
        let target = p.daily.quest.unwrap().target;
        let mut out = Outcome::default();
        battle_won(&cat, &mut p, &mob, true, &mut out);
        picked_xu_khoa(&cat, &mut p, 0, &mut out);
        assert!(
            out.daily.is_empty(),
            "chỉ thắng trận, chưa nhặt Xu khóa thì không tính"
        );
        picked_xu_khoa(&cat, &mut p, 30, &mut out);
        used_item(&cat, &mut p, &mut out);
        assert_eq!(
            out.daily,
            [News::Progress {
                progress: 30,
                target
            }]
        );
        picked_xu_khoa(&cat, &mut p, 1_000_000, &mut out);
        assert_eq!(p.daily.quest.unwrap().progress, target);

        let mut p = player(&cat, 10);
        hold(&cat, &mut p, DailyKind::Boss);
        let mut out = Outcome::default();
        battle_won(&cat, &mut p, &mob, true, &mut out);
        assert!(
            out.daily.is_empty(),
            "quái thường không tính cho Tiêu diệt Boss"
        );
        battle_won(&cat, &mut p, &boss, false, &mut out);
        assert_eq!(
            out.daily,
            [News::Progress {
                progress: 1,
                target: 1
            }]
        );
    }

    #[test]
    fn completing_pays_by_the_level_when_taken() {
        let cat = cat();
        let mut p = player(&cat, 12);
        hold(&cat, &mut p, DailyKind::UseItem);
        let mut out = Outcome::default();
        assert_eq!(
            act(&cat, &mut p, 102, COMPLETE, DAY, &mut out).unwrap_err(),
            "Nhiệm vụ chưa xong: Sử dụng 0/3 vật phẩm trong trận đấu"
        );
        for _ in 0..3 {
            used_item(&cat, &mut p, &mut out);
        }
        assert_eq!(
            menu(&cat, &p, 102, DAY).unwrap().actions,
            [
                (COMPLETE, "Hoàn thành nhiệm vụ"),
                (CANCEL, "Hủy nhiệm vụ hiện tại")
            ]
        );
        // Lên cấp giữa chừng không đổi phần thưởng: tính theo cấp lúc nhận.
        p.character.level = 25;
        let (exp, xu) = cat.daily.reward(12);
        let mut out = Outcome::default();
        act(&cat, &mut p, 102, COMPLETE, DAY, &mut out).unwrap();
        assert_eq!(
            out.daily,
            [News::Done {
                name: "Sử dụng vật phẩm".into(),
                rewards: vec![format!("{exp} kinh nghiệm"), format!("{xu} xu khóa")]
            }]
        );
        assert_eq!(
            (p.character.xu, p.character.xu_khoa),
            (0, xu),
            "thưởng Xu khóa"
        );
        assert_eq!(p.daily.quest, None);
        assert!(out.character_changed);
    }

    #[test]
    fn packets_round_trip() {
        let cat = cat();
        let q = DailyQuest {
            quest_id: 116,
            level: 12,
            progress: 1,
            target: 3,
        };
        assert_eq!(
            client::read_quest(&news_body(&cat, &News::Quest(q))),
            Some(client::QuestInfo::Quest {
                id: 116,
                name: "Sử dụng vật phẩm".into(),
                text: "Sử dụng %d vật phẩm trong trận đấu".into(),
                progress: 1,
                target: 3
            })
        );
        assert_eq!(news_body(&cat, &News::None), [0]);
        let p = player(&cat, 3);
        let m = menu(&cat, &p, 102, DAY).unwrap();
        let info = client::read_menu(&menu_body(&cat, &m)).unwrap();
        assert_eq!(
            (info.name.as_str(), info.taken, info.per_day),
            ("Hương Lão Trần Bá", 0, 3)
        );
    }
}
