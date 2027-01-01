//! Thập Nhị Ải qua TCP (docs/rules/trials.md): mở từ NPC 111, xuất trận, vào ải, thẻ, Nghỉ quân; TrialCharge đi ngay trước
//! gói trận của nó; Phản thì quái mất lượt; tuyệt chiêu đi bằng BattleCast; trận ải không đụng máu, EXP, đồ của nhân vật.

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::{Catalog, Start};
use game_core::trials::{End, Gem, Trick};
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, trials as t};
use game_storage::{MemoryStore, Store};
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

    async fn pay(&mut self, price: u32) -> Vec<Frame> {
        self.ask(c2s::TRIALS, &t::resume(price)).await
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
    assert_eq!(notice(&got), "Vượt Tháp chưa mở");
    assert_eq!(notice(&p.op(2, 0, 0).await), "Vượt Tháp chưa mở");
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
        (true, 0, 12, 12)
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

    for gate in 1..=12u8 {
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
        if gate == 12 {
            assert_eq!(i.state, 5);
            break;
        }
        // Tầng lẻ mới ra thẻ; tầng chẵn đi thẳng tới bước sau.
        let mut i = i;
        if gate % 2 == 1 {
            assert_eq!((i.state, i.offer.len()), (2, 3));
            // Tay tối đa 3 thẻ: đủ rồi thì thẻ mới phải thay một thẻ.
            let new = i.hand.iter().all(|h| h.0 != i.offer[0].0);
            let mut got = p.op(4, 0, NONE).await;
            if new && i.hand.len() == 3 {
                assert_eq!(notice(&got), "Đã đủ thẻ, hãy chọn một thẻ để bỏ");
                got = p.op(4, 0, 1).await;
            }
            i = info(&got);
        }
        assert_eq!(i.offer, []);
        if [3, 6, 9].contains(&gate) {
            assert_eq!(i.state, 3);
            assert_eq!(info(&p.op(5, 0, 0).await).state, 1);
        } else {
            assert_eq!(i.state, 1);
        }
    }
}

/// Ải 1 yếu, ải 2 không đánh nổi và không tự hồi máu; ải 1 luôn ra một Đá cấp 4.
fn hard_second_gate() -> Catalog {
    let mut cat = world();
    let gate = &mut cat.trials.gates[1];
    gate.hp = 1_000_000;
    (gate.blow.trick, gate.blow.trick_value) = (Trick::None, 0);
    let band = &mut cat.trials.gifts[0];
    band.from = 1;
    let picks = &mut band.rows[0].picks;
    picks.truncate(1);
    (picks[0].item, picks[0].min, picks[0].max) = (414, 1, 1);
    cat
}

/// Qua ải 1 rồi vào ải 2.
async fn reach_second_gate(p: &mut Player) -> client::BattleStart {
    p.op(2, 0, 0).await;
    let b = p.enter_gate().await;
    fight_to_the_end(&mut p.r, &mut p.w, b.board).await;
    p.op(4, 0, NONE).await;
    p.enter_gate().await
}

/// Dừng leo là nhận luôn quà vào túi, chỉ một lần; mỗi ngày một lượt.
#[tokio::test]
async fn stopping_takes_the_gifts_at_once() {
    let mut cat = hard_second_gate();
    // Ải 1 chỉ có một món để biết trước món nào ra.
    let first = &mut cat.trials.gifts[0].rows[0].picks;
    first.truncate(1);
    (first[0].min, first[0].max) = (1, 1);
    let mut p = Player::new(cat, "dung").await;
    let i = info(&p.op(2, 0, 0).await);
    assert_eq!((i.replays, i.gifts.len()), (1, 12));
    let pick = &i.gifts[0].1[0];
    assert_eq!((i.gifts[0].0, pick.item, pick.share), (1, 414, 10_000));
    let b = p.enter_gate().await;
    let got = fight_to_the_end(&mut p.r, &mut p.w, b.board).await;
    let row = (1, 414, pick.name.clone(), 1, true);
    assert_eq!(
        info(&got).got,
        std::slice::from_ref(&row),
        "thấy quà ngay khi qua ải"
    );
    let none = "Không có quà nào để nhận (quà phải nhận trong ngày leo)";
    assert_eq!(notice(&p.op(8, 0, 0).await), none, "còn đang leo");
    let got = p.op(6, 0, 0).await;
    let i = info(&got);
    assert_eq!((i.state, i.claimed, i.got), (4, true, vec![row]));
    assert!((1..=86_400).contains(&i.day_left), "{}", i.day_left);
    assert!(
        opcodes(&got).contains(&s2c::BAG_SLOTS),
        "{:?}",
        opcodes(&got)
    );
    assert!(!opcodes(&got).contains(&s2c::MAIL_NEW));
    assert_eq!(notice(&p.op(8, 0, 0).await), none);
    assert_eq!(notice(&p.op(3, 0, 0).await), "Bạn chưa xuất trận");
    assert_eq!(
        notice(&p.op(2, 0, 0).await),
        "Hôm nay bạn đã leo rồi, mai lại đến nhé"
    );
}

/// Đang leo mà chế độ bị tắt, hay cấp vào bị nâng lên: vẫn mở được cửa sổ để dừng rồi nhận quà, chỉ không vào ải nữa.
#[tokio::test]
async fn gifts_survive_closing_the_mode() {
    for tag in ["tat", "nang"] {
        let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
        let addr = start(store.clone(), hard_second_gate(), fixed_day, |s| {
            s.with_seed(11)
        })
        .await;
        let user = format!("ai_{tag}");
        let (r, w) = new_player(addr, &user, &format!("Ai{tag}")).await;
        let mut p = Player { r, w };
        p.op(2, 0, 0).await;
        let b = p.enter_gate().await;
        fight_to_the_end(&mut p.r, &mut p.w, b.board).await;
        p.op(4, 0, NONE).await;
        drop(p);

        let mut cat = hard_second_gate();
        match tag {
            "tat" => cat.trials.enabled = false,
            _ => cat.trials.min_level = 50,
        }
        let addr = start(store, cat, fixed_day, |s| s.with_seed(11)).await;
        let (r, w) = login(addr, &user).await;
        let mut p = Player { r, w };
        enter(&mut p.r, &mut p.w).await;
        p.ask(c2s::TALK_NPC, &client::talk(NPC)).await;
        let got = p.ask(c2s::NPC_CHOOSE, &client::choose(NPC, 3)).await;
        let i = info(&got);
        assert_eq!((i.open, i.state, i.got.len()), (true, 1, 1), "{tag}");
        assert!(opcodes(&p.op(3, 0, 0).await).contains(&s2c::NOTICE));
        assert!(info(&p.op(6, 0, 0).await).claimed, "{tag}");
    }
}

/// Quản trị cho leo lại lúc cửa sổ của lượt cũ còn mở: bấm gì cũng được vẽ lại cửa sổ.
#[tokio::test]
async fn a_reset_run_redraws_the_window() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(), fixed_day, |s| s.with_seed(11)).await;
    let (r, w) = new_player(addr, "ai_lai", "AiLai").await;
    let mut p = Player { r, w };
    p.op(2, 0, 0).await;
    let id = store.character("ai_lai").await.unwrap().unwrap().id;
    store
        .update_player(id, Box::new(|p| p.welfare.trial = None))
        .await
        .unwrap();
    let got = p.op(3, 0, 0).await;
    assert_eq!(info(&got).state, 0);
    assert_eq!(notice(&got), "Bạn chưa xuất trận");
    assert_eq!(info(&p.op(8, 0, 0).await).state, 0);
}

/// Xuất trận và vào ải chỉ từ cạnh Lê Dũng: gói gửi từ chỗ khác bị từ chối, không tạo lượt leo.
#[tokio::test]
async fn starting_needs_the_npc_nearby() {
    let mut cat = world();
    let name = cat.npc(NPC).unwrap().name.clone();
    // Chỗ xuất phát mặc định: cùng làng, đầu kia bản đồ.
    cat.start = Catalog::builtin().start;
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), cat, fixed_day, |s| s.with_seed(11)).await;
    let (r, w) = new_player(addr, "ai_xanpc", "AiXaNpc").await;
    let mut p = Player { r, w };
    assert_eq!(
        notice(&p.op(2, 0, 0).await),
        format!("Hãy lại gần {name} để nói chuyện")
    );
    let id = store.character("ai_xanpc").await.unwrap().unwrap().id;
    let saved = store.player(id).await.unwrap().unwrap().1;
    assert!(saved.welfare.trial.is_none());
}

/// Lượt leo bỏ dở từ hôm trước được kết thúc ngay lúc vào game (Nhật ký, thống kê có dòng), không đợi mở lại cửa sổ.
#[tokio::test]
async fn an_old_run_ends_when_entering_the_game() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(), fixed_day, |s| s.with_seed(11)).await;
    let (r, w) = new_player(addr, "ai_cucu", "AiCuCu").await;
    let mut p = Player { r, w };
    p.op(2, 0, 0).await;
    drop(p);
    let id = store.character("ai_cucu").await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(|p| {
                let run = p.welfare.trial.as_mut().unwrap();
                run.day.day -= 1;
            }),
        )
        .await
        .unwrap();
    let (r, w) = login(addr, "ai_cucu").await;
    let mut p = Player { r, w };
    enter(&mut p.r, &mut p.w).await;
    let saved = store.player(id).await.unwrap().unwrap().1;
    assert_eq!(saved.welfare.trial.unwrap().end, Some(End::Day));
}

/// Thua thì trả Kim đánh tiếp: người chơi đầy máu, sứ quân giữ máu; không đủ Kim thì không đổi gì.
#[tokio::test]
async fn losing_can_be_continued_with_kim() {
    let mut cat = hard_second_gate();
    cat.trials.gates[1].continue_kim = 15;
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), cat, fixed_day, |s| s.with_seed(11)).await;
    let (r, w) = new_player(addr, "ai_kim", "AiKim").await;
    let mut p = Player { r, w };
    let b = reach_second_gate(&mut p).await;
    let max = b.foe.max_hp;
    let mv = client::battle_move(&best_sword_move(&b.board), 0);
    let got = p.ask(c2s::BATTLE_MOVE, &mv).await;
    charges_come_first(&got);
    let i = info(&p.ask(c2s::FLEE, &[]).await);
    assert_eq!((i.state, i.cleared, i.continues), (6, 1, 2));
    assert_eq!((i.hp, i.gates[1].kim, i.got.len()), (0, 15, 1));
    assert!(i.mob_hp < 1000, "{}", i.mob_hp);
    assert_eq!(
        notice(&p.op(3, 0, 0).await),
        "Chưa làm được việc này lúc này"
    );
    assert_eq!(notice(&p.pay(15).await), "Không đủ Kim để thực hiện");
    assert_eq!(info(&p.op(1, 0, 0).await).continues, 2);

    let id = store.character("ai_kim").await.unwrap().unwrap().id;
    store
        .update_player(id, Box::new(|p| p.character.kim = 40))
        .await
        .unwrap();
    // Admin vừa đổi giá: không trừ, gửi lại cửa sổ với giá mới.
    let got = p.pay(10).await;
    assert_eq!(
        notice(&got),
        "Giá đánh tiếp vừa đổi, bạn xem lại giá mới nhé"
    );
    assert_eq!((info(&got).state, info(&got).gates[1].kim), (6, 15));
    for left in [1, 0] {
        let got = p.pay(15).await;
        assert_eq!(
            opcodes(&got),
            [s2c::CHARACTER_INFO, s2c::TRIAL_CHARGE, s2c::BATTLE_START]
        );
        let b = client::battle_start(&got[2].payload).unwrap();
        assert_eq!(b.player.hp, b.player.max_hp);
        assert_eq!(b.foe.max_hp, max);
        assert!(b.foe.hp < max, "sứ quân giữ máu còn lại");
        let i = info(&p.ask(c2s::FLEE, &[]).await);
        assert_eq!(i.continues, left);
        // Hết lần đánh tiếp thì thua là hết lượt; quà ải 1 không bao giờ mất.
        assert_eq!((i.state, i.got.len()), (if left > 0 { 6 } else { 4 }, 1));
    }
    let kim = store.player(id).await.unwrap().unwrap().1.character.kim;
    assert_eq!(kim, 10);
}

/// Rớt mạng giữa trận: vào lại được đánh lại ải đó một lần, lần sau thì tính là thua.
#[tokio::test]
async fn a_lost_connection_replays_the_gate_once() {
    let addr = start(Arc::new(MemoryStore::default()), world(), fixed_day, |s| {
        s.with_seed(11)
    })
    .await;
    let (r, w) = new_player(addr, "ai_rot", "AiRot").await;
    let mut p = Player { r, w };
    p.op(2, 0, 0).await;
    p.enter_gate().await;
    drop(p);
    let (r, w) = login(addr, "ai_rot").await;
    let mut p = Player { r, w };
    enter(&mut p.r, &mut p.w).await;
    // Lời báo đi ngay lúc vào game (lượt leo được đưa về lúc đó); `enter` không đọc nó nên nó nằm trong lần hỏi sau.
    let got = p.op(1, 0, 0).await;
    assert_eq!(
        notice(&got),
        "Trận trước bị ngắt giữa chừng: bạn được đánh lại tầng này. Số lần đánh lại còn: 0"
    );
    let i = info(&got);
    assert_eq!((i.state, i.replays, i.hp, i.flags), (1, 0, 1000, 2));
    p.enter_gate().await;
    drop(p);
    let (r, w) = login(addr, "ai_rot").await;
    let mut p = Player { r, w };
    enter(&mut p.r, &mut p.w).await;
    assert_eq!(info(&p.op(1, 0, 0).await).state, 6);
}

/// Rớt mạng mà tính là thua thì sứ quân giữ máu còn lại như mọi trận thua.
#[tokio::test]
async fn a_lost_connection_counted_as_a_loss_keeps_the_mob_hp() {
    let mut cat = hard_second_gate();
    cat.trials.replays = 0;
    let addr = start(Arc::new(MemoryStore::default()), cat, fixed_day, |s| {
        s.with_seed(11)
    })
    .await;
    let (r, w) = new_player(addr, "ai_mau", "AiMau").await;
    let mut p = Player { r, w };
    let b = reach_second_gate(&mut p).await;
    let mv = client::battle_move(&best_sword_move(&b.board), 0);
    p.ask(c2s::BATTLE_MOVE, &mv).await;
    drop(p);
    let (r, w) = login(addr, "ai_mau").await;
    let mut p = Player { r, w };
    enter(&mut p.r, &mut p.w).await;
    let i = info(&p.op(1, 0, 0).await);
    assert_eq!((i.state, i.cleared), (6, 1));
    assert!(i.mob_hp < 1000, "{}", i.mob_hp);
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
