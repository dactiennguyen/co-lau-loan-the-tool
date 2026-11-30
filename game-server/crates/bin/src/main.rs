//! `game-server [--addr 127.0.0.1:7777] [--data data/world.toml] [--maps data/maps]` (README.md, mục "Chạy").

use std::net::SocketAddr;
use std::sync::Arc;

use game_core::data::Catalog;
use game_core::layout::{self, Layouts};
use game_server::limits::Limits;
use game_server::{serve, Shared};
use game_storage::{MemoryStore, PgStore, Store};

const DEFAULT_ADDR: &str = "127.0.0.1:7777";
const DEFAULT_DATA: &str = concat!(env!("CARGO_MANIFEST_DIR"), "/../../data/world.toml");

#[tokio::main]
async fn main() {
    let mut addr = std::env::var("GAME_SERVER_ADDR").unwrap_or_else(|_| DEFAULT_ADDR.into());
    let mut data_path = std::env::var("GAME_DATA").unwrap_or_else(|_| DEFAULT_DATA.into());
    let mut maps_dir = std::env::var("GAME_MAPS").unwrap_or_else(|_| layout::DEFAULT_DIR.into());
    let mut args = std::env::args().skip(1);
    while let Some(a) = args.next() {
        match a.as_str() {
            "--addr" => {
                addr = args
                    .next()
                    .unwrap_or_else(|| exit("--addr cần một địa chỉ, ví dụ 127.0.0.1:7777"))
            }
            "--maps" => {
                maps_dir = args
                    .next()
                    .unwrap_or_else(|| exit("--maps cần một thư mục, ví dụ data/maps"))
            }
            "--data" => {
                data_path = args
                    .next()
                    .unwrap_or_else(|| exit("--data cần đường dẫn file, ví dụ data/world.toml"))
            }
            _ => exit(&format!(
                "Tham số không hiểu: {a}. Dùng: game-server [--addr 127.0.0.1:7777] [--data data/world.toml] [--maps data/maps]"
            )),
        }
    }
    let addr: SocketAddr = addr
        .parse()
        .unwrap_or_else(|_| exit(&format!("Địa chỉ sai: {addr}")));
    if !addr.ip().is_loopback() {
        exit("Chưa có TLS: chỉ nghe được trên 127.0.0.1 hoặc ::1, để mật khẩu không đi qua mạng dạng chữ thường");
    }
    let admin_cfg = game_admin::Config::from_env()
        .unwrap_or_else(|e| exit(&format!("Cấu hình quản trị sai, server không chạy: {e}")));
    let catalog = Catalog::load(&data_path)
        .unwrap_or_else(|e| exit(&format!("Dữ liệu thế giới sai, server không chạy.\n{e}")));
    let listener = tokio::net::TcpListener::bind(addr)
        .await
        .unwrap_or_else(|e| exit(&format!("Không mở được {addr}: {e}")));
    let (store, kind): (Arc<dyn Store>, &'static str) = match database_url() {
        Some(url) => {
            let pg = PgStore::connect(&url).await.unwrap_or_else(|e| exit(&e));
            (Arc::new(pg), "PostgreSQL")
        }
        None => (Arc::new(MemoryStore::default()), "bộ nhớ, mất khi tắt"),
    };
    eprintln!(
        "game-server nghe TCP ở {addr} (lưu: {kind}; {} bản đồ, {} NPC, {} nhiệm vụ từ {data_path}). Ctrl+C để dừng.",
        catalog.maps.len(),
        catalog.npcs.len(),
        catalog.quests.len()
    );
    let layouts = Layouts::load(&maps_dir)
        .unwrap_or_else(|e| exit(&format!("Lưới bản đồ sai, server không chạy.\n{e}")));
    eprintln!(
        "Lưới bản đồ từ {maps_dir}: {} bản đồ có lưới {:?}",
        layouts.len(),
        layouts.maps()
    );
    let limits = Limits::from_env()
        .unwrap_or_else(|e| exit(&format!("Giới hạn sai, server không chạy: {e}")));
    eprintln!("Giới hạn: {}", limits.describe());
    let shared = Shared::new(store)
        .with_catalog(catalog)
        .with_layouts(layouts)
        .with_limits(limits);
    // Bản sửa cấu hình của quản trị viên (đồ rơi, cửa hàng…, sự kiện) lưu trong database; bản lỗi thì bỏ qua và báo.
    match shared.apply_saved().await {
        Ok(warnings) => {
            for w in warnings {
                eprintln!("Cảnh báo cấu hình: {w}");
            }
        }
        Err(e) => exit(&format!("Không đọc được cấu hình đã lưu: {e:?}")),
    }
    if let Some(cfg) = admin_cfg {
        let listener = tokio::net::TcpListener::bind(cfg.addr)
            .await
            .unwrap_or_else(|e| exit(&format!("Không mở được cổng quản trị {}: {e}", cfg.addr)));
        let store_kind = if kind == "PostgreSQL" {
            "PostgreSQL"
        } else {
            "bộ nhớ"
        };
        let admin = game_admin::Admin::new(shared.clone(), &cfg.token, store_kind)
            .with_data_path(&data_path);
        let ui = match &cfg.ui {
            Some(d) => format!("trang quản trị từ {}", d.display()),
            None => "chỉ API (chưa đặt GAME_ADMIN_UI)".into(),
        };
        eprintln!("Quản trị: http://{} ({ui}).", cfg.addr);
        tokio::spawn(async move {
            if let Err(e) = game_admin::serve(listener, admin, cfg.ui).await {
                eprintln!("Cổng quản trị dừng: {e}");
            }
        });
    }
    // Đọc stdin chờ chặn nên chạy luồng riêng; bỏ qua SIGTTIN để chạy nền (`cargo run &`) không dừng server.
    #[cfg(unix)]
    // SAFETY: đặt bỏ qua một tín hiệu lúc khởi động, trước khi có luồng nào khác dùng tín hiệu.
    unsafe {
        libc::signal(libc::SIGTTIN, libc::SIG_IGN);
    }
    let presence = shared.presence.clone();
    std::thread::spawn(move || {
        for line in std::io::stdin().lines() {
            let Ok(line) = line else {
                eprintln!("Thôi đọc tin của server từ stdin (chạy nền).");
                break;
            };
            let n = presence.announce(&line);
            if !line.trim().is_empty() {
                eprintln!("Tin của server tới {n} người.");
            }
        }
    });
    tokio::select! {
        r = serve(listener, shared) => if let Err(e) = r { exit(&format!("Lỗi nhận kết nối: {e}")) },
        _ = tokio::signal::ctrl_c() => eprintln!("Dừng."),
    }
}

/// Từ biến môi trường, hoặc từ dòng `DATABASE_URL=...` trong `.env` ở thư mục đang chạy.
fn database_url() -> Option<String> {
    if let Ok(url) = std::env::var("DATABASE_URL") {
        return Some(url).filter(|u| !u.is_empty());
    }
    let env = std::fs::read_to_string(".env").ok()?;
    env.lines()
        .filter_map(|l| l.trim().strip_prefix("DATABASE_URL="))
        .map(|v| v.trim().trim_matches('"').to_string())
        .find(|v| !v.is_empty())
}

fn exit(message: &str) -> ! {
    eprintln!("{message}");
    std::process::exit(2)
}
