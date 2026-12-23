//! Vào game và hết trận không chờ lệnh sứ quân đang ghi database (docs/rules/clan.md#ghi-và-mất-kết-nối): lần ghi của một
//! lệnh bị chặn lại (`MemoryStore::clan_commit_gate`), trong lúc đó người khác vẫn vào game, đánh xong trận; trận thắng
//! của thành viên vào sổ sau khi lệnh ghi xong.

mod common;

use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::data::{Catalog, Start};
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, clan as cc, read_frame, write_frame};
use game_storage::{MemoryStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};
use tokio::sync::oneshot;

type Conn = (OwnedReadHalf, OwnedWriteHalf);

/// Hạn của mỗi bước chờ; không bước nào được chờ lần ghi đang bị chặn nên xong sớm hơn nhiều.
const SOON: Duration = Duration::from_secs(60);

/// Thế giới mẫu, nhân vật mới đứng cạnh quái `spawn` 1 (quái yếu, không đánh lại): thách đấu được ngay, thắng nhanh.
fn arena() -> Catalog {
    let mut cat = Catalog::sample();
    cat.start = Start {
        map: 2,
        x: 780,
        y: 400,
    };
    let m = cat.mobs.iter_mut().find(|m| m.id == 1).unwrap();
    m.hp = 20;
    m.attack = 0;
    cat
}

async fn clan(c: &mut Conn, body: &[u8]) -> Vec<Frame> {
    exchange(&mut c.0, &mut c.1, c2s::CLAN, body).await
}

fn notice_of(got: &[Frame]) -> String {
    client::notice(find(got, s2c::NOTICE)).unwrap()
}

/// Nhân vật cấp 40 có `kim` Kim, đã vào game lại (cấp mới có ở server).
async fn player(
    store: &dyn Store,
    addr: std::net::SocketAddr,
    user: &str,
    name: &str,
    kim: u64,
) -> (Conn, i64) {
    drop(new_player(addr, user, name).await);
    let id = store.character(user).await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(move |p| {
                p.character.level = 40;
                p.character.kim = kim;
            }),
        )
        .await
        .unwrap();
    (enter_again(addr, user).await, id)
}

/// Đăng nhập và vào game, thử lại tới khi phiên cũ của nhân vật đã rời game.
async fn enter_again(addr: std::net::SocketAddr, user: &str) -> Conn {
    for _ in 0..200 {
        let (mut r, mut w) = login(addr, user).await;
        let f = call(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
        if client::enter_result(&f.payload) == Some(true) {
            let mut c = (r, w);
            // Bỏ các gói vào game còn lại.
            clan(&mut c, &cc::cmd(cc::MINE)).await;
            return c;
        }
        tokio::task::yield_now().await;
    }
    panic!("không vào lại được game");
}

async fn until(r: &mut OwnedReadHalf, opcode: u16) -> Frame {
    tokio::time::timeout(SOON, async {
        loop {
            let f = read_frame(r).await.expect("kết nối còn mở");
            if f.opcode == opcode {
                return f;
            }
        }
    })
    .await
    .unwrap_or_else(|_| panic!("không nhận được gói {opcode}"))
}

/// Thắng một trận với quái `spawn` 1 của thế giới mẫu.
async fn win(c: &mut Conn) {
    let got = exchange(&mut c.0, &mut c.1, c2s::CHALLENGE, &client::challenge(1)).await;
    let refused: Vec<String> = all(&got, s2c::NOTICE)
        .into_iter()
        .filter_map(client::notice)
        .collect();
    assert!(refused.is_empty(), "không mở được trận: {refused:?}");
    let board = client::battle_start(find(&got, s2c::BATTLE_START))
        .unwrap()
        .board;
    let got = fight_to_the_end(&mut c.0, &mut c.1, board).await;
    let end = client::battle_end(find(&got, s2c::BATTLE_END)).unwrap();
    assert_eq!(end.0, 1, "thắng");
}

/// Số trận thắng tuần của sứ quân và của mình (mục tiêu tuần 1).
async fn wins(c: &mut Conn) -> (u64, u64) {
    let got = clan(c, &cc::cmd(cc::ACTIVITY)).await;
    let body = all(&got, s2c::CLAN)
        .into_iter()
        .find(|p| cc::kind_of(p) == Some(cc::ACTIVITY))
        .expect("có gói Activity");
    let goals = cc::activity(body).unwrap();
    let (_, clan_wins, _, mine) = goals[0];
    (clan_wins, mine)
}

#[tokio::test]
async fn entering_and_winning_do_not_wait_for_a_clan_write() {
    let store = Arc::new(MemoryStore::default());
    let s: &dyn Store = store.as_ref();
    let addr = start(store.clone(), arena(), fixed_day, |s| s).await;

    // Sứ quân có Chủ soái `a` và thành viên `b`; `b` đang ở trong game.
    let (mut a, _) = player(s, addr, "ban_ron_a", "BanRonA", 1_000).await;
    let got = clan(&mut a, &cc::create("Ban Ron", 1)).await;
    assert_eq!(notice_of(&got), "Đã lập sứ quân Ban Ron");
    let id = cc::mine(
        all(&got, s2c::CLAN)
            .into_iter()
            .rev()
            .find(|p| cc::kind_of(p) == Some(cc::MINE))
            .unwrap(),
    )
    .unwrap()
    .id;
    let (mut b, ib) = player(s, addr, "ban_ron_b", "BanRonB", 0).await;
    clan(&mut b, &cc::with_clan(cc::APPLY, id)).await;
    let got = clan(&mut a, &cc::with_character(cc::APPROVE, ib)).await;
    assert!(notice_of(&got).contains("BanRonB"), "{}", notice_of(&got));
    assert_eq!(wins(&mut b).await, (0, 0));

    // Lệnh đổi thông báo của `a`: lần ghi database bị chặn lại, server đang giữ khoá sổ.
    let (reached, at_gate) = oneshot::channel::<()>();
    let (open, opened) = oneshot::channel::<()>();
    *store.clan_commit_gate.lock().unwrap() = Some(Box::pin(async move {
        let _ = reached.send(());
        let _ = opened.await;
    }));
    write_frame(&mut a.1, c2s::CLAN, &cc::with_text(cc::NOTICE, "Dang ghi"))
        .await
        .unwrap();
    tokio::time::timeout(SOON, at_gate)
        .await
        .expect("lệnh phải tới lúc ghi")
        .unwrap();

    let busy = async {
        // Người lạ lập nick, vào game, đánh xong một trận.
        let mut c = new_player(addr, "ban_ron_c", "BanRonC").await;
        win(&mut c).await;
        // Thành viên đánh xong một trận, thoát rồi vào game lại (thẻ sứ quân của mình có trong các gói vào game).
        win(&mut b).await;
        drop(b);
        let (mut r, mut w) = (None, None);
        for _ in 0..200 {
            let (mut r1, mut w1) = login(addr, "ban_ron_b").await;
            let f = call(&mut r1, &mut w1, c2s::ENTER_GAME, &[]).await;
            if client::enter_result(&f.payload) == Some(true) {
                (r, w) = (Some(r1), Some(w1));
                break;
            }
            tokio::task::yield_now().await;
        }
        let (mut r, w) = (r.expect("vào lại được game"), w.unwrap());
        let tags = cc::tags(&until(&mut r, s2c::CLAN_TAGS).await.payload).unwrap();
        assert!(tags.iter().any(|t| t.0 == ib && t.1 == id), "{tags:?}");
        (c, (r, w))
    };
    let (_c, mut b) = tokio::time::timeout(SOON, busy)
        .await
        .expect("vào game và hết trận không được chờ lệnh sứ quân đang ghi");

    // Thả lần ghi: lệnh của `a` xong; lịch sử kênh của `b` (lúc vào game sổ đang bận) tới sau.
    open.send(()).unwrap();
    until(&mut a.0, s2c::NOTICE).await;
    until(&mut b.0, s2c::CLAN_CHAT).await;
    // Trận thắng của `b` trong lúc ghi đã vào sổ, trên bản có thông báo mới.
    assert_eq!(wins(&mut b).await, (1, 1));
    let got = clan(&mut b, &cc::cmd(cc::MINE)).await;
    let mine = cc::mine(
        all(&got, s2c::CLAN)
            .into_iter()
            .rev()
            .find(|p| cc::kind_of(p) == Some(cc::MINE))
            .unwrap(),
    )
    .unwrap();
    assert_eq!(mine.notice, "Dang ghi");
}
