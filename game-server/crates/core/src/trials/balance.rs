//! Đo cân bằng bằng trận thật (`Battle`): `cargo test -p game-core --release trials::balance -- --ignored --nocapture`.
//! Nhân vật mẫu mặc đồ cao nhất theo cấp; người chơi là bộ chấm điểm đơn giản, không phải `AutoAi` của client.

use super::*;
use crate::battle::{BattleResult, Side, SkillUse};
use crate::data::EquipSlot;
use crate::match3::{self, piece, Board, Move};
use crate::model::{Character, Equipped, Player, SkillLevel};

#[derive(Debug, Clone, Copy, PartialEq)]
enum Plan {
    Ignore,
    Guard,
    Counter,
    /// Máu dưới 60% thì Đỡ, còn lại Phản khi sắp đủ.
    Smart,
}

const SLOTS: [EquipSlot; 6] = [
    EquipSlot::Weapon,
    EquipSlot::Armor,
    EquipSlot::Hat,
    EquipSlot::Shoes,
    EquipSlot::Ring,
    EquipSlot::Necklace,
];

fn sample(cat: &Catalog, level: u16, quality: u8, plus: u8, element: u8) -> Player {
    let mut rng = Rng::new(level as u64 * 31 + quality as u64);
    let points = cat.character.points_per_level as u16 * (level - 1);
    let equipment = SLOTS
        .iter()
        .filter_map(|&s| {
            let item = cat
                .items
                .iter()
                .filter(|i| {
                    i.equip
                        .as_ref()
                        .is_some_and(|e| e.slot == s && e.level <= level && !e.fixed)
                })
                .max_by_key(|i| i.equip.as_ref().map_or(0, |e| e.level))?;
            Some(Equipped {
                slot: s.index(),
                item_id: item.id,
                durability: 100,
                plus,
                element,
                quality,
                roll: crate::gear::roll_for(cat, item.id, element, &mut rng),
                ..Default::default()
            })
        })
        .collect();
    let skills = cat
        .skills
        .iter()
        .filter(|k| k.element == element && k.usable())
        .map(|k| SkillLevel {
            skill_id: k.id,
            level: k.level.values().iter().filter(|&&l| l <= level).count() as u8,
        })
        .filter(|k| k.level > 0)
        .collect();
    Player {
        character: Character {
            level,
            element,
            hp: 1,
            alloc: [points / 2, points / 8, 0, points * 3 / 8],
            ..Default::default()
        },
        equipment,
        skills,
        ..Default::default()
    }
}

/// Đang nhắm Đỡ, theo `plan`.
fn guards(b: &Battle, t: &Trial, plan: Plan) -> bool {
    let hurt = 1.0 - b.player.hp as f64 / b.player.max_hp as f64;
    let missing = |c: Charge| (t.counter_need - c.counter_have) as f64 / PIECE as f64;
    plan == Plan::Guard
        || plan == Plan::Smart
            && (hurt > 0.45 || t.charge.is_some_and(|c| c.left < 3 && missing(c) > 3.0))
}

fn worth(b: &Battle, cleared: &[u32; 7], extra: bool, plan: Plan) -> f64 {
    let (me, foe) = (&b.player, &b.mob);
    let hurt = 1.0 - me.hp as f64 / me.max_hp as f64;
    let n = |g: Gem| cleared[g.index()] as f64;
    let sword = if foe.hp * 10 < foe.max_hp { 4.0 } else { 3.0 };
    let mut v = sword * n(Gem::Sword)
        + (1.0 + 3.0 * hurt) * n(Gem::Heart)
        + 1.6 * n(Gem::YinYang)
        + 1.4 * n(Gem::Peach)
        + 0.1 * (n(Gem::Drop) + n(Gem::Star) + n(Gem::Gold))
        + if extra { 9.0 } else { 0.0 };
    let Some(t) = b.trial.as_deref() else {
        return v;
    };
    if let Some(c) = t.charge {
        let g = n(c.guard).min((t.guard_need - c.guard_have) as f64);
        let missing = (t.counter_need - c.counter_have) as f64 / PIECE as f64;
        let k = n(c.counter).min(missing);
        let guard = guards(b, t, plan);
        let counter = plan == Plan::Counter || plan == Plan::Smart && !guard;
        if guard {
            v += 3.0 * g;
        }
        if counter && missing <= 3.5 * c.left as f64 {
            v += 2.6 * k + if k >= missing { 12.0 } else { 0.0 };
        }
    }
    v
}

fn choose(b: &Battle, plan: Plan) -> Option<Move> {
    let score = |m: &Move| {
        let mut t: Board = b.board.clone();
        t.swap(m);
        let o = match3::settle(&mut t, None);
        worth(b, &o.cleared, o.extra_turn(), plan)
    };
    match3::legal_moves(&b.board)
        .into_iter()
        .map(|m| (score(&m), m))
        .max_by(|a, b| a.0.total_cmp(&b.0))
        .map(|x| x.1)
}

struct Fight {
    won: bool,
    hp: f64,
    turns: u32,
    count: Count,
}

fn fight(cat: &Catalog, mut b: Battle, mob: &MobDef, skills: &[SkillUse], plan: Plan) -> Fight {
    let ai = cat.mob_ai(mob);
    let mut turns = 0;
    while b.result.is_none() && turns < 300 {
        if b.turn == Side::Mob {
            if b.mob_turn(ai, &[], &cat.battle).is_none() {
                b.skip();
            }
            continue;
        }
        turns += 1;
        let t = b.trial.as_deref().unwrap();
        // Để dành chưởng khi đang nhắm Phản và sắp được.
        let save = plan != Plan::Ignore
            && !guards(&b, t, plan)
            && !t.open
            && t.charge
                .is_some_and(|c| t.counter_need - c.counter_have <= 3 * PIECE)
            && b.player.mp < b.player.max_mp;
        let k = skills
            .iter()
            .filter(|k| k.damage > 0 && k.mp <= b.player.mp)
            .max_by_key(|k| k.damage)
            .copied()
            .filter(|_| !save);
        if let Some(k) = k {
            b.cast(Side::Player, &k, &cat.battle).unwrap();
        } else if let Some(m) = choose(&b, plan) {
            b.play(Side::Player, m, &cat.battle).unwrap();
        } else {
            b.skip();
        }
    }
    Fight {
        won: b.result == Some(BattleResult::Won),
        hp: b.player.hp as f64 / b.player.max_hp as f64,
        turns,
        count: b.trial.unwrap().count,
    }
}

const GEARS: [(&str, u8, u8); 3] = [("yếu", 0, 0), ("vừa", 1, 7), ("mạnh", 3, 14)];

/// `TR="open=150,blow=10,guard=8,counter=7,rest=2,hp=80,attack=110"`: thử số khác mà không sửa file (`blow` cộng vào
/// từng ải; `hp`, `attack` là % của số trong file).
fn world() -> Catalog {
    let mut cat = Catalog::builtin();
    let r = &mut cat.trials;
    r.enabled = true;
    let text = std::env::var("TR").unwrap_or_default();
    for (k, v) in text.split(',').filter_map(|x| x.split_once('=')) {
        let v: u32 = v.parse().unwrap();
        match k {
            "open" => r.open_percent = v,
            "guard" => r.guard_need = v as u8,
            "counter" => r.counter_need = v as u8,
            "rest" => r.rest_turns = v as u8,
            "charge" => r.charge_turns = v as u8,
            "blow" => r.gates.iter_mut().for_each(|g| g.blow.percent += v),
            "hp" => r.gates.iter_mut().for_each(|g| g.hp = g.hp * v / 100),
            "attack" => r
                .gates
                .iter_mut()
                .for_each(|g| g.attack = g.attack * v / 100),
            _ => panic!("không có số {k}"),
        }
    }
    cat
}

const PLANS: [Plan; 4] = [Plan::Ignore, Plan::Guard, Plan::Counter, Plan::Smart];

/// Chạy mọi việc trên các luồng, trả theo đúng thứ tự.
fn lines(jobs: Vec<Box<dyn Fn() -> String + Send>>) {
    let next = std::sync::atomic::AtomicUsize::new(0);
    let out = std::sync::Mutex::new(vec![String::new(); jobs.len()]);
    let jobs: Vec<_> = jobs.into_iter().map(std::sync::Mutex::new).collect();
    std::thread::scope(|s| {
        for _ in 0..6 {
            s.spawn(|| loop {
                let i = next.fetch_add(1, std::sync::atomic::Ordering::Relaxed);
                let Some(job) = jobs.get(i) else { break };
                let text = job.lock().unwrap()();
                out.lock().unwrap()[i] = text;
            });
        }
    });
    for l in out.into_inner().unwrap() {
        println!("{l}");
    }
}

#[test]
#[ignore = "đo cân bằng, chạy tay"]
fn plans_by_gate() {
    let cat = std::sync::Arc::new(world());
    let level = 100;
    let mut jobs: Vec<Box<dyn Fn() -> String + Send>> = Vec::new();
    for (name, q, plus) in GEARS {
        for gate in 0..cat.trials.gates.len() {
            let cat = cat.clone();
            jobs.push(Box::new(move || {
                let p = sample(&cat, level, q, plus, 1);
                let f = crate::sim::fighter(&cat, &p);
                let skills = crate::sim::player_skills(&cat, &p);
                let mut line = format!("{name:<4} ải {}", gate + 1);
                for hp in [1000, 550] {
                    line += &format!(" | {:>3}%", hp / 10);
                    for plan in PLANS {
                        let n = 100;
                        let mut run = Run::new(level);
                        run.cleared = gate;
                        run.hp = hp;
                        let r: Vec<Fight> = (0..n)
                            .map(|i| {
                                let (b, m) = battle(&cat, &run, f, Rng::new(i * 7919 + 5)).unwrap();
                                fight(&cat, b, &m, &skills, plan)
                            })
                            .collect();
                        let avg =
                            |g: &dyn Fn(&Fight) -> f64| r.iter().map(g).sum::<f64>() / n as f64;
                        line += &format!(
                            " {plan:?} {:.0}/{:.0} l{:.0} p{:.1} đ{:.1}",
                            avg(&|x| x.won as u8 as f64 * 100.0),
                            avg(&|x| x.hp * 100.0),
                            avg(&|x| x.turns as f64),
                            avg(&|x| x.count.countered as f64),
                            avg(&|x| x.count.guarded as f64),
                        );
                    }
                }
                line
            }));
        }
    }
    println!("thắng %/máu còn %, l lượt, p số lần Phản, đ số lần Đỡ đủ");
    lines(jobs);
}

fn climb(cat: &Catalog, p: &Player, seed: u64, plan: Plan, want: Option<Card>) -> usize {
    let f = crate::sim::fighter(cat, p);
    let skills = crate::sim::player_skills(cat, p);
    let mut rng = Rng::new(seed);
    let mut run = Run::new(p.character.level);
    while !run.over() {
        let (b, m) = battle(cat, &run, f, Rng::new(rng.next_u64())).unwrap();
        let r = fight(cat, b, &m, &skills, plan);
        if !r.won {
            run.lost();
            break;
        }
        run.won(&cat.trials, (r.hp * 1e6) as u32, 1_000_000, false, &mut rng);
        if run.phase == Phase::Cards {
            let i = run
                .offer
                .iter()
                .position(|h| Some(h.card) == want)
                .or_else(|| run.offer.iter().position(|h| h.level == 2))
                .unwrap_or(0);
            if run.pick(&cat.trials, Some(i), None).is_err() {
                run.pick(&cat.trials, None, None).unwrap();
            }
        }
        if run.phase == Phase::Camp {
            run.camp(&cat.trials, false).unwrap();
        }
    }
    run.cleared
}

#[test]
#[ignore = "đo cân bằng, chạy tay"]
fn whole_runs() {
    let cat = std::sync::Arc::new(world());
    let mut jobs: Vec<Box<dyn Fn() -> String + Send>> = Vec::new();
    for level in [30, 60, 100, 150] {
        for (name, q, plus) in GEARS {
            let cat = cat.clone();
            jobs.push(Box::new(move || {
                let p = sample(&cat, level, q, plus, 1);
                let mut line = format!("cấp {level:>3} {name:<4}");
                for plan in PLANS {
                    let n = 60;
                    let v: Vec<usize> = (0..n)
                        .map(|i| climb(&cat, &p, i * 104_729 + 3, plan, None))
                        .collect();
                    line += &format!(
                        "  {plan:?} {:.1} ({:>3.0}%)",
                        v.iter().sum::<usize>() as f64 / n as f64,
                        v.iter().filter(|&&x| x == cat.trials.gates.len()).count() as f64 * 100.0
                            / n as f64
                    );
                }
                line
            }));
        }
    }
    for card in Card::all() {
        let cat = cat.clone();
        jobs.push(Box::new(move || {
            let p = sample(&cat, 100, 1, 7, 1);
            let n = 150;
            let s: usize = (0..n)
                .map(|i| climb(&cat, &p, i * 104_729 + 3, Plan::Smart, Some(card)))
                .sum();
            format!("ưu tiên thẻ {card:?}: {:.2} ải", s as f64 / n as f64)
        }));
    }
    println!("số ải qua trung bình (% phá đủ)");
    lines(jobs);
}

/// Bàn của `piece` và `Gem` phải cùng thứ tự.
#[test]
fn gems_follow_the_piece_kinds() {
    assert_eq!(Gem::Sword.piece(), piece::SWORD);
    assert_eq!(Gem::Gold.piece(), piece::GOLD);
}
