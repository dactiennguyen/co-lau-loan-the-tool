//! `cargo run` hoặc `cargo run -- --addr 127.0.0.1:7777`. Địa chỉ cũng đọc từ biến môi trường `GAME_SERVER_ADDR`.
//!
//! Chưa có TLS nên mật khẩu đi dạng chữ thường: server chỉ chịu nghe trên địa chỉ loopback (127.0.0.1, ::1).

use std::net::SocketAddr;
use std::sync::Arc;

use game_server::accounts::MemoryStore;
use game_server::server::{serve, Shared};

const DEFAULT_ADDR: &str = "127.0.0.1:7777";

#[tokio::main]
async fn main() {
    let mut addr = std::env::var("GAME_SERVER_ADDR").unwrap_or_else(|_| DEFAULT_ADDR.into());
    let mut args = std::env::args().skip(1);
    while let Some(a) = args.next() {
        match a.as_str() {
            "--addr" => {
                addr = args
                    .next()
                    .unwrap_or_else(|| exit("--addr cần một địa chỉ, ví dụ 127.0.0.1:7777"))
            }
            _ => exit(&format!(
                "Tham số không hiểu: {a}. Dùng: game-server [--addr 127.0.0.1:7777]"
            )),
        }
    }
    let addr: SocketAddr = addr
        .parse()
        .unwrap_or_else(|_| exit(&format!("Địa chỉ sai: {addr}")));
    if !addr.ip().is_loopback() {
        exit("Chưa có TLS: chỉ nghe được trên 127.0.0.1 hoặc ::1, để mật khẩu không đi qua mạng dạng chữ thường");
    }
    let listener = tokio::net::TcpListener::bind(addr)
        .await
        .unwrap_or_else(|e| exit(&format!("Không mở được {addr}: {e}")));
    eprintln!(
        "game-server nghe TCP ở {addr} (tài khoản lưu trong bộ nhớ, mất khi tắt). Ctrl+C để dừng."
    );
    let shared = Shared::new(Arc::new(MemoryStore::default()));
    tokio::select! {
        r = serve(listener, shared) => if let Err(e) = r { exit(&format!("Lỗi nhận kết nối: {e}")) },
        _ = tokio::signal::ctrl_c() => eprintln!("Dừng."),
    }
}

fn exit(message: &str) -> ! {
    eprintln!("{message}");
    std::process::exit(2)
}
