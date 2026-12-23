//! `game-server [--addr 127.0.0.1:7777] [--data data/world.toml] [--maps data/maps]` (README.md, mục "Chạy" và "Biến môi trường").

mod config;

use std::sync::Arc;

use config::Settings;
use game_core::data::Catalog;
use game_core::layout::Layouts;
use game_server::{serve, Shared, Stop};
use game_storage::{MemoryStore, PgStore, Store};
use tracing::{error, info, warn};

/// Mã thoát khi server tự dừng vì một việc nền chết (panic, tự thoát) hay không nhận được kết nối: khác 0 để thấy trong
/// `docker ps`; Docker (`restart: unless-stopped`) chạy lại server.
const EXIT_TASK_ENDED: i32 = 3;
/// Mã thoát khi nhận tín hiệu dừng lần hai trong lúc đang dừng: thoát ngay, bỏ phần chưa lưu.
const EXIT_FORCED: i32 = 130;

fn main() {
    init_log();
    let settings = load_settings();
    for w in &settings.warnings {
        warn!("Cảnh báo biến môi trường: {w}");
    }
    let stop = tokio::runtime::Builder::new_multi_thread()
        .enable_all()
        .build()
        .unwrap_or_else(|e| exit(&format!("Không tạo được tokio runtime: {e}")))
        .block_on(run(settings));
    // Thoát thẳng, không chờ runtime dọn: mọi thứ cần lưu đã lưu trong `serve`, luồng đọc stdin và việc băm đang chạy
    // không được giữ tiến trình lại.
    match stop {
        Stop::Asked => {
            info!("Dừng.");
            std::process::exit(0)
        }
        Stop::TaskEnded { .. } => {
            error!("Server tự dừng: {stop}. Thoát mã {EXIT_TASK_ENDED} để được chạy lại.");
            std::process::exit(EXIT_TASK_ENDED)
        }
    }
}

/// Đọc `.env` (nếu có) vào biến môi trường còn thiếu rồi kiểm mọi biến. Chạy trước khi có luồng nào khác, nên đặt biến
/// môi trường ở đây an toàn (`tasks::history::days` đọc `GAME_LOG_DAYS` sau này).
fn load_settings() -> Settings {
    let file = std::fs::read_to_string(".env")
        .map(|t| config::parse_dotenv(&t))
        .unwrap_or_default();
    for (k, v) in &file {
        let ours = config::KNOWN.contains(&k.as_str()) || k.starts_with("GAME_");
        if ours && std::env::var_os(k).is_none() {
            std::env::set_var(k, v);
        }
    }
    let present = std::env::vars_os()
        .filter_map(|(k, _)| k.into_string().ok())
        .chain(file.keys().cloned());
    Settings::from_vars(|k| std::env::var(k).ok(), present, std::env::args().skip(1))
        .unwrap_or_else(|errors| {
            let list: Vec<String> = errors.iter().map(|e| format!("- {e}")).collect();
            exit(&format!(
                "Cấu hình sai, server không chạy (README.md, mục \"Biến môi trường\"):\n{}",
                list.join("\n")
            ))
        })
}

/// Chờ SIGINT (Ctrl+C) hay SIGTERM (`docker stop` khi image không đặt `STOPSIGNAL`); trả tên tín hiệu.
#[cfg(unix)]
async fn stop_signal(term: &mut tokio::signal::unix::Signal) -> &'static str {
    tokio::select! {
        _ = tokio::signal::ctrl_c() => "SIGINT",
        _ = term.recv() => "SIGTERM",
    }
}

/// Tín hiệu dừng đầu tiên: dừng có trật tự (`game_server::shutdown`). Tín hiệu thứ hai trong lúc đang dừng: thoát ngay.
fn watch_signals(shared: &Shared) {
    let shutdown = shared.shutdown.clone();
    tokio::spawn(async move {
        #[cfg(unix)]
        let mut term = tokio::signal::unix::signal(tokio::signal::unix::SignalKind::terminate())
            .unwrap_or_else(|e| exit(&format!("Không nghe được SIGTERM: {e}")));
        for round in 0..2 {
            #[cfg(unix)]
            let name = stop_signal(&mut term).await;
            #[cfg(not(unix))]
            let name = {
                let _ = tokio::signal::ctrl_c().await;
                "Ctrl+C"
            };
            if round == 0 {
                info!("Nhận {name}: dừng server (gửi lần nữa để thoát ngay).");
                shutdown.stop(Stop::Asked);
            } else {
                warn!("Nhận {name} lần hai: thoát ngay, phần chưa lưu bị bỏ.");
                std::process::exit(EXIT_FORCED);
            }
        }
    });
}

/// Cổng HTTP (quản trị, API công khai) dừng là hỏng như một việc nền: dừng cả server để được chạy lại.
fn port_ended(shared: &Shared, port: &str, why: String) {
    error!("{port} dừng: {why}");
    shared.shutdown.stop(Stop::TaskEnded {
        task: port.to_string(),
        why,
    });
}

async fn run(settings: Settings) -> Stop {
    let Settings {
        addr,
        data_path,
        maps_dir,
        database_url,
        db_connections,
        limits,
        admin: admin_cfg,
        public: public_cfg,
        ..
    } = settings;
    let catalog = Catalog::load(&data_path)
        .unwrap_or_else(|e| exit(&format!("Dữ liệu thế giới sai, server không chạy.\n{e}")));
    let listener = tokio::net::TcpListener::bind(addr)
        .await
        .unwrap_or_else(|e| exit(&format!("Không mở được {addr}: {e}")));
    let (store, kind): (Arc<dyn Store>, &'static str) = match database_url {
        Some(url) => {
            let pg = PgStore::connect_with(&url, db_connections)
                .await
                .unwrap_or_else(|e| exit(&e));
            (Arc::new(pg), "PostgreSQL")
        }
        None => (Arc::new(MemoryStore::default()), "bộ nhớ, mất khi tắt"),
    };
    info!(
        "game-server nghe TCP ở {addr} (lưu: {kind}; {} bản đồ, {} NPC, {} nhiệm vụ từ {data_path}). Ctrl+C để dừng (lưu xong mới thoát).",
        catalog.maps.len(),
        catalog.npcs.len(),
        catalog.quests.len()
    );
    let layouts = Layouts::load(&maps_dir)
        .unwrap_or_else(|e| exit(&format!("Lưới bản đồ sai, server không chạy.\n{e}")));
    info!(
        "Lưới bản đồ từ {maps_dir}: {} bản đồ có lưới {:?}",
        layouts.len(),
        layouts.maps()
    );
    info!("Giới hạn: {}", limits.describe());
    let shared = Shared::new(store)
        .with_catalog(catalog)
        .with_layouts(layouts)
        .with_limits(limits);
    // Bản sửa cấu hình của quản trị viên (đồ rơi, cửa hàng…, sự kiện) lưu trong database; bản lỗi thì bỏ qua và báo.
    match shared.apply_saved().await {
        Ok(warnings) => {
            for w in warnings {
                warn!("Cảnh báo cấu hình: {w}");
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
        let mut admin = game_admin::Admin::new(shared.clone(), store_kind)
            .with_data_path(&data_path)
            .with_swagger(cfg.swagger);
        match &cfg.jwt_secret {
            Some(k) => admin = admin.with_jwt_secret(k.0.as_bytes()),
            None => warn!(
                "Quản trị: chưa đặt GAME_ADMIN_JWT_SECRET, dùng khoá ngẫu nhiên (khởi động lại thì trang quản trị tự làm mới token)."
            ),
        }
        // Bảng tài khoản quản trị trống thì tạo tài khoản đầu tiên từ GAME_ADMIN_USER / GAME_ADMIN_PASSWORD.
        let first = cfg.first.as_ref().map(|(u, p)| (u.as_str(), p.0.as_str()));
        match admin.bootstrap(first).await {
            Ok(lines) => lines.iter().for_each(|l| info!("Quản trị: {l}")),
            Err(e) => exit(&format!("Cổng quản trị không mở được: {e}")),
        }
        let ui = match &cfg.ui {
            Some(d) => format!("trang quản trị từ {}", d.display()),
            None => "chỉ API (chưa đặt GAME_ADMIN_UI)".into(),
        };
        info!("Quản trị: http://{} ({ui}).", cfg.addr);
        let s = shared.clone();
        tokio::spawn(async move {
            let why = match game_admin::serve(listener, admin, cfg.ui).await {
                Ok(()) => "tự kết thúc".to_string(),
                Err(e) => e.to_string(),
            };
            port_ended(&s, "Cổng quản trị", why);
        });
    }
    // API công khai (đăng ký từ trang web): cổng, router riêng, không chung gì với cổng quản trị ngoài `Shared`.
    if let Some(cfg) = public_cfg {
        let listener = tokio::net::TcpListener::bind(cfg.addr)
            .await
            .unwrap_or_else(|e| {
                exit(&format!(
                    "Không mở được cổng API công khai {}: {e}",
                    cfg.addr
                ))
            });
        info!(
            "API công khai: http://{}/api/v1 ({}).",
            cfg.addr,
            cfg.describe()
        );
        let public = game_public::Public::new(shared.clone()).with_config(&cfg);
        let s = shared.clone();
        tokio::spawn(async move {
            let why = match game_public::serve(listener, public).await {
                Ok(()) => "tự kết thúc".to_string(),
                Err(e) => e.to_string(),
            };
            port_ended(&s, "Cổng API công khai", why);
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
                info!("Thôi đọc tin của server từ stdin (chạy nền).");
                break;
            };
            let n = presence.announce(&line);
            if !line.trim().is_empty() {
                info!("Tin của server tới {n} người.");
            }
        }
    });
    watch_signals(&shared);
    serve(listener, shared)
        .await
        .unwrap_or_else(|e| exit(&format!("Server không chạy được: {e}")))
}

/// Log ra stderr qua `tracing` (docs/rules/code.md#log). Mức theo `RUST_LOG` (ví dụ `RUST_LOG=debug`,
/// `RUST_LOG=game_server=debug,info`), mặc định `info`.
fn init_log() {
    let filter = tracing_subscriber::EnvFilter::try_from_default_env()
        .unwrap_or_else(|_| tracing_subscriber::EnvFilter::new("info"));
    tracing_subscriber::fmt()
        .with_env_filter(filter)
        .with_writer(std::io::stderr)
        // Màu chỉ khi stderr là terminal: `docker logs`, file log không lẫn mã ANSI.
        .with_ansi(std::io::IsTerminal::is_terminal(&std::io::stderr()))
        .init();
}

/// Lỗi khởi động: in nguyên câu (có thể nhiều dòng) rồi thoát mã 2.
fn exit(message: &str) -> ! {
    // `RUST_LOG` hẹp (ví dụ `game_admin=debug`) tắt mức error của crate này: vẫn phải thấy vì sao không chạy.
    if tracing::enabled!(tracing::Level::ERROR) {
        error!("{message}");
    } else {
        eprintln!("{message}");
    }
    std::process::exit(2)
}
