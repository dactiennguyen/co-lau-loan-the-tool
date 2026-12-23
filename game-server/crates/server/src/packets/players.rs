//! Gói nhiều người chơi (README.md, bảng giao thức; `docs/rules/multiplayer.md`).

use game_core::chat::Channel;

use crate::prelude::*;
use game_core::items::Look;

use crate::presence::{Hp, PlayerInfo};

impl PlayerInfo {
    pub(crate) fn write(&self, w: Writer) -> Writer {
        let w = w
            .u64(self.id as u64)
            .str(&self.name)
            .u16(self.level)
            .u8(self.element);
        let w = self
            .appearance
            .iter()
            .fold(w, |w, &v| w.u8(v))
            .u16(self.x)
            .u16(self.y)
            .u8(self.battle as u8)
            .u8(self.state)
            .u8(self.facing);
        write_look(write_hp(w, self.hp), &self.look)
    }
}

/// Máu trong khối người chơi và PlayerHp: `u32 máu, u32 máu tối đa` (giao thức 16, docs/rules/multiplayer.md#máu-người-khác-thấy).
fn write_hp(w: Writer, hp: Hp) -> Writer {
    w.u32(hp.now).u32(hp.max)
}

/// Đuôi của PlayerInfo và PlayerLook: `u16 thú cưng, i32 nón, i32 áo, i32 vũ khí, i32 cánh, i32 hào quang,
/// u8 cường hoá vũ khí, i8 hệ vũ khí, u8 Ẩn Nón, u16 danh hiệu` (danh hiệu từ giao thức 13: mã vật phẩm danh hiệu còn hạn,
/// 0 = không có; docs/rules/arena.md#danh-hiệu).
pub(crate) fn write_look(w: Writer, l: &Look) -> Writer {
    w.u16(l.pet)
        .u32(l.hat as u32)
        .u32(l.clothing as u32)
        .u32(l.weapon as u32)
        .u32(l.wing as u32)
        .u32(l.aura as u32)
        .u8(l.weapon_plus)
        .u8(l.weapon_element as u8)
        .u8(l.hide_hat as u8)
        .u16(l.title)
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

pub(crate) fn update_body(id: i64, level: u16, battle: bool) -> Arc<[u8]> {
    body(Writer::new().u64(id as u64).u16(level).u8(battle as u8))
}

pub(crate) fn player_hp_body(id: i64, hp: Hp) -> Arc<[u8]> {
    body(write_hp(Writer::new().u64(id as u64), hp))
}

pub(crate) fn look_body(id: i64, look: &Look) -> Arc<[u8]> {
    body(write_look(Writer::new().u64(id as u64), look))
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
            camp: 0,
            x: rd.u16()?,
            y: rd.u16()?,
            battle: rd.u8()? == 1,
            state: rd.u8()?,
            facing: rd.u8()?,
            hp: read_hp(rd)?,
            look: read_look(rd)?,
        })
    }

    fn read_hp(rd: &mut Reader) -> Option<Hp> {
        Some(Hp {
            now: rd.u32()?,
            max: rd.u32()?,
        })
    }

    fn read_look(rd: &mut Reader) -> Option<Look> {
        Some(Look {
            pet: rd.u16()?,
            hat: rd.u32()? as i32,
            clothing: rd.u32()? as i32,
            weapon: rd.u32()? as i32,
            wing: rd.u32()? as i32,
            aura: rd.u32()? as i32,
            weapon_plus: rd.u8()?,
            weapon_element: rd.u8()? as i8,
            hide_hat: rd.u8()? == 1,
            title: rd.u16()?,
        })
    }

    pub fn players(payload: &[u8]) -> Option<Vec<PlayerInfo>> {
        let mut rd = Reader::new(payload);
        let v = rd.list_u16(|rd| read_player(rd))?;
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

    /// PlayerUpdate: `(mã nhân vật, cấp, đang trong trận)`.
    pub fn player_update(payload: &[u8]) -> Option<(i64, u16, bool)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u64()? as i64, rd.u16()?, rd.u8()? == 1);
        rd.done().then_some(v)
    }

    /// PlayerHp: `(mã nhân vật, máu)`.
    pub fn player_hp(payload: &[u8]) -> Option<(i64, Hp)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u64()? as i64, read_hp(&mut rd)?);
        rd.done().then_some(v)
    }

    /// PlayerLook: `(mã nhân vật, thú cưng và đồ đang mặc)`.
    pub fn player_look(payload: &[u8]) -> Option<(i64, Look)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u64()? as i64, read_look(&mut rd)?);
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
