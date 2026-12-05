//! Mô phỏng nhiều trận với luật trận của `battle` (API quản trị `POST /sim/battle`, docs/rules/admin.md#mô-phỏng-trận).
//! Quái dùng AI thật (`Battle::mob_turn`); bên người chơi là AI đơn giản viết riêng ở đây.

use crate::battle::{mob_skills, Battle, BattleResult, Fighter, MobAction, Side, SkillUse};
use crate::data::{Catalog, MobDef};
use crate::match3::{self, Board, Move};
use crate::model::Player;
use crate::rng::Rng;

pub const RUNS_MAX: u32 = 10_000;
/// Quá chừng này lượt (cả hai bên) thì tính là thua (trận không dứt).
pub const ACTIONS_MAX: u32 = 400;

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Policy {
    /// Nước ăn nhiều viên nhất (được thêm lượt thì cộng điểm), không dùng kỹ năng.
    Greedy,
    /// Như `Greedy`, nhưng đủ nội lực thì dùng kỹ năng tốn nội lực nhất.
    GreedySkill,
}

impl Policy {
    pub fn parse(s: &str) -> Option<Policy> {
        match s {
            "greedy" => Some(Policy::Greedy),
            "greedy_skill" | "" => Some(Policy::GreedySkill),
            _ => None,
        }
    }
}

#[derive(Debug, Clone, Default, PartialEq)]
pub struct Report {
    /// Số trận đã chạy (ít hơn số yêu cầu khi `stop` dừng sớm).
    pub runs: u32,
    pub asked: u32,
    pub wins: u32,
    pub losses: u32,
    /// Trận không dứt sau `ACTIONS_MAX` lượt (đã tính vào `losses`).
    pub timeouts: u32,
    pub avg_player_turns: f64,
    pub avg_player_damage: f64,
    pub avg_mob_damage: f64,
    pub crit_rate: f64,
    pub miss_rate: f64,
    pub mob_miss_rate: f64,
    pub avg_hp_left_percent: f64,
    pub casts_per_battle: f64,
}

/// Chỉ số trận của người chơi, đầy HP, như lúc bắt đầu trận thật (`handlers/fight`).
pub fn fighter(cat: &Catalog, p: &Player) -> Fighter {
    let st = crate::stats::of(cat, p);
    let c = &p.character;
    Fighter {
        hp: st.max_hp,
        max_hp: st.max_hp,
        mp: 0,
        max_mp: cat.character.mp_max,
        rage: 0,
        level: c.level,
        attack: st.attack,
        defense: st.defense,
        accuracy: st.accuracy.min(i32::MAX as u32) as i32,
        evasion: st.evasion.min(i32::MAX as u32) as i32,
        crit: st.crit,
        heart: st.heart,
        yin: st.yin,
        peach: st.peach,
        absorb: st.absorb,
        pierce: st.pierce,
        block: st.block,
        normal_vs_mob: st.normal_vs_mob,
        skill_vs_mob: st.skill_vs_mob,
        revive: st.revive,
        revived: false,
    }
}

pub fn player_skills(cat: &Catalog, p: &Player) -> Vec<SkillUse> {
    p.skills
        .iter()
        .filter(|k| k.level > 0)
        .filter_map(|k| {
            let d = cat.skill(k.skill_id)?;
            d.usable().then(|| SkillUse::of(d, k.level))
        })
        .collect()
}

/// Điểm của một nước: số viên ăn được (kể cả nổ), +8 nếu được thêm lượt.
fn score(b: &Board, mv: &Move) -> u32 {
    let mut t = b.clone();
    t.swap(mv);
    let o = match3::settle(&mut t, None);
    o.total() + if o.extra_turn() { 8 } else { 0 }
}

pub fn best_move(b: &Board) -> Option<Move> {
    match3::legal_moves(b)
        .into_iter()
        .max_by_key(|m| score(b, m))
}

#[derive(Default)]
struct Tally {
    player_turns: u64,
    player_damage: u64,
    mob_turns: u64,
    mob_damage: u64,
    crits: u64,
    misses: u64,
    strikes: u64,
    mob_misses: u64,
    mob_strikes: u64,
    hp_left: f64,
    casts: u64,
}

/// `stop` được hỏi trước mỗi trận; trả `true` thì dừng và báo phần đã chạy (ít nhất một trận).
#[allow(clippy::too_many_arguments)]
pub fn run(
    cat: &Catalog,
    player: Fighter,
    skills: &[SkillUse],
    mob: &MobDef,
    runs: u32,
    seed: u64,
    policy: Policy,
    stop: &dyn Fn() -> bool,
) -> Report {
    let asked = runs.clamp(1, RUNS_MAX);
    let rules = &cat.battle;
    let ai = cat.mob_ai(mob);
    let mob_k = mob_skills(cat, mob);
    let mut skills: Vec<SkillUse> = skills.to_vec();
    skills.sort_by_key(|k| std::cmp::Reverse(k.mp));
    let mut r = Report {
        asked,
        ..Default::default()
    };
    let mut t = Tally::default();
    for i in 0..asked {
        if i > 0 && stop() {
            break;
        }
        r.runs += 1;
        let rng = Rng::new(seed ^ (i as u64).wrapping_mul(0x9E37_79B9_7F4A_7C15));
        let mut b = Battle::new(0, mob, player, rng);
        let mut actions = 0;
        while b.result.is_none() && actions < ACTIONS_MAX {
            actions += 1;
            match b.turn {
                Side::Player => {
                    t.player_turns += 1;
                    let k = (policy == Policy::GreedySkill)
                        .then(|| skills.iter().find(|k| k.mp > 0 && k.mp <= b.player.mp))
                        .flatten()
                        .copied();
                    if let Some(k) = k {
                        if let Ok(c) = b.cast(Side::Player, &k, rules) {
                            t.casts += 1;
                            t.player_damage += c.damage as u64;
                            continue;
                        }
                    }
                    let Some(mv) = best_move(&b.board) else {
                        b.skip();
                        continue;
                    };
                    if let Ok(turn) = b.play(Side::Player, mv, rules) {
                        t.player_damage += turn.damage as u64;
                        if turn.damage > 0 || turn.missed || turn.blocked {
                            t.strikes += 1;
                            t.crits += turn.crit as u64;
                            t.misses += turn.missed as u64;
                        }
                    } else {
                        b.skip();
                    }
                }
                Side::Mob => {
                    t.mob_turns += 1;
                    match b.mob_turn(ai, &mob_k, rules) {
                        Some(MobAction::Move(turn)) => {
                            t.mob_damage += turn.damage as u64;
                            if turn.damage > 0 || turn.missed || turn.blocked {
                                t.mob_strikes += 1;
                                t.mob_misses += turn.missed as u64;
                            }
                        }
                        Some(MobAction::Cast(_, c)) => t.mob_damage += c.damage as u64,
                        None => {
                            b.skip();
                        }
                    }
                }
            }
        }
        match b.result {
            Some(BattleResult::Won) => r.wins += 1,
            Some(_) => r.losses += 1,
            None => {
                r.losses += 1;
                r.timeouts += 1;
            }
        }
        t.hp_left += b.player.hp as f64 / b.player.max_hp.max(1) as f64;
    }
    let per = |a: u64, b: u64| if b == 0 { 0.0 } else { a as f64 / b as f64 };
    let runs = r.runs;
    let n = runs as u64;
    r.avg_player_turns = per(t.player_turns, n);
    r.avg_player_damage = per(t.player_damage, t.player_turns);
    r.avg_mob_damage = per(t.mob_damage, t.mob_turns);
    r.crit_rate = per(t.crits, t.strikes);
    r.miss_rate = per(t.misses, t.strikes);
    r.mob_miss_rate = per(t.mob_misses, t.mob_strikes);
    r.avg_hp_left_percent = 100.0 * t.hp_left / runs as f64;
    r.casts_per_battle = per(t.casts, n);
    r
}

#[cfg(test)]
mod tests;
