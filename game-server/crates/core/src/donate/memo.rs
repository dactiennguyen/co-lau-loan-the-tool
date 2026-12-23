//! Nội dung chuyển khoản (docs/rules/donate.md#nội-dung-chuyển-khoản): điền tên tài khoản vào mẫu cho trang web, và tìm
//! lại tên trong nội dung ngân hàng gửi về.
//!
//! Ngân hàng hay đổi nội dung: bỏ dấu, viết hoa, bỏ ký tự lạ (`@`, `_`, `.`), chèn mã giao dịch phía trước
//! ("MBVCB.123.456.") hay phía sau (".CT tu 0123…", "Ma GD ACSP…"). Nên cả mẫu lẫn nội dung được đưa về các từ chữ
//! thường không dấu `[a-z0-9_]`, tìm các từ của phần trước `{username}` rồi lấy từ ngay sau (hay phần còn lại khi
//! người chơi viết liền, "TNSQten"). Tên tài khoản so sau khi bỏ `_` (`fold`), vì nhiều ngân hàng bỏ dấu này.
//!
//! MoMo viết dính nội dung với mã giao dịch phía trước và "CHUYEN TIEN" phía sau: [`momo_memo`] tách ra trước.

use std::sync::LazyLock;

use regex::Regex;
use unicode_normalization::char::is_combining_mark;
use unicode_normalization::UnicodeNormalization;

use super::config::USERNAME_SLOT;

/// Các từ chữ thường không dấu `[a-z0-9_]` của `s`; ký tự khác là chỗ ngắt từ.
pub fn words(s: &str) -> Vec<String> {
    let mut out = Vec::new();
    let mut cur = String::new();
    for c in s.nfd() {
        if is_combining_mark(c) {
            continue;
        }
        let c = match c {
            'đ' | 'Đ' => 'd',
            c => c.to_ascii_lowercase(),
        };
        if c.is_ascii_lowercase() || c.is_ascii_digit() || c == '_' {
            cur.push(c);
        } else if !cur.is_empty() {
            out.push(std::mem::take(&mut cur));
        }
    }
    if !cur.is_empty() {
        out.push(cur);
    }
    out
}

/// Tên tài khoản bỏ `_` để so với tên tìm được trong nội dung chuyển khoản.
pub fn fold(username: &str) -> String {
    username.chars().filter(|&c| c != '_').collect()
}

/// Mẫu nội dung đã kiểm: các từ đứng trước `{username}`.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Template {
    prefix: Vec<String>,
}

impl Template {
    /// `None` khi mẫu không có đúng một `{username}`, phần trước nó không có ít nhất 2 chữ hay số, hay có chữ dính
    /// ngay sau nó (`TNSQ {username}UH`: tên đọc ra sẽ dính `uh`, không khớp tài khoản nào).
    pub fn parse(template: &str) -> Option<Self> {
        let mut parts = template.split(USERNAME_SLOT);
        let before = parts.next()?;
        let after = parts.next()?;
        if parts.next().is_some() {
            return None;
        }
        if after
            .chars()
            .next()
            .is_some_and(|c| c.is_alphanumeric() || c == '_')
        {
            return None;
        }
        let prefix = folded_words(before);
        if prefix.is_empty() {
            return None;
        }
        let letters: usize = prefix
            .iter()
            .map(|w| w.chars().filter(char::is_ascii_alphanumeric).count())
            .sum();
        (letters >= 2).then_some(Template { prefix })
    }

    /// Tên tài khoản (đã `fold`) trong nội dung `description`; qua MoMo thì chỉ tìm trong lời người gửi gõ.
    pub fn capture(&self, description: &str) -> Option<String> {
        self.find(momo_memo(description).unwrap_or(description))
    }

    /// Lần xuất hiện đầu tiên của mẫu có tên theo sau.
    fn find(&self, description: &str) -> Option<String> {
        let w = folded_words(description);
        let p = self.prefix.len();
        let (head, last) = self.prefix.split_at(p - 1);
        let last = &last[0];
        for i in 0..w.len() {
            let Some(at) = w.get(i + p - 1) else {
                break;
            };
            if w[i..i + p - 1] != *head {
                continue;
            }
            let found = if at == last {
                w.get(i + p).map(String::as_str)
            } else {
                at.strip_prefix(last.as_str())
                    .filter(|rest| !rest.is_empty())
            };
            let Some(name) = found.map(fold).filter(|n| !n.is_empty()) else {
                continue;
            };
            if name.len() <= crate::rules::USERNAME_MAX {
                return Some(name);
            }
        }
        None
    }
}

/// Phần đuôi MoMo thêm vào: "CHUYEN TIEN", mã "OQCH…", rồi "MOMO" và mã giao dịch (nhóm 1).
static MOMO_TAIL: LazyLock<Regex> = LazyLock::new(|| {
    Regex::new(r"(?i)CHUYEN\s*TIEN[\s.-]*OQCH[0-9A-Z]*?[\s.-]*MOMO(\d{9,})").expect("mẫu cố định")
});

/// Lời người gửi gõ khi chuyển từ MoMo, `None` khi không phải nội dung MoMo. MoMo ghi mã giao dịch ở cả hai đầu, có lúc
/// dính liền ("162700000001DONATE tenCHUYEN TIENOQCH000RabcdMOMO162700000001MOMO"): lời gõ nằm giữa mã đầu và đuôi, nên
/// tên toàn số hay có chữ "chuyen" vẫn đọc đúng.
fn momo_memo(description: &str) -> Option<&str> {
    let tail = MOMO_TAIL.captures(description)?;
    let head = &description[..tail.get(0)?.start()];
    let id = tail.get(1)?.as_str();
    let at = head.find(id)?;
    Some(&head[at + id.len()..])
}

/// Các chữ đã bỏ `_` (ngân hàng hay bỏ `_`, nên `TNSQ_{username}` vẫn khớp `TNSQTESTER01`).
fn folded_words(s: &str) -> Vec<String> {
    words(s)
        .iter()
        .map(|w| fold(w))
        .filter(|w| !w.is_empty())
        .collect()
}

/// Nội dung chuyển khoản của `username` theo mẫu (trang web, mã VietQR).
pub fn fill(template: &str, username: &str) -> String {
    template.replace(USERNAME_SLOT, username)
}
