//! Cửa hàng Lôi Đài qua TCP (`docs/rules/arena.md#cửa-hàng-lôi-đài`, `docs/rules/shops.md#giới-hạn-tuần`): trả bằng Lệnh
//! bài Lôi Đài trong túi (chồng khoá trừ trước), món mua bị khoá, sau khi mua có túi, gói Shop mới mang đuôi (còn, giới hạn)
//! rồi "Đã mua <tên>"; mua quá lượt còn lại, hết lượt, không đủ Lệnh bài; sang thứ Hai lượt về đầy. Cả trên PostgreSQL.

mod common;

use std::sync::atomic::{AtomicBool, Ordering};
use std::sync::Arc;

use common::*;
use game_core::common::Date;
use game_core::data::{Catalog, Start};
use game_core::layout::Layouts;
use game_core::model::BagItem;
use game_core::shops::ShopRowDef;
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, BagRow};
use game_storage::{MemoryStore, PgStore, Store};

/// Thương nhân Lôi Đài (M29).
const NPC: u32 = 169;
const SHOP: u16 = 14;
const TOKEN: u32 = 716;
/// Ô cửa hàng của Đá cấp 5 (3 Lệnh bài, 3 lần mỗi tuần) và Tăng Kinh Nghiệm (36, 1 lần).
const STONE5: u32 = 1_000_000_003;
const EXP_BOOK: u32 = 1_000_000_008;

/// false: thứ Ba 08/12/2026; true: thứ Hai 14/12/2026 (tuần sau).
static NEXT_WEEK: AtomicBool = AtomicBool::new(false);

fn today() -> Date {
    let day = if NEXT_WEEK.load(Ordering::SeqCst) {
        14
    } else {
        8
    };
    Date {
        year: 2026,
        month: 12,
        day,
    }
}

fn world() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.start = Start {
        map: 29,
        x: 1568,
        y: 512,
    };
    // Không có chấm đỏ Phúc lợi sau EnterGame: test đọc đúng từng gói.
    cat.welfare = Default::default();
    // Đợt Lật hình của chủ game (admin production 12/12) có mốc: bỏ để không có gói LuckyMilestones sau EnterGame.
    cat.lucky_flip.milestones.clear();
    // Bảng đo DT1, DS1 (726 Dũng Sĩ Lôi Đài: giá, lượt project đặt); world.toml mang bảng chủ game chọn (admin production
    // 12/12: Đá cấp 5 giá 10, 100 lần mỗi tuần, thêm Bùa, Trứng, ...).
    let row = |slot, item, price, week| ShopRowDef {
        slot,
        item,
        price,
        currency: None,
        lock_rate: None,
        week,
    };
    cat.shops.iter_mut().find(|s| s.id == SHOP).unwrap().rows = vec![
        row(STONE5, 415, 3, 3),
        row(1_000_000_012, 416, 10, 3),
        row(1_000_000_004, 21, 10, 10),
        row(1_000_000_005, 16, 20, 3),
        row(EXP_BOOK, 7, 36, 1),
        row(1_000_000_011, 726, 30, 1),
    ];
    cat
}

fn token(slot: u8, qty: u16, locked: bool) -> BagItem {
    BagItem {
        slot,
        item_id: TOKEN,
        qty,
        locked,
        ..Default::default()
    }
}

fn notice(got: &[Frame]) -> String {
    client::notice(find(got, s2c::NOTICE)).unwrap()
}

fn shop(got: &[Frame]) -> client::ShopTab {
    let list = client::shop(find(got, s2c::SHOP)).unwrap();
    assert_eq!(list.npc, NPC);
    list.shops.into_iter().find(|s| s.id == SHOP).unwrap()
}

fn slots(got: &[Frame]) -> Vec<(u8, Option<BagRow>)> {
    client::bag_slots(find(got, s2c::BAG_SLOTS)).unwrap()
}

/// Lệnh bài trong túi: (số không khoá, số khoá).
async fn tokens(store: &Arc<dyn Store>, user: &str) -> (u32, u32) {
    let id = store.character(user).await.unwrap().unwrap().id;
    let mut n = (0, 0);
    store
        .update_player(
            id,
            Box::new(|p| {
                for b in p.bag.iter().filter(|b| b.item_id == TOKEN) {
                    if b.locked {
                        n.1 += b.qty as u32;
                    } else {
                        n.0 += b.qty as u32;
                    }
                }
            }),
        )
        .await
        .unwrap();
    n
}

async fn shop_flow(store: Arc<dyn Store>, user: &str, name: &str) {
    NEXT_WEEK.store(false, Ordering::SeqCst);
    let addr = start(store.clone(), world(), today, |s| {
        s.with_layouts(Layouts::default())
    })
    .await;
    let (mut r, mut w) = new_player(addr, user, name).await;
    let id = store.character(user).await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(|p| {
                p.bag = vec![token(0, 10, false), token(1, 3, true)];
            }),
        )
        .await
        .unwrap();

    let got = exchange(&mut r, &mut w, c2s::OPEN_SHOP, &NPC.to_be_bytes()).await;
    let tab = shop(&got);
    assert_eq!(
        (tab.name.as_str(), tab.pay_item, tab.rows.len()),
        ("Cửa hàng Lôi Đài", TOKEN, 6)
    );
    assert_eq!(
        tab.rows
            .iter()
            .map(|r| (r.item, r.currency, r.price))
            .collect::<Vec<_>>(),
        [
            (415, 3, 3),
            (416, 3, 10),
            (21, 3, 10),
            (16, 3, 20),
            (7, 3, 36),
            (726, 3, 30)
        ]
    );
    assert_eq!(tab.left, [(3, 3), (3, 3), (10, 10), (3, 3), (1, 1), (1, 1)]);

    // Mua 1 Đá cấp 5: 3 Lệnh bài khoá trừ trước, đá bị khoá; túi, rồi Shop mới, rồi lời báo.
    let buy = |slot, qty| client::buy(NPC, SHOP, slot, qty);
    let got = exchange(&mut r, &mut w, c2s::BUY, &buy(STONE5, 1)).await;
    let order: Vec<u16> = opcodes(&got)
        .into_iter()
        .filter(|o| [s2c::BAG_SLOTS, s2c::SHOP, s2c::NOTICE].contains(o))
        .collect();
    assert_eq!(order, [s2c::BAG_SLOTS, s2c::SHOP, s2c::NOTICE]);
    assert_eq!(notice(&got), "Đã mua Đá cấp 5");
    assert_eq!(shop(&got).left[0], (2, 3));
    let stone = slots(&got)
        .into_iter()
        .filter_map(|(_, b)| b)
        .find(|b| b.item_id == 415)
        .unwrap();
    assert_eq!((stone.qty, stone.locked), (1, true));
    assert_eq!(tokens(&store, user).await, (10, 0));

    // Quá lượt còn lại: không trừ gì.
    let got = exchange(&mut r, &mut w, c2s::BUY, &buy(STONE5, 3)).await;
    assert_eq!(notice(&got), "Tuần này chỉ còn mua được 2 Đá cấp 5");
    assert_eq!(tokens(&store, user).await, (10, 0));
    let got = exchange(&mut r, &mut w, c2s::BUY, &buy(STONE5, 2)).await;
    assert_eq!(notice(&got), "Đã mua 2 Đá cấp 5");
    assert_eq!(shop(&got).left[0], (0, 3));
    assert_eq!(tokens(&store, user).await, (4, 0));
    let got = exchange(&mut r, &mut w, c2s::BUY, &buy(STONE5, 1)).await;
    assert_eq!(notice(&got), "Đã hết lượt mua tuần này");

    // 4 Lệnh bài không đủ 36.
    let got = exchange(&mut r, &mut w, c2s::BUY, &buy(EXP_BOOK, 1)).await;
    assert_eq!(notice(&got), "Không đủ Lệnh bài Lôi Đài để thực hiện");
    assert!(!opcodes(&got).contains(&s2c::SHOP));
    assert_eq!(tokens(&store, user).await, (4, 0));

    // Lượt ghi trong database: đăng nhập lại vẫn hết lượt.
    drop((r, w));
    (r, w) = login(addr, user).await;
    enter(&mut r, &mut w).await;
    let got = exchange(&mut r, &mut w, c2s::OPEN_SHOP, &NPC.to_be_bytes()).await;
    assert_eq!(shop(&got).left[0], (0, 3));

    // Sang tuần (0 giờ thứ Hai): lượt về đầy, không cần việc chạy riêng.
    NEXT_WEEK.store(true, Ordering::SeqCst);
    let got = exchange(&mut r, &mut w, c2s::OPEN_SHOP, &NPC.to_be_bytes()).await;
    assert_eq!(shop(&got).left[0], (3, 3));
    let got = exchange(&mut r, &mut w, c2s::BUY, &buy(STONE5, 1)).await;
    assert_eq!(notice(&got), "Đã mua Đá cấp 5");
    assert_eq!(shop(&got).left[0], (2, 3));
    assert_eq!(tokens(&store, user).await, (1, 0));
    NEXT_WEEK.store(false, Ordering::SeqCst);
}

/// Bộ nhớ và PostgreSQL dùng chung `NEXT_WEEK`: chạy nối tiếp trong một test.
#[tokio::test]
async fn arena_shop_tokens_weekly_limits_and_reset() {
    shop_flow(Arc::new(MemoryStore::default()), "loidai_01", "LoiDaiMot").await;
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua PostgreSQL: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect(&url).await.unwrap();
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    shop_flow(Arc::new(pg), &format!("ld_{tag}"), &format!("Ld{tag}")).await;
}
