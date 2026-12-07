//! Bảng `[[shop]]` và `[luong_exchange]` của `data/world.toml`. Luật: docs/rules/shops.md

use serde::{Deserialize, Serialize};

use super::NPC_LIST_SHOP;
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
    /// 0 Xu, 1 Xu khóa, 2 Lượng.
    #[serde(default)]
    pub currency: u8,
    /// Mã vật phẩm dùng làm tiền (0: không, giá theo `currency`). Có thì mọi dòng trả bằng món này lấy trong túi, món mua
    /// về khoá giao dịch [Đo DS1: Cửa hàng Lôi Đài trả bằng 716 Lệnh bài Lôi Đài, cờ khoá 0].
    #[serde(default, skip_serializing_if = "is_zero_u32")]
    pub pay_item: u32,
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
    /// Không có thì theo `currency` của cửa hàng.
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub currency: Option<u8>,
    /// Mỗi nhân vật mua được bấy nhiêu món mỗi tuần (thứ Hai 00:00 giờ Việt Nam làm mới); 0: không giới hạn [Đo DT1, DS1:
    /// Cửa hàng Lôi Đài "3/3", "10/10"].
    #[serde(default, skip_serializing_if = "is_zero_u16")]
    pub week: u16,
}

/// `xu`, `xu_khoa` 0 là không có lựa chọn đó; `npc` 0 là không có.
#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct ExchangeRules {
    pub npc: u32,
    pub luong: u64,
    pub xu: u64,
    pub xu_khoa: u64,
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
        let mut slots = std::collections::HashSet::new();
        for r in &s.rows {
            let row = format!("{at}, ô {}", r.slot);
            if !slots.insert(r.slot) {
                out.push(format!("{row}: ô trùng"));
            }
            if Currency::from_u8(r.currency.unwrap_or(s.currency)).is_none() {
                out.push(format!(
                    "{row}: currency phải là 0 (Xu), 1 (Xu khóa) hay 2 (Lượng)"
                ));
            }
            if cat.item(r.item).is_none() {
                out.push(format!("{row}: vật phẩm {} không có", r.item));
            }
            if r.price == 0 || r.price > XU_MAX {
                out.push(format!("{row}: giá phải trong 1..={XU_MAX}"));
            }
            // Mua bằng Xu rẻ hơn giá NPC mua lại thì mua bán vòng sinh Xu mãi.
            let sells = cat.item(r.item).map_or(0, |i| i.sell);
            if s.pay_item != 0 && r.price > PAY_ITEM_PRICE_MAX {
                out.push(format!(
                    "{row}: giá bằng vật phẩm tối đa {PAY_ITEM_PRICE_MAX}"
                ));
            }
            if s.pay_item == 0
                && r.currency.unwrap_or(s.currency) == Currency::Xu as u8
                && r.price < sells
            {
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
    let e = &cat.luong_exchange;
    if e.npc != 0 {
        if cat.npc(e.npc).is_none() {
            out.push(format!("luong_exchange: NPC {} không có", e.npc));
        }
        if e.luong == 0 || (e.xu == 0 && e.xu_khoa == 0) {
            out.push("luong_exchange: cần luong và ít nhất một trong xu, xu_khoa".into());
        }
        if [e.luong, e.xu, e.xu_khoa].iter().any(|&v| v > XU_MAX) {
            out.push(format!("luong_exchange: số tối đa {XU_MAX}"));
        }
    }
}
