//! Kho đồ qua TCP (`docs/rules/stash.md`): dòng "Kho đồ" của Ngọc Nga mở cửa sổ, cất, lấy, sắp xếp; từ chối vẫn trả Stash đúng
//! như server đang giữ; đi xa NPC thì không dùng được; vào lại đồ vẫn còn. Cả trên PostgreSQL.

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::{Catalog, Start};
use game_core::model::BagItem;
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, stash::StashInfo};
use game_storage::{MemoryStore, PgStore, Store};

const KEEPER: u32 = 104;
const SWORD: u32 = 301;

fn world() -> Catalog {
    let mut cat = Catalog::builtin();
    let npc = cat.npc(KEEPER).unwrap();
    cat.start = Start {
        map: npc.map,
        x: npc.x,
        y: npc.y,
    };
    cat
}

fn info(got: &[Frame]) -> StashInfo {
    client::stash::stash(find(got, s2c::STASH)).unwrap()
}

fn notices(got: &[Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .into_iter()
        .map(|p| client::notice(p).unwrap())
        .collect()
}

fn slots(i: &StashInfo) -> Vec<(u8, u32, u16)> {
    i.rows
        .iter()
        .map(|r| (r.item.slot, r.item.item_id, r.item.qty))
        .collect()
}

fn has(got: &[Frame], opcode: u16) -> bool {
    got.iter().any(|f| f.opcode == opcode)
}

async fn flow(store: Arc<dyn Store>, tag: &str) {
    let addr = start(store.clone(), world(), fixed_day, |s| s).await;
    let user = format!("kt_{tag}");
    let (mut r, mut w) = new_player(addr, &user, &format!("Kt{tag}")).await;
    let id = store.character(&user).await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(|p| {
                let sword = BagItem {
                    slot: 0,
                    item_id: SWORD,
                    qty: 1,
                    durability: 9,
                    locked: true,
                    plus: 8,
                    element: 1,
                    quality: 2,
                    roll: 7,
                    ..Default::default()
                };
                let pile = BagItem {
                    slot: 1,
                    item_id: 0,
                    qty: 10,
                    ..Default::default()
                };
                p.bag = vec![sword, pile];
            }),
        )
        .await
        .unwrap();

    // Bấm dòng thứ tư của Ngọc Nga: mở cửa sổ, tắt hộp chờ.
    exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(KEEPER)).await;
    let got = exchange(&mut r, &mut w, c2s::NPC_CHOOSE, &client::choose(KEEPER, 3)).await;
    assert_eq!(opcodes(&got), [s2c::STASH, s2c::NPC_CLOSE]);
    let i = info(&got);
    assert_eq!((i.open, i.capacity, i.rows.len()), (true, 30, 0));

    let deposit = client::stash::deposit;
    let withdraw = client::stash::withdraw;
    let got = exchange(&mut r, &mut w, c2s::STASH, &deposit(0, SWORD, 1)).await;
    assert!(notices(&got).is_empty() && has(&got, s2c::BAG_SLOTS));
    let i = info(&got);
    assert!(!i.open, "chỉ cập nhật");
    let sword = &i.rows[0];
    assert!(sword.item.locked && sword.item.plus == 8 && sword.item.quality == 2);
    assert_eq!(sword.durability, 9);
    assert_eq!(sword.term, (3, 0));

    // Gửi lại đúng gói vừa rồi (bấm hai lần, mạng lặp): ô túi đã trống, không có thêm thanh kiếm nào.
    let got = exchange(&mut r, &mut w, c2s::STASH, &deposit(0, SWORD, 1)).await;
    assert_eq!(notices(&got), ["Vật phẩm đã thay đổi, hãy thử lại"]);
    assert_eq!(slots(&info(&got)), [(0, SWORD, 1)]);
    assert!(!has(&got, s2c::BAG_SLOTS) && !has(&got, s2c::BAG));

    // Chỉ số của món trong kho (nơi 2).
    let got = exchange(&mut r, &mut w, c2s::ITEM_DETAIL, &[2, 0]).await;
    assert!(has(&got, s2c::ITEM_DETAIL));

    exchange(&mut r, &mut w, c2s::STASH, &deposit(1, 0, 4)).await;
    let got = exchange(&mut r, &mut w, c2s::STASH, &withdraw(0, SWORD, 1)).await;
    assert_eq!(slots(&info(&got)), [(1, 0, 4)]);
    let got = exchange(&mut r, &mut w, c2s::STASH, &client::stash::sort()).await;
    assert_eq!(slots(&info(&got)), [(0, 0, 4)]);

    // Đi xa Ngọc Nga: không dùng được, kho giữ nguyên.
    drop((r, w));
    store
        .update_player(id, Box::new(|p| p.character.map = 2))
        .await
        .unwrap();
    let (mut r, mut w) = login(addr, &user).await;
    enter(&mut r, &mut w).await;
    let got = exchange(&mut r, &mut w, c2s::STASH, &withdraw(0, 0, 4)).await;
    assert_eq!(notices(&got), ["Hãy đứng cạnh NPC giữ Kho đồ"]);
    assert_eq!(slots(&info(&got)), [(0, 0, 4)]);
    let p = store.player(id).await.unwrap().unwrap().1;
    let count = |v: &[BagItem], id: u32| {
        let of = v.iter().filter(|b| b.item_id == id);
        of.map(|b| b.qty as u32).sum::<u32>()
    };
    assert_eq!((count(&p.bag, SWORD), count(&p.stash, SWORD)), (1, 0));
    assert_eq!((count(&p.bag, 0), count(&p.stash, 0)), (6, 4));
}

#[tokio::test]
async fn stash_over_tcp() {
    flow(Arc::new(MemoryStore::default()), "mem").await;
}

#[tokio::test]
async fn stash_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let tag = game_core::common::time::now_ms() % 1_000_000;
    let store = PgStore::connect_with(&url, 2).await.unwrap();
    flow(Arc::new(store), &tag.to_string()).await;
}
