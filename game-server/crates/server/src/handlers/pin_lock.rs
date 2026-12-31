//! Khoá đồ (`docs/rules/pin-lock.md`): đặt, mở, đổi, bỏ mã 4 số, quên mã; cổng chặn chung cho mọi gói làm mất đồ hay tiền.

use game_core::open;
use game_core::pin_lock::{self, At, LockState, PinLockError, PinLockNotice};
use game_core::recover;
use game_core::verify::VerifyError;
use game_storage::StoreError;

use crate::accounts::{pin_hash, pin_salt};
use crate::packets::pin_lock::state_body;
use crate::packets::{lucky, mailsend, snow, stash};
use crate::prelude::*;
use crate::verify::{self, Refused};

/// Gói làm mất đồ hay tiền, phải mở khoá mới làm được (docs/rules/pin-lock.md#chặn-gì). Gói mới mà người chơi mất đồ hay tiền
/// vì nó thì thêm vào đây. Đổi Kim, đổi điểm năng động qua hộp thoại NPC và nhận lời khiêu chiến có phần thưởng không đọc ra
/// được từ gói: nơi xử lý gọi thẳng [`refused`].
fn guarded(opcode: u16, payload: &[u8]) -> bool {
    let what = payload.first().copied();
    match opcode {
        c2s::SELL
        | c2s::DROP_ITEM
        | c2s::BUY
        | c2s::MARKET_SELL
        | c2s::MARKET_BUY
        | c2s::MARKET_EXTEND
        | c2s::MAIL_SEND
        | c2s::SMITH_UPGRADE..=c2s::SMITH_TRANSMUTE
        | c2s::KIM_EXCHANGE..=c2s::SMITH_CHARM
        | c2s::SMITH_GEAR_WASH
        | c2s::SMITH_GEM
        | c2s::CRAFT
        | c2s::OPEN_ITEM
        | c2s::OPEN_CHOOSE
        | c2s::OPEN_PICK
        | c2s::LUCKY_FLIP => true,
        // Lấy ra; cất vào và sắp xếp không mất gì.
        c2s::STASH => what == Some(2),
        c2s::SNOW => matches!(
            what,
            Some(snow::op::CRAFT | snow::op::BUY | snow::op::BUILD)
        ),
        // Lập sứ quân (phí Kim), góp quân lương (Xu).
        c2s::CLAN => matches!(what, Some(3 | 20)),
        // Đổi tên, đổi ngoại hình (trả Xu hay Kim).
        c2s::PROFILE => matches!(what, Some(1 | 2)),
        // Vượt Tháp: trả Kim đánh tiếp.
        c2s::TRIALS => what == Some(7),
        // Có phần thưởng: còn byte sau tên và hai cờ.
        c2s::DUEL_INVITE => {
            let mut rd = Reader::new(payload);
            rd.str().is_some() && rd.flag().is_some() && rd.flag().is_some() && !rd.done()
        }
        _ => false,
    }
}

/// Cổng của router, trước khi gói tới nơi xử lý. `true`: đồ đang khoá, đã trả lời, không làm gì nữa. Việc mà client chờ một gói
/// riêng thì gửi thêm gói đó; việc khác hết chờ nhờ Notice.
pub(crate) async fn blocks<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    opcode: u16,
    payload: &[u8],
) -> SessionResult<bool> {
    // Sử dụng món mở được (trứng, hộp) là mở nó, như OpenItem: phải xem túi mới biết. Trong trận chỉ dùng được bình.
    let opens = opcode == c2s::USE_ITEM && !conn.in_battle();
    if !opens && !guarded(opcode, payload) {
        return Ok(false);
    }
    let p = match locked(shared, conn).await {
        Ok(Some(p)) => p,
        Ok(None) => return Ok(false),
        Err(e) => return broken(w, &e).await,
    };
    if opens
        && !payload
            .first()
            .is_some_and(|&slot| open::on_use(&shared.cat(), &p, slot))
    {
        return Ok(false);
    }
    refuse(w, shared, conn, &p).await?;
    let text = crate::text::tr(&PinLockError::Locked);
    match opcode {
        c2s::STASH => {
            let body = stash::stash_body(&shared.cat(), false, &p.stash);
            send(w, s2c::STASH, &body).await?;
        }
        c2s::MAIL_SEND => {
            send(
                w,
                s2c::MAIL_SEND_RESULT,
                &mailsend::result_body(false, &text),
            )
            .await?;
        }
        c2s::LUCKY_FLIP => {
            if let [mode, cell] = *payload {
                let body = lucky::refused_body(mode, cell, &text);
                send(w, s2c::LUCKY_RESULT, &body).await?;
            }
        }
        c2s::SNOW => super::snow::resend(w, shared, conn).await?,
        _ => {}
    }
    Ok(true)
}

/// Như [`blocks`] cho việc không nhận ra được từ gói.
pub(crate) async fn refused<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
) -> SessionResult<bool> {
    match locked(shared, conn).await {
        Ok(Some(p)) => refuse(w, shared, conn, &p).await.map(|()| true),
        Ok(None) => Ok(false),
        Err(e) => broken(w, &e).await,
    }
}

/// Không biết đồ có đang khoá không thì không cho làm.
async fn broken<W: AsyncWrite + Unpin>(w: &mut W, e: &StoreError) -> SessionResult<bool> {
    tracing::error!("lỗi database (khoá đồ): {e:?}");
    fail_with(w, &CommonError::ServerError).await.map(|()| true)
}

/// Nhân vật của kết nối khi đồ đang khoá.
async fn locked(shared: &Shared, conn: &Conn) -> Result<Option<Player>, StoreError> {
    let Some(id) = conn.character_id else {
        return Ok(None);
    };
    Ok(shared.store.player(id).await?.and_then(|(_, p)| {
        let lock = p.character.pin_lock.as_ref();
        let state = pin_lock::state(lock, (shared.clock)(), &conn.device_id);
        (state == LockState::Locked).then_some(p)
    }))
}

/// Mã tạm của phiên tới khi client báo máy: khác mọi mã máy (không phải số hex) và khác mọi phiên, nên đồ mở lúc chưa biết máy
/// chỉ mở trong phiên đó.
pub(crate) fn unknown_device() -> String {
    let id = u128::from_be_bytes(pin_salt());
    format!("phien-{id:032x}")
}

/// PinLock với `việc` 0 và `được` 0: client hiện ô nhập mã. Rồi Notice và Refused của gói bị chặn.
async fn refuse<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    p: &Player,
) -> SessionResult {
    send_state(w, shared, conn, p, Some((0, false, ""))).await?;
    refuse_with(w, conn, &PinLockError::Locked).await
}

/// Máy của phiên vừa được biết (DeviceReport): đồ đã mở trên máy này thì client thấy mở. Đồ vừa mở trong phiên này lúc chưa biết
/// máy (`unknown`: [`unknown_device`]) thì tính là mở trên máy này.
pub(crate) async fn device_known<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &Conn,
    unknown: &str,
) -> SessionResult {
    let Some(id) = conn.character_id else {
        return Ok(());
    };
    let Ok(Some((_, mut p))) = shared.store.player(id).await else {
        return Ok(());
    };
    let Some(lock) = &mut p.character.pin_lock else {
        return Ok(());
    };
    if lock.device == unknown {
        let device = conn.device_id.clone();
        lock.device.clone_from(&device);
        let moved = shared.store.update_player(
            id,
            Box::new(move |p| {
                if let Some(l) = &mut p.character.pin_lock {
                    l.device = device;
                }
            }),
        );
        if let Err(e) = moved.await {
            tracing::error!("lỗi database (khoá đồ, máy của phiên): {e:?}");
            return Ok(());
        }
    }
    send_state(w, shared, conn, &p, None).await
}

/// Trạng thái khoá đồ của `p` trên kết nối này, kèm kết quả của việc vừa làm.
pub(crate) async fn send_state<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &Conn,
    p: &Player,
    done: Option<(u8, bool, &str)>,
) -> SessionResult {
    let now = (shared.clock)();
    let user = &p.character.username;
    // Không đọc được tài khoản thì coi như không xin mã được; phần khoá vẫn dùng bình thường.
    let account = shared.store.find_account(user).await.ok().flatten();
    let email = account
        .filter(|a| match &p.character.pin_lock {
            Some(l) => pin_lock::gmail_ok(l, a.email_verified_at).is_ok(),
            None => true,
        })
        .and_then(|a| verify::pin_gmail(shared, &a).ok())
        .map_or_else(String::new, |e| recover::mask_email(&e));
    let body = state_body(
        &shared.cat(),
        p.character.pin_lock.as_ref(),
        (now, &conn.device_id),
        done,
        (&email, shared.verify.pin_wait(user, now)),
    );
    send(w, s2c::PIN_LOCK, &body).await
}

async fn account(shared: &Shared, conn: &Conn) -> Result<Account, Refused> {
    let user = conn.user.as_deref().unwrap_or_default();
    let found = shared.store.find_account(user).await?;
    found.ok_or(Refused::Verify(VerifyError::LoginAgain))
}

/// Việc của gói PinLock.
enum LockOp {
    Unlock(String),
    Close,
    Set(String),
    Change { old: String, new: String },
    Remove(String),
    SendCode,
    Reset { code: String, new: String },
    Auto { pin: String, minutes: u32 },
}

impl LockOp {
    fn id(&self) -> u8 {
        match self {
            Self::Unlock(_) => 1,
            Self::Close => 2,
            Self::Set(_) => 3,
            Self::Change { .. } => 4,
            Self::Remove(_) => 5,
            Self::SendCode => 6,
            Self::Reset { .. } => 7,
            Self::Auto { .. } => 8,
        }
    }
}

fn read_lock(payload: &[u8]) -> Option<LockOp> {
    let mut rd = Reader::new(payload);
    let op = match rd.u8()? {
        1 => LockOp::Unlock(rd.str()?),
        2 => LockOp::Close,
        3 => LockOp::Set(rd.str()?),
        4 => LockOp::Change {
            old: rd.str()?,
            new: rd.str()?,
        },
        5 => LockOp::Remove(rd.str()?),
        6 => LockOp::SendCode,
        7 => LockOp::Reset {
            code: rd.str()?,
            new: rd.str()?,
        },
        8 => LockOp::Auto {
            pin: rd.str()?,
            minutes: rd.u16()?.into(),
        },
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
    let Some(op) = read_lock(payload) else {
        return bad_layout(w, "PinLock").await;
    };
    let now = (shared.clock)();
    let mut proved = Ok(());
    let mut verified_at = None;
    if matches!(op, LockOp::SendCode | LockOp::Reset { .. }) {
        match account(shared, conn).await {
            Ok(a) => verified_at = a.email_verified_at,
            Err(e) => proved = Err(e),
        }
    }
    if let (LockOp::Reset { code, new }, true) = (&op, proved.is_ok()) {
        // Mã mới hỏng thì báo trước, không dùng mất mã trong thư.
        proved = match pin_lock::check_new(new) {
            Ok(()) => match account(shared, conn).await {
                Ok(a) => verify::check_pin_code(shared, &a, code, now),
                Err(e) => Err(e),
            },
            Err(e) => Err(Refused::PinLock(e)),
        };
    }
    let device = conn.device_id.clone();
    let at = At {
        now,
        device: &device,
        hash: pin_hash,
    };
    let salt = pin_salt();
    // Lỗi đi qua `result` thay vì trả cho `act`: nhập sai phải lưu số lần sai, và client cần PinLock chứ không phải Notice.
    let mut result = Ok(PinLockNotice::Closed);
    let done = act(w, shared, conn, peer, |cat, p, _| {
        let hours = cat.pin_lock.open_hours;
        let minutes = pin_lock::auto_minutes(cat, p.character.pin_lock.as_ref());
        result = proved.and_then(|()| {
            match &op {
                LockOp::Unlock(pin) => {
                    pin_lock::unlock(cat, p, pin, &at).map(|()| PinLockNotice::unlocked(minutes))
                }
                LockOp::Close => pin_lock::close(p).map(|()| PinLockNotice::Closed),
                LockOp::Set(pin) => {
                    pin_lock::set(cat, p, pin, salt, &at).map(|()| PinLockNotice::PinSet { hours })
                }
                LockOp::Change { old, new } => pin_lock::change(cat, p, old, new, salt, &at)
                    .map(|()| PinLockNotice::PinChanged),
                LockOp::Remove(pin) => {
                    pin_lock::remove(p, pin, &at).map(|()| PinLockNotice::PinRemoved)
                }
                // Câu báo đặt sau khi thư đã đi.
                LockOp::SendCode => {
                    pin_lock::can_reset(p, verified_at).map(|()| PinLockNotice::Closed)
                }
                LockOp::Reset { new, .. } => pin_lock::reset(cat, p, new, salt, &at, verified_at)
                    .map(|()| PinLockNotice::PinChanged),
                LockOp::Auto { pin, minutes } => pin_lock::set_auto(cat, p, pin, *minutes, &at)
                    .map(|()| PinLockNotice::auto(*minutes)),
            }
            .map_err(Refused::PinLock)
        });
        Ok(())
    })
    .await?;
    let Some((p, _)) = done else {
        return Ok(());
    };
    if result.is_ok() && matches!(op, LockOp::SendCode) {
        let ip = verify::counted_ip(shared, peer);
        let name = &p.character.name;
        result = match account(shared, conn).await {
            Ok(a) => verify::send_pin_code(shared, &a, name, ip, now)
                .await
                .map(|email| PinLockNotice::CodeSent { email }),
            Err(e) => Err(e),
        };
    }
    let (ok, text) = match &result {
        Ok(n) => (true, crate::text::tr(n)),
        Err(e) => (false, e.text()),
    };
    send_state(w, shared, conn, &p, Some((op.id(), ok, &text))).await
}
