use super::config::{CLAWS, STOLEN_MAX, WALLS, WALL_BRICKS};
use super::*;
use crate::action::{GameError, Outcome};
use crate::battle::{BattleResult, MobAction, Side};
use crate::match3::{self, AiWeights, SIZE};
use crate::model::Player;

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

fn new_run() -> Run {
    Run::new(100, crate::common::Date::from_days(0), 1)
}

fn start_battle(cat: &Catalog, run: &Run) -> Battle {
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

/// Phá `n` viên ở hàng trên cùng, không cột nào.
fn cleared(kind: Gem, n: u32) -> match3::Outcome {
    let mut o = match3::Outcome::default();
    o.cleared[kind.index()] = n;
    o.rows[0][kind.index()] = n;
    o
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
    assert_eq!(cat.trials.gates.len(), 12);
    assert_eq!(cat.trials.gates[11].level, 200);
    assert!(
        !Catalog::builtin().trials.on(),
        "phát hành với công tắc tắt"
    );
}

/// Bản sửa `npcs` bỏ mất dòng vào: bật lên thì báo (không ai vào được), còn tắt thì không chặn máy chủ khởi động.
#[test]
fn opening_needs_the_npc_row() {
    let mut cat = world();
    assert!(cat.trials.enabled);
    let npc = cat.trials.npc;
    let label = cat.trials.label.clone();
    let n = cat.npcs.iter_mut().find(|n| n.id == npc).unwrap();
    n.menu.retain(|r| r.label != label);
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert_eq!(out.len(), 1, "{out:?}");
    assert!(out[0].contains("không có dòng"), "{out:?}");

    cat.trials.enabled = false;
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(out.is_empty(), "{out:?}");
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
    r.gates[2].level = 0;
    r.open_percent = 300;
    r.cards.fire_attack = u32::MAX;
    r.cards.last_stand_below = 101;
    r.camps = vec![3, 3];
    r.gates[0].name = " ".into();
    r.gates[0].blow.swap = Some(Swap {
        left: r.charge_turns,
        guard: Gem::Heart,
        counter: Gem::Star,
    });
    let mut out = Vec::new();
    problems(&cat, &mut out);
    // `fire_attack` báo ba lần: quá trần, bậc II và bậc III quá 100%.
    assert_eq!(out.len(), 9, "{out:?}");

    let mut cat = world();
    let r = &mut cat.trials;
    (r.card_every, r.spin_percent) = (0, 101);
    (r.cards.thrift, r.cards.fire_board) = (60, 10);
    r.cards.riposte = 30;
    let mut out = Vec::new();
    problems(&cat, &mut out);
    // Tiết Khí 60%: bậc II 90%, bậc III 120%. Phản Kích 30%: bậc II 45%, bậc III 60%.
    assert_eq!(out.len(), 5, "{out:?}");

    // Lên bậc không được làm thẻ yếu đi.
    for (two, three, bad) in [(100, 100, 0), (90, 200, 1), (150, 120, 1)] {
        let mut cat = world();
        let c = &mut cat.trials.cards;
        (c.level2_percent, c.level3_percent) = (two, three);
        let mut out = Vec::new();
        problems(&cat, &mut out);
        assert_eq!(out.len(), bad, "{two} {three} {out:?}");
    }
}

#[test]
fn the_charge_runs_four_player_turns_then_the_blow_replaces_the_mob_turn() {
    let cat = world();
    let mut b = start_battle(&cat, &new_run());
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
        let mut t = Trial::new(r, 0, &[], 1000);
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
    let mut b = start_battle(&cat, &new_run());
    b.effects.push(crate::battle::Effect {
        side: Side::Player,
        skill: 1002,
        stat: crate::data::BuffStat::Attack,
        amount: 1,
        left: 9,
    });
    let need = trial(&mut b).counter_need;
    trial(&mut b).charge.as_mut().unwrap().counter_have = need - 1;
    let kind = cat.trials.gates[0].blow.counter;
    trial(&mut b).tally(&cleared(kind, 1));
    let t = trial(&mut b);
    assert!(t.stunned && t.open && t.charge.is_none());
    assert_eq!(t.take_event(), Event::Countered);
    assert_eq!(t.damage_percent(1, 1, false, false), 200);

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
    let mut b = start_battle(&cat, &new_run());
    let kind = cat.trials.gates[0].blow.counter;
    trial(&mut b).tally(&cleared(kind, 20));
    b.skip();
    assert_eq!(b.turn, Side::Mob);
    assert!(trial(&mut b).stunned && trial(&mut b).open);
}

#[test]
fn a_timed_out_turn_still_runs_the_charge_down() {
    let cat = world();
    let mut b = start_battle(&cat, &new_run());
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
fn a_swap_changes_both_kinds_midway_and_keeps_the_counts() {
    let mut cat = world();
    let (gate, s) = (
        0,
        Swap {
            left: 2,
            guard: Gem::Heart,
            counter: Gem::Drop,
        },
    );
    cat.trials.gates[gate].blow.swap = Some(s);
    let blow = &cat.trials.gates[gate].blow;
    let mut t = Trial::new(&cat.trials, gate, &[], 1000);
    t.tally(&cleared(blow.guard, 2));
    t.tally(&cleared(blow.counter, 1));
    while t.charge.unwrap().left > s.left {
        assert_eq!(t.swap_left(), s.left);
        assert_eq!(t.charge.unwrap().guard, blow.guard);
        assert_eq!(t.pass_turn(), Pass::Normal);
    }
    let c = t.charge.unwrap();
    assert_eq!((c.guard, c.counter), (s.guard, s.counter));
    assert_eq!((c.guard_have, c.counter_have), (2, 1));
    assert_eq!(t.swap_left(), 0, "đổi rồi");
}

#[test]
fn a_new_charge_starts_after_the_rest() {
    let cat = world();
    let mut t = Trial::new(&cat.trials, 0, &[], 1000);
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
    let mut cat = world();
    cat.trials.cards.damage_cap = 50;
    let held = |card, level| Held { card, level };
    let mut t = Trial::new(
        &cat.trials,
        0,
        &[held(Card::Chain, 2), held(Card::LastStand, 2)],
        1000,
    );
    assert_eq!(t.damage_percent(100, 100, false, false), 100);
    assert_eq!(t.damage_percent(100, 100, true, false), 130);
    assert_eq!(
        t.damage_percent(29, 100, true, false),
        150,
        "30 + 60 chặn ở 50"
    );
    assert_eq!(
        t.damage_percent(40, 100, false, false),
        100,
        "đúng 40% thì chưa"
    );
    t.open = true;
    assert_eq!(t.damage_percent(29, 100, true, false), 300);
    t.open = false;
}

#[test]
fn a_fight_starts_from_the_run() {
    let mut cat = world();
    cat.trials.gates[0].enraged = true;
    let mut run = new_run();
    run.hp = 400;
    run.revived = true;
    run.hand.push(Held {
        card: Card::Vigor,
        level: 1,
    });
    let b = start_battle(&cat, &run);
    assert_eq!(b.player.hp, 400_000);
    assert_eq!(b.player.mp, cat.trials.cards.vigor);
    assert!(b.player.revived, "cánh chỉ hồi sinh một lần cả lượt leo");
    assert_eq!(b.mob.rage, cat.battle.rage_full);
    run.risky = true;
    let risky = start_battle(&cat, &run);
    let more = |a: u32, b: u32| (a as f64 / b as f64 - 1.25).abs() < 0.01;
    assert!(more(risky.mob.max_hp, b.mob.max_hp));
    assert!(more(risky.mob.attack, b.mob.attack));
}

#[test]
fn the_blow_can_end_the_fight() {
    let cat = world();
    let mut run = new_run();
    run.hp = 100;
    let mut b = start_battle(&cat, &run);
    trial(&mut b).charge.as_mut().unwrap().left = 0;
    b.turn = Side::Mob;
    b.mob_turn(&AiWeights::default(), &[], &cat.battle).unwrap();
    assert_eq!((b.player.hp, b.result), (0, Some(BattleResult::Lost)));
}

/// Trạng thái ải không được đụng vào trận thường: cùng hạt giống thì viên rơi, sát thương y như khi trạng thái đó đứng yên.
#[test]
fn a_plain_battle_draws_the_same_numbers() {
    let cat = world();
    let run = new_run();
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
        let mut run = new_run();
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
    let mut run = new_run();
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
        let mut run = new_run();
        run.hand = vec![Held {
            card: Card::Chain,
            level: LEVEL_MAX,
        }];
        won(&mut run, &cat, seed);
        assert!(run.offer.iter().all(|h| h.card != Card::Chain));
    }
}

#[test]
fn camp_heals_or_risks_and_a_risky_win_offers_level_two() {
    let cat = world();
    let mut run = new_run();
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
    assert!(!run.risky, "chỉ một tầng");
    assert!(run.offer.iter().all(|h| h.level == 2));
}

#[test]
fn nourish_heals_after_a_gate_and_the_last_gate_ends_the_run() {
    let cat = world();
    let mut run = new_run();
    run.hand.push(Held {
        card: Card::Nourish,
        level: 1,
    });
    won(&mut run, &cat, 1);
    assert_eq!(run.hp, 650);
    run.cleared = cat.trials.gates.len() - 1;
    won(&mut run, &cat, 1);
    assert_eq!(run.phase, Phase::Won);
    assert!(run.over() && run.offer.is_empty());
    let mut lost = new_run();
    lost.finish(End::Lost);
    assert!(lost.over());
}

#[test]
fn card_ids_are_fixed() {
    let ids: Vec<u8> = Card::all().map(Card::id).collect();
    assert_eq!(ids, (1..=12).collect::<Vec<u8>>());
}

const DAY: u64 = 86_400_000;
const NOW: u64 = 1_700_000_000_000;

fn climber(level: u16) -> Player {
    Player {
        character: crate::model::Character {
            level,
            ..Default::default()
        },
        ..Default::default()
    }
}

fn synced(cat: &Catalog, p: &mut Player, now: u64) -> Vec<crate::action::Notice> {
    let mut out = Outcome::default();
    sync(cat, p, now, false, &mut out);
    out.notices.iter().cloned().collect()
}

/// Người chơi rời trận đang đánh lúc sứ quân còn `mob_hp` máu.
fn lose_connection(p: &mut Player, mob_hp: u32) {
    let started = p.welfare.trial.as_ref().unwrap().started;
    let left = Cut {
        mob_hp,
        revived: true,
    };
    cut(p, started, left);
}

/// Đánh xong ải kế.
fn fight(cat: &Catalog, p: &mut Player, win: bool, now: u64) -> bool {
    let started = enter(p, now).unwrap().started;
    let f = Fought {
        started,
        won: win,
        hp: 800,
        max_hp: 1000,
        mob_hp: 70,
        revived: false,
        count: Count {
            guarded: 1,
            ..Count::default()
        },
    };
    let done = fought(cat, p, f, &mut Rng::new(3), now);
    let run = p.welfare.trial.as_mut().unwrap();
    if run.phase == Phase::Cards {
        run.pick(&cat.trials, Some(0), None)
            .or_else(|_| run.pick(&cat.trials, Some(0), Some(0)))
            .unwrap();
    }
    if run.phase == Phase::Camp {
        run.camp(&cat.trials, false).unwrap();
    }
    done
}

/// Quà lượt leo đang giữ.
fn gifts(p: &Player) -> Vec<(u32, u32)> {
    let run = p.welfare.trial.as_ref().unwrap();
    run.gifts
        .iter()
        .map(|g| (g.item.item, g.item.qty as u32))
        .collect()
}

fn claimed(cat: &Catalog, p: &mut Player, now: u64) -> Result<(), GameError> {
    claim(cat, p, now, &mut Outcome::default())
}

/// Ải nào cũng chỉ ra một món, để biết trước quà.
fn sure_gifts(cat: &mut Catalog) {
    cat.trials.gifts = vec![GiftBand {
        from: 1,
        to: u16::MAX,
        rows: (1..=12)
            .map(|gate| GiftRow {
                gate,
                picks: vec![crate::boss::PrizePick {
                    item: 410 + gate as u32,
                    min: 1,
                    max: 1,
                    weight: 1,
                    locked: true,
                    lock_rate: None,
                }],
            })
            .collect(),
    }];
}

fn items(gates: std::ops::RangeInclusive<u32>) -> Vec<(u32, u32)> {
    gates.map(|g| (410 + g, 1)).collect()
}

#[test]
fn the_gifts_of_a_stopped_run_are_claimed_once_on_the_same_day() {
    let mut cat = world();
    sure_gifts(&mut cat);
    let mut p = climber(120);
    refused(claimed(&cat, &mut p, NOW), TrialError::NoGifts);
    start(&mut p, NOW).unwrap();
    refused(start(&mut p, NOW), TrialError::AlreadyRunning);
    for _ in 0..5 {
        assert!(fight(&cat, &mut p, true, NOW));
        refused(claimed(&cat, &mut p, NOW), TrialError::NoGifts);
    }
    give_up(&cat, &mut p).unwrap();
    let run = p.welfare.trial.clone().unwrap();
    assert_eq!((run.end, run.cleared), (Some(End::Quit), 5));
    assert_eq!(run.count.guarded, 5);
    assert_eq!(gifts(&p), items(1..=5));
    assert!(p.bag.is_empty() && p.outbox.is_empty(), "chờ bấm nhận");

    let mut full = p.clone();
    full.bag = (0..crate::items::capacity(&p.character))
        .map(|slot| crate::model::BagItem {
            slot,
            item_id: 5,
            qty: 1,
            ..Default::default()
        })
        .collect();
    assert_eq!(
        claimed(&cat, &mut full, NOW),
        Err(crate::action::CommonError::FullBag.into())
    );
    assert!(!full.welfare.trial.unwrap().claimed, "dọn túi rồi nhận sau");
    let mut late = p.clone();
    refused(claimed(&cat, &mut late, NOW + DAY), TrialError::NoGifts);

    claimed(&cat, &mut p, NOW).unwrap();
    let bag: Vec<(u32, u32)> = p.bag.iter().map(|b| (b.item_id, b.qty as u32)).collect();
    assert_eq!(bag, items(1..=5));
    refused(claimed(&cat, &mut p, NOW), TrialError::NoGifts);
    refused(start(&mut p, NOW + 1), TrialError::DoneToday);
    refused(enter(&mut p, NOW).map(|_| ()), TrialError::NoRun);
    // Mai leo tiếp được.
    synced(&cat, &mut p, NOW + DAY);
    start(&mut p, NOW + DAY).unwrap();
    assert_eq!(p.welfare.trial.as_ref().unwrap().cleared, 0);
}

#[test]
fn passing_every_gate_pays_them_all() {
    let mut cat = world();
    sure_gifts(&mut cat);
    // Cấp nào cũng leo được tới đỉnh, chỉ thua vì sứ quân mạnh.
    let top = cat.trials.gates.len() as u32;
    for level in [51, 200] {
        let mut p = climber(level);
        start(&mut p, NOW).unwrap();
        for gate in 1..=top {
            assert_eq!(p.welfare.trial.as_ref().unwrap().end, None, "tầng {gate}");
            fight(&cat, &mut p, true, NOW);
        }
        assert_eq!(p.welfare.trial.as_ref().unwrap().end, Some(End::Won));
        assert_eq!(gifts(&p), items(1..=top));
        refused(enter(&mut p, NOW).map(|_| ()), TrialError::NoRun);
    }
}

/// Sứ quân tầng 1 mang chiêu `trick`, không thẻ.
fn tricky(trick: Trick, trick_value: u32) -> (Catalog, Trial) {
    let mut cat = world();
    let b = &mut cat.trials.gates[0].blow;
    (b.trick, b.trick_value) = (trick, trick_value);
    let t = Trial::new(&cat.trials, 0, &[], 1000);
    (cat, t)
}

/// Trận tầng 1 với chiêu `trick`, người chơi 60/100 nội lực, sứ quân còn 1 máu.
fn tricky_battle(trick: Trick, trick_value: u32) -> (Catalog, Battle) {
    let (cat, _) = tricky(trick, trick_value);
    let mut b = start_battle(&cat, &new_run());
    (b.mob.hp, b.player.mp) = (1, 60);
    (cat, b)
}

/// Người chơi để trôi một lượt.
fn pass(b: &mut Battle) -> Event {
    b.turn = Side::Player;
    b.skip();
    trial(b).take_event()
}

#[test]
fn a_healing_mob_mends_every_turn_without_a_counter_piece() {
    let (cat, mut b) = tricky_battle(Trick::Heal, 8);
    let blow = &cat.trials.gates[0].blow;
    let part = (b.mob.max_hp * 8).div_ceil(100);
    trial(&mut b).tally(&cleared(blow.guard, 2));
    assert_eq!(pass(&mut b), Event::Mended);
    assert_eq!(b.mob.hp, 1 + part);
    trial(&mut b).tally(&cleared(blow.counter, 1));
    assert_eq!(pass(&mut b), Event::None);
    assert_eq!(b.mob.hp, 1 + part, "có ăn viên Phản thì không hồi");
    b.mob.hp = b.mob.max_hp;
    assert_eq!(pass(&mut b), Event::None, "đầy máu thì không có gì để báo");
    pass(&mut b);
    b.mob.hp = 1;
    b.mob_turn(&AiWeights::default(), &[], &cat.battle).unwrap();
    assert_eq!(b.mob.hp, 1, "đòn ra không hồi nữa");
}

#[test]
fn a_draining_mob_gives_the_mana_back_only_when_countered() {
    let (cat, mut b) = tricky_battle(Trick::Sap, 25);
    let o = cleared(cat.trials.gates[0].blow.counter, 20);
    for mp in [35, 10, 0] {
        assert_eq!(pass(&mut b), Event::Drained);
        assert_eq!(b.player.mp, mp);
    }
    assert_eq!(pass(&mut b), Event::None, "đã cạn");
    let mut lost = b.clone();
    lost.mob_turn(&AiWeights::default(), &[], &cat.battle)
        .unwrap();
    while trial(&mut lost).charge.is_none() {
        pass(&mut lost);
    }
    trial(&mut lost).tally(&o);
    assert_eq!(trial(&mut lost).count.countered, 1);
    assert_eq!(trial(&mut lost).take_refund(), 0, "đòn ra là mất hẳn");

    trial(&mut b).tally(&o);
    assert_eq!(trial(&mut b).take_refund(), 60);
    assert_eq!(trial(&mut b).take_refund(), 0);
}

#[test]
fn a_countering_move_refunds_the_mana_in_the_fight() {
    let (cat, mut b) = tricky_battle(Trick::Sap, 25);
    pass(&mut b);
    b.turn = Side::Player;
    let need = trial(&mut b).counter_need;
    trial(&mut b).charge.as_mut().unwrap().counter_have = need - 1;
    let c = match3::legal_moves(&b.board)
        .into_iter()
        .find_map(|m| {
            let mut c = b.clone();
            let t = c.play(Side::Player, m, &cat.battle).unwrap();
            (c.trial.as_ref().unwrap().count.countered > 0).then_some((c.player.mp, t.mana))
        })
        .expect("bàn này có nước phá viên Phản");
    assert_eq!(c.0, (35 + c.1 + 25).min(100));
}

#[test]
fn a_ward_only_holds_while_charging_and_an_open_mob_ignores_it() {
    let (_, mut t) = tricky(Trick::Ward, 60);
    assert_eq!(t.damage_percent(1, 1, false, false), 40);
    t.open = true;
    assert_eq!(t.damage_percent(1, 1, false, false), 200);
    t.open = false;
    t.charge = None;
    assert_eq!(t.damage_percent(1, 1, false, false), 100);
}

#[test]
fn a_rally_grows_with_every_turn_of_the_charge() {
    let (_, mut t) = tricky(Trick::Rally, 25);
    for want in [100, 125, 150, 175] {
        assert_eq!(t.mob_percent(), want);
        t.pass_turn();
    }
    t.charge.as_mut().unwrap().left = 0;
    t.strike().unwrap();
    assert_eq!(t.mob_percent(), 100);
}

#[test]
fn a_hurried_charge_gets_shorter_down_to_its_floor() {
    let (cat, mut t) = tricky(Trick::Hurry, 2);
    for want in [4, 3, 2, 2] {
        assert_eq!(t.charge.unwrap().total, want);
        t.charge.as_mut().unwrap().left = 0;
        t.strike().unwrap();
        for _ in 0..cat.trials.rest_turns {
            t.pass_turn();
        }
    }
}

#[test]
fn a_counter_can_backfire_and_win_the_fight() {
    let mut cat = world();
    let blow = &mut cat.trials.gates[0].blow;
    (blow.trick, blow.trick_value) = (Trick::Backfire, 12);
    let mut b = start_battle(&cat, &new_run());
    let need = trial(&mut b).counter_need;
    // Mọi loại viên đều đủ một viên cuối, nên nước nào phá trúng cũng Phản được.
    let blow = &cat.trials.gates[0].blow;
    trial(&mut b).charge.as_mut().unwrap().counter_have = need - 1;
    assert_eq!(trial(&mut b).clone().tally(&cleared(blow.counter, 1)), 12);
    assert_eq!(trial(&mut b).clone().tally(&cleared(blow.guard, 1)), 0);
    b.mob.hp = b.mob.max_hp * 12 / 100;
    let hit = match3::legal_moves(&b.board).into_iter().find_map(|m| {
        let mut c = b.clone();
        c.play(Side::Player, m, &cat.battle).unwrap();
        (c.trial.as_ref().unwrap().count.countered > 0).then_some(c)
    });
    let c = hit.expect("bàn này có nước phá viên Phản");
    assert_eq!((c.mob.hp, c.result), (0, Some(BattleResult::Won)));
}

#[test]
fn an_ebbing_tide_takes_a_piece_of_each_bar_every_turn() {
    let (_, mut t) = tricky(Trick::Ebb, 1);
    let c = t.charge.as_mut().unwrap();
    (c.guard_have, c.counter_have) = (2, 1);
    t.pass_turn();
    let c = t.charge.unwrap();
    assert_eq!((c.guard_have, c.counter_have), (1, 0));
    t.charge.as_mut().unwrap().left = 1;
    t.pass_turn();
    assert_eq!(t.charge.unwrap().guard_have, 1, "lượt cuối không tụt");
}

#[test]
fn a_crushing_blow_needs_the_whole_guard() {
    let (cat, t) = tricky(Trick::Crush, 0);
    let need = cat.trials.guard_need as u32;
    let full = cat.trials.gates[0].blow.percent * 100;
    for (have, want, event) in [(need - 1, full, Event::Hit), (need, 0, Event::Guarded)] {
        let mut t = t.clone();
        t.charge.as_mut().unwrap().guard_have = have;
        t.charge.as_mut().unwrap().left = 0;
        assert_eq!(t.strike().unwrap().per_10k, want);
        assert_eq!(t.take_event(), event);
    }
}

#[test]
fn an_opening_needs_fewer_pieces_for_the_counter() {
    let (cat, mut t) = tricky(Trick::Opening, 2);
    let base = cat.trials.counter_need as u32;
    assert_eq!(t.counter_need, base - 2);
    let counter = cat.trials.gates[0].blow.counter;
    t.tally(&cleared(counter, base - 3));
    assert!(!t.stunned);
    t.tally(&cleared(counter, 1));
    assert!(t.stunned);
}

#[test]
fn a_volley_hits_every_turn_without_a_guard_piece() {
    let (cat, mut t) = tricky(Trick::Volley, 6);
    let blow = &cat.trials.gates[0].blow;
    t.tally(&cleared(blow.guard, 1));
    t.pass_turn();
    assert_eq!((t.take_toll().arrow, t.take_event()), (0, Event::None));
    t.tally(&cleared(blow.counter, 1));
    t.pass_turn();
    assert_eq!((t.take_toll().arrow, t.take_event()), (6, Event::Arrow));
    assert_eq!(t.take_toll().arrow, 0, "chỉ bắn một lần");
    // Thanh Đỡ đầy thì hết bị bắn.
    t.charge.as_mut().unwrap().guard_have = t.guard_need;
    t.skipped();
    assert_eq!(t.take_toll().arrow, 0);
}

#[test]
fn an_arrow_costs_max_hp_but_never_kills() {
    let mut cat = world();
    let b = &mut cat.trials.gates[0].blow;
    (b.trick, b.trick_value) = (Trick::Volley, 6);
    let mut b = start_battle(&cat, &new_run());
    b.skip();
    assert_eq!(b.player.hp, 940_000);
    b.turn = Side::Player;
    b.player.hp = 5;
    b.skip();
    assert_eq!((b.player.hp, b.result), (1, None));
}

#[test]
fn a_decree_grows_with_every_sword_eaten_while_charging() {
    let (cat, mut t) = tricky(Trick::Decree, 4);
    let base = cat.trials.gates[0].blow.percent;
    t.tally(&cleared(Gem::Sword, 3));
    assert_eq!(t.percent(), base + 12);
    let mut most = t.clone();
    most.tally(&cleared(Gem::Sword, 60));
    assert_eq!(most.percent(), 100);
    t.charge.as_mut().unwrap().left = 0;
    assert_eq!(t.strike().unwrap().per_10k, (base + 12) * 100);
    assert_eq!(t.percent(), base, "lần tụ sau tính lại từ đầu");
}

#[test]
fn a_claw_steals_when_missed_and_gives_back_when_hit() {
    let (cat, mut t) = tricky(Trick::Steal, 25);
    let hit = |cells: u64| match3::Outcome {
        cells,
        ..Default::default()
    };
    let mut seen = std::collections::HashSet::new();
    for stolen in [25, 50, STOLEN_MAX] {
        let claw = t.zone();
        assert_eq!(claw.count_ones(), 4);
        assert!(seen.insert(claw), "mỗi lượt một chỗ khác");
        t.tally(&hit(!claw));
        assert_eq!(t.take_event(), Event::None);
        t.pass_turn();
        assert_eq!((t.stolen, t.take_event()), (stolen, Event::Stolen));
    }
    assert_eq!(
        (t.damage_percent(1, 1, false, false), t.mob_percent()),
        (40, 160)
    );
    t.tally(&hit(t.zone()));
    assert_eq!((t.stolen, t.zone()), (STOLEN_MAX - 25, 0));
    assert_eq!(t.take_event(), Event::Reclaimed);
    t.tally(&hit(u64::MAX));
    assert_eq!(t.stolen, STOLEN_MAX - 25, "mỗi lượt lấy lại một lần");
    t.pass_turn();
    assert_eq!(t.stolen, STOLEN_MAX - 25, "phá trúng thì không bị cướp");
    assert_eq!(t.zone(), 0, "đòn sắp ra thì hết vuốt");
    t.strike().unwrap();
    while t.charge.is_none() {
        t.pass_turn();
    }
    t.tally(&cleared(cat.trials.gates[0].blow.counter, 20));
    assert_eq!(
        (t.stolen, t.open),
        (STOLEN_MAX - 25, true),
        "Phản không lấy lại"
    );
}

#[test]
fn every_claw_lies_inside_the_board() {
    assert!(CLAWS.iter().all(|&(r, c)| r + 1 < SIZE && c + 1 < SIZE));
}

#[test]
fn a_cannon_counts_any_piece_in_the_aimed_columns() {
    let (_, mut t) = tricky(Trick::Cannon, 2);
    let aim = t.charge.unwrap().aim;
    let row: u64 = (0b11 << aim) * 0x0101_0101_0101_0101;
    assert_eq!(t.zone(), row);
    let mut o = cleared(Gem::Peach, 5);
    (o.cols[aim], o.cols[aim + 1]) = (2, 1);
    o.cols[(aim + 3) % 8] = 2;
    t.tally(&o);
    assert_eq!(t.charge.unwrap().guard_have, 3);
}

#[test]
fn pieces_under_water_count_for_nothing() {
    let (cat, mut t) = tricky(Trick::Tide, 1);
    let guard = cat.trials.gates[0].blow.guard;
    let r = &cat.trials;
    let needs = (r.guard_need as u32 - 2, r.counter_need as u32 - 2);
    assert_eq!((t.guard_need, t.counter_need), needs, "bàn hẹp dần");
    let mut o = cleared(guard, 5);
    (o.rows[0][guard.index()], o.rows[6][guard.index()]) = (2, 3);
    assert_eq!(t.zone(), 0xff << 56);
    assert_eq!(t.seen(&o).count(guard.piece()), 5, "mới ngập hàng cuối");
    t.pass_turn();
    assert_eq!(t.zone(), 0xffff << 48);
    assert_eq!(t.seen(&o).count(guard.piece()), 2);
    for _ in 0..2 {
        t.pass_turn();
    }
    assert_eq!(t.charge.unwrap().water, 4);
    t.charge = None;
    assert_eq!((t.zone(), t.seen(&o)), (0, o));
}

#[test]
fn water_takes_the_damage_of_the_move_too() {
    let mut cat = world();
    let b = &mut cat.trials.gates[0].blow;
    (b.trick, b.trick_value) = (Trick::Tide, 1);
    let mut b = start_battle(&cat, &new_run());
    b.player.attack = 100_000;
    b.mob.hp = u32::MAX;
    trial(&mut b).charge.as_mut().unwrap().water = 8;
    let m = plain_move(&b);
    let t = b.play(Side::Player, m, &cat.battle).unwrap();
    assert!(t.cleared.iter().sum::<u32>() > 0);
    assert_eq!((t.damage, t.heal, t.mana), (0, 0, 0));
}

#[test]
fn a_shift_is_a_tug_of_war_and_trades_the_halves_every_turn() {
    let (_, mut t) = tricky(Trick::Shift, 14);
    assert_eq!((t.guard_need, t.counter_need), (14, 21));
    const LEFT: u64 = 0x0f0f_0f0f_0f0f_0f0f;
    let mut o = match3::Outcome::default();
    (o.cols[1], o.cols[6]) = (2, 7);
    // Mỗi bên thêm phần hơn của nửa mình, bớt phần kém, không xuống dưới 0.
    for (zone, guard, counter) in [(LEFT, 0, 5), (!LEFT, 5, 0), (LEFT, 0, 5)] {
        assert_eq!(t.zone(), zone);
        t.tally(&o);
        let c = t.charge.unwrap();
        assert_eq!((c.guard_have, c.counter_have), (guard, counter));
        t.pass_turn();
    }
    t.pass_turn();
    assert_eq!(t.zone(), !LEFT, "đòn ra ngay sau đó");
    t.strike().unwrap();
    while t.charge.is_none() {
        t.pass_turn();
    }
    assert_eq!(t.zone(), !LEFT, "lần tụ sau bắt đầu ở nửa kia");
}

#[test]
fn a_wall_falls_brick_by_brick_and_only_blocks_while_it_stands() {
    let (cat, mut t) = tricky(Trick::Wall, 70);
    assert_eq!(t.damage_percent(1, 1, false, false), 30);
    let bricks = t.zone();
    assert_eq!(bricks, WALLS[0]);
    t.tally(&cleared(cat.trials.gates[0].blow.counter, 20));
    assert_eq!(t.charge.unwrap().counter_have, 0, "không đếm viên");
    let hit = |cells: u64| match3::Outcome {
        cells,
        ..Default::default()
    };
    let first = 1 << bricks.trailing_zeros();
    t.tally(&hit(first | !bricks));
    assert_eq!(t.zone(), bricks & !first);
    t.tally(&hit(first));
    assert_eq!(t.charge.unwrap().counter_have, 1, "gạch vỡ rồi thì thôi");
    t.charge.as_mut().unwrap().left = 0;
    t.strike().unwrap();
    assert_eq!(t.zone(), 0);
    while t.charge.is_none() {
        t.pass_turn();
    }
    assert_eq!(t.zone(), bricks & !first, "không mọc lại");
    assert_eq!(t.charge.unwrap().counter_have, 1);
    t.tally(&hit(bricks));
    assert!(t.stunned && t.open);
    assert_eq!(t.damage_percent(1, 1, false, false), 200);
    while t.charge.is_none() {
        t.pass_turn();
    }
    assert_eq!((t.zone(), t.charge.unwrap().counter_have), (WALLS[1], 0));
}

#[test]
fn the_breaker_card_takes_pieces_off_the_counter_down_to_half() {
    let mut cat = world();
    let needs = |cat: &Catalog, level| {
        let card = Held {
            card: Card::Breaker,
            level,
        };
        Trial::new(&cat.trials, 0, &[card], 1000)
    };
    cat.trials.gates[0].blow.trick = Trick::None;
    cat.trials.gates[0].blow.trick_value = 0;
    for (base, want) in [(8, [7, 6, 5]), (6, [5, 4, 3]), (4, [3, 2, 2]), (1, [1; 3])] {
        cat.trials.gates[0].counter_need = Some(base);
        for (level, want) in (1..).zip(want) {
            assert_eq!(needs(&cat, level).counter_need, want, "{base} bậc {level}");
        }
    }
    let b = &mut cat.trials.gates[0].blow;
    (b.trick, b.trick_value) = (Trick::Wall, 60);
    for (level, bricks) in [(1, 3), (2, 2), (3, 2)] {
        let mut t = needs(&cat, level);
        for wall in &WALLS[..2] {
            while t.charge.is_none() {
                t.pass_turn();
            }
            assert_eq!(t.zone() & !wall, 0);
            assert_eq!((t.zone().count_ones(), t.counter_need), (bricks, bricks));
            t.tally(&match3::Outcome {
                cells: t.zone(),
                ..Default::default()
            });
            assert!(t.stunned, "phá hết phần còn lại là Phản");
        }
    }
}

#[test]
fn every_wall_has_the_same_number_of_bricks() {
    assert!(WALLS.iter().all(|w| w.count_ones() == WALL_BRICKS));
}

#[test]
fn a_furious_mob_charges_one_turn_faster_and_says_so_once() {
    let mut cat = world();
    cat.trials.gates[0].fury = 30;
    let mut t = Trial::new(&cat.trials, 0, &[], 1000);
    t.watch(30, 100);
    assert!(!t.fury);
    t.watch(29, 100);
    assert_eq!(t.take_event(), Event::Fury);
    t.watch(1, 100);
    assert_eq!(t.take_event(), Event::None);
    t.charge.as_mut().unwrap().left = 0;
    t.strike().unwrap();
    while t.charge.is_none() {
        t.pass_turn();
    }
    assert_eq!(t.charge.unwrap().total, cat.trials.charge_turns - 1);
}

#[test]
fn every_floor_has_its_own_trick() {
    let cat = world();
    let mut seen = std::collections::HashSet::new();
    for g in &cat.trials.gates {
        let b = &g.blow;
        assert!(b.trick != Trick::None || b.swap.is_some(), "{}", g.name);
        assert!(seen.insert((b.trick.id(), b.swap.is_some())), "{}", g.name);
    }
}

#[test]
fn the_last_mob_uses_its_blows_in_turn() {
    let cat = world();
    let gate = cat.trials.gates.len() - 1;
    let mut t = Trial::new(&cat.trials, gate, &[], 1000);
    let names: Vec<String> = (0..4)
        .map(|_| {
            t.charge.as_mut().unwrap().left = 0;
            t.strike().unwrap();
            let name = t.blow().name.clone();
            for _ in 0..cat.trials.rest_turns {
                t.pass_turn();
            }
            name
        })
        .collect();
    assert_eq!(names[..3], ["Vương Kiếm", "Thiên Uy", "Định Quốc"]);
    assert_eq!(names[3], names[0]);
}

#[test]
fn a_gate_can_have_its_own_pace() {
    let mut cat = world();
    let g = &mut cat.trials.gates[1];
    g.blow.trick = Trick::None;
    g.blow.trick_value = 0;
    (g.charge_turns, g.rest_turns) = (Some(3), Some(1));
    (g.guard_need, g.counter_need) = (Some(9), Some(5));
    let own = Trial::new(&cat.trials, 1, &[], 1000);
    assert_eq!(own.charge.unwrap().total, 3);
    assert_eq!((own.guard_need, own.counter_need), (9, 5));
    // Ải không khai thì theo số chung.
    let r = &cat.trials;
    let common = Trial::new(r, 5, &[], 1000);
    assert_eq!(common.charge.unwrap().total, r.charge_turns);
    assert_eq!(common.guard_need, r.guard_need as u32);
    assert_eq!(r.pace(&r.gates[1]).rest_turns, 1);
}

#[test]
fn bad_tricks_and_levels_are_reported() {
    let bad = |f: fn(&mut TrialRules)| {
        let mut cat = world();
        f(&mut cat.trials);
        let mut out = Vec::new();
        problems(&cat, &mut out);
        out.len()
    };
    assert_eq!(bad(|r| r.gates[4].plus = 21), 1);
    assert_eq!(bad(|r| r.counter_need = 2), 1);
    assert_eq!(bad(|r| r.gates[1].blow.trick_value = 0), 1);
    assert_eq!(bad(|r| r.gates[1].charge_turns = Some(0)), 1);
    assert_eq!(bad(|r| r.gates[1].rest_turns = Some(21)), 1);
    assert_eq!(bad(|r| r.gates[1].element = 99), 1);
    assert_eq!(bad(|r| r.gates[1].name = "x".repeat(101)), 1);
    assert_eq!(bad(|r| r.gates[1].blow.name = "x".repeat(101)), 1);
    // Tụ nhanh dần tới 2 lượt thì đổi viên khi còn 2 lượt không bao giờ tới.
    let quick = |r: &mut TrialRules| {
        let b = &mut r.gates[1].blow;
        (b.trick, b.trick_value) = (Trick::Hurry, 2);
        b.swap = Some(Swap {
            left: 1,
            guard: b.counter,
            counter: b.guard,
        });
    };
    assert_eq!(bad(quick), 0);
    assert_eq!(
        bad(|r| {
            r.gates[1].blow.trick = Trick::Hurry;
            r.gates[1].blow.trick_value = 2;
            r.gates[1].blow.swap = Some(Swap {
                left: 2,
                guard: Gem::Sword,
                counter: Gem::Heart,
            });
        }),
        1
    );
    assert_eq!(bad(|r| r.gates[1].guard_need = Some(61)), 1);
    // Kiểm theo số riêng của ải, không theo số chung: sơ hở 2 viên, nổi giận cần 2 lượt.
    assert_eq!(bad(|r| r.gates[0].counter_need = Some(2)), 1);
    assert_eq!(bad(|r| r.gates[11].charge_turns = Some(1)), 1);
    assert_eq!(bad(|r| r.gates[1].blow.trick_value = 101), 1);
    assert_eq!(bad(|r| r.gates[11].more[0].skill = 9), 1);
    assert_eq!(
        bad(|r| {
            let b = r.gates[11].more[0].clone();
            r.gates[11].more = vec![b; 4];
        }),
        1
    );
}

#[test]
fn losing_offers_to_continue_against_the_same_mob_hp_then_costs_the_last_gift() {
    let mut cat = world();
    sure_gifts(&mut cat);
    let mut p = climber(120);
    p.character.kim = 25;
    start(&mut p, NOW).unwrap();
    for _ in 0..4 {
        fight(&cat, &mut p, true, NOW);
    }
    cat.trials.gates[4].continue_kim = 10;
    refused(resume(&cat, &mut p, 10, NOW), TrialError::WrongStep);
    for left in [2, 1] {
        assert!(fight(&cat, &mut p, false, NOW));
        let run = p.welfare.trial.as_ref().unwrap();
        assert_eq!(
            (run.phase, run.continues_left(&cat.trials)),
            (Phase::Fallen, left)
        );
        refused(enter(&mut p, NOW).map(|_| ()), TrialError::WrongStep);
        resume(&cat, &mut p, 10, NOW).unwrap();
        let run = p.welfare.trial.as_ref().unwrap();
        let b = start_battle(&cat, run);
        assert_eq!((b.player.hp, b.mob.hp), (b.player.max_hp, 70));
        assert!(b.mob.max_hp > 70);
    }
    assert_eq!(p.character.kim, 5);
    // Hết lần đánh tiếp: thua là hết lượt, mất quà ải 4.
    fight(&cat, &mut p, false, NOW);
    let run = p.welfare.trial.as_ref().unwrap();
    assert_eq!((run.end, run.kim), (Some(End::Lost), 20));
    assert_eq!(gifts(&p), items(1..=3));
}

#[test]
fn passing_a_gate_brings_a_fresh_mob_and_fresh_continues() {
    let cat = world();
    let mut p = climber(120);
    p.character.kim = 1000;
    start(&mut p, NOW).unwrap();
    fight(&cat, &mut p, false, NOW);
    resume(&cat, &mut p, 10, NOW).unwrap();
    fight(&cat, &mut p, true, NOW);
    let run = p.welfare.trial.as_ref().unwrap();
    assert_eq!((run.mob_hp, run.continues), (None, 0));
}

#[test]
fn without_the_kim_nothing_changes_and_giving_up_there_counts_as_a_loss() {
    let mut cat = world();
    sure_gifts(&mut cat);
    let mut p = climber(120);
    start(&mut p, NOW).unwrap();
    for _ in 0..3 {
        fight(&cat, &mut p, true, NOW);
    }
    fight(&cat, &mut p, false, NOW);
    let mut poor = p.clone();
    let price = cat.trials.gates[3].continue_kim;
    assert_eq!(
        resume(&cat, &mut poor, price, NOW),
        Err(crate::action::CommonError::NoMoney {
            currency: crate::wallet::Currency::Kim
        }
        .into())
    );
    give_up(&cat, &mut p).unwrap();
    assert_eq!(p.welfare.trial.as_ref().unwrap().end, Some(End::Lost));
    assert_eq!(gifts(&p), items(1..=2));
}

#[test]
fn the_first_gift_is_never_lost() {
    let mut cat = world();
    sure_gifts(&mut cat);
    cat.trials.gates[1].continues = 0;
    let mut p = climber(120);
    start(&mut p, NOW).unwrap();
    fight(&cat, &mut p, true, NOW);
    fight(&cat, &mut p, false, NOW);
    assert_eq!(p.welfare.trial.as_ref().unwrap().end, Some(End::Lost));
    assert_eq!(gifts(&p), items(1..=1));
}

#[test]
fn each_gate_gives_one_of_its_picks_by_weight() {
    let mut cat = world();
    let row = &mut cat.trials.gifts[1].rows[0];
    row.picks.truncate(2);
    (row.picks[0].weight, row.picks[1].weight) = (3, 1);
    let (a, n) = (row.picks[0].item, row.picks[0].min);
    let mut first = 0;
    for seed in 0..2000 {
        let mut run = Run::new(120, crate::common::Date::from_days(0), 1);
        won(&mut run, &cat, seed);
        assert_eq!(run.gifts.len(), 1);
        first += (run.gifts[0].item.item == a && run.gifts[0].item.qty as u64 == n) as u32;
    }
    assert!((1400..1600).contains(&first), "{first}");
}

#[test]
fn an_unfinished_run_is_settled_on_the_next_day() {
    let mut cat = world();
    sure_gifts(&mut cat);
    let mut p = climber(60);
    start(&mut p, NOW).unwrap();
    fight(&cat, &mut p, true, NOW);
    fight(&cat, &mut p, true, NOW);
    synced(&cat, &mut p, NOW + DAY);
    let run = p.welfare.trial.as_ref().unwrap();
    assert_eq!(run.end, Some(End::Day));
    refused(claimed(&cat, &mut p, NOW + DAY), TrialError::NoGifts);
    assert!(today(&p, NOW + DAY).is_none());

    // Trận bắt đầu trước 0 giờ đánh xong thì vẫn tính ải đó, rồi hết lượt.
    let mut p = climber(60);
    start(&mut p, NOW).unwrap();
    fight(&cat, &mut p, true, NOW);
    let started = enter(&mut p, NOW).unwrap().started;
    let f = Fought {
        started,
        won: true,
        hp: 1,
        max_hp: 1,
        mob_hp: 0,
        revived: false,
        count: Count::default(),
    };
    assert!(fought(&cat, &mut p, f, &mut Rng::new(1), NOW + DAY,));
    let run = p.welfare.trial.as_ref().unwrap();
    assert_eq!((run.end, run.cleared), (Some(End::Day), 2));
}

#[test]
fn a_dropped_fight_is_replayed_once_and_the_second_one_counts_as_a_loss() {
    let cat = world();
    let mut p = climber(60);
    start(&mut p, NOW).unwrap();
    enter(&mut p, NOW).unwrap();
    // Trận còn đang chạy trên kết nối này: để yên.
    let mut out = Outcome::default();
    sync(&cat, &mut p, NOW, true, &mut out);
    assert!(p.welfare.trial.as_ref().unwrap().fighting);

    lose_connection(&mut p, 40);
    assert_eq!(
        synced(&cat, &mut p, NOW),
        [crate::action::Notice::from(TrialNotice::Replay { left: 0 })]
    );
    let run = p.welfare.trial.as_ref().unwrap();
    assert_eq!((run.fighting, run.hp, run.over()), (false, FULL, false));
    // Đánh lại từ đầu thì sứ quân cũng đầy máu; cánh đã hồi sinh rồi thì thôi.
    assert_eq!((run.mob_hp, run.revived), (None, true));
    assert!(synced(&cat, &mut p, NOW).is_empty(), "chỉ báo một lần");
    enter(&mut p, NOW).unwrap();
    lose_connection(&mut p, 40);
    assert_eq!(
        synced(&cat, &mut p, NOW),
        [crate::action::Notice::from(TrialNotice::Dropped)]
    );
    let run = p.welfare.trial.as_ref().unwrap();
    assert_eq!((run.phase, run.mob_hp), (Phase::Fallen, Some(40)));
    // Không cho đánh tiếp thì hết lượt.
    let mut cat = cat;
    cat.trials.gates[0].continues = 0;
    let run = p.welfare.trial.as_mut().unwrap();
    (run.phase, run.fighting) = (Phase::Ready, true);
    lose_connection(&mut p, 40);
    synced(&cat, &mut p, NOW);
    assert_eq!(p.welfare.trial.as_ref().unwrap().end, Some(End::Dropped));
}

/// Server tắt giữa trận: không tốn lần đánh lại, lần đánh tiếp vừa trả Kim vẫn còn, dừng thì đủ quà.
#[test]
fn a_fight_lost_by_the_server_costs_the_player_nothing() {
    let mut cat = world();
    sure_gifts(&mut cat);
    let mut p = climber(120);
    p.character.kim = 10;
    start(&mut p, NOW).unwrap();
    for _ in 0..2 {
        fight(&cat, &mut p, true, NOW);
    }
    fight(&cat, &mut p, false, NOW);
    p.welfare.trial.as_mut().unwrap().replays = 1;
    resume(&cat, &mut p, 10, NOW).unwrap();
    enter(&mut p, NOW).unwrap();
    assert_eq!(
        synced(&cat, &mut p, NOW),
        [crate::action::Notice::from(TrialNotice::Replay { left: 0 })]
    );
    let run = p.welfare.trial.as_ref().unwrap();
    assert_eq!((run.phase, run.hp), (Phase::Ready, FULL));
    assert_eq!((run.replays, run.mob_hp), (1, Some(70)));
    give_up(&cat, &mut p).unwrap();
    assert_eq!(gifts(&p), items(1..=2));
}

#[test]
fn only_the_agreed_price_is_paid_and_only_on_the_same_day() {
    let mut cat = world();
    let mut p = climber(120);
    p.character.kim = 1000;
    start(&mut p, NOW).unwrap();
    fight(&cat, &mut p, false, NOW);
    cat.trials.gates[0].continue_kim = 500;
    refused(resume(&cat, &mut p, 10, NOW), TrialError::PriceChanged);
    refused(resume(&cat, &mut p, 500, NOW + DAY), TrialError::NoRun);
    assert_eq!(p.character.kim, 1000);
    resume(&cat, &mut p, 500, NOW).unwrap();
    refused(enter(&mut p, NOW + DAY).map(|_| ()), TrialError::NoRun);
}

/// Quản trị tắt chế độ hay nâng cấp vào lúc đang chờ đánh tiếp: không còn cách đánh nên dừng không phải là thua.
#[test]
fn stopping_a_closed_mode_keeps_every_gift() {
    let mut cat = world();
    sure_gifts(&mut cat);
    let mut p = climber(120);
    start(&mut p, NOW).unwrap();
    for _ in 0..3 {
        fight(&cat, &mut p, true, NOW);
    }
    fight(&cat, &mut p, false, NOW);
    let min_level = cat.trials.min_level;
    for (on, level) in [(false, min_level), (true, 121)] {
        (cat.trials.enabled, cat.trials.min_level) = (on, level);
        let mut p = p.clone();
        give_up(&cat, &mut p).unwrap();
        assert_eq!(p.welfare.trial.as_ref().unwrap().end, Some(End::Quit));
        assert_eq!(gifts(&p), items(1..=3));
    }
    (cat.trials.enabled, cat.trials.min_level) = (true, min_level);
    give_up(&cat, &mut p).unwrap();
    assert_eq!(gifts(&p), items(1..=2));
}

/// Đánh tiếp với sứ quân đã dưới mốc nổi giận: lần tụ đầu đã nhanh hơn một lượt.
#[test]
fn a_mob_met_below_its_fury_mark_is_angry_from_the_first_charge() {
    let cat = world();
    let gate = cat.trials.gates.iter().position(|g| g.fury > 0).unwrap();
    let turns = cat.trials.pace(&cat.trials.gates[gate]).charge_turns;
    let left = |hp: u32| {
        let mut t = Trial::new(&cat.trials, gate, &[], 1000);
        t.meet(hp, 100);
        (t.fury, t.charge.unwrap().left)
    };
    assert_eq!(left(100), (false, turns));
    assert_eq!(left(1), (true, turns - 1));
}

#[test]
fn stopping_after_a_dropped_fight_counts_as_a_loss_until_it_is_fought_again() {
    let cat = world();
    let after = |replayed: bool| {
        let mut p = climber(200);
        start(&mut p, NOW).unwrap();
        let mut rng = Rng::new(3);
        for _ in 0..2 {
            let run = p.welfare.trial.as_mut().unwrap();
            run.won(&cat.trials, 1, 1, false, &mut rng);
            if run.phase == Phase::Cards {
                run.pick(&cat.trials, None, None).unwrap();
            }
        }
        enter(&mut p, NOW).unwrap();
        lose_connection(&mut p, 40);
        synced(&cat, &mut p, NOW);
        if replayed {
            let run = p.welfare.trial.as_mut().unwrap();
            run.won(&cat.trials, 1, 1, false, &mut rng);
        }
        give_up(&cat, &mut p).unwrap();
        let run = p.welfare.trial.unwrap();
        (run.end, run.gifts.len())
    };
    assert_eq!(after(false), (Some(End::Dropped), 1));
    assert_eq!(after(true), (Some(End::Quit), 3));
}

#[test]
fn leaving_takes_the_gifts_at_once_unless_the_bag_is_full() {
    let mut cat = world();
    sure_gifts(&mut cat);
    let mut p = climber(120);
    start(&mut p, NOW).unwrap();
    let mut out = Outcome::default();
    let mut empty = p.clone();
    leave(&cat, &mut empty, NOW, &mut out).unwrap();
    assert!(empty.welfare.trial.unwrap().over() && empty.bag.is_empty());
    assert!(!out.bag_changed, "chưa qua ải nào thì chỉ dừng");

    for _ in 0..3 {
        assert!(fight(&cat, &mut p, true, NOW));
    }
    let mut full = p.clone();
    full.bag = (0..crate::items::capacity(&p.character))
        .map(|slot| crate::model::BagItem {
            slot,
            item_id: 5,
            qty: 1,
            ..Default::default()
        })
        .collect();
    assert_eq!(
        leave(&cat, &mut full, NOW, &mut out),
        Err(crate::action::CommonError::FullBag.into())
    );
    leave(&cat, &mut p, NOW, &mut out).unwrap();
    let bag: Vec<(u32, u32)> = p.bag.iter().map(|b| (b.item_id, b.qty as u32)).collect();
    assert_eq!(bag, items(1..=3));
    assert!(out.bag_changed && p.welfare.trial.as_ref().unwrap().claimed);
    refused(claimed(&cat, &mut p, NOW), TrialError::NoGifts);
}

#[test]
fn a_reset_run_ignores_the_old_fight() {
    let cat = world();
    let mut p = climber(200);
    start(&mut p, NOW).unwrap();
    give_up(&cat, &mut p).unwrap();

    // Quản trị đặt lại giữa trận: trận cũ không tính cho lượt mới.
    p.welfare.trial = None;
    start(&mut p, NOW + 5).unwrap();
    enter(&mut p, NOW).unwrap();
    let old = Fought {
        started: NOW,
        won: true,
        hp: 1,
        max_hp: 1,
        mob_hp: 0,
        revived: false,
        count: Count::default(),
    };
    assert!(!fought(&cat, &mut p, old, &mut Rng::new(1), NOW,));
    assert_eq!(p.welfare.trial.as_ref().unwrap().cleared, 0);
}

#[test]
fn a_run_survives_json() {
    let cat = world();
    let mut p = climber(60);
    start(&mut p, NOW).unwrap();
    fight(&cat, &mut p, true, NOW);
    let run = p.welfare.trial.unwrap();
    let text = serde_json::to_string(&run).unwrap();
    assert_eq!(serde_json::from_str::<Run>(&text).unwrap(), run);
}

#[test]
fn bad_gifts_are_reported() {
    let bad = |f: fn(&mut TrialRules)| {
        let mut cat = world();
        // Kiểm cả lúc tắt: bật lên là chạy được.
        cat.trials.enabled = false;
        f(&mut cat.trials);
        let mut out = Vec::new();
        problems(&cat, &mut out);
        out.join("; ")
    };
    assert_eq!(bad(|_| ()), "");
    assert!(bad(|r| r.gifts[1].from = 50).contains("không chồng nhau"));
    assert!(bad(|r| r.gifts[0].rows[0].gate = 13).contains("trong 1–12"));
    assert!(bad(|r| r.gifts[0].rows[0].picks[0].item = 999_999).contains("không có"));
    assert!(bad(|r| r.gifts[0].rows[0].picks[0].item = 40).contains("chỉ phát vật phẩm"));
    assert!(bad(|r| r.gifts[0].rows[0].picks.clear()).contains("cần từ 1 tới"));
    assert!(bad(|r| r.gifts[0].rows[0].picks[0].min = 0).contains("số lượng cần"));
    assert!(bad(|r| r.gates[0].continue_kim = 0).contains("Kim mỗi lần"));
    assert!(bad(|r| r.gates[0].continues = 200).contains("số lần đánh tiếp"));
    let mut r = world().trials;
    assert!(warnings(&r, 300).is_empty());
    r.gifts[1].rows.remove(3);
    assert_eq!(warnings(&r, 300), ["Quà cấp 101–150: tầng 4 chưa có quà"]);
    let mut r = world().trials;
    r.gifts[1].from = 111;
    r.gifts.last_mut().unwrap().to = 280;
    assert_eq!(
        warnings(&r, 300),
        [
            "Cấp 101–110 chưa có bậc quà nào",
            "Cấp 281 trở lên chưa có bậc quà nào"
        ]
    );
    r.gifts.clear();
    assert_eq!(warnings(&r, 300).len(), 1);
}

#[test]
fn cards_come_after_every_other_gate() {
    let cat = world();
    let r = &cat.trials;
    let gives: Vec<usize> = (1..=11).filter(|&n| r.gives_cards(n)).collect();
    assert_eq!(gives, [1, 3, 5, 7, 9, 11]);
    let mut run = new_run();
    run.cleared = 1;
    won(&mut run, &cat, 1);
    assert_eq!((run.phase, run.offer.len()), (Phase::Ready, 0));
    // Tầng 6 không ra thẻ mà có Nghỉ quân.
    run.cleared = 5;
    won(&mut run, &cat, 1);
    assert_eq!(run.phase, Phase::Camp);
    // Thắng tầng đã Liều thì tầng nào cũng ra thẻ.
    run.camp(r, true).unwrap();
    run.cleared = 7;
    won(&mut run, &cat, 1);
    assert_eq!((run.phase, run.offer.len()), (Phase::Cards, OFFER));
}

#[test]
fn the_spin_lifts_one_held_card_or_costs_nothing() {
    let mut cat = world();
    let held = |card, level| Held { card, level };
    let mut hits = 0;
    for seed in 0..1000 {
        let mut run = new_run();
        run.cleared = 1;
        run.hand = vec![held(Card::Chain, LEVEL_MAX), held(Card::Vigor, 1)];
        won(&mut run, &cat, seed);
        let s = run.spin.unwrap();
        assert_eq!(s.card, Card::Vigor, "thẻ bậc III không quay nữa");
        assert_eq!(s.level, 1 + s.hit as u8);
        assert_eq!(run.hand[1], held(Card::Vigor, s.level));
        assert_eq!(run.hand[0].level, LEVEL_MAX);
        hits += s.hit as u32;
    }
    assert!((250..350).contains(&hits), "{hits}");

    // Chưa có thẻ, mọi thẻ đều bậc III, hay qua tầng cuối: không quay.
    let mut run = new_run();
    won(&mut run, &cat, 1);
    assert_eq!(run.spin, None);
    run.hand = vec![held(Card::Chain, LEVEL_MAX)];
    won(&mut run, &cat, 1);
    assert_eq!(run.spin, None);
    run.hand = vec![held(Card::Chain, 1)];
    run.cleared = cat.trials.gates.len() - 1;
    won(&mut run, &cat, 1);
    assert_eq!((run.spin, run.hand[0].level), (None, 1));

    cat.trials.spin_percent = 100;
    let mut run = new_run();
    run.hand = vec![held(Card::Chain, 1)];
    won(&mut run, &cat, 1);
    assert!(run.spin.unwrap().hit);
    let twin = run.offer.iter().find(|h| h.card == Card::Chain);
    assert!(
        twin.is_none_or(|h| h.level == 3),
        "quay trước, chọn thẻ sau"
    );
    run.pick(&cat.trials, None, None).unwrap();
    assert_eq!(run.spin, None);
}

/// Trận ải 1 với một thẻ.
fn with_card(card: Card, level: u8) -> (Catalog, Battle) {
    let cat = world();
    let mut run = new_run();
    run.hand.push(Held { card, level });
    let b = start_battle(&cat, &run);
    (cat, b)
}

#[test]
fn fire_board_lights_swords_before_the_first_move() {
    let fires = |level| {
        let (_, b) = with_card(Card::FireBoard, level);
        let lit = |c: &&i16| **c == match3::piece::FIRE_SWORD;
        b.board.cells.iter().filter(lit).count()
    };
    let plain = start_battle(&world(), &new_run());
    let before = plain.board.cells.iter();
    let before = before.filter(|c| **c == match3::piece::FIRE_SWORD).count();
    assert_eq!([1, 2, 3].map(fires), [3, 5, 6].map(|n| before + n));
}

#[test]
fn blaze_gives_rage_for_each_exploded_fire_sword_above_water() {
    let (_, b) = with_card(Card::Blaze, 1);
    assert_eq!(b.trial.as_ref().unwrap().blaze, 30);
    let mut board = b.board.clone();
    let at = (0..SIZE).find(|&i| match3::piece::kind_index(board.cells[i]).is_some());
    let at = at.unwrap();
    board.cells[at] = match3::piece::FIRE_SWORD;
    let mut o = match3::destroy(&mut board, &[at], None);
    assert!(o.fires[0] >= 1, "{:?}", o.fires);
    let (_, mut t) = tricky(Trick::Tide, 1);
    o.fires[SIZE - 1] = 2;
    assert_eq!(t.seen(&o).fires[SIZE - 1], 0, "dưới nước không tính");
    t.charge = None;
    assert_eq!(t.seen(&o).fires[SIZE - 1], 2);
}

#[test]
fn blood_shield_keeps_part_of_the_overheal_and_takes_hits_first() {
    let (_, mut b) = with_card(Card::BloodShield, 1);
    let t = trial(&mut b);
    assert_eq!(t.shield, 0);
    t.overheal(1000);
    assert_eq!(t.shield, 400);
    t.overheal(u32::MAX);
    assert_eq!(t.shield, 150_000, "tối đa 15% máu");
    assert_eq!(t.absorb(100_000), (0, 0));
    assert_eq!(t.absorb(60_000), (10_000, 0), "không có Phản Kích");
    assert_eq!(t.take_event(), Event::None);
    let (_, mut b) = with_card(Card::Chain, 1);
    trial(&mut b).overheal(1000);
    assert_eq!(trial(&mut b).shield, 0, "không có thẻ thì hồi dư là mất");
}

#[test]
fn the_shield_stands_before_the_blow_and_the_riposte_never_kills() {
    let (cat, mut b) = with_card(Card::Riposte, 1);
    assert_eq!(trial(&mut b).shield, 100_000);
    b.turn = Side::Mob;
    trial(&mut b).charge.as_mut().unwrap().left = 0;
    let (hp, mob) = (b.player.hp, b.mob.hp);
    let Some(MobAction::Cast(_, c)) = b.mob_turn(&AiWeights::default(), &[], &cat.battle) else {
        panic!("phải ra tuyệt chiêu");
    };
    let blow = 10_000 * cat.trials.gates[0].blow.percent;
    assert_eq!((c.damage, b.player.hp), (blow - 100_000, hp - c.damage));
    let back = (b.mob.max_hp * 3).div_ceil(100);
    assert_eq!((mob - b.mob.hp, b.dealt), (back, back as u64));
    assert_eq!(trial(&mut b).shield, 0);
    trial(&mut b).shield = 5;
    assert_eq!(trial(&mut b).absorb(9), (4, 0), "mỗi trận một lần");

    let (cat, mut b) = with_card(Card::Riposte, 1);
    b.turn = Side::Mob;
    b.mob.hp = 5;
    trial(&mut b).charge.as_mut().unwrap().left = 0;
    b.mob_turn(&AiWeights::default(), &[], &cat.battle);
    assert_eq!((b.mob.hp, b.result), (1, None));
}

#[test]
fn a_normal_hit_goes_into_the_shield() {
    let cat = world();
    let hit = |shield: u32| {
        let mut b = start_battle(&cat, &new_run());
        let t = trial(&mut b);
        t.shield = shield;
        t.charge = None;
        t.rest = 9;
        b.turn = Side::Mob;
        b.mob.accuracy = 1_000_000;
        b.mob_turn(&AiWeights::default(), &[], &cat.battle);
        (1_000_000 - b.player.hp, trial(&mut b).shield)
    };
    let (plain, _) = hit(0);
    assert!(plain > 2);
    assert_eq!(hit(1_000_000), (0, 1_000_000 - plain));
    assert_eq!(hit(1), (plain - 1, 0));
}

#[test]
fn thrift_cuts_the_mana_and_seize_only_lifts_skills_while_stunned() {
    let cat = Catalog::builtin();
    let k = crate::battle::SkillUse {
        mp: 45,
        ..crate::battle::SkillUse::of(&cat.skills[0], 1)
    };
    let mp = |level| with_card(Card::Thrift, level).1.priced(k).mp;
    assert_eq!([1, 2, 3].map(mp), [40, 37, 35]);
    assert_eq!(start_battle(&world(), &new_run()).priced(k).mp, 45);

    let (_, mut b) = with_card(Card::Seize, 1);
    let t = trial(&mut b);
    assert_eq!(t.damage_percent(1, 1, false, true), 100);
    t.open = true;
    assert_eq!(t.damage_percent(1, 1, false, false), 200);
    assert_eq!(t.damage_percent(1, 1, false, true), 260);
}
