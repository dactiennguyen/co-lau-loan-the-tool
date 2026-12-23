//! Kết quả trận ghi vào nhân vật; hao độ bền sau trận. Luật: docs/rules/battle.md#phần-thưởng

use super::{Battle, BattleNotice, BattleResult};
use crate::action::{CommonNotice, Outcome};
use crate::characters;
use crate::data::{Catalog, MobDef};
use crate::events::{self, GameEvent};
use crate::gold_bar;
use crate::inventory;
use crate::items;
use crate::model::Player;
use crate::stats;

/// Đồ rơi không ở đây: rơi xuống đất (`ground`).
#[derive(Debug, Default, PartialEq, Eq)]
pub struct Rewards {
    pub exp: u64,
    /// Xu gốc của quái (`MobDef::xu`); thỏi vàng không còn ra Xu.
    pub xu: u64,
    pub lost_exp: u64,
    /// Điểm thanh vàng từ thỏi vàng đã ăn (docs/rules/gold-bar.md).
    pub gold_bar: u64,
}

pub fn apply_result(
    cat: &Catalog,
    p: &mut Player,
    b: &Battle,
    mob: &MobDef,
    out: &mut Outcome,
) -> Rewards {
    apply_result_at(cat, p, b, mob, crate::common::time::now_ms(), out)
}

/// `now` là ms Unix.
pub fn apply_result_at(
    cat: &Catalog,
    p: &mut Player,
    b: &Battle,
    mob: &MobDef,
    now: u64,
    out: &mut Outcome,
) -> Rewards {
    apply_result_with(cat, p, b, mob, now, 100, out)
}

/// Như `apply_result_at`, EXP thắng trận nhân thêm `exp_percent`% (sự kiện của cả server, docs/rules/admin.md#sự-kiện),
/// sau mọi luật khác (kể cả x2 của Tăng Kinh Nghiệm).
pub fn apply_result_with(
    cat: &Catalog,
    p: &mut Player,
    b: &Battle,
    mob: &MobDef,
    now: u64,
    exp_percent: u32,
    out: &mut Outcome,
) -> Rewards {
    apply_result_scaled(cat, p, b, mob, now, exp_percent, PERMILLE, out)
}

/// ‰ EXP mặc định (không đổi).
pub const PERMILLE: u32 = 1_000;

/// Như `apply_result_with`, EXP thắng trận nhân thêm `exp_permille`‰ sau `exp_percent` (trận ở ải Tiễu phỉ:
/// `[clan_raid] exp_permille`, docs/rules/clan.md#tiễu-phỉ).
#[allow(clippy::too_many_arguments)]
pub fn apply_result_scaled(
    cat: &Catalog,
    p: &mut Player,
    b: &Battle,
    mob: &MobDef,
    now: u64,
    exp_percent: u32,
    exp_permille: u32,
    out: &mut Outcome,
) -> Rewards {
    let result = b.result.unwrap_or(BattleResult::Fled);
    let rules = &cat.battle;
    let st = stats::of(cat, p);
    let c = &mut p.character;
    c.hp = match result {
        BattleResult::Lost => (st.max_hp as u64 * rules.lose_hp_percent as u64 / 100).max(1) as u32,
        _ => b.player.hp.clamp(1, st.max_hp),
    };
    out.character_changed = true;
    let mut r = Rewards::default();
    // Boss thế giới: quà chia theo sát thương khi boss chết (`boss`), không thưởng theo trận.
    let world = cat.world_boss(b.spawn_id).is_some();
    let surrendered = result == BattleResult::Fled && b.surrendered;
    if (result == BattleResult::Lost || surrendered) && !mob.boss && !world {
        let lose = (rules.lose_exp_mul * (c.level as f64).powf(rules.lose_exp_pow)).round() as u64;
        r.lost_exp = lose.min(c.exp);
        c.exp -= r.lost_exp;
        let exp = r.lost_exp;
        out.notices.push(if surrendered {
            BattleNotice::SurrenderLostExp { exp }
        } else {
            BattleNotice::LostExp { exp }
        });
    }
    if result != BattleResult::Won {
        let lost = GameEvent::BattleLost {
            mob_id: mob.id,
            dealt: b.dealt,
        };
        events::apply(cat, p, &lost, out);
        return r;
    }
    // Boss bản đồ người khác hạ: thắng, tính nhiệm vụ, không EXP, Xu (docs/rules/boss.md#boss-bản-đồ).
    // `rewarded: false`: không tính Diệt quái của nhiệm vụ ngày, điểm năng động; Diệt Boss, nhiệm vụ vẫn tính.
    if world || b.no_reward {
        let won = GameEvent::BattleWon {
            mob,
            dealt: b.dealt,
            rewarded: false,
            now,
        };
        events::apply(cat, p, &won, out);
        return r;
    }
    let d = c.level as i32 - mob.level as i32;
    if d <= rules.reward_max_gap as i32 {
        let factor = if d > 0 {
            (1.0 - rules.exp_gap_penalty * d as f64).max(0.0)
        } else {
            1.0 + rules.exp_gap_bonus * (-d).min(rules.exp_bonus_levels as i32) as f64
        };
        r.exp = (cat.mob_exp(mob) as f64 * factor).round() as u64 + b.exp;
        // Quái Luyện Ngục (theo bản đồ của spawn, trận với NPC không tính): x2 so với quái ngoài (docs/rules/luyen-nguc.md).
        let floor_pct = cat
            .spawn(b.spawn_id)
            .map_or(100, |s| crate::luyen_nguc::exp_percent(cat, s.map));
        if floor_pct != 100 {
            r.exp = r.exp.saturating_mul(floor_pct as u64) / 100;
        }
        // % kinh nghiệm của thú cưng, sau Luyện Ngục, trước x2 của Tăng Kinh Nghiệm và sự kiện.
        if st.exp_pct > 0 {
            r.exp = r.exp.saturating_mul(100 + st.exp_pct as u64) / 100;
        }
        if inventory::exp_x2_left(c, now) > 0 {
            r.exp = r.exp.saturating_mul(inventory::EXP_X2);
        }
        if exp_percent != 100 {
            r.exp = (r.exp as u128 * exp_percent as u128 / 100).min(u64::MAX as u128) as u64;
        }
        if exp_permille != PERMILLE {
            r.exp = (r.exp as u128 * exp_permille as u128 / PERMILLE as u128).min(u64::MAX as u128)
                as u64;
        }
        // Ẩn Binh Phù: bỏ hết EXP của trận (cả sao EXP), Xu, đồ rơi, nhiệm vụ vẫn như thường (docs/rules/items.md#khoá-exp).
        if inventory::exp_lock_left(c, now) > 0 {
            r.exp = 0;
        }
        r.xu = mob.xu;
        r.gold_bar = gold_bar::points(&cat.gold_bar, b.gold);
        // Xu và điểm thanh vàng của quái Luyện Ngục (theo bản đồ của spawn như EXP), docs/rules/luyen-nguc.md#xu.
        let xu_pct = cat
            .spawn(b.spawn_id)
            .map_or(100, |s| crate::luyen_nguc::xu_percent(cat, s.map));
        if xu_pct != 100 {
            r.xu = r.xu.saturating_mul(xu_pct as u64) / 100;
            // Làm tròn gần nhất (không xuống): điểm thanh vàng nhỏ (2 điểm mỗi thỏi), tròn xuống thì 1 thỏi ở 40% thành 0.
            r.gold_bar = r.gold_bar.saturating_mul(xu_pct as u64).saturating_add(50) / 100;
        }
    } else {
        out.notices.push(BattleNotice::NoReward {
            mob: mob.name.clone(),
            gap: rules.reward_max_gap,
        });
    }
    c.xu = c.xu.saturating_add(r.xu);
    gold_bar::gain(c, r.gold_bar);
    out.gold_bar += r.gold_bar;
    if characters::gain_exp(c, r.exp, cat) > 0 {
        out.notices.push(CommonNotice::LevelUp {
            level: p.character.level,
        });
    }
    // Điểm năng động: trận còn cho thưởng là "quái không quá thấp so với con" (docs/rules/activity.md).
    let won = GameEvent::BattleWon {
        mob,
        dealt: b.dealt,
        rewarded: d <= rules.reward_max_gap as i32,
        now,
    };
    events::apply(cat, p, &won, out);
    r
}

/// Món vừa hỏng thôi cộng chỉ số nên HP được giới hạn lại.
pub fn wear_after(cat: &Catalog, p: &mut Player, extra: &[u32; 6], out: &mut Outcome) {
    if p.equipment.is_empty() {
        return;
    }
    let notices = items::wear(cat, p, extra);
    stats::clamp(cat, p);
    out.notices.extend(notices);
    out.durability_changed = true;
    out.character_changed = true;
}

#[cfg(test)]
mod tests;
