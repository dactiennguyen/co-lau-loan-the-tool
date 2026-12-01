//! Mã quà tặng (`docs/rules/giftcode.md`): mã khai trong `world.toml` (`[[gift_code]]`), quà gửi vào hòm thư,
//! mỗi nhân vật một lần (khoá chống trùng của thư `gift:<MÃ>`).
//!
//! Đo trên game gốc (G1, `docs/app/events/14-npc.md#mã-quà-tặng`): mã không phân biệt hoa thường và bỏ dấu cách hai
//! đầu, tối đa 32 ký tự; 10 lần sai liền thì chặn 5 phút; giữa hai lần nhập có khoảng tối thiểu (1,5–8 giây).

use std::collections::HashSet;
use std::time::{Duration, Instant};

use serde::{Deserialize, Serialize};

use crate::data::Catalog;
use crate::items::Grant;
use crate::mail::{MailItem, NewMail};
use crate::rules::Date;

/// Ô mã của client nhận tối đa 32 ký tự (`setMaxLength(32)`). [Đọc code G1]
pub const CODE_MAX: usize = 32;
/// Số lần sai liền thì bị chặn. [Đo G1, Cẩm nang]
pub const WRONG_MAX: u32 = 10;
/// Chặn bao lâu sau lần sai thứ `WRONG_MAX`. [Đo G1: còn chặn lúc 3 phút 10 giây, hết lúc 6 phút 10 giây; Cẩm nang 5 phút]
pub const LOCK: Duration = Duration::from_secs(5 * 60);
/// Khoảng tối thiểu giữa hai lần nhập. [project: game gốc chặn ở 1,5 giây, cho qua ở 8 giây]
pub const GAP: Duration = Duration::from_secs(3);

pub const OK: &str = "Nhập mã thành công, phần thưởng đã được gửi vào hộp thư"; // [Đo G1]
pub const USED: &str = "Nhân vật này đã dùng mã rồi"; // [Đo G1]
pub const UNKNOWN: &str = "Mã không tồn tại"; // [Đo G1]
pub const TOO_FAST: &str = "Bạn nhập mã quá nhanh, vui lòng thử lại sau"; // [Đo G1]
pub const EMPTY: &str = "Bạn chưa nhập mã quà tặng."; // [Đo G1: câu của client]
pub const EXPIRED: &str = "Mã đã hết hạn"; // [project]
pub const LOW_LEVEL: &str = "Chưa đủ cấp để dùng mã này"; // [project]

/// Một mã trong `world.toml`.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct GiftCode {
    /// Chữ hoa, không dấu cách (người chơi gõ thế nào cũng được đưa về dạng này).
    pub code: String,
    /// Tiêu đề thư quà (như "Quà Alpha Test Ngày 1" của game gốc).
    pub title: String,
    #[serde(default)]
    pub body: String,
    #[serde(default)]
    pub xu: u64,
    #[serde(default)]
    pub xu_khoa: u64,
    #[serde(default)]
    pub luong: u64,
    /// `[mã vật phẩm, số lượng]`; món quà luôn khoá (như thư quà của game gốc).
    #[serde(default)]
    pub items: Vec<(u32, u16)>,
    /// Ngày cuối còn dùng được (giờ Việt Nam, `yyyy-MM-dd`, tính cả ngày đó). Không khai là không hết hạn.
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub until: Option<String>,
    /// Cấp tối thiểu. [project]
    #[serde(default)]
    pub min_level: u16,
}

/// Mã người chơi gõ, đưa về dạng so sánh: bỏ dấu cách hai đầu, chữ hoa.
pub fn normalize(code: &str) -> String {
    code.trim().to_uppercase()
}

pub fn find<'a>(cat: &'a Catalog, code: &str) -> Option<&'a GiftCode> {
    cat.gift_codes.iter().find(|g| g.code == code)
}

/// Khoá chống trùng của thư quà: mỗi nhân vật nhận mỗi mã một lần.
pub fn mail_key(code: &str) -> String {
    format!("gift:{code}")
}

/// Kiểm mã còn dùng được với nhân vật này; `Ok` là thư quà cần gửi.
pub fn redeem(
    cat: &Catalog,
    g: &GiftCode,
    level: u16,
    today: Date,
) -> Result<NewMail, &'static str> {
    if g.until
        .as_deref()
        .and_then(Date::parse)
        .is_some_and(|end| today > end)
    {
        return Err(EXPIRED);
    }
    if level < g.min_level {
        return Err(LOW_LEVEL);
    }
    let mut m = NewMail::system(g.title.clone(), g.body.clone()).with_key(mail_key(&g.code));
    (m.xu, m.xu_khoa, m.luong) = (g.xu, g.xu_khoa, g.luong);
    m.items = g
        .items
        .iter()
        .map(|&(id, qty)| MailItem::grant(cat, Grant::locked(id, qty)))
        .collect();
    Ok(m.clamped())
}

/// Đếm lần sai và khoảng giữa hai lần nhập của một lần đăng nhập (một kết nối). [Đo G1: đếm theo lần đăng nhập]
#[derive(Debug, Clone, Default)]
pub struct Guard {
    wrong: u32,
    locked_until: Option<Instant>,
    last: Option<Instant>,
}

/// Kết quả một lần nhập, để `Guard` đếm.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Outcome {
    /// Mã không có: cộng một lần sai.
    Unknown,
    /// Mã có (dùng được, đã dùng, hết hạn, chưa đủ cấp): số lần sai về 0. [project: G1 chưa phân biệt]
    Known,
}

impl Guard {
    /// Đang bị chặn hay nhập quá nhanh thì `Err(TOO_FAST)`. Lần bị từ chối không kéo dài thời gian chặn. [Đo G1]
    pub fn check(&mut self, now: Instant) -> Result<(), &'static str> {
        if self.locked_until.is_some_and(|t| now < t) {
            return Err(TOO_FAST);
        }
        if self.last.is_some_and(|t| now.duration_since(t) < GAP) {
            return Err(TOO_FAST);
        }
        self.last = Some(now);
        Ok(())
    }

    pub fn record(&mut self, outcome: Outcome, now: Instant) {
        match outcome {
            Outcome::Known => self.wrong = 0,
            Outcome::Unknown => {
                self.wrong += 1;
                if self.wrong >= WRONG_MAX {
                    self.wrong = 0;
                    self.locked_until = Some(now + LOCK);
                }
            }
        }
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let mut seen = HashSet::new();
    for g in &cat.gift_codes {
        let at = format!("gift_code {}", g.code);
        if g.code.is_empty() || g.code.chars().count() > CODE_MAX {
            out.push(format!("{at}: mã phải có 1 tới {CODE_MAX} ký tự"));
        }
        if g.code != normalize(&g.code) || g.code.chars().any(char::is_whitespace) {
            out.push(format!("{at}: mã phải là chữ hoa, không có dấu cách"));
        }
        if !seen.insert(g.code.clone()) {
            out.push(format!("{at}: mã bị trùng"));
        }
        if g.title.trim().is_empty() {
            out.push(format!("{at}: thiếu tiêu đề thư"));
        }
        if g.until.as_deref().is_some_and(|d| Date::parse(d).is_none()) {
            out.push(format!("{at}: until phải là ngày yyyy-MM-dd"));
        }
        if g.items.len() > crate::mail::ITEMS_MAX {
            out.push(format!("{at}: tối đa {} vật phẩm", crate::mail::ITEMS_MAX));
        }
        for &(id, qty) in &g.items {
            if cat.item(id).is_none() {
                out.push(format!("{at}: không có vật phẩm {id}"));
            }
            if qty == 0 {
                out.push(format!("{at}: số lượng vật phẩm {id} phải lớn hơn 0"));
            }
        }
        if [g.xu, g.xu_khoa, g.luong]
            .iter()
            .any(|&v| v > crate::data::XU_MAX)
        {
            out.push(format!("{at}: tiền tối đa {}", crate::data::XU_MAX));
        }
        if g.xu == 0 && g.xu_khoa == 0 && g.luong == 0 && g.items.is_empty() {
            out.push(format!("{at}: mã không có quà"));
        }
    }
}

#[cfg(test)]
mod tests;
