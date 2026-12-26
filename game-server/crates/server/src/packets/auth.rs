//! Gói trước khi vào game (README.md, bảng giao thức).

use crate::accounts::AuthResult;
use crate::prelude::*;

/// `version`: số giao thức client gửi trong Hello (`MIN_PROTOCOL_VERSION..=PROTOCOL_VERSION`).
pub(crate) fn welcome_body(version: u16) -> Vec<u8> {
    Writer::new().u16(version).str(SERVER_NAME).into_bytes()
}

pub(crate) fn pong_body(token: u32) -> Vec<u8> {
    Writer::new().u32(token).into_bytes()
}

/// Error (255) và Kicked (56): chỉ một câu báo.
pub(crate) fn reason_body(reason: &str) -> Vec<u8> {
    Writer::new().str(reason).into_bytes()
}

pub(crate) fn auth_body(r: &AuthResult) -> Vec<u8> {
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

/// Captcha (s2c 321): `u32 mã, u8 số ký tự, u32 n, n byte PNG`; `None`: mã 0, không cần nhập.
pub(crate) fn captcha_body(i: Option<&crate::register_guard::Issued>) -> Vec<u8> {
    match i {
        Some(i) => Writer::new()
            .u32(i.id)
            .u8(i.length)
            .u32(i.png.len() as u32)
            .raw(&i.png)
            .into_bytes(),
        None => Writer::new().u32(0).u8(0).u32(0).into_bytes(),
    }
}

/// Captcha cho đăng nhập: như `captcha_body`, thêm `u8 1` ở cuối (docs/rules/register-guard.md#gói-không-tăng-số-giao-thức).
pub(crate) fn login_captcha_body(i: Option<&crate::register_guard::Issued>) -> Vec<u8> {
    let mut body = captcha_body(i);
    body.push(1);
    body
}

/// RegisterGuard (s2c 320): `u8 mã khi đăng ký, u8 mã khi đăng nhập`.
pub(crate) fn guard_body(register: bool, login: bool) -> Vec<u8> {
    vec![u8::from(register), u8::from(login)]
}

/// LoginNotice (s2c 350): `str tiêu đề, str lời` (docs/rules/login-notice.md#gói). Tiêu đề rỗng: game ghi "Thông báo".
pub(crate) fn login_notice_body(title: &str, text: &str) -> Vec<u8> {
    Writer::new().str(title).str(text).into_bytes()
}

/// LoginTicket (s2c 322): `str vé`.
pub(crate) fn ticket_body(ticket: &str) -> Vec<u8> {
    Writer::new().str(ticket).into_bytes()
}

/// LoginToken (s2c 330): `str mã ghi nhớ`; rỗng: máy này không còn mã (docs/rules/remember.md).
pub(crate) fn token_body(token: &str) -> Vec<u8> {
    Writer::new().str(token).into_bytes()
}

pub(crate) fn options_body() -> Vec<u8> {
    let opts = characters::options();
    let mut w = Writer::new().u8(characters::ROWS as u8);
    for (row, choices) in opts.iter().enumerate() {
        let title = crate::text::tr(&characters::OptionRow::ALL[row]);
        w = w.str(&title).u8(choices.len() as u8);
        for c in choices {
            w = w.str(&c.name).u8(c.palette.len() as u8);
            w = c.palette.iter().fold(w, |w, &argb| w.u32(argb));
        }
    }
    w.into_bytes()
}

/// Phần máy ở đuôi Hello (`docs/rules/device.md#mã-máy`): `u8 nền tảng, str tên máy, str hệ điều hành, str mã máy`. Chữ làm
/// sạch như DeviceReport; mã máy sai dạng thành rỗng. `None`: thiếu ô.
pub(crate) fn read_machine(rd: &mut Reader) -> Option<game_storage::LoginDevice> {
    use game_core::device::{self, Platform};
    let platform = rd.u8()?;
    let (model, os, id) = (rd.str()?, rd.str()?, rd.str()?);
    Some(game_storage::LoginDevice {
        platform: Platform::from_id(platform),
        model: device::clean(&model, device::MODEL_LEN),
        os: device::clean(&os, device::OS_LEN),
        id: device::device_id(&id),
    })
}

pub mod client {
    use super::*;

    use super::super::character::client::read_character;

    pub fn hello() -> Vec<u8> {
        hello_as(PROTOCOL_VERSION)
    }

    /// Hello của một bản game cũ hơn (`MIN_PROTOCOL_VERSION..PROTOCOL_VERSION`).
    pub fn hello_as(version: u16) -> Vec<u8> {
        Writer::new().u16(version).into_bytes()
    }

    /// Hello kèm máy như bản game từ 26/12 (`read_machine`).
    pub fn hello_with_machine(platform: u8, model: &str, os: &str, id: &str) -> Vec<u8> {
        Writer::new()
            .u16(PROTOCOL_VERSION)
            .u8(platform)
            .str(model)
            .str(os)
            .str(id)
            .into_bytes()
    }

    pub fn register(f: &RegisterForm) -> Vec<u8> {
        Writer::new()
            .str(&f.username)
            .str(&f.password)
            .str(&f.confirm)
            .str(&f.full_name)
            .str(&f.birth_date)
            .str(&f.email)
            .into_bytes()
    }

    /// Register kèm mã xác nhận.
    pub fn register_captcha(f: &RegisterForm, id: u32, answer: &str) -> Vec<u8> {
        let mut out = register(f);
        out.extend(Writer::new().u32(id).str(answer).into_bytes());
        out
    }

    /// Captcha: `(mã, số ký tự, PNG)`.
    pub fn captcha(payload: &[u8]) -> Option<(u32, u8, Vec<u8>)> {
        let mut rd = Reader::new(payload);
        let (id, len, n) = (rd.u32()?, rd.u8()?, rd.u32()?);
        let png = rd.raw(n as usize)?;
        rd.done().then_some((id, len, png))
    }

    pub fn login(user: &str, pass: &str) -> Vec<u8> {
        Writer::new().str(user).str(pass).into_bytes()
    }

    /// Login kèm mã xác nhận (`id` khác 0) hay vé (`id` 0, `answer` là vé).
    pub fn login_captcha(user: &str, pass: &str, id: u32, answer: &str) -> Vec<u8> {
        Writer::new()
            .str(user)
            .str(pass)
            .u32(id)
            .str(answer)
            .into_bytes()
    }

    /// Captcha cho đăng nhập (có `u8 1` ở cuối): `(mã, số ký tự, PNG)`.
    pub fn captcha_for_login(payload: &[u8]) -> Option<(u32, u8, Vec<u8>)> {
        let (&last, body) = payload.split_last()?;
        (last == 1).then(|| captcha(body)).flatten()
    }

    /// LoginTicket: vé.
    pub fn ticket(payload: &[u8]) -> Option<String> {
        let mut rd = Reader::new(payload);
        let t = rd.str()?;
        rd.done().then_some(t)
    }

    /// LoginToken (c2s 330): tên và mã ghi nhớ máy.
    pub fn login_token(user: &str, token: &str) -> Vec<u8> {
        Writer::new().str(user).str(token).into_bytes()
    }

    /// LoginToken kèm mã xác nhận (`id` khác 0) hay vé (`id` 0, `answer` là vé): cùng bố cục với Login.
    pub fn login_token_captcha(user: &str, token: &str, id: u32, answer: &str) -> Vec<u8> {
        login_captcha(user, token, id, answer)
    }

    /// RememberDevice (c2s 331): mã máy đã băm (rỗng khi không đọc được).
    pub fn remember_device(device_id: &str) -> Vec<u8> {
        Writer::new().str(device_id).into_bytes()
    }

    /// ForgetDevice (c2s 332): tên và mã ghi nhớ cần xoá.
    pub fn forget_device(user: &str, token: &str) -> Vec<u8> {
        login_token(user, token)
    }

    /// LoginNotice (s2c 350): tiêu đề và lời.
    pub fn login_notice(payload: &[u8]) -> Option<(String, String)> {
        let mut rd = Reader::new(payload);
        let title = rd.str()?;
        let text = rd.str()?;
        rd.done().then_some((title, text))
    }

    /// LoginToken (s2c 330): mã ghi nhớ; rỗng là không có.
    pub fn token(payload: &[u8]) -> Option<String> {
        ticket(payload)
    }

    pub fn create(name: &str, appearance: Appearance) -> Vec<u8> {
        appearance
            .iter()
            .fold(Writer::new().str(name), |w, &v| w.u8(v))
            .into_bytes()
    }

    /// `Ok((tên, họ tên))` hoặc `Err(câu báo)`.
    pub fn result(payload: &[u8]) -> Option<Result<(String, String), String>> {
        let mut rd = Reader::new(payload);
        match rd.u8()? {
            1 => Some(Ok((rd.str()?, rd.str()?))),
            0 => Some(Err(rd.str()?)),
            _ => None,
        }
    }

    pub fn create_result(payload: &[u8]) -> Option<Result<Character, String>> {
        let mut rd = Reader::new(payload);
        match rd.u8()? {
            1 => Some(Ok(read_character(&mut rd)?)),
            0 => Some(Err(rd.str()?)),
            _ => None,
        }
    }

    pub fn enter_result(payload: &[u8]) -> Option<bool> {
        match payload {
            [0] => Some(false),
            [1] => Some(true),
            _ => None,
        }
    }

    /// Tiêu đề và các lựa chọn `(tên, bảng màu ARGB)`.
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
                let colors = rd.list_u8(|rd| rd.u32())?;
                choices.push((name, colors));
            }
            out.push((title, choices));
        }
        rd.done().then_some(out)
    }
}
