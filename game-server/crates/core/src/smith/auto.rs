//! Tự chọn đá cho Nâng cấp (chủ game 29/12; game gốc không có): server chọn đá trong túi cho lần nâng của một món, app đặt
//! vào cửa sổ rồi hỏi giá như khi người chơi tự đặt. Luật: docs/rules/smith.md#tự-chọn-đá.

use super::{equip_slot, near_smith, need_for, upgrade_item, upgrade_rate, SmithError};
use crate::action::GameError;
use crate::data::{Catalog, STONE_MAX};
use crate::model::Player;

/// Số nút tìm kiếm nhiều nhất của một lần chọn; vượt thì lấy cách tốt nhất đã thấy. Người chơi thường có 3–5 cấp đá nên
/// không bao giờ tới.
const SEARCH_BUDGET: u32 = 200_000;

/// Một chồng đá trong túi.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct StoneStack {
    pub slot: u8,
    /// 1..=`STONE_MAX`.
    pub level: u8,
    pub qty: u16,
    pub locked: bool,
}

/// Kết quả Tự chọn đá.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct AutoStones {
    /// `(ô túi, số viên)`, cấp cao trước; trong một cấp, chồng khoá trước rồi tới ô nhỏ trước.
    pub picks: Vec<(u8, u16)>,
    /// Tỉ lệ của các viên này (%).
    pub rate: u32,
    /// Đạt tỉ lệ cao nhất của lần nâng này (trần của bậc, Cẩn thận thì sau khi nhân).
    pub best: bool,
}

/// Chọn đá cho lần nâng món ở ô `item`, [Cẩn thận] khi `careful`: ít giá trị đá nhất mà vẫn đạt tỉ lệ cao nhất, không quá
/// `upgrade_stones` viên; bằng giá trị thì dùng nhiều viên cấp thấp hơn. Túi không đủ thì lấy các viên cấp cao nhất (tỉ lệ cao
/// nhất có thể). Đá khoá dùng trước đá không khoá cùng cấp (chủ game 29/12): món nâng thành công luôn khoá.
pub fn auto_stones(
    cat: &Catalog,
    p: &Player,
    item: u8,
    careful: bool,
) -> Result<AutoStones, GameError> {
    near_smith(cat, p)?;
    let (it, def) = upgrade_item(cat, p, item)?;
    let sm = &cat.smith;
    let slot = equip_slot(def);
    let rate = |value: u64| upgrade_rate(sm, slot, it.plus, value, careful);
    let stacks: Vec<StoneStack> = p
        .bag
        .iter()
        .filter_map(|b| {
            let d = cat.item(b.item_id).filter(|d| d.stone > 0)?;
            Some(StoneStack {
                slot: b.slot,
                level: d.stone.min(STONE_MAX),
                qty: b.qty,
                locked: b.locked,
            })
        })
        .collect();
    if stacks.is_empty() {
        return Err(SmithError::NoStonesInBag.into());
    }
    let top = rate(u64::MAX);
    if top == 0 {
        return Err(SmithError::NotSuitable.into());
    }
    // Giá trị ít nhất cho tỉ lệ cao nhất: tỉ lệ tăng theo giá trị; R thường đã tới trần, nhân đôi tới khi chắc chắn.
    let mut hi = need_for(sm, slot, it.plus).max(1);
    while rate(hi) < top {
        hi = hi.saturating_mul(2);
    }
    let mut lo = 1u64;
    while lo < hi {
        let mid = lo + (hi - lo) / 2;
        if rate(mid) >= top {
            hi = mid;
        } else {
            lo = mid + 1;
        }
    }
    let mut have = [0u32; STONE_MAX as usize + 1];
    for s in &stacks {
        have[s.level as usize] += s.qty as u32;
    }
    let counts = choose_levels(&have, lo, sm.upgrade_stones);
    let picks = assign(&stacks, &counts);
    let value: u64 = (1..=STONE_MAX)
        .map(|k| counts[k as usize] as u64 * super::stone_value(k))
        .sum();
    let r = rate(value);
    Ok(AutoStones {
        picks,
        rate: r,
        best: r >= top,
    })
}

/// Số viên từng cấp (chỉ số = cấp): tổng giá trị ≥ `target` nhỏ nhất, không quá `max` viên, bằng nhau thì nhiều viên hơn. Không
/// đạt được `target` thì các viên cấp cao nhất (tổng lớn nhất).
pub fn choose_levels(have: &[u32], target: u64, max: u32) -> Vec<u32> {
    let levels = have.len().saturating_sub(1).min(STONE_MAX as usize) as u8;
    let mut s = Search {
        have,
        target,
        best: None,
        nodes: 0,
        pick: vec![0; have.len()],
    };
    if best_from(have, levels, max) >= target {
        s.go(levels, max, 0, 0);
    }
    match s.best {
        Some((_, _, counts)) => counts,
        None => greedy_top(have, levels, max),
    }
}

/// Tổng lớn nhất từ các cấp 1..=`top` với tối đa `r` viên: lấy từ cấp cao xuống.
fn best_from(have: &[u32], top: u8, mut r: u32) -> u64 {
    let mut sum = 0u64;
    for k in (1..=top).rev() {
        let x = have[k as usize].min(r);
        sum = sum.saturating_add(x as u64 * super::stone_value(k));
        r -= x;
        if r == 0 {
            break;
        }
    }
    sum
}

fn greedy_top(have: &[u32], top: u8, mut r: u32) -> Vec<u32> {
    let mut out = vec![0; have.len()];
    for k in (1..=top).rev() {
        let x = have[k as usize].min(r);
        out[k as usize] = x;
        r -= x;
    }
    out
}

struct Search<'a> {
    have: &'a [u32],
    target: u64,
    /// (tổng, số viên, số viên từng cấp).
    best: Option<(u64, u32, Vec<u32>)>,
    nodes: u32,
    pick: Vec<u32>,
}

impl Search<'_> {
    fn better(&self, sum: u64, count: u32) -> bool {
        match &self.best {
            None => true,
            Some((s, c, _)) => sum < *s || sum == *s && count > *c,
        }
    }

    /// Cấp `k` trở xuống, còn `r` viên, đã có `sum` từ `count` viên ở các cấp trên.
    fn go(&mut self, k: u8, r: u32, sum: u64, count: u32) {
        if k == 0 || self.nodes >= SEARCH_BUDGET {
            return;
        }
        self.nodes += 1;
        let v = super::stone_value(k);
        let left = self.target - sum;
        let hi = (self.have[k as usize].min(r) as u64).min(left.div_ceil(v)) as u32;
        for x in (0..=hi).rev() {
            let s = sum + x as u64 * v;
            if s >= self.target {
                if self.better(s, count + x) {
                    self.pick[k as usize] = x;
                    let mut counts = self.pick.clone();
                    counts[..k as usize].fill(0);
                    self.best = Some((s, count + x, counts));
                }
                continue;
            }
            // Các cấp dưới cộng hết cũng không đủ: x nhỏ hơn càng thiếu.
            if s.saturating_add(best_from(self.have, k - 1, r - x)) < self.target {
                break;
            }
            self.pick[k as usize] = x;
            self.go(k - 1, r - x, s, count + x);
        }
        self.pick[k as usize] = 0;
    }
}

/// Số viên từng cấp thành các ô túi: trong một cấp, chồng khoá trước, rồi ô nhỏ trước; cấp cao trước.
fn assign(stacks: &[StoneStack], counts: &[u32]) -> Vec<(u8, u16)> {
    let mut sorted: Vec<&StoneStack> = stacks.iter().collect();
    sorted.sort_by_key(|s| (std::cmp::Reverse(s.level), !s.locked, s.slot));
    let mut left = counts.to_vec();
    let mut out = Vec::new();
    for s in sorted {
        let want = &mut left[s.level as usize];
        let take = (*want).min(s.qty as u32);
        if take > 0 {
            out.push((s.slot, take as u16));
            *want -= take;
        }
    }
    out
}
