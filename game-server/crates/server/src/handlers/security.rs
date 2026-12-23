//! Bảo mật tài khoản trong game (`docs/rules/security.md`): đổi mật khẩu, xác minh Gmail của tài khoản đang chơi.

use game_core::rules::{self, AccountError, AccountNotice, WebError};
use game_core::verify::{VerifyError, VerifyNotice};

use crate::accounts::{self, LoginError};
use crate::packets::security::{state_body, Gmail};
use crate::prelude::*;
use crate::text::tr;
use crate::verify;

/// Gõ sai mật khẩu hiện tại chừng này lần trong một giờ thì phải chờ. Đếm theo tài khoản, vào lại game không bắt đầu lại.
pub const WRONG_PER_HOUR: u32 = 5;

/// Việc của gói Security. Không derive `Debug`: có mật khẩu.
enum Op {
    State,
    Password {
        current: String,
        new: String,
        confirm: String,
    },
    SendCode,
    Code(String),
}

impl Op {
    fn id(&self) -> u8 {
        match self {
            Self::State => 0,
            Self::Password { .. } => 1,
            Self::SendCode => 2,
            Self::Code(_) => 3,
        }
    }
}

fn read(payload: &[u8]) -> Option<Op> {
    let mut rd = Reader::new(payload);
    let op = match rd.u8()? {
        0 => Op::State,
        1 => Op::Password {
            current: rd.str()?,
            new: rd.str()?,
            confirm: rd.str()?,
        },
        2 => Op::SendCode,
        3 => Op::Code(rd.str()?),
        _ => return None,
    };
    rd.done().then_some(op)
}

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> SessionResult {
    let Some(op) = read(payload) else {
        return bad_layout(w, "Security").await;
    };
    let now = (shared.clock)();
    let done = match &op {
        Op::State => return send_state(w, shared, conn, None).await,
        Op::Password {
            current,
            new,
            confirm,
        } => {
            let done = change_password(shared, conn, (current, new, confirm), now).await;
            if done.is_ok() {
                tracing::info!(
                    "[{peer}] đổi mật khẩu {}",
                    conn.user.as_deref().unwrap_or_default()
                );
            }
            done
        }
        Op::SendCode => match unverified(shared, conn).await {
            Ok(user) => verify::send_code(shared, &user, verify::counted_ip(shared, peer), now)
                .await
                .map(|email| tr(&VerifyNotice::CodeSent { email }))
                .map_err(|e| e.text()),
            Err(e) => Err(e),
        },
        Op::Code(code) => match unverified(shared, conn).await {
            Ok(user) => verify::confirm(shared, &user, code, now)
                .await
                .map(|()| tr(&VerifyNotice::Done))
                .map_err(|e| e.text()),
            Err(e) => Err(e),
        },
    };
    let (ok, text) = match &done {
        Ok(t) => (true, t),
        Err(t) => (false, t),
    };
    send_state(w, shared, conn, Some((op.id(), ok, text))).await?;
    // Gmail vừa xác minh nhận được mã đặt lại của Khoá đồ: hộp Khoá đồ phải biết.
    if let (Op::Code(_), true, Some(id)) = (&op, ok, conn.character_id) {
        if let Ok(Some((_, p))) = shared.store.player(id).await {
            super::pin_lock::send_state(w, shared, conn, &p, None).await?;
        }
    }
    Ok(())
}

/// Trạng thái của tài khoản đang đăng nhập, kèm kết quả của việc vừa làm.
pub(crate) async fn send_state<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &Conn,
    done: Option<(u8, bool, &str)>,
) -> SessionResult {
    let now = (shared.clock)();
    let user = conn.user.as_deref().unwrap_or_default();
    // Không đọc được tài khoản thì coi như chưa có Gmail; đổi mật khẩu vẫn báo đúng lỗi của nó.
    let account = shared.store.find_account(user).await.ok().flatten();
    let gmail = account.map_or_else(Gmail::default, |a| Gmail {
        email: verify::masked(&a),
        verified: a.email_verified_at.is_some(),
        open: verify::active(shared),
        has_code: shared.verify.has_code(user, now),
        wait: shared.verify.wait(user, now),
    });
    send(w, s2c::SECURITY, &state_body(done, &gmail)).await
}

/// Tài khoản đang chơi, khi còn xác minh được Gmail.
async fn unverified(shared: &Shared, conn: &Conn) -> Result<String, String> {
    let user = conn.user.clone().unwrap_or_default();
    match shared.store.find_account(&user).await {
        Ok(Some(a)) if a.email_verified_at.is_some() => Err(tr(&VerifyError::AlreadyVerified)),
        Ok(Some(_)) if !verify::active(shared) => Err(tr(&VerifyError::WebOff)),
        Ok(Some(_)) => Ok(user),
        Ok(None) => Err(tr(&VerifyError::LoginAgain)),
        Err(e) => Err(broken(&e)),
    }
}

fn broken(e: &dyn std::fmt::Debug) -> String {
    tracing::error!("lỗi database (bảo mật): {e:?}");
    tr(&CommonError::ServerError)
}

/// Đổi mật khẩu của tài khoản đang chơi, cùng luật với trang Tài khoản trên web (`docs/rules/public-api.md#đổi-mật-khẩu`). Kết nối
/// này chơi tiếp; phiên web cũ hết dùng.
async fn change_password(
    shared: &Shared,
    conn: &mut Conn,
    (current, new, confirm): (&str, &str, &str),
    now: u64,
) -> Result<String, String> {
    if current.is_empty() {
        return Err(tr(&WebError::CurrentEmpty));
    }
    if let Some(e) = rules::check_password(new) {
        return Err(tr(&e));
    }
    if let Some(e) = rules::check_confirm(new, confirm) {
        return Err(tr(&e));
    }
    if new == current {
        return Err(tr(&WebError::SamePassword));
    }
    let user = conn.user.clone().unwrap_or_default();
    let wrongs = || {
        shared
            .wrong_passwords
            .lock()
            .unwrap_or_else(|e| e.into_inner())
    };
    let wait = wrongs().wait(&user, WRONG_PER_HOUR, now);
    if wait > 0 {
        return Err(tr(&AccountError::TooManyWrongPasswords {
            minutes: wait.div_ceil(60),
        }));
    }
    let (store, hashing) = (shared.store.as_ref(), &shared.hashing);
    match accounts::login_checked(store, hashing, &user, current, now).await {
        Ok(_) => {}
        Err(LoginError::Wrong | LoginError::NoAccount | LoginError::Empty) => {
            let mut wrongs = wrongs();
            if wrongs.room(&user, now) {
                wrongs.add(user, now);
            }
            return Err(tr(&WebError::CurrentWrong));
        }
        Err(e @ (LoginError::Locked(_) | LoginError::Server)) => return Err(tr(&e)),
    }
    let (salt, hash, iterations) = accounts::new_password(hashing, new)
        .await
        .map_err(|e| tr(&e))?;
    match store.set_password(&user, salt, hash, iterations).await {
        Ok(true) => {}
        Ok(false) => return Err(tr(&VerifyError::LoginAgain)),
        Err(e) => return Err(broken(&e)),
    }
    // Vào lại game trên kết nối này không bị coi là phiên của mật khẩu cũ.
    conn.login_hash = Some(hash);
    // Đổi mật khẩu đã xoá mọi mã ghi nhớ máy của tài khoản; máy này vừa gõ đúng mật khẩu nên được xin mã mới
    // (docs/rules/remember.md).
    conn.can_remember = true;
    // Mã Quên mật khẩu gửi trước đó không đặt lại lần nữa được.
    shared.email.forget_codes(&user);
    // Vé đăng nhập là của mật khẩu cũ: bỏ (docs/rules/register-guard.md#vé-đăng-nhập-chỉ-trong-game).
    crate::register_guard::password_changed(shared, &user);
    Ok(tr(&AccountNotice::PasswordSaved))
}
