//! Gói nhiệm vụ (README.md, bảng giao thức).

use crate::prelude::*;
use game_core::data::{QuestDef, Step};
use game_core::model::QuestProgress;

pub(crate) fn npc_say_body(npc: u32, name: &str, text: &str, rows: &[(u8, String)]) -> Vec<u8> {
    rows.iter()
        .fold(
            Writer::new()
                .u32(npc)
                .str(name)
                .str(text)
                .u8(rows.len() as u8),
            |w, (id, label)| w.u8(*id).str(label),
        )
        .into_bytes()
}

pub(crate) fn quest_done_body(id: u32, name: &str, rewards: &[String]) -> Vec<u8> {
    rewards
        .iter()
        .fold(
            Writer::new().u32(id).str(name).u8(rewards.len() as u8),
            |w, l| w.str(l),
        )
        .into_bytes()
}

pub(crate) fn notice_body(text: &str) -> Vec<u8> {
    Writer::new().str(text).into_bytes()
}

/// Bước không gắn NPC: như `npcId = -1` (ffffffff) của s2c/39 game gốc.
pub const NO_PLACE: u32 = u32::MAX;

pub const GOAL_NONE: u8 = 0;
pub const GOAL_NPC: u8 = 1;
pub const GOAL_MOB: u8 = 2;
pub const GOAL_BOSS: u8 = 3;
pub const GOAL_MAP: u8 = 4;

/// Loại đích tìm đường của bước như `com.mh.b.sqz` (0 không tự tìm, 1 NPC, 2 quái, 3 boss, 4 bản đồ) và đích: mã NPC,
/// mã quái hay mã bản đồ (`com.mh.b.sqa.a(sqlp, sqs)` 0x1a4649c đọc `sqpo.g` cho NPC, `sqpo.c` cho quái và boss).
pub fn goal(step: &Step) -> (u8, u32) {
    match step {
        Step::Talk { npc, .. } | Step::Give { npc, .. } | Step::Duel { npc, .. } => {
            (GOAL_NPC, *npc)
        }
        Step::Kill { mob, .. } => (GOAL_MOB, *mob),
        Step::Damage { mob, .. } => (GOAL_BOSS, *mob),
        Step::Reach { map, .. } => (GOAL_MAP, u32::from(*map)),
        _ => (GOAL_NONE, NO_PLACE),
    }
}

fn active<'a>(cat: &'a Catalog, p: &'a Player) -> Vec<(&'a QuestProgress, &'a QuestDef)> {
    p.quests
        .iter()
        .filter(|q| !q.done)
        .filter_map(|q| Some((q, cat.quest(q.quest_id)?)))
        .collect()
}

pub(crate) fn quests_body(cat: &Catalog, p: &Player) -> Vec<u8> {
    let active = active(cat, p);
    let mut w = Writer::new().u16(active.len() as u16);
    for (q, def) in active {
        w = w
            .u32(def.id)
            .str(&def.name)
            .str(&def.description)
            .u8(q.step)
            .u32(q.progress)
            .u8(def.steps.len() as u8);
        w = def
            .steps
            .iter()
            .fold(w, |w, s| w.str(s.text()).u32(s.need()));
    }
    w.into_bytes()
}

/// QuestGoals (gửi ngay sau mỗi Quests, cùng thứ tự nhiệm vụ): `u16 n`; mỗi nhiệm vụ `u32 mã, u8 số bước`; mỗi bước
/// `u32 chỗ` (mã NPC cho dấu hỏi, như `sqpo.e` của s2c/39; `ffffffff` khi không có), `u8 loại đích, u32 đích` ([`goal`]).
/// Gói riêng để Quests giữ nguyên bố cục cho client cũ (client cũ không đăng ký opcode này nên bỏ qua):
/// docs/app/quest-pathfind.md#dấu-hỏi-online.
pub(crate) fn quest_goals_body(cat: &Catalog, p: &Player) -> Vec<u8> {
    let active = active(cat, p);
    let mut w = Writer::new().u16(active.len() as u16);
    for (_, def) in active {
        w = w.u32(def.id).u8(def.steps.len() as u8);
        w = def.steps.iter().fold(w, |w, s| {
            let (kind, target) = goal(s);
            w.u32(s.npc().unwrap_or(NO_PLACE)).u8(kind).u32(target)
        });
    }
    w.into_bytes()
}

pub mod client {
    use super::*;

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct QuestRow {
        pub id: u32,
        pub name: String,
        pub description: String,
        pub step: u8,
        pub progress: u32,
        /// `(nội dung, cần)` của từng bước.
        pub steps: Vec<(String, u32)>,
    }

    pub fn quests(payload: &[u8]) -> Option<Vec<QuestRow>> {
        let mut rd = Reader::new(payload);
        let rows = (0..rd.u16()?)
            .map(|_| {
                let (id, name, description) = (rd.u32()?, rd.str()?, rd.str()?);
                let (step, progress) = (rd.u8()?, rd.u32()?);
                let steps = (0..rd.u8()?)
                    .map(|_| Some((rd.str()?, rd.u32()?)))
                    .collect::<Option<Vec<_>>>()?;
                Some(QuestRow {
                    id,
                    name,
                    description,
                    step,
                    progress,
                    steps,
                })
            })
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(rows)
    }

    /// Đích của một bước trong QuestGoals: mã NPC (dấu hỏi), loại đích, đích ([`super::goal`]).
    #[derive(Debug, Clone, Copy, PartialEq, Eq)]
    pub struct StepGoal {
        pub place: Option<u32>,
        pub kind: u8,
        pub target: u32,
    }

    /// QuestGoals: `(mã nhiệm vụ, đích từng bước)`.
    pub fn quest_goals(payload: &[u8]) -> Option<Vec<(u32, Vec<StepGoal>)>> {
        let mut rd = Reader::new(payload);
        let rows = (0..rd.u16()?)
            .map(|_| {
                let id = rd.u32()?;
                let steps = (0..rd.u8()?)
                    .map(|_| {
                        let (place, kind, target) = (rd.u32()?, rd.u8()?, rd.u32()?);
                        Some(StepGoal {
                            place: (place != NO_PLACE).then_some(place),
                            kind,
                            target,
                        })
                    })
                    .collect::<Option<Vec<_>>>()?;
                Some((id, steps))
            })
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(rows)
    }

    /// NpcSay: `(mã NPC, tên NPC, lời, các nút (mã dòng, chữ))`.
    pub type NpcSay = (u32, String, String, Vec<(u8, String)>);

    pub fn npc_say(payload: &[u8]) -> Option<NpcSay> {
        let mut rd = Reader::new(payload);
        let (npc, name, text) = (rd.u32()?, rd.str()?, rd.str()?);
        let rows = (0..rd.u8()?)
            .map(|_| Some((rd.u8()?, rd.str()?)))
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some((npc, name, text, rows))
    }

    /// QuestDone: `(mã, tên, các dòng phần thưởng)`.
    pub fn quest_done(payload: &[u8]) -> Option<(u32, String, Vec<String>)> {
        let mut rd = Reader::new(payload);
        let (id, name) = (rd.u32()?, rd.str()?);
        let lines = (0..rd.u8()?)
            .map(|_| rd.str())
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some((id, name, lines))
    }

    /// OpenPanel: `u8 bảng` (0 Cẩm nang, 1 Bản thân, 2 tab Chỉ số, 3 tab Kỹ năng).
    pub fn open_panel(panel: u8) -> Vec<u8> {
        Writer::new().u8(panel).into_bytes()
    }

    pub fn notice(payload: &[u8]) -> Option<String> {
        let mut rd = Reader::new(payload);
        let s = rd.str()?;
        rd.done().then_some(s)
    }
}
