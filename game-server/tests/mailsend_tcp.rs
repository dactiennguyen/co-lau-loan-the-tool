//! Gửi thư giữa người chơi và Thư đã gửi qua TCP, trên bộ nhớ và PostgreSQL (`docs/rules/mail.md#gửi-thư`):
//! gửi kèm món, người nhận đang online có thư ngay, nhận quà, trạng thái Thư đã gửi, các lời từ chối, giới hạn
//! 24 giờ, hai lần gửi cùng một ô cùng lúc, hai người gửi cho nhau cùng lúc.

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::Catalog;
use game_core::mail::send::{self, Attach, Draft};
use game_core::mail::MailError;
use game_core::model::BagItem;
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, mailsend as mc};
use game_storage::{MemoryStore, PgStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

type Conn = (OwnedReadHalf, OwnedWriteHalf);

fn now() -> u64 {
    std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis() as u64
}

async fn ask(c: &mut Conn, opcode: u16, body: &[u8]) -> Vec<Frame> {
    exchange(&mut c.0, &mut c.1, opcode, body).await
}

async fn id_of(store: &dyn Store, user: &str) -> i64 {
    store.character(user).await.unwrap().unwrap().id
}

async fn set(store: &dyn Store, id: i64, f: impl FnOnce(&mut game_core::model::Player) + Send) {
    store.update_player(id, Box::new(f)).await.unwrap();
}

fn mail(to: &str, items: &[(u8, u16)]) -> Vec<u8> {
    mc::mail_send(to, "Quà nhỏ", "Cầm lấy nhé\ndùng dần", items)
}

/// Mã bốc có số bảng dòng ở phần cao (`gear::stamp`).
const BIG_ROLL: u64 = 3 << 32 | 77;

fn draft(to: &str, items: &[(u8, u16)]) -> Draft {
    Draft {
        to: to.into(),
        title: "Thư thử".into(),
        body: String::new(),
        items: items
            .iter()
            .map(|&(slot, qty)| Attach { slot, qty })
            .collect(),
    }
    .checked()
    .unwrap()
}

/// Bị từ chối: MailSendResult 1 và Notice cùng lời, không đổi tiền hay túi.
async fn refused(c: &mut Conn, body: &[u8], want: &str) {
    let got = ask(c, c2s::MAIL_SEND, body).await;
    assert_eq!(
        mc::send_result(find(&got, s2c::MAIL_SEND_RESULT)),
        Some((false, want.to_string()))
    );
    assert_eq!(client::notice(find(&got, s2c::NOTICE)).unwrap(), want);
    assert!(all(&got, s2c::CHARACTER_INFO).is_empty() && all(&got, s2c::BAG_SLOTS).is_empty());
}

async fn sent_list(c: &mut Conn) -> Vec<mc::SentRow> {
    let got = ask(c, c2s::MAIL_SENT_LIST, &[]).await;
    mc::sent_list(find(&got, s2c::MAIL_SENT_LIST)).unwrap()
}

fn qty_at(bag: &[BagItem], slot: u8) -> u16 {
    bag.iter().find(|b| b.slot == slot).map_or(0, |b| b.qty)
}

async fn flow(store: Arc<dyn Store>, addr: std::net::SocketAddr, tag: &str) {
    let (an, bn) = (format!("GuiA{tag}"), format!("NhanB{tag}"));
    let (ua, ub) = (format!("gui_a_{tag}"), format!("nhan_b_{tag}"));
    let mut a = new_player(addr, &ua, &an).await;
    let mut b = new_player(addr, &ub, &bn).await;
    let (ia, ib) = (
        id_of(store.as_ref(), &ua).await,
        id_of(store.as_ref(), &ub).await,
    );
    let cat = Catalog::sample();
    // Túi khởi đầu: ô 0 10 Bình máu nhỏ, ô 1 10 Bình nội lực nhỏ, ô 2 Kiếm gỗ, ô 3 Áo vải (khoá ở đây).
    set(store.as_ref(), ia, |p| {
        p.character.xu = 2_500;
        p.bag.iter_mut().find(|i| i.slot == 3).unwrap().locked = true;
        let sword = p.bag.iter_mut().find(|i| i.slot == 2).unwrap();
        (sword.durability, sword.roll) = (33, BIG_ROLL);
    })
    .await;
    assert!(sent_list(&mut a).await.is_empty());

    // Gửi: tên không phân biệt hoa thường; tiền và túi trước rồi kết quả, không có Notice.
    let got = ask(
        &mut a,
        c2s::MAIL_SEND,
        &mail(&bn.to_uppercase(), &[(0, 4), (2, 1)]),
    )
    .await;
    assert_eq!(
        opcodes(&got)[..2],
        [s2c::CHARACTER_INFO, s2c::BAG_SLOTS],
        "{:?}",
        opcodes(&got)
    );
    assert_eq!(*opcodes(&got).last().unwrap(), s2c::MAIL_SEND_RESULT);
    assert_eq!(
        mc::send_result(find(&got, s2c::MAIL_SEND_RESULT)),
        Some((true, format!("Đã gửi thư cho {bn}")))
    );
    assert!(all(&got, s2c::NOTICE).is_empty());
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(info.character.xu, 1_500, "phí 1.000 Xu");
    let slots = client::bag_slots(find(&got, s2c::BAG_SLOTS)).unwrap();
    assert_eq!(slots.len(), 2);
    assert!(slots.iter().any(|(s, r)| *s == 2 && r.is_none()));
    assert!(slots
        .iter()
        .any(|(s, r)| *s == 0 && r.as_ref().unwrap().qty == 6));

    // Người nhận đang online: MailNew, MailUnread trước gói trả lời của lần hỏi kế tiếp.
    let got = ask(&mut b, c2s::MAIL_LIST, &[]).await;
    let h = client::mail_new(find(&got, s2c::MAIL_NEW)).unwrap();
    assert_eq!(
        (h.title.as_str(), h.sender.as_str(), h.has_gift, h.read),
        ("Quà nhỏ", an.as_str(), true, false)
    );
    assert_eq!(
        client::mail_unread(find(&got, s2c::MAIL_UNREAD)),
        Some(true)
    );
    let mid = h.id;

    let s = sent_list(&mut a).await;
    assert_eq!(s.len(), 1);
    assert_eq!(
        (s[0].id, s[0].to.as_str(), s[0].title.as_str(), s[0].status),
        (mid, bn.as_str(), "Quà nhỏ", send::STATUS_WAITING)
    );
    assert_eq!(s[0].body, "Cầm lấy nhé\ndùng dần");
    assert_eq!(
        s[0].items
            .iter()
            .map(|i| (i.item_id, i.qty, i.locked))
            .collect::<Vec<_>>(),
        [(1, 4, false), (3, 1, false)]
    );

    // Nhận: món vào túi người nhận, độ bền của kiếm giữ nguyên; Thư đã gửi thành "đã nhận".
    let got = ask(&mut b, c2s::MAIL_OPEN, &client::mail_id(mid)).await;
    let content = client::mail_content(find(&got, s2c::MAIL_CONTENT)).unwrap();
    assert_eq!(
        (content.sender.as_str(), content.items.len(), content.xu),
        (an.as_str(), 2, 0)
    );
    let before = store.bag(ib).await.unwrap();
    let got = ask(&mut b, c2s::MAIL_CLAIM, &client::mail_id(mid)).await;
    assert_eq!(
        client::mail_result(find(&got, s2c::MAIL_CLAIMED)),
        Some((mid, true))
    );
    let after = store.bag(ib).await.unwrap();
    assert_eq!(qty_at(&after, 0), qty_at(&before, 0) + 4);
    let swords: Vec<&BagItem> = after
        .iter()
        .filter(|i| i.item_id == 3 && i.durability == 33)
        .collect();
    assert_eq!(swords.len(), 1);
    assert!(!swords[0].locked);
    assert_eq!(swords[0].roll, BIG_ROLL);
    assert_eq!(sent_list(&mut a).await[0].status, send::STATUS_CLAIMED);
    // Người nhận xoá thư đã nhận: Thư đã gửi vẫn còn, vẫn "đã nhận".
    ask(&mut b, c2s::MAIL_DELETE, &client::mail_id(mid)).await;
    let s = sent_list(&mut a).await;
    assert_eq!((s.len(), s[0].status), (1, send::STATUS_CLAIMED));

    // Từ chối.
    refused(
        &mut a,
        &mail("Không Có Ai", &[(0, 1)]),
        "Không tìm thấy nhân vật Không Có Ai",
    )
    .await;
    refused(
        &mut a,
        &mail(&an.to_lowercase(), &[(0, 1)]),
        "Không thể gửi thư cho chính mình",
    )
    .await;
    refused(
        &mut a,
        &mail(&bn, &[(0, 1), (3, 1)]),
        "Vật phẩm không thể gửi!",
    )
    .await;
    let seven: Vec<(u8, u16)> = (0..7).map(|s| (s, 1)).collect();
    refused(
        &mut a,
        &mail(&bn, &seven),
        "Chỉ đính kèm được tối đa 6 vật phẩm",
    )
    .await;
    refused(&mut a, &mail(&bn, &[]), "Chưa chọn vật phẩm để gửi!").await;
    refused(&mut a, &mail(&bn, &[(0, 7)]), "Không đủ số lượng để gửi").await;
    refused(&mut a, &mail(&bn, &[(9, 1)]), "Ô túi không có vật phẩm").await;
    refused(
        &mut a,
        &mc::mail_send(&bn, "  ", "", &[(0, 1)]),
        "Chưa nhập chủ đề",
    )
    .await;
    set(store.as_ref(), ia, |p| p.character.xu = 999).await;
    refused(&mut a, &mail(&bn, &[(0, 1)]), "Không đủ Xu để thực hiện").await;
    let bag_a = store.bag(ia).await.unwrap();
    assert_eq!(qty_at(&bag_a, 0), 6, "không lấy món nào");
    assert_eq!(sent_list(&mut a).await.len(), 1);

    // Hai lần gửi cả chồng ở cùng một ô cùng lúc: chỉ một lần được.
    set(store.as_ref(), ia, |p| p.character.xu = 1_000_000).await;
    let t = now();
    let (x, y) = tokio::join!(
        store.send_player_mail(&cat, ia, draft(&bn, &[(1, 10)]), t),
        store.send_player_mail(&cat, ia, draft(&bn, &[(1, 10)]), t)
    );
    let (x, y) = (x.unwrap(), y.unwrap());
    assert_eq!(x.is_ok() as u8 + y.is_ok() as u8, 1, "{x:?} {y:?}");
    let lost = if x.is_ok() { y } else { x };
    assert_eq!(lost.map(|_| ()), Err(MailError::EmptySlot.into()));
    let c = store.character(&ua).await.unwrap().unwrap();
    assert_eq!(c.xu, 999_000, "một phí");

    // Hai người gửi cho nhau cùng lúc: không khoá vòng, cả hai được.
    set(store.as_ref(), ib, |p| p.character.xu = 5_000).await;
    let (x, y) = tokio::join!(
        store.send_player_mail(&cat, ia, draft(&bn, &[(0, 1)]), t),
        store.send_player_mail(&cat, ib, draft(&an, &[(0, 1)]), t)
    );
    assert!(x.unwrap().is_ok() && y.unwrap().is_ok());

    // Giới hạn 24 giờ (A đã gửi 3 thư): thư thứ PER_DAY + 1 bị từ chối, qua 24 giờ thì gửi lại được.
    set(store.as_ref(), ia, |p| {
        p.bag.iter_mut().find(|i| i.slot == 0).unwrap().qty = 99;
    })
    .await;
    for _ in 3..send::PER_DAY {
        let r = store.send_player_mail(&cat, ia, draft(&bn, &[(0, 1)]), t);
        assert!(r.await.unwrap().is_ok());
    }
    let r = store.send_player_mail(&cat, ia, draft(&bn, &[(0, 1)]), t + 1);
    assert_eq!(
        r.await.unwrap().map(|_| ()),
        Err(MailError::DailyLimit { max: send::PER_DAY }.into())
    );
    let later = t + send::DAY_MS + 1;
    let r = store.send_player_mail(&cat, ia, draft(&bn, &[(0, 1)]), later);
    assert!(r.await.unwrap().is_ok());
    let s = sent_list(&mut a).await;
    assert_eq!(s.len(), send::SENT_LIST_MAX);
    assert_eq!(s[0].sent_at, later, "mới trước");
    assert!(s.iter().all(|x| x.id != mid), "chỉ 50 thư mới nhất");

    // Gói sai bố cục: đóng kết nối.
    let f = call(&mut a.0, &mut a.1, c2s::MAIL_SEND, &[0, 1]).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

#[tokio::test]
async fn mail_send_over_tcp() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), Catalog::sample(), fixed_day, |s| s).await;
    flow(store, addr, "mem").await;
}

#[tokio::test]
async fn sending_is_refused_in_battle() {
    let store = Arc::new(MemoryStore::default());
    let mut cat = Catalog::sample();
    let sp = cat.spawns[0].clone();
    cat.start = game_core::data::Start {
        map: sp.map,
        x: sp.x,
        y: sp.y,
    };
    let addr = start(store.clone(), cat, fixed_day, |s| s).await;
    drop(new_player(addr, "thu_tran_b", "ThuTranB").await);
    let mut a = new_player(addr, "thu_tran_a", "ThuTranA").await;
    let got = ask(&mut a, c2s::CHALLENGE, &client::challenge(sp.id)).await;
    assert!(!all(&got, s2c::BATTLE_START).is_empty());
    let got = ask(&mut a, c2s::MAIL_SEND, &mail("ThuTranB", &[(0, 1)])).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).unwrap(),
        "Đang trong trận"
    );
    assert!(all(&got, s2c::MAIL_SEND_RESULT).is_empty());
    assert!(sent_list(&mut a).await.is_empty(), "xem được trong trận");

    // Chưa vào game: đóng kết nối.
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(&mut r, &mut w, c2s::MAIL_SENT_LIST, &[]).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

#[tokio::test]
async fn mail_send_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let store = Arc::new(PgStore::connect(&url).await.unwrap());
    let pg: Arc<dyn Store> = store.clone();
    let tag = format!("{}", now() % 100_000);
    let addr = start(pg.clone(), Catalog::sample(), fixed_day, |s| s).await;
    flow(pg, addr, &tag).await;
    let users = vec![format!("gui_a_{tag}"), format!("nhan_b_{tag}")];
    sqlx::query("DELETE FROM accounts WHERE username = ANY($1)")
        .bind(&users)
        .execute(store.pool())
        .await
        .unwrap();
}
