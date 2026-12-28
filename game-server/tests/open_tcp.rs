//! Đập trứng qua TCP (`docs/rules/open.md`): bảng phí, đập, các lần từ chối, cả trên PostgreSQL.

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::Catalog;
use game_core::model::BagItem;
use game_core::open;
use game_core::rng::Rng;
use game_protocol::{c2s, s2c, Frame};
use game_server::client;
use game_server::client::open as oc;
use game_storage::{MemoryStore, PgStore, Store};

/// `CommonError::SlotEmpty` (`common.slot_empty`).
const SLOT_EMPTY: &str = "Ô này không có đồ";

const SEED: u64 = 42;
const EGG: u32 = 10003;
/// Câu người chơi thấy (`crates/i18n/locales/open/vi.toml`).
const NEED_ROOM: &str = "Cần ít nhất 3 ô trống trong hành trang để đập trứng";

fn world() -> Catalog {
    let mut cat = Catalog::measured();
    // Không có chấm đỏ Phúc lợi sau EnterGame: test đọc đúng từng gói.
    cat.welfare = Default::default();
    // Không có đợt Lật hình (world.toml chủ game bật, admin production 12/12): không có LuckyMilestones sau EnterGame.
    cat.lucky_flip.milestones.clear();
    cat
}

fn notices(got: &[Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .into_iter()
        .map(|p| client::notice(p).unwrap())
        .collect()
}

async fn give(store: &Arc<dyn Store>, user: &str, bag: Vec<BagItem>, xu: u64) {
    let id = store.character(user).await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(move |p| {
                p.bag = bag;
                p.character.xu = xu;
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
        [
            (10003, 500, 0),
            (10004, 2000, 0),
            (5, 5000, 0),
            (6, 15000, 0),
            (12, 35000, 0)
        ],
        "chỉ món có phí, như s2c/1272 của game gốc"
    );

    // Kết nối đầu tiên của server: Rng::new(SEED ^ 1), mỗi lần đập lấy ba số (hai số đầu chọn quà).
    let mut dice = Rng::new(SEED ^ 1);
    let d = (dice.next_u64(), dice.next_u64());
    let (gift, qty) = open::pick(open::def(&cat, EGG).unwrap(), d);
    let got = exchange(&mut r, &mut w, c2s::OPEN_ITEM, &oc::open_item(5)).await;
    let res = oc::open_result(find(&got, s2c::OPEN_RESULT)).unwrap();
    let gift = gift.item.unwrap();
    assert_eq!(res, (EGG, gift, qty, 500, 0));
    let said = notices(&got);
    assert_eq!(said.last().unwrap(), "Đập Trứng Gà thành công, trừ 500 Xu");
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    let gained = if gift == 40 { qty as u64 } else { 0 };
    assert_eq!(info.character.xu, 1_200 - 500 + gained);
    let slots = client::bag_slots(find(&got, s2c::BAG_SLOTS)).unwrap();
    let egg_row = slots.iter().find(|(s, _)| *s == 5).unwrap();
    assert_eq!(egg_row.1.as_ref().unwrap().qty, 2);
    if gift != 40 {
        let new = slots
            .iter()
            .filter_map(|(_, row)| row.as_ref())
            .find(|row| row.item_id == gift)
            .unwrap();
        assert!(new.locked, "món ra từ trứng đã khoá");
    }

    // Thiếu Xu (đặt lại ví còn 499).
    give(&store, user, vec![egg(5, 2)], 499).await;
    let got = exchange(&mut r, &mut w, c2s::OPEN_ITEM, &oc::open_item(5)).await;
    assert!(got.iter().all(|f| f.opcode != s2c::OPEN_RESULT));
    assert_eq!(notices(&got), ["Bạn không đủ Xu để đập trứng"]);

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
    assert_eq!(c.xu, 10_000);
    let bag = store.bag(c.id).await.unwrap();
    assert_eq!(bag.iter().find(|b| b.slot == 5).unwrap().qty, 2);

    // Ô trống, món không mở được.
    let got = exchange(&mut r, &mut w, c2s::OPEN_ITEM, &oc::open_item(41)).await;
    assert_eq!(notices(&got), [SLOT_EMPTY]);
    let got = exchange(&mut r, &mut w, c2s::OPEN_ITEM, &oc::open_item(0)).await;
    assert_eq!(notices(&got), ["Đá cấp 1 không mở được"]);
}

#[tokio::test]
async fn eggs_open_for_their_fee_and_refusals_cost_nothing() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    open_flow(store, "open_01", "DapTrung").await;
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
    open_flow(Arc::new(pg), &format!("op_{tag}"), &format!("Trung{tag}")).await;
}

async fn set_player(store: &Arc<dyn Store>, user: &str, bag: Vec<BagItem>, level: u16) {
    let id = store.character(user).await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(move |p| {
                p.bag = bag;
                p.character.level = level;
                p.character.element = 4;
                p.character.appearance[0] = 1;
            }),
        )
        .await
        .unwrap();
}

fn one(slot: u8, item_id: u32) -> BagItem {
    BagItem {
        slot,
        item_id,
        qty: 1,
        ..Default::default()
    }
}

/// Bảo rương: dưới cấp thì từ chối, đủ cấp thì ra một trang bị +12 đúng hệ, giới tính; Sử dụng (UseItem) trên món
/// có trong [[open]] cũng đập.
#[tokio::test]
async fn chests_give_gear_and_use_item_opens_them_too() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = world();
    let addr = start(store.clone(), cat.clone(), fixed_day, |s| s.with_seed(SEED)).await;
    let user = "open_03";
    let (mut r, mut w) = new_player(addr, user, "MoRuong").await;
    set_player(&store, user, vec![one(3, 720), one(4, 17)], 50).await;

    let got = exchange(&mut r, &mut w, c2s::OPEN_ITEM, &oc::open_item(3)).await;
    assert!(got.iter().all(|f| f.opcode != s2c::OPEN_RESULT));
    assert_eq!(
        notices(&got),
        ["Cần đạt cấp 51 mới mở được Lam Thiết Bảo Rương"]
    );

    set_player(&store, user, vec![one(3, 720), one(4, 17)], 120).await;
    let got = exchange(&mut r, &mut w, c2s::OPEN_ITEM, &oc::open_item(3)).await;
    let (item, gift, qty, fee, cur) = oc::open_result(find(&got, s2c::OPEN_RESULT)).unwrap();
    assert_eq!((item, qty, fee, cur), (720, 1, 0, 0));
    let eq = cat.item(gift).unwrap().equip.as_ref().unwrap();
    assert_eq!(eq.level, 101, "cấp 120 ra đồ cấp 101");
    assert_ne!(eq.gender, Some(0), "nhân vật nữ");
    let slots = client::bag_slots(find(&got, s2c::BAG_SLOTS)).unwrap();
    let row = slots
        .iter()
        .filter_map(|(_, row)| row.as_ref())
        .find(|row| row.item_id == gift)
        .unwrap();
    assert_eq!(
        (row.plus, row.element, row.quality, row.locked),
        (12, 4, 1, true)
    );
    assert_eq!(
        notices(&got),
        [
            format!("Bạn vừa nhận được 1 {} +12", cat.item_name(gift)),
            "Mở Lam Thiết Bảo Rương thành công".to_string()
        ]
    );

    // Sử dụng Bình Huyết Linh (Đầy): như Mở.
    let got = exchange(&mut r, &mut w, c2s::USE_ITEM, &client::use_item(4)).await;
    let (item, gift, qty, fee, _) = oc::open_result(find(&got, s2c::OPEN_RESULT)).unwrap();
    assert_eq!((item, fee), (17, 0));
    assert!([9, 10, 13, 14].contains(&gift), "{gift}");
    assert!(
        (1..=30).contains(&qty),
        "Kim Thạch / Huyết Thạch 15–30, mảnh cánh 1"
    );
    assert_eq!(
        notices(&got).last().unwrap(),
        "Mở Bình Huyết Linh (Đầy) thành công"
    );
    let bag = store
        .bag(store.character(user).await.unwrap().unwrap().id)
        .await
        .unwrap();
    assert!(bag.iter().all(|b| b.item_id != 17 && b.item_id != 720));
}

#[tokio::test]
async fn a_bad_open_packet_closes_the_connection() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store, world(), fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "open_02", "DapTrungHai").await;
    let f = call(&mut r, &mut w, c2s::OPEN_ITEM, &[1, 2]).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

#[tokio::test]
async fn a_zero_count_closes_the_connection() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store, world(), fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "open_04", "DapTrungBon").await;
    let f = call(&mut r, &mut w, c2s::OPEN_ITEM, &oc::open_many(1, 0)).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

/// Mở nhiều (`u8 ô, u16 số món`): mỗi quả quay quà riêng, gộp quà trong OpenBatch và một dòng "Nhận: …".
#[tokio::test]
async fn many_eggs_open_in_one_packet() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = world();
    let addr = start(store.clone(), cat.clone(), fixed_day, |s| s.with_seed(SEED)).await;
    let (mut r, mut w) = new_player(addr, "open_03", "DapTrungBa").await;
    give(&store, "open_03", vec![egg(5, 3), egg(7, 2)], 1_999).await;

    // Thiếu phí cho cả 4 quả: từ chối, không đập quả nào.
    let got = exchange(&mut r, &mut w, c2s::OPEN_ITEM, &oc::open_many(5, 4)).await;
    assert!(got.iter().all(|f| f.opcode != s2c::OPEN_BATCH));
    assert_eq!(notices(&got), ["Bạn không đủ Xu để đập trứng"]);

    give(&store, "open_03", vec![egg(5, 3), egg(7, 2)], 10_000).await;
    let got = exchange(&mut r, &mut w, c2s::OPEN_ITEM, &oc::open_many(5, 4)).await;
    let (item, asked, opened, fee, currency, gifts) =
        oc::open_batch(find(&got, s2c::OPEN_BATCH)).unwrap();
    assert_eq!((item, asked, opened, fee, currency), (EGG, 4, 4, 2_000, 0));
    let gained: u64 = gifts.iter().filter(|g| g.0 == 40).map(|g| g.1 as u64).sum();
    let items: u32 = gifts.iter().filter(|g| g.0 != 40).map(|g| g.1).sum();
    let said = notices(&got);
    assert_eq!(said.len(), 2, "{said:?}");
    assert!(said[0].starts_with("Nhận: "), "{said:?}");
    assert_eq!(said[1], "Đập 4 Trứng Gà thành công, trừ 2.000 Xu");
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(info.character.xu, 10_000 - 2_000 + gained);
    let c = store.character("open_03").await.unwrap().unwrap();
    let bag = store.bag(c.id).await.unwrap();
    let eggs: u32 = bag
        .iter()
        .filter(|b| b.item_id == EGG)
        .map(|b| b.qty as u32)
        .sum();
    assert_eq!(eggs, 1, "4 quả lấy từ ô 5 rồi ô 7");
    let others: u32 = bag
        .iter()
        .filter(|b| b.item_id != EGG)
        .map(|b| b.qty as u32)
        .sum();
    assert_eq!(others, items);
}

/// Hộp chọn món: danh sách hộp gửi sau bảng phí, nhận đúng con đã chọn; gói mở thường, món không có trong hộp bị từ chối.
#[tokio::test]
async fn a_picker_gives_the_chosen_pet() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(), fixed_day, |s| s.with_seed(SEED)).await;
    let user = "open_pick";
    let (mut r, mut w) = new_player(addr, user, "TuPick").await;
    set_player(&store, user, vec![one(3, 916), one(4, 917)], 1).await;

    let got = exchange(&mut r, &mut w, c2s::OPEN_FEES, &[]).await;
    let boxes = oc::open_pickers(find(&got, s2c::OPEN_PICKERS)).unwrap();
    let ids = |b: u32| -> Vec<u32> {
        let (_, gifts) = boxes.iter().find(|(id, _)| *id == b).unwrap();
        assert!(gifts
            .iter()
            .all(|&(_, min, max, days)| (min, max, days) == (1, 1, 0)));
        gifts.iter().map(|g| g.0).collect()
    };
    assert_eq!(boxes.len(), 4);
    assert_eq!(ids(915), [423, 424, 425]);
    assert_eq!(ids(916), [627, 630, 733, 798, 833, 834, 835, 836]);
    assert_eq!(ids(917), [393, 396]);
    assert_eq!(ids(918), [734, 735, 736, 841, 842]);

    let got = exchange(&mut r, &mut w, c2s::OPEN_ITEM, &oc::open_item(3)).await;
    assert_eq!(
        notices(&got),
        ["Hãy cập nhật bản game mới nhất để chọn món trong Hộp Như Ý Thần Thú"]
    );
    let got = exchange(&mut r, &mut w, c2s::OPEN_PICK, &oc::pick(3, 916, 423)).await;
    assert_eq!(
        notices(&got),
        ["Hộp này không còn món bạn chọn, hãy mở lại"]
    );
    let got = exchange(&mut r, &mut w, c2s::OPEN_PICK, &oc::pick(4, 916, 630)).await;
    assert!(
        got.iter().all(|f| f.opcode != s2c::OPEN_RESULT),
        "ô 4 là hộp khác"
    );

    let got = exchange(&mut r, &mut w, c2s::OPEN_PICK, &oc::pick(3, 916, 630)).await;
    let (boxed, gift, qty, fee, _) = oc::open_result(find(&got, s2c::OPEN_RESULT)).unwrap();
    assert_eq!((boxed, gift, qty, fee), (916, 630, 1, 0));
    assert_eq!(
        notices(&got),
        [
            "Bạn vừa nhận được 1 Thú cưng Thần Long",
            "Mở Hộp Như Ý Thần Thú thành công"
        ]
    );
    let got = exchange(&mut r, &mut w, c2s::OPEN_PICK, &oc::pick(4, 917, 396)).await;
    let (_, gift, ..) = oc::open_result(find(&got, s2c::OPEN_RESULT)).unwrap();
    assert_eq!(gift, 396);
    let id = store.character(user).await.unwrap().unwrap().id;
    let bag = store.bag(id).await.unwrap();
    assert!(bag.iter().any(|b| b.item_id == 630 && b.locked));
    let wing = bag.iter().find(|b| b.item_id == 396).unwrap();
    assert!(
        wing.locked && wing.roll != 0,
        "cánh có dòng chỉ số: {wing:?}"
    );
    assert!(bag.iter().all(|b| b.item_id != 916 && b.item_id != 917));
}

/// Hộp chọn loại đồ: danh sách hộp gửi sau bảng phí, nhận một món của loại đã chọn; gói mở thường bị từ chối.
#[tokio::test]
async fn a_chooser_gives_one_piece_of_the_chosen_kind() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(), fixed_day, |s| s.with_seed(SEED)).await;
    let user = "open_chon";
    let (mut r, mut w) = new_player(addr, user, "TuChon").await;
    set_player(&store, user, vec![one(3, 837), one(4, 721)], 101).await;

    let got = exchange(&mut r, &mut w, c2s::OPEN_FEES, &[]).await;
    let boxes = oc::open_choosers(find(&got, s2c::OPEN_CHOOSERS)).unwrap();
    let kinds: Vec<u8> = (0..6).collect();
    assert_eq!(boxes, [837, 838, 839, 840].map(|b| (b, kinds.clone())));

    let got = exchange(&mut r, &mut w, c2s::OPEN_ITEM, &oc::open_item(3)).await;
    assert_eq!(
        notices(&got),
        ["Hãy cập nhật bản game mới nhất để chọn loại đồ trong Hộp Như Ý +14"]
    );
    let got = exchange(&mut r, &mut w, c2s::OPEN_CHOOSE, &oc::choose(3, 837, 7)).await;
    assert_eq!(
        notices(&got),
        ["Hộp này không có loại đồ bạn chọn, hãy mở lại"]
    );
    let got = exchange(&mut r, &mut w, c2s::OPEN_CHOOSE, &oc::choose(4, 721, 1)).await;
    assert_eq!(notices(&got), ["Tử Kim Bảo Rương không mở được"]);

    let got = exchange(&mut r, &mut w, c2s::OPEN_CHOOSE, &oc::choose(3, 837, 1)).await;
    let (boxed, gift, qty, fee, _) = oc::open_result(find(&got, s2c::OPEN_RESULT)).unwrap();
    assert_eq!((boxed, qty, fee), (837, 1, 0));
    assert!([234, 237, 240, 243].contains(&gift), "áo nữ 101: {gift}");
    let said = notices(&got);
    assert!(said[0].starts_with("Bạn vừa nhận được 1 ") && said[0].ends_with(" +14"));
    assert_eq!(said[1..], ["Mở Hộp Như Ý +14 thành công"]);
    let id = store.character(user).await.unwrap().unwrap().id;
    let bag = store.bag(id).await.unwrap();
    let new = bag.iter().find(|b| b.item_id == gift).unwrap();
    assert_eq!(
        (new.plus, new.element, new.quality, new.locked),
        (14, 4, 1, true)
    );
    assert!(bag.iter().all(|b| b.item_id != 837));
    let got = exchange(&mut r, &mut w, c2s::OPEN_CHOOSE, &oc::choose(3, 837, 1)).await;
    assert!(got.iter().all(|f| f.opcode != s2c::OPEN_RESULT), "hết hộp");
}
