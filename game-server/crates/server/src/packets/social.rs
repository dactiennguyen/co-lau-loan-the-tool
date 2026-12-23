//! Gói Xem thông tin, Chặn chat, Báo cáo (README.md, bảng giao thức; `docs/rules/social.md`; như `s2c/9` byte 0x6b,
//! `s2c/1284`, `s2c/1285` của game gốc).

use game_core::gear;
use game_core::social::{BlockOp, Blocked, InfoFrom};

use crate::packets::character::{character, equipment_body};
use crate::packets::gear::bonus_body;
use crate::packets::players::write_look;
use crate::prelude::*;

/// PlayerInfo khi không có người đó trong game: `u64 mã, u8 0`.
pub(crate) fn info_missing_body(id: i64) -> Vec<u8> {
    Writer::new().u64(id as u64).u8(0).into_bytes()
}

/// PlayerInfo: `u64 mã, u8 1`, nhân vật (`str tên, u8 hệ, u16 cấp, 6 × u8 ngoại hình`), `u32 máu, u32 máu tối đa,
/// u64 kinh nghiệm, u64 kinh nghiệm lên cấp`, `4 × u32 tiềm năng gốc, 4 × u32 phần đồ cộng` (Cường Lực, Thân Pháp, Nội
/// Lực, Thể Lực), `u32 tấn công, u32 phòng thủ, u32 chính xác, u32 né tránh, u32 chí mạng`, đuôi đồ của PlayerInfo
/// (thú cưng, hình đồ mặc, Ẩn Nón), rồi đồ đang mặc như Equipment, độ bền đồ đang mặc ([`worn_durability`]) và thưởng
/// đúng hệ, bộ cùng hệ của đồ đang mặc ([`worn_bonus`]), rồi `u32 danh vọng` (giao thức 13; danh hiệu ở đuôi đồ,
/// docs/rules/arena.md#danh-vọng). `now`: đồng hồ của `Shared` (ms Unix), xét hạn danh hiệu. Người đang Ẩn Chỉ Số: máu, tiềm năng,
/// các chỉ số và danh vọng là 0, số thật không rời server (docs/rules/social.md#ẩn-chỉ-số).
pub(crate) fn info_body(cat: &Catalog, p: &Player, now: u64) -> Vec<u8> {
    let c = &p.character;
    let st = stats::of(cat, p);
    let base = stats::base_potentials(cat, p);
    let shown = |v: u32| if c.hide_stats { 0 } else { v };
    let w = character(Writer::new().u64(c.id as u64).u8(1), c)
        .u32(shown(c.hp.min(st.max_hp)))
        .u32(shown(st.max_hp))
        .u64(c.exp)
        .u64(cat.exp_to_next(c.level));
    let w = base.iter().fold(w, |w, &v| w.u32(shown(v)));
    let w = st
        .potentials
        .iter()
        .zip(base)
        .fold(w, |w, (&all, b)| w.u32(shown(all.saturating_sub(b))))
        .u32(shown(st.attack))
        .u32(shown(st.defense))
        .u32(shown(st.accuracy))
        .u32(shown(st.evasion))
        .u32(shown(st.crit));
    let mut out = write_look(w, &items::look_of(cat, p, now)).into_bytes();
    out.extend(equipment_body(cat, p));
    out.extend(worn_durability(cat, p));
    out.extend(worn_bonus(cat, p));
    out.extend(shown(c.fame).to_be_bytes());
    out
}

/// Thưởng đúng hệ và bộ cùng hệ của đồ đang mặc (dòng xanh của bảng chi tiết món, như `s2c/9` 0x6b của game gốc: món
/// của người được xem có "Đúng hệ nhân vật", "Bộ cùng hệ (n/k)"): `u8 n, n ×` bố cục GearBonus (152) với nơi 0, chỉ món
/// có dòng nào đó. Tính theo hệ và đồ mặc của người được xem.
fn worn_bonus(cat: &Catalog, p: &Player) -> Vec<u8> {
    let rows: Vec<Vec<u8>> = p
        .equipment
        .iter()
        .filter_map(|e| gear::detail(cat, p, gear::WORN, e.slot).ok())
        .map(|d| gear::bonus(cat, p, &d))
        .filter(|b| b.match_percent > 0 || !b.tiers.is_empty())
        .map(|b| bonus_body(&b))
        .collect();
    let mut out = vec![rows.len() as u8];
    rows.iter().for_each(|r| out.extend(r));
    out
}

/// Độ bền đồ đang mặc của PlayerInfo: `u8 n, n × {u8 ô, u32 độ bền, u32 độ bền tối đa}`, chỉ món có độ bền tối đa > 0
/// (như `s2c/9` 0x6b của game gốc: bản ghi món có độ bền).
fn worn_durability(cat: &Catalog, p: &Player) -> Vec<u8> {
    let rows: Vec<(u8, u32, u32)> = p
        .equipment
        .iter()
        .filter_map(|e| {
            let max = cat.max_durability(e.item_id);
            (max > 0).then_some((e.slot, e.durability, max))
        })
        .collect();
    rows.iter()
        .fold(Writer::new().u8(rows.len() as u8), |w, &(slot, d, max)| {
            w.u8(slot).u32(d).u32(max)
        })
        .into_bytes()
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
    use crate::packets::gear::client::read_stat_lines;

    /// Xem thông tin từ menu người chơi trên bản đồ.
    pub fn player_info(id: i64) -> Vec<u8> {
        player_info_from(id, InfoFrom::Map)
    }

    pub fn player_info_from(id: i64, from: InfoFrom) -> Vec<u8> {
        Writer::new().u64(id as u64).u8(from.code()).into_bytes()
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
    /// đang mặc, độ bền `(ô, độ bền, tối đa)`. Gói báo không có người đó: [`player_found`].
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
        pub durability: Vec<(u8, u32, u32)>,
        /// Thưởng đồ đang mặc `(ô, % đúng hệ, đúng hệ đang cộng, số bậc bộ)`.
        pub bonus: Vec<(u8, u16, bool, u8)>,
        /// Danh hiệu còn hạn (đuôi đồ) và danh vọng (giao thức 13).
        pub title: u16,
        pub fame: u32,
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
        // Đuôi đồ: u16 thú, 5 × i32 hình, u8 cường hoá, i8 hệ, u8 Ẩn Nón, u16 danh hiệu.
        rd.u16()?;
        for _ in 0..5 {
            rd.u32()?;
        }
        for _ in 0..3 {
            rd.u8()?;
        }
        let title = rd.u16()?;
        let items = rd.list_u8(|rd| {
            let (slot, _item, _name) = (rd.u8()?, rd.u32()?, rd.str()?);
            for _ in 0..4 {
                rd.u8()?;
            }
            read_stat_lines(rd)?;
            Some(slot)
        })?;
        let worn = items.len() as u8;
        let durability = rd.list_u8(|rd| Some((rd.u8()?, rd.u32()?, rd.u32()?)))?;
        let bonus = rd.list_u8(|rd| {
            let (_place, slot, _element) = (rd.u8()?, rd.u8()?, rd.u8()?);
            let (percent, active) = (rd.u16()?, rd.u8()? == 1);
            // Bậc thấp nhất (u8 số món, u16 %, u16 %, u8 số món cùng hệ), u8 bộ đang chạy.
            rd.u8()?;
            rd.u16()?;
            rd.u16()?;
            rd.u8()?;
            rd.u8()?;
            let tiers = rd.list_u8(|rd| {
                rd.u8()?;
                rd.u16()?;
                rd.u16()?;
                rd.u8()
            })?;
            rd.u8()?;
            Some((slot, percent, active, tiers.len() as u8))
        })?;
        let fame = rd.u32()?;
        if !rd.done() {
            return None;
        }
        Some(Info {
            id,
            name,
            level,
            max_hp,
            base,
            gear,
            attack,
            worn,
            durability,
            bonus,
            title,
            fame,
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

#[cfg(test)]
mod tests {
    use super::*;
    use crate::packets::snapshots::player;

    #[test]
    fn a_hidden_sheet_keeps_the_layout_without_the_numbers() {
        let cat = Catalog::sample();
        let mut p = player(&cat);
        p.character.fame = 1234;
        let open = info_body(&cat, &p, 0);
        let shown = client::player_info_of(&open).unwrap();
        p.character.hide_stats = true;
        let body = info_body(&cat, &p, 0);
        assert_eq!(body.len(), open.len(), "client cũ đọc tới đúng byte cuối");
        let hidden = client::player_info_of(&body).unwrap();
        let blank = client::Info {
            max_hp: 0,
            base: [0; 4],
            gear: [0; 4],
            attack: 0,
            fame: 0,
            ..shown
        };
        assert_eq!(hidden, blank, "đồ đang mặc, độ bền, danh hiệu vẫn gửi");
        // Từ máu tới chí mạng chỉ còn kinh nghiệm khác 0: không sót số nào mà `Info` không đọc.
        let at = 9 + 2 + p.character.name.len() + 3 + 6;
        let exp = at + 8..at + 24;
        assert!((at..at + 24 + 13 * 4).all(|i| exp.contains(&i) || body[i] == 0));
    }

    #[test]
    fn info_carries_worn_durability() {
        let cat = Catalog::sample();
        let mut p = player(&cat);
        let info = client::player_info_of(&info_body(&cat, &p, 0)).unwrap();
        let max = cat.max_durability(3);
        assert!(max > 0);
        assert_eq!((info.worn, info.durability), (1, vec![(0, 55, max)]));
        p.equipment[0].item_id = 1;
        let info = client::player_info_of(&info_body(&cat, &p, 0)).unwrap();
        assert_eq!(
            info.durability,
            vec![],
            "món không có độ bền thì không có dòng"
        );
    }
}
