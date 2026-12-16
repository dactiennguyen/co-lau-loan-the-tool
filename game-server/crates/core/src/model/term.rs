//! Hạn dùng của một món (cải trang, docs/rules/items.md#hạn-cải-trang).

use serde::{Deserialize, Serialize};

pub const DAY_MS: u64 = 86_400_000;
/// Số ngày nhiều nhất của một hạn.
pub const DAYS_MAX: u16 = 3_650;

/// Món thường không có hạn (`Forever`). Món có hạn giữ số ngày tới lần mặc đầu, rồi đếm theo giờ thật kể cả lúc offline.
/// Hết hạn thì món còn đó (giữ cấp cường hoá) mà không cộng chỉ số, không hiện hình, không mặc lại được.
#[derive(
    Debug, Clone, Copy, Default, PartialEq, Eq, PartialOrd, Ord, Hash, Serialize, Deserialize,
)]
#[serde(from = "i64", into = "i64")]
pub enum Term {
    #[default]
    Forever,
    /// Chưa mặc lần nào: hạn bắt đầu khi mặc.
    Days(u16),
    /// ms Unix: hết hạn từ lúc này.
    Until(u64),
    Ended,
}

impl From<i64> for Term {
    fn from(code: i64) -> Self {
        Term::from_code(code)
    }
}

impl From<Term> for i64 {
    fn from(t: Term) -> i64 {
        t.code()
    }
}

impl Term {
    /// Số ngày của quà (0 là vĩnh viễn).
    pub fn days(days: u16) -> Self {
        match days {
            0 => Term::Forever,
            n => Term::Days(n.min(DAYS_MAX)),
        }
    }

    /// Một số để lưu: 0 vĩnh viễn, −1 đã hết hạn, 1…65535 số ngày chưa bắt đầu, lớn hơn là ms Unix.
    pub fn code(self) -> i64 {
        match self {
            Term::Forever => 0,
            Term::Ended => -1,
            Term::Days(n) => n as i64,
            Term::Until(at) => (at.min(i64::MAX as u64) as i64).max(u16::MAX as i64 + 1),
        }
    }

    pub fn from_code(code: i64) -> Self {
        match code {
            0 => Term::Forever,
            i64::MIN..=-1 => Term::Ended,
            n if n <= u16::MAX as i64 => Term::Days(n as u16),
            at => Term::Until(at as u64),
        }
    }

    pub fn ended(self) -> bool {
        self == Term::Ended
    }

    /// Mặc lúc `now`: hạn chưa bắt đầu thì bắt đầu.
    pub fn started(self, now: u64) -> Self {
        match self {
            Term::Days(n) => Term::Until(now.saturating_add(n as u64 * DAY_MS)),
            t => t,
        }
    }

    /// Đã qua hạn lúc `now` mà chưa ghi là hết.
    pub fn past(self, now: u64) -> bool {
        matches!(self, Term::Until(at) if now >= at)
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn the_code_keeps_every_state() {
        for t in [
            Term::Forever,
            Term::Days(1),
            Term::Days(DAYS_MAX),
            Term::Until(1_797_000_000_000),
            Term::Ended,
        ] {
            assert_eq!(Term::from_code(t.code()), t);
        }
        assert_eq!(Term::days(0), Term::Forever);
        assert_eq!(Term::days(u16::MAX), Term::Days(DAYS_MAX));
    }

    #[test]
    fn days_start_when_worn() {
        let now = 1_797_000_000_000;
        assert_eq!(Term::Days(7).started(now), Term::Until(now + 7 * DAY_MS));
        assert_eq!(Term::Forever.started(now), Term::Forever);
        assert_eq!(Term::Until(now + 5).started(now), Term::Until(now + 5));
        assert!(Term::Until(now).past(now) && !Term::Until(now + 1).past(now));
    }
}
