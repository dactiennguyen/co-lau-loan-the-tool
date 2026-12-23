//! Bảng `[[shop]]` và `[kim_exchange]` của `data/world.toml`. Luật: docs/rules/shops.md

use serde::{Deserialize, Serialize};

use super::{Pay, LOCK_SCALE, NPC_LIST_SHOP};
use crate::data::{Catalog, NAME_MAX, XU_MAX};

/// Giá lớn nhất của dòng trả bằng vật phẩm (`pay_item`): một chồng đầy.
pub const PAY_ITEM_PRICE_MAX: u64 = crate::inventory::TRADE_MAX as u64;
use crate::wallet::Currency;

#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct ShopDef {
    pub id: u16,
    pub npc: u32,
    pub name: String,
    /// 0 Xu, 2 Kim.
    #[serde(default)]
    pub currency: u8,
    /// Mã vật phẩm dùng làm tiền (0: không, giá theo `currency`). Có thì mọi dòng trả bằng món này lấy trong túi, món mua
    /// về khoá giao dịch [Đo DS1: Cửa hàng Lôi Đài trả bằng 716 Lệnh bài Lôi Đài, cờ khoá 0].
    #[serde(default, skip_serializing_if = "is_zero_u32")]
    pub pay_item: u32,
    /// Gửi các dòng theo loại tiền (Xu, Kim, vật phẩm) rồi giá tăng dần thay cho thứ tự của `rows` [project đặt
    /// 10/12 theo yêu cầu người dùng]: thêm dòng hay đổi giá không phải xếp lại tay.
    #[serde(default, skip_serializing_if = "std::ops::Not::not")]
    pub sort_price: bool,
    pub rows: Vec<ShopRowDef>,
}

fn is_zero_u32(v: &u32) -> bool {
    *v == 0
}

fn is_zero_u16(v: &u16) -> bool {
    *v == 0
}

#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct ShopRowDef {
    /// Số gửi khi mua, không phải mã vật phẩm.
    pub slot: u32,
    pub item: u32,
    pub price: u64,
    /// Không có thì theo cửa hàng: `pay_item` nếu có, không thì `currency`. Có thì dòng trả bằng tiền này kể cả ở cửa hàng
    /// trả bằng vật phẩm [project đặt 10/12].
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub currency: Option<u8>,
    /// Tỉ lệ món mua về khoá giao dịch, phần vạn ([`super::LOCK_SCALE`]: 10 000 luôn khoá, 0 không khoá, ở giữa thì bốc
    /// riêng từng món) [project đặt 10/12 theo yêu cầu người dùng]. Không có: theo tiền trả (vật phẩm thì khoá, Xu hay
    /// Kim thì không).
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub lock_rate: Option<u16>,
    /// Mỗi nhân vật mua được bấy nhiêu món mỗi tuần (thứ Hai 00:00 giờ Việt Nam làm mới); 0: không giới hạn [Đo DT1, DS1:
    /// Cửa hàng Lôi Đài "3/3", "10/10"].
    #[serde(default, skip_serializing_if = "is_zero_u16")]
    pub week: u16,
}

/// Đổi `kim` Kim lấy `xu` Xu; `npc` 0 là không có.
#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct ExchangeRules {
    pub npc: u32,
    pub kim: u64,
    pub xu: u64,
}

/// Dòng `r` của cửa hàng `s` trả bằng gì: `currency` của dòng, không có thì `pay_item` của cửa hàng, rồi `currency` của
/// cửa hàng. `None`: mã tiền sai (`problems` báo).
pub fn pay_of(s: &ShopDef, r: &ShopRowDef) -> Option<Pay> {
    match r.currency {
        Some(c) => Currency::from_u8(c).map(Pay::Wallet),
        None if s.pay_item != 0 => Some(Pay::Item(s.pay_item)),
        None => Currency::from_u8(s.currency).map(Pay::Wallet),
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let mut ids = std::collections::HashSet::new();
    for s in &cat.shops {
        let at = format!("cửa hàng {}", s.id);
        if !ids.insert(s.id) {
            out.push(format!("{at}: mã trùng"));
        }
        if s.id == NPC_LIST_SHOP {
            out.push(format!(
                "{at}: mã {NPC_LIST_SHOP} dành cho shop = [...] của NPC"
            ));
        }
        if cat.npc(s.npc).is_none() {
            out.push(format!("{at}: NPC {} không có", s.npc));
        }
        if s.name.trim().is_empty() || s.name.chars().count() > NAME_MAX {
            out.push(format!("{at}: tên phải có, tối đa {NAME_MAX} ký tự"));
        }
        if s.rows.is_empty() || s.rows.len() > u16::MAX as usize {
            out.push(format!("{at}: phải có từ 1 đến {} dòng hàng", u16::MAX));
        }
        if s.pay_item != 0 && cat.item(s.pay_item).is_none() {
            out.push(format!("{at}: pay_item {} không có", s.pay_item));
        }
        // Cửa hàng trả bằng vật phẩm: các dòng không đọc `currency` của cửa hàng, nên kiểm riêng ở đây.
        if s.pay_item != 0 && Currency::from_u8(s.currency).is_none() {
            out.push(format!("{at}: currency phải là {}", Currency::CODES));
        }
        let mut slots = std::collections::HashSet::new();
        for r in &s.rows {
            let row = format!("{at}, ô {}", r.slot);
            if !slots.insert(r.slot) {
                out.push(format!("{row}: ô trùng"));
            }
            let pay = pay_of(s, r);
            if pay.is_none() {
                out.push(format!("{row}: currency phải là {}", Currency::CODES));
            }
            if cat.item(r.item).is_none() {
                out.push(format!("{row}: vật phẩm {} không có", r.item));
            }
            if r.price == 0 || r.price > XU_MAX {
                out.push(format!("{row}: giá phải trong 1..={XU_MAX}"));
            }
            if r.lock_rate.is_some_and(|l| l > LOCK_SCALE) {
                out.push(format!("{row}: lock_rate 0–{LOCK_SCALE}"));
            }
            // Mua bằng Xu rẻ hơn giá NPC mua lại thì mua bán vòng sinh Xu mãi.
            let sells = cat.item(r.item).map_or(0, |i| i.sell);
            if matches!(pay, Some(Pay::Item(_))) && r.price > PAY_ITEM_PRICE_MAX {
                out.push(format!(
                    "{row}: giá bằng vật phẩm tối đa {PAY_ITEM_PRICE_MAX}"
                ));
            }
            if pay == Some(Pay::Wallet(Currency::Xu)) && r.price < sells {
                out.push(format!(
                    "{row}: giá {} thấp hơn giá cửa hàng mua lại ({sells})",
                    r.price
                ));
            }
        }
    }
    for it in &cat.items {
        if it
            .equip
            .as_ref()
            .is_some_and(|e| e.gender.is_some_and(|g| g > 1))
        {
            out.push(format!(
                "vật phẩm {}: equip.gender phải là 0 (nam) hay 1 (nữ)",
                it.id
            ));
        }
    }
    let e = &cat.kim_exchange;
    if e.npc != 0 {
        if cat.npc(e.npc).is_none() {
            out.push(format!("kim_exchange: NPC {} không có", e.npc));
        }
        if e.kim == 0 || e.xu == 0 {
            out.push("kim_exchange: cần kim và xu".into());
        }
        if [e.kim, e.xu].iter().any(|&v| v > XU_MAX) {
            out.push(format!("kim_exchange: số tối đa {XU_MAX}"));
        }
    }
}
