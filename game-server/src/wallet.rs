//! Ba loại tiền của game gốc (docs/app/events/15-shops.md, 16-upgrade.md): Xu, Xu khóa và Lượng.
//!
//! - **Xu**: thưởng trận, bán đồ; mua ở cửa hàng [Xu]; phí Chợ trời.
//! - **Xu khóa**: nhặt từ quái, quà nhiệm vụ ngày và boss; mua ở cửa hàng [Xu khóa] (đồ mua bị khoá giao dịch), trả
//!   phí Pháp sư. Phí Pháp sư "không đủ sẽ sử dụng cả Xu" (`pay_fee`).
//! - **Lượng**: tiền nạp của game gốc; ở đây chỉ có qua thư quà. Nâng cấp [Cẩn thận], cửa hàng [Lượng], đổi ra Xu.
//!
//! Trong thư và đồ trên đất, tiền là vật phẩm như game gốc: Xu `#40`, Xu khóa `#41`, Lượng `#42`, số tiền ở số lượng.

use crate::store::Character;
use crate::world::XU_MAX;

/// Mã vật phẩm của tiền trong thư và đồ trên đất (game gốc: `s2c/1216`, đồ rơi `#41`).
pub const MONEY_XU: u32 = 40;
pub const MONEY_XU_KHOA: u32 = 41;
pub const MONEY_LUONG: u32 = 42;

/// Loại tiền; số trong gói tin là `as u8` (0 Xu, 1 Xu khóa, 2 Lượng, như loại tiền 2 = Lượng của game gốc).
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

    /// Tên như chữ của game ("Xu", "Xu khóa", "Lượng").
    pub fn name(self) -> &'static str {
        match self {
            Currency::Xu => "Xu",
            Currency::XuKhoa => "Xu khóa",
            Currency::Luong => "Lượng",
        }
    }

    /// Mã vật phẩm của loại tiền này trong thư và đồ trên đất.
    pub fn item_id(self) -> u32 {
        match self {
            Currency::Xu => MONEY_XU,
            Currency::XuKhoa => MONEY_XU_KHOA,
            Currency::Luong => MONEY_LUONG,
        }
    }

    /// Loại tiền của mã vật phẩm `#40`–`#42`; món khác là `None`.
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

/// Số tiền đang có.
pub fn balance(c: &Character, cur: Currency) -> u64 {
    match cur {
        Currency::Xu => c.xu,
        Currency::XuKhoa => c.xu_khoa,
        Currency::Luong => c.luong,
    }
}

/// Cộng thêm `amount` mà không vượt `XU_MAX` được không. Nơi nhận tiền từ một nguồn sẽ mất (thư, đồ trên đất, đổi
/// Lượng) phải hỏi trước, để không mất phần vượt mức.
pub fn fits(c: &Character, cur: Currency, amount: u64) -> bool {
    balance(c, cur).saturating_add(amount) <= XU_MAX
}

/// Câu từ chối khi nhận tiền sẽ vượt `XU_MAX` (game gốc chưa đo).
pub fn over_cap(cur: Currency) -> String {
    format!("{} đã tới mức tối đa, không nhận thêm được", cur.name())
}

/// Cộng tiền, không vượt `XU_MAX`.
pub fn gain(c: &mut Character, cur: Currency, amount: u64) {
    let p = purse(c, cur);
    *p = p.saturating_add(amount).min(XU_MAX);
}

/// Trừ `amount`; thiếu thì không trừ và trả câu của game gốc "Không đủ Xu để thực hiện".
pub fn pay(c: &mut Character, cur: Currency, amount: u64) -> Result<(), String> {
    let p = purse(c, cur);
    if *p < amount {
        return Err(format!("Không đủ {} để thực hiện", cur.name()));
    }
    *p -= amount;
    Ok(())
}

/// Phí Pháp sư: trừ Xu khóa trước, thiếu thì lấy cả Xu ("không đủ sẽ sử dụng cả Xu"). Cả hai cộng lại không đủ thì
/// không trừ gì. Trả `(Xu khóa, Xu)` đã trừ.
pub fn pay_fee(c: &mut Character, amount: u64) -> Result<(u64, u64), String> {
    if c.xu_khoa.saturating_add(c.xu) < amount {
        return Err("Không đủ Xu khóa và Xu để thực hiện".into());
    }
    let locked = c.xu_khoa.min(amount);
    c.xu_khoa -= locked;
    c.xu -= amount - locked;
    Ok((locked, amount - locked))
}

/// "1.639" như cách game viết số tiền.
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
mod tests {
    use super::*;

    #[test]
    fn pay_refuses_without_taking_anything() {
        let mut c = Character {
            xu: 10,
            xu_khoa: 5,
            luong: 2,
            ..Default::default()
        };
        assert_eq!(
            pay(&mut c, Currency::Luong, 3),
            Err("Không đủ Lượng để thực hiện".into())
        );
        assert_eq!(c.luong, 2);
        pay(&mut c, Currency::XuKhoa, 5).unwrap();
        assert_eq!(c.xu_khoa, 0);
        gain(&mut c, Currency::Xu, u64::MAX);
        assert_eq!(c.xu, XU_MAX);
    }

    #[test]
    fn the_fee_takes_xu_khoa_first_then_xu() {
        let mut c = Character {
            xu: 100,
            xu_khoa: 30,
            ..Default::default()
        };
        assert_eq!(pay_fee(&mut c, 20), Ok((20, 0)));
        assert_eq!(pay_fee(&mut c, 50), Ok((10, 40)));
        assert_eq!((c.xu_khoa, c.xu), (0, 60));
        assert!(pay_fee(&mut c, 61).is_err());
        assert_eq!(c.xu, 60);
    }

    #[test]
    fn money_items_and_text() {
        assert_eq!(Currency::of_item(41), Some(Currency::XuKhoa));
        assert_eq!(Currency::of_item(3), None);
        assert_eq!(Currency::from_u8(2), Some(Currency::Luong));
        assert_eq!(amount_text(1639), "1.639");
        assert_eq!(amount_text(15_003_600), "15.003.600");
        assert_eq!(amount_text(7), "7");
    }
}
