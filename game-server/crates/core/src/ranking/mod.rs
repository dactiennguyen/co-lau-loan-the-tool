//! Bảng xếp hạng: 7 tab của game gốc và tab Danh vọng, giá trị của từng tab, thứ tự (hoà điểm thì ai đạt trước xếp
//! trên), top 100.
//! Luật: docs/rules/ranking.md

use std::cmp::Ordering;

use crate::model::Equipped;

mod messages;
pub use messages::{RankingError, RankingLabel};

/// Số dòng mỗi tab, như game gốc (`s2c/1254`: 100 dòng).
pub const TOP: usize = 100;

pub const MASTERS: u8 = 0;
pub const LORDS: u8 = 1;
pub const PROVINCES: u8 = 2;
pub const PLUS: u8 = 3;
pub const FIRE: u8 = 4;
pub const THUNDER: u8 = 5;
pub const WATER: u8 = 6;
/// Tab Danh vọng [project đặt]: mã 11 vì 7–10 là bốn tab Đấu Trường (`arena::ranked::board_tab`, chỉ mở từ Lôi Đài Quan).
pub const FAME: u8 = 11;
/// Hai tab Tranh Bá Sứ Quân [project đặt] (docs/rules/clan.md#tranh-bá-sứ-quân): kết quả đã chốt của tuần gần nhất, mỗi dòng
/// một sứ quân. Chỉ gửi cho client giao thức 18 trở lên (`WAR_TABS`).
pub const WAR_BOSS: u8 = 12;
pub const WAR_PK: u8 = 13;

/// Hai tab Tranh Bá thêm sau `TABS` cho client biết Tranh Bá.
pub const WAR_TABS: [(u8, RankingLabel, RankingLabel); 2] = [
    (WAR_BOSS, RankingLabel::WarBoss, RankingLabel::DamageColumn),
    (WAR_PK, RankingLabel::WarPk, RankingLabel::PointsColumn),
];

/// `(mã tab, tên tab, tên cột số)` theo thứ tự client vẽ: 7 tab của game gốc rồi Danh vọng.
pub const TABS: [(u8, RankingLabel, RankingLabel); 8] = {
    use RankingLabel as L;
    [
        (MASTERS, L::Masters, L::LevelColumn),
        (LORDS, L::Lords, L::LevelShortColumn),
        (PROVINCES, L::Provinces, L::LevelShortColumn),
        (PLUS, L::Plus, L::PlusColumn),
        (FIRE, L::Fire, L::LevelColumn),
        (THUNDER, L::Thunder, L::LevelColumn),
        (WATER, L::Water, L::LevelColumn),
        (FAME, L::Fame, L::FameColumn),
    ]
};

/// Tab xếp theo gì.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Source {
    /// Cấp nhân vật; `Some(hệ)` chỉ nhân vật của hệ đó (1 Hỏa, 2 Lôi, 4 Thủy).
    Level(Option<u8>),
    /// Tổng cấp cường hoá của đồ đang mặc; chỉ nhân vật có tổng từ 1.
    Plus,
    /// Danh vọng (`Character::fame`, docs/rules/arena.md#danh-vọng); chỉ nhân vật có danh vọng từ 1.
    Fame,
    /// Không đọc bảng nhân vật: tab Sứ quân (`server::handlers::clan::ranking`) và tab 12 châu
    /// (`server::handlers::clan::siege_ranking`) lấy từ sổ sứ quân; hai tab Tranh Bá lấy từ kết quả đã chốt.
    Empty,
}

/// `None`: không có tab này.
pub fn source(tab: u8) -> Option<Source> {
    Some(match tab {
        MASTERS => Source::Level(None),
        LORDS | PROVINCES => Source::Empty,
        PLUS => Source::Plus,
        FIRE => Source::Level(Some(1)),
        THUNDER => Source::Level(Some(2)),
        WATER => Source::Level(Some(4)),
        FAME => Source::Fame,
        WAR_BOSS | WAR_PK => Source::Empty,
        _ => return None,
    })
}

/// Những gì một nhân vật mang vào bảng. Mốc thời gian là ms Unix.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Entry {
    pub id: i64,
    pub name: String,
    pub element: u8,
    pub level: u16,
    /// Lúc đạt cấp hiện tại (nhân vật mới: lúc tạo).
    pub level_at: u64,
    pub plus: u32,
    /// Lúc tổng cấp cường hoá đổi lần cuối.
    pub plus_at: u64,
    pub fame: u32,
    /// Lúc danh vọng đổi lần cuối (0: có danh vọng từ trước khi có mốc).
    pub fame_at: u64,
}

impl Entry {
    /// `(giá trị, đạt lúc)` trên tab có nguồn `src`; `None` khi nhân vật không có tên trong tab đó.
    pub fn key(&self, src: Source) -> Option<(u32, u64)> {
        match src {
            Source::Level(None) => Some((self.level as u32, self.level_at)),
            Source::Level(Some(e)) => {
                (self.element == e).then_some((self.level as u32, self.level_at))
            }
            Source::Plus => (self.plus > 0).then_some((self.plus, self.plus_at)),
            Source::Fame => (self.fame > 0).then_some((self.fame, self.fame_at)),
            Source::Empty => None,
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Row {
    /// Từ 1.
    pub rank: u32,
    pub id: i64,
    pub name: String,
    pub value: u32,
    pub at: u64,
}

/// Dòng của người hỏi; `rank` 0 là "Bạn chưa có tên trong bảng" (khi đó giá trị, mốc là 0).
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct Mine {
    pub rank: u32,
    pub value: u32,
    pub at: u64,
}

#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct Board {
    pub tab: u8,
    pub rows: Vec<Row>,
    pub mine: Mine,
}

/// Thứ tự trong bảng: giá trị lớn trước; bằng nhau thì đạt trước xếp trên; vẫn bằng thì mã nhân vật nhỏ
/// (tạo trước) trước, để thứ tự không bao giờ đổi giữa hai lần hỏi.
pub fn order(a: (u32, u64, i64), b: (u32, u64, i64)) -> Ordering {
    b.0.cmp(&a.0).then(a.1.cmp(&b.1)).then(a.2.cmp(&b.2))
}

/// Top `limit` của tab có nguồn `src` (bản bộ nhớ; PostgreSQL dùng cùng thứ tự trong SQL).
pub fn top(src: Source, entries: &[Entry], limit: usize) -> Vec<Row> {
    let mut keyed: Vec<(u32, u64, &Entry)> = entries
        .iter()
        .filter_map(|e| e.key(src).map(|(v, at)| (v, at, e)))
        .collect();
    keyed.sort_by(|a, b| order((a.0, a.1, a.2.id), (b.0, b.1, b.2.id)));
    keyed
        .into_iter()
        .take(limit)
        .enumerate()
        .map(|(i, (value, at, e))| Row {
            rank: i as u32 + 1,
            id: e.id,
            name: e.name.clone(),
            value,
            at,
        })
        .collect()
}

/// Hạng của `me` trên cả server (có thể ngoài top 100, như game gốc: "hạng 1094").
pub fn mine(src: Source, entries: &[Entry], me: i64) -> Mine {
    let Some((value, at)) = entries.iter().find(|e| e.id == me).and_then(|e| e.key(src)) else {
        return Mine::default();
    };
    let ahead = entries
        .iter()
        .filter_map(|e| e.key(src).map(|(v, t)| (v, t, e.id)))
        .filter(|&k| order(k, (value, at, me)) == Ordering::Less)
        .count();
    Mine {
        rank: ahead as u32 + 1,
        value,
        at,
    }
}

/// Giá trị tab Cường hoá: tổng cấp cường hoá của mọi món đang mặc (cả món hỏng).
pub fn total_plus(equipment: &[Equipped]) -> u32 {
    equipment.iter().map(|e| e.plus as u32).sum()
}

#[cfg(test)]
mod tests;
