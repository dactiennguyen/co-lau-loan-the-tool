//! Đập trứng qua TCP (`docs/rules/open.md`): bảng phí, đập, các lần từ chối, cả trên PostgreSQL.

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::Catalog;
use game_core::model::BagItem;
use game_core::open::{self, NEED_ROOM};
use game_core::rng::Rng;
use game_protocol::{c2s, s2c, Frame};
use game_server::client;
use game_server::client::open as oc;
use game_storage::{MemoryStore, PgStore, Store};

const SEED: u64 = 42;
const EGG: u32 = 10003;

fn world() -> Catalog {
    let mut cat = Catalog::builtin();
    // Không có chấm đỏ Phúc lợi sau EnterGame: test đọc đúng từng gói.
    cat.welfare = Default::default();
    cat
}

fn notices(got: &[Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .into_iter()
        .map(|p| client::notice(p).unwrap())
        .collect()
}

async fn give(store: &Arc<dyn Store>, user: &str, bag: Vec<BagItem>, xu_khoa: u64) {
    let id = store.character(user).await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(move |p| {
                p.bag = bag;
                p.character.xu_khoa = xu_khoa;
            }),
        )
        .await
        .unwrap();
}

fn egg(slot: u8, qty: u16) -> BagItem {
    BagItem {
        slot,
        item_id: EGG,
        qty,
        locked: true,
        ..Default::default()
    }
}

async fn open_flow(store: Arc<dyn Store>, user: &str, name: &str) {
    let cat = world();
    let addr = start(store.clone(), cat.clone(), fixed_day, |s| s.with_seed(SEED)).await;
    let (mut r, mut w) = new_player(addr, user, name).await;
    give(&store, user, vec![egg(5, 3)], 1_200).await;

    let got = exchange(&mut r, &mut w, c2s::OPEN_FEES, &[]).await;
    assert_eq!(
        oc::open_fees(find(&got, s2c::OPEN_FEES)).unwrap(),
        [(10003, 500, 1), (10004, 2000, 1), (5, 5000, 0)]
    );

    // Kết nối đầu tiên của server: Rng::new(SEED ^ 1), mỗi lần đập lấy hai số.
    let mut dice = Rng::new(SEED ^ 1);
    let d = (dice.next_u64(), dice.next_u64());
    let (gift, qty) = open::pick(open::def(&cat, EGG).unwrap(), d);
    let got = exchange(&mut r, &mut w, c2s::OPEN_ITEM, &oc::open_item(5)).await;
    let res = oc::open_result(find(&got, s2c::OPEN_RESULT)).unwrap();
    assert_eq!(res, (EGG, gift.item, qty, 500, 1));
    let said = notices(&got);
    assert_eq!(
        said.last().unwrap(),
        "Đập Trứng Gà thành công, trừ 500 Xu khóa"
    );
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    let gained = if gift.item == 41 { qty as u64 } else { 0 };
    assert_eq!(info.character.xu_khoa, 1_200 - 500 + gained);
    let slots = client::bag_slots(find(&got, s2c::BAG_SLOTS)).unwrap();
    let egg_row = slots.iter().find(|(s, _)| *s == 5).unwrap();
    assert_eq!(egg_row.1.as_ref().unwrap().qty, 2);
    if gift.item != 41 {
        let new = slots
            .iter()
            .filter_map(|(_, row)| row.as_ref())
            .find(|row| row.item_id == gift.item)
            .unwrap();
        assert!(new.locked, "món ra từ trứng đã khoá");
    }

    // Thiếu Xu khóa (đặt lại ví còn 499).
    give(&store, user, vec![egg(5, 2)], 499).await;
    let got = exchange(&mut r, &mut w, c2s::OPEN_ITEM, &oc::open_item(5)).await;
    assert!(got.iter().all(|f| f.opcode != s2c::OPEN_RESULT));
    assert_eq!(notices(&got), ["Bạn không đủ Xu khóa để đập trứng"]);

    // Còn 2 ô trống: thiếu chỗ, không mất gì.
    let mut full = vec![egg(5, 2)];
    full.extend((0..42u8).filter(|s| *s != 5 && *s < 40).map(|s| BagItem {
        slot: s,
        item_id: 411,
        qty: 1,
        ..Default::default()
    }));
    give(&store, user, full, 10_000).await;
    let got = exchange(&mut r, &mut w, c2s::OPEN_ITEM, &oc::open_item(5)).await;
    assert_eq!(notices(&got), [NEED_ROOM]);
    let c = store.character(user).await.unwrap().unwrap();
    assert_eq!(c.xu_khoa, 10_000);
    let bag = store.bag(c.id).await.unwrap();
    assert_eq!(bag.iter().find(|b| b.slot == 5).unwrap().qty, 2);

    // Ô trống, món không mở được.
    let got = exchange(&mut r, &mut w, c2s::OPEN_ITEM, &oc::open_item(41)).await;
    assert_eq!(notices(&got), [open::NO_ITEM]);
    let got = exchange(&mut r, &mut w, c2s::OPEN_ITEM, &oc::open_item(0)).await;
    assert_eq!(notices(&got), ["Đá cấp 1 không mở được"]);
}

#[tokio::test]
async fn eggs_open_for_their_fee_and_refusals_cost_nothing() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    open_flow(store, "open_01", "Đập Trứng").await;
}

#[tokio::test]
async fn eggs_open_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect(&url).await.unwrap();
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    open_flow(Arc::new(pg), &format!("op_{tag}"), &format!("Trứng {tag}")).await;
}

#[tokio::test]
async fn a_bad_open_packet_closes_the_connection() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store, world(), fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "open_02", "Đập Trứng Hai").await;
    let f = call(&mut r, &mut w, c2s::OPEN_ITEM, &[1, 2]).await;
    assert_eq!(f.opcode, s2c::ERROR);
}
