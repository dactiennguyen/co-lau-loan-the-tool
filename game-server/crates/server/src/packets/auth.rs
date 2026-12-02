//! Gói trước khi vào game (README.md, bảng giao thức).

use crate::accounts::AuthResult;
use crate::prelude::*;

pub(crate) fn welcome_body() -> Vec<u8> {
    Writer::new()
        .u16(PROTOCOL_VERSION)
        .str(SERVER_NAME)
        .into_bytes()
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

pub(crate) fn options_body() -> Vec<u8> {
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

pub mod client {
    use super::*;

    use super::super::character::client::read_character;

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
            .str(&f.email)
            .into_bytes()
    }

    pub fn login(user: &str, pass: &str) -> Vec<u8> {
        Writer::new().str(user).str(pass).into_bytes()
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
                let colors = (0..rd.u8()?)
                    .map(|_| rd.u32())
                    .collect::<Option<Vec<_>>>()?;
                choices.push((name, colors));
            }
            out.push((title, choices));
        }
        rd.done().then_some(out)
    }
}
