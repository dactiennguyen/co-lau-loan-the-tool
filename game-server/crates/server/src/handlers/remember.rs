//! Ghi nhớ máy (`docs/rules/remember.md`, giao thức 19): đăng nhập bằng mã ghi nhớ (LoginToken), xin mã cho máy này
//! (RememberDevice), bỏ ghi nhớ (ForgetDevice). Cấp và kiểm mã: `accounts::remember`.

use game_core::history::LoginResult;
use game_core::rules::AccountError;
use game_core::verify::VerifyNotice;

use crate::accounts::{self, remember};
use crate::packets::auth::{auth_body, token_body};
use crate::prelude::*;

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    match opcode {
        c2s::LOGIN_TOKEN => {
            // Cùng bố cục với Login: `str tên, str mã`, thêm `u32 mã ảnh, str đáp án` (mã ảnh 0: đáp án là vé) khi có.
            let Some(super::auth::LoginPacket {
                user,
                pass: token,
                extra,
            }) = super::auth::parse_login(&mut rd)
            else {
                return bad_layout(w, "LoginToken").await;
            };
            login(w, shared, conn, peer, &user, &token, extra).await
        }
        c2s::REMEMBER_DEVICE => {
            let Some(device) = rd.str().filter(|_| rd.done()) else {
                return bad_layout(w, "RememberDevice").await;
            };
            let token = issue(shared, conn, peer, &device).await;
            send(
                w,
                s2c::LOGIN_TOKEN,
                &token_body(token.as_deref().unwrap_or("")),
            )
            .await
        }
        c2s::FORGET_DEVICE => {
            let Some((user, token)) = pair(&mut rd) else {
                return bad_layout(w, "ForgetDevice").await;
            };
            conn.forgets += 1;
            if conn.forgets > remember::FORGETS_PER_CONN {
                return Ok(());
            }
            match remember::forget(shared, &user, &token).await {
                Ok(true) => tracing::info!(
                    "[{peer}] bỏ ghi nhớ máy của {}",
                    game_core::rules::normalize_username(&user)
                ),
                Ok(false) => {}
                Err(e) => tracing::error!("[{peer}] lỗi database (ForgetDevice): {e:?}"),
            }
            Ok(())
        }
        other => unknown_opcode(w, other).await,
    }
}

/// `str tên, str mã`.
fn pair(rd: &mut Reader) -> Option<(String, String)> {
    let pair = (rd.str()?, rd.str()?);
    rd.done().then_some(pair)
}

/// Dòng lịch sử đăng nhập của một gói LoginToken không vào được.
fn refused_row(shared: &Shared, conn: &Conn, peer: SocketAddr, user: &str, result: LoginResult) {
    shared.history.login(conn.login_row(
        (shared.clock)(),
        game_core::rules::normalize_username(user),
        result,
        peer.ip(),
        None,
    ));
}

/// LoginToken: mở phiên y như Login. Mã xác nhận khi đăng nhập hỏi như với mật khẩu (kiểm trước mã ghi nhớ, mã ghi nhớ
/// không bị tiêu khi bị chặn vì mã): mở app lại vẫn phải nhập mã; chỉ lần tự nối lại kèm vé còn hạn của tài khoản (vé gửi
/// ở lần vào trước, client giữ trong bộ nhớ của lần chạy app) là vào thẳng. Khoá tài khoản, bắt buộc xác minh Gmail vẫn
/// chặn như với mật khẩu.
#[allow(clippy::too_many_arguments)]
async fn login<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    user: &str,
    token: &str,
    extra: Option<(u32, String)>,
) -> SessionResult {
    let now = (shared.clock)();
    if extra.is_some() {
        conn.login_captcha_asked = true;
    }
    let (captcha, ticket) = super::auth::login_extra(&extra);
    let attempt = crate::register_guard::LoginAttempt {
        channel: game_core::register_guard::Channel::Game,
        username: user,
        captcha,
        ticket,
        knows_captcha: conn.login_captcha_asked,
        free_image: super::auth::free_image(conn),
    };
    if let Err(e) = crate::register_guard::login_check(shared, peer.ip(), &attempt) {
        return super::auth::captcha_refused(w, shared, conn, peer, user, now, &e).await;
    }
    // Tra mã trước khi xét chặn dò mật khẩu: mã đúng thì vào được cả khi IP đang bị chặn (nhiều người chơi chung một IP
    // của nhà mạng, một người gửi sai dồn dập không đẩy được người khác ra).
    let found = match remember::redeem(shared, user, token).await {
        Ok(found) => found,
        Err(e) => {
            // Không biết mã còn dùng được không: không bảo máy xoá mã, không tính là lần sai.
            tracing::error!("[{peer}] lỗi database (LoginToken): {e:?}");
            refused_row(shared, conn, peer, user, LoginResult::ServerError);
            new_image(w, shared, conn, peer, user).await?;
            let refused = Err(crate::text::tr(&CommonError::ServerError));
            return send(w, s2c::LOGIN_RESULT, &auth_body(&refused)).await;
        }
    };
    // Máy có app của nhóm không cho vào game (docs/rules/package-guard.md): như với mật khẩu, không tính là lần sai.
    let blocked = match &found {
        Some(a) if !a.locked_at(now) => {
            super::package_guard::refused(shared, conn, peer, &a.username).await
        }
        _ => None,
    };
    let refused = match &found {
        None => {
            // Mã sai, hết hạn hay đã thu hồi: bảo máy xoá mã đang giữ để hỏi lại mật khẩu, tính vào số lần sai của kết nối.
            conn.verify = None;
            conn.login_fails += 1;
            send(w, s2c::LOGIN_TOKEN, &token_body("")).await?;
            match crate::register_guard::token_failed(shared, peer.ip(), user) {
                // IP đang bị chặn dò mật khẩu: từ chối như mọi lần đăng nhập từ IP đó, không tính thêm lần sai nào.
                Err(e) => {
                    refused_row(shared, conn, peer, user, LoginResult::TooManyFails);
                    crate::text::tr(&e)
                }
                // Đã tính như một lần sai tên (giới hạn của IP, ngưỡng hỏi mã xác nhận), không tính cho tài khoản.
                Ok(()) => {
                    refused_row(shared, conn, peer, user, LoginResult::BadToken);
                    crate::text::tr(&AccountError::RememberExpired)
                }
            }
        }
        Some(a) if a.locked_at(now) => {
            conn.verify = None;
            conn.login_fails += 1;
            refused_row(shared, conn, peer, user, LoginResult::Locked);
            crate::text::tr(&accounts::locked(a))
        }
        Some(_) if blocked.is_some() => {
            conn.verify = None;
            refused_row(shared, conn, peer, user, LoginResult::AppBlocked);
            blocked.clone().unwrap_or_default()
        }
        // Chưa xác minh Gmail: EmailVerify đã gửi, kết nối này được gửi lệnh xác minh (mã đúng thay cho mật khẩu đúng).
        Some(a) if super::verify::ask(w, shared, conn, a).await? => {
            tracing::info!("[{peer}] {} chưa xác minh Gmail", a.username);
            refused_row(shared, conn, peer, user, LoginResult::Unverified);
            // Mã đúng như mật khẩu đúng: vé cho lần LoginToken sau khi xác minh xong.
            super::auth::send_ticket(w, shared, &a.username, ticket).await?;
            new_image(w, shared, conn, peer, user).await?;
            let refused = Err(crate::text::tr(&VerifyNotice::NeedVerify));
            return send(w, s2c::LOGIN_RESULT, &auth_body(&refused)).await;
        }
        Some(a) => {
            super::auth::logged_in(shared, conn, peer, now, a, LoginResult::Token).await;
            tracing::info!("[{peer}] đăng nhập {} bằng mã ghi nhớ máy", a.username);
            // Vé như sau một lần mật khẩu đúng: lần tự nối lại kèm vé không bị hỏi mã; Ping của phiên giữ vé, không ghi lần
            // đăng nhập lại không cần mã.
            super::auth::send_ticket(w, shared, &a.username, ticket).await?;
            return send(w, s2c::LOGIN_RESULT, &auth_body(&Ok(a.clone()))).await;
        }
    };
    new_image(w, shared, conn, peer, user).await?;
    send(w, s2c::LOGIN_RESULT, &auth_body(&Err(refused))).await?;
    if conn.login_fails >= MAX_LOGIN_FAILS {
        return fail_with(w, &AccountError::TooManyLoginFails).await;
    }
    Ok(())
}

/// Kết nối đã xin ảnh mã đăng nhập và captcha đăng nhập đang bật: ảnh mới trước LoginResult lỗi, như mọi LoginResult lỗi
/// của Login (mã vừa dùng đã bỏ, hay lần sai này làm tài khoản chạm ngưỡng hỏi mã).
async fn new_image<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    user: &str,
) -> SessionResult {
    if conn.login_captcha_asked && super::auth::guard_flags(shared).1 {
        super::auth::login_captcha(w, shared, conn, peer, Some(user)).await?;
    }
    Ok(())
}

/// RememberDevice: cấp một mã khi kết nối này vừa chứng minh mật khẩu (`Conn::can_remember`) và mật khẩu đang lưu vẫn là
/// mật khẩu đó. Mỗi lần chứng minh một mã. `None`: không cấp.
async fn issue(shared: &Shared, conn: &mut Conn, peer: SocketAddr, device: &str) -> Option<String> {
    let (Some(user), Some(hash), true) = (conn.user.clone(), conn.login_hash, conn.can_remember)
    else {
        return None;
    };
    conn.can_remember = false;
    let device = game_core::device::device_id(device);
    match remember::issue(shared, &user, hash, &device).await {
        Ok(Some(token)) => {
            tracing::info!("[{peer}] ghi nhớ máy cho {user}");
            Some(token)
        }
        Ok(None) => None,
        Err(e) => {
            tracing::error!("[{peer}] lỗi database (RememberDevice): {e:?}");
            None
        }
    }
}
