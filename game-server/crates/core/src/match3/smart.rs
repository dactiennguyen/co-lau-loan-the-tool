//! Độ khôn của bộ trọng số chọn nước (docs/rules/battle.md#độ-khôn): đo như `npm run mob-ai` đo quái game gốc. Điểm
//! mỗi nước = số viên kiếm, tim, âm dương, đào của đợt đầu, cộng 10 nếu được thêm lượt; độ khôn một bàn = (điểm kỳ
//! vọng của nước quái chọn − điểm trung bình các nước) / (điểm cao nhất − điểm trung bình). 0 là chọn bừa, 1 là luôn
//! chọn nước điểm cao nhất. Ở đây tính kỳ vọng thẳng từ xác suất của [`mob_options`] trên một bộ bàn cố định, nên
//! cùng trọng số luôn ra cùng số.

use std::sync::OnceLock;

use super::{find_runs, legal_moves, mob_options, new_board, piece, settle, AiWeights, Board};
use crate::rng::Rng;

const BOARDS: usize = 300;
const SEED: u64 = 0x6d6f_625f_6169;
const EXTRA_TURN_VALUE: f64 = 10.0;
/// Hệ số nhân lớn nhất khi tìm trọng số cho một độ khôn: đủ để gần như luôn chọn nước tốt nhất.
const MAX_SCALE: f64 = 64.0;
const SEARCH_STEPS: usize = 20;

/// Bàn mẫu và điểm từng nước (theo thứ tự [`legal_moves`]), dựng một lần.
fn samples() -> &'static [(Board, Vec<f64>)] {
    static S: OnceLock<Vec<(Board, Vec<f64>)>> = OnceLock::new();
    S.get_or_init(|| {
        let mut rng = Rng::new(SEED);
        (0..BOARDS)
            .map(|_| {
                let b = new_board(&mut rng);
                let v = values(&b);
                (b, v)
            })
            .collect()
    })
}

fn values(b: &Board) -> Vec<f64> {
    legal_moves(b)
        .iter()
        .map(|m| {
            let mut t = b.clone();
            t.swap(m);
            let (first, _) = find_runs(&t);
            let useful = first
                .iter()
                .enumerate()
                .filter(|(i, hit)| **hit && piece::kind_index(t.cells[*i]).is_some_and(|k| k < 4))
                .count() as f64;
            let o = settle(&mut t, None);
            useful
                + if o.extra_turn() {
                    EXTRA_TURN_VALUE
                } else {
                    0.0
                }
        })
        .collect()
}

/// Độ khôn 0..1 của bộ trọng số `w`.
pub fn smartness(w: &AiWeights) -> f64 {
    let (mut sum, mut n) = (0.0, 0usize);
    for (b, v) in samples() {
        let p = mob_options(b, w);
        if v.is_empty() || p.len() != v.len() {
            continue;
        }
        let max = v.iter().cloned().fold(f64::NEG_INFINITY, f64::max);
        let mean = v.iter().sum::<f64>() / v.len() as f64;
        if max - mean < 1e-9 {
            continue;
        }
        let chosen: f64 = p.iter().zip(v).map(|((_, p), v)| p * v).sum();
        sum += (chosen - mean) / (max - mean);
        n += 1;
    }
    if n == 0 {
        0.0
    } else {
        sum / n as f64
    }
}

impl AiWeights {
    /// Cả bộ nhân `k`: giữ "tính cách" (thích kiếm hơn tim bao nhiêu…), chỉ đổi độ chắc tay. `k = 0` là chọn bừa.
    pub fn scaled(&self, k: f64) -> AiWeights {
        AiWeights {
            piece: self.piece.map(|v| v * k),
            cascade: self.cascade * k,
            extra_turn: self.extra_turn * k,
            first_found: self.first_found * k,
        }
    }

    pub fn is_zero(&self) -> bool {
        self.piece.iter().all(|v| *v == 0.0)
            && self.cascade == 0.0
            && self.extra_turn == 0.0
            && self.first_found == 0.0
    }

    fn rounded(&self) -> AiWeights {
        let r = |v: f64| (v * 1000.0).round() / 1000.0;
        AiWeights {
            piece: self.piece.map(r),
            cascade: r(self.cascade),
            extra_turn: r(self.extra_turn),
            first_found: r(self.first_found),
        }
    }
}

/// Bộ chấm đúng như thước đo: mỗi viên kiếm, tim, âm dương, đào 1 điểm, thêm lượt 10. Nhân lớn thì gần như luôn chọn
/// nước điểm cao nhất.
fn measure_profile() -> AiWeights {
    AiWeights {
        piece: [1.0, 1.0, 1.0, 1.0, 0.0, 0.0, 0.0],
        cascade: 0.0,
        extra_turn: EXTRA_TURN_VALUE,
        first_found: 0.0,
    }
}

/// Trọng số cùng tính cách với `base` (nhân cả bộ một hệ số, làm tròn 3 số lẻ) có độ khôn gần `target` (0..1) nhất.
/// `base` toàn 0 thì không có tính cách để nhân: trả về `base`. Tính cách của quái gốc không nhắm đúng thước đo nên nhân
/// mãi cũng chỉ tới một mức (bậc tới cấp 29 khoảng 80%); `target` cao hơn mức đó thì dùng bộ chấm đúng thước đo.
pub fn with_smartness(base: &AiWeights, target: f64) -> AiWeights {
    if base.is_zero() {
        return base.clone();
    }
    let target = target.clamp(0.0, 1.0);
    let base = if smartness(&base.scaled(MAX_SCALE)) < target {
        measure_profile()
    } else {
        base.clone()
    };
    let (mut lo, mut hi) = (0.0, MAX_SCALE);
    if smartness(&base.scaled(hi)) <= target {
        return base.scaled(hi).rounded();
    }
    for _ in 0..SEARCH_STEPS {
        let mid = (lo + hi) / 2.0;
        if smartness(&base.scaled(mid)) < target {
            lo = mid;
        } else {
            hi = mid;
        }
    }
    base.scaled((lo + hi) / 2.0).rounded()
}
