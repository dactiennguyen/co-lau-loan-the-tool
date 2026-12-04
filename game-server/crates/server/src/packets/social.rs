//! Gói Xem thông tin, Chặn chat, Báo cáo (README.md, bảng giao thức; `docs/rules/social.md`; như `s2c/9` byte 0x6b,
//! `s2c/1284`, `s2c/1285` của game gốc).

use game_core::social::{BlockOp, Blocked};

use crate::packets::character::{character, equipment_body};
use crate::packets::players::write_look;
use crate::prelude::*;

/// PlayerInfo khi không có người đó trong game: `u64 mã, u8 0`.
pub(crate) fn info_missing_body(id: i64) -> Vec<u8> {
    Writer::new().u64(id as u64).u8(0).into_bytes()
}

/// PlayerInfo: `u64 mã, u8 1`, nhân vật (`str tên, u8 hệ, u16 cấp, 6 × u8 ngoại hình`), `u32 máu, u32 máu tối đa,
/// u64 kinh nghiệm, u64 kinh nghiệm lên cấp`, `4 × u32 tiềm năng gốc, 4 × u32 phần đồ cộng` (Cường Lực, Thân Pháp, Nội
/// Lực, Thể Lực), `u32 tấn công, u32 phòng thủ, u32 chính xác, u32 né tránh, u32 chí mạng`, đuôi đồ của PlayerInfo
/// (thú cưng, hình đồ mặc, Ẩn Nón), rồi đồ đang mặc như Equipment.
pub(crate) fn info_body(cat: &Catalog, p: &Player) -> Vec<u8> {
    let c = &p.character;
    let st = stats::of(cat, p);
    let base = stats::base_potentials(cat, p);
    let w = character(Writer::new().u64(c.id as u64).u8(1), c)
        .u32(c.hp.min(st.max_hp))
        .u32(st.max_hp)
        .u64(c.exp)
        .u64(cat.exp_to_next(c.level));
    let w = base.iter().fold(w, |w, &v| w.u32(v));
    let w = st
        .potentials
        .iter()
        .zip(base)
        .fold(w, |w, (&all, b)| w.u32(all.saturating_sub(b)))
        .u32(st.attack)
        .u32(st.defense)
        .u32(st.accuracy)
        .u32(st.evasion)
        .u32(st.crit);
    let mut out = write_look(w, &items::look_of(cat, p)).into_bytes();
    out.extend(equipment_body(cat, p));
    out
}

/// ChatBlocks: `u8 lệnh, u8 kết quả (0 được), str lời, u16 n, n × {u64 mã, str tên}` (như `s2c/1284`).
pub(crate) fn blocks_body(op: BlockOp, ok: bool, text: &str, list: &[Blocked]) -> Vec<u8> {
    let list = &list[..list.len().min(u16::MAX as usize)];
    list.iter()
        .fold(
            Writer::new()
                .u8(op.code())
                .u8(!ok as u8)
                .str(text)
                .u16(list.len() as u16),
            |w, b| w.u64(b.id as u64).str(&b.name),
        )
        .into_bytes()
}

/// ReportResult: `u8 kết quả (0 được), str lời` (như `s2c/1285`).
pub(crate) fn report_body(ok: bool, text: &str) -> Vec<u8> {
    Writer::new().u8(!ok as u8).str(text).into_bytes()
}

pub mod client {
    use super::*;

    pub fn player_info(id: i64) -> Vec<u8> {
        Writer::new().u64(id as u64).into_bytes()
    }

    pub fn block_list() -> Vec<u8> {
        vec![BlockOp::List.code()]
    }

    pub fn block(id: i64) -> Vec<u8> {
        Writer::new()
            .u8(BlockOp::Block.code())
            .u64(id as u64)
            .into_bytes()
    }

    pub fn unblock(id: i64) -> Vec<u8> {
        Writer::new()
            .u8(BlockOp::Unblock.code())
            .u64(id as u64)
            .into_bytes()
    }

    pub fn report(id: i64, reason: u8) -> Vec<u8> {
        Writer::new().u64(id as u64).u8(reason).into_bytes()
    }

    /// Các trường của PlayerInfo mà test cần: mã, tên, cấp, máu tối đa, tiềm năng gốc, phần đồ cộng, tấn công, số món
    /// đang mặc. Gói báo không có người đó: [`player_found`].
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct Info {
        pub id: i64,
        pub name: String,
        pub level: u16,
        pub max_hp: u32,
        pub base: [u32; 4],
        pub gear: [u32; 4],
        pub attack: u32,
        pub worn: u8,
    }

    /// `(mã, có)` của PlayerInfo.
    pub fn player_found(payload: &[u8]) -> Option<(i64, bool)> {
        let mut rd = Reader::new(payload);
        Some((rd.u64()? as i64, rd.u8()? == 1))
    }

    pub fn player_info_of(payload: &[u8]) -> Option<Info> {
        let mut rd = Reader::new(payload);
        let id = rd.u64()? as i64;
        if rd.u8()? != 1 {
            return None;
        }
        let name = rd.str()?;
        let _element = rd.u8()?;
        let level = rd.u16()?;
        for _ in 0..6 {
            rd.u8()?;
        }
        let _hp = rd.u32()?;
        let max_hp = rd.u32()?;
        let (_exp, _next) = (rd.u64()?, rd.u64()?);
        let base = [rd.u32()?, rd.u32()?, rd.u32()?, rd.u32()?];
        let gear = [rd.u32()?, rd.u32()?, rd.u32()?, rd.u32()?];
        let attack = rd.u32()?;
        for _ in 0..4 {
            rd.u32()?;
        }
        // Đuôi đồ: u16 thú, 5 × i32 hình, u8 cường hoá, i8 hệ, u8 Ẩn Nón.
        rd.u16()?;
        for _ in 0..5 {
            rd.u32()?;
        }
        for _ in 0..3 {
            rd.u8()?;
        }
        let worn = rd.u8()?;
        Some(Info {
            id,
            name,
            level,
            max_hp,
            base,
            gear,
            attack,
            worn,
        })
    }

    /// ChatBlocks: `(lệnh, được, lời, [(mã, tên)])`.
    pub type Blocks = (u8, bool, String, Vec<(i64, String)>);

    pub fn blocks(payload: &[u8]) -> Option<Blocks> {
        let mut rd = Reader::new(payload);
        let (op, ok, text) = (rd.u8()?, rd.u8()? == 0, rd.str()?);
        let n = rd.u16()?;
        let list = (0..n)
            .map(|_| Some((rd.u64()? as i64, rd.str()?)))
            .collect::<Option<Vec<_>>>()?;
        rd.done().then_some((op, ok, text, list))
    }

    /// ReportResult: `(được, lời)`.
    pub fn report_result(payload: &[u8]) -> Option<(bool, String)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u8()? == 0, rd.str()?);
        rd.done().then_some(v)
    }
}
