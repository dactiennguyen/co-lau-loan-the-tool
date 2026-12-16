//! x2 EXP hết giờ giữa phiên qua TCP (`docs/rules/items.md#hết-giờ-giữa-phiên`): server gửi lại Effects rỗng đúng lúc
//! hết hạn, một lần, cả khi hạn mới chỉ biết qua `act`; không có x2 thì không gửi gì thêm. Khoá EXP (Ẩn Binh Phù) cũng vậy.

mod common;

use std::sync::Arc;
use std::time::{Duration, Instant};

use common::*;
use game_core::common::time::now_ms;
use game_core::data::Catalog;
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, read_frame, write_frame};
use game_storage::{MemoryStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

async fn set_until(store: &dyn Store, user: &str, until: u64) {
    let id = store.character(user).await.unwrap().unwrap().id;
    store
        .update_player(id, Box::new(move |p| p.character.exp_x2_until = until))
        .await
        .unwrap();
}

/// Các gói server gửi tới Pong của một Ping.
async fn rest(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf) -> Vec<Frame> {
    write_frame(w, c2s::PING, &7u32.to_be_bytes())
        .await
        .unwrap();
    let mut got = Vec::new();
    loop {
        let f = read_frame(r).await.unwrap();
        if f.opcode == s2c::PONG {
            return got;
        }
        got.push(f);
    }
}

async fn next_effects(r: &mut OwnedReadHalf) -> (Vec<(u8, u16, u64)>, Instant) {
    let read = async {
        loop {
            let f = read_frame(r).await.unwrap();
            if f.opcode == s2c::EFFECTS {
                return (client::effects(&f.payload).unwrap(), Instant::now());
            }
        }
    };
    tokio::time::timeout(Duration::from_secs(5), read)
        .await
        .expect("không nhận được gói Effects")
}

#[tokio::test]
async fn x2_expiry_sends_an_empty_effects_list() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), Catalog::sample(), fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "sao_het_gio", "SaoHetGio").await;
    assert!(
        rest(&mut r, &mut w).await.is_empty(),
        "không có x2: không gửi gì thêm"
    );

    // Vào game lại khi x2 còn 1,5 giây: gói vào game có x2, rồi tự có Effects rỗng lúc hết hạn.
    set_until(store.as_ref(), "sao_het_gio", now_ms() + 1_500).await;
    let f = call(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(client::enter_result(&f.payload), Some(true));
    let (fx, at) = next_effects(&mut r).await;
    assert_eq!((fx.len(), fx[0].0, fx[0].1), (1, 1, 200));
    assert!((1_000..=1_500).contains(&fx[0].2), "{fx:?}");
    let (fx, gone) = next_effects(&mut r).await;
    assert!(fx.is_empty(), "{fx:?}");
    let waited = gone - at;
    assert!(
        waited >= Duration::from_millis(900) && waited <= Duration::from_millis(2_500),
        "gửi lúc hết hạn: {waited:?}"
    );
    assert!(
        all(&rest(&mut r, &mut w).await, s2c::EFFECTS).is_empty(),
        "chỉ một lần"
    );
}

#[tokio::test]
async fn expiry_known_through_act_is_sent_too() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), Catalog::sample(), fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "sao_qua_act", "SaoQuaAct").await;
    // Hạn đổi trong database, phiên biết qua gói đi qua `act` kế tiếp (như dùng Tăng Kinh Nghiệm).
    set_until(store.as_ref(), "sao_qua_act", now_ms() + 800).await;
    exchange(&mut r, &mut w, c2s::SORT_BAG, &[]).await;
    let (fx, _) = next_effects(&mut r).await;
    assert!(fx.is_empty(), "{fx:?}");
}

/// Dùng Ẩn Binh Phù trong túi: thông báo, Effects có mục loại 2, món mất một; vào game lại vẫn còn khoá.
#[tokio::test]
async fn an_exp_lock_charm_is_used_and_stays_after_login() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), Catalog::builtin(), fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "khoa_exp", "KhoaExp").await;
    let id = store.character("khoa_exp").await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(|p| {
                p.bag.retain(|b| b.slot != 20);
                p.bag.push(game_core::model::BagItem {
                    slot: 20,
                    item_id: 731,
                    qty: 2,
                    ..Default::default()
                });
            }),
        )
        .await
        .unwrap();
    let got = exchange(&mut r, &mut w, c2s::USE_ITEM, &[20]).await;
    let fx = client::effects(find(&got, s2c::EFFECTS)).unwrap();
    assert_eq!((fx.len(), fx[0].0, fx[0].1), (1, 2, 0));
    let week = 7 * 24 * 3_600_000;
    assert!((week - 60_000..=week).contains(&fx[0].2), "{fx:?}");
    let c = store.character("khoa_exp").await.unwrap().unwrap();
    assert!(c.exp_lock_until > now_ms());

    let f = call(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(client::enter_result(&f.payload), Some(true));
    let (fx, _) = next_effects(&mut r).await;
    assert_eq!((fx.len(), fx[0].0), (1, 2));

    // Gỡ sớm: thông báo, Effects rỗng, món còn lại trong túi không đổi. Gỡ lần nữa thì server im lặng.
    rest(&mut r, &mut w).await;
    let got = exchange(&mut r, &mut w, c2s::END_EFFECT, &client::end_effect(2)).await;
    assert_eq!(client::effects(find(&got, s2c::EFFECTS)), Some(vec![]));
    assert_eq!(all(&got, s2c::NOTICE).len(), 1);
    let c = store.character("khoa_exp").await.unwrap().unwrap();
    assert_eq!(c.exp_lock_until, 0);
    let again = exchange(&mut r, &mut w, c2s::END_EFFECT, &client::end_effect(2)).await;
    assert!(all(&again, s2c::EFFECTS).is_empty() && all(&again, s2c::NOTICE).is_empty());
}
