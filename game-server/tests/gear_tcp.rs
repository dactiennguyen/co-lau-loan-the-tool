//! Chỉ số riêng từng món qua TCP (`docs/rules/items.md#chỉ-số-riêng-từng-món`): ItemDetail của món đang mặc và trong túi,
//! mã bốc giữ nguyên qua database, cả trên PostgreSQL.

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::{Catalog, EquipSlot};
use game_core::gear;
use game_core::model::{BagItem, Equipped};
use game_protocol::{c2s, s2c};
use game_server::client;
use game_server::client::gear as gc;
use game_storage::{MemoryStore, PgStore, Store};

/// `CommonError::SlotEmpty` (`common.slot_empty`).
const SLOT_EMPTY: &str = "Ô này không có đồ";

fn world() -> Catalog {
    let mut cat = Catalog::measured();
    cat.welfare = Default::default();
    // Không có đợt Lật hình (world.toml chủ game bật, admin production 12/12): không có LuckyMilestones sau EnterGame.
    cat.lucky_flip.milestones.clear();
    cat
}

/// Vũ khí bậc 51 bốc chỉ số được.
fn weapon51(cat: &Catalog) -> u32 {
    cat.items
        .iter()
        .find(|i| {
            i.equip
                .as_ref()
                .is_some_and(|e| e.slot == EquipSlot::Weapon && e.level == 51)
                && gear::rollable(cat, i.id)
        })
        .expect("có vũ khí bậc 51 bốc được")
        .id
}

async fn detail_flow(store: Arc<dyn Store>, user: &str, name: &str) {
    let cat = world();
    let id = weapon51(&cat);
    let addr = start(store.clone(), cat.clone(), fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, user, name).await;
    let cid = store.character(user).await.unwrap().unwrap().id;
    store
        .update_player(
            cid,
            Box::new(move |p| {
                p.bag = vec![BagItem {
                    slot: 7,
                    item_id: id,
                    qty: 1,
                    plus: 4,
                    element: 2,
                    quality: 3,
                    roll: 3_000_000_001,
                    ..Default::default()
                }];
                p.equipment = vec![Equipped {
                    slot: 0,
                    item_id: id,
                    durability: 50,
                    quality: 1,
                    roll: 0,
                    ..Default::default()
                }];
            }),
        )
        .await
        .unwrap();
    assert_eq!(
        store.bag(cid).await.unwrap()[0].roll,
        3_000_000_001,
        "mã bốc lưu được cả số > i32"
    );

    let got = exchange(&mut r, &mut w, c2s::ITEM_DETAIL, &gc::item_detail(1, 7)).await;
    let d = gc::read_item_detail(find(&got, s2c::ITEM_DETAIL)).unwrap();
    assert_eq!(
        (d.place, d.slot, d.item_id, d.quality, d.plus, d.element, d.tier),
        (1, 7, id, 3, 4, 2, 51)
    );
    assert_eq!(d.name, cat.item_name(id));
    let want: Vec<(u8, String, u32, u32)> = gear::lines(&cat, id, 3_000_000_001, 3, 4)
        .iter()
        .map(|l| (l.stat.code(), game_i18n::vi(&l.stat), l.base, l.plus))
        .collect();
    assert_eq!(d.lines, want);
    assert!(d.lines.len() >= 2, "chính + phụ: {:?}", d.lines);

    // Bản ghi món của Bag mang sẵn chỉ số như game gốc: mã it0, giá trị là tổng gốc + cường hoá, khớp ItemDetail.
    let sorted = exchange(&mut r, &mut w, c2s::SORT_BAG, &[]).await;
    let rows = client::bag_slots(find(&sorted, s2c::BAG_SLOTS)).unwrap();
    let row = rows
        .iter()
        .find_map(|(_, b)| b.as_ref().filter(|b| b.item_id == id))
        .unwrap();
    let totals: Vec<(u8, u32)> = want.iter().map(|l| (l.0, l.2 + l.3)).collect();
    assert_eq!(row.stats, totals);
    // Số chủ game chọn (admin production 12/12): Sử Thi đúng hệ +10%, bộ cùng hệ bậc đầu 2 món; trước đó 5%, 4 món.
    let b = gc::read_gear_bonus(find(&got, s2c::GEAR_BONUS)).unwrap();
    assert_eq!(
        (b.place, b.slot, b.element, b.match_percent, b.set_need),
        (1, 7, 2, 10, 2),
        "Sử Thi: đúng hệ 10%, tính vào bộ từ 2 món"
    );

    let got = exchange(&mut r, &mut w, c2s::ITEM_DETAIL, &gc::item_detail(0, 0)).await;
    let d = gc::read_item_detail(find(&got, s2c::ITEM_DETAIL)).unwrap();
    let eq = cat.item(id).unwrap().equip.clone().unwrap();
    assert!(d
        .lines
        .iter()
        .any(|l| l.0 == gear::Stat::Attack.code() && l.2 == eq.attack));
    assert!(
        d.lines
            .iter()
            .all(|l| l.2 == gear::value(&eq, gear::Stat::from_code(l.0).unwrap()) && l.3 == 0),
        "mã 0: chỉ số của bảng"
    );

    let got = exchange(&mut r, &mut w, c2s::ITEM_DETAIL, &gc::item_detail(1, 30)).await;
    assert!(got.iter().all(|f| f.opcode != s2c::ITEM_DETAIL));
    assert_eq!(client::notice(find(&got, s2c::NOTICE)).unwrap(), SLOT_EMPTY);
}

#[tokio::test]
async fn item_detail_shows_the_rolled_lines_and_the_plus() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    detail_flow(store, "gear_01", "ChiSoMot").await;
}

#[tokio::test]
async fn item_detail_on_postgres() {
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
    detail_flow(Arc::new(pg), &format!("ge_{tag}"), &format!("ChiSo{tag}")).await;
}

#[tokio::test]
async fn a_bad_item_detail_packet_closes_the_connection() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store, world(), fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "gear_02", "ChiSoHai").await;
    let f = call(&mut r, &mut w, c2s::ITEM_DETAIL, &[3, 0]).await;
    assert_eq!(f.opcode, s2c::ERROR);
}
