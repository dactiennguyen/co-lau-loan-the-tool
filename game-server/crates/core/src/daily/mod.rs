//! Nhiệm vụ hằng ngày: nhận, hủy, trả ở NPC; tiến độ do server tự đếm. Luật: docs/rules/daily.md
//! Hàm chỉ đổi `Player` và `Outcome::daily`; server chạy trong `Store::update_player`: tiến độ, EXP, Xu khóa cùng một transaction.

use crate::characters;
use crate::quests::Outcome;
use crate::rules::Date;
mod config;

pub use config::*;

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
    Done { name: String, rewards: Vec<String> },
    Progress { progress: u32, target: u32 },
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Menu {
    pub npc: u32,
    pub taken: u8,
    pub per_day: u8,
    /// `(việc, chữ)` theo thứ tự hiện.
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

pub fn taken_today(p: &Player, today: Date) -> u8 {
    if p.daily.day == Some(today) {
        p.daily.taken
    } else {
        0
    }
}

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
    if !npc.reaches(c.x, c.y, TALK_RANGE) {
        return Err(format!("Hãy lại gần {} để nói chuyện", npc.name));
    }
    Ok(())
}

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
                    out.notices.push(format!("Lên cấp {}!", p.character.level));
                }
            }
            if xu > 0 {
                lines.push(format!("{xu} xu khóa"));
                crate::wallet::gain(&mut p.character, crate::wallet::Currency::XuKhoa, xu);
            }
            p.daily.quest = None;
            // Điểm năng động: mỗi lần nhận thưởng (docs/rules/activity.md).
            crate::activity::quest_rewarded(&cat.activity, &mut p.welfare.activity, today);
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
