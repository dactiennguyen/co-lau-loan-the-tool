//! `[arena.ranked]` của `data/world.toml`: Đấu Trường xếp hạng (lịch phiên, điểm, ghép, thưởng ngày, chữ các dòng của
//! Lôi Đài Quan). Luật: docs/rules/arena.md#đấu-trường-xếp-hạng

use std::collections::HashSet;

use serde::{Deserialize, Serialize};

use crate::data::{Catalog, NAME_MAX, REWARD_ITEMS_MAX, XU_MAX};
use crate::welfare::Gift;

use super::{Bracket, Weekday};

/// Lịch rỗng (`days = []`) là tắt: các dòng xếp hạng của Lôi Đài Quan báo "chưa mở" như mọi việc chưa có.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct RankedRules {
    /// Thứ có phiên: 1 thứ Hai … 7 Chủ nhật, giờ Việt Nam (DT5: Chủ nhật không có phiên, "Phiên kế: thứ Hai").
    pub days: Vec<u8>,
    /// Giờ mở `HH:MM` (Luật: "20:00-20:45").
    pub start: String,
    /// Phiên dài bấy nhiêu phút.
    pub minutes: u32,
    /// Điểm đầu tuần (Luật: "Mỗi tuần bắt đầu 1.000 điểm").
    pub start_points: u32,
    /// Hệ số Elo [project đặt; gói cấu hình `s2c/1269 0x64` có số 20].
    pub k: u32,
    /// Ghép: chênh điểm cho phép lúc mới vào hàng, cộng thêm mỗi giây chờ, tối đa [project đặt].
    pub gap: u32,
    pub gap_per_sec: u32,
    pub gap_max: u32,
    /// Hết trận bấy nhiêu giây thì tự vào lại hàng chờ (DT5: khoảng 5 giây).
    pub requeue_secs: u32,
    /// Lỡ bấy nhiêu lượt trong một trận là thua; lỡ ít hơn một lượt thì báo trước (DT5: 2 lượt báo, lượt thứ 3 xử thua).
    pub miss_limit: u8,
    /// Đủ bấy nhiêu trận một phiên thì có thưởng ngày (Luật: 3).
    pub daily_matches: u16,
    /// Số trận một tuần để được xếp hạng tuần (Luật: 15); đợt 1 chỉ hiện trong "Điểm của tôi" và trạng thái.
    pub week_matches: u16,
    /// Thưởng ngày theo bậc 1–4 (Thưởng: 800/1.300/2.000/2.800 Xu khóa + 3 Lệnh bài 716, đều khoá).
    pub daily_rewards: Vec<Gift>,
    /// Bốn dòng của `[arena] judge_npc` (DT5: dòng 0–3).
    pub signup_label: String,
    pub leave_label: String,
    pub points_label: String,
    pub board_label: String,
}

impl Default for RankedRules {
    fn default() -> Self {
        let gift = |xu_khoa| Gift {
            xu_khoa,
            items: vec![(716, 3)],
        };
        RankedRules {
            days: vec![1, 2, 3, 4, 5, 6],
            start: "20:00".into(),
            minutes: 45,
            start_points: 1000,
            k: 20,
            gap: 50,
            gap_per_sec: 10,
            gap_max: 1000,
            requeue_secs: 5,
            miss_limit: 3,
            daily_matches: 3,
            week_matches: 15,
            daily_rewards: vec![gift(800), gift(1300), gift(2000), gift(2800)],
            signup_label: "Báo danh".into(),
            leave_label: "Rời hàng chờ".into(),
            points_label: "Điểm của tôi".into(),
            board_label: "Bảng xếp hạng".into(),
        }
    }
}

impl RankedRules {
    pub fn enabled(&self) -> bool {
        !self.days.is_empty()
    }

    /// Có phiên vào thứ `d`.
    pub fn has_day(&self, d: Weekday) -> bool {
        self.days.contains(&d.id())
    }

    /// Phút trong ngày của giờ mở; `None` khi `start` không đúng dạng `HH:MM` (đúng hai chữ số ASCII mỗi bên, giờ 0–23, phút
    /// 0–59).
    pub fn start_minute(&self) -> Option<u32> {
        let &[h1, h2, b':', m1, m2] = self.start.as_bytes() else {
            return None;
        };
        let digit = |c: u8| c.is_ascii_digit().then(|| (c - b'0') as u32);
        let (h, m) = (digit(h1)? * 10 + digit(h2)?, digit(m1)? * 10 + digit(m2)?);
        (h < 24 && m < 60).then_some(h * 60 + m)
    }
}

pub(crate) fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.arena.ranked;
    if !r.enabled() {
        return;
    }
    let mut seen = HashSet::new();
    if r.days
        .iter()
        .any(|d| !Weekday::is_valid_id(*d) || !seen.insert(*d))
    {
        out.push("arena.ranked: days là các thứ 1–7 (1 thứ Hai), không trùng".into());
    }
    if r.start_minute().is_none() {
        out.push(format!(
            "arena.ranked: start \"{}\" phải có dạng HH:MM",
            r.start
        ));
    }
    if !(1..1440).contains(&r.minutes) {
        out.push("arena.ranked: minutes phải từ 1 tới 1439".into());
    }
    if r.start_points == 0 || r.start_points > 1_000_000 || r.k == 0 || r.k > 1000 {
        out.push("arena.ranked: start_points cần 1–1.000.000, k cần 1–1000".into());
    }
    if r.gap_max < r.gap {
        out.push("arena.ranked: gap_max phải ≥ gap".into());
    }
    if r.requeue_secs > 3600 || r.miss_limit == 0 || r.daily_matches == 0 {
        out.push("arena.ranked: requeue_secs tối đa 3600, miss_limit và daily_matches từ 1".into());
    }
    if r.daily_rewards.len() != Bracket::ALL.len() {
        out.push(format!(
            "arena.ranked: daily_rewards cần đúng {} phần (bậc 1–{})",
            Bracket::ALL.len(),
            Bracket::ALL.len()
        ));
    }
    for (i, g) in r.daily_rewards.iter().enumerate() {
        if g.xu_khoa > XU_MAX || g.items.len() > REWARD_ITEMS_MAX {
            out.push(format!(
                "arena.ranked: thưởng bậc {} quá {XU_MAX} Xu khóa hay quá {REWARD_ITEMS_MAX} món",
                i + 1
            ));
        }
        for &(id, qty) in &g.items {
            if cat.item(id).is_none() || qty == 0 {
                out.push(format!(
                    "arena.ranked: thưởng bậc {}: vật phẩm {id} không có hay số lượng 0",
                    i + 1
                ));
            }
        }
    }
    for (what, label) in [
        ("signup_label", &r.signup_label),
        ("leave_label", &r.leave_label),
        ("points_label", &r.points_label),
        ("board_label", &r.board_label),
    ] {
        if label.trim().is_empty() || label.chars().count() > NAME_MAX {
            out.push(format!(
                "arena.ranked: {what} phải có, tối đa {NAME_MAX} ký tự"
            ));
        }
    }
}
