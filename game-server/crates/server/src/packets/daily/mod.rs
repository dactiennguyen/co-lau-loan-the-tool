//! Gói nhiệm vụ hằng ngày (README.md, bảng giao thức).

use game_core::daily::{DailyNotice, Menu, News, QuestName};

use crate::prelude::*;
use crate::text::tr;

/// Chữ của một dòng menu nhiệm vụ ngày: lời của core (dịch) hay chuỗi có sẵn (test gói).
pub(crate) trait Label {
    fn label(&self) -> String;
}

impl Label for DailyNotice {
    fn label(&self) -> String {
        tr(self)
    }
}

impl Label for &str {
    fn label(&self) -> String {
        self.to_string()
    }
}

pub(crate) fn menu_body<L: Label>(cat: &Catalog, m: &Menu<L>) -> Vec<u8> {
    let name = cat.npc(m.npc).map_or("", |n| n.name.as_str());
    m.actions
        .iter()
        .fold(
            Writer::new()
                .u32(m.npc)
                .str(name)
                .str(&tr(&m.text()))
                .u8(m.taken)
                .u8(m.per_day)
                .u8(m.actions.len() as u8),
            |w, (a, label)| w.u8(*a).str(&label.label()),
        )
        .into_bytes()
}

pub(crate) fn news_body(cat: &Catalog, n: &News) -> Vec<u8> {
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
        News::Done { name, rewards } => {
            let name = match name {
                QuestName::Named(s) => s.clone(),
                QuestName::Removed(id) => tr(&DailyNotice::RemovedName { id: *id }),
            };
            rewards
                .iter()
                .fold(
                    Writer::new().u8(2).str(&name).u8(rewards.len() as u8),
                    |w, l| w.str(&tr(l)),
                )
                .into_bytes()
        }
        News::Progress { progress, target } => {
            Writer::new().u8(3).u32(*progress).u32(*target).into_bytes()
        }
    }
}

pub mod client {
    use super::*;

    pub fn menu(npc: u32) -> Vec<u8> {
        Writer::new().u32(npc).into_bytes()
    }

    pub fn action(npc: u32, action: u8) -> Vec<u8> {
        Writer::new().u32(npc).u8(action).into_bytes()
    }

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
mod tests;
