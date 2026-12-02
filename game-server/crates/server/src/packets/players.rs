//! Gói nhiều người chơi (README.md, bảng giao thức; `docs/rules/multiplayer.md`).

use game_core::chat::Channel;

use crate::prelude::*;
use crate::presence::PlayerInfo;

impl PlayerInfo {
    pub(crate) fn write(&self, w: Writer) -> Writer {
        let w = w
            .u64(self.id as u64)
            .str(&self.name)
            .u16(self.level)
            .u8(self.element);
        self.appearance
            .iter()
            .fold(w, |w, &v| w.u8(v))
            .u16(self.x)
            .u16(self.y)
            .u8(self.battle as u8)
            .u8(self.state)
            .u8(self.facing)
            .u16(self.pet)
    }
}

pub(crate) fn body(w: Writer) -> Arc<[u8]> {
    w.into_bytes().into()
}

pub(crate) fn leave_body(id: i64) -> Arc<[u8]> {
    body(Writer::new().u64(id as u64))
}

pub(crate) fn chat_body(channel: Channel, from: i64, name: &str, text: &str) -> Arc<[u8]> {
    body(
        Writer::new()
            .u8(channel.code())
            .u64(from as u64)
            .str(name)
            .str(text),
    )
}

pub(crate) fn move_body(id: i64, at: (u16, u16, u8, u8)) -> Arc<[u8]> {
    body(
        Writer::new()
            .u64(id as u64)
            .u16(at.0)
            .u16(at.1)
            .u8(at.2)
            .u8(at.3),
    )
}

pub(crate) fn update_body(id: i64, level: u16, battle: bool, pet: u16) -> Arc<[u8]> {
    body(
        Writer::new()
            .u64(id as u64)
            .u16(level)
            .u8(battle as u8)
            .u16(pet),
    )
}

pub(crate) fn players_body(list: &[PlayerInfo]) -> Vec<u8> {
    list.iter()
        .fold(Writer::new().u16(list.len() as u16), |w, o| o.write(w))
        .into_bytes()
}

pub mod client {
    use super::*;

    pub fn chat(channel: u8, text: &str) -> Vec<u8> {
        Writer::new().u8(channel).str(text).into_bytes()
    }

    /// `map`, `zone` để 0: luôn là bản đồ và khu đang đứng.
    pub fn read_player(rd: &mut Reader) -> Option<PlayerInfo> {
        let (id, name, level, element) = (rd.u64()? as i64, rd.str()?, rd.u16()?, rd.u8()?);
        let mut appearance = [0u8; 6];
        for v in appearance.iter_mut() {
            *v = rd.u8()?;
        }
        Some(PlayerInfo {
            id,
            name,
            level,
            element,
            appearance,
            map: 0,
            zone: 0,
            x: rd.u16()?,
            y: rd.u16()?,
            battle: rd.u8()? == 1,
            state: rd.u8()?,
            facing: rd.u8()?,
            pet: rd.u16()?,
        })
    }

    pub fn players(payload: &[u8]) -> Option<Vec<PlayerInfo>> {
        let mut rd = Reader::new(payload);
        let v = (0..rd.u16()?)
            .map(|_| read_player(&mut rd))
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(v)
    }

    pub fn player_enter(payload: &[u8]) -> Option<PlayerInfo> {
        let mut rd = Reader::new(payload);
        let v = read_player(&mut rd)?;
        rd.done().then_some(v)
    }

    pub fn player_leave(payload: &[u8]) -> Option<i64> {
        let mut rd = Reader::new(payload);
        let v = rd.u64()? as i64;
        rd.done().then_some(v)
    }

    /// PlayerMove: `(mã nhân vật, x, y)`; trạng thái và hướng đọc bằng `player_move_state`.
    pub fn player_move(payload: &[u8]) -> Option<(i64, u16, u16)> {
        player_move_state(payload).map(|(id, x, y, _, _)| (id, x, y))
    }

    /// PlayerMove đủ: `(mã nhân vật, x, y, trạng thái, hướng)`.
    pub fn player_move_state(payload: &[u8]) -> Option<(i64, u16, u16, u8, u8)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u64()? as i64, rd.u16()?, rd.u16()?, rd.u8()?, rd.u8()?);
        rd.done().then_some(v)
    }

    /// PlayerUpdate: `(mã nhân vật, cấp, đang trong trận, mã hình thú cưng)`.
    pub fn player_update(payload: &[u8]) -> Option<(i64, u16, bool, u16)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u64()? as i64, rd.u16()?, rd.u8()? == 1, rd.u16()?);
        rd.done().then_some(v)
    }

    /// Chat server gửi: `(kênh 0 bản đồ / 1 thế giới / 2 server, mã người gửi (0 là server), tên, nội dung)`.
    pub fn chat_message(payload: &[u8]) -> Option<(u8, i64, String, String)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u8()?, rd.u64()? as i64, rd.str()?, rd.str()?);
        rd.done().then_some(v)
    }

    pub fn kicked(payload: &[u8]) -> Option<String> {
        let mut rd = Reader::new(payload);
        let v = rd.str()?;
        rd.done().then_some(v)
    }
}
