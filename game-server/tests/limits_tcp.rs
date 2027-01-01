//! Giới hạn kết nối, đăng ký, tần suất gói qua TCP (`docs/rules/limits.md`).

mod common;

use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::data::Catalog;
use game_protocol::{c2s, s2c, Reader};
use game_server::client::{self, read_frame, write_frame};
use game_server::limits::Limits;
use game_storage::MemoryStore;

async fn start_limited(limits: Limits) -> std::net::SocketAddr {
    start(
        Arc::new(MemoryStore::default()),
        Catalog::sample(),
        fixed_day,
        move |s| s.with_limits(limits),
    )
    .await
}

fn error_text(payload: &[u8]) -> String {
    Reader::new(payload).str().unwrap()
}

async fn hello(
    addr: std::net::SocketAddr,
) -> (
    tokio::net::tcp::OwnedReadHalf,
    tokio::net::tcp::OwnedWriteHalf,
) {
    let (mut r, mut w) = connect(addr).await;
    let f = call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    assert_eq!(f.opcode, s2c::WELCOME);
    (r, w)
}

#[tokio::test]
async fn too_many_connections_from_one_ip_are_refused() {
    let addr = start_limited(Limits {
        conns_per_ip: 2,
        limit_loopback: true,
        ..Limits::none()
    })
    .await;
    let a = hello(addr).await;
    let _b = hello(addr).await;
    let (mut r, _w) = connect(addr).await;
    let f = read_frame(&mut r).await.unwrap();
    assert_eq!(
        (f.opcode, error_text(&f.payload).as_str()),
        (s2c::ERROR, "Quá nhiều kết nối từ địa chỉ này")
    );
    assert!(read_frame(&mut r).await.is_err(), "server đã đóng");
    drop(a);
    let mut ok = false;
    for _ in 0..100 {
        tokio::time::sleep(Duration::from_millis(10)).await;
        let (mut r, mut w) = connect(addr).await;
        write_frame(&mut w, c2s::HELLO, &client::hello())
            .await
            .unwrap();
        if read_frame(&mut r).await.unwrap().opcode == s2c::WELCOME {
            ok = true;
            break;
        }
    }
    assert!(ok, "đóng kết nối mà không trả chỗ");
}

#[tokio::test]
async fn registrations_per_ip_are_limited_without_closing() {
    let addr = start_limited(Limits {
        registers_per_ip: 2,
        register_window: Duration::from_secs(3600),
        limit_loopback: true,
        ..Limits::none()
    })
    .await;
    for user in ["gioihan_01", "gioihan_02"] {
        let (mut r, mut w) = hello(addr).await;
        let f = call(
            &mut r,
            &mut w,
            c2s::REGISTER,
            &client::register(&form(user)),
        )
        .await;
        assert!(matches!(client::result(&f.payload), Some(Ok(_))), "{user}");
    }
    let (mut r, mut w) = hello(addr).await;
    let f = call(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form("gioihan_03")),
    )
    .await;
    assert_eq!(f.opcode, s2c::REGISTER_RESULT);
    assert_eq!(
        client::result(&f.payload),
        Some(Err(
            "Địa chỉ này đã đăng ký quá nhiều tài khoản, hãy thử lại sau".into()
        ))
    );
    let f = call(
        &mut r,
        &mut w,
        c2s::LOGIN,
        &client::login("gioihan_01", "secret1"),
    )
    .await;
    assert!(matches!(client::result(&f.payload), Some(Ok(_))));
}

#[tokio::test]
async fn packets_sent_too_fast_close_the_connection() {
    let limits = Limits {
        packets_per_sec: 20,
        packet_burst: 4,
        ..Limits::none()
    };
    let addr = start_limited(limits).await;

    let (mut r, mut w) = hello(addr).await;
    for i in 0..10u32 {
        tokio::time::sleep(Duration::from_millis(80)).await;
        let f = call(&mut r, &mut w, c2s::PING, &i.to_be_bytes()).await;
        assert_eq!(f.opcode, s2c::PONG);
    }

    let (mut r, mut w) = connect(addr).await;
    write_frame(&mut w, c2s::HELLO, &client::hello())
        .await
        .unwrap();
    for i in 0..9u32 {
        write_frame(&mut w, c2s::PING, &i.to_be_bytes())
            .await
            .unwrap();
    }
    let mut got = Vec::new();
    while let Ok(f) = read_frame(&mut r).await {
        got.push(f);
    }
    let ops = opcodes(&got);
    let pongs = ops.iter().filter(|&&o| o == s2c::PONG).count();
    assert!(
        ops.first() == Some(&s2c::WELCOME)
            && ops.last() == Some(&s2c::ERROR)
            && pongs + 2 == ops.len()
            && (3..=5).contains(&pongs),
        "{ops:?}"
    );
    assert_eq!(error_text(&got[ops.len() - 1].payload), "Gửi gói quá nhanh");
}

/// Mức mặc định của server thật; loopback vẫn bị giới hạn tần suất gói.
async fn start_default() -> std::net::SocketAddr {
    start_limited(Limits::default()).await
}

#[tokio::test]
async fn moves_bunched_by_a_stalled_network_keep_the_connection() {
    let addr = start_default().await;
    let (mut r, mut w) = new_player(addr, "mangdung_01", "MangDung").await;
    // Một phút đi bộ tới cùng lúc, rồi vài gói khác ngay sau đó.
    for i in 0..600u16 {
        write_frame(&mut w, c2s::MOVE, &client::move_to(300 + i % 2, 400))
            .await
            .unwrap();
    }
    for i in 0..5u32 {
        let got = exchange(&mut r, &mut w, c2s::PING, &i.to_be_bytes()).await;
        assert!(!opcodes(&got).contains(&s2c::ERROR), "{:?}", opcodes(&got));
    }
}

#[tokio::test]
async fn a_flood_of_moves_still_closes_the_connection() {
    let addr = start_default().await;
    let (mut r, mut w) = new_player(addr, "guipha_01", "GuiPha").await;
    let flood = tokio::spawn(async move {
        for i in 0..5000u16 {
            let sent = write_frame(&mut w, c2s::MOVE, &client::move_to(300 + i % 2, 400)).await;
            if sent.is_err() {
                break;
            }
        }
        w
    });
    let mut last = None;
    while let Ok(f) = read_frame(&mut r).await {
        last = Some(f);
    }
    let last = last.unwrap();
    assert_eq!(
        (last.opcode, error_text(&last.payload).as_str()),
        (s2c::ERROR, "Gửi gói quá nhanh")
    );
    drop(flood.await);
}

#[tokio::test]
async fn a_move_sent_before_login_or_entering_is_ignored() {
    let addr = start_default().await;
    drop(new_player(addr, "noilai_01", "NoiLai").await);
    let step = client::move_to(300, 400);

    let (mut r, mut w) = hello(addr).await;
    write_frame(&mut w, c2s::MOVE, &step).await.unwrap();
    let f = call(
        &mut r,
        &mut w,
        c2s::LOGIN,
        &client::login("noilai_01", "secret1"),
    )
    .await;
    assert_eq!(f.opcode, s2c::LOGIN_RESULT);
    assert!(matches!(client::result(&f.payload), Some(Ok(_))));
    write_frame(&mut w, c2s::MOVE, &step).await.unwrap();
    enter(&mut r, &mut w).await;
    let got = exchange(&mut r, &mut w, c2s::PING, &[0; 4]).await;
    assert!(!opcodes(&got).contains(&s2c::ERROR));

    // Gói khác tới sai lúc thì vẫn đóng như cũ.
    let (mut r, mut w) = hello(addr).await;
    let f = call(&mut r, &mut w, c2s::TALK_NPC, &client::talk(1)).await;
    assert_eq!(
        (f.opcode, error_text(&f.payload).as_str()),
        (s2c::ERROR, "Chưa đăng nhập")
    );
}
