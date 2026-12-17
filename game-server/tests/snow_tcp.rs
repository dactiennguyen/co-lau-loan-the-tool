//! Sự kiện Noel qua TCP (`docs/rules/snow.md`): NPC của sự kiện, chế, mở, đắp, nhận mốc, hết đợt gửi thư, đợt tắt; cả trên
//! PostgreSQL.

mod common;

use std::sync::{Arc, Mutex};

use common::*;
use game_core::data::{Catalog, Start};
use game_core::items::{self, Grant};
use game_protocol::{c2s, s2c, Frame};
use game_server::client;
use game_server::client::snow as sc;
use game_server::Shared;
use game_storage::{MemoryStore, PgStore, SnowNeeds, SnowStats, Store};

const NPC: u32 = 900;
const RED: u32 = 823;

/// Đợt quanh giờ thật, người mới đứng cạnh Cây Thông Noel; mốc hộp 2 (Xu khóa), mốc đắp 1 và 3.
fn world() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.welfare = Default::default();
    let now = game_core::common::time::now_ms();
    let e = &mut cat.snow_event;
    e.enabled = true;
    (e.event_start, e.event_end) = (now - 3_600_000, now + 86_400_000);
    e.recipes[0].snow_percent = 100.0;
    e.box_milestones.truncate(1);
    e.box_milestones[0].need = 2;
    e.build_milestones.truncate(2);
    e.build_milestones[0].need = 1;
    e.build_milestones[1].need = 2;
    let (x, y) = e.npc.feet();
    cat.start = Start {
        map: e.npc.map,
        x,
        y,
    };
    assert!(cat.problems().is_empty(), "{:?}", cat.problems());
    cat
}

fn info(got: &[Frame]) -> sc::SnowInfo {
    let list = all(got, s2c::SNOW_INFO);
    let last = list
        .last()
        .unwrap_or_else(|| panic!("không có SnowInfo: {:?}", notices(got)));
    sc::snow_info(last).unwrap()
}

fn notices(got: &[Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .into_iter()
        .map(|p| client::notice(p).unwrap())
        .collect()
}

async fn flow(store: Arc<dyn Store>, user: &str, name: &str) {
    let cat = world();
    let event = cat.snow_event.event_start;
    let close = cat.snow_event.close_at();
    let kept: Arc<Mutex<Option<Shared>>> = Arc::default();
    let keep = kept.clone();
    let addr = start(store.clone(), cat.clone(), fixed_day, move |s| {
        *keep.lock().unwrap() = Some(s.clone());
        s
    })
    .await;
    let shared = kept.lock().unwrap().take().unwrap();
    drop(new_player(addr, user, name).await);
    let id = store.character(user).await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(move |p| {
                p.character.xu_khoa = 100_000;
                p.character.luong = 20;
                let goods = [819, 818, 817].map(|i| Grant::locked(i, 5));
                assert!(items::give(&cat, p, &goods));
            }),
        )
        .await
        .unwrap();

    // Vào game: sự kiện đang mở nên có SnowInfo kèm chỗ của NPC, chưa mở cửa sổ.
    let (mut r, mut w) = login(addr, user).await;
    let got = exchange(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    let i = info(&got);
    assert_eq!((i.state, i.tab, i.npc.0, i.npc.2), (1, 0, NPC, 1));
    assert_eq!((i.free, i.free_taken, i.buy_left), (5, false, 12));
    assert_eq!(i.recipes[0].item, RED);

    // Nói chuyện: năm nút; Hướng dẫn rồi OK; Chế tạo mở cửa sổ ở thẻ 1.
    let got = exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(NPC)).await;
    let say = client::npc_say(find(&got, s2c::NPC_SAY)).unwrap();
    assert_eq!(say.0, NPC);
    assert_eq!(say.3.len(), 5);
    let got = exchange(&mut r, &mut w, c2s::NPC_CHOOSE, &client::choose(NPC, 3)).await;
    assert_eq!(
        client::npc_say(find(&got, s2c::NPC_SAY)).unwrap().3.len(),
        1
    );
    let got = exchange(&mut r, &mut w, c2s::NPC_CHOOSE, &client::choose(NPC, 0)).await;
    find(&got, s2c::NPC_CLOSE);
    exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(NPC)).await;
    let got = exchange(&mut r, &mut w, c2s::NPC_CHOOSE, &client::choose(NPC, 0)).await;
    assert_eq!(info(&got).tab, 1);
    find(&got, s2c::NPC_CLOSE);

    // Hoa Tuyết: phát một lần, mua trừ Ken.
    let got = exchange(&mut r, &mut w, c2s::SNOW, &sc::free()).await;
    assert_eq!(notices(&got), ["Nhận được 5 Hoa Tuyết"]);
    assert!(info(&got).free_taken);
    let got = exchange(&mut r, &mut w, c2s::SNOW, &sc::free()).await;
    assert_eq!(notices(&got), ["Hôm nay bạn đã nhận rồi, mai quay lại nhé"]);
    info(&got);
    let got = exchange(&mut r, &mut w, c2s::SNOW, &sc::buy(2)).await;
    assert_eq!(info(&got).buy_left, 10);

    // Chế 2 hộp, mở cả hai: đủ mốc hộp, có Khối Tuyết.
    let got = exchange(&mut r, &mut w, c2s::SNOW, &sc::craft(RED, 2)).await;
    assert_eq!(notices(&got), ["Chế thành công 2 Hộp Quà Tuyết Đỏ"]);
    let bag = store.bag(id).await.unwrap();
    let slot = bag.iter().find(|b| b.item_id == RED).unwrap().slot;
    let got = exchange(
        &mut r,
        &mut w,
        c2s::OPEN_ITEM,
        &client::open::open_many(slot, 2),
    )
    .await;
    let more = exchange(&mut r, &mut w, c2s::SNOW, &sc::ask()).await;
    let i = info(&more);
    assert_eq!(
        (i.boxes, i.box_rows[0].status),
        (2, 1),
        "{:?}",
        notices(&got)
    );
    let got = exchange(&mut r, &mut w, c2s::SNOW, &sc::build(1)).await;
    let i = info(&got);
    assert_eq!((i.built, i.build_rows[0].status), (1, 1));
    let got = exchange(&mut r, &mut w, c2s::SNOW, &sc::claim(1, 0)).await;
    assert_eq!(notices(&got), ["Đã nhận 1 phần thưởng"]);
    assert_eq!(info(&got).build_rows[0].status, 2);

    // Thống kê và người còn quà (mốc hộp chưa nhận).
    let needs = SnowNeeds {
        boxes: vec![(1, 2)],
        build: vec![(1, 1), (2, 2)],
    };
    assert_eq!(
        store.snow_stats(event, &needs, 10).await.unwrap(),
        SnowStats {
            players: 1,
            boxes: 2,
            built: 1,
            box_milestones: vec![(1, 0)],
            build_milestones: vec![(1, 1), (0, 0)],
            top: vec![(id, name.to_string(), 2, 1)],
        }
    );
    assert_eq!(store.snow_owed(event, &needs).await.unwrap(), [id]);

    // Hết ngày thu dọn: quà mốc hộp vào Hòm thư đúng một lần, người đang online được báo.
    assert_eq!(game_server::settle_snow(&shared, close - 1).await, 0);
    assert_eq!(game_server::settle_snow(&shared, close).await, 1);
    assert_eq!(game_server::settle_snow(&shared, close).await, 0);
    let mails = store.mails(id, 50).await.unwrap();
    assert_eq!(mails[0].title, "Sự kiện Noel: quà mốc 2");
    let got = exchange(&mut r, &mut w, c2s::SNOW, &sc::ask()).await;
    find(&got, s2c::MAIL_NEW);
}

#[tokio::test]
async fn the_event_from_the_npc_to_the_mail() {
    flow(Arc::new(MemoryStore::default()), "snow_01", "NguoiTuyet").await;
}

#[tokio::test]
async fn the_event_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect(&url).await.unwrap();
    let tag = game_core::common::time::now_ms() % 100_000_000;
    flow(Arc::new(pg), &format!("sn_{tag}"), &format!("Tuyet{tag}")).await;
}

/// Chưa đặt giờ: không gửi gói nào, NPC không nói chuyện, gói Snow vẫn được trả lời.
#[tokio::test]
async fn no_event_means_no_npc() {
    let mut cat = world();
    (cat.snow_event.event_start, cat.snow_event.event_end) = (0, 0);
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store, cat, fixed_day, |s| s).await;
    drop(new_player(addr, "snow_02", "KhongTuyet").await);
    let (mut r, mut w) = login(addr, "snow_02").await;
    let got = exchange(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert!(all(&got, s2c::SNOW_INFO).is_empty());
    let closed = ["Sự kiện đã kết thúc hoặc chưa mở"];
    let got = exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(NPC)).await;
    assert_eq!(notices(&got), closed);
    let got = exchange(&mut r, &mut w, c2s::SNOW, &sc::craft(RED, 1)).await;
    assert_eq!(notices(&got), closed);
    assert_eq!(find(&got, s2c::SNOW_INFO), [0]);
}

/// Quản trị bật công tắc khi đã trong giờ: người đang đứng yên thấy NPC ngay, không gửi gói nào.
#[tokio::test]
async fn opening_the_event_reaches_an_idle_player() {
    let kept: Arc<Mutex<Option<Shared>>> = Arc::default();
    let keep = kept.clone();
    let mut cat = world();
    let open = cat.snow_event.clone();
    cat.snow_event.enabled = false;
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store, cat, fixed_day, move |s| {
        *keep.lock().unwrap() = Some(s.clone());
        s
    })
    .await;
    let shared = kept.lock().unwrap().take().unwrap();
    drop(new_player(addr, "snow_03", "DungYen").await);
    let (mut r, mut w) = login(addr, "snow_03").await;
    exchange(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;

    let mut next = (*shared.cat()).clone();
    next.snow_event = open;
    shared.catalog.replace(next, game_core::tuning::SNOW_EVENT);
    game_server::admin_support::resend_snow(&shared);
    let wait = std::time::Duration::from_secs(5);
    let frame = tokio::time::timeout(wait, async {
        loop {
            let f = game_protocol::read_frame(&mut r).await.unwrap();
            if f.opcode == s2c::SNOW_INFO {
                return f;
            }
        }
    })
    .await
    .expect("phải nhận SnowInfo mà không gửi gì");
    assert_eq!(sc::snow_info(&frame.payload).unwrap().npc.0, NPC);
}
