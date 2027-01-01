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

/// Phần ngoài sáu món đồ: thú cưng, cánh (+n), số lỗ và cấp bảo thạch, sao.
#[derive(Clone, Copy)]
struct Extras {
    name: &'static str,
    pet: u32,
    wing_plus: u8,
    holes: u8,
    gem_level: u8,
    stars: u8,
}

const WING: u32 = 734;
const EXTRAS: [Extras; 3] = [
    Extras {
        name: "chỉ đồ",
        pet: 0,
        wing_plus: 0,
        holes: 0,
        gem_level: 0,
        stars: 0,
    },
    Extras {
        name: "vừa",
        pet: 834,
        wing_plus: 8,
        holes: 3,
        gem_level: 3,
        stars: 3,
    },
    Extras {
        name: "hết cỡ",
        pet: 798,
        wing_plus: 16,
        holes: 6,
        gem_level: 6,
        stars: 10,
    },
];

/// Nhân vật có đủ đồ Sử Thi hợp hệ ở +`plus`, điểm dồn vào chỉ số tấn công của hệ; `seed` đổi chỉ số bốc của món.
fn build(cat: &Catalog, level: u16, plus: u8, element: u8, x: Extras, seed: u64) -> Player {
    let mut rng = Rng::new(seed);
    let mut p = sample(cat, level, 3, plus, element);
    let main = cat.element(element).unwrap().attack_stat as usize;
    let points = cat.character.points_per_level as u16 * (level - 1);
    let mut alloc = [0; 4];
    alloc[main] += points / 2;
    alloc[1] += points / 8;
    alloc[3] += points * 3 / 8;
    p.character.alloc = alloc;
    let mut equipment = Vec::new();
    for slot in SLOTS {
        let fit = |i: &&crate::data::ItemDef| {
            i.equip
                .as_ref()
                .is_some_and(|e| e.slot == slot && e.level <= level && !e.fixed)
        };
        let top = cat.items.iter().filter(fit);
        let top = top.max_by_key(|i| {
            let e = i.equip.as_ref().unwrap();
            let own = [e.power, e.agility, e.inner, e.vitality][main];
            (e.level, own, e.vitality)
        });
        let Some(item) = top else { continue };
        let mut gems = crate::model::Gems {
            holes: x.holes,
            stars: x.stars,
            ..Default::default()
        };
        // Chỉ số của hệ, Tấn Công, Sinh Lực, Thể Lực, Chí Mạng, Phòng Thủ.
        for (i, kind) in [main as u8 + 1, 5, 7, 4, 8, 6].into_iter().enumerate() {
            if i < x.holes as usize {
                gems.sockets[i] = crate::model::Gems::socket(kind, x.gem_level);
            }
        }
        equipment.push(Equipped {
            slot: slot.index(),
            item_id: item.id,
            durability: 100,
            plus,
            element,
            quality: 3,
            roll: crate::gear::roll_for(cat, item.id, element, &mut rng),
            gems,
            ..Default::default()
        });
    }
    if x.pet != 0 {
        for (slot, item_id, plus) in [
            (EquipSlot::Pet, x.pet, 0),
            (EquipSlot::Wing, WING, x.wing_plus),
        ] {
            equipment.push(Equipped {
                slot: slot.index(),
                item_id,
                durability: 100,
                plus,
                roll: crate::gear::roll_for(cat, item_id, 0, &mut rng),
                ..Default::default()
            });
        }
    }
    p.equipment = equipment;
    p
}

const SHIFT_PACE: f64 = 4.0;

/// Một lượt khéo thì thanh Phản được chừng bấy nhiêu.
fn pace(t: &Trial) -> f64 {
    match t.blow().trick {
        Trick::Shift => SHIFT_PACE,
        Trick::Wall => 0.8,
        _ => 3.5,
    }
}

/// Đang nhắm Đỡ, theo `plan`.
fn guards(b: &Battle, t: &Trial, plan: Plan) -> bool {
    let hurt = 1.0 - b.player.hp as f64 / b.player.max_hp as f64;
    let missing = |c: Charge| (t.counter_need - c.counter_have) as f64;
    let full = t.charge.is_some_and(|c| c.guard_have >= t.guard_need);
    // Giằng co thì theo một bên tới cùng: sắp ra đòn thì theo bên gần đầy hơn, đầy rồi thì giữ.
    if plan == Plan::Smart && t.blow().trick == Trick::Shift {
        let ahead = |c: Charge| c.guard_have * t.counter_need > c.counter_have * t.guard_need;
        return full || t.charge.is_some_and(|c| c.left < 3 && ahead(c));
    }
    // Thanh Đỡ đầy rồi thì hết việc ở đó.
    if plan == Plan::Smart && full {
        return false;
    }
    plan == Plan::Guard
        || plan == Plan::Smart
            && (hurt > 0.45
                || t.charge
                    .is_some_and(|c| c.left < 3 && missing(c) > 0.86 * pace(t)))
}

fn worth(b: &Battle, o: &match3::Outcome, plan: Plan) -> f64 {
    let extra = o.extra_turn();
    let seen = b.trial.as_deref().map_or_else(|| o.clone(), |t| t.seen(o));
    let cleared = &seen.cleared;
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
        let (guards_by, counters_by) = t.fills(&seen);
        let g = (guards_by as f64).min((t.guard_need - c.guard_have) as f64);
        let missing = (t.counter_need - c.counter_have) as f64;
        let k = (counters_by as f64).min(missing);
        // Lượt cuối: Phản dở dang không được gì, viên Đỡ nào cũng bớt đòn.
        let last = plan == Plan::Smart && c.left == 1;
        let guarding = guards(b, t, plan);
        let guard = guarding || last && k < missing;
        let counter =
            plan == Plan::Counter || plan == Plan::Smart && !guarding && (!last || k >= missing);
        // Thanh đếm mọi viên của nửa bàn thì đầy nhanh hơn, gạch thì chậm hơn: quy về viên thường.
        let scale = 3.5 / pace(t);
        if guard {
            v += 3.0
                * g
                * if t.blow().trick == Trick::Shift {
                    scale
                } else {
                    1.0
                };
        }
        let trick = t.blow().trick;
        if plan == Plan::Smart && trick == Trick::Volley && !c.fed && g > 0.0 {
            v += 5.0;
        }
        if plan == Plan::Smart && trick == Trick::Heal && !c.fed && k > 0.0 {
            v += 5.0;
        }
        if plan == Plan::Smart && trick == Trick::Wall {
            v += 2.0 * k;
        }
        if plan == Plan::Smart && trick == Trick::Steal && o.cells & t.zone() != 0 {
            v += 9.0;
        }
        if plan == Plan::Smart && trick == Trick::Decree && c.guard_have < t.guard_need {
            v -= 1.5 * n(Gem::Sword);
        }
        if counter && missing <= pace(t) * c.left as f64 {
            v += 2.6 * k * scale + if k >= missing { 12.0 } else { 0.0 };
        }
    }
    v
}

fn choose(b: &Battle, plan: Plan) -> Option<Move> {
    let score = |m: &Move| {
        let mut t: Board = b.board.clone();
        t.swap(m);
        let o = match3::settle(&mut t, None);
        worth(b, &o, plan)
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
    mob_hp: u32,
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
        // Server báo xong mỗi nước thì bỏ; còn chuyện cũ thì sứ quân không nổi giận.
        b.trial.as_deref_mut().unwrap().take_event();
        let t = b.trial.as_deref().unwrap();
        // Để dành chưởng khi đang nhắm Phản và sắp được.
        let save = plan != Plan::Ignore
            && !guards(&b, t, plan)
            && !t.open
            && t.charge.is_some_and(|c| {
                (t.counter_need - c.counter_have) as f64 <= (0.86 * pace(t)).max(1.0)
            })
            && b.player.mp < b.player.max_mp;
        let k = skills
            .iter()
            .map(|&k| b.priced(k))
            .filter(|k| k.damage > 0 && k.mp <= b.player.mp)
            .max_by_key(|k| k.damage)
            .filter(|_| !save);
        let hurt = b.player.hp * 100 < b.player.max_hp * 60;
        let heal = skills
            .iter()
            .map(|&k| b.priced(k))
            .find(|k| k.heal_percent > 0 && k.mp <= b.player.mp && hurt);
        if let Some(k) = heal.or(k) {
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
        mob_hp: b.mob.hp,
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
            "blow" => r
                .gates
                .iter_mut()
                .flat_map(|g| std::iter::once(&mut g.blow).chain(&mut g.more))
                .for_each(|b| b.percent = (b.percent + v).min(100)),
            "hp" => r.gates.iter_mut().for_each(|g| g.hp = g.hp * v / 100),
            "attack" => r
                .gates
                .iter_mut()
                .for_each(|g| g.attack = g.attack * v / 100),
            // Riêng một tầng: `value10=18`, `percent10=70`, `hp10=33000`, `attack10=1070`.
            _ => {
                let at = k.find(|c: char| c.is_ascii_digit()).unwrap();
                let g = &mut r.gates[k[at..].parse::<usize>().unwrap() - 1];
                match &k[..at] {
                    "value" => g.blow.trick_value = v,
                    "percent" => g.blow.percent = v,
                    // Mọi chiêu của tầng.
                    "blows" => std::iter::once(&mut g.blow)
                        .chain(&mut g.more)
                        .for_each(|b| b.percent = v),
                    "fury" => g.fury = v,
                    "counter" => g.counter_need = Some(v as u8),
                    "defense" => g.defense = v,
                    "hp" => g.hp = v,
                    "attack" => g.attack = v,
                    _ => panic!("không có số {k}"),
                }
            }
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
    let level = std::env::var("LV").map_or(200, |v| v.parse().unwrap());
    let mut jobs: Vec<Box<dyn Fn() -> String + Send>> = Vec::new();
    for (name, q, plus) in GEARS {
        let from = std::env::var("FROM").map_or(1, |v| v.parse().unwrap());
        for gate in from - 1..cat.trials.gates.len() {
            let cat = cat.clone();
            jobs.push(Box::new(move || {
                let p = sample(&cat, level, q, plus, 1);
                let f = crate::sim::fighter(&cat, &p);
                let skills = crate::sim::player_skills(&cat, &p);
                let mut line = format!("{name:<4} tầng {}", gate + 1);
                for hp in [1000, 550] {
                    line += &format!(" | {:>3}%", hp / 10);
                    for plan in PLANS {
                        let n = 100;
                        let mut run = Run::new(level, crate::common::Date::from_days(0), 1);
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

/// `paid`: số lần trả Kim đánh tiếp ở mỗi tầng.
fn climb(cat: &Catalog, p: &Player, seed: u64, plan: Plan, want: Option<Card>, paid: u8) -> usize {
    let f = crate::sim::fighter(cat, p);
    let skills = crate::sim::player_skills(cat, p);
    let mut rng = Rng::new(seed);
    let mut run = Run::new(p.character.level, crate::common::Date::from_days(0), 1);
    while !run.over() {
        let (b, m) = battle(cat, &run, f, Rng::new(rng.next_u64())).unwrap();
        let r = fight(cat, b, &m, &skills, plan);
        if !r.won {
            run.mob_hp = Some(r.mob_hp);
            run.fall(&cat.trials, End::Lost);
            if run.over() || run.continues >= paid {
                break;
            }
            run.resume(&cat.trials, cat.trials.gates[run.gate()].continue_kim)
                .unwrap();
            continue;
        }
        run.won(&cat.trials, (r.hp * 1e6) as u32, 1_000_000, false, &mut rng);
        if run.phase == Phase::Cards {
            let i = run
                .offer
                .iter()
                .position(|h| Some(h.card) == want)
                .or_else(|| run.offer.iter().position(|h| h.level > 1))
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
    for level in [51, 70, 100, 150, 200, 250] {
        for (name, q, plus) in GEARS {
            let cat = cat.clone();
            jobs.push(Box::new(move || {
                let p = sample(&cat, level, q, plus, 1);
                let mut line = format!("cấp {level:>3} {name:<4}");
                for plan in PLANS {
                    let n = 60;
                    let v: Vec<usize> = (0..n)
                        .map(|i| climb(&cat, &p, i * 104_729 + 3, plan, None, 0))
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
                .map(|i| climb(&cat, &p, i * 104_729 + 3, Plan::Smart, Some(card), 0))
                .sum();
            format!("ưu tiên thẻ {card:?}: {:.2} tầng", s as f64 / n as f64)
        }));
    }
    println!("số tầng qua trung bình (% phá đủ)");
    lines(jobs);
}

fn list<T: std::str::FromStr>(key: &str, default: &str) -> Vec<T> {
    let text = std::env::var(key).unwrap_or_else(|_| default.into());
    text.split(',').filter_map(|v| v.parse().ok()).collect()
}

/// Cả lượt leo của đồ từng mức cộng, từng hệ, từng mức đầu tư ([`EXTRAS`]): `PLUS=14,16 LEVELS=200 PAID=2 N=60`.
#[test]
#[ignore = "đo cân bằng, chạy tay"]
fn runs_by_plus() {
    let cat = std::sync::Arc::new(world());
    let n: u64 = list("N", "60")[0];
    let paid: u8 = list("PAID", "0")[0];
    let mut jobs: Vec<Box<dyn Fn() -> String + Send>> = Vec::new();
    for level in list::<u16>("LEVELS", "200") {
        for x in EXTRAS {
            for plus in list::<u8>("PLUS", "10,12,14,16,18,20") {
                let cat = cat.clone();
                jobs.push(Box::new(move || {
                    let mut line = format!("cấp {level} {:<6} +{plus:<2}", x.name);
                    for element in [1, 2, 4] {
                        let v: Vec<usize> = (0..n)
                            .map(|i| {
                                let p = build(&cat, level, plus, element, x, i % 12 * 7919 + 5);
                                climb(&cat, &p, i * 104_729 + 3, Plan::Smart, None, paid)
                            })
                            .collect();
                        let f = crate::sim::fighter(&cat, &build(&cat, level, plus, element, x, 5));
                        let top = cat.trials.gates.len();
                        line += &format!(
                            " | {} công {} máu {} thủ {}: {:.1} ({:.0}%)",
                            ["", "Hỏa", "Lôi", "", "Thủy"][element as usize],
                            f.attack,
                            f.max_hp,
                            f.defense,
                            v.iter().sum::<usize>() as f64 / n as f64,
                            v.iter().filter(|&&c| c == top).count() as f64 * 100.0 / n as f64,
                        );
                    }
                    line
                }));
            }
        }
    }
    println!("số tầng qua trung bình (% tới đỉnh); đánh tiếp {paid} lần mỗi tầng");
    lines(jobs);
}

/// % lượt leo qua được từng tầng, gộp ba hệ: `PLUS=14,16 LEVELS=200 PAID=2 N=60 KIND=1` (`KIND`: thứ tự trong [`EXTRAS`]).
#[test]
#[ignore = "đo cân bằng, chạy tay"]
fn floors_by_plus() {
    let cat = std::sync::Arc::new(world());
    let n: u64 = list("N", "60")[0];
    let paid: u8 = list("PAID", "0")[0];
    let mut jobs: Vec<Box<dyn Fn() -> String + Send>> = Vec::new();
    for level in list::<u16>("LEVELS", "200") {
        for kind in list::<usize>("KIND", "1") {
            for plus in list::<u8>("PLUS", "8,10,12,14,15,16,17,18,20") {
                let cat = cat.clone();
                jobs.push(Box::new(move || {
                    let x = EXTRAS[kind];
                    let one = |element: u8, i: u64| {
                        let p = build(&cat, level, plus, element, x, i % 12 * 7919 + 5);
                        climb(&cat, &p, i * 104_729 + 3, Plan::Smart, None, paid)
                    };
                    let v: Vec<Vec<usize>> = [1, 2, 4]
                        .iter()
                        .map(|&e| (0..n).map(|i| one(e, i)).collect())
                        .collect();
                    let share = |v: &[&usize], at: usize| {
                        v.iter().filter(|&&&c| c >= at).count() * 100 / v.len()
                    };
                    let all: Vec<&usize> = v.iter().flatten().collect();
                    let reach = cat.trials.gates.len();
                    let mut line = format!("cấp {level} {:<6} +{plus:<2}", x.name);
                    for at in 1..=reach {
                        line += &format!(" {:>4}", share(&all, at));
                    }
                    line + "   đỉnh Hỏa/Lôi/Thủy "
                        + &v.iter()
                            .map(|e| share(&e.iter().collect::<Vec<_>>(), reach).to_string())
                            .collect::<Vec<_>>()
                            .join("/")
                }));
            }
        }
    }
    println!("% lượt qua được tầng 1, 2, 3…; đánh tiếp {paid} lần mỗi tầng");
    lines(jobs);
}

/// Bàn của `piece` và `Gem` phải cùng thứ tự.
#[test]
fn gems_follow_the_piece_kinds() {
    assert_eq!(Gem::Sword.piece(), piece::SWORD);
    assert_eq!(Gem::Gold.piece(), piece::GOLD);
}
