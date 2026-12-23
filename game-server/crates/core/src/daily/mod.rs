//! Nhiệm vụ hằng ngày: nhận, hủy, trả ở NPC; tiến độ do server tự đếm. Luật: docs/rules/daily.md
//! Hàm chỉ đổi `Player` và `Outcome::daily`; server chạy trong `Store::update_player`: tiến độ, EXP, Xu khóa cùng một transaction.

use crate::action::{CommonError, CommonNotice, GameError, Notice, Outcome};
use crate::characters;
use crate::common::Date;
mod config;
mod messages;

pub use config::*;
pub use messages::{DailyError, DailyNotice};

use crate::data::{Catalog, MobDef, TALK_RANGE};
use crate::model::{DailyQuest, Player};

/// `c2s` DailyAction.
pub const ACCEPT: u8 = 0;
pub const COMPLETE: u8 = 1;
pub const CANCEL: u8 = 2;

#[derive(Debug, Clone, PartialEq, Eq)]
pub enum News {
    None,
    Quest(DailyQuest),
    /// `rewards`: các dòng phần thưởng (`DailyNotice::Reward…`), server dịch khi ghi gói.
    Done {
        name: QuestName,
        rewards: Vec<Notice>,
    },
    Progress {
        progress: u32,
        target: u32,
    },
}

/// Tên nhiệm vụ trong gói DailyQuest (xong): tên trong world.toml (nội dung, không dịch), hay mã khi nhiệm vụ đã bị xoá
/// khỏi dữ liệu (server dịch `DailyNotice::RemovedName`).
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum QuestName {
    Named(String),
    Removed(u32),
}

impl From<&str> for QuestName {
    fn from(s: &str) -> Self {
        Self::Named(s.to_string())
    }
}

impl From<String> for QuestName {
    fn from(s: String) -> Self {
        Self::Named(s)
    }
}

/// `L`: chữ của dòng menu; [`menu`] trả `DailyNotice` (server dịch), test gói dùng chuỗi có sẵn.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Menu<L = DailyNotice> {
    pub npc: u32,
    pub taken: u8,
    pub per_day: u8,
    /// `(việc, chữ)` theo thứ tự hiện.
    pub actions: Vec<(u8, L)>,
}

impl<L> Menu<L> {
    pub fn text(&self) -> DailyNotice {
        DailyNotice::Menu {
            taken: self.taken,
            per_day: self.per_day,
        }
    }
}

pub fn taken_today(p: &Player, today: Date) -> u8 {
    if p.daily.day == Some(today) {
        p.daily.taken
    } else {
        0
    }
}

fn at_npc(cat: &Catalog, p: &Player, npc_id: u32) -> Result<(), GameError> {
    let d = &cat.daily;
    if d.npc == 0 || npc_id != d.npc {
        return Err(DailyError::NotDailyNpc.into());
    }
    let npc = cat
        .npc(npc_id)
        .ok_or(CommonError::NoSuchNpc { npc: npc_id })?;
    let c = &p.character;
    if npc.map != c.map {
        return Err(DailyError::GoTo {
            map: cat.map_name(npc.map),
            npc: npc.name.clone(),
        }
        .into());
    }
    if !npc.reaches(c.x, c.y, TALK_RANGE) {
        return Err(DailyError::ComeCloser {
            npc: npc.name.clone(),
        }
        .into());
    }
    Ok(())
}

pub fn menu(cat: &Catalog, p: &Player, npc_id: u32, today: Date) -> Result<Menu, GameError> {
    at_npc(cat, p, npc_id)?;
    let actions = match p.daily.quest {
        None => vec![(ACCEPT, DailyNotice::AcceptLabel)],
        Some(q) if q.progress >= q.target => vec![
            (COMPLETE, DailyNotice::CompleteLabel),
            (CANCEL, DailyNotice::CancelLabel),
        ],
        Some(_) => vec![(CANCEL, DailyNotice::CancelLabel)],
    };
    Ok(Menu {
        npc: npc_id,
        taken: taken_today(p, today),
        per_day: cat.daily.per_day,
        actions,
    })
}

/// Seed theo mã nhân vật, ngày và lượt: hủy rồi nhận lại không chọn lại được lượt cũ.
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

pub fn act(
    cat: &Catalog,
    p: &mut Player,
    npc_id: u32,
    action: u8,
    today: Date,
    out: &mut Outcome,
) -> Result<(), GameError> {
    at_npc(cat, p, npc_id)?;
    let d = &cat.daily;
    match action {
        ACCEPT => {
            if p.daily.quest.is_some() {
                return Err(DailyError::HasQuest.into());
            }
            let taken = taken_today(p, today);
            if taken >= d.per_day {
                return Err(DailyError::TakenAll {
                    taken,
                    per_day: d.per_day,
                }
                .into());
            }
            let def = pick(cat, p, today, taken).ok_or(DailyError::NoQuests)?;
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
            out.notices.push(DailyNotice::Accepted);
            out.daily.push(News::Quest(q));
        }
        CANCEL => {
            if p.daily.quest.take().is_none() {
                return Err(DailyError::NoQuest.into());
            }
            out.daily.push(News::None);
            out.notices.push(DailyNotice::Cancelled);
        }
        COMPLETE => {
            let q = p.daily.quest.ok_or(DailyError::NoQuest)?;
            let def = d.quest(q.quest_id);
            let name = def.map_or(QuestName::Removed(q.quest_id), |def| {
                QuestName::Named(def.name.clone())
            });
            if q.progress < q.target {
                return Err(match def {
                    Some(def) => DailyError::NotDone {
                        what: def.describe(q.progress, q.target),
                    },
                    None => DailyError::NotDoneCount {
                        progress: q.progress,
                        target: q.target,
                    },
                }
                .into());
            }
            let DailyPay { exp, xu_khoa, xu } = d.reward(q.level);
            let mut lines: Vec<Notice> = Vec::new();
            if exp > 0 {
                lines.push(CommonNotice::RewardExp { exp }.into());
                if characters::gain_exp(&mut p.character, exp, cat) > 0 {
                    out.notices.push(CommonNotice::LevelUp {
                        level: p.character.level,
                    });
                }
            }
            if xu_khoa > 0 {
                lines.push(DailyNotice::RewardXuKhoa { xu: xu_khoa }.into());
                crate::wallet::gain(&mut p.character, crate::wallet::Currency::XuKhoa, xu_khoa);
            }
            if xu > 0 {
                lines.push(DailyNotice::RewardXu { xu }.into());
                crate::wallet::gain(&mut p.character, crate::wallet::Currency::Xu, xu);
            }
            p.daily.quest = None;
            // Điểm năng động: mỗi lần nhận thưởng (docs/rules/activity.md).
            crate::events::apply(
                cat,
                p,
                &crate::events::GameEvent::DailyRewarded { today },
                out,
            );
            out.character_changed = true;
            out.daily.push(News::Done {
                name,
                rewards: lines,
            });
        }
        other => return Err(DailyError::NoAction { action: other }.into()),
    }
    Ok(())
}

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

/// `rewarded`: trận còn cho thưởng (không cao hơn quái quá `reward_max_gap` cấp).
pub fn battle_won(cat: &Catalog, p: &mut Player, mob: &MobDef, rewarded: bool, out: &mut Outcome) {
    if mob.boss {
        advance(cat, p, DailyKind::Boss, 1, out);
    }
    if rewarded {
        advance(cat, p, DailyKind::Kill, 1, out);
    }
}

pub fn picked_xu_khoa(cat: &Catalog, p: &mut Player, amount: u64, out: &mut Outcome) {
    advance(cat, p, DailyKind::Xu, amount, out);
}

pub fn used_item(cat: &Catalog, p: &mut Player, out: &mut Outcome) {
    advance(cat, p, DailyKind::UseItem, 1, out);
}

pub fn upgraded(cat: &Catalog, p: &mut Player, out: &mut Outcome) {
    advance(cat, p, DailyKind::Upgrade, 1, out);
}

#[cfg(test)]
mod tests;
