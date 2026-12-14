//! Túi vải, Tẩy Tủy Đan, Tẩy Kinh Đan qua TCP (`docs/rules/items.md#túi-vải`,
//! `docs/rules/characters.md#tẩy-điểm`): mua bằng Ken, dùng theo thứ tự cấp, ô 42+ dùng được, trần 90 ô, tẩy điểm,
//! không dùng trong trận; cả trên PostgreSQL.

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::{Catalog, Start};
use game_core::model::{BagItem, Player, SkillLevel};
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, BagRow};
use game_storage::{MemoryStore, PgStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

const MERCHANT: (u32, u16, u16) = (106, 576, 416);
const LUONG_SHOP: u16 = 8;
const NON_LA: u32 = 48;

fn world(at: (u16, u16, u16)) -> Catalog {
    let mut cat = Catalog::builtin();
    cat.start = Start {
        map: at.0,
        x: at.1,
        y: at.2,
    };
    // Không có chấm đỏ Phúc lợi sau EnterGame: test đọc đúng từng gói.
    cat.welfare = Default::default();
    // Không có đợt Lật hình (world.toml chủ game bật, admin production 12/12): không có LuckyMilestones sau EnterGame.
    cat.lucky_flip.milestones.clear();
    cat
}

fn item(slot: u8, item_id: u32, qty: u16) -> BagItem {
    BagItem {
        slot,
        item_id,
        qty,
        durability: Catalog::builtin().max_durability(item_id),
        ..Default::default()
    }
}

async fn edit(store: &Arc<dyn Store>, user: &str, f: impl FnOnce(&mut Player) + Send + 'static) {
    let id = store.character(user).await.unwrap().unwrap().id;
    store.update_player(id, Box::new(f)).await.unwrap();
}

async fn use_at(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf, slot: u8) -> Vec<Frame> {
    exchange(r, w, c2s::USE_ITEM, &client::use_item(slot)).await
}

fn notices(got: &[Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .into_iter()
        .map(|p| client::notice(p).unwrap())
        .collect()
}

fn info(got: &[Frame]) -> client::Info {
    client::character_info(find(got, s2c::CHARACTER_INFO)).unwrap()
}

fn bag(got: &[Frame]) -> (u8, Vec<BagRow>) {
    client::bag(find(got, s2c::BAG)).unwrap()
}

fn slot_rows(got: &[Frame]) -> Vec<(u8, Option<(u32, u16)>)> {
    client::bag_slots(find(got, s2c::BAG_SLOTS))
        .unwrap()
        .into_iter()
        .map(|(s, r)| (s, r.map(|r| (r.item_id, r.qty))))
        .collect()
}

async fn bag_flow(store: Arc<dyn Store>, user: &str, name: &str) {
    let addr = start(
        store.clone(),
        world((1, MERCHANT.1, MERCHANT.2)),
        fixed_day,
        |s| s,
    )
    .await;
    let (mut r, mut w) = new_player(addr, user, name).await;
    // Ô 0 Túi vải cấp 2, ô 1–40 nón (không xếp chồng), ô 41 còn trống.
    edit(&store, user, |p| {
        p.character.luong = 500;
        p.bag = std::iter::once(item(0, 433, 1))
            .chain((1..=40).map(|s| item(s, NON_LA, 1)))
            .collect();
    })
    .await;

    // Sai thứ tự: chỉ có Notice, không mất món.
    let got = use_at(&mut r, &mut w, 0).await;
    assert_eq!(opcodes(&got), [s2c::NOTICE]);
    assert_eq!(notices(&got), ["Phải dùng Túi vải cấp 1 trước"]);

    // Mua 2 Túi vải cấp 1 ở Cửa hàng [Ken] (ô 307, 1 Ken: chủ game chọn, admin production 12/12; trước đó 10): vào ô
    // 41, ô cuối của 42 ô.
    let got = exchange(
        &mut r,
        &mut w,
        c2s::BUY,
        &client::buy(MERCHANT.0, LUONG_SHOP, 307, 2),
    )
    .await;
    assert_eq!(notices(&got), ["Bạn vừa mua thành công! 2 Túi vải cấp 1"]);
    assert_eq!(info(&got).character.luong, 498);
    assert_eq!(slot_rows(&got), [(41, Some((432, 2)))]);

    // Túi đã đủ 42 ô.
    let got = exchange(
        &mut r,
        &mut w,
        c2s::BUY,
        &client::buy(MERCHANT.0, LUONG_SHOP, 305, 1),
    )
    .await;
    assert_eq!(
        notices(&got),
        ["Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa"]
    );

    // Dùng cấp 1: sức chứa đổi nên server gửi lại cả túi (Bag), không phải BagSlots.
    let got = use_at(&mut r, &mut w, 41).await;
    assert_eq!(
        notices(&got),
        ["Đã dùng Túi vải cấp 1: hành trang thêm 6 ô (48/90 ô)"]
    );
    assert!(all(&got, s2c::BAG_SLOTS).is_empty());
    let (cap, rows) = bag(&got);
    assert_eq!(cap, 48);
    assert_eq!(rows.len(), 42);
    assert_eq!(
        rows.iter()
            .find(|b| b.slot == 41)
            .map(|b| (b.item_id, b.qty)),
        Some((432, 1))
    );
    let got = use_at(&mut r, &mut w, 41).await;
    assert_eq!(notices(&got), ["Đã dùng Túi vải cấp 1 rồi"]);

    // Ô 42 dùng được: Tẩy Tủy Đan mua bằng Ken (ô 305, 2 Ken: chủ game chọn; trước đó 30) vào đó.
    let got = exchange(
        &mut r,
        &mut w,
        c2s::BUY,
        &client::buy(MERCHANT.0, LUONG_SHOP, 305, 1),
    )
    .await;
    assert_eq!(notices(&got), ["Bạn vừa mua thành công! 1 Tẩy Tủy Đan"]);
    assert_eq!(info(&got).character.luong, 496);
    assert_eq!(slot_rows(&got), [(42, Some((47, 1)))]);

    // Giờ cấp 2 dùng được.
    let got = use_at(&mut r, &mut w, 0).await;
    assert_eq!(
        notices(&got),
        ["Đã dùng Túi vải cấp 2: hành trang thêm 6 ô (54/90 ô)"]
    );
    assert_eq!(bag(&got).0, 54);

    // Tẩy Tủy Đan: cấp 30 có 116 điểm, đã cộng 106.
    edit(&store, user, |p| {
        let c = &mut p.character;
        (c.level, c.points, c.alloc) = (30, 10, [40, 30, 20, 16]);
    })
    .await;
    let got = use_at(&mut r, &mut w, 42).await;
    assert_eq!(
        notices(&got),
        ["Đã dùng Tẩy Tủy Đan: nhận lại 106 điểm tiềm năng"]
    );
    let c = info(&got).character;
    assert_eq!((c.points, c.alloc), (116, [0; 4]));
    assert_eq!(slot_rows(&got), [(42, None)], "dùng xong mất món");
    let got = use_at(&mut r, &mut w, 41).await;
    assert_eq!(notices(&got), ["Đã dùng Túi vải cấp 1 rồi"]);

    // Tẩy Kinh Đan: Hỏa Cầu Thuật cấp 12 tốn 10 × 1 + 2 × 2 = 14 điểm.
    edit(&store, user, |p| {
        p.character.skill_points = 1;
        p.skills = vec![SkillLevel {
            skill_id: 1000,
            level: 12,
        }];
        p.bag.push(item(43, 645, 1));
    })
    .await;
    let got = use_at(&mut r, &mut w, 43).await;
    assert_eq!(
        notices(&got),
        ["Đã dùng Tẩy Kinh Đan: nhận lại 14 điểm kỹ năng"]
    );
    assert_eq!(info(&got).character.skill_points, 15);
    let skills = client::skills(find(&got, s2c::SKILLS)).unwrap();
    assert!(skills.iter().all(|k| k.level == 0), "mọi kỹ năng về cấp 0");
    assert_eq!(slot_rows(&got), [(43, None)]);

    // Trần 90 ô: từ 84 ô, Túi vải cấp 5 dùng được một lần nữa.
    edit(&store, user, |p| {
        p.character.bag_extra = 42;
        p.bag.push(item(83, 621, 2));
    })
    .await;
    let got = use_at(&mut r, &mut w, 83).await;
    assert_eq!(
        notices(&got),
        ["Đã dùng Túi vải cấp 5: hành trang thêm 6 ô (90/90 ô)"]
    );
    let (cap, rows) = bag(&got);
    assert_eq!(cap, 90);
    assert_eq!(rows.iter().find(|b| b.slot == 83).map(|b| b.qty), Some(1));
    let got = use_at(&mut r, &mut w, 83).await;
    assert_eq!(notices(&got), ["Hành trang đã đạt tối đa 90 ô"]);
    let c = store.character(user).await.unwrap().unwrap();
    assert_eq!(c.bag_extra, 48);
    let saved = store.bag(c.id).await.unwrap();
    assert_eq!(saved.iter().find(|b| b.slot == 83).map(|b| b.qty), Some(1));

    // Vào game lại: Bag mang sức chứa đã lưu.
    drop((r, w));
    let (mut r, mut w) = login(addr, user).await;
    let f = call(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(client::enter_result(&f.payload), Some(true));
    let mut cap = None;
    while cap.is_none() {
        let f = client::read_frame(&mut r).await.unwrap();
        if f.opcode == s2c::BAG {
            cap = client::bag(&f.payload).map(|b| b.0);
        }
    }
    assert_eq!(cap, Some(90));
}

#[tokio::test]
async fn bag_cloth_and_resets_over_tcp() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    bag_flow(store, "tui_vai_01", "TuiVaiMot").await;
}

#[tokio::test]
async fn bag_cloth_and_resets_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect(&url).await.unwrap();
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 1_000_000;
    let store: Arc<dyn Store> = Arc::new(pg);
    bag_flow(store, &format!("tv_{tag}"), &format!("TuiVai{tag}")).await;
}

#[tokio::test]
async fn bag_cloth_and_resets_are_refused_in_battle() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let sp = Catalog::builtin()
        .spawns
        .iter()
        .find(|s| s.map == 1)
        .unwrap()
        .clone();
    let addr = start(store.clone(), world((sp.map, sp.x, sp.y)), fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "tui_vai_02", "TuiVaiHai").await;
    edit(&store, "tui_vai_02", |p| {
        p.character.alloc = [1, 0, 0, 0];
        p.bag = vec![item(0, 432, 1), item(1, 47, 1), item(2, 645, 1)];
    })
    .await;
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(sp.id)).await;
    let b = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    assert_eq!(b.first, 0, "người chơi đi trước");
    for (slot, name) in [
        (0, "Túi vải cấp 1"),
        (1, "Tẩy Tủy Đan"),
        (2, "Tẩy Kinh Đan"),
    ] {
        let got = exchange(
            &mut r,
            &mut w,
            c2s::USE_ITEM,
            &client::battle_use_item(slot, 0),
        )
        .await;
        assert_eq!(notices(&got), [format!("{name} chỉ dùng được ngoài trận")]);
    }
    let c = store.character("tui_vai_02").await.unwrap().unwrap();
    assert_eq!((c.bag_extra, c.alloc), (0, [1, 0, 0, 0]));
    assert_eq!(store.bag(c.id).await.unwrap().len(), 3, "không mất món nào");
}

#[tokio::test]
async fn a_worn_pet_is_saved_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 1_000_000;
    let (user, name) = (format!("pet_{tag}"), format!("ThuCung{tag}"));
    let store: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    let addr = start(
        store.clone(),
        world((1, MERCHANT.1, MERCHANT.2)),
        fixed_day,
        |s| s,
    )
    .await;
    let (mut r, mut w) = new_player(addr, &user, &name).await;
    edit(&store, &user, |p| p.bag = vec![item(0, 424, 1)]).await;

    exchange(&mut r, &mut w, c2s::EQUIP, &[0]).await;
    let worn = Arc::new(std::sync::Mutex::new(Vec::new()));
    let seen = worn.clone();
    edit(&store, &user, move |p| {
        *seen.lock().unwrap() = p.equipment.iter().map(|e| (e.slot, e.item_id)).collect()
    })
    .await;
    assert_eq!(
        *worn.lock().unwrap(),
        vec![(6, 424)],
        "Chồn nhỏ nằm ở ô 6 trong database"
    );
}

#[tokio::test]
async fn a_worn_wing_and_hide_hat_are_saved_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 1_000_000;
    let (user, name) = (format!("wing_{tag}"), format!("DeoCanh{tag}"));
    let store: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    let addr = start(
        store.clone(),
        world((1, MERCHANT.1, MERCHANT.2)),
        fixed_day,
        |s| s,
    )
    .await;
    let (mut r, mut w) = new_player(addr, &user, &name).await;
    edit(&store, &user, |p| {
        p.character.level = 101;
        p.bag = vec![item(0, 393, 1), item(1, 424, 1)];
    })
    .await;

    exchange(&mut r, &mut w, c2s::EQUIP, &[0]).await;
    exchange(&mut r, &mut w, c2s::EQUIP, &[1]).await;
    let got = exchange(&mut r, &mut w, c2s::HIDE_HAT, &client::hide_hat(true)).await;
    assert!(info(&got).character.hide_hat);
    let saved = Arc::new(std::sync::Mutex::new((Vec::new(), false)));
    let seen = saved.clone();
    edit(&store, &user, move |p| {
        *seen.lock().unwrap() = (
            p.equipment.iter().map(|e| (e.slot, e.item_id)).collect(),
            p.character.hide_hat,
        )
    })
    .await;
    assert_eq!(
        *saved.lock().unwrap(),
        (vec![(6, 424), (7, 393)], true),
        "Cánh Tiên ở ô 7 cạnh thú, Ẩn Nón lưu trong database"
    );
}

/// Migration 0035: hai bình mẫu của server (1 Bình máu nhỏ, 2 Bình nội lực nhỏ; start_items cũ cho mỗi nhân vật 10 bình)
/// game gốc không có nên client vẽ chữ thay icon. Sau migration chúng là Hoàn Linh Dược (0), Kim Đan Dược (10001) cùng
/// số lượng, trong túi lẫn trong thư; Kiếm gỗ (3) giữ nguyên.
#[tokio::test]
async fn sample_potions_become_game_potions_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 1_000_000;
    let (user, name) = (format!("binh_{tag}"), format!("BinhMau{tag}"));
    let pg = PgStore::connect(&url).await.unwrap();
    let pool = pg.pool().clone();
    let store: Arc<dyn Store> = Arc::new(pg);
    let addr = start(
        store.clone(),
        world((1, MERCHANT.1, MERCHANT.2)),
        fixed_day,
        |s| s,
    )
    .await;
    drop(new_player(addr, &user, &name).await);
    tokio::time::sleep(std::time::Duration::from_millis(300)).await;
    edit(&store, &user, |p| {
        p.bag = vec![item(0, 1, 10), item(1, 2, 10), item(2, 3, 1)]
    })
    .await;
    let me = store.character(&user).await.unwrap().unwrap().id;
    let gift = game_core::mail::NewMail {
        title: "Quà".into(),
        sender: "Hệ thống".into(),
        items: vec![game_core::mail::MailItem {
            item_id: 1,
            qty: 10,
            ..Default::default()
        }],
        ..Default::default()
    };
    let mail = store.send_mail(me, gift, 1).await.unwrap().unwrap().id;

    sqlx::raw_sql(include_str!(
        "../crates/storage/migrations/0035_sample_potions_to_game_items.sql"
    ))
    .execute(&pool)
    .await
    .unwrap();

    let (mut r, mut w) = login(addr, &user).await;
    let got = exchange(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    let rows: Vec<(u8, u32, String, u16)> = bag(&got)
        .1
        .into_iter()
        .map(|b| (b.slot, b.item_id, b.name, b.qty))
        .collect();
    assert_eq!(
        rows,
        [
            (0, 0, "Hoàn Linh Dược".to_string(), 10),
            (1, 10001, "Kim Đan Dược".to_string(), 10),
            (2, 3, "Kiếm gỗ".to_string(), 1),
        ]
    );
    let opened = store.open_mail(me, mail).await.unwrap().unwrap();
    assert_eq!(
        opened
            .items
            .iter()
            .map(|i| (i.item_id, i.qty))
            .collect::<Vec<_>>(),
        [(0, 10)],
        "quà trong thư cũng thành Hoàn Linh Dược"
    );
}
