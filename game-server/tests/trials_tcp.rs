//! Thập Nhị Ải qua TCP (docs/remake/thap-nhi-ai-plan.md): mở từ NPC 111, xuất trận, vào ải, thẻ, Nghỉ quân; TrialCharge đi ngay trước
//! gói trận của nó; Phản thì quái mất lượt; tuyệt chiêu đi bằng BattleCast; trận ải không đụng máu, EXP, đồ của nhân vật.

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::{Catalog, Start};
use game_core::trials::Gem;
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, trials as t};
use game_storage::MemoryStore;
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

const NPC: u32 = 111;
const NONE: u8 = 255;

/// Sứ quân yếu, đánh không đau; tài khoản mới vào được.
fn world() -> Catalog {
    let mut cat = Catalog::builtin();
    let npc = cat.npc(NPC).unwrap();
    cat.start = Start {
        map: npc.map,
        x: npc.x,
        y: npc.y,
    };
    let r = &mut cat.trials;
    r.enabled = true;
    r.min_level = 1;
    r.base_level = 1;
    for g in &mut r.gates {
        (g.hp, g.attack, g.evasion, g.enraged) = (1, 1, -100_000, false);
    }
    cat
}

struct Player {
    r: OwnedReadHalf,
    w: OwnedWriteHalf,
}

impl Player {
    async fn new(cat: Catalog, tag: &str) -> Player {
        let addr = start(Arc::new(MemoryStore::default()), cat, fixed_day, |s| {
            s.with_seed(11)
        })
        .await;
        let (r, w) = new_player(addr, &format!("ai_{tag}"), &format!("Ai{tag}")).await;
        Player { r, w }
    }

    async fn ask(&mut self, op: u16, body: &[u8]) -> Vec<Frame> {
        exchange(&mut self.r, &mut self.w, op, body).await
    }

    async fn op(&mut self, what: u8, a: u8, b: u8) -> Vec<Frame> {
        self.ask(c2s::TRIALS, &t::op(what, a, b)).await
    }

    async fn enter_gate(&mut self) -> client::BattleStart {
        let got = self.op(3, 0, 0).await;
        assert_eq!(opcodes(&got), [s2c::TRIAL_CHARGE, s2c::BATTLE_START]);
        client::battle_start(&got[1].payload).unwrap()
    }
}

fn info(got: &[Frame]) -> t::Info {
    t::info(find(got, s2c::TRIAL_INFO)).unwrap()
}

fn notice(got: &[Frame]) -> String {
    client::notice(find(got, s2c::NOTICE)).unwrap()
}

/// Mọi gói trận đều có TrialCharge ngay trước.
fn charges_come_first(got: &[Frame]) {
    let battle = [s2c::BATTLE_TURN, s2c::BATTLE_CAST, s2c::BATTLE_SKIP];
    for (i, f) in got.iter().enumerate() {
        if battle.contains(&f.opcode) {
            assert_eq!(got[i - 1].opcode, s2c::TRIAL_CHARGE);
            t::charge(&got[i - 1].payload).unwrap();
        }
    }
}

#[tokio::test]
async fn the_npc_row_says_closed_while_the_switch_is_off() {
    let mut cat = world();
    cat.trials.enabled = false;
    let mut p = Player::new(cat, "tat").await;
    p.ask(c2s::TALK_NPC, &client::talk(NPC)).await;
    let got = p.ask(c2s::NPC_CHOOSE, &client::choose(NPC, 3)).await;
    assert_eq!(notice(&got), "Thập Nhị Ải chưa mở");
    assert_eq!(notice(&p.op(2, 0, 0).await), "Thập Nhị Ải chưa mở");
}

#[tokio::test]
async fn a_whole_run_over_tcp() {
    let mut p = Player::new(world(), "leo").await;
    p.ask(c2s::TALK_NPC, &client::talk(NPC)).await;
    let got = p.ask(c2s::NPC_CHOOSE, &client::choose(NPC, 3)).await;
    assert_eq!(opcodes(&got), [s2c::TRIAL_INFO, s2c::NPC_CLOSE]);
    let i = info(&got);
    assert_eq!(
        (i.open, i.state, i.gates.len(), i.cards.len()),
        (true, 0, 6, 6)
    );

    // Chưa xuất trận thì chưa vào ải được.
    let got = p.op(3, 0, 0).await;
    assert_eq!(notice(&got), "Bạn chưa xuất trận");

    let i = info(&p.op(2, 0, 0).await);
    assert_eq!((i.open, i.state, i.hp, i.cleared), (false, 1, 1000, 0));
    assert_eq!(notice(&p.op(2, 0, 0).await), "Lượt leo của bạn chưa xong");
    assert_eq!(
        notice(&p.op(4, 0, NONE).await),
        "Chưa làm được việc này lúc này"
    );

    for gate in 1..=6u8 {
        let b = p.enter_gate().await;
        assert_eq!((b.spawn, b.mob, b.first), (0, 0, 0));
        if gate == 1 {
            // Từ ải 2 trở đi thẻ Khí Thịnh có thể cho sẵn nộ.
            assert_eq!(b.player.mp, 0);
        }
        assert_eq!(notice(&p.op(6, 0, 0).await), "Đang trong trận");
        // Hỏi trạng thái trong trận thì được.
        assert_eq!(info(&p.op(1, 0, 0).await).state, 1);
        let got = fight_to_the_end(&mut p.r, &mut p.w, b.board).await;
        charges_come_first(&got);
        // Nhân vật không đổi gì (máu, EXP, Xu, độ bền) nên không có gói CharacterInfo hay túi đồ nào.
        assert!(!opcodes(&got).contains(&s2c::CHARACTER_INFO));
        let i = info(&got);
        assert_eq!(got.last().unwrap().opcode, s2c::TRIAL_INFO);
        assert!(i.open);
        assert_eq!(i.cleared, gate);
        if gate == 6 {
            assert_eq!(i.state, 5);
            break;
        }
        assert_eq!((i.state, i.offer.len()), (2, 3));
        // Tay tối đa 3 thẻ: từ lần thứ tư, thẻ mới phải thay một thẻ.
        let new = i.offer[0].1 == 1;
        let mut got = p.op(4, 0, NONE).await;
        if new && i.hand.len() == 3 {
            assert_eq!(notice(&got), "Đã đủ thẻ, hãy chọn một thẻ để bỏ");
            got = p.op(4, 0, 1).await;
        }
        let i = info(&got);
        assert_eq!(i.offer, []);
        if gate == 3 {
            assert_eq!(i.state, 3);
            assert_eq!(info(&p.op(5, 0, 0).await).state, 1);
        } else {
            assert_eq!(i.state, 1);
        }
    }
}

#[tokio::test]
async fn fleeing_ends_the_run_and_a_new_one_can_start() {
    let mut cat = world();
    cat.trials.gates[0].hp = 1_000_000;
    let mut p = Player::new(cat, "dauhang").await;
    p.op(2, 0, 0).await;
    p.enter_gate().await;
    let got = p.ask(c2s::FLEE, &[]).await;
    assert_eq!(info(&got).state, 4);
    assert_eq!(notice(&p.op(3, 0, 0).await), "Bạn chưa xuất trận");
    assert_eq!(info(&p.op(2, 0, 0).await).state, 1);
    assert_eq!(info(&p.op(6, 0, 0).await).state, 4);
}

#[tokio::test]
async fn a_counter_makes_the_mob_lose_its_turn() {
    let mut cat = world();
    cat.trials.counter_need = 1;
    cat.trials.gates[0].hp = 1_000_000;
    cat.trials.gates[0].blow.counter = Gem::Sword;
    let mut p = Player::new(cat, "phan").await;
    p.op(2, 0, 0).await;
    let b = p.enter_gate().await;
    let mut board = b.board;
    let mut seq = 0;
    let mut stunned = 0;
    for _ in 0..12 {
        let mv = client::battle_move(&best_sword_move(&board), seq);
        let got = p.ask(c2s::BATTLE_MOVE, &mv).await;
        charges_come_first(&got);
        replay_all(&mut board, &got);
        seq = seq_after(&got, seq);
        let c = t::charge(find(&got, s2c::TRIAL_CHARGE)).unwrap();
        let turn = client::battle_turn(find(&got, s2c::BATTLE_TURN)).unwrap();
        if c.event == 3 && turn.extra_turns == 0 && turn.next == 0 {
            assert_eq!(c.flags, 4, "đã dùng lượt choáng, đang gấp đôi");
            assert_eq!(all(&got, s2c::BATTLE_TURN).len(), 1, "quái không đi");
            stunned += 1;
        }
    }
    assert!(stunned > 0);
}

#[tokio::test]
async fn the_blow_arrives_as_a_cast_and_can_end_the_run() {
    let mut cat = world();
    cat.trials.charge_turns = 1;
    cat.trials.guard_need = 60;
    cat.trials.counter_need = 60;
    let g = &mut cat.trials.gates[0];
    g.hp = 1_000_000;
    g.blow.percent = 100;
    g.blow.guard = Gem::Gold;
    let (name, skill) = (g.blow.name.clone(), g.blow.skill);
    let mut p = Player::new(cat, "chieu").await;
    p.op(2, 0, 0).await;
    let b = p.enter_gate().await;
    let got = fight_to_the_end(&mut p.r, &mut p.w, b.board).await;
    charges_come_first(&got);
    let c = client::battle_cast(find(&got, s2c::BATTLE_CAST)).unwrap();
    assert_eq!((c.side, c.skill, c.name), (1, skill, name));
    assert!(c.cells.is_empty() && c.spawns.is_empty());
}
