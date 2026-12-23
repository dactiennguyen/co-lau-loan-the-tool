//! Tạo nhân vật (cùng nội dung với bên Unity, đổi thì đổi cả hai) và lên cấp. Luật: docs/rules/characters.md

mod messages;

use unicode_normalization::UnicodeNormalization;

use crate::data::Catalog;
use crate::model::{Appearance, Character};
pub use messages::{CharactersError, OptionRow};

pub const NAME_MIN: usize = 5;
pub const NAME_MAX: usize = 15;
pub const ROWS: usize = 6;
/// Theo chỉ số lựa chọn.
pub const ELEMENT_IDS: [u8; 3] = [1, 2, 4];
pub const ELEMENT_ROW: usize = 5;

/// ID nhân vật người chơi thấy (Bản thân, Cài đặt) = `CODE_BASE` + mã trong cơ sở dữ liệu, như game gốc ("ID: 100005131").
/// docs/rules/characters.md#id-nhân-vật
pub const CODE_BASE: u64 = 100_000_000;

/// ID trong game của nhân vật có mã `id`.
pub fn code(id: i64) -> u64 {
    CODE_BASE + id.max(0) as u64
}

/// Mã nhân vật từ ID trong game; `None` khi số không phải một ID (nhỏ hơn `CODE_BASE`).
pub fn id_from_code(code: u64) -> Option<i64> {
    code.checked_sub(CODE_BASE)
        .filter(|&id| id > 0)
        .and_then(|id| i64::try_from(id).ok())
}

/// Bảng màu ARGB, có thể rỗng.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Choice {
    pub name: String,
    pub palette: Vec<u32>,
}

fn choice(name: &str, palette: &[u32]) -> Choice {
    Choice {
        name: name.into(),
        palette: palette.to_vec(),
    }
}

/// Cùng số lựa chọn mỗi hàng với `CharacterOptionSet.Default()` bên Unity (`CharacterOptionSpec`, lấy từ màn tạo
/// nhân vật của game): client gửi chỉ số theo bảng của nó. Khuôn mặt và kiểu tóc của nam, nữ khác nhau nhưng cùng số
/// lượng nên ở đây chỉ đánh số. Lựa chọn đầu của Màu Da, Màu Tóc giữ màu gốc của hình (cả bảng màu).
pub fn options() -> [Vec<Choice>; ROWS] {
    let numbered = |n: usize| {
        (1..=n)
            .map(|i| choice(&format!("Kiểu {i}"), &[]))
            .collect::<Vec<_>>()
    };
    let colours = |names: &[&str], keep: &[u32], tints: &[u32]| {
        names
            .iter()
            .enumerate()
            .map(|(i, n)| {
                if i == 0 {
                    choice(n, keep)
                } else {
                    choice(n, &[tints[i - 1]])
                }
            })
            .collect::<Vec<_>>()
    };
    [
        vec![choice("Nam", &[]), choice("Nữ", &[])],
        numbered(5),
        numbered(3),
        colours(
            &["Vàng", "Trắng", "Đen", "Tái", "Đỏ"],
            &[0xFFF2F2F2, 0xFFFED3BA, 0xFF963903, 0xFFFB650E, 0xFFFC9255],
            &[0xFFFFE9D4, 0xFFA27A4B, 0xFFE2E1E6, 0xFFFF925C],
        ),
        colours(
            &[
                "Đen",
                "Bạc",
                "Xám",
                "Đỏ",
                "Cam",
                "Vàng",
                "Hồng",
                "Nâu",
                "Xanh dương",
                "Xanh da trời",
                "Xanh xám",
                "Xanh ngọc lam",
                "Xanh lá",
                "Xanh neon",
                "Tím",
            ],
            &[
                0xFF525252, 0xFFBFBFBF, 0xFFFFFFFF, 0xFFA8A8A8, 0xFFBDC3FF, 0xFF3A3B59, 0xFF262640,
                0xFF56566C, 0xFF77778D,
            ],
            &[
                0xFFD1F9FF, 0xFF82817E, 0xFFCA1C19, 0xFFD35616, 0xFFD8CE27, 0xFFEA2783, 0xFF7D2909,
                0xFF335AA3, 0xFF49D2FF, 0xFF355C52, 0xFF3BB4B2, 0xFF278821, 0xFF43D540, 0xFFB934B7,
            ],
        ),
        vec![choice("Hỏa", &[]), choice("Lôi", &[]), choice("Thủy", &[])],
    ]
}

/// Để "Lý" gõ kiểu dựng sẵn hay tổ hợp đều trùng nhau.
pub fn normalize_name(name: &str) -> String {
    name.trim().nfc().collect()
}

pub fn check_name(name: &str) -> Option<CharactersError> {
    let n = normalize_name(name);
    let len = n.encode_utf16().count();
    if len == 0 {
        return Some(CharactersError::NameEmpty);
    }
    if !(NAME_MIN..=NAME_MAX).contains(&len) {
        return Some(CharactersError::NameLength);
    }
    if !n.chars().all(|c| c.is_ascii_alphanumeric()) {
        return Some(CharactersError::NameChars);
    }
    None
}

pub fn check_appearance(a: &Appearance) -> Option<CharactersError> {
    let opts = options();
    (0..ROWS)
        .find(|&row| a[row] as usize >= opts[row].len())
        .map(|row| CharactersError::NotChosen {
            row: OptionRow::ALL[row],
        })
}

/// Lên cấp chỉ nâng HP tối đa, HP đang có giữ nguyên như game gốc (docs/rules/characters.md).
pub fn gain_exp(c: &mut Character, exp: u64, cat: &Catalog) -> u16 {
    let rules = &cat.character;
    let max = cat.max_level();
    let start = c.level;
    c.exp = c.exp.saturating_add(exp);
    while c.level < max && c.exp >= cat.exp_to_next(c.level) {
        c.exp -= cat.exp_to_next(c.level);
        c.level += 1;
    }
    if c.level >= max {
        c.exp = c.exp.min(cat.exp_to_next(c.level));
    }
    let up = (c.level - start) as u32;
    c.points = c
        .points
        .saturating_add(up.saturating_mul(rules.points_per_level));
    c.skill_points = c
        .skill_points
        .saturating_add(up.saturating_mul(rules.skill_points_per_level));
    c.level - start
}

pub fn new_character(
    cat: &Catalog,
    username: &str,
    name: &str,
    appearance: Appearance,
) -> Result<Character, CharactersError> {
    if let Some(e) = check_name(name).or_else(|| check_appearance(&appearance)) {
        return Err(e);
    }
    let mut p = crate::model::Player {
        character: Character {
            username: username.into(),
            name: normalize_name(name),
            element: ELEMENT_IDS[appearance[ELEMENT_ROW] as usize],
            level: 1,
            map: cat.start.map,
            x: cat.start.x,
            y: cat.start.y,
            appearance,
            ..Default::default()
        },
        bag: Vec::new(),
        quests: Vec::new(),
        equipment: Vec::new(),
        skills: Vec::new(),
        daily: Default::default(),
        welfare: Default::default(),
        titles: Vec::new(),
        stash: Vec::new(),
        outbox: Vec::new(),
    };
    crate::stats::refill(cat, &mut p);
    Ok(p.character)
}

#[cfg(test)]
mod tests;
