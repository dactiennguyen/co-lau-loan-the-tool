//! Cấu hình lúc khởi động từ biến môi trường, file `.env` và tham số dòng lệnh (README.md, mục "Biến môi trường").
//!
//! Thứ tự ưu tiên: tham số dòng lệnh, rồi biến môi trường, rồi `.env` ở thư mục đang chạy. Mọi biến được kiểm một lượt:
//! có lỗi thì báo hết các lỗi cùng lúc và server không chạy. Biến `GAME_*` không biết tên (gõ sai) chỉ cảnh báo.

use std::collections::BTreeMap;
use std::net::SocketAddr;
use std::path::Path;

use game_server::limits::{self, Limits};

pub const DEFAULT_ADDR: &str = "127.0.0.1:7777";
pub const DEFAULT_DATA: &str = concat!(env!("CARGO_MANIFEST_DIR"), "/../../data/world.toml");
pub const LOG_DAYS_MAX: u64 = 3650;
/// `GAME_DB_CONNECTIONS` tối đa (PostgreSQL mặc định chỉ nhận 100 kết nối cho cả máy).
pub const DB_CONNECTIONS_MAX: u32 = 500;

const USAGE: &str =
    "game-server [--addr 127.0.0.1:7777] [--data data/world.toml] [--maps data/maps]";

/// Biến server đọc, ngoài các biến giới hạn (`limits::ENV`).
pub const KNOWN: [&str; 13] = [
    "GAME_SERVER_ADDR",
    "GAME_DATA",
    "GAME_MAPS",
    "DATABASE_URL",
    "GAME_DB_CONNECTIONS",
    "GAME_BIND_ANY",
    "GAME_LOG_DAYS",
    "GAME_ADMIN_ADDR",
    "GAME_ADMIN_USER",
    "GAME_ADMIN_PASSWORD",
    "GAME_ADMIN_UI",
    "GAME_ADMIN_SWAGGER",
    "GAME_ADMIN_JWT_SECRET",
];

/// Biến chỉ `docker-compose.yml` dùng (cổng mở ra máy); có trong `.env` cũng không cảnh báo.
const COMPOSE_ONLY: [&str; 4] = [
    "GAME_PORT",
    "GAME_ADMIN_PORT",
    "GAME_PUBLIC_PORT",
    "GAME_IMAGE",
];

#[derive(Debug)]
pub struct Settings {
    pub addr: SocketAddr,
    pub data_path: String,
    pub maps_dir: String,
    /// `None`: lưu trong bộ nhớ (không đặt hay để trống `DATABASE_URL`).
    pub database_url: Option<String>,
    /// Số kết nối tối đa tới PostgreSQL (`GAME_DB_CONNECTIONS`).
    pub db_connections: u32,
    pub limits: Limits,
    pub admin: Option<game_admin::Config>,
    /// API công khai cho người chơi (`GAME_PUBLIC_*`, docs/rules/public-api.md); `None` khi không đặt `GAME_PUBLIC_ADDR`.
    pub public: Option<game_public::Config>,
    pub warnings: Vec<String>,
}

/// Đọc `.env`: dòng `KHOÁ=giá trị`, bỏ dòng trống và dòng `#`, bỏ `export ` ở đầu, bỏ cặp ngoặc kép hay đơn bao giá trị.
pub fn parse_dotenv(text: &str) -> BTreeMap<String, String> {
    let mut out = BTreeMap::new();
    for line in text.lines() {
        let line = line.trim();
        if line.is_empty() || line.starts_with('#') {
            continue;
        }
        let line = line.strip_prefix("export ").unwrap_or(line);
        let Some((k, v)) = line.split_once('=') else {
            continue;
        };
        let v = v.trim();
        let v = ['"', '\'']
            .iter()
            .find_map(|q| v.strip_prefix(*q).and_then(|s| s.strip_suffix(*q)))
            .unwrap_or(v);
        out.insert(k.trim().to_string(), v.to_string());
    }
    out
}

fn known(key: &str) -> bool {
    KNOWN.contains(&key)
        || game_public::ENV.contains(&key)
        || limits::ENV.iter().any(|(k, _)| *k == key)
        || COMPOSE_ONLY.contains(&key)
        // Đã bỏ: báo lỗi riêng, không báo thêm "không dùng tới".
        || key == "GAME_ADMIN_TOKEN"
}

/// `1/0`, `true/false`, `on/off`, `yes/no` (không phân biệt hoa thường).
pub fn parse_bool(v: &str) -> Option<bool> {
    match v.trim().to_lowercase().as_str() {
        "1" | "true" | "on" | "yes" => Some(true),
        "0" | "false" | "off" | "no" => Some(false),
        _ => None,
    }
}

impl Settings {
    /// `get` đọc một biến (môi trường trước, `.env` sau); `present` là tên mọi biến đang có (để cảnh báo tên lạ).
    pub fn from_vars(
        get: impl Fn(&str) -> Option<String>,
        present: impl IntoIterator<Item = String>,
        args: impl IntoIterator<Item = String>,
    ) -> Result<Settings, Vec<String>> {
        let mut errors = Vec::new();
        let mut warnings = Vec::new();
        let set = |k: &str| {
            get(k)
                .map(|v| v.trim().to_string())
                .filter(|v| !v.is_empty())
        };

        let mut addr = set("GAME_SERVER_ADDR").unwrap_or_else(|| DEFAULT_ADDR.into());
        let mut data_path = set("GAME_DATA").unwrap_or_else(|| DEFAULT_DATA.into());
        let mut maps_dir =
            set("GAME_MAPS").unwrap_or_else(|| game_core::layout::DEFAULT_DIR.into());
        let mut args = args.into_iter();
        while let Some(a) = args.next() {
            let (slot, example) = match a.as_str() {
                "--addr" => (&mut addr, "một địa chỉ, ví dụ 127.0.0.1:7777"),
                "--data" => (&mut data_path, "đường dẫn file, ví dụ data/world.toml"),
                "--maps" => (&mut maps_dir, "một thư mục, ví dụ data/maps"),
                _ => return Err(vec![format!("Tham số không hiểu: {a}. Dùng: {USAGE}")]),
            };
            match args.next() {
                Some(v) => *slot = v,
                None => return Err(vec![format!("{a} cần {example}")]),
            }
        }

        let bind_any = match set("GAME_BIND_ANY") {
            None => false,
            Some(v) => parse_bool(&v).unwrap_or_else(|| {
                errors.push(format!("GAME_BIND_ANY phải là 0 hoặc 1, không phải {v:?}"));
                false
            }),
        };
        let addr = match addr.parse::<SocketAddr>() {
            Ok(a) if !a.ip().is_loopback() && !bind_any => {
                errors.push(format!(
                    "GAME_SERVER_ADDR {a}: chưa có TLS, chỉ nghe được trên 127.0.0.1 hoặc ::1, để mật khẩu không đi qua \
                     mạng dạng chữ thường (trong Docker: GAME_BIND_ANY=1)"
                ));
                None
            }
            Ok(a) => Some(a),
            Err(_) => {
                errors.push(format!(
                    "GAME_SERVER_ADDR / --addr sai: {addr:?} (ví dụ 127.0.0.1:7777)"
                ));
                None
            }
        };
        if !Path::new(&data_path).is_file() {
            errors.push(format!("GAME_DATA / --data: không có file {data_path}"));
        }
        if !Path::new(&maps_dir).join("maps.toml").is_file() {
            errors.push(format!("GAME_MAPS / --maps: {maps_dir} không có maps.toml"));
        }

        let database_url = set("DATABASE_URL");
        if let Some(url) = &database_url {
            if !(url.starts_with("postgres://") || url.starts_with("postgresql://"))
                || !url.contains('@')
            {
                // Không in giá trị: có mật khẩu.
                errors.push(
                    "DATABASE_URL phải dạng postgres://người_dùng:mật_khẩu@máy:cổng/tên_database (để trống thì lưu trong bộ nhớ)"
                        .into(),
                );
            }
        }

        let db_connections = match set("GAME_DB_CONNECTIONS") {
            None => game_storage::PgStore::DEFAULT_CONNECTIONS,
            Some(v) => match v.parse::<u32>() {
                Ok(n) if (1..=DB_CONNECTIONS_MAX).contains(&n) => n,
                _ => {
                    errors.push(format!(
                        "GAME_DB_CONNECTIONS phải là số nguyên 1–{DB_CONNECTIONS_MAX}, không phải {v:?}"
                    ));
                    game_storage::PgStore::DEFAULT_CONNECTIONS
                }
            },
        };

        if let Some(v) = set("GAME_LOG_DAYS") {
            if !v
                .parse::<u64>()
                .is_ok_and(|d| (1..=LOG_DAYS_MAX).contains(&d))
            {
                errors.push(format!(
                    "GAME_LOG_DAYS phải là số nguyên 1–{LOG_DAYS_MAX}, không phải {v:?}"
                ));
            }
        }
        if let Some(v) = set("GAME_ADMIN_SWAGGER") {
            if parse_bool(&v).is_none() {
                errors.push(format!(
                    "GAME_ADMIN_SWAGGER phải là 0 hoặc 1, không phải {v:?}"
                ));
            }
        }

        let limits = Limits::from_vars(&get).unwrap_or_else(|e| {
            errors.push(e);
            Limits::default()
        });
        let admin = game_admin::Config::from_vars(&get).unwrap_or_else(|e| {
            errors.push(e);
            None
        });
        let public = game_public::Config::from_vars(&get).unwrap_or_else(|e| {
            errors.push(e);
            None
        });
        if public.is_none() && set("GAME_PUBLIC_TRUST_PROXY").is_some() {
            warnings.push(
                "có GAME_PUBLIC_TRUST_PROXY nhưng không có GAME_PUBLIC_ADDR: API công khai không mở".into(),
            );
        }
        if set("GAME_ADMIN_TOKEN").is_some() {
            errors.push(
                "GAME_ADMIN_TOKEN đã bỏ: xoá khỏi .env, dùng GAME_ADMIN_USER và GAME_ADMIN_PASSWORD (tài khoản quản trị đầu tiên)"
                    .into(),
            );
        }
        if set("GAME_ADMIN_ADDR").is_none() {
            if let Err(e) = game_admin::first_account(&get) {
                errors.push(e);
            } else if set("GAME_ADMIN_USER").is_some() {
                warnings.push(
                    "có GAME_ADMIN_USER nhưng không có GAME_ADMIN_ADDR: cổng quản trị không mở"
                        .into(),
                );
            }
        }

        let mut unknown: Vec<String> = present
            .into_iter()
            .filter(|k| k.starts_with("GAME_") && !known(k))
            .collect();
        unknown.sort();
        unknown.dedup();
        for k in unknown {
            warnings.push(format!("biến {k} không dùng tới (gõ sai tên?)"));
        }

        match addr {
            Some(addr) if errors.is_empty() => Ok(Settings {
                addr,
                data_path,
                maps_dir,
                database_url,
                db_connections,
                limits,
                admin,
                public,
                warnings,
            }),
            _ => Err(errors),
        }
    }
}

#[cfg(test)]
mod tests;
