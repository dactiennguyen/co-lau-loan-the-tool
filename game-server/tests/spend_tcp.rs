//! Mốc tiêu Ken qua TCP (`docs/rules/spend.md`): tiêu ở menu Hương Lão và gói Đổi Ken, nhận mốc, hết đợt gửi thư, đợt tắt;
//! cả trên PostgreSQL.

mod common;

use std::sync::{Arc, Mutex};

use common::*;
use game_core::data::{Catalog, Start};
use game_core::lucky::{Milestone, MilestoneItem};
use game_core::spend::{ClosedEvent, SpendRules};
use game_protocol::{c2s, s2c, Frame};
use game_server::client;
use game_server::client::spend as sc;
use game_server::Shared;
use game_storage::{MemoryStore, PgStore, SpendStats, Store};

/// Đợt quanh giờ thật: mốc 50 Ken (Xu khóa 700), mốc 100 Ken (Bình máu nhỏ ×2 không khoá), mốc 500 Ken.
fn world() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.welfare = Default::default();
    // Nhân vật mới đứng cạnh Hương Lão (M1).
    cat.start = Start {
        map: 1,
        x: 336,
        y: 576,
    };
    let now = game_core::common::time::now_ms();
    let item = |item, qty, locked| MilestoneItem { item, qty, locked };
    let mile = |id, need, items| Milestone {
        id,
        need,
        item: 0,
        items,
    };
    cat.spend_event = SpendRules {
        event_start: now - 3_600_000,
        event_end: now + 86_400_000,
        milestones: vec![
            mile(1, 50, vec![item(41, 700, true)]),
            mile(2, 100, vec![item(1, 2, false)]),
            mile(3, 500, vec![item(40, 9, true)]),
        ],
        ..SpendRules::default()
    };
    assert!(cat.problems().is_empty(), "{:?}", cat.problems());
    cat
}

fn info(got: &[Frame]) -> sc::SpendInfo {
    let last = all(got, s2c::SPEND_INFO);
    let last = last
        .last()
        .unwrap_or_else(|| panic!("không có SpendInfo: {:?}", notices(got)));
    sc::spend_info(last).unwrap()
}

fn statuses(i: &sc::SpendInfo) -> Vec<(u32, u8)> {
    i.rows.iter().map(|r| (r.id, r.status)).collect()
}

fn notices(got: &[Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .into_iter()
        .map(|p| client::notice(p).unwrap())
        .collect()
}

async fn flow(store: Arc<dyn Store>, user: &str, name: &str) {
    let cat = world();
    let event = cat.spend_event.event_start;
    let end = cat.spend_event.event_end;
    let kept: Arc<Mutex<Option<Shared>>> = Arc::default();
    let keep = kept.clone();
    let addr = start(store.clone(), cat, fixed_day, move |s| {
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
            Box::new(|p| {
                p.character.luong = 200;
                p.character.xu_khoa = 0;
            }),
        )
        .await
        .unwrap();

    // Vào game: có đợt nên server gửi ngay, chưa tiêu gì.
    let (mut r, mut w) = login(addr, user).await;
    let got = exchange(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    let i = info(&got);
    assert_eq!((i.state, i.start, i.end, i.total), (2, event, end, 0));
    assert!(i.note.contains("Mua ở Chợ trời không tính"), "{}", i.note);
    assert_eq!(statuses(&i), [(1, 0), (2, 0), (3, 0)]);
    assert_eq!(i.rows[0].items, [(41, "Xu khóa".to_string(), 700, false)]);

    // Đổi Ken bằng gói LuongExchange: cộng 50, mốc 1 nhận được.
    let body = client::luong_exchange(102, 1);
    let got = exchange(&mut r, &mut w, c2s::LUONG_EXCHANGE, &body).await;
    // SpendInfo gửi ở đầu vòng chờ kế tiếp: có thể nằm trong lần đọc sau.
    let more = exchange(&mut r, &mut w, c2s::LUONG_MENU, &client::luong_menu(102)).await;
    let got: Vec<Frame> = got.into_iter().chain(more).collect();
    let i = info(&got);
    assert_eq!((i.total, i.rows[0].status, i.rows[1].status), (50, 1, 0));

    // Đổi Ken ở menu Hương Lão (NpcChoose) cũng tính.
    exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(102)).await;
    exchange(&mut r, &mut w, c2s::NPC_CHOOSE, &client::choose(102, 1)).await;
    let got = exchange(&mut r, &mut w, c2s::NPC_CHOOSE, &client::choose(102, 0)).await;
    let more = exchange(&mut r, &mut w, c2s::SPEND_CLAIM, &sc::spend_claim(3)).await;
    assert_eq!(
        notices(&more),
        ["Chưa đủ điều kiện nhận phần thưởng này"],
        "{:?}",
        notices(&got)
    );
    let i = info(&more);
    assert_eq!((i.total, i.rows[1].status), (100, 1));

    // Nhận mốc 1: Xu khóa vào ví; bấm lại thì báo đã nhận, vẫn có SpendInfo.
    let before = store.character(user).await.unwrap().unwrap().xu_khoa;
    let got = exchange(&mut r, &mut w, c2s::SPEND_CLAIM, &sc::spend_claim(1)).await;
    assert_eq!(notices(&got), ["Đã nhận 1 phần thưởng"]);
    assert_eq!(statuses(&info(&got)), [(1, 2), (2, 1), (3, 0)]);
    let got = exchange(&mut r, &mut w, c2s::SPEND_CLAIM, &sc::spend_claim(1)).await;
    assert_eq!(notices(&got), ["Phần thưởng này đã nhận rồi"]);
    assert_eq!(statuses(&info(&got)), [(1, 2), (2, 1), (3, 0)]);
    let c = store.character(user).await.unwrap().unwrap();
    assert_eq!((c.xu_khoa, c.luong), (before + 700, 100));

    // Thống kê và người còn quà.
    let needs = [(1, 50), (2, 100), (3, 500)];
    assert_eq!(
        store.spend_stats(event, &needs, 10).await.unwrap(),
        SpendStats {
            players: 1,
            total: 100,
            milestones: vec![(1, 1), (1, 0), (0, 0)],
            top: vec![(id, name.to_string(), 100, 1)],
        }
    );
    assert_eq!(store.spend_owed(event, &needs).await.unwrap(), [id]);
    assert!(store
        .spend_owed(event + 1, &needs)
        .await
        .unwrap()
        .is_empty());

    // Hết đợt: mốc 2 chưa nhận được gửi thư một lần, người đang online nhận MailNew.
    assert_eq!(game_server::settle_spend(&shared, end - 1).await, 0);
    assert_eq!(game_server::settle_spend(&shared, end).await, 1);
    assert_eq!(game_server::settle_spend(&shared, end).await, 0);
    let mails = store.mails(id, 50).await.unwrap();
    assert_eq!(mails.len(), 1);
    assert_eq!(mails[0].title, "Quà tri ân: mốc 100 Ken");
    let items: Vec<_> = mails[0]
        .items
        .iter()
        .map(|i| (i.item_id, i.qty, i.locked))
        .collect();
    assert_eq!(items, [(1, 2, false)]);
    let got = exchange(&mut r, &mut w, c2s::LUONG_MENU, &client::luong_menu(102)).await;
    let new = client::mail_new(find(&got, s2c::MAIL_NEW)).unwrap();
    assert_eq!(new.id, mails[0].id);
    assert!(store.spend_owed(event, &needs).await.unwrap().is_empty());
}

#[tokio::test]
async fn spending_ken_opens_milestones() {
    flow(Arc::new(MemoryStore::default()), "spend_01", "TieuKen").await;
}

#[tokio::test]
async fn spending_ken_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect(&url).await.unwrap();
    let tag = game_core::common::time::now_ms() % 100_000_000;
    flow(Arc::new(pg), &format!("sp_{tag}"), &format!("Tieu{tag}")).await;
}

/// Không có đợt: không gửi gói nào lúc vào game; nhận thì báo đã kết thúc, client vẫn nhận gói tắt để hết chờ.
#[tokio::test]
async fn no_event_means_no_packet() {
    let mut cat = world();
    cat.spend_event = SpendRules::default();
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), cat, fixed_day, |s| s).await;
    drop(new_player(addr, "spend_02", "KhongDot").await);
    let (mut r, mut w) = login(addr, "spend_02").await;
    let got = exchange(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert!(all(&got, s2c::SPEND_INFO).is_empty());
    let got = exchange(&mut r, &mut w, c2s::SPEND_CLAIM, &sc::spend_claim(0)).await;
    assert_eq!(
        notices(&got),
        ["Đợt quà tri ân đã kết thúc, quà chưa nhận sẽ gửi vào Hòm thư"]
    );
    assert_eq!(find(&got, s2c::SPEND_INFO), [0]);
}

/// Tiêu Ken ở đợt mới trước khi server kịp quét: thư quà đợt cũ tới ngay, không chờ đăng nhập lại.
#[tokio::test]
async fn gifts_of_the_old_event_are_announced_at_once() {
    let mut cat = world();
    let old = cat.spend_event.event_start - 1_000;
    let e = &mut cat.spend_event;
    e.closed = vec![ClosedEvent {
        event_id: old,
        milestones: e.milestones.clone(),
    }];
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), cat, fixed_day, |s| s).await;
    drop(new_player(addr, "spend_04", "DotCu").await);
    let id = store.character("spend_04").await.unwrap().unwrap().id;
    let (mut r, mut w) = login(addr, "spend_04").await;
    exchange(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    store
        .update_player(
            id,
            Box::new(move |p| {
                p.character.luong = 200;
                p.welfare.spend.event = old;
                p.welfare.spend.total = 60;
            }),
        )
        .await
        .unwrap();
    let body = client::luong_exchange(102, 1);
    let mut got = exchange(&mut r, &mut w, c2s::LUONG_EXCHANGE, &body).await;
    got.extend(exchange(&mut r, &mut w, c2s::LUONG_MENU, &client::luong_menu(102)).await);
    let new = client::mail_new(find(&got, s2c::MAIL_NEW)).unwrap();
    let mails = store.mails(id, 50).await.unwrap();
    assert_eq!(mails[0].title, "Quà tri ân: mốc 50 Ken");
    assert_eq!((mails.len(), new.id), (1, mails[0].id));
    assert_eq!(info(&got).total, 50);
}

/// Quản trị sửa đợt: người đang đứng yên, không gửi gói nào, vẫn nhận SpendInfo mới ngay.
#[tokio::test]
async fn a_saved_config_reaches_an_idle_player() {
    let kept: Arc<Mutex<Option<Shared>>> = Arc::default();
    let keep = kept.clone();
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store, world(), fixed_day, move |s| {
        *keep.lock().unwrap() = Some(s.clone());
        s
    })
    .await;
    let shared = kept.lock().unwrap().take().unwrap();
    drop(new_player(addr, "spend_03", "DungYen").await);
    let (mut r, mut w) = login(addr, "spend_03").await;
    let got = exchange(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(info(&got).rows.len(), 3);

    let mut next = (*shared.cat()).clone();
    next.spend_event.milestones.pop();
    shared.catalog.replace(next, game_core::tuning::SPEND_EVENT);
    game_server::admin_support::resend_spend(&shared);
    let wait = std::time::Duration::from_secs(5);
    let frame = tokio::time::timeout(wait, async {
        loop {
            let f = game_protocol::read_frame(&mut r).await.unwrap();
            if f.opcode == s2c::SPEND_INFO {
                return f;
            }
        }
    })
    .await
    .expect("phải nhận SpendInfo mà không gửi gì");
    assert_eq!(sc::spend_info(&frame.payload).unwrap().rows.len(), 2);
}
