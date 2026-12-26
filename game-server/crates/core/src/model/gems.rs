//! Lỗ, bảo thạch đã khảm và sao trên một món (docs/rules/smith.md#bảo-thạch). Đi theo món như `plus`.

use serde::{Deserialize, Serialize};

/// Số lỗ nhiều nhất của một món.
pub const HOLES_MAX: u8 = 6;
/// Số sao nhiều nhất của một món.
pub const STARS_MAX: u8 = 10;

/// Lỗ, đá, sao của một món. Ô `i` (`i < holes`) là `loại << 4 | cấp`, 0 là lỗ trống; ô từ `holes` trở đi luôn 0.
#[derive(
    Debug, Clone, Copy, Default, PartialEq, Eq, Hash, PartialOrd, Ord, Serialize, Deserialize,
)]
pub struct Gems {
    pub holes: u8,
    pub stars: u8,
    pub sockets: [u8; HOLES_MAX as usize],
}

impl Gems {
    /// Món chưa đục lỗ, chưa nâng sao.
    pub const NONE: Gems = Gems {
        holes: 0,
        stars: 0,
        sockets: [0; HOLES_MAX as usize],
    };

    pub fn is_none(&self) -> bool {
        *self == Self::NONE
    }

    /// `(loại, cấp)` của viên trong lỗ `hole`; `None` khi lỗ trống hay ngoài số lỗ.
    pub fn at(&self, hole: usize) -> Option<(u8, u8)> {
        if hole >= self.holes as usize {
            return None;
        }
        let v = self.sockets[hole];
        (v != 0).then_some((v >> 4, v & 0x0f))
    }

    /// Các viên đã khảm: `(lỗ, loại, cấp)`.
    pub fn filled(&self) -> impl Iterator<Item = (usize, u8, u8)> + '_ {
        (0..self.holes as usize).filter_map(|i| self.at(i).map(|(k, l)| (i, k, l)))
    }

    /// Lỗ trống đầu tiên.
    pub fn first_free(&self) -> Option<usize> {
        (0..self.holes as usize).find(|&i| self.sockets[i] == 0)
    }

    pub fn has_kind(&self, kind: u8) -> bool {
        self.filled().any(|(_, k, _)| k == kind)
    }

    /// Ô của viên loại `kind` (1–10), cấp `level` (1–15).
    pub fn socket(kind: u8, level: u8) -> u8 {
        (kind & 0x0f) << 4 | (level & 0x0f)
    }

    /// Cột `gems` của database: 6 ô × 8 bit, ô 0 ở 8 bit thấp.
    pub fn sockets_i64(&self) -> i64 {
        self.sockets
            .iter()
            .enumerate()
            .fold(0i64, |acc, (i, &s)| acc | (s as i64) << (8 * i))
    }

    /// Đọc lại từ ba cột `holes`, `stars`, `gems` của database.
    pub fn from_columns(holes: i16, stars: i16, gems: i64) -> Self {
        let mut sockets = [0u8; HOLES_MAX as usize];
        for (i, s) in sockets.iter_mut().enumerate() {
            *s = (gems >> (8 * i)) as u8;
        }
        Gems {
            holes: holes.clamp(0, HOLES_MAX as i16) as u8,
            stars: stars.clamp(0, STARS_MAX as i16) as u8,
            sockets,
        }
    }

    /// Một số cho cột `item_gems` của nhật ký (`action_log`, `item_log`): ô như [`Gems::sockets_i64`], số lỗ ở bit 48–55,
    /// số sao ở bit 56–63 (tối đa 10 nên luôn dương).
    pub fn to_i64(&self) -> i64 {
        self.sockets_i64() | (self.holes as i64) << 48 | (self.stars as i64) << 56
    }

    pub fn from_i64(v: i64) -> Self {
        Self::from_columns(
            (v >> 48 & 0xff) as i16,
            (v >> 56 & 0xff) as i16,
            v & 0xffff_ffff_ffff,
        )
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn packs_and_reads_back() {
        let g = Gems {
            holes: 3,
            stars: 10,
            sockets: [Gems::socket(5, 6), 0, Gems::socket(10, 1), 0, 0, 0],
        };
        assert_eq!(Gems::from_i64(g.to_i64()), g);
        assert!(g.to_i64() > 0);
        assert_eq!(
            Gems::from_columns(g.holes as i16, g.stars as i16, g.sockets_i64()),
            g
        );
        assert_eq!(g.at(0), Some((5, 6)));
        assert_eq!(g.at(1), None);
        assert_eq!(g.first_free(), Some(1));
        assert_eq!(g.filled().count(), 2);
        assert!(g.has_kind(10) && !g.has_kind(1));
        assert_eq!(Gems::NONE.to_i64(), 0);
    }
}
