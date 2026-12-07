// The battle algorithm v3 of the Rust core against the TypeScript side (07-auto-battle.md#thuật-toán-v2,
// #chọn-hành-động): `battleV3` of vectors.json, written by `npm run export:rust` (battleV3 of src/export-rust.ts), holds
// what skillEffect, mobMoveOdds, answerValue, bestMove (win, farm), castSkill, destroyPatterns and bestAction compute;
// the runner and bot tests below play the cases of test/battle-actions.test.ts and test/battle.test.ts. What depends on
// Math.exp is written rounded (HP to 1e-6, the mob's odds to 1e-9) so that the file is the same when CI exports it on
// x86, where V8's exp can be a last bit away from arm64; on the machine of the port it matched to the bit.
use cllt_core::atlas::Atlas;
use cllt_core::battle::{
    self, answer_value, battle_item_result, battle_result, best_move, cast_skill, mob_block,
    mob_move_odds, Board, Fighter, MobBlock, MobModel, Strategy, N, UNKNOWN,
};
use cllt_core::battle_actions::{
    best_action, destroy_patterns, learnt_skills, plan_skill, preferred_now, saves_for,
    skill_effect, skill_worth, sword_prior, Action, ActionOptions, Buffs, Potion, SkillEffect,
    Stat, SAVE_FROM,
};
use cllt_core::bot::{
    Algorithm, Bot, BotOptions, FightSettings, Out, HP_POTION_SHARE, MP_POTION_SHARE,
};
use cllt_core::protocol::{Reader, Writer};
use cllt_core::requests::{build, Ctx};
use cllt_core::runner::{Act, Skill};
use cllt_core::runner_v3::{BattleRunner, Memory, RunnerOptions};
use cllt_core::skills::SkillDef;
use serde_json::Value;
use std::collections::BTreeMap;
use std::sync::Arc;
use std::time::{Duration, Instant};

mod common;
use common::{board, hex, tohex};

fn all() -> Value {
    serde_json::from_str(include_str!("vectors.json")).unwrap()
}
fn v3() -> Value {
    all()["battleV3"].take()
}
fn trees() -> Value {
    serde_json::from_str::<Value>(include_str!("../../../data/skills.json")).unwrap()["trees"]
        .take()
}
/// `got` is the number the TS side wrote rounded to `grid`.
fn near(got: f64, want: &Value, grid: f64) -> bool {
    (got - want.as_f64().unwrap()).abs() <= grid
}
const HP: f64 = 1e-6;
const ODDS: f64 = 1e-9;
fn side(v: &Value) -> Fighter {
    let f = |k: &str| v[k].as_f64().unwrap_or(f64::INFINITY); // null: HP not known yet (Infinity on the TS side)
    Fighter {
        hp: f("hp"),
        max_hp: f("maxHp"),
        s1: f("s1"),
        s2: f("s2"),
        sword: f("sword"),
        heart: f("heart"),
        yinyang: f("yinyang"),
        peach: f("peach"),
        skill_cost: f("skillCost"),
        skill_damage: f("skillDamage"),
        // Not in the TS vectors (Fighter.skillMult and hitMult default to 1 there).
        skill_mult: v["skillMult"].as_f64().unwrap_or(1.0),
        hit_mult: v["hitMult"].as_f64().unwrap_or(1.0),
    }
}
fn strategy(v: &Value) -> Strategy {
    Strategy {
        extra_turn: v["extraTurn"].as_f64().unwrap(),
        reply: v["reply"].as_f64().unwrap(),
        bonus: v["bonus"]
            .as_object()
            .unwrap()
            .iter()
            .map(|(k, x)| (k.parse().unwrap(), x.as_f64().unwrap()))
            .collect(),
        mob_model: match v["mobModel"].as_str() {
            Some("odds") => MobModel::Odds,
            _ => MobModel::Best,
        },
        lookahead: v["lookahead"].as_f64().unwrap_or(0.0),
        timed: v["timed"].as_bool().unwrap_or(false),
    }
}
/// A skill of data/skills.json at a level, as skillEffect reads it.
fn effect(id: i32, level: i32) -> SkillEffect {
    let trees = trees();
    let k = trees
        .as_object()
        .unwrap()
        .values()
        .flat_map(|t| t.as_array().unwrap())
        .find(|k| k["id"] == id)
        .unwrap();
    let l = &k["levels"][level as usize - 1];
    skill_effect(
        id,
        level,
        l["description"].as_str().unwrap(),
        l["mana"].as_i64().unwrap() as i32,
        k["name"].as_str(),
    )
}
fn pairs(v: &Value) -> Vec<(i32, i32)> {
    v.as_array()
        .unwrap()
        .iter()
        .map(|p| (p[0].as_i64().unwrap() as i32, p[1].as_i64().unwrap() as i32))
        .collect()
}
/// JSON equality with numbers compared as numbers (1 and 1.0 alike).
fn same(a: &Value, b: &Value) -> bool {
    match (a, b) {
        (Value::Number(x), Value::Number(y)) => x.as_f64() == y.as_f64(),
        (Value::Array(x), Value::Array(y)) => {
            x.len() == y.len() && x.iter().zip(y).all(|(x, y)| same(x, y))
        }
        (Value::Object(x), Value::Object(y)) => {
            x.len() == y.len() && x.iter().all(|(k, v)| y.get(k).is_some_and(|w| same(v, w)))
        }
        _ => a == b,
    }
}

#[test]
fn skill_effect_reads_the_540_descriptions_as_the_ts_side_does() {
    let (v, trees) = (v3(), trees());
    let expected = v["effects"].as_array().unwrap();
    let mut n = 0;
    for k in trees
        .as_object()
        .unwrap()
        .values()
        .flat_map(|t| t.as_array().unwrap())
    {
        for l in k["levels"].as_array().unwrap() {
            let e = skill_effect(
                k["id"].as_i64().unwrap() as i32,
                l["level"].as_i64().unwrap() as i32,
                l["description"].as_str().unwrap(),
                l["mana"].as_i64().unwrap() as i32,
                k["name"].as_str(),
            );
            let got = serde_json::to_value(&e).unwrap();
            assert!(same(&got, &expected[n]), "{got} != {}", expected[n]);
            assert_ne!(e.kind, cllt_core::battle_actions::EffectKind::Unknown);
            n += 1;
        }
    }
    assert_eq!((n, expected.len()), (540, 540));
    let b = effect(1002, 1);
    assert_eq!(
        (b.buff.map(|f| (f.stat, f.amount, f.turns)), b.keep_turn),
        (Some((Stat::Attack, 7, 5)), Some(1.0))
    );
}

#[test]
fn mob_move_odds_and_answer_value_match_the_ts_side() {
    let v = v3();
    for c in v["odds"].as_array().unwrap() {
        let got = mob_move_odds(&board(&c["board"]));
        let want = c["moves"].as_array().unwrap();
        assert_eq!(got.len(), want.len());
        for (g, w) in got.iter().zip(want) {
            assert_eq!(serde_json::to_value(g.mv).unwrap(), w["move"]);
            assert!(
                near(g.p, &w["p"], ODDS),
                "p of {:?}: {} != {}",
                g.mv,
                g.p,
                w["p"]
            );
            assert_eq!(
                serde_json::to_value(&g.outcome.cleared).unwrap(),
                w["cleared"]
            );
            assert_eq!(g.outcome.extra_turn, w["extraTurn"].as_bool().unwrap());
        }
    }
    for (i, c) in v["answers"].as_array().unwrap().iter().enumerate() {
        let (b, me, mob) = (board(&c["board"]), side(&c["me"]), side(&c["mob"]));
        let best = answer_value(&b, &mob, &me, &Strategy::kill());
        let odds = answer_value(&b, &mob, &me, &Strategy::win());
        assert!(near(best, &c["best"], HP), "position {i}: best {best}");
        assert!(near(odds, &c["odds"], HP), "position {i}: odds {odds}");
    }
}

#[test]
fn best_move_with_win_and_farm_picks_what_the_ts_search_picks() {
    for (i, c) in v3()["moves"].as_array().unwrap().iter().enumerate() {
        let s = strategy(&c["strategy"]);
        let pick = best_move(&board(&c["board"]), &side(&c["me"]), &side(&c["mob"]), &s);
        match pick {
            None => assert!(c["move"].is_null(), "position {i}: no move"),
            Some(p) => {
                assert_eq!(
                    serde_json::to_value(p.mv).unwrap(),
                    c["move"],
                    "position {i}"
                );
                assert!(near(p.score, &c["score"], HP), "position {i}: {}", p.score);
            }
        }
    }
}

#[test]
fn cast_skill_decides_as_the_ts_side() {
    for c in v3()["casts"].as_array().unwrap() {
        let (b, me, mob) = (board(&c["board"]), side(&c["me"]), side(&c["mob"]));
        let s = strategy(&c["strategy"]);
        for x in c["cases"].as_array().unwrap() {
            let swap = x[0].as_f64();
            assert_eq!(
                cast_skill(&b, &me, &mob, &s, swap),
                x[1].as_bool().unwrap(),
                "swap {swap:?}, me {me:?}, mob {mob:?}"
            );
        }
    }
}

#[test]
fn destroy_patterns_learnt_skills_and_priors_match() {
    let v = v3();
    for c in v["patterns"].as_array().unwrap() {
        let e = effect(
            c["id"].as_i64().unwrap() as i32,
            c["level"].as_i64().unwrap() as i32,
        );
        let mut x = c["seed"].as_u64().unwrap();
        let mut lcg = || {
            x = (x * 16807) % 2147483647;
            x as f64 / 2147483647.0
        };
        let got = destroy_patterns(&e, &mut lcg, 3);
        assert_eq!(
            serde_json::to_value(&got).unwrap(),
            c["patterns"],
            "{} {}",
            e.id,
            e.level
        );
    }
    for c in v["learnt"].as_array().unwrap() {
        let tree: Vec<SkillDef> =
            serde_json::from_value(trees()[c["element"].as_str().unwrap()].take()).unwrap();
        let levels: BTreeMap<i32, i32> = pairs(&c["levels"]).into_iter().collect();
        let got: Vec<Value> = learnt_skills(&tree, &levels)
            .iter()
            .map(|e| serde_json::json!([e.id, e.level, e.kind, e.cost]))
            .collect();
        assert_eq!(Value::Array(got), c["skills"]);
    }
    for p in v["priors"].as_array().unwrap() {
        let (a, l) = (p[0].as_i64().unwrap() as i32, p[1].as_i64().unwrap() as i32);
        assert_eq!(sword_prior(a, l), p[2].as_f64().unwrap());
    }
    for c in v["worths"].as_array().unwrap() {
        let skills: Vec<SkillEffect> = pairs(&c["skills"])
            .into_iter()
            .map(|(i, l)| effect(i, l))
            .collect();
        let (damage, cost) = skill_worth(c["sword"].as_f64().unwrap(), &skills);
        assert_eq!(
            (damage, cost),
            (
                c["worth"]["skillDamage"].as_f64().unwrap(),
                c["worth"]["skillCost"].as_f64().unwrap()
            )
        );
    }
}

/// Every replayed position with a set of learnt skills, potions and buffs, and the decisions of
/// test/battle-actions.test.ts: the same actions in the same order, the same pick, the same scores.
#[test]
fn best_action_picks_and_scores_what_the_ts_side_does() {
    let mut cases = 0;
    for (i, c) in v3()["actions"].as_array().unwrap().iter().enumerate() {
        let name = c["name"]
            .as_str()
            .map_or(format!("position {i}"), String::from);
        let skills: Vec<SkillEffect> = pairs(&c["skills"])
            .into_iter()
            .map(|(id, l)| effect(id, l))
            .collect();
        let potions: Vec<Potion> = c["potions"]
            .as_array()
            .unwrap()
            .iter()
            .map(|p| Potion {
                slot: p["slot"].as_i64().unwrap() as i32,
                item_id: p["itemId"].as_i64().unwrap() as i32,
                quantity: p["quantity"].as_i64().unwrap() as i32,
                cost_share: p["costShare"].as_f64(),
            })
            .collect();
        let turns = |k: &str| c["buffs"][k].as_i64().unwrap_or(0) as i32;
        let o = ActionOptions {
            skills: &skills,
            potions: &potions,
            potion_cost: c["potionCost"].as_f64().unwrap_or(f64::INFINITY),
            spend: c["spend"]
                .as_f64()
                .unwrap_or(cllt_core::battle_actions::SPEND),
            buffs: Buffs {
                attack: turns("attack"),
                defense: turns("defense"),
                dodge: turns("dodge"),
            },
            ..ActionOptions::default()
        };
        let mut me = side(&c["me"]);
        (me.skill_damage, me.skill_cost) = skill_worth(me.sword, &skills);
        assert_eq!(me, side(&c["me"]), "{name}: skill worth");
        let got = best_action(
            &board(&c["board"]),
            &me,
            &side(&c["mob"]),
            &strategy(&c["strategy"]),
            &o,
        );
        let want = c["all"].as_array().unwrap();
        let labels = |v: Vec<&str>| v.join(", ");
        assert_eq!(
            labels(got.iter().map(|a| a.label.as_str()).collect()),
            labels(want.iter().map(|a| a["label"].as_str().unwrap()).collect()),
            "{name}: actions, best first"
        );
        for (g, w) in got.iter().zip(want) {
            assert!(
                near(g.score, &w["score"], HP),
                "{name}: {} {} != {}",
                g.label,
                g.score,
                w["score"]
            );
            match (g.action, &w["action"]) {
                (Action::Swap(m), a) => {
                    assert_eq!(serde_json::to_value(m).unwrap(), a["move"], "{name}")
                }
                (Action::Skill(id), a) => assert_eq!(id as i64, a["id"].as_i64().unwrap()),
                (Action::Item { slot, item_id }, a) => {
                    assert_eq!(
                        (slot as i64, item_id as i64),
                        (a["slot"].as_i64().unwrap(), a["itemId"].as_i64().unwrap())
                    )
                }
            }
        }
        cases += 1;
    }
    assert_eq!(cases, 75);
}

#[test]
fn heal_and_potion_results_the_mob_block_and_c2s_44_read_and_build_as_the_ts_side() {
    let v = v3();
    let heal = &v["healResult"];
    let got = battle_result(&hex(heal["hex"].as_str().unwrap()), 20).unwrap();
    assert_eq!(serde_json::to_value(&got).unwrap(), heal["expected"]);
    assert_eq!(
        (got.skill, got.refill.len(), got.units[0].hp),
        (Some(4001), 0, 34)
    );
    let item = &v["itemResult"];
    let got = battle_item_result(&hex(item["hex"].as_str().unwrap())).unwrap();
    assert_eq!(serde_json::to_value(&got).unwrap(), item["expected"]);
    for c in v["mobBlocks"].as_array().unwrap() {
        let got = mob_block(&hex(c["hex"].as_str().unwrap()), c["id"].as_str().unwrap());
        assert_eq!(serde_json::to_value(&got).unwrap(), c["expected"]);
    }
    let r = &v["request44"];
    let ctx = Ctx {
        battle_uuid: r["ctx"]["battleUuid"].as_str(),
        slot: Some(4),
        ..Ctx::default()
    };
    assert_eq!(tohex(&build(44, &ctx).unwrap()), r["hex"].as_str().unwrap());
}

// The runner with the learnt skills, as the runner tests of test/battle-actions.test.ts.

/// Two moves on a board of unknown cells: three drops at the top and three swords lower down.
fn two_moves() -> Board {
    let mut b = [UNKNOWN; N * N];
    for (r, c, v) in [
        (0, 0, 4),
        (0, 1, 4),
        (0, 2, 2),
        (1, 2, 4),
        (5, 0, 0),
        (5, 1, 0),
        (5, 2, 1),
        (6, 2, 0),
    ] {
        b[r * N + c] = v;
    }
    b
}
fn setup(me: &str, level: i32, hp: i32, max_hp: i32, b: Board) -> battle::Setup {
    battle::Setup {
        me: me.into(),
        level,
        hp,
        max_hp,
        uuid: "u".into(),
        board: b.to_vec(),
        turn_seconds: 30,
    }
}
fn packet(name: &str) -> Vec<u8> {
    let all = all();
    let want = if name == "own" { 1 } else { 0 };
    hex(all["decoders"]
        .as_array()
        .unwrap()
        .iter()
        .find(|d| d["fn"] == "turnState" && d["expected"]["playerTurn"] == want)
        .unwrap()["hex"]
        .as_str()
        .unwrap())
}
fn chi_huy() -> Option<MobBlock> {
    Some(MobBlock {
        name: "Chỉ Huy Sơn Tặc".into(),
        element: 2,
        level: 10,
        sprite: 100070,
        hp: 202,
        max_hp: 202,
    })
}
/// The skill (c2s/20), slot (c2s/44) or nothing of the last request sent.
fn last_sent(acts: &[Act]) -> Option<(i32, i32)> {
    acts.iter().rev().find_map(|a| match a {
        Act::Send(op, p) => {
            let mut r = Reader::new(p);
            r.string().unwrap();
            let x = match op {
                20 => (r.i32().unwrap(), r.i32().unwrap()).1,
                44 => (r.i32().unwrap(), r.i32().unwrap()).1,
                _ => 0,
            };
            Some((*op, x))
        }
        _ => None,
    })
}
fn logs(acts: &[Act]) -> Vec<&str> {
    acts.iter()
        .filter_map(|a| match a {
            Act::Log(t) => Some(t.as_str()),
            _ => None,
        })
        .collect()
}
/// The fields of the first `note` the runner wrote for the battle data.
fn note<'a>(acts: &'a [Act], note: &str) -> Option<&'a serde_json::Value> {
    acts.iter().find_map(|a| match a {
        Act::Note(n, fields) if *n == note => Some(fields),
        _ => None,
    })
}

#[test]
fn runner_with_the_learnt_skills_heals_when_low_and_notes_why_in_the_battle_data() {
    let options = RunnerOptions {
        skills: Some(vec![effect(4000, 2), effect(4001, 1)]),
        strategy: Strategy::win(),
        attack: Some(23),
        level: 16,
        mob: chi_huy(),
        ..RunnerOptions::default()
    };
    let mut runner = BattleRunner::new(
        &setup("Ttuananh", 16, 40, 150, two_moves()),
        "mob872600",
        options,
    );
    assert_eq!(runner.me.sword, 25.0 / 3.0);
    assert_eq!((runner.mob.hp, runner.mob.max_hp), (202.0, 202.0));
    (runner.me.s1, runner.mob.s1, runner.mob.skill_damage) = (50.0, 30.0, 43.0);
    let (mut acts, now) = (vec![], Instant::now());
    runner
        .on_packet(24, &packet("own"), now, &mut acts)
        .unwrap();
    assert_eq!(last_sent(&acts), Some((20, 4001)));
    // Why: the pick and the three best actions go to the battle data, not to the log (it shows what happened in the game).
    let turn = note(&acts, "turn").expect("turn note");
    assert_eq!(turn["pick"], "skill 4001", "{turn}");
    let labels: Vec<&str> = turn["scores"]
        .as_array()
        .unwrap()
        .iter()
        .map(|s| s[0].as_str().unwrap())
        .collect();
    assert!(
        labels.contains(&"skill 4000") && labels.contains(&"swap"),
        "{turn}"
    );
    assert_eq!(turn["mobHp"], 202.0, "{turn}");
    assert!(logs(&acts).is_empty(), "{:?}", logs(&acts));
}

// The player's rules over best_action (battle_actions::choose, 07-auto-battle.md#luật-của-người-chơi): Dùng bình mana
// below its % drinks whatever the potion scores; Chưởng ưu tiên is cast once paid for, its nội lực saved until then.
#[test]
fn a_mana_potion_below_its_percent_and_the_preferred_skill_go_before_the_scores() {
    let kim_dan = Potion {
        slot: 9,
        item_id: 1,
        quantity: 2,
        cost_share: Some(MP_POTION_SHARE),
    };
    let base = RunnerOptions {
        skills: Some(vec![effect(4000, 2), effect(4005, 1)]),
        potions: vec![kim_dan],
        strategy: Strategy::win(),
        attack: Some(23),
        level: 16,
        // A mob no skill can end in one cast: no URGENT score.
        mob: chi_huy().map(|m| MobBlock {
            hp: 5000,
            max_hp: 5000,
            ..m
        }),
        ..RunnerOptions::default()
    };
    let turn = |o: &RunnerOptions, s1: f64| {
        let mut runner = BattleRunner::new(
            &setup("Ttuananh", 16, 150, 150, two_moves()),
            "mob872600",
            o.clone(),
        );
        runner.me.s1 = s1;
        let mut acts = vec![];
        runner
            .on_packet(24, &packet("own"), Instant::now(), &mut acts)
            .unwrap();
        last_sent(&acts)
    };
    assert_ne!(
        turn(&base, 10.0).map(|s| s.0),
        Some(44),
        "best_action alone: Kim Đan Dược not worth its cost"
    );
    let mp = RunnerOptions {
        mp_potion_pct: 30,
        ..base.clone()
    };
    assert_eq!(
        turn(&mp, 10.0),
        Some((44, 9)),
        "nội lực 10 below 30%: drunk"
    );
    assert_ne!(turn(&mp, 30.0).map(|s| s.0), Some(44), "not below 30%");
    let preferred = RunnerOptions {
        preferred_skill: Some(4005),
        ..base.clone()
    };
    assert_eq!(
        turn(&preferred, 100.0),
        Some((20, 4005)),
        "paid for: Chưởng ưu tiên"
    );
    assert_eq!(
        turn(&preferred, 60.0).map(|s| s.0),
        Some(19),
        "100 not paid for: saved, no Băng Tiễn Thuật"
    );
    assert_eq!(
        turn(&preferred, 40.0),
        turn(&base, 40.0),
        "below half of 100: nothing saved yet, best_action as without it"
    );
    // Hàn Lưu Thánh Thủy (heal) as Chưởng ưu tiên at full HP: not wanted, best_action as without it.
    let with_heal = RunnerOptions {
        skills: Some(vec![effect(4000, 2), effect(4001, 1)]),
        ..base.clone()
    };
    let heal = RunnerOptions {
        preferred_skill: Some(4001),
        ..with_heal.clone()
    };
    assert_eq!(
        turn(&heal, 100.0),
        turn(&with_heal, 100.0),
        "full HP: not cast"
    );
    // Độc Thủy Ám Thuật (sap, 75 nội lực) as Chưởng ưu tiên: cast once paid for, nothing saved for it before.
    let with_sap = RunnerOptions {
        skills: Some(vec![effect(4000, 2), effect(4005, 1), effect(4002, 1)]),
        ..base.clone()
    };
    let sap = RunnerOptions {
        preferred_skill: Some(4002),
        ..with_sap.clone()
    };
    assert_eq!(turn(&sap, 100.0), Some((20, 4002)), "paid for: cast");
    assert_eq!(
        turn(&sap, 60.0),
        turn(&with_sap, 60.0),
        "not paid for: nothing saved, best_action as without it"
    );
    assert_eq!(turn(&sap, 60.0).map(|s| s.0), Some(20), "Băng Tiễn Thuật");
    let unknown = RunnerOptions {
        preferred_skill: Some(4008),
        ..base.clone()
    };
    assert_eq!(
        turn(&unknown, 60.0),
        turn(&base, 60.0),
        "not learnt: best_action as without it"
    );
}

#[test]
fn only_a_damage_preferred_skill_has_its_mana_saved() {
    let skills = [effect(4000, 1), effect(4001, 1), effect(4002, 1)];
    assert!(
        saves_for(4000, &skills, 20.0),
        "Băng Tiễn Thuật deals damage"
    );
    assert!(!saves_for(4001, &skills, 40.0), "Hàn Lưu Thánh Thủy heals");
    assert!(!saves_for(4002, &skills, 70.0), "Độc Thủy Ám Thuật saps");
    assert!(!saves_for(4005, &skills, 90.0), "not learnt");
    let long = [effect(4005, 1)];
    let half = SAVE_FROM * long[0].cost as f64;
    assert!(
        !saves_for(4005, &long, half - 1.0),
        "below half its cost: not saved"
    );
    assert!(saves_for(4005, &long, half), "from half its cost: saved");
}

#[test]
fn a_heal_preferred_skill_waits_until_that_much_hp_is_lost() {
    let heal = effect(4001, 1);
    let gain = (heal.heal.unwrap() * 1000.0).floor();
    assert!(gain > 0.0);
    assert!(!preferred_now(&heal, 1000.0, 1000.0), "full HP");
    assert!(
        !preferred_now(&heal, 1000.0 - gain + 1.0, 1000.0),
        "less lost than it heals"
    );
    assert!(
        preferred_now(&heal, 1000.0 - gain, 1000.0),
        "that much lost"
    );
    assert!(
        preferred_now(&effect(4000, 1), 1000.0, 1000.0),
        "not a heal"
    );
}

#[test]
fn a_potion_without_answer_is_not_tried_again_and_own_sword_is_kept_per_kind_of_mob() {
    let memory = Memory::default();
    let options = RunnerOptions {
        skills: Some(vec![effect(4000, 2), effect(4001, 1)]),
        potions: vec![Potion {
            slot: 8,
            item_id: 0,
            quantity: 1,
            cost_share: None,
        }],
        potion_cost: Some(300.0),
        strategy: Strategy::win(),
        attack: Some(23),
        level: 16,
        mob: chi_huy(),
        memory: Arc::clone(&memory),
        ..RunnerOptions::default()
    };
    let make = |mob_id: &str, o: &RunnerOptions| {
        BattleRunner::new(
            &setup("Ttuananh", 16, 40, 150, two_moves()),
            mob_id,
            o.clone(),
        )
    };
    let mut runner = make("mob872600", &options);
    (runner.mob.s1, runner.mob.skill_damage) = (30.0, 43.0);
    let (mut acts, now) = (vec![], Instant::now());
    runner
        .on_packet(24, &packet("own"), now, &mut acts)
        .unwrap();
    assert_eq!(
        last_sent(&acts),
        Some((44, 8)),
        "no nội lực for the heal: the potion"
    );
    assert_eq!(runner.deadline(), Some(now + Duration::from_secs(3)));
    runner.on_timer(now + Duration::from_secs(3), &mut acts);
    assert_eq!(
        last_sent(&acts).map(|s| s.0),
        Some(19),
        "no answer: the swap"
    );
    assert!(logs(&acts)
        .iter()
        .any(|l| l.starts_with("Bình ở ô 8 không được trả lời ở lượt")));
    runner
        .on_packet(24, &packet("own"), now, &mut acts)
        .unwrap();
    assert_eq!(
        last_sent(&acts).map(|s| s.0),
        Some(19),
        "the slot is taken as empty"
    );
    assert_eq!(runner.potions()[0].quantity, 0);
    let unit = battle::Unit {
        name: "Ttuananh".into(),
        damage: 22,
        b: 0,
        hp: -1,
        s1: -1,
        s2: -1,
    };
    runner.learn_me(&unit, &[(0, 3)], false);
    let keys: Vec<String> = memory.lock().unwrap().keys().cloned().collect();
    assert_eq!(keys, ["me>Chỉ Huy Sơn Tặc.sword"]);
    assert_eq!(
        make("mob872601", &options).me.sword,
        (25.0 / 3.0 * 6.0 + 22.0) / 9.0,
        "the same kind: what was learnt"
    );
    let other = RunnerOptions {
        mob: Some(MobBlock {
            name: "Sơn Tặc".into(),
            element: 1,
            level: 9,
            sprite: 100030,
            hp: 248,
            max_hp: 248,
        }),
        ..options.clone()
    };
    assert_eq!(
        make("mob42000", &other).me.sword,
        25.0 / 3.0,
        "another kind: the prior from Tấn công"
    );
}

#[test]
fn the_mobs_hp_comes_from_s2c_22_and_one_battle_starts_the_next() {
    let memory = Memory::default();
    let coc = |name: &str| RunnerOptions {
        mob: Some(MobBlock {
            name: name.into(),
            element: 4,
            level: 13,
            sprite: 100050,
            hp: 249,
            max_hp: 249,
        }),
        memory: Arc::clone(&memory),
        ..RunnerOptions::default()
    };
    let b = board(&all()["battles"][0]["board"]);
    let mut first = BattleRunner::new(
        &setup("manina", 21, 238, 238, b),
        "mob61000",
        coc("Cóc Xanh"),
    );
    assert_eq!(
        (first.mob.hp, first.mob.max_hp, first.me.yinyang),
        (249.0, 249.0, 2.0)
    );
    let unit = battle::Unit {
        name: "mob61000".into(),
        damage: 33,
        b: 0,
        hp: -1,
        s1: -1,
        s2: -1,
    };
    first.learn_mob(&unit, &[(0, 3)], false);
    let next = BattleRunner::new(
        &setup("manina", 21, 238, 238, b),
        "mob61001",
        coc("Cóc Xanh"),
    );
    assert_eq!(next.mob.sword, (8.0 * 6.0 + 33.0) / 9.0);
    let keys: Vec<String> = memory.lock().unwrap().keys().cloned().collect();
    assert_eq!(keys, ["Cóc Xanh.sword"]);
    let wolf = BattleRunner::new(
        &setup("manina", 21, 238, 238, b),
        "mob42100",
        coc("Sói Xám"),
    );
    assert_eq!(
        wolf.mob.sword, 8.0,
        "another kind of mob starts from the prior"
    );
}

#[test]
fn s2c_44_sets_the_hp_and_counts_the_potion_down() {
    let options = RunnerOptions {
        skills: Some(vec![]),
        potions: vec![Potion {
            slot: 4,
            item_id: 0,
            quantity: 2,
            cost_share: None,
        }],
        ..RunnerOptions::default()
    };
    let b = board(&all()["battles"][0]["board"]);
    let mut runner = BattleRunner::new(&setup("Ttuananh", 15, 31, 145, b), "mob42017", options);
    let (mut acts, now) = (vec![], Instant::now());
    let item = hex(v3()["itemResult"]["hex"].as_str().unwrap());
    assert!(runner.on_packet(44, &item, now, &mut acts).unwrap());
    assert_eq!((runner.me.hp, runner.potions()[0].quantity), (67.0, 1));
    assert_eq!(
        logs(&acts),
        ["Đã dùng Hoàn Linh Dược (ô 4) ở lượt 1, trận này còn được dùng 1"]
    );
    // An answer that comes after the slot was taken as empty (turned off here) leaves it at 0, not -1.
    let mut runner = BattleRunner::new(
        &setup(
            "Ttuananh",
            15,
            31,
            145,
            board(&all()["battles"][0]["board"]),
        ),
        "mob42017",
        RunnerOptions {
            skills: Some(vec![]),
            potions: vec![Potion {
                slot: 4,
                item_id: 0,
                quantity: 2,
                cost_share: None,
            }],
            ..RunnerOptions::default()
        },
    );
    runner.drop_potions(0);
    let mut acts = vec![];
    assert!(runner.on_packet(44, &item, now, &mut acts).unwrap());
    assert_eq!(runner.potions()[0].quantity, 0);
    assert_eq!(
        logs(&acts),
        ["Đã dùng Hoàn Linh Dược (ô 4) ở lượt 1, trận này còn được dùng 0"]
    );
}

#[test]
fn without_the_skill_table_the_one_skill_is_cast_when_cast_skill_says_so() {
    let options = |hp| RunnerOptions {
        skill: Some(Skill { id: 1000, cost: 25 }),
        strategy: Strategy::win(),
        mob: Some(MobBlock {
            name: "Cóc Xanh".into(),
            element: 4,
            level: 13,
            sprite: 100050,
            hp,
            max_hp: 249,
        }),
        ..RunnerOptions::default()
    };
    let now = Instant::now();
    for (hp, s1, op) in [(20, 25.0, 20), (20, 24.0, 19), (249, 50.0, 20)] {
        let mut runner = BattleRunner::new(
            &setup("manina", 21, 180, 180, two_moves()),
            "mob61000",
            options(hp),
        );
        runner.me.s1 = s1;
        let mut acts = vec![];
        runner
            .on_packet(24, &packet("own"), now, &mut acts)
            .unwrap();
        assert_eq!(
            last_sent(&acts).map(|s| s.0),
            Some(op),
            "mob HP {hp}, nội lực {s1}"
        );
        assert!(logs(&acts).is_empty(), "v2 logs no choice");
    }
}

/// s2c/20 of own skill `skill` that destroys nothing: units unchanged.
fn own_skill_result(seq: i32, skill: i32) -> Vec<u8> {
    own_skill_dealing(seq, skill, -1)
}
/// own_skill_result whose unit says it dealt `damage` (-1: none said).
fn own_skill_dealing(seq: i32, skill: i32, damage: i32) -> Vec<u8> {
    Writer::new()
        .i32(seq)
        .i32(0)
        .i32(0)
        .i32(skill)
        .i32(0)
        .i32(0)
        .i32(0)
        .i32(0)
        .bytes(&[])
        .u8(1)
        .string("Ttuananh")
        .i32(damage)
        .u8(0)
        .i32(-1)
        .i32(-1)
        .i32(-1)
        .u8(0)
        .u8(1)
        .u8(0)
        .u8(1)
        .string("Ttuananh")
        .u8(0)
        .build()
}

#[test]
fn a_buff_is_not_cast_again_while_it_lasts() {
    let options = RunnerOptions {
        skills: Some(vec![effect(1002, 1)]),
        strategy: Strategy::win(),
        mob: chi_huy(),
        ..RunnerOptions::default()
    };
    let mut runner = BattleRunner::new(
        &setup("Ttuananh", 16, 150, 150, two_moves()),
        "mob872600",
        options,
    );
    (runner.me.s1, runner.me.sword) = (75.0, 12.0);
    let (mut acts, now) = (vec![], Instant::now());
    runner
        .on_packet(24, &packet("own"), now, &mut acts)
        .unwrap();
    assert_eq!(last_sent(&acts), Some((20, 1002)));
    runner
        .on_packet(20, &own_skill_result(5, 1002), now, &mut acts)
        .unwrap();
    assert_eq!((runner.skills_cast, runner.board), (1, two_moves()));
    for _ in 0..2 {
        runner
            .on_packet(24, &packet("own"), now, &mut acts)
            .unwrap();
        assert_eq!(
            last_sent(&acts).map(|s| s.0),
            Some(19),
            "Đại Lực Công lasts 5 turns, 3 of them own"
        );
    }
    runner
        .on_packet(24, &packet("own"), now, &mut acts)
        .unwrap();
    assert_eq!(last_sent(&acts), Some((20, 1002)), "over: cast again");
}

/// s2c/24: turn `seq`, own or the mob's.
fn turn_of(seq: i32, own: bool) -> Vec<u8> {
    Writer::new().i32(seq).i32(0).u8(own as u8).u8(0).build()
}
fn sent_ops(acts: &[Act]) -> Vec<i32> {
    acts.iter()
        .filter_map(|a| match a {
            Act::Send(op, _) => Some(*op),
            _ => None,
        })
        .collect()
}

#[test]
fn a_late_s2c_24_or_one_while_a_potion_is_awaited_does_not_play_the_turn_twice() {
    let options = RunnerOptions {
        skills: Some(vec![effect(4000, 2), effect(4001, 1)]),
        potions: vec![Potion {
            slot: 8,
            item_id: 0,
            quantity: 2,
            cost_share: None,
        }],
        potion_cost: Some(300.0),
        strategy: Strategy::win(),
        attack: Some(23),
        level: 16,
        mob: chi_huy(),
        ..RunnerOptions::default()
    };
    let make = || {
        let mut r = BattleRunner::new(
            &setup("Ttuananh", 16, 40, 150, two_moves()),
            "mob872600",
            options.clone(),
        );
        (r.mob.s1, r.mob.skill_damage) = (30.0, 43.0);
        r
    };
    let now = Instant::now();
    // An own result with another turn after it (a skill that breaks nothing) and no s2c/24 within 2 s: the turn is
    // played on the timer, the potion. Its s2c/24, half a second late, sends no second c2s/44 before the first is counted.
    let (mut runner, mut acts) = (make(), vec![]);
    runner
        .on_packet(20, &own_skill_result(5, 9999), now, &mut acts)
        .unwrap();
    let inferred = now + Duration::from_secs(2);
    assert_eq!(runner.deadline(), Some(inferred));
    runner.on_timer(inferred, &mut acts);
    assert_eq!(last_sent(&acts), Some((44, 8)));
    let late = inferred + Duration::from_millis(500);
    assert!(runner
        .on_packet(24, &turn_of(5, true), late, &mut acts)
        .unwrap());
    assert_eq!(sent_ops(&acts), [44], "no second c2s/44 for turn 5");
    // The potion's wait is still the one of that turn: no answer in 3 s, the swap, once.
    assert_eq!(runner.deadline(), Some(inferred + Duration::from_secs(3)));
    runner.on_timer(inferred + Duration::from_secs(3), &mut acts);
    assert_eq!(sent_ops(&acts), [44, 19]);

    // The same turn twice while the potion's answer is awaited: one c2s/44.
    let (mut runner, mut acts) = (make(), vec![]);
    for _ in 0..2 {
        runner
            .on_packet(24, &turn_of(5, true), now, &mut acts)
            .unwrap();
    }
    assert_eq!(sent_ops(&acts), [44]);
    assert_eq!(runner.potions()[0].quantity, 2);

    // A swap on the timer, nothing awaited after it: its late s2c/24 sends no second c2s/19, the mob's turn of that seq
    // goes as the server says.
    let mut runner = BattleRunner::new(
        &setup("Ttuananh", 16, 150, 150, two_moves()),
        "mob872600",
        RunnerOptions {
            skills: Some(vec![]),
            mob: chi_huy(),
            ..RunnerOptions::default()
        },
    );
    let mut acts = vec![];
    runner
        .on_packet(20, &own_skill_result(5, 9999), now, &mut acts)
        .unwrap();
    runner.on_timer(inferred, &mut acts);
    assert_eq!(sent_ops(&acts), [19]);
    runner
        .on_packet(24, &turn_of(5, true), late, &mut acts)
        .unwrap();
    assert_eq!((sent_ops(&acts), runner.turns), (vec![19], 1));
    runner
        .on_packet(24, &turn_of(5, false), late, &mut acts)
        .unwrap();
    assert_eq!(sent_ops(&acts), [19, 14]);
}

#[test]
fn own_damage_stops_at_the_largest_i32_instead_of_overflowing() {
    let mut runner = BattleRunner::new(
        &setup("Ttuananh", 16, 150, 150, two_moves()),
        "mob872600",
        RunnerOptions {
            skills: Some(vec![]),
            mob: chi_huy(),
            ..RunnerOptions::default()
        },
    );
    let (mut acts, now) = (vec![], Instant::now());
    // Two own results that each say they dealt i32::MAX.
    let hit = own_skill_dealing(5, 9999, i32::MAX);
    for _ in 0..2 {
        runner.on_packet(20, &hit, now, &mut acts).unwrap();
    }
    assert_eq!(runner.damage, i32::MAX);
}

// The bot fills the runner from what it knows: the skill tree and levels, the bag, Tấn công and level.

fn decoder(name: &str, pick: impl Fn(&Value) -> bool) -> Vec<u8> {
    let all = all();
    hex(all["decoders"]
        .as_array()
        .unwrap()
        .iter()
        .find(|d| d["fn"] == name && pick(&d["expected"]))
        .unwrap()["hex"]
        .as_str()
        .unwrap())
}
/// manina (s2c/9 at level 21: Hỏa Cầu Thuật 1, Tấn công 32) on M2 with one Cóc Xanh, the bag of E1 (Hoàn Linh Dược ×4 in
/// slot 0, Kim Đan Dược in slot 7), with or without the s2c/30 tree, in battle up to its first own turn: what came of
/// that turn, after what came of the setup.
fn manina_turn(options: BotOptions, tree: bool) -> (Vec<Out>, Vec<Out>) {
    let (mut bot, setup) = manina_battle(options, tree);
    let mut out = vec![];
    bot.on_packet(24, &packet("own"), Instant::now(), &mut out)
        .unwrap();
    (setup, out)
}
/// manina_turn up to the battle's start: the bot, and what came of the setup.
fn manina_battle(options: BotOptions, tree: bool) -> (Bot, Vec<Out>) {
    let (mut bot, mut out, now) = (
        Bot::new(options, Arc::new(Atlas::default())),
        vec![],
        Instant::now(),
    );
    let feed = |bot: &mut Bot, op: i32, p: &[u8], out: &mut Vec<Out>| {
        bot.on_packet(op, p, now, out).unwrap()
    };
    feed(
        &mut bot,
        9,
        &decoder("characterProfile", |e| e["level"] == 21),
        &mut out,
    );
    if tree {
        feed(&mut bot, 30, &decoder("skillTable", |_| true), &mut out);
    }
    feed(&mut bot, 42, &decoder("characterExtra", |_| true), &mut out);
    feed(
        &mut bot,
        29,
        &Writer::new().string("manina").string("M2").i32(0).build(),
        &mut out,
    );
    let mobs = Writer::new()
        .string("M2")
        .u8(3)
        .string("mob61000")
        .string("Cóc Xanh")
        .i32(13)
        .u8(0)
        .i32(6)
        .i32(1)
        .u8(0)
        .build();
    feed(&mut bot, 43, &mobs, &mut out);
    bot.fight("Cóc Xanh", 1, 1, now, &mut out);
    feed(&mut bot, 22, &decoder("battleSetup", |_| true), &mut out);
    feed(&mut bot, 18, &hex("000000000000"), &mut out);
    (bot, out)
}

#[test]
fn the_bot_plays_v3_with_the_skill_table_and_the_bag_and_v2_without_the_table() {
    // The app plays v3, whose runner searches with Strategy::win (runner_options); v1 keeps its `kill`.
    assert_eq!(
        (
            BotOptions::default().algorithm,
            BotOptions::default().strategy
        ),
        (Algorithm::V3, Strategy::kill())
    );
    // Dùng bình máu and Dùng bình mana are off unless turned on: no potion, whatever it would be worth.
    let off = BotOptions {
        potion_cost: Some(-1000.0),
        ..BotOptions::default()
    };
    let (_, out) = manina_turn(off.clone(), true);
    assert!(
        !out.iter().any(|o| matches!(o, Out::Send(44, _))),
        "{out:?}"
    );
    // On, keeping 30 of each: the bag's 4 Hoàn Linh Dược and 1 Kim Đan Dược are too few, said once at the setup.
    let kept = |o: &Out| matches!(o, Out::Log(_, t) if t.starts_with("Không dùng"));
    let on = FightSettings {
        hp_potion: true,
        mp_potion: true,
        ..FightSettings::default()
    };
    let (setup, out) = manina_turn(
        BotOptions {
            fight: on,
            ..off.clone()
        },
        true,
    );
    let said: Vec<&Out> = setup.iter().filter(|o| kept(o)).collect();
    assert_eq!(said.len(), 2, "{setup:?}");
    assert!(
        matches!(said[1], Out::Log(_, t) if t == "Không dùng Kim Đan Dược nữa: túi còn 1, giữ lại 30 (không tự mua)")
    );
    assert!(
        !out.iter().any(|o| matches!(o, Out::Send(44, _))),
        "{out:?}"
    );
    // Keeping none, they go to the runner at their cost shares, over potion_cost. At full HP on this board the swap is
    // worth more than 25 nội lực less 0.17 of max HP, but the battle starts at 0 nội lực, below Dùng bình mana's 30%:
    // the Kim Đan Dược of slot 7 is drunk whatever it scores (battle_actions::choose, 06/12). With Dùng bình mana off,
    // the turn swaps (battle_potions and the bestAction vectors test the rest). Why it swapped or drank is not a log
    // line: the log shows what happened in the game.
    let potions = BotOptions {
        fight: FightSettings {
            hp_potion_keep: 0,
            mp_potion_keep: 0,
            ..on
        },
        ..off.clone()
    };
    let (setup, out) = manina_turn(potions.clone(), true);
    assert!(!setup.iter().any(kept), "{setup:?}");
    assert_eq!(
        out.iter().find_map(|o| match o {
            Out::Send(op @ (19 | 44), p) => Some((*op, p[p.len() - 1])),
            _ => None,
        }),
        Some((44, 7)),
        "{out:?}"
    );
    let hp_only = BotOptions {
        fight: FightSettings {
            mp_potion: false,
            ..potions.fight
        },
        ..off.clone()
    };
    let (_, out) = manina_turn(hp_only, true);
    assert!(
        out.iter().any(|o| matches!(o, Out::Send(19, _)))
            && !out.iter().any(|o| matches!(o, Out::Send(44, _))),
        "{out:?}"
    );
    assert!(
        !out.iter()
            .any(|o| matches!(o, Out::Log(_, t) if t.starts_with("Lượt "))),
        "{out:?}"
    );
    let (_, out) = manina_turn(potions.clone(), false);
    assert!(
        out.iter().any(|o| matches!(o, Out::Send(19, _)))
            && !out.iter().any(|o| matches!(o, Out::Send(44, _))),
        "{out:?}"
    );
    // The battle got one of each at its cost share (none when off); turning one off empties it in the battle under way.
    let left = |bot: &Bot| -> Vec<(i32, i32, i32, Option<f64>)> {
        (bot.potions_left().iter())
            .map(|p| (p.slot, p.item_id, p.quantity, p.cost_share))
            .collect()
    };
    let (mut bot, _) = manina_battle(potions.clone(), true);
    assert_eq!(
        left(&bot),
        [
            (0, 0, 1, Some(HP_POTION_SHARE)),
            (7, 1, 1, Some(MP_POTION_SHARE))
        ]
    );
    let mut out = vec![];
    bot.set_fight(
        FightSettings {
            mp_potion: false,
            ..potions.fight
        },
        Instant::now(),
        &mut out,
    );
    assert!(
        out.iter()
            .any(|o| matches!(o, Out::Log(_, t) if t == "Tắt dùng bình mana")),
        "{out:?}"
    );
    assert_eq!(
        left(&bot),
        [
            (0, 0, 1, Some(HP_POTION_SHARE)),
            (7, 1, 0, Some(MP_POTION_SHARE))
        ]
    );
    assert!(left(&manina_battle(off, true).0).is_empty());
}

/// The cast and the three results after it of a case of `fireCasts` (test/fixtures-fire.ts), with their opcodes.
fn fire_packets(c: &Value) -> Vec<(i32, Vec<u8>)> {
    let mut out = vec![(20, hex(c["cast"].as_str().unwrap()))];
    for h in c["next"].as_array().unwrap() {
        out.push((19, hex(h.as_str().unwrap())));
    }
    out
}

#[test]
fn apply_result_turns_the_cells_of_hoa_kiem_thuat_into_kiem_lua_as_the_ts_side() {
    for c in v3()["fireCasts"].as_array().unwrap() {
        for (key, fire) in [
            ("known", Some(true)),
            ("unknown", None),
            ("destroyed", Some(false)),
        ] {
            let mut b = board(&c["board"]);
            for (i, ((op, p), want)) in fire_packets(c)
                .into_iter()
                .zip(c[key].as_array().unwrap())
                .enumerate()
            {
                let where_ = format!("{} {key} result {i}", c["source"]);
                let x = battle_result(&p, op).unwrap();
                let a = battle::apply_result(&mut b, &x, if i == 0 { fire } else { None });
                assert_eq!(b, board(&want["board"]), "{where_}: board");
                assert_eq!(
                    serde_json::to_value(&a.outcome.cleared).unwrap(),
                    want["cleared"],
                    "{where_}: cleared"
                );
                assert_eq!(
                    (
                        a.fire,
                        a.desync,
                        a.outcome.waves as i64,
                        a.outcome.refill_used as i64
                    ),
                    (
                        want["fire"].as_bool().unwrap(),
                        want["desync"].as_bool().unwrap(),
                        want["waves"].as_i64().unwrap(),
                        want["refillUsed"].as_i64().unwrap()
                    ),
                    "{where_}: fire, desync, waves, refill used"
                );
            }
        }
        // Kiếm lửa fits every result, known or not; destroying the cells does not fit the cast.
        let desync = |key: &str| -> Vec<bool> {
            c[key]
                .as_array()
                .unwrap()
                .iter()
                .map(|r| r["desync"].as_bool().unwrap())
                .collect()
        };
        assert!(!desync("known").contains(&true), "{}", c["source"]);
        assert!(!desync("unknown").contains(&true), "{}", c["source"]);
        assert!(desync("destroyed")[0], "{}", c["source"]);
    }
}

#[test]
fn runner_plays_hoa_kiem_thuat_on_the_board_and_logs_a_desync_once_as_a_fault() {
    let c = &v3()["fireCasts"][0];
    let run = |skills: Vec<SkillEffect>| -> Vec<String> {
        let options = RunnerOptions {
            skills: Some(skills),
            ..RunnerOptions::default()
        };
        let mut runner = BattleRunner::new(
            &setup("symap", 86, 3354, 3354, board(&c["board"])),
            "mob221802",
            options,
        );
        let (mut acts, now) = (vec![], Instant::now());
        for (op, p) in fire_packets(c) {
            runner.on_packet(op, &p, now, &mut acts).unwrap();
        }
        logs(&acts)
            .into_iter()
            .filter(|l| l.starts_with("Bàn cờ lệch"))
            .map(String::from)
            .collect()
    };
    assert_eq!(
        run(vec![effect(1001, 20)]),
        Vec::<String>::new(),
        "the effect read from s2c/30"
    );
    assert_eq!(
        run(vec![]),
        Vec::<String>::new(),
        "no effect: Kiếm lửa is what fits"
    );
    // Taken as destroying, the board is off from the cast on: one line, a fault for Log lỗi.
    let wrong = SkillEffect {
        id: 1001,
        ..effect(1000, 20)
    };
    let lines = run(vec![wrong]);
    assert_eq!(
        lines,
        ["Bàn cờ lệch với server ở lượt 7, sau kỹ năng 1001 của mình"]
    );
    assert!(cllt_core::net::is_fault(&lines[0]));
}

/// Bạch Hổ (mob_hp_unknown): the boss's HP of s2c/22 is thousandths of it (973 of 1000), so it stays unknown and no swap
/// scores as a kill; without the flag the block's HP is taken as before.
#[test]
fn a_mob_hp_in_thousandths_stays_unknown() {
    let block = Some(MobBlock {
        name: "Bạch Hổ Thống Lĩnh".into(),
        element: 1,
        level: 155,
        sprite: 800,
        hp: 300,
        max_hp: 1000,
    });
    let runner = |unknown| {
        BattleRunner::new(
            &setup("mimosa", 68, 510, 510, two_moves()),
            "mob800",
            RunnerOptions {
                mob: block.clone(),
                mob_hp_unknown: unknown,
                ..RunnerOptions::default()
            },
        )
    };
    assert!(runner(true).mob.hp.is_infinite());
    assert_eq!(runner(false).mob.hp, 300.0);
}

/// plan_skill (planSkill of battle-actions.ts): Hỏa Kiếm when learnt, else the cheapest damage skill; none of a heal.
#[test]
fn a_timed_battle_plans_hoa_kiem_else_the_cheapest_damage_skill() {
    let plan = |xs: &[(i32, i32)]| {
        let skills: Vec<SkillEffect> = xs.iter().map(|&(i, l)| effect(i, l)).collect();
        plan_skill(&skills).map(|e| e.id)
    };
    assert_eq!(
        plan(&[(1000, 10), (1001, 7), (1003, 9), (1006, 9)]),
        Some(1001)
    );
    assert_eq!(plan(&[(1000, 10), (1003, 9), (1006, 9)]), Some(1000));
    assert_eq!(
        plan(&[(2000, 19), (2001, 10), (2003, 10), (2006, 10)]),
        Some(2000)
    );
    assert_eq!(plan(&[(4001, 5), (4003, 10), (4006, 10)]), Some(4003));
    assert_eq!(plan(&[(4001, 5)]), None);
}

/// A skill of Xistz (23/11): the gear's +9% skill damage on mobs (stat 22) and +3% hit damage (stat 21). Bách Lôi Uy Vũ
/// level 10 (84) clearing 3 swords dealt 815; the swords learnt from swap hits carry the +3%.
#[test]
fn a_skill_takes_the_gears_skill_bonus_in_place_of_its_hit_bonus() {
    let w = 111.3;
    let me = cllt_core::battle::Fighter {
        sword: w * 1.03,
        skill_mult: 1.09,
        hit_mult: 1.03,
        ..cllt_core::battle::fighter(1000.0, 1000.0)
    };
    let hit = me.skill_hit(6.0, false, 84.0);
    assert!((hit - 815.0).abs() / 815.0 < 0.01, "{hit}");
    // Without such gear it is the formula of before: swords × sword + K.
    let plain = cllt_core::battle::fighter(1000.0, 1000.0);
    assert_eq!(
        plain.skill_hit(6.0, true, 84.0),
        plain.sword * 6.0 * 2.0 + 84.0
    );
}
