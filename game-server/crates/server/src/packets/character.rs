//! Gói của nhân vật (README.md, bảng giao thức).

use crate::packets::gear::stat_lines;
use crate::prelude::*;
use game_core::items::Grant;
use game_core::model::Term;

pub(crate) fn character(w: Writer, c: &Character) -> Writer {
    let w = w.str(&c.name).u8(c.element).u16(c.level);
    c.appearance.iter().fold(w, |w, &v| w.u8(v))
}

/// SelfId (s2c 34): `u64 ID nhân vật` = `characters::code(mã)` (docs/rules/characters.md#id-nhân-vật).
pub(crate) fn self_id_body(id: i64) -> Vec<u8> {
    Writer::new()
        .u64(game_core::characters::code(id))
        .into_bytes()
}

/// StatsHidden (s2c 36): `u64 mã nhân vật, u8 ẩn` (docs/rules/social.md#ẩn-chỉ-số).
pub(crate) fn stats_hidden_body(id: i64, hidden: bool) -> Vec<u8> {
    Writer::new().u64(id as u64).u8(hidden as u8).into_bytes()
}

/// CharacterInfo; đuôi giao thức 13: `u32 danh vọng, u16 danh hiệu còn hạn (0 = không), u64 hạn (ms Unix, 0 khi không có)`
/// (docs/rules/arena.md#danh-hiệu); `now` là đồng hồ của `Shared` (ms Unix) để xét hạn danh hiệu. Đuôi giao thức 15:
/// `u64 điểm thanh vàng, u64 mức đầy` (docs/rules/gold-bar.md#gói-tin).
pub(crate) fn info_body(cat: &Catalog, p: &Player, now: u64) -> Vec<u8> {
    let c = &p.character;
    let title = game_core::titles::active(c, now);
    let st = stats::of(cat, p);
    let w = character(Writer::new(), c)
        .u64(c.exp)
        .u64(cat.exp_to_next(c.level))
        .u32(c.hp)
        .u32(st.max_hp)
        .u64(c.xu)
        .u16(c.map)
        .u16(c.x)
        .u16(c.y)
        .u32(c.points);
    let w = c.alloc.iter().fold(w, |w, &v| w.u16(v)).u32(c.skill_points);
    st.potentials
        .iter()
        .fold(w, |w, &v| w.u32(v))
        .u32(st.attack)
        .u32(st.defense)
        .u32(st.accuracy)
        .u32(st.evasion)
        .u32(st.crit)
        .u64(c.kim)
        .u8(items::aura(cat, &p.equipment) as u8)
        .u8(c.hide_hat as u8)
        .u32(c.fame)
        .u16(u16::try_from(title).unwrap_or(0))
        .u64(if title != 0 { c.title_until } else { 0 })
        .u64(c.gold_bar)
        .u64(cat.gold_bar.cap)
        .into_bytes()
}

pub(crate) fn traits(w: Writer, locked: bool, plus: u8, element: u8, quality: u8) -> Writer {
    w.u8(locked as u8).u8(plus).u8(element).u8(quality)
}

/// Thuộc tính món rồi đuôi đá và chỉ số món ([`stat_lines`]): đuôi chung của bản ghi món trong Bag, BagSlots, Equipment,
/// SmithQuote, SmithResult.
pub(crate) fn traits_and_stats(cat: &Catalog, w: Writer, g: &Grant) -> Writer {
    let w = traits(w, g.locked, g.plus, g.element, g.quality);
    stat_lines(cat, w, g.item_id, g.roll, g.quality, g.plus, &g.gems)
}

pub(crate) fn equipment_body(cat: &Catalog, p: &Player) -> Vec<u8> {
    p.equipment
        .iter()
        .fold(Writer::new().u8(p.equipment.len() as u8), |w, e| {
            let w = w.u8(e.slot).u32(e.item_id).str(&cat.item_name(e.item_id));
            let w = traits(w, e.locked, e.plus, e.element, e.quality);
            stat_lines(cat, w, e.item_id, e.roll, e.quality, e.plus, &e.gems)
        })
        .into_bytes()
}

pub(crate) fn skills_body(cat: &Catalog, p: &Player) -> Vec<u8> {
    let mine: Vec<_> = cat
        .skills
        .iter()
        .filter(|k| k.fits(p.character.element))
        .collect();
    let mut w = Writer::new().u16(mine.len() as u16);
    for k in mine {
        let lv = p
            .skills
            .iter()
            .find(|s| s.skill_id == k.id)
            .map_or(0, |s| s.level);
        let at = lv.max(1);
        let next = (lv < k.max_level).then_some(lv + 1);
        w = w
            .u32(k.id)
            .str(&k.name)
            .u32(k.requires.unwrap_or(0))
            .u8(lv)
            .u8(k.max_level)
            .u16(next.map_or(0, |n| k.level.at(n)))
            .u8(next.map_or(0, |n| k.points.at(n).min(u8::MAX as u32) as u8))
            .u32(k.mp.at(at))
            .u32(k.damage.at(at))
            .u8(k.usable() as u8)
            .str(&k.describe(at))
            .str(&next.map_or(String::new(), |n| k.describe(n)));
    }
    w.into_bytes()
}

/// `cap`: sức chứa túi của nhân vật (`items::capacity`), 42…90.
pub(crate) fn bag_body(cat: &Catalog, cap: u8, bag: &[BagItem]) -> Vec<u8> {
    let w = Writer::new().u8(cap).u8(bag.len() as u8);
    bag.iter()
        .fold(w, |w, it| bag_item(cat, w.u8(it.slot), it))
        .into_bytes()
}

pub(crate) fn bag_item(cat: &Catalog, w: Writer, it: &BagItem) -> Writer {
    let w = w
        .u32(it.item_id)
        .str(&cat.item_name(it.item_id))
        .u16(it.qty);
    let w = traits(w, it.locked, it.plus, it.element, it.quality);
    stat_lines(cat, w, it.item_id, it.roll, it.quality, it.plus, &it.gems)
}

/// Đổi tới bấy nhiêu ô thì gửi BagSlots, nhiều hơn thì gửi lại cả túi.
pub(crate) const BAG_SLOTS_MAX: usize = 8;

pub(crate) fn bag_slots_body(cat: &Catalog, slots: &[(u8, Option<BagItem>)]) -> Vec<u8> {
    slots
        .iter()
        .fold(Writer::new().u8(slots.len() as u8), |w, (slot, it)| {
            let w = w.u8(*slot);
            match it {
                Some(it) => bag_item(cat, w.u8(1), it),
                None => w.u8(0),
            }
        })
        .into_bytes()
}

/// Như `"ef7"` (tỉ lệ 200000) trong đuôi `s2c/9` của game gốc; giờ trôi cả lúc offline.
pub(crate) fn effects_body(c: &Character, now: u64) -> Vec<u8> {
    timed_effects_body(
        inventory::exp_x2_left(c, now),
        inventory::exp_lock_left(c, now),
    )
}

/// Loại hiệu ứng trong gói Effects (README, opcode 40). Client cũ bỏ qua loại chưa biết.
const EFFECT_X2_EXP: u8 = 1;
pub(crate) const EFFECT_EXP_LOCK: u8 = 2;

/// Danh sách Effects khi x2 EXP còn `x2` ms và khoá EXP (Ẩn Binh Phù) còn `lock` ms; 0 là không có mục đó (hết giờ giữa
/// phiên: `handlers::effects`).
pub(crate) fn timed_effects_body(x2: u64, lock: u64) -> Vec<u8> {
    let rows: Vec<(u8, u16, u64)> = [
        (EFFECT_X2_EXP, (inventory::EXP_X2 * 100) as u16, x2),
        (EFFECT_EXP_LOCK, 0, lock),
    ]
    .into_iter()
    .filter(|&(_, _, left)| left > 0)
    .collect();
    rows.iter()
        .fold(
            Writer::new().u8(rows.len() as u8),
            |w, &(kind, percent, left)| w.u8(kind).u16(percent).u64(left),
        )
        .into_bytes()
}

/// Như `s2c/36` của game gốc, thêm độ bền tối đa.
pub(crate) fn durability_body(cat: &Catalog, p: &Player) -> Vec<u8> {
    let rows: Vec<(u8, u8, u32, u32)> = p
        .equipment
        .iter()
        .map(|e| (0, e.slot, e.item_id, e.durability))
        .chain(p.bag.iter().map(|b| (1, b.slot, b.item_id, b.durability)))
        .filter_map(|(place, slot, item, d)| {
            let max = cat.max_durability(item);
            (max > 0).then_some((place, slot, d, max))
        })
        .collect();
    rows.iter()
        .fold(
            Writer::new().u8(rows.len() as u8),
            |w, &(place, slot, d, max)| w.u8(place).u8(slot).u32(d).u32(max),
        )
        .into_bytes()
}

/// Costume (s2c 35): Ẩn Cải Trang và hạn của từng cải trang có hạn (docs/rules/items.md#hạn-cải-trang).
pub(crate) fn costume_body(p: &Player) -> Vec<u8> {
    let rows: Vec<(u8, u8, u8, u64)> = p
        .equipment
        .iter()
        .map(|e| (0, e.slot, e.term))
        .chain(p.bag.iter().map(|b| (1, b.slot, b.term)))
        .filter_map(|(place, slot, term)| {
            let (state, value) = match term {
                Term::Forever => return None,
                Term::Ended => (0, 0),
                Term::Days(n) => (1, n as u64),
                Term::Until(at) => (2, at),
            };
            Some((place, slot, state, value))
        })
        .collect();
    let head = Writer::new()
        .u8(p.character.hide_costume as u8)
        .u8(rows.len() as u8);
    rows.iter()
        .fold(head, |w, &(place, slot, state, value)| {
            w.u8(place).u8(slot).u8(state).u64(value)
        })
        .into_bytes()
}

pub mod client {
    use super::*;
    use crate::packets::gear::client::{read_gem_tail, read_lines};

    /// Các trường không có trong khối để 0 hoặc trống.
    pub(crate) fn read_character(rd: &mut Reader) -> Option<Character> {
        let name = rd.str()?;
        let element = rd.u8()?;
        let level = rd.u16()?;
        let mut appearance = [0u8; 6];
        for v in appearance.iter_mut() {
            *v = rd.u8()?;
        }
        Some(Character {
            name,
            element,
            level,
            appearance,
            ..Default::default()
        })
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct Info {
        pub character: Character,
        pub exp_to_next: u64,
        pub max_hp: u32,
        /// Cường Lực, Thân Pháp, Nội Lực, Thể Lực.
        pub potentials: [u32; 4],
        pub attack: u32,
        pub defense: u32,
        pub accuracy: u32,
        pub evasion: u32,
        pub crit: u32,
        /// Loại hào quang 0..=4 (`items::aura`).
        pub aura: u8,
        /// Danh hiệu còn hạn (0 = không) và hạn; danh vọng ở `character.fame`.
        pub title: u16,
        pub title_until: u64,
        /// Mức đầy của thanh vàng; điểm đang có ở `character.gold_bar`.
        pub gold_bar_cap: u64,
    }

    /// SelfId (s2c 34): ID nhân vật trong game.
    pub fn self_id(payload: &[u8]) -> Option<u64> {
        let mut rd = Reader::new(payload);
        let id = rd.u64()?;
        rd.done().then_some(id)
    }

    pub fn character_info(payload: &[u8]) -> Option<Info> {
        let mut rd = Reader::new(payload);
        let mut c = read_character(&mut rd)?;
        c.exp = rd.u64()?;
        let exp_to_next = rd.u64()?;
        c.hp = rd.u32()?;
        let max_hp = rd.u32()?;
        c.xu = rd.u64()?;
        c.map = rd.u16()?;
        c.x = rd.u16()?;
        c.y = rd.u16()?;
        c.points = rd.u32()?;
        for v in c.alloc.iter_mut() {
            *v = rd.u16()?;
        }
        c.skill_points = rd.u32()?;
        let mut potentials = [0; 4];
        for v in potentials.iter_mut() {
            *v = rd.u32()?;
        }
        let mut info = Info {
            character: c,
            exp_to_next,
            max_hp,
            potentials,
            attack: rd.u32()?,
            defense: rd.u32()?,
            accuracy: rd.u32()?,
            evasion: rd.u32()?,
            crit: rd.u32()?,
            aura: 0,
            title: 0,
            title_until: 0,
            gold_bar_cap: 0,
        };
        info.character.kim = rd.u64()?;
        info.aura = rd.u8()?;
        info.character.hide_hat = rd.u8()? == 1;
        info.character.fame = rd.u32()?;
        info.title = rd.u16()?;
        info.title_until = rd.u64()?;
        info.character.title = info.title as u32;
        info.character.title_until = info.title_until;
        info.character.gold_bar = rd.u64()?;
        info.gold_bar_cap = rd.u64()?;
        rd.done().then_some(info)
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct BagRow {
        pub slot: u8,
        pub item_id: u32,
        pub name: String,
        pub qty: u16,
        pub locked: bool,
        pub plus: u8,
        pub element: u8,
        pub quality: u8,
        /// Đuôi đá (giao thức 21): lỗ, sao, đá đã khảm.
        pub gems: game_core::model::Gems,
        /// `(mã chỉ số it0, tổng)` của khối chỉ số món.
        pub stats: Vec<(u8, u32)>,
    }

    pub(crate) fn read_bag_item(rd: &mut Reader, slot: u8) -> Option<BagRow> {
        Some(BagRow {
            slot,
            item_id: rd.u32()?,
            name: rd.str()?,
            qty: rd.u16()?,
            locked: rd.u8()? != 0,
            plus: rd.u8()?,
            element: rd.u8()?,
            quality: rd.u8()?,
            gems: read_gem_tail(rd)?,
            stats: read_lines(rd)?,
        })
    }

    /// `None` là ô vừa trống.
    pub fn bag_slots(payload: &[u8]) -> Option<Vec<(u8, Option<BagRow>)>> {
        let mut rd = Reader::new(payload);
        let v = rd.list_u8(|rd| {
            let slot = rd.u8()?;
            Some(match rd.u8()? {
                0 => (slot, None),
                _ => (slot, Some(read_bag_item(rd, slot)?)),
            })
        })?;
        rd.done().then_some(v)
    }

    /// `(sức chứa, các ô có đồ)`.
    pub fn bag(payload: &[u8]) -> Option<(u8, Vec<BagRow>)> {
        let mut rd = Reader::new(payload);
        let capacity = rd.u8()?;
        let rows = rd.list_u8(|rd| {
            let slot = rd.u8()?;
            read_bag_item(rd, slot)
        })?;
        rd.done().then_some((capacity, rows))
    }

    pub fn use_item(slot: u8) -> Vec<u8> {
        vec![slot]
    }

    /// UseMany: `u8 ô túi, u16 số món`.
    pub fn use_many(slot: u8, count: u16) -> Vec<u8> {
        let mut b = vec![slot];
        b.extend_from_slice(&count.to_be_bytes());
        b
    }

    /// Repair: `u8 nơi (0 đang mặc, 1 túi), u8 ô`.
    pub fn repair(place: u8, slot: u8) -> Vec<u8> {
        vec![place, slot]
    }

    pub fn hide_stats(hide: bool) -> Vec<u8> {
        vec![hide as u8]
    }

    /// `(mã nhân vật, đang ẩn)` của StatsHidden.
    pub fn stats_hidden(payload: &[u8]) -> Option<(i64, bool)> {
        let mut rd = Reader::new(payload);
        let got = (rd.u64()? as i64, rd.u8()? == 1);
        rd.done().then_some(got)
    }

    pub fn hide_costume(hide: bool) -> Vec<u8> {
        vec![hide as u8]
    }

    pub fn hide_hat(hide: bool) -> Vec<u8> {
        vec![hide as u8]
    }

    /// EndEffect: `u8 loại` (2 khoá EXP).
    pub fn end_effect(kind: u8) -> Vec<u8> {
        vec![kind]
    }

    pub fn drop_item(slot: u8) -> Vec<u8> {
        vec![slot]
    }

    /// Effects: `[(loại, phần trăm, ms còn lại)]`.
    pub fn effects(payload: &[u8]) -> Option<Vec<(u8, u16, u64)>> {
        let mut rd = Reader::new(payload);
        let v = rd.list_u8(|rd| Some((rd.u8()?, rd.u16()?, rd.u64()?)))?;
        rd.done().then_some(v)
    }

    /// Gói Costume: ẩn, các dòng (nơi, ô, trạng thái, số).
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct CostumeState {
        pub hidden: bool,
        pub rows: Vec<(u8, u8, u8, u64)>,
    }

    pub fn costume(payload: &[u8]) -> Option<CostumeState> {
        let mut rd = Reader::new(payload);
        let hidden = rd.u8()? != 0;
        let rows = rd.list_u8(|rd| Some((rd.u8()?, rd.u8()?, rd.u8()?, rd.u64()?)))?;
        rd.done().then_some(CostumeState { hidden, rows })
    }

    /// Durability: `[(nơi, ô, độ bền, tối đa)]`.
    pub fn durability(payload: &[u8]) -> Option<Vec<(u8, u8, u32, u32)>> {
        let mut rd = Reader::new(payload);
        let v = rd.list_u8(|rd| Some((rd.u8()?, rd.u8()?, rd.u32()?, rd.u32()?)))?;
        rd.done().then_some(v)
    }

    pub fn add_points(stat: u8, count: u16) -> Vec<u8> {
        Writer::new().u8(stat).u16(count).into_bytes()
    }

    /// LearnSkill: `u32 mã kỹ năng`, mỗi gói lên một cấp.
    pub fn learn_skill(skill: u32) -> Vec<u8> {
        Writer::new().u32(skill).into_bytes()
    }

    pub fn sell(npc: u32, slot: u8, qty: u16) -> Vec<u8> {
        Writer::new().u32(npc).u8(slot).u16(qty).into_bytes()
    }

    /// `[(ô, mã, tên)]`.
    pub fn equipment(payload: &[u8]) -> Option<Vec<(u8, u32, String)>> {
        Some(
            equipment_rows(payload)?
                .into_iter()
                .map(|r| (r.slot, r.item_id, r.name))
                .collect(),
        )
    }

    /// Equipment đủ thuộc tính; `qty` luôn 1, `slot` là ô trang bị.
    pub fn equipment_rows(payload: &[u8]) -> Option<Vec<BagRow>> {
        let mut rd = Reader::new(payload);
        let v = rd.list_u8(|rd| {
            let slot = rd.u8()?;
            let (item_id, name) = (rd.u32()?, rd.str()?);
            Some(BagRow {
                slot,
                item_id,
                name,
                qty: 1,
                locked: rd.u8()? != 0,
                plus: rd.u8()?,
                element: rd.u8()?,
                quality: rd.u8()?,
                gems: read_gem_tail(rd)?,
                stats: read_lines(rd)?,
            })
        })?;
        rd.done().then_some(v)
    }

    pub fn skill_id(skill: u32) -> Vec<u8> {
        skill.to_be_bytes().to_vec()
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct SkillRow {
        pub id: u32,
        pub name: String,
        /// Kỹ năng phải học trước, 0 nếu không cần.
        pub requires: u32,
        pub level: u8,
        pub max_level: u8,
        /// Cấp nhân vật, điểm kỹ năng cần cho cấp sau (0 khi đã tối đa).
        pub next_level: u16,
        pub next_points: u8,
        pub mp: u32,
        pub damage: u32,
        pub usable: bool,
        pub text: String,
        pub next_text: String,
    }

    pub fn skills(payload: &[u8]) -> Option<Vec<SkillRow>> {
        let mut rd = Reader::new(payload);
        let v = rd.list_u16(|rd| {
            Some(SkillRow {
                id: rd.u32()?,
                name: rd.str()?,
                requires: rd.u32()?,
                level: rd.u8()?,
                max_level: rd.u8()?,
                next_level: rd.u16()?,
                next_points: rd.u8()?,
                mp: rd.u32()?,
                damage: rd.u32()?,
                usable: rd.u8()? == 1,
                text: rd.str()?,
                next_text: rd.str()?,
            })
        })?;
        rd.done().then_some(v)
    }
}
