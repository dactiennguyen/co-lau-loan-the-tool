//! Nhật ký nhân vật (docs/rules/admin.md#nhật-ký-nhân-vật): so nhân vật trước và sau một thao tác (như `diff` của đồ),
//! ra từng việc: lên cấp, EXP ngoài trận, nhận / xong / bỏ nhiệm vụ, nhận / xong / huỷ nhiệm vụ ngày, cộng điểm tiềm
//! năng, học kỹ năng, Tẩy điểm. Nguồn (`source`) là nguồn của lịch sử đồ (gói đang xử lý, hay `admin`).

use serde_json::{json, Value};
use strum::EnumIter;

use crate::action::{Msg, Outcome};
use crate::daily::News;
use crate::data::Catalog;
use crate::model::{Appearance, Player};
use crate::trials::Run;
use crate::wallet::Currency;

#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, PartialOrd, Ord, EnumIter)]
pub enum JournalKind {
    /// Cấp đổi: `{from, to}` (lên cấp, hay quản trị viên sửa).
    Level,
    /// EXP ngoài trận (EXP trận đã ở lịch sử trận): `{exp, level, expAfter}`, `exp` âm là mất.
    Exp,
    /// `{quest}`.
    QuestAccepted,
    QuestDone,
    /// Nhiệm vụ biến mất khỏi danh sách (quản trị viên xoá): `{quest}`.
    QuestRemoved,
    /// Nhiệm vụ ngày: `{quest}`.
    DailyAccepted,
    DailyDone,
    DailyCancelled,
    /// Cộng điểm tiềm năng: `{added: [4 số], left}` theo thứ tự Cường Lực, Thân Pháp, Nội Lực, Thể Lực.
    Points,
    /// Tẩy Tủy Đan / quản trị: điểm đã cộng giảm: `{before: [4], after: [4], left}`.
    PointsReset,
    /// Học hay nâng kỹ năng: `{skill, from, to, left}`.
    Skill,
    /// Tẩy Kinh Đan / quản trị: kỹ năng mất cấp: `{skills: [{skill, from, to}], left}`.
    SkillReset,
    /// Server chặn bước đi (`movement::Rejects`, mỗi `Rejects::FLUSH` lần hay lúc rời game một dòng):
    /// `{map, count, outside, jump, physics, speed}`.
    MoveReject,
    /// Trận Tàn Sát của Tranh Bá (docs/rules/clan.md#tranh-bá-sứ-quân): `{week, foe, foeName, won, points, streak, void}`,
    /// `void` là lý do không tính điểm (`same_foe`, `same_device`, `early_exit`) hay null.
    ClanWarFight,
    /// Thư quà Tranh Bá đã gửi: `{week, board, rank, clan, clanName}` (`board` 0 Sát Thương Boss, 1 Chiến PK).
    ClanWarPrize,
    /// Đổi tên (docs/rules/profile.md): `{from, to, price, currency}`, `price` là số đã trả bằng tiền `currency` (0 Xu,
    /// 2 Kim).
    Rename,
    /// Đổi ngoại hình: `{from: [6], to: [6], price, currency}` (khối lựa chọn: giới tính, khuôn mặt, kiểu tóc, màu da, màu
    /// tóc, hệ).
    Look,
    /// Hết một lượt leo Thập Nhị Ải (docs/rules/trials.md): `{day, level, cleared, gates, end, cards: [[thẻ, bậc]], guarded,
    /// partial, countered, hit, replays, kim}`; `end` là `trials::End::code`.
    Trial,
}

impl JournalKind {
    pub fn all() -> impl Iterator<Item = Self> + Clone {
        <Self as strum::IntoEnumIterator>::iter()
    }

    pub fn code(self) -> &'static str {
        match self {
            Self::Level => "level",
            Self::Exp => "exp",
            Self::QuestAccepted => "quest_accept",
            Self::QuestDone => "quest_done",
            Self::QuestRemoved => "quest_remove",
            Self::DailyAccepted => "daily_accept",
            Self::DailyDone => "daily_done",
            Self::DailyCancelled => "daily_cancel",
            Self::Points => "points",
            Self::PointsReset => "points_reset",
            Self::Skill => "skill",
            Self::SkillReset => "skill_reset",
            Self::MoveReject => "move_reject",
            Self::ClanWarFight => "clan_war_fight",
            Self::ClanWarPrize => "clan_war_prize",
            Self::Rename => "rename",
            Self::Look => "look",
            Self::Trial => "trial",
        }
    }

    pub fn from_code(s: &str) -> Option<Self> {
        <Self as strum::IntoEnumIterator>::iter().find(|k| k.code() == s)
    }
}

impl Msg for JournalKind {
    fn key(&self) -> &'static str {
        match self {
            Self::Level => "admin.text.journal_kind.level",
            Self::Exp => "admin.text.journal_kind.exp",
            Self::QuestAccepted => "admin.text.journal_kind.quest_accept",
            Self::QuestDone => "admin.text.journal_kind.quest_done",
            Self::QuestRemoved => "admin.text.journal_kind.quest_remove",
            Self::DailyAccepted => "admin.text.journal_kind.daily_accept",
            Self::DailyDone => "admin.text.journal_kind.daily_done",
            Self::DailyCancelled => "admin.text.journal_kind.daily_cancel",
            Self::Points => "admin.text.journal_kind.points",
            Self::PointsReset => "admin.text.journal_kind.points_reset",
            Self::Skill => "admin.text.journal_kind.skill",
            Self::SkillReset => "admin.text.journal_kind.skill_reset",
            Self::MoveReject => "admin.text.journal_kind.move_reject",
            Self::ClanWarFight => "admin.text.journal_kind.clan_war_fight",
            Self::ClanWarPrize => "admin.text.journal_kind.clan_war_prize",
            Self::Rename => "admin.text.journal_kind.rename",
            Self::Look => "admin.text.journal_kind.look",
            Self::Trial => "admin.text.journal_kind.trial",
        }
    }
}

/// Một việc trong nhật ký; `detail` là JSON nhỏ theo `kind` (doc của từng biến thể).
#[derive(Debug, Clone, PartialEq)]
pub struct JournalEntry {
    pub kind: JournalKind,
    pub detail: Value,
}

fn entry(kind: JournalKind, detail: Value) -> JournalEntry {
    JournalEntry { kind, detail }
}

/// Dòng Nhật ký cho các bước đi bị chặn đã đếm.
pub fn move_rejects(r: &crate::movement::Rejects) -> JournalEntry {
    entry(
        JournalKind::MoveReject,
        json!({ "map": r.map, "count": r.total(), "outside": r.outside, "jump": r.jump,
                "physics": r.physics, "speed": r.speed, "lag": r.lag, "clock": r.clock,
                "clockPercent": r.clock_percent }),
    )
}

/// Dòng Nhật ký của một trận Tàn Sát Tranh Bá (cả hai người mỗi người một dòng): `won` của người có dòng, `points` điểm
/// người thắng nhận, `streak` chuỗi của người có dòng sau trận, `void` lý do không tính điểm (`same_foe`, `same_device`,
/// `early_exit`).
pub fn clan_war_fight(
    week: i64,
    (foe, foe_name): (i64, &str),
    won: bool,
    points: u32,
    streak: u16,
    void: Option<&str>,
) -> JournalEntry {
    entry(
        JournalKind::ClanWarFight,
        json!({ "week": week, "foe": foe, "foeName": foe_name, "won": won, "points": points,
                "streak": streak, "void": void }),
    )
}

/// Dòng Nhật ký của một thư quà Tranh Bá đã gửi.
pub fn clan_war_prize(m: &crate::clan::war::WarMail) -> JournalEntry {
    entry(
        JournalKind::ClanWarPrize,
        json!({ "week": m.week, "board": m.board.id(), "rank": m.rank, "clan": m.clan,
                "clanName": m.clan_name }),
    )
}

/// Dòng Nhật ký của một lần Đổi tên: tên cũ, tên mới, số tiền và loại tiền đã trả.
pub fn renamed(from: &str, to: &str, (currency, price): (Currency, u64)) -> JournalEntry {
    entry(
        JournalKind::Rename,
        json!({ "from": from, "to": to, "price": price, "currency": currency as u8 }),
    )
}

/// Dòng Nhật ký của một lần Đổi ngoại hình: khối lựa chọn cũ và mới, số tiền và loại tiền đã trả.
pub fn look_changed(
    from: &Appearance,
    to: &Appearance,
    (currency, price): (Currency, u64),
) -> JournalEntry {
    entry(
        JournalKind::Look,
        json!({ "from": from, "to": to, "price": price, "currency": currency as u8 }),
    )
}

/// Dòng Nhật ký của một lượt leo Thập Nhị Ải vừa hết.
fn trial(cat: &Catalog, r: &Run) -> JournalEntry {
    let cards: Vec<[u8; 2]> = r.hand.iter().map(|h| [h.card.id(), h.level]).collect();
    let (c, d) = (r.count, r.day);
    entry(
        JournalKind::Trial,
        json!({ "day": format!("{:04}-{:02}-{:02}", d.year, d.month, d.day), "level": r.level,
                "cleared": r.cleared, "gates": cat.trials.gates.len(), "end": r.end.map(|e| e.code()),
                "cards": cards, "guarded": c.guarded, "partial": c.partial, "countered": c.countered,
                "hit": c.hit, "replays": r.replays, "kim": r.kim }),
    )
}

/// EXP từ cấp 1 tới (`level`, `exp`).
pub fn total_exp(cat: &Catalog, level: u16, exp: u64) -> u64 {
    (1..level.max(1))
        .map(|l| cat.exp_to_next(l))
        .fold(exp, u64::saturating_add)
}

/// Các việc khác nhau giữa `before` và `after`. `with_exp = false` thì không ra dòng EXP (thao tác của trận: EXP đã ở
/// lịch sử trận); lên cấp vẫn ghi. `out`: kết quả của thao tác (phân biệt nhiệm vụ ngày xong hay huỷ); `None` khi không
/// qua hàm luật (quản trị viên sửa): nhiệm vụ ngày mất mà chưa đủ tiến độ là huỷ.
pub fn journal(
    cat: &Catalog,
    before: &Player,
    after: &Player,
    with_exp: bool,
    out: Option<&Outcome>,
) -> Vec<JournalEntry> {
    let mut v = Vec::new();
    let (b, a) = (&before.character, &after.character);
    if a.level != b.level {
        v.push(entry(
            JournalKind::Level,
            json!({ "from": b.level, "to": a.level }),
        ));
    }
    if with_exp && (a.level, a.exp) != (b.level, b.exp) {
        let gained =
            total_exp(cat, a.level, a.exp) as i128 - total_exp(cat, b.level, b.exp) as i128;
        if gained != 0 {
            v.push(entry(
                JournalKind::Exp,
                json!({ "exp": gained.clamp(i64::MIN as i128, i64::MAX as i128) as i64,
                        "level": a.level, "expAfter": a.exp }),
            ));
        }
    }
    for q in &after.quests {
        match before.quests.iter().find(|o| o.quest_id == q.quest_id) {
            None => {
                v.push(entry(
                    JournalKind::QuestAccepted,
                    json!({ "quest": q.quest_id }),
                ));
                if q.done {
                    v.push(entry(
                        JournalKind::QuestDone,
                        json!({ "quest": q.quest_id }),
                    ));
                }
            }
            Some(o) if q.done && !o.done => {
                v.push(entry(
                    JournalKind::QuestDone,
                    json!({ "quest": q.quest_id }),
                ));
            }
            Some(_) => {}
        }
    }
    for o in &before.quests {
        if !after.quests.iter().any(|q| q.quest_id == o.quest_id) {
            v.push(entry(
                JournalKind::QuestRemoved,
                json!({ "quest": o.quest_id }),
            ));
        }
    }
    match (before.daily.quest, after.daily.quest) {
        (None, Some(q)) => v.push(entry(
            JournalKind::DailyAccepted,
            json!({ "quest": q.quest_id }),
        )),
        (Some(o), None) => {
            let done = match out {
                Some(out) => out.daily.iter().any(|n| matches!(n, News::Done { .. })),
                None => o.progress >= o.target,
            };
            let kind = if done {
                JournalKind::DailyDone
            } else {
                JournalKind::DailyCancelled
            };
            v.push(entry(kind, json!({ "quest": o.quest_id })));
        }
        (Some(o), Some(q)) if o.quest_id != q.quest_id => {
            v.push(entry(
                JournalKind::DailyCancelled,
                json!({ "quest": o.quest_id }),
            ));
            v.push(entry(
                JournalKind::DailyAccepted,
                json!({ "quest": q.quest_id }),
            ));
        }
        _ => {}
    }
    if let Some(r) = after.welfare.trial.as_ref().filter(|r| r.over()) {
        let known = before.welfare.trial.as_ref();
        if known.is_none_or(|o| !o.over() || o.started != r.started) {
            v.push(trial(cat, r));
        }
    }
    if a.alloc != b.alloc {
        if a.alloc.iter().zip(&b.alloc).any(|(x, y)| x < y) {
            v.push(entry(
                JournalKind::PointsReset,
                json!({ "before": b.alloc, "after": a.alloc, "left": a.points }),
            ));
        } else {
            let added: Vec<u16> = a.alloc.iter().zip(&b.alloc).map(|(x, y)| x - y).collect();
            v.push(entry(
                JournalKind::Points,
                json!({ "added": added, "left": a.points }),
            ));
        }
    }
    let level_of = |p: &Player, id: u32| {
        p.skills
            .iter()
            .find(|s| s.skill_id == id)
            .map_or(0, |s| s.level)
    };
    let mut lowered = Vec::new();
    for s in &before.skills {
        let to = level_of(after, s.skill_id);
        if to < s.level {
            lowered.push(json!({ "skill": s.skill_id, "from": s.level, "to": to }));
        }
    }
    if !lowered.is_empty() {
        v.push(entry(
            JournalKind::SkillReset,
            json!({ "skills": lowered, "left": a.skill_points }),
        ));
    }
    for s in &after.skills {
        let from = level_of(before, s.skill_id);
        if s.level > from {
            v.push(entry(
                JournalKind::Skill,
                json!({ "skill": s.skill_id, "from": from, "to": s.level, "left": a.skill_points }),
            ));
        }
    }
    v
}
