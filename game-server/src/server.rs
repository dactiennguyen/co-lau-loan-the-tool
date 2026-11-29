//! Server TCP: mỗi kết nối một task, đọc gói theo `protocol`, trả lời từng gói. Bảng gói ở README.md.
//!
//! Luồng: Hello trước (sai phiên bản thì bị đóng), rồi Register/Login/Ping; sau khi đăng nhập thì thêm
//! ServerList, CharacterOptions, CreateCharacter. Không có gói nào trong `IDLE` thì đóng kết nối
//! (client nên Ping mỗi ~20 s). Sai mật khẩu `MAX_LOGIN_FAILS` lần trong một kết nối thì đóng kết nối.

use std::net::SocketAddr;
use std::sync::Arc;
use std::time::Duration;

use tokio::io::{AsyncRead, AsyncWrite};
use tokio::net::TcpListener;
use tokio::sync::Semaphore;
use tokio::time::timeout;

use crate::accounts::{self, AuthResult, SERVER_ERROR};
use crate::characters;
use crate::protocol::{
    self, c2s, read_frame, s2c, write_frame, FrameError, Reader, Writer, PROTOCOL_VERSION,
};
use crate::rules::{Date, RegisterForm};
use crate::servers::SERVERS;
use crate::store::{Account, Appearance, Character, Store};

pub const IDLE: Duration = Duration::from_secs(60);
pub const MAX_LOGIN_FAILS: u32 = 5;
pub const SERVER_NAME: &str = "game-server";

#[derive(Clone)]
pub struct Shared {
    pub store: Arc<dyn Store>,
    /// Hôm nay, để kiểm ngày sinh (test đặt ngày cố định).
    pub today: fn() -> Date,
    /// Số lần băm mật khẩu chạy cùng lúc, tối đa bằng số nhân CPU: mỗi lần băm tốn vài chục ms,
    /// nên nhiều kết nối gửi Login liên tục chỉ phải xếp hàng chứ không chiếm hết CPU.
    pub hashing: Arc<Semaphore>,
}

impl Shared {
    pub fn new(store: Arc<dyn Store>) -> Self {
        Self::with_today(store, Date::today_vn)
    }

    pub fn with_today(store: Arc<dyn Store>, today: fn() -> Date) -> Self {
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
    /// Tài khoản đã đăng nhập (hoặc vừa đăng ký) trên kết nối này.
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
        let needs_login = matches!(
            frame.opcode,
            c2s::SERVER_LIST | c2s::CHARACTER_OPTIONS | c2s::CREATE_CHARACTER
        );
        if needs_login && conn.user.is_none() {
            return fail(w, "Chưa đăng nhập").await;
        }
        let mut rd = Reader::new(&frame.payload);
        match frame.opcode {
            c2s::HELLO => {
                if rd.u16().filter(|_| rd.done()) != Some(PROTOCOL_VERSION) {
                    return fail(
                        w,
                        &format!(
                            "Phiên bản giao thức không hỗ trợ (server dùng {PROTOCOL_VERSION})"
                        ),
                    )
                    .await;
                }
                conn.hello = true;
                send(
                    w,
                    s2c::WELCOME,
                    &Writer::new()
                        .u16(PROTOCOL_VERSION)
                        .str(SERVER_NAME)
                        .into_bytes(),
                )
                .await?;
            }
            c2s::REGISTER => {
                let Some(form) = parse_register(&mut rd) else {
                    return fail(w, "Gói Register sai bố cục").await;
                };
                let result = accounts::register(
                    shared.store.as_ref(),
                    &shared.hashing,
                    form,
                    (shared.today)(),
                )
                .await;
                if let Ok(a) = &result {
                    conn.user = Some(a.username.clone());
                    eprintln!("[{peer}] đăng ký {}", a.username);
                }
                send(w, s2c::REGISTER_RESULT, &auth_body(&result)).await?;
            }
            c2s::LOGIN => {
                let (Some(user), Some(pass)) = (rd.str(), rd.str()) else {
                    return fail(w, "Gói Login sai bố cục").await;
                };
                if !rd.done() {
                    return fail(w, "Gói Login sai bố cục").await;
                }
                let result =
                    accounts::login(shared.store.as_ref(), &shared.hashing, &user, &pass).await;
                match &result {
                    Ok(a) => {
                        conn.user = Some(a.username.clone());
                        eprintln!("[{peer}] đăng nhập {}", a.username);
                    }
                    Err(_) => conn.login_fails += 1,
                }
                send(w, s2c::LOGIN_RESULT, &auth_body(&result)).await?;
                if conn.login_fails >= MAX_LOGIN_FAILS {
                    return fail(w, "Sai mật khẩu quá nhiều lần").await;
                }
            }
            c2s::PING => {
                let Some(token) = rd.u32().filter(|_| rd.done()) else {
                    return fail(w, "Gói Ping sai bố cục").await;
                };
                send(w, s2c::PONG, &Writer::new().u32(token).into_bytes()).await?;
            }
            c2s::SERVER_LIST => {
                if !rd.done() {
                    return fail(w, "Gói ServerList sai bố cục").await;
                }
                let user = conn.user.as_deref().unwrap_or_default();
                let mine = match shared.store.characters(user).await {
                    Ok(list) => list,
                    Err(e) => {
                        eprintln!("[{peer}] lỗi database: {e:?}");
                        return fail(w, SERVER_ERROR).await;
                    }
                };
                send(w, s2c::SERVER_LIST, &server_list_body(&mine)).await?;
            }
            c2s::CHARACTER_OPTIONS => {
                if !rd.done() {
                    return fail(w, "Gói CharacterOptions sai bố cục").await;
                }
                send(w, s2c::CHARACTER_OPTIONS, &options_body()).await?;
            }
            c2s::CREATE_CHARACTER => {
                let Some((server_id, name, appearance)) = parse_create(&mut rd) else {
                    return fail(w, "Gói CreateCharacter sai bố cục").await;
                };
                let user = conn.user.clone().unwrap_or_default();
                let result =
                    characters::create(shared.store.as_ref(), &user, &server_id, &name, appearance)
                        .await;
                if let Ok(c) = &result {
                    eprintln!("[{peer}] {user} tạo nhân vật {} ở {}", c.name, c.server_id);
                }
                let body = match &result {
                    Ok(c) => character(Writer::new().u8(1), c).into_bytes(),
                    Err(e) => Writer::new().u8(0).str(e).into_bytes(),
                };
                send(w, s2c::CREATE_RESULT, &body).await?;
            }
            other => return fail(w, &format!("Opcode không hỗ trợ: {other}")).await,
        }
    }
}

fn parse_register(rd: &mut Reader) -> Option<RegisterForm> {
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

fn parse_create(rd: &mut Reader) -> Option<(String, String, Appearance)> {
    let server_id = rd.str()?;
    let name = rd.str()?;
    let mut a = [0u8; 6];
    for v in a.iter_mut() {
        *v = rd.u8()?;
    }
    rd.done().then_some((server_id, name, a))
}

/// `u8 1, str tên tài khoản, str họ tên` khi thành công; `u8 0, str câu báo lỗi` khi không.
fn auth_body(r: &AuthResult) -> Vec<u8> {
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

/// Khối nhân vật: `str máy chủ, str tên, u8 mã hệ, u16 cấp, u8×6 lựa chọn`.
fn character(w: Writer, c: &Character) -> Writer {
    let w = w.str(&c.server_id).str(&c.name).u8(c.element).u16(c.level);
    c.appearance.iter().fold(w, |w, &v| w.u8(v))
}

/// `u8 số máy chủ`, mỗi máy chủ: `str id, str tên, u8 tải, u8 mới, u8 có nhân vật`, rồi khối nhân vật nếu có.
fn server_list_body(mine: &[Character]) -> Vec<u8> {
    let mut w = Writer::new().u8(SERVERS.len() as u8);
    for s in &SERVERS {
        w = w.str(s.id).str(s.name).u8(s.load).u8(s.is_new as u8);
        w = match mine.iter().find(|c| c.server_id == s.id) {
            Some(c) => character(w.u8(1), c),
            None => w.u8(0),
        };
    }
    w.into_bytes()
}

/// `u8 số hàng`, mỗi hàng: `str tiêu đề, u8 số lựa chọn`, mỗi lựa chọn: `str tên, u8 số màu, u32×n màu ARGB`.
fn options_body() -> Vec<u8> {
    let opts = characters::options();
    let mut w = Writer::new().u8(characters::ROWS as u8);
    for (row, choices) in opts.iter().enumerate() {
        w = w.str(characters::TITLES[row]).u8(choices.len() as u8);
        for c in choices {
            w = w.str(&c.name).u8(c.palette.len() as u8);
            w = c.palette.iter().fold(w, |w, &argb| w.u32(argb));
        }
    }
    w.into_bytes()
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

/// Gói client dựng sẵn và hàm đọc gói server, dùng cho test và client thử.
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

    pub fn create(server_id: &str, name: &str, appearance: Appearance) -> Vec<u8> {
        appearance
            .iter()
            .fold(Writer::new().str(server_id).str(name), |w, &v| w.u8(v))
            .into_bytes()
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

    fn read_character(rd: &mut Reader) -> Option<Character> {
        let server_id = rd.str()?;
        let name = rd.str()?;
        let element = rd.u8()?;
        let level = rd.u16()?;
        let mut appearance = [0u8; 6];
        for v in appearance.iter_mut() {
            *v = rd.u8()?;
        }
        Some(Character {
            username: String::new(),
            server_id,
            name,
            element,
            level,
            appearance,
        })
    }

    /// Đọc CreateResult: nhân vật vừa tạo (trường `username` để trống) hoặc câu báo lỗi.
    pub fn create_result(payload: &[u8]) -> Option<Result<Character, String>> {
        let mut rd = Reader::new(payload);
        match rd.u8()? {
            1 => Some(Ok(read_character(&mut rd)?)),
            0 => Some(Err(rd.str()?)),
            _ => None,
        }
    }

    /// Một dòng của ServerList.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct ServerRow {
        pub id: String,
        pub name: String,
        pub load: u8,
        pub is_new: bool,
        pub character: Option<Character>,
    }

    pub fn server_list(payload: &[u8]) -> Option<Vec<ServerRow>> {
        let mut rd = Reader::new(payload);
        let n = rd.u8()?;
        let mut rows = Vec::with_capacity(n as usize);
        for _ in 0..n {
            let (id, name, load, is_new) = (rd.str()?, rd.str()?, rd.u8()?, rd.u8()? == 1);
            let character = if rd.u8()? == 1 {
                Some(read_character(&mut rd)?)
            } else {
                None
            };
            rows.push(ServerRow {
                id,
                name,
                load,
                is_new,
                character,
            });
        }
        rd.done().then_some(rows)
    }

    /// Một hàng của CharacterOptions: tiêu đề và các lựa chọn (tên, bảng màu ARGB).
    pub type OptionRow = (String, Vec<(String, Vec<u32>)>);

    pub fn options(payload: &[u8]) -> Option<Vec<OptionRow>> {
        let mut rd = Reader::new(payload);
        let rows = rd.u8()?;
        let mut out = Vec::new();
        for _ in 0..rows {
            let title = rd.str()?;
            let n = rd.u8()?;
            let mut choices = Vec::new();
            for _ in 0..n {
                let name = rd.str()?;
                let colors = (0..rd.u8()?)
                    .map(|_| rd.u32())
                    .collect::<Option<Vec<_>>>()?;
                choices.push((name, colors));
            }
            out.push((title, choices));
        }
        rd.done().then_some(out)
    }

    pub use protocol::{read_frame, write_frame};
}
