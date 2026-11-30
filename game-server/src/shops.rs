//! Cửa hàng NPC như game gốc (docs/app/events/15-shops.md) và Đổi lượng ở Hương Lão.
//!
//! - **`[[shop]]`**: mỗi NPC có thể có nhiều cửa hàng (Lái Buôn: Vũ khí [Xu], Vũ khí [Xu khóa], Dược phẩm, Cửa hàng
//!   [Lượng]; Bà Tư Hạnh: Nón, Giáp, Nhẫn, mỗi loại [Xu] và [Xu khóa]). Mỗi dòng hàng có ô riêng (số gửi khi mua, như
//!   `c2s/1190`), giá và loại tiền riêng. Món mua bằng Xu khóa bị **khoá giao dịch**, bằng Xu hay Lượng thì không;
//!   trang bị mua về mang hệ của người mua (game gốc: "luôn đúng hệ của người mua").
//! - **`shop = [...]` của NPC** (bộ mẫu): một cửa hàng mã `NPC_LIST_SHOP`, bán bằng Xu theo `price` của vật phẩm, ô là
//!   mã vật phẩm.
//! - Mua: đứng gần NPC (game gốc chỉ cần ở M1). Trang bị (không chồng được) mua từng cái: số lượng khác 1 thì "Số
//!   lượng không chính xác!", như game gốc với Đá cấp 6, 7 khi chưa chồng được (O1).
//! - Bán lại cho NPC (`inventory::sell`) là của project: game gốc không có, chỉ bán món có `sell` > 0.
//! - **Đổi lượng** (`[luong_exchange]`): N Lượng lấy Xu hay Xu khóa, không giới hạn mỗi ngày.

use serde::Deserialize;

use crate::inventory::{shop_near, TRADE_MAX};
use crate::items::{self, Grant};
use crate::quests::Outcome;
use crate::store::Player;
use crate::wallet::{self, amount_text, Currency};
use crate::world::{near, Catalog, NAME_MAX, TALK_RANGE, XU_MAX};

/// Mã của cửa hàng dựng từ `shop = [...]` của NPC.
pub const NPC_LIST_SHOP: u16 = u16::MAX;
pub const BAG_FULL: &str = "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa";
pub const BAD_QTY: &str = "Số lượng không chính xác!";

/// Một cửa hàng trong `data/world.toml`.
#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct ShopDef {
    /// Mã cửa hàng (game gốc: byte đầu của `s2c/1190`, 0–13).
    pub id: u16,
    pub npc: u32,
    /// Tên như dòng menu ("Vũ khí [Xu khóa]").
    pub name: String,
    /// Loại tiền mặc định của các dòng: 0 Xu, 1 Xu khóa, 2 Lượng.
    #[serde(default)]
    pub currency: u8,
    pub rows: Vec<ShopRowDef>,
}

#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct ShopRowDef {
    /// Ô cửa hàng (game gốc: số gửi trong `c2s/1190`, không phải mã vật phẩm).
    pub slot: u32,
    pub item: u32,
    /// Giá một món.
    pub price: u64,
    /// Loại tiền riêng của dòng (Dược phẩm của game gốc có cả dòng Xu lẫn Xu khóa).
    #[serde(default)]
    pub currency: Option<u8>,
}

/// Một dòng hàng.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Row {
    pub slot: u32,
    pub item: u32,
    pub currency: Currency,
    pub price: u64,
}

/// Một cửa hàng của NPC, đã giải loại tiền từng dòng.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Shop {
    pub id: u16,
    pub name: String,
    pub rows: Vec<Row>,
}

/// Các cửa hàng của NPC `npc_id`, theo thứ tự trong dữ liệu; cửa hàng `shop = [...]` (nếu có) đứng cuối.
pub fn of_npc(cat: &Catalog, npc_id: u32) -> Vec<Shop> {
    let mut out: Vec<Shop> = cat
        .shops
        .iter()
        .filter(|s| s.npc == npc_id)
        .map(|s| Shop {
            id: s.id,
            name: s.name.clone(),
            rows: s
                .rows
                .iter()
                .map(|r| Row {
                    slot: r.slot,
                    item: r.item,
                    currency: Currency::from_u8(r.currency.unwrap_or(s.currency))
                        .unwrap_or(Currency::Xu),
                    price: r.price,
                })
                .collect(),
        })
        .collect();
    if let Some(n) = cat.npc(npc_id).filter(|n| !n.shop.is_empty()) {
        out.push(Shop {
            id: NPC_LIST_SHOP,
            name: "Cửa hàng".into(),
            rows: n
                .shop
                .iter()
                .map(|&item| Row {
                    slot: item,
                    item,
                    currency: Currency::Xu,
                    price: cat.item(item).map_or(0, |i| i.price),
                })
                .collect(),
        });
    }
    out
}

/// NPC có cửa hàng nào không.
pub fn has_shop(cat: &Catalog, npc_id: u32) -> bool {
    cat.shops.iter().any(|s| s.npc == npc_id) || cat.npc(npc_id).is_some_and(|n| !n.shop.is_empty())
}

/// Mua `qty` món ở ô `slot` của cửa hàng `shop_id` của NPC `npc_id`: đứng gần, đủ tiền của dòng đó, túi đủ chỗ.
pub fn buy(
    cat: &Catalog,
    p: &mut Player,
    npc_id: u32,
    shop_id: u16,
    slot: u32,
    qty: u16,
    out: &mut Outcome,
) -> Result<(), String> {
    shop_near(cat, p, npc_id)?;
    let shop = of_npc(cat, npc_id)
        .into_iter()
        .find(|s| s.id == shop_id)
        .ok_or("Không có cửa hàng này")?;
    let row = *shop
        .rows
        .iter()
        .find(|r| r.slot == slot)
        .ok_or("Cửa hàng không có món này")?;
    let def = cat
        .item(row.item)
        .ok_or("Vật phẩm không còn trong dữ liệu")?;
    if qty == 0 || qty > TRADE_MAX || (def.stack == 1 && qty > 1) {
        return Err(BAD_QTY.into());
    }
    let cost = row.price.saturating_mul(qty as u64);
    if wallet::balance(&p.character, row.currency) < cost {
        return Err(format!("Không đủ {} để thực hiện", row.currency.name()));
    }
    let g = Grant {
        locked: row.currency == Currency::XuKhoa,
        element: if def.equip.is_some() {
            p.character.element
        } else {
            0
        },
        ..Grant::new(row.item, qty)
    };
    if !items::add_grants(cat, &mut p.bag, &[g]) {
        return Err(BAG_FULL.into());
    }
    wallet::pay(&mut p.character, row.currency, cost)?;
    out.notices
        .push(format!("Bạn vừa mua thành công! {qty} {}", def.name));
    out.character_changed = true;
    out.bag_changed = true;
    Ok(())
}

/// Bảng `[luong_exchange]`: ở NPC `npc`, `luong` Lượng đổi lấy `xu` Xu hoặc `xu_khoa` Xu khóa (0 là không có lựa
/// chọn đó). npc = 0 là không có.
#[derive(Debug, Clone, Default, Deserialize)]
#[serde(default, deny_unknown_fields)]
pub struct ExchangeRules {
    pub npc: u32,
    pub luong: u64,
    pub xu: u64,
    pub xu_khoa: u64,
}

/// Một lựa chọn của menu Đổi lượng.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Exchange {
    /// Số gửi lên khi chọn (0 lấy Xu, 1 lấy Xu khóa).
    pub option: u8,
    /// "50 lượng nhận 55.000 Xu khóa".
    pub label: String,
    pub luong: u64,
    pub currency: Currency,
    pub amount: u64,
}

/// Lời của menu Đổi lượng (game gốc: Hương Lão Trần Bá).
pub const EXCHANGE_TEXT: &str = "Con muốn đổi gì.";

/// Menu Đổi lượng của NPC `npc_id` khi người chơi đứng gần.
pub fn exchange_menu(cat: &Catalog, p: &Player, npc_id: u32) -> Result<Vec<Exchange>, String> {
    let r = &cat.luong_exchange;
    let npc = cat
        .npc(npc_id)
        .ok_or_else(|| format!("Không có NPC {npc_id}"))?;
    if r.npc == 0 || r.npc != npc_id {
        return Err(format!("{} không đổi lượng", npc.name));
    }
    let c = &p.character;
    if npc.map != c.map || !near(c.x, c.y, npc.x, npc.y, TALK_RANGE) {
        return Err(format!("Hãy lại gần {}", npc.name));
    }
    Ok([(0, Currency::Xu, r.xu), (1, Currency::XuKhoa, r.xu_khoa)]
        .into_iter()
        .filter(|&(_, _, amount)| amount > 0)
        .map(|(option, currency, amount)| Exchange {
            option,
            label: format!(
                "{} lượng nhận {} {}",
                r.luong,
                amount_text(amount),
                currency.name()
            ),
            luong: r.luong,
            currency,
            amount,
        })
        .collect())
}

/// Chọn một dòng của menu Đổi lượng: đổi ngay, không hỏi lại (như game gốc).
pub fn exchange(
    cat: &Catalog,
    p: &mut Player,
    npc_id: u32,
    option: u8,
    out: &mut Outcome,
) -> Result<(), String> {
    let e = exchange_menu(cat, p, npc_id)?
        .into_iter()
        .find(|e| e.option == option)
        .ok_or("Không có lựa chọn này")?;
    let c = &mut p.character;
    if !wallet::fits(c, e.currency, e.amount) {
        return Err(wallet::over_cap(e.currency));
    }
    wallet::pay(c, Currency::Luong, e.luong)?;
    wallet::gain(c, e.currency, e.amount);
    out.notices.push(format!(
        "Bạn vừa nhận được {} {}",
        amount_text(e.amount),
        e.currency.name()
    ));
    out.character_changed = true;
    Ok(())
}

/// Chỗ sai của `[[shop]]` và `[luong_exchange]`.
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
            if r.currency.unwrap_or(s.currency) == Currency::Xu as u8 && r.price < sells {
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

#[cfg(test)]
mod tests {
    use super::*;
    use crate::store::Character;

    /// Thế giới thật, ba NPC liên quan đưa về cạnh nhau ở (600, 416) của M1.
    fn cat() -> Catalog {
        let mut cat = Catalog::builtin();
        for n in cat
            .npcs
            .iter_mut()
            .filter(|n| [102, 103, 106].contains(&n.id))
        {
            (n.map, n.x, n.y) = (1, 600, 416);
        }
        cat
    }

    fn player() -> Player {
        Player {
            character: Character {
                element: 4,
                level: 60,
                map: 1,
                x: 600,
                y: 416,
                xu: 1_000,
                xu_khoa: 1_000,
                luong: 120,
                ..Default::default()
            },
            ..Default::default()
        }
    }

    #[test]
    fn the_real_shops_follow_the_original_menus() {
        let cat = cat();
        let names = |npc| {
            of_npc(&cat, npc)
                .iter()
                .map(|s| (s.id, s.name.clone(), s.rows.len()))
                .collect::<Vec<_>>()
        };
        assert_eq!(
            names(106),
            [
                (0, "Vũ khí [Xu]".to_string(), 26),
                (7, "Vũ khí [Xu khóa]".to_string(), 26),
                (6, "Dược phẩm".to_string(), 6),
                (8, "Cửa hàng [Lượng]".to_string(), 14),
            ]
        );
        assert_eq!(names(103).len(), 10);
        let rows = |npc| {
            of_npc(&cat, npc)
                .iter()
                .map(|s| s.rows.len())
                .sum::<usize>()
        };
        let total = rows(103) + rows(106);
        assert_eq!(
            total, 186,
            "193 dòng của game gốc trừ 7 món server chưa dùng được"
        );
        // Dược phẩm: ô 4 Hoàn Linh Dược 120 Xu khóa, ô 0 cùng món 109 Xu.
        let drugs = &of_npc(&cat, 106)[2];
        assert_eq!(
            drugs.rows[..1],
            [Row {
                slot: 0,
                item: 0,
                currency: Currency::Xu,
                price: 109
            }]
        );
        assert_eq!(drugs.rows[3].currency, Currency::XuKhoa);
        assert!(has_shop(&cat, 103) && !has_shop(&cat, 161));
        // Trang bị của cửa hàng: Giáp Đại Tướng nam (179), bậc 51, phòng thủ giữa 12–20.
        let e = cat.item(179).unwrap().equip.clone().unwrap();
        assert_eq!((e.level, e.defense, e.gender), (51, 16, Some(0)));
    }

    #[test]
    fn xu_khoa_buys_locked_items_and_xu_unlocked() {
        let cat = cat();
        let mut p = player();
        let mut out = Outcome::default();
        // Nhẫn Trơn: ô 391 (Xu, 300) và ô 397 (Xu khóa, 300).
        buy(&cat, &mut p, 103, 5, 391, 1, &mut out).unwrap();
        buy(&cat, &mut p, 103, 13, 397, 1, &mut out).unwrap();
        assert_eq!(out.notices, ["Bạn vừa mua thành công! 1 Nhẫn Trơn"; 2]);
        assert_eq!((p.character.xu, p.character.xu_khoa), (700, 700));
        assert_eq!(
            p.bag
                .iter()
                .map(|b| (b.slot, b.item_id, b.locked, b.element))
                .collect::<Vec<_>>(),
            [(0, 306, false, 4), (1, 306, true, 4)],
            "trang bị mang hệ người mua; mua bằng Xu khóa thì khoá"
        );
        // Bùa ở Cửa hàng [Lượng]: chồng được, mua nhiều một lần, chưa khoá.
        buy(&cat, &mut p, 106, 8, 301, 3, &mut out).unwrap();
        assert_eq!(p.character.luong, 90);
        let charm = p.bag.iter().find(|b| b.item_id == 35).unwrap();
        assert_eq!((charm.qty, charm.locked, charm.element), (3, false, 0));
        // Trang bị mua từng cái; thiếu tiền; sai cửa hàng, sai ô.
        let fail = |p: &mut Player, shop, slot, qty| {
            buy(&cat, p, 103, shop, slot, qty, &mut Outcome::default()).unwrap_err()
        };
        assert_eq!(fail(&mut p, 5, 391, 2), BAD_QTY);
        assert_eq!(fail(&mut p, 5, 396, 1), "Không đủ Xu để thực hiện");
        assert_eq!(fail(&mut p, 5, 397, 1), "Cửa hàng không có món này");
        assert_eq!(fail(&mut p, 8, 301, 1), "Không có cửa hàng này");
        assert_eq!(
            buy(&cat, &mut p, 106, 8, 409, 1, &mut out).unwrap_err(),
            "Không đủ Lượng để thực hiện"
        );
        // Túi đầy.
        while items::add(&cat, &mut p.bag, &[(306, 1)]) {}
        assert_eq!(fail(&mut p, 5, 391, 1), BAG_FULL);
        // Xa NPC.
        p.character.x = 3000;
        assert_eq!(fail(&mut p, 5, 391, 1), "Hãy lại gần Bà Tư Hạnh để mua bán");
    }

    #[test]
    fn the_sample_npc_list_is_one_xu_shop() {
        let cat = Catalog::sample();
        let shops = of_npc(&cat, 2);
        assert_eq!(shops.len(), 1);
        assert_eq!(shops[0].id, NPC_LIST_SHOP);
        assert_eq!(
            shops[0]
                .rows
                .iter()
                .map(|r| (r.slot, r.price))
                .collect::<Vec<_>>(),
            [(3, 100), (4, 100), (5, 150), (6, 500)]
        );
        let mut p = Player {
            character: Character {
                level: 1,
                map: 1,
                x: 880,
                y: 400,
                xu: 600,
                ..Default::default()
            },
            ..Default::default()
        };
        let mut out = Outcome::default();
        buy(&cat, &mut p, 2, NPC_LIST_SHOP, 6, 1, &mut out).unwrap();
        assert_eq!(p.character.xu, 100);
        assert_eq!(
            buy(&cat, &mut p, 2, NPC_LIST_SHOP, 1, 1, &mut out).unwrap_err(),
            "Cửa hàng không có món này"
        );
    }

    #[test]
    fn bad_shop_data_is_reported() {
        let text = format!(
            "{}\n[luong_exchange]\nnpc = 999\nluong = 50\n\n[[shop]]\nid = 1\nnpc = 2\nname = \"A\"\n\
             currency = 3\nrows = [{{ slot = 1, item = 1, price = 0 }}, {{ slot = 1, item = 77, price = 5 }}]\n",
            crate::world::SAMPLE
        );
        let e = Catalog::parse(&text).unwrap_err();
        for want in [
            "cửa hàng 1, ô 1: currency phải là 0 (Xu), 1 (Xu khóa) hay 2 (Lượng)",
            "cửa hàng 1, ô 1: giá phải trong 1..=",
            "cửa hàng 1, ô 1: ô trùng",
            "cửa hàng 1, ô 1: vật phẩm 77 không có",
            "luong_exchange: NPC 999 không có",
            "luong_exchange: cần luong và ít nhất một trong xu, xu_khoa",
        ] {
            assert!(e.contains(want), "thiếu \"{want}\" trong:\n{e}");
        }
    }

    #[test]
    fn luong_exchange_at_huong_lao() {
        let cat = cat();
        let mut p = player();
        let menu = exchange_menu(&cat, &p, 102).unwrap();
        assert_eq!(
            menu.iter().map(|e| e.label.as_str()).collect::<Vec<_>>(),
            ["50 lượng nhận 50.000 Xu", "50 lượng nhận 55.000 Xu khóa"]
        );
        let mut out = Outcome::default();
        exchange(&cat, &mut p, 102, 1, &mut out).unwrap();
        exchange(&cat, &mut p, 102, 0, &mut out).unwrap();
        assert_eq!(
            out.notices,
            [
                "Bạn vừa nhận được 55.000 Xu khóa",
                "Bạn vừa nhận được 50.000 Xu"
            ]
        );
        assert_eq!(
            (p.character.luong, p.character.xu, p.character.xu_khoa),
            (20, 51_000, 56_000)
        );
        assert_eq!(
            exchange(&cat, &mut p, 102, 0, &mut out).unwrap_err(),
            "Không đủ Lượng để thực hiện"
        );
        assert_eq!(
            exchange_menu(&cat, &p, 103).unwrap_err(),
            "Bà Tư Hạnh không đổi lượng"
        );
        assert_eq!(
            exchange(&cat, &mut p, 102, 2, &mut out).unwrap_err(),
            "Không có lựa chọn này"
        );
    }
}
