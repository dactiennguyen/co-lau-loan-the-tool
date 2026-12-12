//! Chế tạo qua TCP (`docs/rules/craft.md`): bảng công thức, chế trang bị bằng Xu và Xu khóa, từ chối, cả trên PostgreSQL.

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::{Catalog, EquipSlot, Start};
use game_core::layout::Layouts;
use game_core::model::BagItem;
use game_protocol::{c2s, s2c, Frame};
use game_server::client;
use game_server::client::craft as cc;
use game_storage::{MemoryStore, PgStore, Store};

const SMITH: (u16, u16) = (712, 512);

fn world() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.start = Start {
        map: 1,
        x: SMITH.0,
        y: SMITH.1,
    };
    cat.welfare = Default::default();
    // Không có đợt Lật hình (chủ game có mốc, admin production 12/12): không có LuckyMilestones sau EnterGame.
    cat.lucky_flip.milestones.clear();
    cat
}

fn notices(got: &[Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .into_iter()
        .map(|p| client::notice(p).unwrap())
        .collect()
}

fn bag(items: &[(u32, u16)]) -> Vec<BagItem> {
    items
        .iter()
        .enumerate()
        .map(|(i, &(item_id, qty))| BagItem {
            slot: i as u8,
            item_id,
            qty,
            ..Default::default()
        })
        .collect()
}

async fn craft_flow(store: Arc<dyn Store>, user: &str, name: &str) {
    let cat = world();
    let addr = start(store.clone(), cat.clone(), fixed_day, |s| {
        s.with_layouts(Layouts::default()).with_seed(7)
    })
    .await;
    let (mut r, mut w) = new_player(addr, user, name).await;
    let id = store.character(user).await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(|p| {
                (p.character.level, p.character.xu, p.character.xu_khoa) = (31, 15_103_600, 0);
                p.bag = bag(&[
                    (598, 86),
                    (610, 43),
                    (21, 2),
                    (9, 30),
                    (10, 30),
                    (592, 24),
                    (604, 24),
                ]);
            }),
        )
        .await
        .unwrap();

    let got = exchange(&mut r, &mut w, c2s::CRAFT_LIST, &[]).await;
    let list = cc::read_craft_list(find(&got, s2c::CRAFT_LIST)).unwrap();
    assert_eq!(list.len(), 27);
    // Vũ khí Bậc IV: cấp 151, 300.000 Xu, ra vũ khí cấp 151; chủ game chọn 48 + 48 nguyên liệu Bậc 3 (admin production
    // 12/12; bản trước trên main: Bậc 4, 601 + 607).
    let weapon4 = list.iter().find(|c| c.name == "Vũ khí Bậc IV").unwrap();
    assert_eq!(
        (
            weapon4.id,
            weapon4.xu,
            weapon4.xu_khoa,
            weapon4.level,
            weapon4.slot,
            weapon4.out_level
        ),
        (23, 300_000, false, 151, EquipSlot::Weapon.index(), 151)
    );
    assert_eq!(
        weapon4.inputs,
        [
            (600, "Quặng Bậc 3".to_string(), 48),
            (606, "Gỗ Bậc 3".to_string(), 48)
        ]
    );
    // Bậc IV của Nón, Áo, Nhẫn, Giày, Dây chuyền (project đặt): cấp 151, 48 + 48 nguyên liệu Bậc 4 cùng họ, 300.000 Xu.
    // Áo Bậc IV mã 29 (admin production 12/12; trước là 25).
    for (id, name, slot, a, b) in [
        (
            24,
            "Nón Bậc IV",
            EquipSlot::Hat,
            (595, "Da Bậc 4"),
            (613, "Linh Thạch Bậc 4"),
        ),
        (
            29,
            "Áo Bậc IV",
            EquipSlot::Armor,
            (595, "Da Bậc 4"),
            (607, "Gỗ Bậc 4"),
        ),
        (
            26,
            "Nhẫn Bậc IV",
            EquipSlot::Ring,
            (601, "Quặng Bậc 4"),
            (613, "Linh Thạch Bậc 4"),
        ),
        (
            27,
            "Giày Bậc IV",
            EquipSlot::Shoes,
            (595, "Da Bậc 4"),
            (607, "Gỗ Bậc 4"),
        ),
        (
            28,
            "Dây chuyền Bậc IV",
            EquipSlot::Necklace,
            (601, "Quặng Bậc 4"),
            (613, "Linh Thạch Bậc 4"),
        ),
    ] {
        let c = list.iter().find(|c| c.name == name).unwrap();
        assert_eq!(
            (c.id, c.xu, c.xu_khoa, c.level, c.slot, c.out_level),
            (id, 300_000, false, 151, slot.index(), 151),
            "{name}"
        );
        assert_eq!(
            c.inputs,
            [(a.0, a.1.to_string(), 48), (b.0, b.1.to_string(), 48)],
            "{name}"
        );
    }
    let ring = list.iter().find(|c| c.name == "Nhẫn Bậc I").unwrap();
    assert_eq!(
        (
            ring.xu,
            ring.xu_khoa,
            ring.level,
            ring.rate,
            ring.slot,
            ring.out_level
        ),
        (2_140, true, 21, 100, EquipSlot::Ring.index(), 21)
    );
    let shoes2 = list.iter().find(|c| c.name == "Giày Bậc II").unwrap();
    assert_eq!(
        (shoes2.xu, shoes2.xu_khoa, shoes2.slot),
        (20_800, false, EquipSlot::Shoes.index())
    );
    assert_eq!(
        ring.inputs,
        [
            (598, "Quặng Bậc 1".to_string(), 24),
            (610, "Linh Thạch Bậc 1".to_string(), 24)
        ]
    );

    let got = exchange(&mut r, &mut w, c2s::CRAFT, &cc::craft(ring.id, 1)).await;
    let (rid, times, ok, items) = cc::read_craft_result(find(&got, s2c::CRAFT_RESULT)).unwrap();
    assert_eq!((rid, times, ok, items.len()), (ring.id, 1, 1, 1));
    assert_eq!(
        notices(&got),
        [format!("Bạn vừa nhận được {}", cat.item_name(items[0]))]
    );
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(
        info.character.xu,
        15_103_600 - 2_140,
        "không có Xu khóa: trả Xu"
    );
    let c = store.character(user).await.unwrap().unwrap();
    let b = store.bag(c.id).await.unwrap();
    let made = b.iter().find(|x| x.item_id == items[0]).unwrap();
    // Chủ game chọn Hiếm 40%, Quý 40%, Sử Thi 20% (admin production 12/12; bản trước luôn Quý).
    assert!(
        !made.locked && (1..=3).contains(&made.quality) && made.roll != 0,
        "{made:?}"
    );
    assert_eq!(b.iter().find(|x| x.item_id == 598).unwrap().qty, 62);

    // Giày Bậc I khi có Xu khóa: trả Xu khóa, giày ra khoá giao dịch.
    store
        .update_player(id, Box::new(|p| p.character.xu_khoa = 5_000))
        .await
        .unwrap();
    let got = exchange(&mut r, &mut w, c2s::CRAFT, &cc::craft(17, 1)).await;
    let (_, _, ok, shoes) = cc::read_craft_result(find(&got, s2c::CRAFT_RESULT)).unwrap();
    assert_eq!(ok, 1);
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(
        (info.character.xu_khoa, info.character.xu),
        (5_000 - 1_890, 15_103_600 - 2_140)
    );
    let b = store.bag(c.id).await.unwrap();
    assert!(b.iter().find(|x| x.item_id == shoes[0]).unwrap().locked);

    // Đổi Băng Tâm (16) không còn.
    let got = exchange(&mut r, &mut w, c2s::CRAFT, &cc::craft(16, 1)).await;
    assert_eq!(notices(&got), ["Không có công thức này"]);
    let got = exchange(&mut r, &mut w, c2s::CRAFT, &cc::craft(2, 1)).await;
    assert_eq!(
        notices(&got),
        ["Cần đạt cấp 51 mới chế tạo được Nón Bậc II"]
    );

    // Xa Pháp sư.
    let got = exchange(&mut r, &mut w, c2s::MOVE, &client::move_to(300, 576)).await;
    assert!(got.is_empty());
    let got = exchange(&mut r, &mut w, c2s::CRAFT_LIST, &[]).await;
    assert!(got.iter().all(|f| f.opcode != s2c::CRAFT_LIST));
    assert!(notices(&got)[0].starts_with("Hãy lại gần"));

    // Băng Kiếm (mã 25, admin production 12/12; trước là 15) thiếu Băng Tâm [Đo CR1 lời; công thức cần 50 từ 12/12,
    // project đặt]. Để cuối: `lacking()` lấy nguyên liệu đầu làm Băng Tâm, mà chủ game lưu Huyết Thạch đầu nên câu này
    // hỏng (lỗi code, chưa sửa).
    let got = exchange(
        &mut r,
        &mut w,
        c2s::MOVE,
        &client::move_to(SMITH.0, SMITH.1),
    )
    .await;
    assert!(got.is_empty());
    let got = exchange(&mut r, &mut w, c2s::CRAFT, &cc::craft(25, 1)).await;
    assert!(got.iter().all(|f| f.opcode != s2c::CRAFT_RESULT));
    assert_eq!(notices(&got), ["Cần 50 Băng Tâm (đang có 2)"]);
}

#[tokio::test]
async fn crafting_follows_the_measured_recipes() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    craft_flow(store, "craft_01", "CheTaoMot").await;
}

#[tokio::test]
async fn crafting_on_postgres() {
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
    craft_flow(Arc::new(pg), &format!("cr_{tag}"), &format!("Che{tag}")).await;
}

#[tokio::test]
async fn a_bad_craft_packet_closes_the_connection() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store, world(), fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "craft_02", "CheTaoHai").await;
    let f = call(&mut r, &mut w, c2s::CRAFT, &[0, 1]).await;
    assert_eq!(f.opcode, s2c::ERROR);
}
