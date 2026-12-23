//! Hòm thư và Chợ trời qua TCP, trên bộ nhớ và PostgreSQL (cả hai người cùng mua một món, hai lần nhận một thư).

mod common;

use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::data::Catalog;
use game_core::items::{Grant, BAG_CAPACITY};
use game_core::mail::{MailItem, NewMail, Pick};
use game_core::market::{self, MINE};
use game_core::model::BagItem;
use game_protocol::{c2s, s2c, Frame};
use game_server::client;
use game_storage::MailStore;
use game_storage::PgStore;
use game_storage::{MemoryStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

/// Người gửi thư Hệ Thống và lời tin đã bán (`mail.sender`, `market.gone` ở i18n).
const SYSTEM: &str = "Hệ Thống";
const GONE: &str = "Vật phẩm không còn trên chợ";

const FULL_BAG: &str = "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa";

type Conn = (OwnedReadHalf, OwnedWriteHalf);

fn now() -> u64 {
    std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis() as u64
}

async fn id_of(store: &dyn Store, user: &str) -> i64 {
    store.character(user).await.unwrap().unwrap().id
}

async fn set(store: &dyn Store, id: i64, f: impl FnOnce(&mut game_core::model::Player) + Send) {
    store.update_player(id, Box::new(f)).await.unwrap();
}

fn full_bag() -> Vec<BagItem> {
    (0..BAG_CAPACITY)
        .map(|slot| BagItem {
            slot,
            item_id: 3,
            qty: 1,
            durability: 60,
            locked: true,
            ..Default::default()
        })
        .collect()
}

async fn ask(c: &mut Conn, opcode: u16, body: &[u8]) -> Vec<Frame> {
    exchange(&mut c.0, &mut c.1, opcode, body).await
}

fn note(frames: &[Frame]) -> String {
    client::notice(find(frames, s2c::NOTICE)).unwrap()
}

fn notes(frames: &[Frame]) -> Vec<String> {
    all(frames, s2c::NOTICE)
        .iter()
        .map(|p| client::notice(p).unwrap())
        .collect()
}

fn xu_of(frames: &[Frame]) -> (u64, u64) {
    let i = client::character_info(find(frames, s2c::CHARACTER_INFO)).unwrap();
    (i.character.xu, i.character.xu_khoa)
}

fn mails_in(frames: &[Frame]) -> Vec<client::MailHeader> {
    client::mail_list(find(frames, s2c::MAIL_LIST)).unwrap()
}

#[tokio::test]
async fn mailbox_over_tcp() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), Catalog::sample(), fixed_day, |s| s).await;
    let mut a = new_player(addr, "hom_thu_01", "HomThuMot").await;
    let me = id_of(store.as_ref(), "hom_thu_01").await;
    let cat = Catalog::sample();
    let t = now();

    assert!(mails_in(&ask(&mut a, c2s::MAIL_LIST, &[]).await).is_empty());
    let got = ask(&mut a, c2s::MAIL_CLAIM_ALL, &[]).await;
    assert_eq!(note(&got), "Không có quà nào để nhận");

    let gift = NewMail {
        xu_khoa: 5_000,
        items: vec![MailItem::grant(&cat, Grant::locked(3, 1))],
        ..NewMail::system(
            SYSTEM,
            "Quà đạt cấp 20",
            "Chúc mừng bạn đạt cấp 20! Bấm nhận để lấy quà.",
        )
    };
    let gift_id = store.send_mail(me, gift, t).await.unwrap().unwrap().id;
    let money = NewMail {
        xu: 19_000,
        ..NewMail::system(SYSTEM, "Chợ trời: đã bán vật phẩm", "Tiền bán được")
    };
    let money_id = store.send_mail(me, money, t + 1).await.unwrap().unwrap().id;
    let list = mails_in(&ask(&mut a, c2s::MAIL_LIST, &[]).await);
    assert_eq!(
        list.iter().map(|m| m.id).collect::<Vec<_>>(),
        [money_id, gift_id],
        "mới trước"
    );
    assert!(list.iter().all(|m| !m.read && m.has_gift && !m.claimed));

    let got = ask(&mut a, c2s::MAIL_OPEN, &client::mail_id(gift_id)).await;
    let c = client::mail_content(find(&got, s2c::MAIL_CONTENT)).unwrap();
    assert_eq!(
        (c.title.as_str(), c.sender.as_str()),
        ("Quà đạt cấp 20", "Hệ Thống")
    );
    assert_eq!((c.xu_khoa, c.items.len()), (5_000, 1));
    assert_eq!(
        (c.items[0].name.as_str(), c.items[0].locked),
        ("Kiếm gỗ", true)
    );
    assert_eq!(
        client::mail_unread(find(&got, s2c::MAIL_UNREAD)),
        Some(true)
    );

    set(store.as_ref(), me, |p| p.bag = full_bag()).await;
    let got = ask(&mut a, c2s::MAIL_CLAIM, &client::mail_id(gift_id)).await;
    assert_eq!(note(&got), FULL_BAG);
    assert_eq!(
        client::mail_result(find(&got, s2c::MAIL_CLAIMED)),
        Some((gift_id, false))
    );
    assert!(all(&got, s2c::CHARACTER_INFO).is_empty());
    let got = ask(&mut a, c2s::MAIL_CLAIM, &client::mail_id(money_id)).await;
    assert_eq!(xu_of(&got), (19_000, 0));
    assert_eq!(
        client::mail_result(find(&got, s2c::MAIL_CLAIMED)),
        Some((money_id, true))
    );
    assert!(all(&got, s2c::BAG_SLOTS).is_empty() && all(&got, s2c::BAG).is_empty());

    set(store.as_ref(), me, |p| {
        p.bag.retain(|b| b.slot != 7);
    })
    .await;
    let got = ask(&mut a, c2s::MAIL_CLAIM, &client::mail_id(gift_id)).await;
    assert_eq!(opcodes(&got)[..2], [s2c::CHARACTER_INFO, s2c::BAG_SLOTS]);
    assert_eq!(xu_of(&got), (19_000, 5_000));
    let slots = client::bag_slots(find(&got, s2c::BAG_SLOTS)).unwrap();
    assert_eq!(slots.len(), 1);
    let (slot, row) = &slots[0];
    let row = row.as_ref().unwrap();
    assert_eq!((*slot, row.item_id, row.locked), (7, 3, true));
    let got = ask(&mut a, c2s::MAIL_CLAIM, &client::mail_id(gift_id)).await;
    assert_eq!(note(&got), "Thư này đã nhận quà rồi");

    let old = NewMail {
        xu: 7,
        expires_at: Some(t),
        ..NewMail::system(SYSTEM, "Quà cũ", "Hết hạn rồi")
    };
    let old_id = store.send_mail(me, old, t).await.unwrap().unwrap().id;
    let keep = NewMail {
        xu: 1,
        ..NewMail::system(SYSTEM, "Quà còn", "Chưa nhận")
    };
    let keep_id = store.send_mail(me, keep, t).await.unwrap().unwrap().id;
    let list = mails_in(&ask(&mut a, c2s::MAIL_LIST, &[]).await);
    assert!(list.iter().find(|m| m.id == old_id).unwrap().expired);
    let got = ask(&mut a, c2s::MAIL_CLAIM, &client::mail_id(old_id)).await;
    assert_eq!(note(&got), "Thư đã hết hạn, không nhận quà được nữa");

    let got = ask(&mut a, c2s::MAIL_DELETE_SPENT, &[]).await;
    assert_eq!(note(&got), "Đã xoá 3 thư");
    let left = mails_in(&got);
    assert_eq!(left.iter().map(|m| m.id).collect::<Vec<_>>(), [keep_id]);
    // Thư còn quà chưa nhận: không cho xoá (project), nhận rồi mới xoá được.
    let got = ask(&mut a, c2s::MAIL_DELETE, &client::mail_id(keep_id)).await;
    assert_eq!(
        client::mail_result(find(&got, s2c::MAIL_DELETED)),
        Some((keep_id, false))
    );
    assert_eq!(
        note(&got),
        "Thư còn quà chưa nhận, hãy nhận quà trước khi xoá"
    );
    assert_eq!(mails_in(&ask(&mut a, c2s::MAIL_LIST, &[]).await).len(), 1);
    ask(&mut a, c2s::MAIL_CLAIM, &client::mail_id(keep_id)).await;
    let got = ask(&mut a, c2s::MAIL_DELETE, &client::mail_id(keep_id)).await;
    assert_eq!(
        client::mail_result(find(&got, s2c::MAIL_DELETED)),
        Some((keep_id, true))
    );
    assert_eq!(
        client::mail_unread(find(&got, s2c::MAIL_UNREAD)),
        Some(false)
    );
    let got = ask(&mut a, c2s::MAIL_DELETE, &client::mail_id(keep_id)).await;
    assert_eq!(
        client::mail_result(find(&got, s2c::MAIL_DELETED)),
        Some((keep_id, false))
    );

    set(store.as_ref(), me, |p| {
        p.bag = full_bag();
        p.bag.retain(|b| b.slot != 0);
    })
    .await;
    for (i, n) in [1u16, 2, 1].into_iter().enumerate() {
        let m = NewMail {
            items: vec![MailItem::grant(&cat, Grant::locked(4, n))],
            ..NewMail::system(SYSTEM, format!("Áo {i}"), "")
        };
        store.send_mail(me, m, t + 10 + i as u64).await.unwrap();
    }
    let got = ask(&mut a, c2s::MAIL_CLAIM_ALL, &[]).await;
    assert_eq!(note(&got), "Đã nhận quà của 1 thư, rương đã đầy");
    let list = mails_in(&got);
    assert_eq!(
        list.iter()
            .map(|m| (m.title.as_str(), m.claimed, m.read))
            .collect::<Vec<_>>(),
        [
            ("Áo 2", true, true),
            ("Áo 1", false, false),
            ("Áo 0", false, false)
        ],
        "nhận được thì thành đã đọc, thư không đủ chỗ vẫn chưa đọc"
    );
    assert_eq!(
        client::mail_unread(find(&got, s2c::MAIL_UNREAD)),
        Some(true)
    );
    set(store.as_ref(), me, |p| p.bag.clear()).await;
    let got = ask(&mut a, c2s::MAIL_CLAIM_ALL, &[]).await;
    assert_eq!(note(&got), "Đã nhận quà của 2 thư");
    assert!(mails_in(&got).iter().all(|m| m.claimed && m.read));
    assert_eq!(
        client::mail_unread(find(&got, s2c::MAIL_UNREAD)),
        Some(false),
        "Nhận hết xong thì tắt chấm đỏ"
    );

    drop(a);
    let news = NewMail::system(SYSTEM, "Thông báo", "Chưa đọc");
    store.send_mail(me, news, t + 20).await.unwrap();
    let (mut r, mut w) = login(addr, "hom_thu_01").await;
    enter(&mut r, &mut w).await;
    let f = game_server::client::read_frame(&mut r).await.unwrap();
    assert_eq!(
        (f.opcode, client::mail_unread(&f.payload)),
        (s2c::MAIL_UNREAD, Some(true))
    );
}

async fn sell(c: &mut Conn, slot: u8, qty: u16, price: u64) -> (u64, Vec<Frame>) {
    let got = ask(
        c,
        c2s::MARKET_SELL,
        &client::market_sell(slot, qty, price, XU),
    )
    .await;
    let (id, s, q) = client::market_listed(find(&got, s2c::MARKET_LISTED)).unwrap();
    assert_eq!((s, q), (slot, qty));
    (id, got)
}

async fn page(c: &mut Conn, category: u8) -> client::MarketPage {
    let got = ask(c, c2s::MARKET_PAGE, &client::market_page_of(category, 1)).await;
    client::market_page(find(&got, s2c::MARKET_PAGE)).unwrap()
}

async fn mailbox(c: &mut Conn) -> (Vec<Frame>, Vec<client::MailHeader>) {
    tokio::time::sleep(Duration::from_millis(50)).await;
    let got = ask(c, c2s::MAIL_LIST, &[]).await;
    let list = mails_in(&got);
    (got, list)
}

async fn market_flow(store: Arc<dyn Store>, addr: std::net::SocketAddr, ua: &str, ub: &str) {
    let cat = Catalog::sample();
    let (sa, sb) = (
        id_of(store.as_ref(), ua).await,
        id_of(store.as_ref(), ub).await,
    );
    let mut a = login(addr, ua).await;
    enter(&mut a.0, &mut a.1).await;
    let mut b = login(addr, ub).await;
    enter(&mut b.0, &mut b.1).await;
    set(store.as_ref(), sa, |p| p.character.xu = 5_000).await;
    set(store.as_ref(), sb, |p| p.character.xu = 30_000).await;

    let got = ask(&mut a, c2s::MARKET_OPEN, &[]).await;
    let info = client::market_info(find(&got, s2c::MARKET_INFO)).unwrap();
    assert_eq!(
        info.rules,
        "Phí đăng bán 1.000 Xu, bán trong 24 giờ, phí chợ 5% khi bán được. Tiền bán được và vật phẩm hết hạn gửi về \
         hộp thư."
    );
    let swords_before = info.categories[0].2;

    let got = ask(
        &mut a,
        c2s::MARKET_SELL,
        &client::market_sell(2, 1, 999, XU),
    )
    .await;
    assert_eq!(note(&got), "Giá bán phải từ 1.000 tới 100.000.000 Xu");
    let (lid, got) = sell(&mut a, 2, 1, 20_000).await;
    assert_eq!(xu_of(&got).0, 4_000);
    let slots = client::bag_slots(find(&got, s2c::BAG_SLOTS)).unwrap();
    assert_eq!(slots, [(2, None)]);
    assert_eq!(note(&got), "Rao bán vật phẩm thành công");
    set(store.as_ref(), sa, |p| p.bag[0].locked = true).await;
    let got = ask(
        &mut a,
        c2s::MARKET_SELL,
        &client::market_sell(0, 1, 5_000, XU),
    )
    .await;
    assert_eq!(note(&got), "Vật phẩm không thể rao bán!");

    let got = ask(&mut b, c2s::MARKET_OPEN, &[]).await;
    let info = client::market_info(find(&got, s2c::MARKET_INFO)).unwrap();
    assert_eq!(info.categories[0].2, swords_before + 1);
    let p = page(&mut b, 0).await;
    let row = p.rows.iter().find(|r| r.id == lid).unwrap();
    assert_eq!(
        (
            row.name.as_str(),
            row.price,
            row.qty,
            row.durability,
            row.max_durability
        ),
        ("Kiếm gỗ", 20_000, 1, 60, 60)
    );
    let mine = page(&mut a, MINE).await;
    assert_eq!(mine.rows.iter().map(|r| r.id).collect::<Vec<_>>(), [lid]);

    let got = ask(&mut a, c2s::MARKET_BUY, &client::listing_id(lid)).await;
    assert_eq!(note(&got), "Không thể mua vật phẩm của chính mình");
    let bag_b = store.bag(sb).await.unwrap();
    set(store.as_ref(), sb, |p| p.bag = full_bag()).await;
    let got = ask(&mut b, c2s::MARKET_BUY, &client::listing_id(lid)).await;
    assert_eq!(note(&got), FULL_BAG);
    set(store.as_ref(), sb, move |p| p.bag = bag_b).await;

    let got = ask(&mut b, c2s::MARKET_BUY, &client::listing_id(lid)).await;
    assert_eq!(xu_of(&got).0, 10_000);
    assert_eq!(client::market_id(find(&got, s2c::MARKET_BOUGHT)), Some(lid));
    let slots = client::bag_slots(find(&got, s2c::BAG_SLOTS)).unwrap();
    let (bslot, row) = slots
        .iter()
        .find_map(|(s, r)| {
            r.as_ref()
                .filter(|r| r.item_id == 3)
                .map(|r| (*s, r.clone()))
        })
        .unwrap();
    assert!(!row.locked, "món mua ở chợ không khoá");
    let got = ask(&mut b, c2s::MARKET_BUY, &client::listing_id(lid)).await;
    assert_eq!(note(&got), GONE, "không bán hai lần");

    let (got, list) = mailbox(&mut a).await;
    let header = client::mail_new(find(&got, s2c::MAIL_NEW)).unwrap();
    assert_eq!(header.title, "Chợ trời: đã bán vật phẩm");
    assert_eq!(list[0].id, header.id);
    let got = ask(&mut a, c2s::MAIL_OPEN, &client::mail_id(header.id)).await;
    let c = client::mail_content(find(&got, s2c::MAIL_CONTENT)).unwrap();
    assert_eq!(
        c.body,
        "Kiếm gỗ x1 đã bán được 20.000 Xu. Phí chợ 5%: 1.000 Xu, thực nhận 19.000 Xu."
    );
    let got = ask(&mut a, c2s::MAIL_CLAIM, &client::mail_id(header.id)).await;
    assert_eq!(xu_of(&got).0, 4_000 + 19_000, "Xu chỉ cộng khi nhận thư");

    let (l2, got) = sell(&mut b, bslot, 1, 15_000).await;
    assert_eq!(xu_of(&got).0, 9_000);
    let got = ask(&mut b, c2s::MARKET_CANCEL, &client::listing_id(l2)).await;
    assert_eq!(
        client::market_id(find(&got, s2c::MARKET_CANCELLED)),
        Some(l2)
    );
    assert_eq!(note(&got), "Đã nhận lại vật phẩm Kiếm gỗ");
    assert_eq!(xu_of(&got).0, 9_000);
    let got = ask(&mut a, c2s::MARKET_CANCEL, &client::listing_id(l2)).await;
    assert_eq!(note(&got), GONE);

    let (l3, _) = sell(&mut b, bslot, 1, 15_000).await;
    let before = page(&mut b, MINE).await.rows[0].expires_at;
    let got = ask(&mut b, c2s::MARKET_EXTEND, &client::listing_id(l3)).await;
    assert_eq!(xu_of(&got).0, 7_000);
    let mine = client::market_page(find(&got, s2c::MARKET_PAGE)).unwrap();
    assert_eq!(
        mine.rows[0].expires_at,
        before + market::MarketRules::default().list_ms()
    );
    assert_eq!(note(&got), "Gia hạn vật phẩm thành công");

    let sent = store
        .market_expire(
            &cat,
            before + 2 * market::MarketRules::default().list_ms(),
            game_i18n::translate_vi(),
        )
        .await
        .unwrap();
    let back = sent.iter().find(|(to, _)| *to == sb).expect("thư trả món");
    assert_eq!(back.1.title, "Chợ trời: vật phẩm hết hạn");
    assert!(page(&mut b, MINE).await.rows.is_empty());
    let got = ask(&mut b, c2s::MAIL_CLAIM, &client::mail_id(back.1.id)).await;
    let slots = client::bag_slots(find(&got, s2c::BAG_SLOTS)).unwrap();
    assert!(slots
        .iter()
        .any(|(_, r)| r.as_ref().is_some_and(|r| r.item_id == 3 && !r.locked)));

    let (l4, _) = sell(&mut b, bslot, 1, 15_000).await;
    set(store.as_ref(), sb, |p| p.bag = full_bag()).await;
    let got = ask(&mut b, c2s::MARKET_CANCEL, &client::listing_id(l4)).await;
    assert_eq!(note(&got), "Rương đã đầy, Kiếm gỗ đã gửi về hộp thư");
    let h = client::mail_new(find(&got, s2c::MAIL_NEW)).unwrap();
    assert_eq!(h.title, "Chợ trời: thu hồi vật phẩm");
}

/// Mã tiền của MarketSell (giao thức 17): 0 Xu, 2 Kim.
const XU: u8 = 0;
const KIM: u8 = 2;

fn kim_of(frames: &[Frame]) -> u64 {
    client::character_info(find(frames, s2c::CHARACTER_INFO))
        .unwrap()
        .character
        .kim
}

/// Bán bằng Kim (`docs/rules/market.md#bán-bằng-kim`, khác game gốc, chủ game chọn 13/12): phí đăng vẫn là Xu, người mua
/// trả Kim (thiếu Kim thì báo Kim dù thừa Xu), thư trả Kim trừ phí chợ 5% làm tròn xuống.
async fn market_kim_flow(store: Arc<dyn Store>, addr: std::net::SocketAddr, ua: &str, ub: &str) {
    let (sa, sb) = (
        id_of(store.as_ref(), ua).await,
        id_of(store.as_ref(), ub).await,
    );
    let mut a = login(addr, ua).await;
    enter(&mut a.0, &mut a.1).await;
    let mut b = login(addr, ub).await;
    enter(&mut b.0, &mut b.1).await;
    set(store.as_ref(), sa, |p| {
        p.character.xu = 5_000;
        p.character.kim = 0;
        p.bag = vec![BagItem {
            slot: 0,
            item_id: 3,
            qty: 1,
            durability: 60,
            // Có số bảng dòng ở phần cao (`gear::stamp`): qua chợ giữ nguyên.
            roll: 3 << 32 | 77,
            ..Default::default()
        }];
    })
    .await;
    set(store.as_ref(), sb, |p| {
        p.character.xu = 1_000_000;
        p.character.kim = 150;
        p.bag.clear();
    })
    .await;

    let got = ask(&mut a, c2s::MARKET_OPEN, &[]).await;
    let info = client::market_info(find(&got, s2c::MARKET_INFO)).unwrap();
    assert_eq!(
        (
            info.kim_enabled,
            info.kim_min,
            info.kim_max,
            info.kim_percent
        ),
        (true, 1, 100_000, 5)
    );
    let got = ask(
        &mut a,
        c2s::MARKET_SELL,
        &client::market_sell(0, 1, 100_001, KIM),
    )
    .await;
    assert_eq!(note(&got), "Giá bán phải từ 1 tới 100.000 Kim");
    let got = ask(&mut a, c2s::MARKET_SELL, &client::market_sell(0, 1, 500, 1)).await;
    assert_eq!(note(&got), "Chỉ rao bán được bằng Xu hoặc Kim");
    let f = call(
        &mut a.0,
        &mut a.1,
        c2s::MARKET_SELL,
        &client::market_sell(0, 1, 500, XU)[..11],
    )
    .await;
    assert_eq!(f.opcode, s2c::ERROR, "thiếu byte tiền: sai bố cục");
    let mut a = login(addr, ua).await;
    enter(&mut a.0, &mut a.1).await;

    let got = ask(
        &mut a,
        c2s::MARKET_SELL,
        &client::market_sell(0, 1, 200, KIM),
    )
    .await;
    let (lid, _, _) = client::market_listed(find(&got, s2c::MARKET_LISTED)).unwrap();
    assert_eq!(
        (xu_of(&got).0, kim_of(&got)),
        (4_000, 0),
        "phí đăng 1.000 Xu"
    );

    let p = page(&mut b, 0).await;
    let row = p.rows.iter().find(|r| r.id == lid).unwrap();
    assert_eq!((row.price, row.currency), (200, KIM));
    let mine = page(&mut a, MINE).await;
    assert_eq!(
        mine.rows.iter().find(|r| r.id == lid).map(|r| r.currency),
        Some(KIM)
    );

    let got = ask(&mut b, c2s::MARKET_BUY, &client::listing_id(lid)).await;
    assert_eq!(note(&got), "Không đủ Kim để thực hiện");
    set(store.as_ref(), sb, |p| p.character.kim = 250).await;
    let got = ask(&mut b, c2s::MARKET_BUY, &client::listing_id(lid)).await;
    assert_eq!(client::market_id(find(&got, s2c::MARKET_BOUGHT)), Some(lid));
    assert_eq!((xu_of(&got).0, kim_of(&got)), (1_000_000, 50));
    let bought = store.bag(sb).await.unwrap();
    let rolls: Vec<u64> = bought.iter().map(|b| b.roll).collect();
    assert_eq!(rolls, [3 << 32 | 77]);

    let (got, _) = mailbox(&mut a).await;
    let header = client::mail_new(find(&got, s2c::MAIL_NEW)).unwrap();
    assert_eq!(header.title, "Chợ trời: đã bán vật phẩm");
    let got = ask(&mut a, c2s::MAIL_OPEN, &client::mail_id(header.id)).await;
    let c = client::mail_content(find(&got, s2c::MAIL_CONTENT)).unwrap();
    assert_eq!(
        c.body,
        "Kiếm gỗ x1 đã bán được 200 Kim. Phí chợ 5%: 10 Kim, thực nhận 190 Kim."
    );
    let got = ask(&mut a, c2s::MAIL_CLAIM, &client::mail_id(header.id)).await;
    assert_eq!(
        (xu_of(&got).0, kim_of(&got)),
        (4_000, 190),
        "Kim cộng khi nhận thư"
    );
}

#[tokio::test]
async fn market_kim_over_tcp() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), Catalog::sample(), fixed_day, |s| s).await;
    drop(new_player(addr, "kim_cho_01", "BanKimMot").await);
    drop(new_player(addr, "kim_cho_02", "MuaKimHai").await);
    market_kim_flow(store, addr, "kim_cho_01", "kim_cho_02").await;
}

/// `kim_enabled = false`: MarketInfo báo tắt, MarketSell bằng Kim bị từ chối; bán bằng Xu như cũ.
#[tokio::test]
async fn kim_selling_can_be_turned_off() {
    let store = Arc::new(MemoryStore::default());
    let mut cat = Catalog::sample();
    cat.market.kim_enabled = false;
    let addr = start(store.clone(), cat, fixed_day, |s| s).await;
    let mut a = new_player(addr, "kim_tat_01", "KimTatMot").await;
    let id = id_of(store.as_ref(), "kim_tat_01").await;
    set(store.as_ref(), id, |p| {
        p.character.xu = 5_000;
        p.bag = vec![BagItem {
            slot: 0,
            item_id: 3,
            qty: 1,
            durability: 60,
            ..Default::default()
        }];
    })
    .await;
    let got = ask(&mut a, c2s::MARKET_OPEN, &[]).await;
    let info = client::market_info(find(&got, s2c::MARKET_INFO)).unwrap();
    assert!(!info.kim_enabled);
    let got = ask(
        &mut a,
        c2s::MARKET_SELL,
        &client::market_sell(0, 1, 200, KIM),
    )
    .await;
    assert_eq!(note(&got), "Chợ trời đang tạm ngừng rao bán bằng Kim");
    sell(&mut a, 0, 1, 2_000).await;
}

async fn search(c: &mut Conn, category: u8, sort: u8, name: &str) -> Vec<Frame> {
    let body = client::market_search_of(category, 1, sort, name);
    ask(c, c2s::MARKET_SEARCH, &body).await
}

fn ids_of(frames: &[Frame]) -> Vec<u64> {
    let p = client::market_page(find(frames, s2c::MARKET_PAGE)).unwrap();
    p.rows.iter().map(|r| r.id).collect()
}

/// Tìm theo tên, xếp theo giá mỗi cái (MarketSearch 96, `docs/rules/market.md#tìm-và-xếp`). Chỉ xem Đang bán của
/// chính mình và lọc trong mục, nên chạy được cả trên PostgreSQL đã có món của lần chạy trước.
async fn market_search_flow(store: Arc<dyn Store>, addr: std::net::SocketAddr, user: &str) {
    let id = id_of(store.as_ref(), user).await;
    let mut a = login(addr, user).await;
    enter(&mut a.0, &mut a.1).await;
    set(store.as_ref(), id, |p| {
        p.character.xu = 100_000;
        p.bag = vec![
            BagItem {
                slot: 0,
                item_id: 3,
                qty: 1,
                durability: 60,
                ..Default::default()
            },
            BagItem {
                slot: 1,
                item_id: 6,
                qty: 1,
                durability: 60,
                ..Default::default()
            },
            BagItem {
                slot: 2,
                item_id: 1,
                qty: 10,
                ..Default::default()
            },
            BagItem {
                slot: 3,
                item_id: 5,
                qty: 1,
                durability: 60,
                ..Default::default()
            },
        ];
    })
    .await;
    // Giá mỗi cái: Kiếm gỗ 30.000, Kiếm sắt 10.000, Bình máu nhỏ 50.000 / 10 = 5.000.
    let (go, _) = sell(&mut a, 0, 1, 30_000).await;
    let (sat, _) = sell(&mut a, 1, 1, 10_000).await;
    let (binh, _) = sell(&mut a, 2, 10, 50_000).await;

    assert_eq!(ids_of(&search(&mut a, MINE, 0, "").await), [binh, sat, go]);
    assert_eq!(ids_of(&search(&mut a, MINE, 1, "").await), [binh, sat, go]);
    assert_eq!(
        ids_of(&search(&mut a, MINE, 2, "  ").await),
        [go, sat, binh]
    );
    assert_eq!(ids_of(&search(&mut a, MINE, 0, "KIEM").await), [sat, go]);
    assert_eq!(ids_of(&search(&mut a, MINE, 2, "kiếm").await), [go, sat]);
    assert_eq!(ids_of(&search(&mut a, MINE, 1, " bình MÁU ").await), [binh]);
    let got = search(&mut a, MINE, 1, "không có món này").await;
    let p = client::market_page(find(&got, s2c::MARKET_PAGE)).unwrap();
    assert_eq!((p.category, p.pages, p.page, p.rows.len()), (MINE, 1, 1, 0));

    // Tin Kim (5 Kim, rẻ hơn mọi tin Xu về số): xếp theo giá thì vẫn sau mọi tin Xu, cả tăng lẫn giảm.
    let got = ask(&mut a, c2s::MARKET_SELL, &client::market_sell(3, 1, 5, KIM)).await;
    let (kim, _, _) = client::market_listed(find(&got, s2c::MARKET_LISTED)).unwrap();
    assert_eq!(
        ids_of(&search(&mut a, MINE, 0, "").await),
        [kim, binh, sat, go]
    );
    assert_eq!(
        ids_of(&search(&mut a, MINE, 1, "").await),
        [binh, sat, go, kim]
    );
    assert_eq!(
        ids_of(&search(&mut a, MINE, 2, "").await),
        [go, sat, binh, kim]
    );

    // Lọc theo tiền: byte cuối của MarketSearch, đi cùng tên và cách xếp.
    let only = |currency: u8, sort: u8, name: &str| {
        client::market_search_in(MINE, 1, sort, name, currency)
    };
    for (body, want) in [
        (only(KIM, 0, ""), vec![kim]),
        (only(0, 0, ""), vec![binh, sat, go]),
        (only(0, 2, "kiem"), vec![go, sat]),
        (only(KIM, 0, "kiem go"), vec![]),
    ] {
        let got = ask(&mut a, c2s::MARKET_SEARCH, &body).await;
        assert_eq!(ids_of(&got), want);
    }
    // Các mục của tab Mua: chỉ còn tin đúng loại tiền, không mất tin nào của loại đó (PostgreSQL có thể còn món của lần
    // chạy trước, nên chỉ so tin của mình).
    for (currency, mine) in [(0, vec![go, sat, binh]), (KIM, vec![kim])] {
        let mut seen = vec![];
        for category in 0..market::CATEGORIES.len() as u8 {
            let body = client::market_search_in(category, 1, 0, "", currency);
            let got = ask(&mut a, c2s::MARKET_SEARCH, &body).await;
            let p = client::market_page(find(&got, s2c::MARKET_PAGE)).unwrap();
            assert!(
                p.rows.iter().all(|r| r.currency == currency),
                "{:?}",
                p.rows
            );
            seen.extend(p.rows.iter().map(|r| r.id));
        }
        for id in [go, sat, binh, kim] {
            assert_eq!(
                seen.contains(&id),
                mine.contains(&id),
                "tiền {currency}, tin {id}"
            );
        }
    }
    // 1 là Xu khóa: không có tin nào bán bằng tiền đó.
    let got = ask(&mut a, c2s::MARKET_SEARCH, &only(1, 0, "")).await;
    assert_eq!(note(&got), "Chỉ rao bán được bằng Xu hoặc Kim");

    // Mục Vũ Khí: chỉ món khớp tên (PostgreSQL có thể còn món của lần chạy trước).
    let got = search(&mut a, 0, 0, "kiem go").await;
    let p = client::market_page(find(&got, s2c::MARKET_PAGE)).unwrap();
    assert!(p.rows.iter().all(|r| r.name == "Kiếm gỗ"), "{:?}", p.rows);
    assert!(p.rows.iter().any(|r| r.id == go));

    let long = "a".repeat(market::QUERY_MAX + 1);
    assert_eq!(
        note(&search(&mut a, MINE, 0, &long).await),
        "Từ khoá tìm tối đa 32 ký tự"
    );
    assert_eq!(
        note(&search(&mut a, MINE, 3, "").await),
        "Không có cách xếp này"
    );
    assert_eq!(note(&search(&mut a, 9, 0, "").await), "Không có mục này");
    let f = call(&mut a.0, &mut a.1, c2s::MARKET_SEARCH, &[0, 0, 1, 0]).await;
    assert_eq!(f.opcode, s2c::ERROR, "thiếu chuỗi tên: sai bố cục");
}

/// Byte tiền chỉ được có một: thừa byte vẫn là gói sai.
#[tokio::test]
async fn market_search_refuses_extra_bytes() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), Catalog::sample(), fixed_day, |s| s).await;
    let mut a = new_player(addr, "tim_cho_02", "NguoiTimHai").await;
    let mut body = client::market_search_in(MINE, 1, 0, "", KIM);
    body.push(0);
    let f = call(&mut a.0, &mut a.1, c2s::MARKET_SEARCH, &body).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

#[tokio::test]
async fn market_over_tcp() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), Catalog::sample(), fixed_day, |s| s).await;
    drop(new_player(addr, "cho_troi_01", "NguoiBanMot").await);
    drop(new_player(addr, "cho_troi_02", "NguoiMuaHai").await);
    market_flow(store, addr, "cho_troi_01", "cho_troi_02").await;
}

#[tokio::test]
async fn market_search_over_tcp() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), Catalog::sample(), fixed_day, |s| s).await;
    drop(new_player(addr, "tim_cho_01", "NguoiTimMot").await);
    market_search_flow(store, addr, "tim_cho_01").await;
}

#[tokio::test]
async fn trades_are_refused_in_battle() {
    let store = Arc::new(MemoryStore::default());
    let mut cat = Catalog::sample();
    let sp = cat.spawns[0].clone();
    cat.start = game_core::data::Start {
        map: sp.map,
        x: sp.x,
        y: sp.y,
    };
    let addr = start(store.clone(), cat, fixed_day, |s| s).await;
    let mut a = new_player(addr, "dang_danh_01", "DangDanhMot").await;
    let got = ask(&mut a, c2s::CHALLENGE, &client::challenge(sp.id)).await;
    assert!(
        !all(&got, s2c::BATTLE_START).is_empty(),
        "{:?}",
        notes(&got)
    );
    for (op, body) in [
        (c2s::MARKET_SELL, client::market_sell(2, 1, 5_000, KIM)),
        (c2s::MARKET_BUY, client::listing_id(1)),
        (c2s::MAIL_CLAIM_ALL, Vec::new()),
        (c2s::MAIL_DELETE_SPENT, Vec::new()),
    ] {
        let got = ask(&mut a, op, &body).await;
        assert_eq!(note(&got), "Đang trong trận", "opcode {op}");
    }
    assert!(!all(&ask(&mut a, c2s::MARKET_OPEN, &[]).await, s2c::MARKET_INFO).is_empty());
    assert!(!all(&ask(&mut a, c2s::MAIL_LIST, &[]).await, s2c::MAIL_LIST).is_empty());
    let f = call(&mut a.0, &mut a.1, c2s::MARKET_BUY, &[1, 2]).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

#[tokio::test]
async fn mail_and_market_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg: Arc<dyn Store> = Arc::new(PgStore::connect(&url).await.unwrap());
    let tag = now() % 100_000_000;
    let addr = start(pg.clone(), Catalog::sample(), fixed_day, |s| s).await;
    let users: Vec<String> = (1..=5).map(|i| format!("mk{i}_{tag}")).collect();
    for (i, u) in users.iter().enumerate() {
        drop(new_player(addr, u, &format!("Cho{i}{tag}")).await);
    }
    market_flow(pg.clone(), addr, &users[0], &users[1]).await;
    market_search_flow(pg.clone(), addr, &users[3]).await;
    // Người bán riêng (users[4]): thư bán được không lẫn vào hòm thư của users[2] mà phần sau đếm.
    market_kim_flow(pg.clone(), addr, &users[4], &users[3]).await;

    let cat = Catalog::sample();
    let ids = [
        id_of(pg.as_ref(), &users[0]).await,
        id_of(pg.as_ref(), &users[1]).await,
        id_of(pg.as_ref(), &users[2]).await,
    ];

    let t = now();
    let m = NewMail {
        xu_khoa: 777,
        items: vec![MailItem::grant(&cat, Grant::locked(1, 2))],
        ..NewMail::system(SYSTEM, "Quà một lần", "")
    };
    let mid = pg.send_mail(ids[2], m, t).await.unwrap().unwrap().id;
    let before = pg.bag(ids[2]).await.unwrap();
    let (x, y) = tokio::join!(
        pg.claim_mail(&cat, ids[2], Pick::One(mid), t),
        pg.claim_mail(&cat, ids[2], Pick::All, t)
    );
    let (x, y) = (x.unwrap(), y.unwrap());
    assert_eq!(x.claimed.len() + y.claimed.len(), 1, "{x:?} {y:?}");
    let got = pg.mails(ids[2], 10).await.unwrap();
    let got = got.iter().find(|m| m.id == mid).unwrap();
    assert!(got.claimed && got.read, "nhận quà là đã đọc");
    assert!(!pg.has_unread(ids[2]).await.unwrap());
    let c = pg.character(&users[2]).await.unwrap().unwrap();
    assert_eq!(c.xu_khoa, 777);
    let after = pg.bag(ids[2]).await.unwrap();
    let potions = |b: &[BagItem]| -> u32 {
        b.iter()
            .filter(|i| i.item_id == 1)
            .map(|i| i.qty as u32)
            .sum()
    };
    assert_eq!(potions(&after), potions(&before) + 2);
    let keyed = NewMail::system(SYSTEM, "Quà boss", "").with_key(format!("t:{tag}"));
    assert!(pg
        .send_mail(ids[2], keyed.clone(), t)
        .await
        .unwrap()
        .is_some());
    assert!(pg.send_mail(ids[2], keyed, t).await.unwrap().is_none());

    for &id in &ids[1..] {
        pg.update_player(
            id,
            Box::new(|p| {
                p.character.xu = 50_000;
                p.bag.clear();
            }),
        )
        .await
        .unwrap();
    }
    let seller_bag = pg.bag(ids[0]).await.unwrap();
    let slot = seller_bag
        .iter()
        .find(|b| !b.locked)
        .expect("còn món chưa khoá")
        .slot;
    let listed = pg
        .market_list(
            &cat,
            ids[0],
            slot,
            1,
            10_000,
            game_core::wallet::Currency::Xu,
            t,
        )
        .await
        .unwrap()
        .unwrap();
    let lid = listed.listing.id;
    let (x, y) = tokio::join!(
        pg.market_buy(&cat, ids[1], lid, t + 1, game_i18n::translate_vi()),
        pg.market_buy(&cat, ids[2], lid, t + 1, game_i18n::translate_vi())
    );
    let (x, y) = (x.unwrap(), y.unwrap());
    assert_eq!(x.is_ok() as u8 + y.is_ok() as u8, 1, "{x:?} {y:?}");
    let lost = if x.is_ok() { y } else { x };
    assert_eq!(
        lost.unwrap_err(),
        game_core::action::GameError::from(market::MarketError::Gone)
    );
    let mails = pg.mails(ids[0], 50).await.unwrap();
    let sold: Vec<_> = mails
        .iter()
        .filter(|m| m.title == "Chợ trời: đã bán vật phẩm" && m.xu == 9_500)
        .collect();
    assert_eq!(sold.len(), 1);
    let xus = [
        pg.character(&users[1]).await.unwrap().unwrap().xu,
        pg.character(&users[2]).await.unwrap().unwrap().xu,
    ];
    let mut xus = xus.to_vec();
    xus.sort();
    assert_eq!(xus, [40_000, 50_000], "chỉ một người trả tiền");

    let n = pg.delete_spent_mails(ids[2], t).await.unwrap();
    assert_eq!(n, 2, "thư đã nhận và thư không quà");
    let left = pg.mails(ids[2], 50).await.unwrap();
    assert!(left.iter().all(|m| m.claimable(t)), "{left:?}");
}
