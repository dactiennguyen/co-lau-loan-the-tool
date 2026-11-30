//! Ba loại tiền: Xu, Xu khóa, Lượng (vật phẩm `#40`–`#42` trong thư và đồ trên đất). Luật: docs/rules/items.md#tiền

use crate::data::XU_MAX;
use crate::model::Character;

pub const MONEY_XU: u32 = 40;
pub const MONEY_XU_KHOA: u32 = 41;
pub const MONEY_LUONG: u32 = 42;

/// Số trong gói tin là `as u8`.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash)]
pub enum Currency {
    Xu = 0,
    XuKhoa = 1,
    Luong = 2,
}

impl Currency {
    pub const ALL: [Currency; 3] = [Currency::Xu, Currency::XuKhoa, Currency::Luong];

    pub fn from_u8(v: u8) -> Option<Currency> {
        Currency::ALL.get(v as usize).copied()
    }

    pub fn name(self) -> &'static str {
        match self {
            Currency::Xu => "Xu",
            Currency::XuKhoa => "Xu khóa",
            Currency::Luong => "Lượng",
        }
    }

    pub fn item_id(self) -> u32 {
        match self {
            Currency::Xu => MONEY_XU,
            Currency::XuKhoa => MONEY_XU_KHOA,
            Currency::Luong => MONEY_LUONG,
        }
    }

    pub fn of_item(item_id: u32) -> Option<Currency> {
        Currency::ALL.into_iter().find(|c| c.item_id() == item_id)
    }
}

fn purse(c: &mut Character, cur: Currency) -> &mut u64 {
    match cur {
        Currency::Xu => &mut c.xu,
        Currency::XuKhoa => &mut c.xu_khoa,
        Currency::Luong => &mut c.luong,
    }
}

pub fn balance(c: &Character, cur: Currency) -> u64 {
    match cur {
        Currency::Xu => c.xu,
        Currency::XuKhoa => c.xu_khoa,
        Currency::Luong => c.luong,
    }
}

/// Nơi nhận tiền từ một nguồn sẽ mất (thư, đồ trên đất, đổi Lượng) phải hỏi trước, để không mất phần vượt mức.
pub fn fits(c: &Character, cur: Currency, amount: u64) -> bool {
    balance(c, cur).saturating_add(amount) <= XU_MAX
}

pub fn over_cap(cur: Currency) -> String {
    format!("{} đã tới mức tối đa, không nhận thêm được", cur.name())
}

pub fn gain(c: &mut Character, cur: Currency, amount: u64) {
    let p = purse(c, cur);
    *p = p.saturating_add(amount).min(XU_MAX);
}

pub fn pay(c: &mut Character, cur: Currency, amount: u64) -> Result<(), String> {
    let p = purse(c, cur);
    if *p < amount {
        return Err(format!("Không đủ {} để thực hiện", cur.name()));
    }
    *p -= amount;
    Ok(())
}

/// Xu khóa trước, thiếu thì lấy cả Xu; không đủ thì không trừ gì. Trả `(Xu khóa, Xu)` đã trừ.
pub fn pay_fee(c: &mut Character, amount: u64) -> Result<(u64, u64), String> {
    if c.xu_khoa.saturating_add(c.xu) < amount {
        return Err("Không đủ Xu khóa và Xu để thực hiện".into());
    }
    let locked = c.xu_khoa.min(amount);
    c.xu_khoa -= locked;
    c.xu -= amount - locked;
    Ok((locked, amount - locked))
}

pub fn amount_text(v: u64) -> String {
    let s = v.to_string();
    let mut out = String::new();
    for (i, ch) in s.chars().enumerate() {
        if i > 0 && (s.len() - i).is_multiple_of(3) {
            out.push('.');
        }
        out.push(ch);
    }
    out
}

#[cfg(test)]
mod tests;
