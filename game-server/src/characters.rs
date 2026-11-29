//! Tạo nhân vật: bảng lựa chọn sáu hàng và luật tên, cùng nội dung với `CharacterOptionSet` và
//! `AccountRules.CheckCharacterName` bên Unity (theo màn tạo nhân vật của game, bản 1.1.1).
//! Như trong game, server giữ bảng lựa chọn và gửi cho client (gói CharacterOptions).

use unicode_normalization::UnicodeNormalization;

use crate::accounts::SERVER_ERROR;
use crate::servers;
use crate::store::{Appearance, Character, Store, StoreError};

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

/// Tạo nhân vật cho `username` ở `server_id`. Trả nhân vật đã lưu, hoặc câu báo lỗi cho người chơi.
pub async fn create(
    store: &dyn Store,
    username: &str,
    server_id: &str,
    name: &str,
    appearance: Appearance,
) -> Result<Character, String> {
    let Some(server) = servers::find(server_id) else {
        return Err("Máy chủ không tồn tại".into());
    };
    if server.load == 0 {
        return Err("Máy chủ đang bảo trì, hãy chọn máy chủ khác".into());
    }
    if let Some(e) = check_name(name).or_else(|| check_appearance(&appearance)) {
        return Err(e);
    }
    let character = Character {
        username: username.into(),
        server_id: server_id.into(),
        name: normalize_name(name),
        element: ELEMENT_IDS[appearance[ELEMENT_ROW] as usize],
        level: 1,
        appearance,
    };
    match store.insert_character(character.clone()).await {
        Ok(()) => Ok(character),
        Err(StoreError::ServerTaken) => Err("Tài khoản đã có nhân vật ở máy chủ này".into()),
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

    #[tokio::test]
    async fn one_character_per_server_and_unique_names() {
        let store = MemoryStore::default();
        let c = create(&store, "an", "s1", "Lý Công Uẩn", [1, 0, 0, 0, 0, 1])
            .await
            .unwrap();
        assert_eq!(c.element, 2);
        assert_eq!(
            create(&store, "an", "s1", "Lê Lợi Lợi", [0; 6])
                .await
                .unwrap_err(),
            "Tài khoản đã có nhân vật ở máy chủ này"
        );
        assert_eq!(
            create(&store, "binh", "s1", "LÝ CÔNG UẨN", [0; 6])
                .await
                .unwrap_err(),
            "Tên nhân vật đã có người dùng"
        );
        assert!(create(&store, "binh", "s2", "Lý Công Uẩn", [0; 6])
            .await
            .is_ok());
        assert_eq!(
            create(&store, "binh", "s0", "Trần Quốc", [0; 6])
                .await
                .unwrap_err(),
            "Máy chủ đang bảo trì, hãy chọn máy chủ khác"
        );
        assert_eq!(
            create(&store, "binh", "zz", "Trần Quốc", [0; 6])
                .await
                .unwrap_err(),
            "Máy chủ không tồn tại"
        );
    }
}
