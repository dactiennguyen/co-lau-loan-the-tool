//! Hai loại tiền: Xu, Kim (vật phẩm `#40`, `#42` trong thư và đồ trên đất). Luật: docs/rules/items.md#tiền

use strum::EnumIter;

use crate::action::{CommonError, Msg};
use crate::data::XU_MAX;
use crate::model::Character;

pub const MONEY_XU: u32 = 40;
pub const MONEY_KIM: u32 = 42;

/// Mã món `#41` từng là loại tiền thứ ba (đã bỏ): không còn là tiền, không là vật phẩm, world.toml không được dùng.
pub const MONEY_RETIRED: u32 = 41;

/// Số trong gói tin là `as u8`. Số 1 từng là loại tiền thứ ba (đã bỏ), không còn nghĩa. Tên hiển thị: khoá
/// `names.currency.*` ([`Msg`]).
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq, Hash, EnumIter)]
pub enum Currency {
    #[default]
    Xu = 0,
    Kim = 2,
}

impl Currency {
    pub const ALL: [Currency; 2] = [Currency::Xu, Currency::Kim];

    /// Chữ cho lỗi kiểm cấu hình: các số hợp lệ của một trường `currency`.
    pub const CODES: &'static str = "0 (Xu) hay 2 (Kim)";

    pub fn from_u8(v: u8) -> Option<Currency> {
        Currency::ALL.into_iter().find(|c| *c as u8 == v)
    }

    pub fn item_id(self) -> u32 {
        match self {
            Currency::Xu => MONEY_XU,
            Currency::Kim => MONEY_KIM,
        }
    }

    pub fn of_item(item_id: u32) -> Option<Currency> {
        Currency::ALL.into_iter().find(|c| c.item_id() == item_id)
    }
}

impl Msg for Currency {
    fn key(&self) -> &'static str {
        match self {
            Currency::Xu => "names.currency.xu",
            Currency::Kim => "names.currency.kim",
        }
    }
}

fn purse(c: &mut Character, cur: Currency) -> &mut u64 {
    match cur {
        Currency::Xu => &mut c.xu,
        Currency::Kim => &mut c.kim,
    }
}

pub fn balance(c: &Character, cur: Currency) -> u64 {
    match cur {
        Currency::Xu => c.xu,
        Currency::Kim => c.kim,
    }
}

/// Nơi nhận tiền từ một nguồn sẽ mất (thư, đồ trên đất, đổi Kim) phải hỏi trước, để không mất phần vượt mức.
pub fn fits(c: &Character, cur: Currency, amount: u64) -> bool {
    balance(c, cur).saturating_add(amount) <= XU_MAX
}

/// Lỗi khi `fits` sai: tiền đã ở mức tối đa.
pub fn over_cap(cur: Currency) -> CommonError {
    CommonError::MoneyFull { currency: cur }
}

pub fn gain(c: &mut Character, cur: Currency, amount: u64) {
    let p = purse(c, cur);
    *p = p.saturating_add(amount).min(XU_MAX);
}

pub fn pay(c: &mut Character, cur: Currency, amount: u64) -> Result<(), CommonError> {
    let p = purse(c, cur);
    if *p < amount {
        return Err(CommonError::NoMoney { currency: cur });
    }
    *p -= amount;
    Ok(())
}

/// Số viết như game gốc, dấu chấm ngăn nghìn ("15.003.600"): chỉ là số, không có chữ.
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
