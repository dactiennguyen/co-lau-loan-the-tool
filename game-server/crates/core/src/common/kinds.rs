//! Mã có nghĩa nghiệp vụ dùng ở nhiều nơi. Database, gói tin và world.toml vẫn lưu số; chỉ đổi số ↔ enum ở chỗ đọc
//! vào và ghi ra (`from_id` / `id`), trong code luôn dùng enum.

use strum::EnumIter;

use crate::action::Msg;

/// Hệ của nhân vật, trang bị, kỹ năng (`[[element]] id` trong world.toml). Món không hệ có mã 0: `from_id(0)` là
/// `None`. Tên hiển thị lấy từ world.toml (`Catalog::element_name`), không viết trong code.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Hash, EnumIter)]
pub enum Element {
    /// Hỏa.
    Fire,
    /// Lôi.
    Thunder,
    /// Thủy.
    Water,
}

impl Element {
    pub fn from_id(id: u8) -> Option<Self> {
        match id {
            1 => Some(Self::Fire),
            2 => Some(Self::Thunder),
            4 => Some(Self::Water),
            _ => None,
        }
    }

    pub fn id(self) -> u8 {
        match self {
            Self::Fire => 1,
            Self::Thunder => 2,
            Self::Water => 4,
        }
    }
}

/// Phẩm chất trang bị (docs/rules/items.md). Tên hiển thị: i18n `names.quality.*`.
#[derive(Clone, Copy, Debug, PartialEq, Eq, PartialOrd, Ord, Hash, EnumIter)]
pub enum Quality {
    /// Thường.
    Common,
    /// Hiếm.
    Rare,
    /// Quý.
    Precious,
    /// Sử Thi.
    Epic,
}

impl Quality {
    /// Mã lớn nhất hợp lệ, cho các bước kiểm cấu hình.
    pub const MAX_ID: u8 = 3;

    pub fn from_id(id: u8) -> Option<Self> {
        match id {
            0 => Some(Self::Common),
            1 => Some(Self::Rare),
            2 => Some(Self::Precious),
            3 => Some(Self::Epic),
            _ => None,
        }
    }

    pub fn id(self) -> u8 {
        self as u8
    }

    pub fn is_valid_id(id: u8) -> bool {
        Self::from_id(id).is_some()
    }
}

impl Msg for Quality {
    fn key(&self) -> &'static str {
        match self {
            Self::Common => "names.quality.common",
            Self::Rare => "names.quality.rare",
            Self::Precious => "names.quality.precious",
            Self::Epic => "names.quality.epic",
        }
    }
}

/// Món nằm ở đâu: gói Repair gửi `u8` 0 (đang mặc) hoặc 1 (trong túi).
#[derive(Clone, Copy, Debug, PartialEq, Eq, Hash, EnumIter)]
pub enum ItemPlace {
    Worn,
    Bag,
}

impl ItemPlace {
    pub fn from_id(id: u8) -> Option<Self> {
        match id {
            0 => Some(Self::Worn),
            1 => Some(Self::Bag),
            _ => None,
        }
    }

    pub fn id(self) -> u8 {
        match self {
            Self::Worn => 0,
            Self::Bag => 1,
        }
    }
}

/// Giới tính của nhân vật (`appearance[0]`: 0 nam, 1 nữ). Tên hiển thị: i18n `names.gender.*`.
#[derive(Clone, Copy, Debug, PartialEq, Eq, Hash, EnumIter)]
pub enum Gender {
    Male,
    Female,
}

impl Gender {
    pub fn from_id(id: u8) -> Option<Self> {
        match id {
            0 => Some(Self::Male),
            1 => Some(Self::Female),
            _ => None,
        }
    }

    pub fn id(self) -> u8 {
        match self {
            Self::Male => 0,
            Self::Female => 1,
        }
    }
}

impl Msg for Gender {
    fn key(&self) -> &'static str {
        match self {
            Self::Male => "names.gender.male",
            Self::Female => "names.gender.female",
        }
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use strum::IntoEnumIterator;

    #[test]
    fn ids_round_trip() {
        for e in Element::iter() {
            assert_eq!(Element::from_id(e.id()), Some(e));
        }
        for q in Quality::iter() {
            assert_eq!(Quality::from_id(q.id()), Some(q));
        }
        for p in ItemPlace::iter() {
            assert_eq!(ItemPlace::from_id(p.id()), Some(p));
        }
        assert_eq!(Element::from_id(0), None);
        assert_eq!(Element::from_id(3), None);
        assert_eq!(Quality::from_id(Quality::MAX_ID + 1), None);
        assert_eq!(ItemPlace::from_id(2), None);
        for g in Gender::iter() {
            assert_eq!(Gender::from_id(g.id()), Some(g));
        }
        assert_eq!(Gender::from_id(2), None);
    }
}
