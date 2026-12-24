//! Mốc nạp qua TCP (`docs/rules/topup.md`): vào game có bảng, giao dịch Nạp Kim vừa gửi Kim thì bảng tự cập nhật, nhận mốc,
//! hết đợt gửi thư quà chưa nhận, giao dịch gửi Kim muộn của đợt đã hết vẫn được trả; đợt tắt; cả trên PostgreSQL.

mod common;

use std::sync::{Arc, Mutex};
use std::time::Duration;

use common::*;
use game_core::data::{Catalog, Start};
use game_core::donate::{BankInfo, BankTx, DonateRules};
use game_core::lucky::{Milestone, MilestoneItem};
use game_core::topup::TopupRules;
use game_protocol::{c2s, s2c, Frame};
use game_server::client;
use game_server::client::spend::SpendInfo;
use game_server::client::topup as tc;
use game_server::Shared;
use game_storage::{MemoryStore, PgStore, Store};
use tokio::net::tcp::OwnedReadHalf;

/// Đợt quanh giờ thật: mốc 100.000 đ (Xu 700), mốc 200.000 đ (Bình máu nhỏ ×2 không khoá), mốc 1.000.000 đ.
fn world() -> Catalog {
    let mut cat = Catalog::measured();
    cat.welfare = Default::default();
    cat.start = Start {
        map: 1,
        x: 336,
        y: 576,
    };
    cat.donate = DonateRules {
        enabled: true,
        bank: BankInfo {
            name: "MB Bank".into(),
            bin: "970422".into(),
            account_number: "0123456789".into(),
            account_name: "NGUYEN VAN A".into(),
        },
        ..DonateRules::default()
    };
    let now = game_core::common::time::now_ms();
    let item = |item, qty, locked| MilestoneItem { item, qty, locked };
    let mile = |id, need, items| Milestone {
        id,
        need,
        item: 0,
        items,
    };
    cat.topup_event = TopupRules {
        // Đợt mở từ lúc dựng thế giới: DB test dùng chung còn tiền nạp của các test trước (donate_http…), mở sớm hơn
        // thì lần chốt đợt gửi quà cho cả họ và số đếm lệch.
        event_start: now - 1,
        event_end: now + 86_400_000,
        milestones: vec![
            mile(1, 100_000, vec![item(40, 700, true)]),
            mile(2, 200_000, vec![item(1, 2, false)]),
            mile(3, 1_000_000, vec![item(40, 9, true)]),
        ],
        ..TopupRules::default()
    };
    assert!(cat.problems().is_empty(), "{:?}", cat.problems());
    cat
}

fn info(got: &[Frame]) -> SpendInfo {
    let last = all(got, s2c::TOPUP_INFO);
    let last = last
        .last()
        .unwrap_or_else(|| panic!("không có TopupInfo: {:?}", notices(got)));
    tc::topup_info(last).unwrap()
}

fn statuses(i: &SpendInfo) -> Vec<(u32, u8)> {
    i.rows.iter().map(|r| (r.id, r.status)).collect()
}

fn notices(got: &[Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .into_iter()
        .map(|p| client::notice(p).unwrap())
        .collect()
}

/// Đọc tới TopupInfo kế tiếp mà không gửi gì (server tự gửi khi giao dịch vừa gửi Kim).
async fn pushed(r: &mut OwnedReadHalf) -> SpendInfo {
    let frame = tokio::time::timeout(Duration::from_secs(5), async {
        loop {
            let f = game_protocol::read_frame(r).await.unwrap();
            if f.opcode == s2c::TOPUP_INFO {
                return f;
            }
        }
    })
    .await
    .expect("phải nhận TopupInfo mà không gửi gì");
    tc::topup_info(&frame.payload).unwrap()
}

async fn pay(shared: &Shared, tx: &str, user: &str, amount: i64) {
    let d = game_server::donate::receive(
        shared,
        BankTx {
            tx_id: tx.into(),
            description: format!("TNSQ {user}"),
            amount,
            incoming: true,
        },
    )
    .await
    .unwrap()
    .unwrap();
    assert_eq!(d.status.code(), "credited", "{d:?}");
}

async fn flow(store: Arc<dyn Store>, user: &str, name: &str, tag: &str) {
    let cat = world();
    let end = cat.topup_event.event_end;
    let event = cat.topup_event.event_start;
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

    // Vào game: có đợt nên server gửi ngay, chưa nạp gì.
    let (mut r, mut w) = login(addr, user).await;
    let got = exchange(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    let i = info(&got);
    assert_eq!((i.state, i.start, i.end, i.total), (2, event, end, 0));
    assert!(i.note.contains("Nạp Kim"), "{}", i.note);
    assert_eq!(statuses(&i), [(1, 0), (2, 0), (3, 0)]);
    assert_eq!(i.rows[0].items, [(40, "Xu".to_string(), 700, false)]);

    // Nạp 150.000 đ: người đang đứng yên nhận TopupInfo mới, mốc 1 nhận được.
    pay(&shared, &format!("MN{tag}A"), user, 150_000).await;
    let i = pushed(&mut r).await;
    assert_eq!(
        (i.total, statuses(&i)),
        (150_000, vec![(1, 1), (2, 0), (3, 0)])
    );

    // Nhận mốc 1; bấm lại thì báo đã nhận; mốc 3 chưa đủ.
    let before = store.character(user).await.unwrap().unwrap().xu;
    let got = exchange(&mut r, &mut w, c2s::TOPUP_CLAIM, &tc::topup_claim(1)).await;
    assert_eq!(notices(&got), ["Đã nhận 1 phần thưởng"]);
    assert_eq!(statuses(&info(&got)), [(1, 2), (2, 0), (3, 0)]);
    let got = exchange(&mut r, &mut w, c2s::TOPUP_CLAIM, &tc::topup_claim(1)).await;
    assert_eq!(notices(&got), ["Phần thưởng này đã nhận rồi"]);
    let got = exchange(&mut r, &mut w, c2s::TOPUP_CLAIM, &tc::topup_claim(3)).await;
    assert_eq!(notices(&got), ["Chưa đủ điều kiện nhận phần thưởng này"]);
    assert_eq!(
        store.character(user).await.unwrap().unwrap().xu,
        before + 700
    );

    // Nạp thêm 60.000 đ: mốc 2 nhận được.
    pay(&shared, &format!("MN{tag}B"), user, 60_000).await;
    let i = pushed(&mut r).await;
    assert_eq!((i.total, i.rows[1].status), (210_000, 1));

    // Hết đợt: mốc 2 chưa nhận được gửi thư một lần, người đang online nhận MailNew.
    assert_eq!(game_server::settle_topup(&shared, end - 1).await, 0);
    assert_eq!(game_server::settle_topup(&shared, end).await, 1);
    assert_eq!(game_server::settle_topup(&shared, end).await, 0);
    let mails = store.mails(id, 50).await.unwrap();
    let gifts: Vec<_> = mails
        .iter()
        .filter(|m| m.title.starts_with("Mốc nạp"))
        .collect();
    assert_eq!(gifts.len(), 1, "{mails:?}");
    assert_eq!(gifts[0].title, "Mốc nạp: mốc 200.000 đ");
    let items: Vec<_> = gifts[0]
        .items
        .iter()
        .map(|i| (i.item_id, i.qty, i.locked))
        .collect();
    assert_eq!(items, [(1, 2, false)]);
    let got = exchange(&mut r, &mut w, c2s::KIM_MENU, &client::kim_menu(102)).await;
    assert!(all(&got, s2c::MAIL_NEW)
        .iter()
        .any(|p| client::mail_new(p).unwrap().id == gifts[0].id));

    // Giao dịch trong đợt gửi Kim muộn (tổng lên 1.010.000 đ): lần quét sau trả nốt mốc 3.
    pay(&shared, &format!("MN{tag}C"), user, 800_000).await;
    assert_eq!(game_server::settle_topup(&shared, end + 1).await, 1);
    assert_eq!(game_server::settle_topup(&shared, end + 2).await, 0);
}

#[tokio::test]
async fn topping_up_opens_milestones() {
    flow(Arc::new(MemoryStore::default()), "napmoc01", "NapMoc", "01").await;
}

#[tokio::test]
async fn topping_up_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect(&url).await.unwrap();
    let tag = game_core::common::time::now_ms() % 100_000_000;
    flow(
        Arc::new(pg),
        &format!("nm{tag}"),
        &format!("Nap{tag}"),
        &tag.to_string(),
    )
    .await;
}

/// Không có đợt: không gửi gói nào lúc vào game; nhận thì báo đã kết thúc, client vẫn nhận gói tắt để hết chờ.
#[tokio::test]
async fn no_event_means_no_packet() {
    let mut cat = world();
    cat.topup_event = TopupRules::default();
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), cat, fixed_day, |s| s).await;
    drop(new_player(addr, "napmoc02", "KhongDot").await);
    let (mut r, mut w) = login(addr, "napmoc02").await;
    let got = exchange(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert!(all(&got, s2c::TOPUP_INFO).is_empty());
    let got = exchange(&mut r, &mut w, c2s::TOPUP_CLAIM, &tc::topup_claim(0)).await;
    assert_eq!(
        notices(&got),
        ["Đợt Mốc nạp đã kết thúc, quà chưa nhận sẽ gửi vào Hòm thư"]
    );
    assert_eq!(find(&got, s2c::TOPUP_INFO), [0]);
}
