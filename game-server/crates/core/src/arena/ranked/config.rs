//! `[arena.ranked]` của `data/world.toml`: Đấu Trường xếp hạng (lịch phiên, điểm, ghép, thưởng ngày, chữ các dòng của
//! Lôi Đài Quan). Luật: docs/rules/arena.md#đấu-trường-xếp-hạng

use std::collections::HashSet;

use serde::{Deserialize, Serialize};

use crate::data::{Catalog, NAME_MAX, REWARD_ITEMS_MAX, XU_MAX};
use crate::items::RewardItem;
use crate::welfare::Gift;

use super::{Bracket, Weekday};

/// Hạng cuối lớn nhất có thưởng tuần (kiểm dữ liệu).
const WEEKLY_TOP_MAX: u32 = 100;
/// Danh vọng một lần thưởng tối đa (kiểm dữ liệu) [project đặt].
const FAME_GAIN_MAX: u32 = 1_000_000;

/// Một mốc thưởng tuần: các hạng từ sau mốc trước tới `to`. Mỗi mảng theo bậc 1–4.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct WeeklyTier {
    /// Hạng cuối của mốc (1, 2, 3, 5, 10).
    pub to: u32,
    /// Xu theo bậc [Thưởng]; hạng k chỉ nhận Xu khi bậc có từ 2k người được xếp hạng, không thì cùng số bằng Xu khóa (Luật).
    pub xu: Vec<u64>,
    /// Vật phẩm theo bậc, vào thư (khoá, trừ món đặt không khoá: `items::RewardItem`): Lệnh bài [Thưởng], Kim Thạch, Huyết Thạch, trứng [Thưởng: có, số lượng project đặt],
    /// thẻ danh hiệu 7 ngày (723–725 hạng 1–3 [Mô tả game], 737 hạng 4–10 [project đặt]; docs/rules/arena.md#danh-hiệu).
    pub items: Vec<Vec<RewardItem>>,
    /// Danh vọng cộng thẳng vào nhân vật khi gửi thư (Thưởng: 100/60/40/30/20, mọi bậc; docs/rules/arena.md#danh-vọng).
    #[serde(default)]
    pub fame: u32,
}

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
    /// Danh vọng của thưởng ngày, mọi bậc, cộng thẳng vào nhân vật khi gửi thư (Thưởng: "+10 danh vọng mỗi ngày").
    pub daily_fame: u32,
    /// Số đối thủ khác nhau tối thiểu trong tuần để được xếp hạng tuần (Luật: "Cần gặp ít nhất 5 đối thủ khác nhau trong tuần").
    pub week_opponents: u16,
    /// Thưởng tuần theo mốc hạng, mốc nhỏ trước (Thưởng: top 10 mỗi bậc; hạng 1, 2, 3, 4-5, 6-10). Rỗng: không có thưởng tuần.
    pub weekly_rewards: Vec<WeeklyTier>,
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
            items: vec![RewardItem::locked(716, 3)],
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
            daily_fame: 10,
            week_opponents: 5,
            weekly_rewards: default_weekly(),
            signup_label: "Báo danh".into(),
            leave_label: "Rời hàng chờ".into(),
            points_label: "Điểm của tôi".into(),
            board_label: "Bảng xếp hạng".into(),
        }
    }
}

/// Thưởng tuần mặc định (như `[arena.ranked] weekly_rewards` của world.toml). Xu, Lệnh bài [Thưởng]; Kim Thạch (9) hạng 1–3,
/// Huyết Thạch (10) hạng 1–3 từ bậc 51-100, trứng Thần Ưng (5) hạng 1 [Thưởng có, món và số lượng project đặt]; danh vọng
/// 100/60/40/30/20 [Thưởng]; thẻ danh hiệu 7 ngày 723/724/725 hạng 1–3 [Mô tả game], 737 hạng 4–10 [project đặt].
fn default_weekly() -> Vec<WeeklyTier> {
    let tier =
        |to, xu: [u64; 4], tokens: u16, stones: u16, egg: bool, fame: u32, card: u32| WeeklyTier {
            to,
            fame,
            xu: xu.to_vec(),
            items: Bracket::ALL
                .iter()
                .map(|b| {
                    let mut v = vec![(716, tokens)];
                    if stones > 0 {
                        v.push((9, stones));
                        if *b != Bracket::From30 {
                            v.push((10, stones));
                        }
                    }
                    if egg {
                        v.push((5, 1));
                    }
                    v.push((card, 1));
                    v.into_iter().map(RewardItem::from).collect()
                })
                .collect(),
        };
    vec![
        tier(1, [30_000, 50_000, 80_000, 100_000], 40, 3, true, 100, 723),
        tier(2, [25_000, 40_000, 60_000, 80_000], 30, 2, false, 60, 724),
        tier(3, [20_000, 30_000, 50_000, 70_000], 20, 1, false, 40, 725),
        tier(5, [15_000, 25_000, 40_000, 60_000], 15, 0, false, 30, 737),
        tier(10, [10_000, 20_000, 30_000, 50_000], 10, 0, false, 20, 737),
    ]
}

impl RankedRules {
    /// Mốc thưởng tuần của hạng `rank` (từ 1); `None` ngoài các mốc.
    pub fn weekly_tier(&self, rank: u32) -> Option<&WeeklyTier> {
        if rank == 0 {
            return None;
        }
        self.weekly_rewards.iter().find(|t| rank <= t.to)
    }

    /// Số hạng có thưởng tuần (hạng cuối của mốc cuối).
    pub fn weekly_top(&self) -> u32 {
        self.weekly_rewards.last().map_or(0, |t| t.to)
    }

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
    if r.daily_fame > FAME_GAIN_MAX {
        out.push(format!("arena.ranked: daily_fame tối đa {FAME_GAIN_MAX}"));
    }
    for (i, g) in r.daily_rewards.iter().enumerate() {
        if g.xu_khoa > XU_MAX || g.items.len() > REWARD_ITEMS_MAX {
            out.push(format!(
                "arena.ranked: thưởng bậc {} quá {XU_MAX} Xu khóa hay quá {REWARD_ITEMS_MAX} món",
                i + 1
            ));
        }
        for &RewardItem { item: id, qty, .. } in &g.items {
            if cat.item(id).is_none() || qty == 0 {
                out.push(format!(
                    "arena.ranked: thưởng bậc {}: vật phẩm {id} không có hay số lượng 0",
                    i + 1
                ));
            }
        }
    }
    let mut last = 0;
    for t in &r.weekly_rewards {
        let at = format!("arena.ranked: weekly_rewards to = {}", t.to);
        if t.to <= last || t.to > WEEKLY_TOP_MAX {
            out.push(format!(
                "{at}: các mốc phải tăng dần, từ 1, tới hạng {WEEKLY_TOP_MAX}"
            ));
        }
        last = t.to;
        if t.xu.len() != Bracket::ALL.len() || t.items.len() != Bracket::ALL.len() {
            out.push(format!(
                "{at}: xu và items cần đúng {} phần (bậc 1–{})",
                Bracket::ALL.len(),
                Bracket::ALL.len()
            ));
        }
        if t.fame > FAME_GAIN_MAX {
            out.push(format!("{at}: fame tối đa {FAME_GAIN_MAX}"));
        }
        if t.xu.iter().any(|&x| x > XU_MAX) {
            out.push(format!("{at}: Xu tối đa {XU_MAX}"));
        }
        for items in &t.items {
            if items.len() > REWARD_ITEMS_MAX {
                out.push(format!("{at}: quá {REWARD_ITEMS_MAX} món"));
            }
            for &RewardItem { item: id, qty, .. } in items {
                if cat.item(id).is_none() || qty == 0 {
                    out.push(format!("{at}: vật phẩm {id} không có hay số lượng 0"));
                }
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
