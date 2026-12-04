//! `[[open]]` của `data/world.toml`: món đập hay mở được, phí, bảng quà. Luật: docs/rules/open.md#cấu-hình

use crate::common::Quality;
use std::collections::HashSet;

use serde::Deserialize;

use crate::data::{Catalog, EquipSlot, XU_MAX};
use crate::smith::PLUS_MAX;
use crate::wallet::Currency;

const GIFTS_MAX: usize = 50;
const QTY_MAX: u32 = 999;
const MONEY_MAX: u32 = 1_000_000;
const POOLS_MAX: usize = 20;
const POOL_ITEMS_MAX: usize = 200;
/// Cấp nhân vật cao nhất một bảng được đòi.
const LEVEL_MAX: u16 = 1000;

fn one() -> u32 {
    1
}

/// Như phẩm chất mặc định của đồ rơi (`DropRoll::quality`, docs/rules/drops.md#bảng-đồ-rơi): 1 Hiếm.
fn rare() -> u8 {
    1
}

/// Một phần quà, chọn theo `weight`: hoặc `item` (hay tiền 40–42) với số lượng bốc đều trong `min..=max`, hoặc `gear`
/// (một trang bị theo cấp, giới tính và hệ của nhân vật).
#[derive(Debug, Clone, PartialEq, Eq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct OpenGift {
    pub weight: u32,
    #[serde(default)]
    pub item: Option<u32>,
    #[serde(default = "one")]
    pub min: u32,
    #[serde(default = "one")]
    pub max: u32,
    #[serde(default)]
    pub gear: Option<GearGift>,
}

impl OpenGift {
    pub fn item(weight: u32, item: u32, min: u32, max: u32) -> Self {
        OpenGift {
            weight,
            item: Some(item),
            min,
            max,
            gear: None,
        }
    }
}

/// Quà là một trang bị: chọn `pools` theo cấp nhân vật (dòng cuối có `min_level` ≤ cấp), lọc món đúng giới tính
/// (món không giới tính luôn được), bốc đều; món ra mang hệ của nhân vật, cường hoá `plus`, phẩm chất `quality`.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct GearGift {
    pub plus: u8,
    #[serde(default = "rare")]
    pub quality: u8,
    pub pools: Vec<GearPool>,
}

#[derive(Debug, Clone, PartialEq, Eq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct GearPool {
    /// Cấp nhân vật thấp nhất dùng bảng này.
    pub min_level: u16,
    pub items: Vec<u32>,
}

impl GearGift {
    /// Bảng của nhân vật cấp `level`; `None` khi thấp hơn mọi bảng.
    pub fn pool(&self, level: u16) -> Option<&GearPool> {
        self.pools.iter().rev().find(|p| p.min_level <= level)
    }
}

#[derive(Debug, Clone, PartialEq, Eq, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct OpenDef {
    pub item: u32,
    pub fee: u64,
    /// 0 Xu, 1 Xu khóa, 2 Lượng (như loại tiền trong gói tin).
    pub currency: u8,
    /// Cấp nhân vật thấp nhất được mở (cấp mặc của món ở game gốc); 0 là không đòi.
    #[serde(default)]
    pub level: u16,
    pub gifts: Vec<OpenGift>,
}

impl OpenDef {
    pub fn currency(&self) -> Currency {
        Currency::from_u8(self.currency).unwrap_or(Currency::XuKhoa)
    }

    pub fn total_weight(&self) -> u64 {
        self.gifts.iter().map(|g| g.weight as u64).sum()
    }
}

/// Món mặc được của giới tính `gender` (0 nam, 1 nữ): món không giới tính hay đúng giới tính.
pub fn fits_gender(cat: &Catalog, item: u32, gender: u8) -> bool {
    cat.item(item)
        .and_then(|i| i.equip.as_ref())
        .is_some_and(|e| e.gender.is_none_or(|g| g == gender))
}

fn gear_problems(cat: &Catalog, at: &str, o: &OpenDef, g: &GearGift, out: &mut Vec<String>) {
    if g.plus > PLUS_MAX {
        out.push(format!("{at}: gear plus {} ngoài 0..={PLUS_MAX}", g.plus));
    }
    if !Quality::is_valid_id(g.quality) {
        out.push(format!("{at}: gear quality {} ngoài 0..=3", g.quality));
    }
    if g.pools.is_empty() || g.pools.len() > POOLS_MAX {
        out.push(format!("{at}: gear cần 1–{POOLS_MAX} bảng"));
    }
    if g.pools.windows(2).any(|w| w[0].min_level >= w[1].min_level) {
        out.push(format!("{at}: gear pools phải xếp min_level tăng dần"));
    }
    if let Some(first) = g.pools.first() {
        if first.min_level > o.level.max(1) {
            out.push(format!(
                "{at}: bảng gear đầu cần min_level ≤ level của món ({}), đang {}",
                o.level.max(1),
                first.min_level
            ));
        }
    }
    for p in &g.pools {
        let pat = format!("{at}: gear min_level {}", p.min_level);
        if p.items.is_empty() || p.items.len() > POOL_ITEMS_MAX {
            out.push(format!("{pat}: cần 1–{POOL_ITEMS_MAX} món"));
        }
        if p.min_level > LEVEL_MAX {
            out.push(format!("{pat}: min_level quá {LEVEL_MAX}"));
        }
        for &id in &p.items {
            let Some(eq) = cat.item(id).and_then(|i| i.equip.as_ref()) else {
                out.push(format!("{pat}: món {id} không có hay không phải trang bị"));
                continue;
            };
            if matches!(eq.slot, EquipSlot::Pet | EquipSlot::Wing) {
                out.push(format!("{pat}: món {id} là thú cưng hay cánh"));
            }
            if eq.level > p.min_level {
                out.push(format!(
                    "{pat}: món {id} cấp mặc {} cao hơn min_level",
                    eq.level
                ));
            }
        }
        for gender in [0, 1] {
            if !p.items.iter().any(|&id| fits_gender(cat, id, gender)) {
                out.push(format!("{pat}: không có món nào cho giới tính {gender}"));
            }
        }
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let mut seen = HashSet::new();
    for o in &cat.opens {
        if !seen.insert(o.item) {
            out.push(format!("open {}: khai hai lần", o.item));
        }
        def_problems(cat, o, out);
    }
}

/// Bảng mặc định ([`defaults`]) dùng được với dữ liệu `cat`: bỏ bảng có món, quà hay trang bị không có trong dữ liệu.
pub fn usable_defaults(cat: &Catalog) -> Vec<OpenDef> {
    defaults()
        .into_iter()
        .filter(|o| {
            let mut p = Vec::new();
            def_problems(cat, o, &mut p);
            p.is_empty()
        })
        .collect()
}

fn def_problems(cat: &Catalog, o: &OpenDef, out: &mut Vec<String>) {
    let at = format!("open {}", o.item);
    if cat.item(o.item).is_none() {
        out.push(format!("{at}: vật phẩm không có"));
    }
    if Currency::from_u8(o.currency).is_none() {
        out.push(format!("{at}: currency {} ngoài 0..=2", o.currency));
    }
    if o.fee > XU_MAX {
        out.push(format!("{at}: phí quá {XU_MAX}"));
    }
    if o.level > LEVEL_MAX {
        out.push(format!("{at}: level quá {LEVEL_MAX}"));
    }
    if o.gifts.is_empty() || o.gifts.len() > GIFTS_MAX || o.total_weight() == 0 {
        out.push(format!("{at}: cần 1–{GIFTS_MAX} phần quà, tổng weight > 0"));
    }
    for g in &o.gifts {
        match (g.item, &g.gear) {
            (Some(item), None) => {
                let most = if Currency::of_item(item).is_some() {
                    MONEY_MAX
                } else if cat.item(item).is_some() {
                    QTY_MAX
                } else {
                    out.push(format!("{at}: quà {item} không có"));
                    continue;
                };
                if g.min == 0 || g.min > g.max || g.max > most {
                    out.push(format!("{at}: quà {item} cần 1 ≤ min ≤ max ≤ {most}"));
                }
            }
            (None, Some(gear)) => {
                if g.min != 1 || g.max != 1 {
                    out.push(format!("{at}: quà gear luôn 1 món, bỏ min, max"));
                }
                gear_problems(cat, &at, o, gear, out);
            }
            _ => out.push(format!("{at}: mỗi phần quà cần đúng một trong item, gear")),
        }
    }
}

/// Bảng mặc định trong code: dùng khi `world.toml` không khai `[[open]]` nào (bỏ bảng có món không có trong dữ liệu).
/// Giống hệt `[[open]]` của `data/world.toml` (test `the_builtin_world_uses_the_code_tables`). Trứng Gà, Linh Điểu đo; trứng
/// khác, Bình Huyết Linh, các rương suy luận 04/12 (docs/rules/open.md#bảng-suy-luận).
pub fn defaults() -> Vec<OpenDef> {
    let item = OpenGift::item;
    let gear = |plus: u8, pools: Vec<(u16, Vec<u32>)>| OpenGift {
        weight: 1,
        item: None,
        min: 1,
        max: 1,
        gear: Some(GearGift {
            plus,
            quality: rare(),
            pools: pools
                .into_iter()
                .map(|(min_level, items)| GearPool { min_level, items })
                .collect(),
        }),
    };
    let def = |item: u32, fee: u64, currency: u8, level: u16, gifts: Vec<OpenGift>| OpenDef {
        item,
        fee,
        currency,
        level,
        gifts,
    };
    vec![
        // Trứng Gà
        def(
            10003,
            500,
            1,
            0,
            vec![
                item(634, 41, 250, 400), // Xu khóa
                item(166, 10002, 1, 1),  // Búa Sửa Chữa
                item(59, 10001, 1, 1),   // Kim Đan Dược
                item(51, 0, 1, 1),       // Hoàn Linh Dược
                item(46, 413, 1, 1),     // Đá cấp 3
                item(20, 9, 1, 1),       // Kim Thạch
                item(9, 10, 1, 1),       // Huyết Thạch
                item(8, 21, 1, 1),       // Băng Tâm
                item(7, 10004, 1, 1),    // Trứng Linh Điểu
            ],
        ),
        // Trứng Linh Điểu
        def(
            10004,
            2000,
            1,
            0,
            vec![
                item(562, 41, 1302, 2195), // Xu khóa
                item(107, 10002, 4, 4),    // Búa Sửa Chữa
                item(83, 10002, 3, 3),     // Búa Sửa Chữa
                item(66, 0, 2, 2),         // Hoàn Linh Dược
                item(50, 0, 3, 3),         // Hoàn Linh Dược
                item(33, 414, 1, 1),       // Đá cấp 4
                item(33, 10001, 3, 3),     // Kim Đan Dược
                item(33, 10001, 2, 2),     // Kim Đan Dược
                item(17, 9, 2, 2),         // Kim Thạch
                item(8, 9, 1, 1),          // Kim Thạch
                item(8, 21, 1, 1),         // Băng Tâm
            ],
        ),
        // Trứng Thần Ưng
        def(
            5,
            5000,
            0,
            0,
            vec![
                item(620, 416, 1, 2),   // Đá cấp 6
                item(100, 10002, 5, 6), // Búa Sửa Chữa
                item(80, 0, 3, 4),      // Hoàn Linh Dược
                item(80, 10001, 3, 4),  // Kim Đan Dược
                item(55, 9, 2, 3),      // Kim Thạch
                item(30, 10, 1, 2),     // Huyết Thạch
                item(20, 21, 1, 2),     // Băng Tâm
                item(15, 417, 1, 1),    // Đá cấp 7
            ],
        ),
        // Trứng Phượng Hoàng
        def(
            6,
            15000,
            0,
            0,
            vec![
                item(550, 416, 2, 5),   // Đá cấp 6
                item(180, 417, 1, 1),   // Đá cấp 7
                item(70, 10002, 8, 10), // Búa Sửa Chữa
                item(50, 0, 5, 6),      // Hoàn Linh Dược
                item(50, 10001, 5, 6),  // Kim Đan Dược
                item(40, 9, 3, 5),      // Kim Thạch
                item(30, 10, 2, 3),     // Huyết Thạch
                item(20, 21, 3, 4),     // Băng Tâm
                item(10, 418, 1, 1),    // Đá cấp 8
            ],
        ),
        // Trứng Thần Long
        def(
            12,
            35000,
            0,
            0,
            vec![
                item(550, 417, 2, 3), // Đá cấp 7
                item(150, 416, 4, 6), // Đá cấp 6
                item(80, 9, 5, 8),    // Kim Thạch
                item(60, 10, 3, 5),   // Huyết Thạch
                item(60, 21, 4, 6),   // Băng Tâm
                item(40, 13, 1, 1),   // Lông Vũ
                item(40, 14, 1, 1),   // Vuốt Quỷ
                item(20, 418, 1, 1),  // Đá cấp 8
            ],
        ),
        // Bình Huyết Linh (Đầy)
        def(
            17,
            0,
            0,
            0,
            vec![
                item(40, 9, 15, 30),  // Kim Thạch
                item(40, 10, 15, 30), // Huyết Thạch
                item(10, 13, 1, 1),   // Lông Vũ
                item(10, 14, 1, 1),   // Vuốt Quỷ
            ],
        ),
        // Rương nguyên liệu hiếm
        def(
            642,
            0,
            0,
            0,
            vec![
                item(50, 13, 1, 1), // Lông Vũ
                item(50, 14, 1, 1), // Vuốt Quỷ
            ],
        ),
        // Rương Đá Nâng Cấp
        def(
            730,
            0,
            0,
            0,
            vec![
                item(70, 416, 1, 1), // Đá cấp 6
                item(25, 417, 1, 1), // Đá cấp 7
                item(5, 418, 1, 1),  // Đá cấp 8
            ],
        ),
        // Lam Thiết Bảo Rương
        def(
            720,
            0,
            0,
            51,
            vec![gear(
                12,
                vec![
                    (
                        51,
                        vec![
                            60, 63, 69, 72, 75, 78, 111, 114, 120, 123, 127, 130, 175, 178, 179,
                            187, 188, 226, 227, 229, 238, 239, 277, 278, 283, 286, 287, 299, 302,
                            548, 555, 560, 565, 574, 581, 354, 357, 363, 366, 369, 372, 682, 683,
                            684, 685, 686, 687, 688, 689, 690, 691, 706, 707, 708, 709, 710, 711,
                        ],
                    ),
                    (
                        101,
                        vec![
                            84, 87, 90, 93, 138, 141, 144, 183, 186, 189, 192, 240, 243, 282, 288,
                            294, 297, 300, 303, 381, 384, 387, 390, 692, 693, 694, 695, 697, 698,
                            712, 713, 714, 715,
                        ],
                    ),
                ],
            )],
        ),
        // Tử Kim Bảo Rương
        def(
            721,
            0,
            0,
            101,
            vec![gear(
                14,
                vec![(
                    101,
                    vec![
                        84, 87, 90, 93, 138, 141, 144, 183, 186, 189, 192, 240, 243, 282, 288, 294,
                        297, 300, 303, 381, 384, 387, 390, 692, 693, 694, 695, 697, 698, 712, 713,
                        714, 715,
                    ],
                )],
            )],
        ),
        // Xích Long Bảo Rương
        def(
            722,
            0,
            0,
            101,
            vec![gear(
                16,
                vec![(
                    101,
                    vec![
                        84, 87, 90, 93, 138, 141, 144, 183, 186, 189, 192, 240, 243, 282, 288, 294,
                        297, 300, 303, 381, 384, 387, 390, 692, 693, 694, 695, 697, 698, 712, 713,
                        714, 715,
                    ],
                )],
            )],
        ),
    ]
}
