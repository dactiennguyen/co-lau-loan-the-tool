//! Xác minh Gmail lúc đăng nhập (docs/rules/verify.md): hỏi tài khoản chưa xác minh, gửi mã, nhập mã. Chỉ nhận lệnh của kết
//! nối vừa đăng nhập đúng mật khẩu (`Conn::verify`), nên không ai xin mã cho tài khoản người khác.

use game_core::verify::{VerifyError, VerifyNotice};

use crate::packets::verify::{ask_body, result_body, VerifyStep};
use crate::prelude::*;
use crate::verify::{self, Refused};

/// Vừa đăng nhập hay đăng ký đúng: tài khoản chưa xác minh thì gửi EmailVerify (trước LoginResult) và cho kết nối này gửi
/// lệnh xác minh. Trả `true` khi bắt buộc: chưa xác minh thì chưa được vào.
pub(crate) async fn ask<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    a: &Account,
) -> Result<bool, SessionError> {
    conn.verify = None;
    let Some(required) = verify::needed(shared, a) else {
        return Ok(false);
    };
    let now = (shared.clock)();
    conn.verify = Some(a.username.clone());
    let body = ask_body(
        required,
        &verify::masked(a),
        shared.verify.has_code(&a.username, now),
        shared.verify.wait(&a.username, now),
    );
    send(w, s2c::EMAIL_VERIFY, &body).await?;
    Ok(required)
}

/// EmailVerifySend: rỗng; EmailVerifyCode: `str mã`. Gmail luôn là Gmail lúc đăng ký. Luôn trả EmailVerifyResult.
pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    let code = if opcode == c2s::EMAIL_VERIFY_CODE {
        rd.str()
    } else {
        Some(String::new())
    };
    let (Some(code), true) = (code, rd.done()) else {
        return bad_layout(w, "EmailVerify").await;
    };
    let step = if opcode == c2s::EMAIL_VERIFY_CODE {
        VerifyStep::Code
    } else {
        VerifyStep::Send
    };
    let Some(user) = conn.verify.clone() else {
        let text = crate::text::tr(&VerifyError::LoginAgain);
        return send(
            w,
            s2c::EMAIL_VERIFY_RESULT,
            &result_body(step, false, &text, 0),
        )
        .await;
    };
    let now = (shared.clock)();
    let done: Result<VerifyNotice, Refused> = match step {
        VerifyStep::Send => {
            // Loopback không tính theo IP, như các giới hạn khác (docs/rules/limits.md).
            let ip = Some(peer.ip().to_canonical())
                .filter(|ip| !ip.is_loopback() || shared.limits.limits.limit_loopback);
            verify::send_code(shared, &user, ip, now)
                .await
                .map(|email| VerifyNotice::CodeSent { email })
        }
        VerifyStep::Code => verify::confirm(shared, &user, &code, now)
            .await
            .map(|()| VerifyNotice::Done),
    };
    if step == VerifyStep::Code && done.is_ok() {
        conn.verify = None;
    }
    let (ok, text) = match &done {
        Ok(n) => (true, crate::text::tr(n)),
        Err(e) => (false, e.text()),
    };
    let body = result_body(step, ok, &text, shared.verify.wait(&user, now));
    send(w, s2c::EMAIL_VERIFY_RESULT, &body).await
}
