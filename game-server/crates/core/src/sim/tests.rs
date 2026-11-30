use super::*;
use crate::model::{Character, Player};

fn player(cat: &Catalog, level: u16) -> Player {
    Player {
        character: Character {
            level,
            element: 1,
            hp: 1,
            ..Default::default()
        },
        ..Default::default()
    }
    .tap(|p| p.character.hp = crate::stats::of(cat, p).max_hp)
}

trait Tap: Sized {
    fn tap(mut self, f: impl FnOnce(&mut Self)) -> Self {
        f(&mut self);
        self
    }
}
impl Tap for Player {}

#[test]
fn the_same_seed_gives_the_same_report() {
    let cat = Catalog::sample();
    let mob = cat.mobs[0].clone();
    let p = player(&cat, 5);
    let f = fighter(&cat, &p);
    let a = run(&cat, f, &[], &mob, 50, 7, Policy::Greedy, &|| false);
    let b = run(&cat, f, &[], &mob, 50, 7, Policy::Greedy, &|| false);
    assert_eq!(a, b);
    assert_eq!(a.runs, 50);
    assert_eq!(a.wins + a.losses, 50);
    assert!(a.avg_player_turns > 0.0);
}

#[test]
fn a_much_higher_level_wins_more_often() {
    let cat = Catalog::sample();
    let mob = cat.mobs[0].clone();
    let weak = run(
        &cat,
        fighter(&cat, &player(&cat, 1)),
        &[],
        &mob,
        100,
        3,
        Policy::Greedy,
        &|| false,
    );
    let strong = run(
        &cat,
        fighter(&cat, &player(&cat, 60)),
        &[],
        &mob,
        100,
        3,
        Policy::Greedy,
        &|| false,
    );
    assert!(strong.wins >= weak.wins, "{strong:?} vs {weak:?}");
    assert!(strong.wins > 90, "{strong:?}");
}

#[test]
fn the_greedy_move_is_legal() {
    let mut rng = Rng::new(1);
    for _ in 0..20 {
        let b = match3::new_board(&mut rng);
        let mv = best_move(&b).expect("bàn mới luôn có nước");
        assert!(match3::is_legal(&b, &mv));
    }
}

#[test]
fn runs_are_capped() {
    let cat = Catalog::sample();
    let mob = cat.mobs[0].clone();
    let f = fighter(&cat, &player(&cat, 60));
    assert_eq!(
        run(&cat, f, &[], &mob, 0, 1, Policy::Greedy, &|| false).runs,
        1
    );
    let stopped = run(&cat, f, &[], &mob, 100, 1, Policy::Greedy, &|| true);
    assert_eq!((stopped.runs, stopped.asked), (1, 100));
    assert_eq!(Policy::parse("x"), None);
}
