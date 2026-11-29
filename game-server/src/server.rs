//! Server TCP: mỗi kết nối một task, đọc gói theo `protocol`, trả lời từng gói.
//!
//! Luồng: client gửi Hello trước (sai phiên bản thì bị đóng), rồi Register/Login/Ping.
//! Không có gói nào trong `IDLE` thì đóng kết nối (client nên Ping mỗi ~20 s).
//! Sai mật khẩu `MAX_LOGIN_FAILS` lần trong một kết nối thì đóng kết nối.

use std::net::SocketAddr;
use std::sync::Arc;
use std::time::Duration;

use tokio::io::{AsyncRead, AsyncWrite};
use tokio::net::TcpListener;
use tokio::sync::Semaphore;
use tokio::time::timeout;

use crate::accounts::{self, Account, AccountStore, AuthResult};
use crate::protocol::{
    self, c2s, read_frame, s2c, write_frame, Frame, FrameError, Reader, Writer, PROTOCOL_VERSION,
};
use crate::rules::{Date, RegisterForm};

pub const IDLE: Duration = Duration::from_secs(60);
pub const MAX_LOGIN_FAILS: u32 = 5;
pub const SERVER_NAME: &str = "game-server";

#[derive(Clone)]
pub struct Shared {
    pub store: Arc<dyn AccountStore>,
    /// Hôm nay, để kiểm ngày sinh (test đặt ngày cố định).
    pub today: fn() -> Date,
    /// Số lần băm mật khẩu chạy cùng lúc, tối đa bằng số nhân CPU: mỗi lần băm tốn vài chục ms,
    /// nên nhiều kết nối gửi Login liên tục chỉ phải xếp hàng chứ không chiếm hết CPU.
    pub hashing: Arc<Semaphore>,
}

impl Shared {
    pub fn new(store: Arc<dyn AccountStore>) -> Self {
        Self::with_today(store, Date::today_vn)
    }

    pub fn with_today(store: Arc<dyn AccountStore>, today: fn() -> Date) -> Self {
        let cpus = std::thread::available_parallelism().map_or(2, |n| n.get());
        Self {
            store,
            today,
            hashing: Arc::new(Semaphore::new(cpus)),
        }
    }
}

/// Nhận kết nối mãi mãi trên `listener`.
pub async fn serve(listener: TcpListener, shared: Shared) -> std::io::Result<()> {
    loop {
        let (stream, peer) = listener.accept().await?;
        let _ = stream.set_nodelay(true);
        let shared = shared.clone();
        tokio::spawn(async move {
            let (mut r, mut w) = stream.into_split();
            if let Err(reason) = handle(&mut r, &mut w, &shared, peer).await {
                eprintln!("[{peer}] đóng: {reason}");
            }
        });
    }
}

/// Trạng thái của một kết nối.
#[derive(Default)]
struct Conn {
    hello: bool,
    user: Option<String>,
    login_fails: u32,
}

/// Xử lý một kết nối tới khi client đóng, hết giờ chờ, hoặc gửi sai giao thức. Trả lý do đóng (để ghi log).
pub async fn handle<R, W>(
    r: &mut R,
    w: &mut W,
    shared: &Shared,
    peer: SocketAddr,
) -> Result<(), String>
where
    R: AsyncRead + Unpin,
    W: AsyncWrite + Unpin,
{
    let mut conn = Conn::default();
    loop {
        let frame = match timeout(IDLE, read_frame(r)).await {
            Err(_) => return Err("hết giờ chờ".into()),
            Ok(Err(FrameError::Closed)) => return Ok(()),
            Ok(Err(FrameError::BadLength(n))) => {
                return fail(w, &format!("Độ dài gói sai: {n}")).await
            }
            Ok(Err(FrameError::Io(e))) => return Err(e.to_string()),
            Ok(Ok(f)) => f,
        };
        if !conn.hello && frame.opcode != c2s::HELLO {
            return fail(w, "Phải gửi Hello trước").await;
        }
        match frame.opcode {
            c2s::HELLO => {
                let mut rd = Reader::new(&frame.payload);
                let version = rd.u16().filter(|_| rd.done());
                if version != Some(PROTOCOL_VERSION) {
                    return fail(
                        w,
                        &format!(
                            "Phiên bản giao thức không hỗ trợ (server dùng {PROTOCOL_VERSION})"
                        ),
                    )
                    .await;
                }
                conn.hello = true;
                let body = Writer::new()
                    .u16(PROTOCOL_VERSION)
                    .str(SERVER_NAME)
                    .into_bytes();
                send(w, s2c::WELCOME, &body).await?;
            }
            c2s::REGISTER => {
                let Some(form) = parse_register(&frame) else {
                    return fail(w, "Gói Register sai bố cục").await;
                };
                let (store, today) = (shared.store.clone(), (shared.today)());
                let result = blocking(&shared.hashing, move || {
                    accounts::register(store.as_ref(), &form, today)
                })
                .await;
                if let Ok(a) = &result {
                    conn.user = Some(a.username.clone());
                    eprintln!("[{peer}] đăng ký {}", a.username);
                }
                send(w, s2c::REGISTER_RESULT, &result_body(&result)).await?;
            }
            c2s::LOGIN => {
                let mut rd = Reader::new(&frame.payload);
                let (Some(user), Some(pass)) = (rd.str(), rd.str()) else {
                    return fail(w, "Gói Login sai bố cục").await;
                };
                if !rd.done() {
                    return fail(w, "Gói Login sai bố cục").await;
                }
                let store = shared.store.clone();
                let result = blocking(&shared.hashing, move || {
                    accounts::login(store.as_ref(), &user, &pass)
                })
                .await;
                match &result {
                    Ok(a) => {
                        conn.user = Some(a.username.clone());
                        eprintln!("[{peer}] đăng nhập {}", a.username);
                    }
                    Err(_) => conn.login_fails += 1,
                }
                send(w, s2c::LOGIN_RESULT, &result_body(&result)).await?;
                if conn.login_fails >= MAX_LOGIN_FAILS {
                    return fail(w, "Sai mật khẩu quá nhiều lần").await;
                }
            }
            c2s::PING => {
                let mut rd = Reader::new(&frame.payload);
                let Some(token) = rd.u32().filter(|_| rd.done()) else {
                    return fail(w, "Gói Ping sai bố cục").await;
                };
                send(w, s2c::PONG, &Writer::new().u32(token).into_bytes()).await?;
            }
            other => return fail(w, &format!("Opcode không hỗ trợ: {other}")).await,
        }
    }
}

fn parse_register(f: &Frame) -> Option<RegisterForm> {
    let mut rd = Reader::new(&f.payload);
    let form = RegisterForm {
        username: rd.str()?,
        password: rd.str()?,
        confirm: rd.str()?,
        full_name: rd.str()?,
        birth_date: rd.str()?,
        phone: rd.str()?,
    };
    rd.done().then_some(form)
}

/// `u8 1, str tên tài khoản, str họ tên` khi thành công; `u8 0, str câu báo lỗi` khi không.
fn result_body(r: &AuthResult) -> Vec<u8> {
    match r {
        Ok(Account {
            username,
            full_name,
            ..
        }) => Writer::new()
            .u8(1)
            .str(username)
            .str(full_name)
            .into_bytes(),
        Err(e) => Writer::new().u8(0).str(e).into_bytes(),
    }
}

/// Chạy việc băm mật khẩu trên luồng riêng, sau khi giành được một chỗ trong `hashing`.
async fn blocking<F: FnOnce() -> AuthResult + Send + 'static>(
    hashing: &Semaphore,
    f: F,
) -> AuthResult {
    let Ok(_permit) = hashing.acquire().await else {
        return Err("Lỗi máy chủ, thử lại sau".into());
    };
    tokio::task::spawn_blocking(f)
        .await
        .unwrap_or_else(|_| Err("Lỗi máy chủ, thử lại sau".into()))
}

async fn send<W: AsyncWrite + Unpin>(w: &mut W, opcode: u16, body: &[u8]) -> Result<(), String> {
    write_frame(w, opcode, body)
        .await
        .map_err(|e| e.to_string())
}

/// Gửi gói Error rồi đóng kết nối.
async fn fail<W: AsyncWrite + Unpin>(w: &mut W, message: &str) -> Result<(), String> {
    let _ = write_frame(w, s2c::ERROR, &Writer::new().str(message).into_bytes()).await;
    Err(message.to_string())
}

/// Gói client dựng sẵn, dùng cho test và client thử.
pub mod client {
    use super::*;

    pub fn hello() -> Vec<u8> {
        Writer::new().u16(PROTOCOL_VERSION).into_bytes()
    }

    pub fn register(f: &RegisterForm) -> Vec<u8> {
        Writer::new()
            .str(&f.username)
            .str(&f.password)
            .str(&f.confirm)
            .str(&f.full_name)
            .str(&f.birth_date)
            .str(&f.phone)
            .into_bytes()
    }

    pub fn login(user: &str, pass: &str) -> Vec<u8> {
        Writer::new().str(user).str(pass).into_bytes()
    }

    /// Đọc RegisterResult/LoginResult: `Ok((tên, họ tên))` hoặc `Err(câu báo)`.
    pub fn result(payload: &[u8]) -> Option<Result<(String, String), String>> {
        let mut rd = Reader::new(payload);
        match rd.u8()? {
            1 => Some(Ok((rd.str()?, rd.str()?))),
            0 => Some(Err(rd.str()?)),
            _ => None,
        }
    }

    pub use protocol::{read_frame, write_frame};
}
