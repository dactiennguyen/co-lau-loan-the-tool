//! Gói Bạn bè và chat riêng (README.md, bảng giao thức; như `s2c/1196`, `s2c/1199` của game gốc).

use game_core::friends::Friend;

use crate::packets::players::body;
use crate::prelude::*;

/// Friends: `u16 n, n × {u64 mã, str tên, u16 cấp, u8 online}` (như `s2c/1196`).
pub(crate) fn friends_body(list: &[Friend], online: impl Fn(i64) -> bool) -> Vec<u8> {
    let list = &list[..list.len().min(u16::MAX as usize)];
    list.iter()
        .fold(Writer::new().u16(list.len() as u16), |w, f| {
            w.u64(f.id as u64)
                .str(&f.name)
                .u16(f.level)
                .u8(online(f.id) as u8)
        })
        .into_bytes()
}

/// Whisper: `u64 mã người gửi, str tên người gửi, u64 mã người nhận, str tên người nhận, str chữ`
/// (`s2c/1199` của game gốc chỉ có người gửi; thêm người nhận để người gửi cũng hiện được tin của mình).
pub(crate) fn whisper_body(
    from: i64,
    from_name: &str,
    to: i64,
    to_name: &str,
    text: &str,
) -> Arc<[u8]> {
    body(
        Writer::new()
            .u64(from as u64)
            .str(from_name)
            .u64(to as u64)
            .str(to_name)
            .str(text),
    )
}

pub mod client {
    use super::*;

    pub fn friend_id(id: i64) -> Vec<u8> {
        Writer::new().u64(id as u64).into_bytes()
    }

    pub fn whisper(to: i64, text: &str) -> Vec<u8> {
        Writer::new().u64(to as u64).str(text).into_bytes()
    }

    /// Một dòng Friends: `(mã, tên, cấp, online)`.
    pub type Row = (i64, String, u16, bool);

    pub fn friends(payload: &[u8]) -> Option<Vec<Row>> {
        let mut rd = Reader::new(payload);
        let n = rd.u16()?;
        let list = (0..n)
            .map(|_| Some((rd.u64()? as i64, rd.str()?, rd.u16()?, rd.u8()? == 1)))
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some(list)
    }

    /// Whisper: `(mã người gửi, tên người gửi, mã người nhận, tên người nhận, chữ)`.
    pub fn whisper_message(payload: &[u8]) -> Option<(i64, String, i64, String, String)> {
        let mut rd = Reader::new(payload);
        let v = (
            rd.u64()? as i64,
            rd.str()?,
            rd.u64()? as i64,
            rd.str()?,
            rd.str()?,
        );
        rd.done().then_some(v)
    }
}
