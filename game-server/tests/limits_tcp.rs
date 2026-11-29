//! Giới hạn trước khi mở server ra ngoài, qua TCP: số kết nối cùng lúc mỗi IP, số lần đăng ký mỗi IP, gói gửi quá
//! nhanh thì bị báo rồi đóng.

mod common;

use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_server::limits::Limits;
use game_server::protocol::{c2s, s2c, Reader};
use game_server::server::client::{self, read_frame, write_frame};
use game_server::store::MemoryStore;
use game_server::world::Catalog;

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

/// Kết nối rồi Hello: Welcome là đã được nhận.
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
    // Kết nối thứ ba: Error rồi đóng, không cần gửi gì.
    let (mut r, _w) = connect(addr).await;
    let f = read_frame(&mut r).await.unwrap();
    assert_eq!(
        (f.opcode, error_text(&f.payload).as_str()),
        (s2c::ERROR, "Quá nhiều kết nối từ địa chỉ này")
    );
    assert!(read_frame(&mut r).await.is_err(), "server đã đóng");
    // Đóng một kết nối thì có chỗ lại (server trả chỗ khi thấy kết nối đóng).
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
    // Kết nối vẫn mở; đăng nhập tài khoản đã có vẫn được.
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

    // Đều đặn 1 gói mỗi 80 ms (12,5 gói/giây, dưới 20): không bị chặn.
    let (mut r, mut w) = hello(addr).await;
    for i in 0..10u32 {
        tokio::time::sleep(Duration::from_millis(80)).await;
        let f = call(&mut r, &mut w, c2s::PING, &i.to_be_bytes()).await;
        assert_eq!(f.opcode, s2c::PONG);
    }

    // Dồn 10 gói một lúc: 4 gói đầu (cả Hello) được trả, rồi Error và đóng.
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
    // Thường là đúng Welcome và 3 Pong; máy chậm thì có thể hồi thêm một token giữa các gói.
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
