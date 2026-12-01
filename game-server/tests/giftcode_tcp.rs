//! Mã quà tặng qua TCP, trên bộ nhớ và PostgreSQL (`docs/rules/giftcode.md`): quà vào hòm thư, mỗi nhân vật một
//! lần, chữ thường và dấu cách được bỏ qua, mã sai, nhập quá nhanh, hết hạn, chưa đủ cấp.

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::Catalog;
use game_core::giftcode as gc;
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, giftcode as gcc};
use game_storage::{AdminStore, MemoryStore, PgStore, Store};

async fn redeem(
    c: &mut (
        tokio::net::tcp::OwnedReadHalf,
        tokio::net::tcp::OwnedWriteHalf,
    ),
    code: &str,
) -> Vec<Frame> {
    exchange(&mut c.0, &mut c.1, c2s::GIFT_CODE, &gcc::gift_code(code)).await
}

fn said(got: &[Frame]) -> (bool, String) {
    gcc::gift_code_result(find(got, s2c::GIFT_CODE_RESULT)).unwrap()
}

async fn flow(addr: std::net::SocketAddr, tag: &str) {
    let mut a = new_player(addr, &format!("qua_{tag}"), &format!("Quà {tag}")).await;

    // Mã thật gõ chữ thường, có dấu cách: thư quà tới ngay.
    let got = redeem(&mut a, "  tanthu ").await;
    assert_eq!(said(&got), (true, gc::OK.into()));
    assert!(all(&got, s2c::NOTICE).is_empty());
    let mail = client::mail_new(find(&got, s2c::MAIL_NEW)).unwrap();
    assert_eq!((mail.title.as_str(), mail.has_gift), ("Quà Tân Thủ", true));
    assert_eq!(
        client::mail_unread(find(&got, s2c::MAIL_UNREAD)),
        Some(true)
    );

    // Ngay sau đó: quá nhanh (lời của game gốc, kèm Notice).
    let got = redeem(&mut a, "TANTHU").await;
    assert_eq!(said(&got), (false, gc::TOO_FAST.into()));
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some(gc::TOO_FAST)
    );

    tokio::time::sleep(gc::GAP).await;
    let got = redeem(&mut a, "TANTHU").await;
    assert_eq!(said(&got), (false, gc::USED.into()));
    assert!(all(&got, s2c::MAIL_NEW).is_empty());

    tokio::time::sleep(gc::GAP).await;
    let got = redeem(&mut a, "SAIMA2026").await;
    assert_eq!(said(&got), (false, gc::UNKNOWN.into()));

    tokio::time::sleep(gc::GAP).await;
    let got = redeem(&mut a, "hethan").await;
    assert_eq!(said(&got), (false, gc::EXPIRED.into()));

    tokio::time::sleep(gc::GAP).await;
    let got = redeem(&mut a, "CAP10").await;
    assert_eq!(said(&got), (false, gc::LOW_LEVEL.into()));

    // Mã trống không tính là một lần nhập.
    let got = redeem(&mut a, "   ").await;
    assert_eq!(said(&got), (false, gc::EMPTY.into()));

    // Chỉ một thư quà trong hòm thư.
    let got = exchange(&mut a.0, &mut a.1, c2s::MAIL_LIST, &[]).await;
    let list = client::mail_list(find(&got, s2c::MAIL_LIST)).unwrap();
    assert_eq!(list.iter().filter(|m| m.title == "Quà Tân Thủ").count(), 1);

    // Nhận quà rồi xoá thư: nhập lại mã vẫn là đã dùng, không có thư quà mới.
    exchange(&mut a.0, &mut a.1, c2s::MAIL_CLAIM_ALL, &[]).await;
    exchange(&mut a.0, &mut a.1, c2s::MAIL_DELETE_SPENT, &[]).await;
    let got = exchange(&mut a.0, &mut a.1, c2s::MAIL_LIST, &[]).await;
    let list = client::mail_list(find(&got, s2c::MAIL_LIST)).unwrap();
    assert!(list.iter().all(|m| m.title != "Quà Tân Thủ"));
    tokio::time::sleep(gc::GAP).await;
    let got = redeem(&mut a, "TANTHU").await;
    assert_eq!(said(&got), (false, gc::USED.into()));
    assert!(all(&got, s2c::MAIL_NEW).is_empty());
}

#[tokio::test]
async fn gift_codes_over_tcp() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store, Catalog::sample(), fixed_day, |s| s).await;
    flow(addr, "mem").await;
}

#[tokio::test]
async fn gift_code_needs_the_game_and_a_good_layout() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store, Catalog::sample(), fixed_day, |s| s).await;
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(&mut r, &mut w, c2s::GIFT_CODE, &gcc::gift_code("TANTHU")).await;
    assert_eq!(f.opcode, s2c::ERROR);

    let mut a = new_player(addr, "qua_bo_cuc", "Quà Bố Cục").await;
    let f = call(&mut a.0, &mut a.1, c2s::GIFT_CODE, &[0, 9, b'x']).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

#[tokio::test]
async fn gift_codes_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let store = Arc::new(PgStore::connect(&url).await.unwrap());
    let pg: Arc<dyn Store> = store.clone();
    let ms = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis();
    let tag = format!("{}", ms % 100_000);
    let addr = start(pg, Catalog::sample(), fixed_day, |s| s).await;
    flow(addr, &tag).await;
    // Trang quản trị đếm và liệt kê người đã nhận từ `mail_keys` (docs/rules/admin.md#bạn-bè-thư-bảng-xếp-hạng).
    let counts = store.mail_key_counts(&gc::mail_key("")).await.unwrap();
    let used = counts
        .iter()
        .find(|(k, _)| *k == gc::mail_key("TANTHU"))
        .map(|(_, n)| *n);
    assert!(used.is_some_and(|n| n >= 1), "{counts:?}");
    let (holders, total) = store
        .mail_key_holders(&gc::mail_key("TANTHU"), 200, 0)
        .await
        .unwrap();
    assert!(total >= 1);
    assert!(
        holders.iter().any(|h| h.name == format!("Quà {tag}")),
        "{holders:?}"
    );
    sqlx::query("DELETE FROM accounts WHERE username = $1")
        .bind(format!("qua_{tag}"))
        .execute(store.pool())
        .await
        .unwrap();
}
