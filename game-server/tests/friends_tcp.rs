//! Bạn bè và chat riêng qua TCP, trên bộ nhớ và PostgreSQL (`docs/rules/friends.md`): kết bạn một chiều,
//! danh sách có cờ online, chat riêng tới cả người gửi và người nhận, xoá bạn, các câu báo.

mod common;

use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::data::Catalog;
use game_core::friends::Added;
use game_protocol::{c2s, s2c};
use game_server::client::{self, friends as fc};
use game_storage::{MemoryStore, PgStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

type Conn = (OwnedReadHalf, OwnedWriteHalf);

async fn ask(c: &mut Conn, opcode: u16, body: &[u8]) -> Vec<game_protocol::Frame> {
    exchange(&mut c.0, &mut c.1, opcode, body).await
}

fn notice_of(got: &[game_protocol::Frame]) -> String {
    client::notice(find(got, s2c::NOTICE)).unwrap()
}

async fn flow(store: Arc<dyn Store>, addr: std::net::SocketAddr, tag: &str) {
    let (an, bn) = (format!("Bạn A {tag}"), format!("Bạn B {tag}"));
    let mut a = new_player(addr, &format!("ban_a_{tag}"), &an).await;
    let mut b = new_player(addr, &format!("ban_b_{tag}"), &bn).await;
    let ia = store
        .character(&format!("ban_a_{tag}"))
        .await
        .unwrap()
        .unwrap()
        .id;
    let ib = store
        .character(&format!("ban_b_{tag}"))
        .await
        .unwrap()
        .unwrap()
        .id;

    let got = ask(&mut a, c2s::FRIEND_LIST, &[]).await;
    assert_eq!(fc::friends(find(&got, s2c::FRIENDS)), Some(vec![]));

    // Kết bạn: câu của game gốc, rồi danh sách mới; người kia không nhận gì (một chiều).
    let got = ask(&mut a, c2s::FRIEND_ADD, &fc::friend_id(ib)).await;
    assert_eq!(
        notice_of(&got),
        format!("Đã thêm {bn} vào danh sách bạn bè.")
    );
    assert_eq!(
        fc::friends(find(&got, s2c::FRIENDS)),
        Some(vec![(ib, bn.clone(), 1, true)])
    );
    let got = ask(&mut b, c2s::FRIEND_LIST, &[]).await;
    assert_eq!(fc::friends(find(&got, s2c::FRIENDS)), Some(vec![]));
    assert!(all(&got, s2c::NOTICE).is_empty());

    // Thêm lại, thêm chính mình, mã không có: chỉ báo, không gửi danh sách.
    let got = ask(&mut a, c2s::FRIEND_ADD, &fc::friend_id(ib)).await;
    assert_eq!(
        notice_of(&got),
        format!("{bn} đã có trong danh sách bạn bè")
    );
    assert!(all(&got, s2c::FRIENDS).is_empty());
    let got = ask(&mut a, c2s::FRIEND_ADD, &fc::friend_id(ia)).await;
    assert_eq!(notice_of(&got), "Không thể kết bạn với chính mình");
    let got = ask(&mut a, c2s::FRIEND_ADD, &fc::friend_id(i64::MAX - 7)).await;
    assert_eq!(notice_of(&got), "Không tìm thấy nhân vật này");

    // Chat riêng: cả hai cùng nhận, chữ đã làm sạch; người lạ (chưa là bạn) cũng chat được.
    let got = ask(&mut a, c2s::WHISPER, &fc::whisper(ib, "  chào   bạn ")).await;
    let mine = (ia, an.clone(), ib, bn.clone(), "chào bạn".to_string());
    assert_eq!(
        fc::whisper_message(find(&got, s2c::WHISPER)),
        Some(mine.clone())
    );
    let got = ask(&mut b, c2s::FRIEND_LIST, &[]).await;
    assert_eq!(fc::whisper_message(find(&got, s2c::WHISPER)), Some(mine));
    let got = ask(&mut b, c2s::WHISPER, &fc::whisper(ia, "ừ")).await;
    assert_eq!(
        fc::whisper_message(find(&got, s2c::WHISPER)),
        Some((ib, bn.clone(), ia, an.clone(), "ừ".into()))
    );
    let got = ask(&mut a, c2s::WHISPER, &fc::whisper(ia, "tôi")).await;
    assert_eq!(notice_of(&got), "Không thể chat riêng với chính mình");
    let got = ask(&mut a, c2s::WHISPER, &fc::whisper(ib, "   ")).await;
    assert_eq!(notice_of(&got), "Chưa nhập nội dung chat.");
    assert!(all(&got, s2c::WHISPER).is_empty());

    // B thoát: danh sách báo offline, chat riêng báo không trực tuyến.
    drop(b);
    for _ in 0..50 {
        tokio::time::sleep(Duration::from_millis(20)).await;
        let got = ask(&mut a, c2s::FRIEND_LIST, &[]).await;
        if fc::friends(find(&got, s2c::FRIENDS)) == Some(vec![(ib, bn.clone(), 1, false)]) {
            break;
        }
    }
    let got = ask(&mut a, c2s::FRIEND_LIST, &[]).await;
    assert_eq!(
        fc::friends(find(&got, s2c::FRIENDS)),
        Some(vec![(ib, bn.clone(), 1, false)])
    );
    let got = ask(&mut a, c2s::WHISPER, &fc::whisper(ib, "còn đó không")).await;
    assert_eq!(notice_of(&got), "Người này không trực tuyến");

    // Xoá bạn, xoá lần nữa.
    let got = ask(&mut a, c2s::FRIEND_REMOVE, &fc::friend_id(ib)).await;
    assert_eq!(
        notice_of(&got),
        format!("Đã xóa {bn} khỏi danh sách bạn bè")
    );
    assert_eq!(fc::friends(find(&got, s2c::FRIENDS)), Some(vec![]));
    let got = ask(&mut a, c2s::FRIEND_REMOVE, &fc::friend_id(ib)).await;
    assert_eq!(notice_of(&got), "Người này không có trong danh sách bạn bè");

    // Đủ số bạn tối đa (gọi thẳng database với giới hạn nhỏ).
    assert_eq!(
        store.add_friend(ia, ib, 1).await.unwrap(),
        Added::Added(bn.clone())
    );
    assert_eq!(store.add_friend(ib, ia, 0).await.unwrap(), Added::Full);
    assert_eq!(
        store.add_friend(ia, ib, 1).await.unwrap(),
        Added::Already(bn.clone())
    );

    // Gói sai bố cục: đóng kết nối.
    let f = call(&mut a.0, &mut a.1, c2s::FRIEND_ADD, &[1, 2]).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

#[tokio::test]
async fn friends_over_tcp() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), Catalog::sample(), fixed_day, |s| s).await;
    flow(store, addr, "mem").await;
}

#[tokio::test]
async fn friend_packets_work_in_battle_and_need_the_game() {
    let store = Arc::new(MemoryStore::default());
    let mut cat = Catalog::sample();
    let sp = cat.spawns[0].clone();
    cat.start = game_core::data::Start {
        map: sp.map,
        x: sp.x,
        y: sp.y,
    };
    let addr = start(store.clone(), cat, fixed_day, |s| s).await;
    let mut a = new_player(addr, "ban_tran", "Bạn Trận").await;
    let got = ask(&mut a, c2s::CHALLENGE, &client::challenge(sp.id)).await;
    assert!(!all(&got, s2c::BATTLE_START).is_empty());
    let got = ask(&mut a, c2s::FRIEND_LIST, &[]).await;
    assert_eq!(fc::friends(find(&got, s2c::FRIENDS)), Some(vec![]));

    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(&mut r, &mut w, c2s::FRIEND_LIST, &[]).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

#[tokio::test]
async fn friends_on_postgres() {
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
    let addr = start(pg.clone(), Catalog::sample(), fixed_day, |s| s).await;
    flow(pg, addr, &tag).await;
    let users = vec![format!("ban_a_{tag}"), format!("ban_b_{tag}")];
    sqlx::query("DELETE FROM accounts WHERE username = ANY($1)")
        .bind(&users)
        .execute(store.pool())
        .await
        .unwrap();
}
