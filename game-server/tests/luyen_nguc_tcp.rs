//! Luyện Ngục qua TCP (`docs/rules/luyen-nguc.md`): thế giới mẫu, Rừng Tre (M2) làm tầng 1, Áo vải (4) làm nhẫn tầng 1 cho
//! gọn; nhân vật mới đứng cạnh quái spawn 1.

mod common;

use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::data::{Catalog, Start};
use game_core::model::{Equipped, Player};
use game_protocol::{c2s, s2c};
use game_server::client::{self, read_frame};
use game_storage::{MemoryStore, Store};

const SPAWN: u32 = 1;
const RING: u32 = 4;

fn floor_one() -> Catalog {
    let mut cat = Catalog::sample();
    cat.start = Start {
        map: 2,
        x: 780,
        y: 400,
    };
    cat.luyen_nguc.floors = vec![(2, 1)];
    cat.smith.ring_tiers = vec![RING];
    cat.battle.timed_blow_secs = (1, 1);
    let m = cat.mobs.iter_mut().find(|m| m.id == 1).unwrap();
    (m.attack, m.accuracy) = (100_000, 100_000);
    cat
}

async fn edit(store: &Arc<dyn Store>, user: &str, f: impl FnOnce(&mut Player) + Send + 'static) {
    let id = store.character(user).await.unwrap().unwrap().id;
    store.update_player(id, Box::new(f)).await.unwrap();
}

#[tokio::test]
async fn no_ring_no_battle_then_a_timed_battle_with_the_ring() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), floor_one(), fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "luyen_01", "Luyện Một").await;

    // Không nhẫn: chặn, không mở trận.
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(SPAWN)).await;
    assert!(
        all(&got, s2c::BATTLE_START).is_empty(),
        "{:?}",
        opcodes(&got)
    );
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Cần đeo Nhẫn Luyện Ngục 1 trở lên còn độ bền để đánh quái ở đây")
    );

    // Nhẫn hết độ bền: vẫn chặn.
    edit(&store, "luyen_01", |p| {
        p.equipment = vec![Equipped {
            slot: 1,
            item_id: RING,
            durability: 0,
            ..Default::default()
        }]
    })
    .await;
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(SPAWN)).await;
    assert!(all(&got, s2c::BATTLE_START).is_empty());

    // Nhẫn còn độ bền: trận tính giờ (kiểu 1, giây lượt = giây tới đòn đầu); quái không đi viên, đánh theo đồng hồ.
    edit(&store, "luyen_01", |p| p.equipment[0].durability = 5).await;
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(SPAWN)).await;
    let s = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    assert_eq!((s.kind, s.turn_secs), (1, 1));
    let mut fight = (s.board, 0);
    let mv = client::battle_move(&best_sword_move(&fight.0), fight.1);
    let got = exchange(&mut r, &mut w, c2s::BATTLE_MOVE, &mv).await;
    replay_all(&mut fight.0, &got);
    let turns = all(&got, s2c::BATTLE_TURN);
    assert!(turns
        .iter()
        .all(|p| client::battle_turn(p).unwrap().side == 0));
    let read = async {
        loop {
            let f = read_frame(&mut r).await.unwrap();
            if f.opcode == s2c::BATTLE_BLOW {
                return client::battle_blow(&f.payload).unwrap();
            }
        }
    };
    let blow = tokio::time::timeout(Duration::from_secs(5), read)
        .await
        .expect("đòn theo giờ");
    assert_eq!(
        (blow.3.hp, blow.5),
        (0, 255),
        "đòn 100.000 hết HP, hết trận"
    );

    // Thua: nhẫn mất đúng 1 độ bền (Ping chờ server ghi xong kết quả trận).
    exchange(&mut r, &mut w, c2s::PING, &[0, 0, 0, 0]).await;
    let left = Arc::new(std::sync::Mutex::new(0));
    let seen = left.clone();
    edit(&store, "luyen_01", move |p| {
        *seen.lock().unwrap() = p.equipment[0].durability
    })
    .await;
    assert_eq!(*left.lock().unwrap(), 4);
}
