//! Tạo nhân vật (cùng nội dung với bên Unity, đổi thì đổi cả hai) và lên cấp. Luật: docs/rules/characters.md

use unicode_normalization::UnicodeNormalization;

use crate::data::Catalog;
use crate::model::{Appearance, Character};

pub const NAME_MIN: usize = 5;
pub const NAME_MAX: usize = 15;
pub const ROWS: usize = 6;
pub const TITLES: [&str; ROWS] = [
    "Giới Tính",
    "Khuôn Mặt",
    "Kiểu Tóc",
    "Màu Da",
    "Màu Tóc",
    "Hệ",
];
/// Theo chỉ số lựa chọn.
pub const ELEMENT_IDS: [u8; 3] = [1, 2, 4];
pub const ELEMENT_ROW: usize = 5;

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

/// Giống `CharacterOptionSet.Default()` bên Unity.
pub fn options() -> [Vec<Choice>; ROWS] {
    let numbered = |n: usize| {
        (1..=n)
            .map(|i| choice(&format!("Kiểu {i}"), &[]))
            .collect::<Vec<_>>()
    };
    [
        vec![choice("Nam", &[]), choice("Nữ", &[])],
        numbered(4),
        numbered(5),
        vec![
            choice("Sáng", &[0xFFF6D7BC]),
            choice("Hồng", &[0xFFF1C9A5]),
            choice("Ngăm", &[0xFFE0AC84]),
            choice("Nâu", &[0xFFC68B62]),
            choice("Đậm", &[0xFF8D5A3B]),
        ],
        vec![
            choice("Đen", &[0xFF2B1B10]),
            choice("Nâu đậm", &[0xFF5A3A22]),
            choice("Nâu", &[0xFF9C6B3C]),
            choice("Vàng", &[0xFFD8C08A]),
            choice("Đỏ", &[0xFF8E2F2F]),
            choice("Lam", &[0xFF3A3F6B]),
            choice("Bạc", &[0xFFB9B9C2]),
        ],
        vec![choice("Hỏa", &[]), choice("Lôi", &[]), choice("Thủy", &[])],
    ]
}

/// Để "Lý" gõ kiểu dựng sẵn hay tổ hợp đều trùng nhau.
pub fn normalize_name(name: &str) -> String {
    name.trim().nfc().collect()
}

pub fn check_name(name: &str) -> Option<String> {
    let n = normalize_name(name);
    let len = n.encode_utf16().count();
    if len == 0 {
        return Some("Chưa nhập tên nhân vật".into());
    }
    if !(NAME_MIN..=NAME_MAX).contains(&len) {
        return Some(format!("Tên nhân vật từ {NAME_MIN} đến {NAME_MAX} ký tự!"));
    }
    if !n.chars().all(|c| c.is_alphanumeric() || c == ' ') {
        return Some("Tên nhân vật chỉ gồm chữ, số và dấu cách!".into());
    }
    None
}

pub fn check_appearance(a: &Appearance) -> Option<String> {
    let opts = options();
    (0..ROWS)
        .find(|&row| a[row] as usize >= opts[row].len())
        .map(|row| format!("Chưa chọn {}", TITLES[row]))
}

/// Người gọi hồi đầy HP (`stats::refill`) vì mức tối đa còn tính cả đồ đang mặc.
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
) -> Result<Character, String> {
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
    };
    crate::stats::refill(cat, &mut p);
    Ok(p.character)
}

#[cfg(test)]
mod tests;
