//! App nguy hiểm trong máy (`docs/rules/package-guard.md`): mời client so gói ngay sau Welcome (PackageCheck), nhận các gói
//! máy có (PackageReport), ghi máy có gói khớp vào `package_hits`, và từ chối đăng nhập, vào game khi có nhóm không cho vào.
//! Client không gửi báo cáo (bản cũ, bản sửa) thì không biết gì: cho vào như trước.

use game_core::device::Platform;
use game_core::package_guard::{self, HitGroup, PackageHit, PackageNotice, Verdict};

use crate::packets::package_guard::{check_body, read_report};
use crate::prelude::*;

/// Trạng thái của một kết nối.
#[derive(Debug, Default)]
pub(crate) struct State {
    /// Đã gửi PackageCheck: chỉ khi đó mới nhận PackageReport.
    invited: bool,
    /// Số PackageReport đã nhận (`package_guard::REPORTS_PER_CONN`).
    reports: u32,
    /// Gói của báo cáo gần nhất (đã nằm trong PackageCheck lúc client so). Đăng nhập, vào game so lại với cấu hình lúc đó.
    found: Vec<String>,
    /// Lần ghi `package_hits` gần nhất của kết nối: (nhóm, chặn, tài khoản). Giống hệt thì không ghi lại.
    saved: Option<(Vec<HitGroup>, bool, String)>,
}

/// Nền tảng của máy theo Hello; client không gửi máy: không rõ (không gửi PackageCheck).
fn platform(conn: &Conn) -> Platform {
    conn.machine
        .as_ref()
        .map_or(Platform::Unknown, |m| m.platform)
}

/// Ngay sau Welcome (và RegisterGuard), trước LoginNotice: gửi danh sách nhóm của nền tảng máy khi trang quản trị bật. Client
/// cũ bỏ qua gói này.
pub(crate) async fn invite<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
) -> SessionResult {
    // Hello lặp lại trên cùng kết nối chỉ mời lại; giữ số báo cáo và lần ghi gần nhất, kẻo Hello → báo cáo → Hello… vượt
    // `REPORTS_PER_CONN` và ghi `package_hits` liên tục.
    conn.packages.invited = false;
    conn.packages.found.clear();
    let groups = shared.cat().package_guard.check(platform(conn));
    let Some(groups) = groups else {
        return Ok(());
    };
    let body = check_body(&groups);
    // Cấu hình đã giới hạn cả danh sách (`package_guard::CHECK_BYTES_MAX`); vẫn quá khung thì bỏ, đừng cắt kết nối ở Hello.
    if body.len() > package_guard::CHECK_BYTES_MAX {
        tracing::error!("PackageCheck dài {} byte, không gửi", body.len());
        return Ok(());
    }
    conn.packages.invited = true;
    send(w, s2c::PACKAGE_CHECK, &body).await
}

/// PackageReport. Sai bố cục là gói sai; chưa được mời thì bỏ im lặng. Lỗi database chỉ ghi log.
pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> SessionResult {
    let Some(found) = read_report(payload) else {
        return bad_layout(w, "PackageReport").await;
    };
    if !conn.packages.invited {
        return Ok(());
    }
    // Báo cáo nào cũng thay danh sách (người chơi vừa gỡ hay cài app); chỉ việc ghi database lúc nhận báo cáo bị giới hạn.
    conn.packages.found = found;
    conn.packages.reports = conn.packages.reports.saturating_add(1);
    if conn.packages.reports > package_guard::REPORTS_PER_CONN {
        return Ok(());
    }
    let verdict = judge(shared, conn);
    if verdict.found() {
        let user = conn.user.clone().unwrap_or_default();
        save(shared, conn, peer, &verdict, &user).await;
    }
    Ok(())
}

fn judge(shared: &Shared, conn: &Conn) -> Verdict {
    shared
        .cat()
        .package_guard
        .judge(platform(conn), &conn.packages.found)
}

/// Tài khoản `username` vừa chứng minh mật khẩu (hay mã ghi nhớ), hay sắp vào game: ghi tài khoản vào dòng của máy khi có
/// gói khớp, và trả câu từ chối khi có nhóm không cho vào game (cấu hình lúc này).
pub(crate) async fn refused(
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    username: &str,
) -> Option<String> {
    let verdict = judge(shared, conn);
    if !verdict.found() {
        return None;
    }
    save(shared, conn, peer, &verdict, username).await;
    if !verdict.blocked {
        return None;
    }
    tracing::info!("[{peer}] {username}: máy có app bị chặn");
    Some(if verdict.refusal.is_empty() {
        crate::text::tr(&PackageNotice::Blocked)
    } else {
        verdict.refusal
    })
}

/// Ghi máy vào `package_hits` (mỗi kết nối cộng số lần một lần); giống lần ghi trước của kết nối thì thôi.
async fn save(shared: &Shared, conn: &mut Conn, peer: SocketAddr, v: &Verdict, username: &str) {
    let key = (v.groups.clone(), v.blocked, username.to_string());
    if conn.packages.saved.as_ref() == Some(&key) {
        return;
    }
    let bump = conn.packages.saved.is_none();
    let machine = conn.machine.clone().unwrap_or_default();
    let hit = PackageHit {
        device_key: package_guard::device_key(&machine.id, peer.ip()),
        platform: machine.platform,
        model: machine.model,
        os: machine.os,
        device_id: machine.id,
        ip: peer.ip().to_string(),
        username: username.to_string(),
        groups: v.groups.clone(),
        blocked: v.blocked,
        ..PackageHit::default()
    };
    let now = (shared.clock)();
    match shared.store.package_hit_save(&hit, bump, now).await {
        Ok(()) => conn.packages.saved = Some(key),
        Err(e) => tracing::error!("[{peer}] lỗi database (PackageReport): {e:?}"),
    }
}
