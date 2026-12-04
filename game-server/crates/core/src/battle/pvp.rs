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
