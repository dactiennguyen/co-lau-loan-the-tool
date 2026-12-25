//! Mã quà tặng qua TCP, trên bộ nhớ và PostgreSQL (`docs/rules/giftcode.md`): quà vào hòm thư, mỗi nhân vật một
//! lần, chữ thường và dấu cách được bỏ qua, mã sai, nhập quá nhanh, hết hạn, chưa đủ cấp, chưa tới ngày, không dành
//! cho mình, hết lượt, lô mã dùng một lần.

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::Catalog;
use game_core::giftcode as gc;
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, giftcode as gcc};
use game_storage::{AdminStore, GiftBatch, GiftStore, MemoryStore, PgStore, Store};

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
    let mut a = new_player(addr, &format!("qua_{tag}"), &format!("Qua{tag}")).await;

    // Mã thật gõ chữ thường, có dấu cách: thư quà tới ngay.
    let got = redeem(&mut a, "  tanthu ").await;
    assert_eq!(
        said(&got),
        (
            true,
            "Nhập mã thành công, phần thưởng đã được gửi vào hộp thư".into()
        )
    );
    assert!(all(&got, s2c::NOTICE).is_empty());
    let mail = client::mail_new(find(&got, s2c::MAIL_NEW)).unwrap();
    assert_eq!((mail.title.as_str(), mail.has_gift), ("Quà Tân Thủ", true));
    assert_eq!(
        client::mail_unread(find(&got, s2c::MAIL_UNREAD)),
        Some(true)
    );

    // Ngay sau đó: quá nhanh (lời của game gốc, kèm Notice).
    let got = redeem(&mut a, "TANTHU").await;
    assert_eq!(
        said(&got),
        (false, "Bạn nhập mã quá nhanh, vui lòng thử lại sau".into())
    );
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Bạn nhập mã quá nhanh, vui lòng thử lại sau")
    );

    tokio::time::sleep(gc::GAP).await;
    let got = redeem(&mut a, "TANTHU").await;
    assert_eq!(said(&got), (false, "Nhân vật này đã dùng mã rồi".into()));
    assert!(all(&got, s2c::MAIL_NEW).is_empty());

    tokio::time::sleep(gc::GAP).await;
    let got = redeem(&mut a, "SAIMA2026").await;
    assert_eq!(said(&got), (false, "Mã không tồn tại".into()));

    tokio::time::sleep(gc::GAP).await;
    let got = redeem(&mut a, "hethan").await;
    assert_eq!(said(&got), (false, "Mã đã hết hạn".into()));

    tokio::time::sleep(gc::GAP).await;
    let got = redeem(&mut a, "CAP10").await;
    assert_eq!(said(&got), (false, "Chưa đủ cấp để dùng mã này".into()));

    // Mã trống không tính là một lần nhập.
    let got = redeem(&mut a, "   ").await;
    assert_eq!(said(&got), (false, "Bạn chưa nhập mã quà tặng.".into()));

    tokio::time::sleep(gc::GAP).await;
    let got = redeem(&mut a, "SAPTOI").await;
    assert_eq!(said(&got), (false, "Mã chưa đến giờ dùng".into()));

    tokio::time::sleep(gc::GAP).await;
    let got = redeem(&mut a, "RIENG").await;
    assert_eq!(said(&got), (false, "Mã không dành cho nhân vật này".into()));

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
    assert_eq!(said(&got), (false, "Nhân vật này đã dùng mã rồi".into()));
    assert!(all(&got, s2c::MAIL_NEW).is_empty());
}

/// Mã một lượt và lô mã: hai người chơi cùng nhập. Lô `per_character` thì mỗi người một mã của lô.
async fn limited(addr: std::net::SocketAddr, store: &dyn Store, tag: &str) {
    let mut a = new_player(addr, &format!("luot_a_{tag}"), &format!("LuotA{tag}")).await;
    let mut b = new_player(addr, &format!("luot_b_{tag}"), &format!("LuotB{tag}")).await;

    // MOTLUOT: chỉ người đầu tiên (trên PostgreSQL có thể đã có người dùng từ lần chạy trước).
    let first = said(&redeem(&mut a, "MOTLUOT").await);
    let second = said(&redeem(&mut b, "MOTLUOT").await);
    assert_eq!(second, (false, "Mã đã hết lượt dùng".into()), "{first:?}");

    let template = gc::find(&Catalog::sample(), "TANTHU").unwrap().clone();
    let batch = store
        .gift_batch_insert(GiftBatch {
            id: 0,
            name: format!("Lô {tag}"),
            template: gc::GiftCode {
                code: format!("L{}-", tag.to_uppercase()),
                ..template
            },
            per_character: true,
            disabled: false,
            created_by: "test".into(),
            created_at: 1,
            total: 0,
            used: 0,
        })
        .await
        .unwrap();
    let codes: Vec<String> = (1..=3)
        .map(|i| format!("L{}-{i}", tag.to_uppercase()))
        .collect();
    let added = store
        .gift_batch_add_codes(batch.id, codes.clone())
        .await
        .unwrap();
    assert_eq!(added.len(), 3);
    assert!(store
        .gift_batch_add_codes(batch.id, codes.clone())
        .await
        .unwrap()
        .is_empty());

    tokio::time::sleep(gc::GAP).await;
    let got = redeem(&mut a, &codes[0].to_lowercase()).await;
    assert_eq!(
        said(&got),
        (
            true,
            "Nhập mã thành công, phần thưởng đã được gửi vào hộp thư".into()
        )
    );
    let mail = client::mail_new(find(&got, s2c::MAIL_NEW)).unwrap();
    assert_eq!(mail.title, "Quà Tân Thủ");
    // Mã đã dùng; mã khác của cùng lô thì nhân vật này đã dùng lô rồi.
    tokio::time::sleep(gc::GAP).await;
    assert_eq!(
        said(&redeem(&mut b, &codes[0]).await),
        (false, "Mã đã được sử dụng".into())
    );
    tokio::time::sleep(gc::GAP).await;
    assert_eq!(
        said(&redeem(&mut a, &codes[1]).await),
        (false, "Nhân vật này đã dùng mã rồi".into())
    );
    tokio::time::sleep(gc::GAP).await;
    assert_eq!(
        said(&redeem(&mut b, &codes[1]).await),
        (
            true,
            "Nhập mã thành công, phần thưởng đã được gửi vào hộp thư".into()
        )
    );
    // Đổi giờ của lô: hết hạn thì mã còn lại bị từ chối, bỏ giờ thì lại như lúc tạo.
    let past = Some("2026-12-01 08:30".to_string());
    let t = store
        .gift_batch_set_time(batch.id, None, past.clone())
        .await
        .unwrap()
        .unwrap();
    assert_eq!((t.template.from.clone(), t.template.until), (None, past));
    assert_eq!((t.template.title.as_str(), t.total), ("Quà Tân Thủ", 3));
    let mut d = new_player(addr, &format!("luot_d_{tag}"), &format!("LuotD{tag}")).await;
    assert_eq!(
        said(&redeem(&mut d, &codes[2]).await),
        (false, "Mã đã hết hạn".into())
    );
    let t = store
        .gift_batch_set_time(batch.id, Some("2099-12-01 20:00".into()), None)
        .await
        .unwrap()
        .unwrap();
    assert_eq!(t.template.until, None);
    tokio::time::sleep(gc::GAP).await;
    assert_eq!(
        said(&redeem(&mut d, &codes[2]).await),
        (false, "Mã chưa đến giờ dùng".into())
    );
    let t = store
        .gift_batch_set_time(batch.id, None, None)
        .await
        .unwrap()
        .unwrap();
    assert_eq!(t.template, batch.template);
    assert!(store
        .gift_batch_set_time(i64::MAX, None, None)
        .await
        .unwrap()
        .is_none());
    // Ngừng lô: mã còn lại không dùng được nữa.
    store.gift_batch_set_disabled(batch.id, true).await.unwrap();
    let mut c = new_player(addr, &format!("luot_c_{tag}"), &format!("LuotC{tag}")).await;
    assert_eq!(
        said(&redeem(&mut c, &codes[2]).await),
        (false, "Mã đã ngừng sử dụng".into())
    );

    let b = store.gift_batch(batch.id).await.unwrap().unwrap();
    assert_eq!((b.total, b.used), (3, 2));
    let (used, total) = store
        .gift_batch_codes(batch.id, Some(true), 10, 0)
        .await
        .unwrap();
    assert_eq!(total, 2);
    assert_eq!(used[0].code, codes[0]);
    assert_eq!(
        used[0].used_name.as_deref(),
        Some(format!("LuotA{tag}").as_str())
    );
    let found = store.gift_batch_of_code(&codes[2]).await.unwrap().unwrap();
    assert_eq!((found.0.id, found.1.used_at), (batch.id, None));
}

#[tokio::test]
async fn gift_codes_over_tcp() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), Catalog::sample(), fixed_day, |s| s).await;
    flow(addr, "mem").await;
    limited(addr, store.as_ref(), "mem").await;
}

#[tokio::test]
async fn gift_code_needs_the_game_and_a_good_layout() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store, Catalog::sample(), fixed_day, |s| s).await;
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(&mut r, &mut w, c2s::GIFT_CODE, &gcc::gift_code("TANTHU")).await;
    assert_eq!(f.opcode, s2c::ERROR);

    let mut a = new_player(addr, "qua_bo_cuc", "QuaBoCuc").await;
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
    limited(addr, store.as_ref(), &tag).await;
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
        holders.iter().any(|h| h.name == format!("Qua{tag}")),
        "{holders:?}"
    );
    // Thống kê (docs/rules/admin.md#thống-kê-mã-quà-tặng): khoá có giờ, lô gộp về một khoá, đếm theo ngày.
    let now = ms as u64;
    let st = store.gift_stats(now - 86_400_000).await.unwrap();
    let k = st
        .keys
        .iter()
        .find(|k| k.key == gc::mail_key("TANTHU"))
        .unwrap();
    assert!(
        k.used >= 1 && k.last_at.is_some_and(|t| t + 600_000 >= now),
        "{k:?}"
    );
    assert!(
        st.keys
            .iter()
            .filter(|k| k.key.starts_with("gift-batch:"))
            .all(|k| k.key.matches(':').count() == 1),
        "{st:?}"
    );
    let today = game_storage::vn_day(now);
    assert!(
        st.daily
            .iter()
            .any(|&(d, batch, n)| !batch && n >= 1 && d >= today - 1),
        "{st:?}"
    );
    assert!(
        st.daily.iter().any(|&(_, batch, n)| batch && n >= 1),
        "{st:?}"
    );
    for user in ["qua", "luot_a", "luot_b", "luot_c", "luot_d"] {
        sqlx::query("DELETE FROM accounts WHERE username = $1")
            .bind(format!("{user}_{tag}"))
            .execute(store.pool())
            .await
            .unwrap();
    }
    sqlx::query("DELETE FROM gift_batches WHERE name = $1")
        .bind(format!("Lô {tag}"))
        .execute(store.pool())
        .await
        .unwrap();
}

/// Tài khoản clone (docs/rules/admin.md#tài-khoản-clone): mã dùng chung và lô mã bật `no_clone` từ chối nhân vật của tài
/// khoản đánh dấu clone; dấu đổi lúc đang online thì lần nhập sau theo ngay. Mã không bật `no_clone` vẫn dùng được.
#[tokio::test]
async fn codes_closed_to_clone_accounts() {
    let store = Arc::new(MemoryStore::default());
    let mut cat = Catalog::sample();
    let mut g = gc::find(&cat, "TANTHU").unwrap().clone();
    g.code = "CHANCLONE".into();
    g.no_clone = true;
    cat.gift_codes.push(g.clone());
    let addr = start(store.clone(), cat, fixed_day, |s| s).await;
    let batch = store
        .gift_batch_insert(GiftBatch {
            id: 0,
            name: "Lô chặn clone".into(),
            template: gc::GiftCode {
                code: "LCLONE-".into(),
                ..g
            },
            per_character: true,
            disabled: false,
            created_by: "test".into(),
            created_at: 1,
            total: 0,
            used: 0,
        })
        .await
        .unwrap();
    store
        .gift_batch_add_codes(batch.id, vec!["LCLONE-1".into(), "LCLONE-2".into()])
        .await
        .unwrap();

    let mut a = new_player(addr, "nick_clone", "NickClone").await;
    assert!(store.set_clone("nick_clone", true).await.unwrap());
    assert!(!store.set_clone("khong_co_ai", true).await.unwrap());
    let refused = (
        false,
        "Tài khoản này không dùng được mã quà tặng này".into(),
    );
    assert_eq!(said(&redeem(&mut a, "chanclone").await), refused);
    tokio::time::sleep(gc::GAP).await;
    assert_eq!(said(&redeem(&mut a, "LCLONE-1").await), refused);
    // Mã không chặn clone vẫn nhận được.
    tokio::time::sleep(gc::GAP).await;
    assert!(said(&redeem(&mut a, "TANTHU").await).0);

    // Bỏ dấu lúc đang online: lần nhập sau nhận được, mã của lô vẫn còn.
    assert!(store.set_clone("nick_clone", false).await.unwrap());
    tokio::time::sleep(gc::GAP).await;
    assert!(said(&redeem(&mut a, "CHANCLONE").await).0);
    tokio::time::sleep(gc::GAP).await;
    assert!(said(&redeem(&mut a, "LCLONE-1").await).0);
}
