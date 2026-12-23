//! Gói Đổi tên, Ngoại hình (docs/rules/profile.md#gói) [project đặt]: Profile (c2s 340), ProfileInfo (s2c 340), ProfileDone
//! (s2c 341).

use game_core::model::Appearance;
use game_core::profile::{Action, ProfileRules};

use crate::prelude::*;

/// Việc của gói Profile đã đọc.
#[derive(Debug, Clone, PartialEq, Eq)]
pub(crate) enum Request {
    Info,
    Rename(String),
    /// Khuôn mặt, kiểu tóc, màu da, màu tóc (`profile::LOOK_ROWS`).
    Look([u8; 4]),
}

/// Profile (c2s); `None` khi sai bố cục (việc lạ, thiếu hay thừa byte).
pub(crate) fn read(payload: &[u8]) -> Option<Request> {
    let mut rd = Reader::new(payload);
    let req = match Action::from_id(rd.u8()?)? {
        Action::Info => Request::Info,
        Action::Rename => Request::Rename(rd.str()?),
        Action::Look => Request::Look([rd.u8()?, rd.u8()?, rd.u8()?, rd.u8()?]),
    };
    rd.done().then_some(req)
}

/// ProfileInfo: `u8 đổi tên bật, u8 tiền, u32 giá, u8 ngoại hình bật, u8 tiền, u32 giá` (tiền: 0 Xu, 1 Xu khóa, 2 Kim).
pub(crate) fn info_body(r: &ProfileRules) -> Vec<u8> {
    Writer::new()
        .u8(r.rename_enabled as u8)
        .u8(r.rename_currency() as u8)
        .u32(r.rename_price)
        .u8(r.look_enabled as u8)
        .u8(r.look_currency() as u8)
        .u32(r.look_price)
        .into_bytes()
}

/// ProfileDone: `u8 việc, str tên, u8×6 lựa chọn`.
pub(crate) fn done_body(action: Action, name: &str, appearance: &Appearance) -> Vec<u8> {
    appearance
        .iter()
        .fold(Writer::new().u8(action.id()).str(name), |w, &v| w.u8(v))
        .into_bytes()
}

pub mod client {
    use super::*;

    pub fn ask() -> Vec<u8> {
        Writer::new().u8(Action::Info.id()).into_bytes()
    }

    pub fn rename(name: &str) -> Vec<u8> {
        Writer::new().u8(Action::Rename.id()).str(name).into_bytes()
    }

    /// Khuôn mặt, kiểu tóc, màu da, màu tóc.
    pub fn look(face: u8, hair: u8, skin: u8, hair_colour: u8) -> Vec<u8> {
        Writer::new()
            .u8(Action::Look.id())
            .u8(face)
            .u8(hair)
            .u8(skin)
            .u8(hair_colour)
            .into_bytes()
    }

    #[derive(Debug, Clone, Copy, PartialEq, Eq)]
    pub struct Info {
        pub rename_on: bool,
        /// Số của `wallet::Currency` (0 Xu, 1 Xu khóa, 2 Kim).
        pub rename_currency: u8,
        pub rename_price: u32,
        pub look_on: bool,
        pub look_currency: u8,
        pub look_price: u32,
    }

    /// ProfileInfo đã đọc.
    pub fn info(payload: &[u8]) -> Option<Info> {
        let mut rd = Reader::new(payload);
        let info = Info {
            rename_on: rd.flag()?,
            rename_currency: rd.u8()?,
            rename_price: rd.u32()?,
            look_on: rd.flag()?,
            look_currency: rd.u8()?,
            look_price: rd.u32()?,
        };
        rd.done().then_some(info)
    }

    /// ProfileDone đã đọc: việc (1, 2), tên, khối lựa chọn.
    pub fn done(payload: &[u8]) -> Option<(u8, String, Appearance)> {
        let mut rd = Reader::new(payload);
        let action = rd.u8()?;
        let name = rd.str()?;
        let mut a = [0u8; 6];
        for v in &mut a {
            *v = rd.u8()?;
        }
        rd.done().then_some((action, name, a))
    }
}
