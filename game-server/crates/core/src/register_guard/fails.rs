//! Đếm lần đăng nhập sai trong một khoảng trượt, cho chặn dò mật khẩu (docs/rules/register-guard.md#chặn-dò-mật-khẩu).

use std::collections::{HashMap, VecDeque};
use std::hash::Hash;

/// Bảng giữ tối đa chừng này khoá (IP hay tên tài khoản); đầy thì dọn khoá không còn lần sai nào trong khoảng.
pub const FAIL_KEYS_MAX: usize = 100_000;
/// Mỗi khoá giữ tối đa chừng này lần sai gần nhất (bằng mức cao nhất đặt được trên trang quản trị).
pub const FAILS_PER_KEY_MAX: usize = 1000;

/// Giờ (ms) các lần đăng nhập sai gần đây theo khoá, cũ trước. Khoảng đếm là tham số của từng lần hỏi, nên quản trị viên
/// đổi khoảng thì áp dụng ngay cho các lần sai đã ghi.
#[derive(Debug)]
pub struct FailWindow<K> {
    fails: HashMap<K, VecDeque<u64>>,
}

impl<K> Default for FailWindow<K> {
    fn default() -> Self {
        Self {
            fails: HashMap::new(),
        }
    }
}

impl<K: Eq + Hash> FailWindow<K> {
    /// Ms `key` còn bị chặn: đã sai đủ `max` lần trong `window_ms` vừa qua thì chờ tới khi lần sai cũ nhất còn tính ra
    /// khỏi khoảng (quản trị viên vừa hạ `max` thì chờ thêm phần dư). 0: không bị chặn. `max` 0: không giới hạn.
    pub fn wait_ms(&self, key: &K, max: u32, window_ms: u64, now: u64) -> u64 {
        let Some(fails) = self.fails.get(key).filter(|_| max > 0) else {
            return 0;
        };
        let fresh: Vec<u64> = fails
            .iter()
            .copied()
            .filter(|t| now.saturating_sub(*t) < window_ms)
            .collect();
        match fresh.len().checked_sub(max as usize) {
            Some(over) => (fresh[over] + window_ms).saturating_sub(now).max(1),
            None => 0,
        }
    }

    /// Ghi một lần sai của `key`. Bảng đầy mà `key` chưa có: dọn khoá hết lần sai trong khoảng; vẫn đầy thì không ghi
    /// (kẻ đổi khoá liên tục không làm đầy bộ nhớ, cũng không chặn được ai).
    pub fn add(&mut self, key: K, window_ms: u64, now: u64) {
        if self.fails.len() >= FAIL_KEYS_MAX && !self.fails.contains_key(&key) {
            self.fails.retain(|_, fails| {
                fails
                    .back()
                    .is_some_and(|t| now.saturating_sub(*t) < window_ms)
            });
            if self.fails.len() >= FAIL_KEYS_MAX {
                return;
            }
        }
        let fails = self.fails.entry(key).or_default();
        fails.retain(|t| now.saturating_sub(*t) < window_ms);
        fails.push_back(now);
        while fails.len() > FAILS_PER_KEY_MAX {
            fails.pop_front();
        }
    }

    /// Số khoá đang giữ.
    pub fn len(&self) -> usize {
        self.fails.len()
    }

    pub fn is_empty(&self) -> bool {
        self.fails.is_empty()
    }
}
