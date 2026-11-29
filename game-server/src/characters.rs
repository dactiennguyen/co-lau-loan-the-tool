//! Tạo nhân vật: bảng lựa chọn sáu hàng và luật tên, cùng nội dung với `CharacterOptionSet` và
//! `AccountRules.CheckCharacterName` bên Unity (theo màn tạo nhân vật của game, bản 1.1.1).
//! Như trong game, server giữ bảng lựa chọn và gửi cho client (gói CharacterOptions).

use unicode_normalization::UnicodeNormalization;

use crate::accounts::SERVER_ERROR;
use crate::items;
use crate::store::{Appearance, Character, Store, StoreError};
use crate::world::{Catalog, CharacterRules};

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
/// Hàng Hệ: mã hệ theo chỉ số (1 Hỏa, 2 Lôi, 4 Thủy), như byte hệ của nhân vật trong game.
pub const ELEMENT_IDS: [u8; 3] = [1, 2, 4];
pub const ELEMENT_ROW: usize = 5;

/// Một lựa chọn: tên hiện trên ô ‹ › và bảng màu ARGB (có thể rỗng).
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

/// Bộ tạm, giống `CharacterOptionSet.Default()` bên Unity.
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

/// Tên đã bỏ khoảng trắng hai đầu và đưa về NFC (để "Lý" gõ kiểu dựng sẵn hay tổ hợp đều trùng nhau).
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
    // Giới hạn ký tự là của project này; game chỉ báo độ dài.
    if !n.chars().all(|c| c.is_alphanumeric() || c == ' ') {
        return Some("Tên nhân vật chỉ gồm chữ, số và dấu cách!".into());
    }
    None
}

/// Các chỉ số đã chọn có nằm trong bảng không.
pub fn check_appearance(a: &Appearance) -> Option<String> {
    let opts = options();
    (0..ROWS)
        .find(|&row| a[row] as usize >= opts[row].len())
        .map(|row| format!("Chưa chọn {}", TITLES[row]))
}

/// EXP cần để lên cấp kế tiếp (tạm).
pub fn exp_to_next(level: u16) -> u64 {
    let l = level.max(1) as u64;
    100 * l * l
}

/// Cấp cao nhất (tạm).
pub const MAX_LEVEL: u16 = 150;

/// Cộng EXP, lên cấp khi đủ (có thể lên nhiều cấp một lúc); mỗi cấp cộng điểm tiềm năng và điểm kỹ năng.
/// Ở cấp cao nhất thì EXP dừng ở mức cần để lên cấp. Trả số cấp vừa lên; người gọi hồi đầy HP, nội lực
/// (`stats::refill`) vì mức tối đa còn tính cả đồ đang mặc.
pub fn gain_exp(c: &mut Character, exp: u64, rules: &CharacterRules) -> u16 {
    let start = c.level;
    c.exp = c.exp.saturating_add(exp);
    while c.level < MAX_LEVEL && c.exp >= exp_to_next(c.level) {
        c.exp -= exp_to_next(c.level);
        c.level += 1;
    }
    if c.level >= MAX_LEVEL {
        c.exp = c.exp.min(exp_to_next(c.level));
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

/// Tạo nhân vật cho `username` ở chỗ xuất hiện (`cat.start`), đầy HP (theo hệ), kèm túi đồ khởi đầu.
/// Trả nhân vật đã lưu, hoặc câu báo lỗi cho người chơi.
pub async fn create(
    store: &dyn Store,
    cat: &Catalog,
    username: &str,
    name: &str,
    appearance: Appearance,
) -> Result<Character, String> {
    if let Some(e) = check_name(name).or_else(|| check_appearance(&appearance)) {
        return Err(e);
    }
    let mut p = crate::store::Player {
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
    };
    crate::stats::refill(cat, &mut p);
    let character = p.character;
    match store
        .insert_character(character, items::starter_bag(cat))
        .await
    {
        Ok(c) => Ok(c),
        Err(StoreError::HasCharacter) => Err("Tài khoản đã có nhân vật".into()),
        Err(StoreError::NameTaken) => Err("Tên nhân vật đã có người dùng".into()),
        Err(e) => {
            eprintln!("lỗi database: {e:?}");
            Err(SERVER_ERROR.into())
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::store::MemoryStore;

    /// Cùng các ca với `Character_names_follow_the_game` bên C#.
    #[test]
    fn names_follow_the_game() {
        assert_eq!(check_name("").as_deref(), Some("Chưa nhập tên nhân vật"));
        assert_eq!(
            check_name("Hùng").as_deref(),
            Some("Tên nhân vật từ 5 đến 15 ký tự!")
        );
        assert_eq!(
            check_name("Trần Hưng Đạo Vương").as_deref(),
            Some("Tên nhân vật từ 5 đến 15 ký tự!")
        );
        assert_eq!(
            check_name("Hùng_Vương").as_deref(),
            Some("Tên nhân vật chỉ gồm chữ, số và dấu cách!")
        );
        assert_eq!(check_name("Lý Công Uẩn"), None);
    }

    #[test]
    fn six_rows_in_the_game_order() {
        let o = options();
        assert_eq!(
            TITLES,
            [
                "Giới Tính",
                "Khuôn Mặt",
                "Kiểu Tóc",
                "Màu Da",
                "Màu Tóc",
                "Hệ"
            ]
        );
        assert_eq!(o.map(|r| r.len()), [2, 4, 5, 5, 7, 3]);
        assert_eq!(check_appearance(&[0, 0, 0, 0, 0, 2]), None);
        assert_eq!(
            check_appearance(&[0, 0, 0, 0, 0, 3]).as_deref(),
            Some("Chưa chọn Hệ")
        );
    }

    #[test]
    fn exp_to_next_grows_with_level() {
        assert_eq!((exp_to_next(1), exp_to_next(10)), (100, 10_000));
        assert_eq!(exp_to_next(0), exp_to_next(1));
    }

    #[tokio::test]
    async fn exp_levels_up_and_gives_points() {
        let cat = Catalog::builtin();
        let store = MemoryStore::default();
        let mut c = create(&store, &cat, "an", "Lý Công Uẩn", [0; 6])
            .await
            .unwrap();
        let r = &cat.character;
        assert_eq!(gain_exp(&mut c, 99, r), 0);
        assert_eq!((c.level, c.exp, c.points), (1, 99, 0));
        // 99 + 501 = 600: lên cấp 2 (cần 100), rồi cấp 3 (cần 400), dư 100.
        assert_eq!(gain_exp(&mut c, 501, r), 2);
        assert_eq!((c.level, c.exp, c.points, c.skill_points), (3, 100, 8, 2));
        c.level = MAX_LEVEL;
        gain_exp(&mut c, u64::MAX, r);
        assert_eq!((c.level, c.exp), (MAX_LEVEL, exp_to_next(MAX_LEVEL)));
    }

    #[tokio::test]
    async fn one_character_per_account_and_unique_names() {
        let cat = Catalog::builtin();
        let store = MemoryStore::default();
        let c = create(&store, &cat, "an", "Lý Công Uẩn", [1, 0, 0, 0, 0, 1])
            .await
            .unwrap();
        // Lôi cấp 1: HP 4 × Thể Lực 10.
        assert_eq!((c.element, c.level, c.hp), (2, 1, 40));
        assert_eq!((c.map, c.x, c.y), (1, 200, 400));
        assert!(c.id > 0);
        assert_eq!(store.bag(c.id).await.unwrap(), items::starter_bag(&cat));
        assert_eq!(
            create(&store, &cat, "an", "Lê Lợi Lợi", [0; 6])
                .await
                .unwrap_err(),
            "Tài khoản đã có nhân vật"
        );
        assert_eq!(
            create(&store, &cat, "binh", "LÝ CÔNG UẨN", [0; 6])
                .await
                .unwrap_err(),
            "Tên nhân vật đã có người dùng"
        );
        assert!(create(&store, &cat, "binh", "Trần Quốc", [0; 6])
            .await
            .is_ok());
    }
}
