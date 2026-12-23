//! Sát thương người đánh người (Khiêu chiến ở Đấu Trường). MỌI số của trận hai người chơi nằm ở đây, chỉ trận `Battle::pvp`
//! dùng; trận đánh quái vẫn dùng [`super::hit3`] với `[battle]` của world.toml.
//!
//! [Chưa đo đủ] Công thức đánh quái không khớp trận người đánh người (CS1, DT2): cấp 105 (Tấn công 693) đánh cấp 121
//! (P.Thủ 444) ra 234 mà công thức đánh quái ra 155; cấp 121 (Tấn công 655) đánh cấp 105 (P.Thủ 163) ra 376 mà công thức ra
//! 462. Tạm dùng cách hợp với số đo nhất: bỏ hệ số cấp, hằng số P.Thủ 227 (CS1: 234 và 381; PK1 cùng người đánh, P.Thủ bên bị
//! đánh 144 và 120: 401 và 428, đo 397 và 396). PK1 cho thấy P.Thủ ít ảnh hưởng hơn công thức này, và cởi vũ khí lại đánh
//! mạnh hơn: công thức thật chưa tìm ra (docs/app/events/20-dau-truong.md#khiêu-chiến-tự-do,
//! game-server/docs/rules/arena.md#sát-thương). Đo thêm thì sửa ở đây.

use super::Fighter;
use crate::data::BattleRules;

/// Mỗi cấp chênh đổi bấy nhiêu phần sát thương [Chưa đo đủ: CS1 khớp nhất khi bỏ hệ số cấp; đánh quái dùng 0,0175].
pub const PVP_LEVEL_GAP: f64 = 0.0;
/// Hằng số P.Thủ: sát thương × K / (K + P.Thủ) [Chưa đo đủ: suy từ CS1; đánh quái dùng 200].
pub const PVP_DEFENSE_K: f64 = 227.0;

/// Đòn 3 kiếm của `a` vào `d` khi cả hai là người chơi, chưa tính hụt, chí mạng, nộ, hấp thụ (như [`super::hit3`]).
pub fn pvp_hit3(a: &Fighter, d: &Fighter) -> f64 {
    let gap = a.level as f64 - d.level as f64;
    let defense = d.defense as f64 * (100 - a.pierce.min(100)) as f64 / 100.0;
    a.attack as f64 * (1.0 + PVP_LEVEL_GAP * gap).max(0.1) * PVP_DEFENSE_K
        / (PVP_DEFENSE_K + defense)
}

/// Một bên đánh bên kia trong trận hai người chơi, tính sẵn từ chỉ số lúc vào trận (máu đầy, nội lực và nộ 0) cho trang
/// quản trị (`POST /sim/pvp`). Theo đúng [`super::miss_chance`], [`pvp_hit3`] và thứ tự hụt → cản đòn → chí mạng → hấp
/// thu của trận; chưa tính nộ đầy, kỹ năng, tim hồi máu, hồi sinh.
#[derive(Debug, Clone, Copy, PartialEq)]
pub struct Preview {
    /// Đòn kiếm của bên đánh hụt (0..1).
    pub miss: f64,
    /// Đòn không hụt bị bên kia cản hết (0..1).
    pub blocked: f64,
    /// Chí mạng (0..1).
    pub crit: f64,
    /// Một đòn 3 kiếm trúng, không chí mạng, đã trừ hấp thu của bên kia.
    pub hit3: u32,
    /// Như `hit3` khi chí mạng.
    pub crit3: u32,
    /// Trung bình một lần ăn 3 kiếm, tính cả hụt, cản đòn, chí mạng.
    pub expected3: f64,
    /// Số lần ăn 3 kiếm trung bình để máu bên kia từ đầy về 0; `None` khi không gây được sát thương.
    pub strikes: Option<u32>,
}

/// Sát thương đòn 3 kiếm nhân `mul` (chí mạng) rồi trừ hấp thu, như `sword_hit` rồi phần hấp thu của `Battle::turn`.
fn landed(h: f64, mul: f64, absorb: u32) -> u32 {
    let d = ((h * mul).round() as u32).max(1);
    if absorb == 0 {
        return d;
    }
    ((d as f64 * (100 - absorb.min(100)) as f64 / 100.0).round() as u32).max(1)
}

pub fn preview(a: &Fighter, d: &Fighter, r: &BattleRules) -> Preview {
    let miss = super::miss_chance(a, d, r);
    let blocked = d.block.min(100) as f64 / 100.0;
    let crit = super::crit_chance(a, d, r) / 100.0;
    let h = pvp_hit3(a, d);
    let (hit3, crit3) = if a.attack == 0 {
        (0, 0)
    } else {
        (
            landed(h, 1.0, d.absorb),
            landed(h, r.crit_multiplier, d.absorb),
        )
    };
    let expected3 =
        (1.0 - miss) * (1.0 - blocked) * ((1.0 - crit) * hit3 as f64 + crit * crit3 as f64);
    let strikes = (expected3 > 0.0).then(|| (d.max_hp as f64 / expected3).ceil() as u32);
    Preview {
        miss,
        blocked,
        crit,
        hit3,
        crit3,
        expected3,
        strikes,
    }
}

/// Số lần ăn một hàng 3 viên để thanh từ 0 tới `full` khi mỗi viên thêm `per`; `None` khi một hàng không thêm gì.
pub fn rows_to_fill(per: f64, full: u32) -> Option<u32> {
    let row = (3.0 * per).round();
    (row >= 1.0).then(|| (full as f64 / row).ceil() as u32)
}
