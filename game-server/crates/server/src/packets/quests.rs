//! Gói nhiệm vụ (README.md, bảng giao thức).

use crate::prelude::*;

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

pub(crate) fn quests_body(cat: &Catalog, p: &Player) -> Vec<u8> {
    let active: Vec<_> = p
        .quests
        .iter()
        .filter(|q| !q.done)
        .filter_map(|q| Some((q, cat.quest(q.quest_id)?)))
        .collect();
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
