use super::*;
use crate::action::GameError;
use crate::battle::{BattleResult, MobAction, Side};
use crate::match3::{self, AiWeights};

fn world() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.trials.enabled = true;
    cat
}

fn player() -> Fighter {
    Fighter {
        hp: 1_000_000,
        max_hp: 1_000_000,
        max_mp: 100,
        level: 100,
        attack: 1,
        accuracy: 100_000,
        heart: 1.0,
        yin: 1.0,
        peach: 1.0,
        ..Fighter::default()
    }
}

fn start(cat: &Catalog, run: &Run) -> Battle {
    battle(cat, run, player(), Rng::new(7)).unwrap().0
}

fn trial(b: &mut Battle) -> &mut Trial {
    b.trial.as_deref_mut().unwrap()
}

/// Một nước không được thêm lượt, để lượt chắc chắn sang quái.
fn plain_move(b: &Battle) -> match3::Move {
    match3::legal_moves(&b.board)
        .into_iter()
        .find(|m| {
            let mut c = b.clone();
            c.trial = None;
            c.play(Side::Player, *m, &Catalog::builtin().battle)
                .is_ok_and(|t| t.extra_turns == 0)
        })
        .unwrap()
}

fn cleared(kind: Gem, n: u32) -> [u32; 7] {
    let mut v = [0; 7];
    v[kind.index()] = n;
    v
}

fn refused(r: Result<(), GameError>, want: TrialError) {
    assert_eq!(r, Err(GameError::Trials(want)));
}

#[test]
fn the_built_in_config_has_no_problems_when_opened() {
    let cat = world();
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(out.is_empty(), "{out:?}");
    assert_eq!(cat.trials.gates.len(), 6);
    assert!(
        !Catalog::builtin().trials.on(),
        "phát hành với công tắc tắt"
    );
}

#[test]
fn bad_numbers_are_reported() {
    let mut cat = world();
    cat.trials.rest_turns = 0;
    cat.trials.hand_max = 6;
    cat.trials.gates[0].blow.skill = 9;
    cat.trials.gates[1].blow.counter = cat.trials.gates[1].blow.guard;
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert_eq!(out.len(), 4, "{out:?}");

    // Số mà gói TrialInfo hay công thức không chứa nổi, và mốc không bao giờ tới.
    let mut cat = world();
    let r = &mut cat.trials;
    r.hp_pow = f64::NAN;
    r.open_percent = 300;
    r.cards.fire_attack = u32::MAX;
    r.cards.last_stand_below = 101;
    r.camps = vec![6];
    r.gates[0].name = " ".into();
    r.gates[0].blow.swap = Some(Swap {
        left: r.charge_turns,
        guard: Gem::Heart,
        counter: Gem::Star,
    });
    let mut out = Vec::new();
    problems(&cat, &mut out);
    // `fire_attack` báo hai lần: quá trần, và bậc 2 quá 100%.
    assert_eq!(out.len(), 8, "{out:?}");
}

#[test]
fn the_charge_runs_four_player_turns_then_the_blow_replaces_the_mob_turn() {
    let cat = world();
    let mut b = start(&cat, &Run::new(100));
    let ai = AiWeights::default();
    for left in (1..=4).rev() {
        assert_eq!(trial(&mut b).charge.unwrap().left, left);
        // Thanh không đầy nhờ viên rơi ngẫu nhiên của test.
        let t = trial(&mut b);
        t.charge.as_mut().unwrap().guard_have = 0;
        t.charge.as_mut().unwrap().counter_have = 0;
        let m = plain_move(&b);
        b.play(Side::Player, m, &cat.battle).unwrap();
        assert_eq!(b.turn, Side::Mob);
        if left > 1 {
            b.skip();
        }
    }
    trial(&mut b).charge.as_mut().unwrap().guard_have = 0;
    let board = b.board.clone();
    let hp = b.player.hp;
    let Some(MobAction::Cast(k, c)) = b.mob_turn(&ai, &[], &cat.battle) else {
        panic!("phải ra tuyệt chiêu");
    };
    let blow = &cat.trials.gates[0].blow;
    assert_eq!((k.id, k.mp), (blow.skill, 0));
    assert_eq!(c.damage, player().max_hp * blow.percent / 100);
    assert_eq!(b.player.hp, hp - c.damage);
    assert_eq!((b.board.clone(), c.crc), (board.clone(), board.crc32()));
    assert_eq!(b.turn, Side::Player);
    let t = trial(&mut b);
    assert_eq!(t.take_event(), Event::Hit);
    assert_eq!(t.take_event(), Event::None, "chỉ báo một lần");
    assert!(t.charge.is_none());
    assert_eq!(t.rest, cat.trials.rest_turns);
}

#[test]
fn guarding_part_of_the_bar_takes_off_the_same_part_of_the_blow() {
    let cat = world();
    let r = &cat.trials;
    let blow = &r.gates[0].blow;
    for have in 0..=r.guard_need as u32 {
        let mut t = Trial::new(r, blow, &[]);
        t.tally(&cleared(blow.guard, have));
        t.charge.as_mut().unwrap().left = 0;
        let s = t.strike().unwrap();
        let need = r.guard_need as u32;
        assert_eq!(
            s.per_10k,
            (blow.percent * 100 * (need - have)).div_ceil(need)
        );
        let want = match have {
            0 => Event::Hit,
            h if h == need => Event::Guarded,
            _ => Event::Partial,
        };
        assert_eq!(t.take_event(), want);
    }
}

#[test]
fn a_counter_costs_the_mob_its_turn_and_doubles_until_the_end_of_the_next_player_turn() {
    let cat = world();
    let mut b = start(&cat, &Run::new(100));
    b.effects.push(crate::battle::Effect {
        side: Side::Player,
        skill: 1002,
        stat: crate::data::BuffStat::Attack,
        amount: 1,
        left: 9,
    });
    let need = trial(&mut b).counter_need;
    trial(&mut b).charge.as_mut().unwrap().counter_have = need - PIECE;
    let kind = cat.trials.gates[0].blow.counter;
    trial(&mut b).tally(&cleared(kind, 1));
    let t = trial(&mut b);
    assert!(t.stunned && t.open && t.charge.is_none());
    assert_eq!(t.take_event(), Event::Countered);
    assert_eq!(t.damage_percent(1, 1, false), 200);

    let effects = b.effects[0].left;
    let m = plain_move(&b);
    b.play(Side::Player, m, &cat.battle).unwrap();
    assert_eq!(b.turn, Side::Player, "quái mất lượt");
    assert_eq!(b.effects[0].left, effects - 2, "vẫn tính như quái đã đi");
    assert!(trial(&mut b).open);
    assert!(!trial(&mut b).stunned);

    let m = plain_move(&b);
    b.play(Side::Player, m, &cat.battle).unwrap();
    assert_eq!(b.turn, Side::Mob);
    assert!(!trial(&mut b).open);
}

#[test]
fn a_timed_out_turn_keeps_the_stun_for_the_next_one() {
    let cat = world();
    let mut b = start(&cat, &Run::new(100));
    let kind = cat.trials.gates[0].blow.counter;
    trial(&mut b).tally(&cleared(kind, 20));
    b.skip();
    assert_eq!(b.turn, Side::Mob);
    assert!(trial(&mut b).stunned && trial(&mut b).open);
}

#[test]
fn a_timed_out_turn_still_runs_the_charge_down() {
    let cat = world();
    let mut b = start(&cat, &Run::new(100));
    for _ in 0..4 {
        assert_eq!(b.skip(), Side::Player);
        if trial(&mut b).charge.unwrap().left > 0 {
            b.skip();
        }
    }
    let a = b.mob_turn(&AiWeights::default(), &[], &cat.battle);
    assert!(matches!(a, Some(MobAction::Cast(..))));
}

#[test]
fn lu_duong_changes_both_kinds_midway_and_keeps_the_counts() {
    let cat = world();
    let blow = &cat.trials.gates[1].blow;
    let s = blow.swap.unwrap();
    let mut t = Trial::new(&cat.trials, blow, &[]);
    t.tally(&cleared(blow.guard, 2));
    t.tally(&cleared(blow.counter, 1));
    while t.charge.unwrap().left > s.left {
        assert_eq!(t.charge.unwrap().guard, blow.guard);
        assert_eq!(t.pass_turn(), Pass::Normal);
    }
    let c = t.charge.unwrap();
    assert_eq!((c.guard, c.counter), (s.guard, s.counter));
    assert_eq!((c.guard_have, c.counter_have), (2, PIECE));
}

#[test]
fn a_new_charge_starts_after_the_rest() {
    let cat = world();
    let mut t = Trial::new(&cat.trials, &cat.trials.gates[0].blow, &[]);
    t.charge.as_mut().unwrap().left = 0;
    t.strike().unwrap();
    for _ in 0..cat.trials.rest_turns {
        assert!(t.charge.is_none());
        t.pass_turn();
    }
    assert_eq!(t.charge.unwrap().left, cat.trials.charge_turns);
}

#[test]
fn cards_add_up_before_the_stun_doubles() {
    let cat = world();
    let held = |card, level| Held { card, level };
    let blow = &cat.trials.gates[0].blow;
    let mut t = Trial::new(
        &cat.trials,
        blow,
        &[
            held(Card::Chain, 2),
            held(Card::LastStand, 2),
            held(Card::Breaker, 1),
        ],
    );
    assert_eq!(t.damage_percent(100, 100, false), 100);
    assert_eq!(t.damage_percent(100, 100, true), 130);
    assert_eq!(t.damage_percent(29, 100, true), 200, "30 + 75 chặn ở 100");
    assert_eq!(t.damage_percent(30, 100, false), 100, "đúng 30% thì chưa");
    t.open = true;
    assert_eq!(t.damage_percent(29, 100, true), 400);
    t.open = false;
    t.tally(&cleared(blow.counter, 2));
    assert_eq!(
        t.charge.unwrap().counter_have,
        3 * PIECE,
        "Phá Trận: 2 viên tính 3"
    );
}

#[test]
fn a_fight_starts_from_the_run() {
    let cat = world();
    let mut run = Run::new(100);
    run.hp = 400;
    run.revived = true;
    run.hand.push(Held {
        card: Card::Vigor,
        level: 1,
    });
    let b = start(&cat, &run);
    assert_eq!(b.player.hp, 400_000);
    assert_eq!(b.player.mp, cat.trials.cards.vigor);
    assert!(b.player.revived, "cánh chỉ hồi sinh một lần cả lượt leo");
    assert_eq!(b.mob.rage, cat.battle.rage_full);
    run.risky = true;
    let risky = start(&cat, &run);
    let more = |a: u32, b: u32| (a as f64 / b as f64 - 1.25).abs() < 0.01;
    assert!(more(risky.mob.max_hp, b.mob.max_hp));
    assert!(more(risky.mob.attack, b.mob.attack));
}

#[test]
fn the_blow_can_end_the_fight() {
    let cat = world();
    let mut run = Run::new(100);
    run.hp = 100;
    let mut b = start(&cat, &run);
    trial(&mut b).charge.as_mut().unwrap().left = 0;
    b.turn = Side::Mob;
    b.mob_turn(&AiWeights::default(), &[], &cat.battle).unwrap();
    assert_eq!((b.player.hp, b.result), (0, Some(BattleResult::Lost)));
}

/// Trạng thái ải không được đụng vào trận thường: cùng hạt giống thì viên rơi, sát thương y như khi trạng thái đó đứng yên.
#[test]
fn a_plain_battle_draws_the_same_numbers() {
    let cat = world();
    let run = Run::new(100);
    let (mut with, mob) = battle(&cat, &run, player(), Rng::new(99)).unwrap();
    let mut plain = Battle::new(0, &mob, player(), Rng::new(99));
    plain.mob.rage = with.mob.rage;
    let ai = cat.mob_ai(&mob);
    for _ in 0..40 {
        // Chiêu không bao giờ đủ hay ra đòn.
        trial(&mut with).charge = None;
        trial(&mut with).rest = 9;
        if plain.turn == Side::Player {
            let m = match3::legal_moves(&plain.board)[0];
            assert_eq!(
                with.play(Side::Player, m, &cat.battle),
                plain.play(Side::Player, m, &cat.battle)
            );
        } else {
            assert_eq!(
                with.mob_turn(ai, &[], &cat.battle),
                plain.mob_turn(ai, &[], &cat.battle)
            );
        }
    }
}

fn won(run: &mut Run, cat: &Catalog, seed: u64) {
    run.won(&cat.trials, 500, 1000, false, &mut Rng::new(seed));
}

#[test]
fn a_win_offers_three_different_cards_and_carries_hp_over() {
    let cat = world();
    for seed in 0..50 {
        let mut run = Run::new(100);
        won(&mut run, &cat, seed);
        assert_eq!((run.hp, run.cleared, run.phase), (500, 1, Phase::Cards));
        let mut ids: Vec<u8> = run.offer.iter().map(|h| h.card.id()).collect();
        ids.sort_unstable();
        ids.dedup();
        assert_eq!(ids.len(), OFFER);
        assert!(run.offer.iter().all(|h| h.level == 1));
        refused(run.check_enter(), TrialError::WrongStep);
    }
}

#[test]
fn picking_a_held_card_upgrades_it_and_a_full_hand_needs_a_drop() {
    let cat = world();
    let r = &cat.trials;
    let held = |card, level| Held { card, level };
    let mut run = Run::new(100);
    run.phase = Phase::Cards;
    run.hand = vec![
        held(Card::Chain, 1),
        held(Card::Vigor, 1),
        held(Card::Breaker, 1),
    ];
    run.offer = vec![held(Card::Chain, 2), held(Card::Nourish, 1)];
    refused(run.pick(r, Some(2), None), TrialError::NoSuchCard);
    refused(run.pick(r, Some(1), None), TrialError::HandFull);
    refused(run.pick(r, Some(1), Some(3)), TrialError::HandFull);
    assert_eq!(run.phase, Phase::Cards, "bị từ chối thì vẫn còn chọn");
    let mut up = run.clone();
    up.pick(r, Some(0), None).unwrap();
    assert_eq!(up.hand[0], held(Card::Chain, 2));
    run.pick(r, Some(1), Some(1)).unwrap();
    assert_eq!(run.hand[1], held(Card::Nourish, 1));
    assert_eq!((run.phase, run.offer.len()), (Phase::Ready, 0));
}

#[test]
fn a_full_level_card_is_never_offered_again() {
    let cat = world();
    for seed in 0..50 {
        let mut run = Run::new(100);
        run.hand = vec![Held {
            card: Card::Chain,
            level: 2,
        }];
        won(&mut run, &cat, seed);
        assert!(run.offer.iter().all(|h| h.card != Card::Chain));
    }
}

#[test]
fn camp_heals_or_risks_and_a_risky_win_offers_level_two() {
    let cat = world();
    let mut run = Run::new(100);
    run.cleared = 2;
    won(&mut run, &cat, 1);
    refused(run.camp(&cat.trials, false), TrialError::WrongStep);
    run.pick(&cat.trials, None, None).unwrap();
    assert_eq!(run.phase, Phase::Camp);
    let mut rested = run.clone();
    rested.camp(&cat.trials, false).unwrap();
    assert_eq!((rested.hp, rested.risky), (800, false));
    run.camp(&cat.trials, true).unwrap();
    assert_eq!((run.hp, run.risky), (500, true));
    won(&mut run, &cat, 2);
    assert!(!run.risky, "chỉ một ải");
    assert!(run.offer.iter().all(|h| h.level == 2));
}

#[test]
fn nourish_heals_after_a_gate_and_the_last_gate_ends_the_run() {
    let cat = world();
    let mut run = Run::new(100);
    run.hand.push(Held {
        card: Card::Nourish,
        level: 1,
    });
    won(&mut run, &cat, 1);
    assert_eq!(run.hp, 750);
    run.cleared = cat.trials.gates.len() - 1;
    won(&mut run, &cat, 1);
    assert_eq!(run.phase, Phase::Won);
    assert!(run.over() && run.offer.is_empty());
    let mut lost = Run::new(100);
    lost.lost();
    assert!(lost.over());
}

#[test]
fn card_ids_are_fixed() {
    let ids: Vec<u8> = Card::all().map(Card::id).collect();
    assert_eq!(ids, [1, 2, 3, 4, 5, 6]);
}
