//! Quyền cần cho từng đường dẫn API (docs/rules/admin.md#vai-trò-và-quyền). `auth::require` tra bảng `ROUTES` theo
//! method và mẫu đường dẫn đã khớp (`MatchedPath`), so với quyền thật của tài khoản đọc lại mỗi request (đổi quyền, khoá có
//! hiệu lực ngay). Đường dẫn không có trong bảng thì bị từ chối (403): test `every_route_declares_a_permission` bắt khi
//! thêm đường dẫn mà quên khai.
//!
//! Một số lệnh cần thêm Tặng đồ/tiền tuỳ thân request (thư có quà, sửa tiền, hoàn đồ thật, mở lại lô mã): handler gọi
//! `Caller::require(Perm::Gift)`.

use axum::http::Method;

use game_core::admin::perms::{config_grants, config_group, Perm, PermSet};
use game_core::admin::AdminError;

use super::error::{ApiError, ErrorCode};

/// Quyền cần cho một đường dẫn.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub(crate) enum Need {
    /// Mọi tài khoản đã đăng nhập (ai đang gọi, đổi mật khẩu của mình, danh sách vật phẩm, quái, kỹ năng).
    Login,
    /// Mọi quyền trong danh sách.
    All(&'static [Perm]),
    /// Theo mục cấu hình `{key}` trong đường dẫn: Xem (`false`) hay Sửa (`true`) của nhóm của mục đó
    /// (`perms::config_group`), mục có mã quà thêm Tặng đồ/tiền. Khoá lạ: Xem Cấu hình game (handler trả 404).
    ConfigKey { edit: bool },
}

use Need::*;
use Perm::*;

/// Method, mẫu đường dẫn (như trong OpenAPI, không có `API_PREFIX`), quyền. Đăng nhập, làm mới, đăng xuất không qua
/// `auth::require` nên không có ở đây.
pub(crate) const ROUTES: &[(Method, &str, Need)] = &[
    // Đăng nhập
    (Method::GET, "/auth/me", Login),
    (Method::POST, "/auth/password", Login),
    // Dữ liệu tham chiếu (ô chọn món, quái, kỹ năng ở nhiều màn)
    (Method::GET, "/items", Login),
    (Method::GET, "/items/all", Login),
    (Method::GET, "/items/groups", Login),
    (Method::GET, "/mobs", Login),
    (Method::GET, "/skills", Login),
    // Tài khoản quản trị (menu Hệ thống)
    // Gửi email (key Resend gửi thư thay tên miền của game): chỉ Super admin
    (Method::GET, "/email-settings", All(&[Accounts])),
    (Method::PUT, "/email-settings", All(&[Accounts])),
    (Method::POST, "/email-settings/test", All(&[Accounts])),
    // Luật xác minh Gmail chặn đăng nhập của mọi người: như Gửi email, chỉ Super admin.
    (Method::GET, "/email-verify", All(&[Accounts])),
    (Method::PUT, "/email-verify", All(&[Accounts])),
    (Method::GET, "/register-guard", All(&[Accounts])),
    (Method::PUT, "/register-guard", All(&[Accounts])),
    (Method::GET, "/admin-accounts", All(&[Accounts])),
    (Method::POST, "/admin-accounts", All(&[Accounts])),
    (Method::GET, "/admin-accounts/roles", All(&[Accounts])),
    (Method::PATCH, "/admin-accounts/{id}", All(&[Accounts])),
    (
        Method::POST,
        "/admin-accounts/{id}/password",
        All(&[Accounts]),
    ),
    (
        Method::PUT,
        "/admin-accounts/{id}/permissions",
        All(&[Accounts]),
    ),
    // Theo dõi
    (Method::GET, "/dashboard/overview", All(&[WatchView])),
    (Method::GET, "/maps", All(&[WatchView])),
    (Method::GET, "/players", All(&[WatchView])),
    (Method::GET, "/players/{id}", All(&[WatchView])),
    (Method::GET, "/players/{id}/friends", All(&[WatchView])),
    (Method::GET, "/players/{id}/mails", All(&[WatchView])),
    (Method::GET, "/alerts", All(&[WatchView])),
    (Method::GET, "/package-hits", All(&[WatchView])),
    (Method::GET, "/ranking", All(&[WatchView])),
    // Sứ quân: xem như người chơi; sửa cáo thị, đổi tên, giải tán là Lệnh (docs/rules/admin.md#sứ-quân)
    (Method::GET, "/clans", All(&[WatchView])),
    (Method::GET, "/clans/{id}", All(&[WatchView])),
    (Method::POST, "/clans/{id}/notice", All(&[CommandsEdit])),
    (Method::POST, "/clans/{id}/rename", All(&[CommandsEdit])),
    (Method::POST, "/clans/{id}/disband", All(&[CommandsEdit])),
    (Method::POST, "/clans/{id}/kick", All(&[CommandsEdit])),
    (Method::POST, "/clans/{id}/leader", All(&[CommandsEdit])),
    (Method::POST, "/clans/{id}/adjust", All(&[CommandsEdit])),
    (Method::POST, "/clans/{id}/clear-chat", All(&[CommandsEdit])),
    (
        Method::POST,
        "/clans/{id}/refund-raid",
        All(&[CommandsEdit]),
    ),
    (
        Method::POST,
        "/clans/{id}/cancel-disband",
        All(&[CommandsEdit]),
    ),
    (Method::POST, "/clans/{id}/tactic", All(&[CommandsEdit])),
    (Method::GET, "/reports", All(&[WatchView])),
    // Lệnh: xem
    (Method::GET, "/market/listings", All(&[CommandsView])),
    (
        Method::GET,
        "/scheduled-announcements",
        All(&[CommandsView]),
    ),
    (Method::GET, "/stats/market", All(&[CommandsView])),
    // Lệnh: người chơi, tài khoản game (PATCH sửa tiền thêm Tặng đồ/tiền trong handler)
    (Method::PATCH, "/players/{id}", All(&[CommandsEdit])),
    (Method::POST, "/players/{id}/kick", All(&[CommandsEdit])),
    (
        Method::POST,
        "/players/{id}/items",
        All(&[CommandsEdit, Gift]),
    ),
    (
        Method::POST,
        "/players/{id}/items/remove",
        All(&[CommandsEdit]),
    ),
    (
        Method::POST,
        "/players/{id}/items/lock",
        All(&[CommandsEdit]),
    ),
    (
        Method::DELETE,
        "/players/{id}/pin-lock",
        All(&[CommandsEdit]),
    ),
    (Method::DELETE, "/players/{id}/trial", All(&[CommandsEdit])),
    // Hoàn đồ thật (không phải `dryRun`) thêm Tặng đồ/tiền trong handler.
    (Method::POST, "/players/{id}/restore", All(&[CommandsEdit])),
    (
        Method::POST,
        "/accounts/{username}/lock",
        All(&[CommandsEdit]),
    ),
    (
        Method::POST,
        "/accounts/{username}/unlock",
        All(&[CommandsEdit]),
    ),
    (
        Method::PUT,
        "/accounts/{username}/clone",
        All(&[CommandsEdit]),
    ),
    (
        Method::POST,
        "/accounts/{username}/password",
        All(&[CommandsEdit]),
    ),
    (
        Method::POST,
        "/accounts/{username}/email",
        All(&[CommandsEdit]),
    ),
    // Có Gmail đầy đủ nên cần quyền Lệnh, kể cả khi chỉ xem.
    (
        Method::GET,
        "/accounts/{username}/email-verify",
        All(&[CommandsEdit]),
    ),
    (
        Method::POST,
        "/accounts/{username}/email-verify",
        All(&[CommandsEdit]),
    ),
    // Lệnh: thư (có quà thì thêm Tặng đồ/tiền trong handler), thông báo, Chợ trời, cảnh báo
    (Method::POST, "/mails", All(&[CommandsEdit])),
    (Method::POST, "/announcements", All(&[CommandsEdit])),
    (
        Method::POST,
        "/scheduled-announcements",
        All(&[CommandsEdit]),
    ),
    (
        Method::PUT,
        "/scheduled-announcements/{id}",
        All(&[CommandsEdit]),
    ),
    (
        Method::DELETE,
        "/scheduled-announcements/{id}",
        All(&[CommandsEdit]),
    ),
    (
        Method::POST,
        "/scheduled-announcements/{id}/enable",
        All(&[CommandsEdit]),
    ),
    (
        Method::POST,
        "/scheduled-announcements/{id}/disable",
        All(&[CommandsEdit]),
    ),
    (
        Method::POST,
        "/scheduled-announcements/{id}/send",
        All(&[CommandsEdit]),
    ),
    (
        Method::POST,
        "/market/listings/{id}/remove",
        All(&[CommandsEdit]),
    ),
    (Method::PATCH, "/alerts/{id}", All(&[CommandsEdit])),
    (Method::POST, "/alerts/seen", All(&[CommandsEdit])),
    (Method::POST, "/alerts/scan", All(&[CommandsEdit])),
    // Cấu hình game (chỉ xem; xuất TOML có mã quà nên thêm Tặng đồ/tiền)
    (Method::GET, "/config", All(&[ConfigView])),
    (Method::GET, "/config/export", All(&[ConfigView, Gift])),
    (Method::POST, "/world/validate", All(&[ConfigView])),
    (Method::POST, "/sim/battle", All(&[ConfigView])),
    // Trước khi PK: trang người chơi (Theo dõi) và trang Chỉ số nhân vật
    (Method::POST, "/sim/pvp", All(&[WatchView])),
    // Mục cấu hình theo nhóm của khoá
    (Method::GET, "/config/{key}", ConfigKey { edit: false }),
    (
        Method::GET,
        "/config/{key}/history",
        ConfigKey { edit: false },
    ),
    (Method::PUT, "/config/{key}", ConfigKey { edit: true }),
    (Method::DELETE, "/config/{key}", ConfigKey { edit: true }),
    (Method::POST, "/config/{key}/keep", ConfigKey { edit: true }),
    (
        Method::POST,
        "/config/{key}/restore/{id}",
        ConfigKey { edit: true },
    ),
    // Thế giới (xem trước đồ rơi, biểu đồ chỉ tính, không lưu)
    (Method::GET, "/config/drops/mobs", All(&[WorldView])),
    (Method::GET, "/config/drops/preview", All(&[WorldView])),
    (Method::POST, "/config/drops/preview", All(&[WorldView])),
    (Method::POST, "/config/drops/curve", All(&[WorldView])),
    (Method::POST, "/config/mob-ai/smartness", All(&[WorldView])),
    (Method::POST, "/config/mob-ai/weights", All(&[WorldView])),
    (Method::GET, "/quests/stuck", All(&[WorldView])),
    // Kinh tế
    (Method::GET, "/config/shops/npcs", All(&[EconomyView])),
    // Ủng hộ: xem là Kinh tế; gửi quà tay, gửi lại thêm Tặng đồ/tiền (handler kiểm)
    (Method::GET, "/donations", All(&[EconomyView])),
    (Method::GET, "/donations/stats", All(&[EconomyView])),
    (Method::GET, "/donations/milestones", All(&[EconomyView])),
    (
        Method::POST,
        "/donations/{id}/assign",
        All(&[EconomyEdit, Gift]),
    ),
    (
        Method::POST,
        "/donations/{id}/retry",
        All(&[EconomyEdit, Gift]),
    ),
    (Method::POST, "/donations/{id}/ignore", All(&[EconomyEdit])),
    // Khoá webhook: ai có khoá là báo được tiền vào (gửi Kim), nên đặt cần cả Tặng đồ/tiền
    (Method::GET, "/donations/webhook-key", All(&[EconomyView])),
    (
        Method::PUT,
        "/donations/webhook-key",
        All(&[EconomyEdit, Gift]),
    ),
    // Mã giới thiệu
    (Method::GET, "/referrals", All(&[EconomyView])),
    (Method::GET, "/referrals/stats", All(&[EconomyView])),
    (Method::DELETE, "/referrals/{id}", All(&[EconomyEdit])),
    // Phần thưởng: lô mã quà (mã chưa dùng là quà: xem, xuất cần Tặng đồ/tiền; mở lại lô thêm Tặng đồ/tiền trong handler)
    (Method::GET, "/gift-batches", All(&[RewardsView])),
    (Method::GET, "/gift-batches/{id}", All(&[RewardsView])),
    (
        Method::GET,
        "/gift-batches/{id}/codes",
        All(&[RewardsView, Gift]),
    ),
    (
        Method::GET,
        "/gift-batches/{id}/export",
        All(&[RewardsView, Gift]),
    ),
    (Method::POST, "/gift-batches", All(&[RewardsEdit, Gift])),
    (Method::PATCH, "/gift-batches/{id}", All(&[RewardsEdit])),
    // Gia hạn làm mã hết hạn lại đổi được ra quà.
    (
        Method::PUT,
        "/gift-batches/{id}/time",
        All(&[RewardsEdit, Gift]),
    ),
    (Method::GET, "/gift-codes/stats", All(&[RewardsView])),
    (Method::GET, "/gift-codes/usage", All(&[RewardsView])),
    (
        Method::GET,
        "/gift-codes/{code}/players",
        All(&[RewardsView]),
    ),
    (Method::GET, "/gold-bar/history", All(&[RewardsView])),
    (Method::GET, "/spend/stats", All(&[RewardsView])),
    (Method::GET, "/snow/stats", All(&[RewardsView])),
    // Sự kiện & Boss
    (Method::GET, "/events", All(&[EventsView])),
    (Method::PUT, "/events", All(&[EventsEdit])),
    (Method::POST, "/events/schedule", All(&[EventsEdit])),
    (Method::PUT, "/events/schedule/{id}", All(&[EventsEdit])),
    (Method::DELETE, "/events/schedule/{id}", All(&[EventsEdit])),
    (Method::GET, "/trials/stats", All(&[EventsView])),
    (Method::GET, "/bosses", All(&[EventsView])),
    (Method::POST, "/bosses/{spawn}/start", All(&[EventsEdit])),
    (Method::GET, "/bosses/{spawn}/board", All(&[EventsView])),
    (Method::GET, "/bosses/history", All(&[EventsView])),
    (Method::GET, "/bosses/history/{id}", All(&[EventsView])),
    (Method::GET, "/map-bosses", All(&[EventsView])),
    (Method::PATCH, "/map-bosses/{spawn}", All(&[EventsEdit])),
    (
        Method::POST,
        "/map-bosses/{spawn}/respawn",
        All(&[EventsEdit]),
    ),
    (Method::GET, "/clan-war/live", All(&[EventsView])),
    (Method::GET, "/clan-war/weeks", All(&[EventsView])),
    (
        Method::GET,
        "/clan-war/weeks/{week}/mails",
        All(&[EventsView]),
    ),
    // Nhật ký
    (Method::GET, "/metrics", All(&[LogsView])),
    (Method::GET, "/logs", All(&[LogsView])),
    (Method::GET, "/actions", All(&[LogsView])),
    (Method::GET, "/logins", All(&[LogsView])),
    (Method::GET, "/logins/ips", All(&[LogsView])),
    (Method::GET, "/logins/devices", All(&[LogsView])),
    (Method::GET, "/history/labels", All(&[LogsView])),
    (Method::GET, "/history/sources", All(&[LogsView])),
    (Method::GET, "/stats/actions", All(&[LogsView])),
    (Method::GET, "/stats/drops", All(&[LogsView])),
    (Method::GET, "/stats/economy", All(&[LogsView])),
    (Method::GET, "/players/{id}/actions", All(&[LogsView])),
    (Method::GET, "/players/{id}/battles", All(&[LogsView])),
    (Method::GET, "/players/{id}/earnings", All(&[LogsView])),
    (Method::GET, "/players/{id}/items", All(&[LogsView])),
    (Method::GET, "/players/{id}/journal", All(&[LogsView])),
    (Method::GET, "/players/{id}/logins", All(&[LogsView])),
];

/// Quyền khai cho method + mẫu đường dẫn; `None` khi chưa khai (bị từ chối). HEAD theo GET (axum trả HEAD bằng
/// handler GET).
pub(crate) fn need_of(method: &Method, template: &str) -> Option<Need> {
    let method = match *method {
        Method::HEAD => &Method::GET,
        _ => method,
    };
    ROUTES
        .iter()
        .find(|(m, t, _)| m == method && *t == template)
        .map(|(_, _, n)| *n)
}

/// Các method có khai cho mẫu đường dẫn (header `Allow` của 405).
pub(crate) fn methods_of(template: &str) -> Vec<&'static str> {
    ROUTES
        .iter()
        .filter(|(_, t, _)| *t == template)
        .map(|(m, _, _)| m.as_str())
        .collect()
}

/// Các quyền còn thiếu (rỗng là được). `path` là đường dẫn thật, chưa giải mã (để lấy `{key}`), cùng số đoạn với
/// `template`. `{key}` giải mã `%XX` như `Path` của handler, nếu không `/config/gift%5Fcodes` lọt qua với Xem cấu hình.
pub(crate) fn missing(need: Need, template: &str, path: &str, have: PermSet) -> Vec<Perm> {
    let want: Vec<Perm> = match need {
        Login => Vec::new(),
        All(ps) => ps.to_vec(),
        ConfigKey { edit } => {
            let key = template
                .split('/')
                .zip(path.split('/'))
                .find(|(t, _)| *t == "{key}")
                .and_then(|(_, v)| percent_decode(v))
                .unwrap_or_default();
            let key = key.as_str();
            match config_group(key) {
                None => vec![ConfigView],
                Some(g) => {
                    let mut v = vec![match edit {
                        true => g.edit().unwrap_or(g.view()),
                        false => g.view(),
                    }];
                    if config_grants(key) {
                        v.push(Gift);
                    }
                    v
                }
            }
        }
    };
    want.into_iter().filter(|p| !have.contains(*p)).collect()
}

/// Giải mã `%XX` của một đoạn đường dẫn; `None` khi mã hỏng hay không ra UTF-8 (khoá lạ: chỉ cần Xem cấu hình, handler
/// trả 404).
fn percent_decode(s: &str) -> Option<String> {
    let b = s.as_bytes();
    let mut out = Vec::with_capacity(b.len());
    let mut i = 0;
    while i < b.len() {
        match b[i] {
            b'%' => {
                let hex = std::str::from_utf8(b.get(i + 1..i + 3)?).ok()?;
                out.push(u8::from_str_radix(hex, 16).ok()?);
                i += 3;
            }
            c => {
                out.push(c);
                i += 1;
            }
        }
    }
    String::from_utf8(out).ok()
}

/// 403 `forbidden` kèm `details.need` (mã các quyền còn thiếu).
pub(crate) fn forbidden(need: &[Perm]) -> ApiError {
    ApiError::new(
        ErrorCode::Forbidden,
        &AdminError::Forbidden {
            need: need.to_vec().into(),
        },
    )
    .with_details(serde_json::json!({
        "need": need.iter().map(|p| p.code()).collect::<Vec<_>>()
    }))
}
