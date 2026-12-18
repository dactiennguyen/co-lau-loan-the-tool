use super::*;
use game_core::rng::Rng;

fn battle_with(cat: &Catalog, result: BattleResult, hp: u32) -> Battle {
    let mob = cat.mob(1).unwrap();
    let f = Fighter {
        hp,
        max_hp: 100,
        mp: 7,
        max_mp: 100,
        rage: 0,
        level: 1,
        attack: 20,
        defense: 0,
        accuracy: 0,
        evasion: 0,
        crit: 0,
        heart: 3.0,
        yin: 2.0,
        peach: 5.0,
        ..Fighter::default()
    };
    let mut b = Battle::new(1, mob, f, Rng::new(1));
    b.exp = 10;
    b.gold = 4;
    b.result = Some(result);
    b
}

#[test]
fn effects_ride_in_the_fighter_blocks() {
    use super::client::{self, EffectInfo};
    use game_core::battle::Effect;
    let cat = Catalog::sample();
    let mut b = battle_with(&cat, BattleResult::Won, 100);
    b.result = None;
    b.player.hp = 10_000;
    b.player.max_hp = 10_000;
    b.turn = Side::Mob;
    b.mob.mp = 50;
    let d = cat.skill(2001).unwrap();
    let k = SkillUse::of(d, 1);
    let c = b.cast(Side::Mob, &k, &cat.battle).unwrap();
    b.effects.push(Effect {
        side: Side::Player,
        skill: 2004,
        stat: BuffStat::Defense,
        amount: -35,
        left: 2,
    });
    let got = client::battle_cast(&cast_body(Side::Mob, &k, &d.name, 1, &c, &b, 7)).unwrap();
    assert_eq!(got.seq, 7);
    assert_eq!(
        (got.skill, got.drained, got.sapped, got.weakened),
        (2001, 0, 0, false)
    );
    assert_eq!(
        got.foe.effects,
        [EffectInfo {
            skill: 2001,
            stat: 1,
            amount: 10,
            left: 6
        }]
    );
    assert_eq!(
        got.player.effects,
        [EffectInfo {
            skill: 2004,
            stat: 1,
            amount: -35,
            left: 2
        }]
    );
    let mv = game_core::match3::legal_moves(&b.board)[0];
    let t = b.play(Side::Player, mv, &cat.battle).unwrap();
    let got = client::battle_turn(&turn_body(&t, &b, 8)).unwrap();
    assert_eq!(got.seq, 8);
    assert_eq!(got.foe.effects[0].left, 5);
    assert_eq!(got.player.effects[0].left, 1);
}

/// Ô sát thương của gói là cả đòn (`hit`), máu trong khối chỉ số vẫn về 0 (docs/rules/battle.md#số-sát-thương-hiện).
#[test]
fn a_finishing_blow_sends_the_whole_hit_and_hp_zero() {
    use super::client;
    let cat = Catalog::sample();
    let mut b = battle_with(&cat, BattleResult::Won, 100);
    b.result = None;
    b.player.mp = 25;
    b.player.accuracy = 1_000_000;
    b.mob.hp = 50;
    let k = SkillUse {
        id: 9,
        mp: 25,
        damage: 300,
        heal: 0,
        heal_percent: 0,
        board: None,
        keep_turn: 0,
        buff: None,
        weaken: None,
        drain: None,
        sap: 0,
    };
    let c = b.cast(Side::Player, &k, &cat.battle).unwrap();
    assert!(c.hit > 300 && c.damage == 50, "{c:?}");
    let got = client::battle_cast(&cast_body(Side::Player, &k, "k", 1, &c, &b, 3)).unwrap();
    assert_eq!((got.damage, got.foe.hp), (c.hit, 0));

    let mut b = battle_with(&cat, BattleResult::Won, 1);
    b.result = None;
    b.timed = true;
    b.mob.accuracy = 1_000_000;
    let blow = b.timed_blow(&cat.battle).unwrap();
    assert!(blow.hit > 1 && blow.damage == 1, "{blow:?}");
    let got = client::battle_blow(&blow_body(&blow, &b, 0)).unwrap();
    assert_eq!((got.0, got.3.hp), (blow.hit, 0));
}
