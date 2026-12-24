//! Dòng rơi "trang bị cấp L" tự cập nhật (`DropRoll::gear_level`, docs/rules/drops.md#trang-bị-theo-cấp).

use std::collections::BTreeMap;

use super::*;
use crate::rng::Rng;

/// Nhóm trong rương có `entries` cùng phần, cùng số lượng, cùng phần không khóa (world.toml chép từ admin production
/// 12/12 ghi nhóm trang bị, nguyên liệu… như vậy) thành danh sách `items` bốc đều như trước khi có `entries`.
fn uniform_entries_as_items(cat: &mut Catalog) {
    for g in cat
        .drop_bands
        .iter_mut()
        .flat_map(|b| b.chests.iter_mut())
        .flat_map(|c| c.groups.iter_mut())
    {
        let Some(first) = g.entries.first().cloned() else {
            continue;
        };
        let uniform = g.entries.iter().all(|e| {
            (e.weight, e.min, e.max, e.unlocked)
                == (first.weight, first.min, first.max, first.unlocked)
        });
        if uniform && first.weight > 0.0 {
            g.items = g.entries.drain(..).map(|e| e.item).collect();
            (g.min, g.max, g.unlocked) = (first.min, first.max, first.unlocked);
        }
    }
}

/// Bảng rơi kiểu dòng của world.toml: mỗi nhóm trong rương thành một dòng bốc độc lập với tỉ lệ = `weight` / 100 (script
/// sinh world.toml đặt `weight` đúng bằng tỉ lệ đo, %), để test dòng `DropRoll` dùng dữ liệu thật. Nhóm có `entries` khác
/// nhau thì mỗi món một dòng, tỉ lệ = `weight` / 100 × phần của món.
pub(super) fn measured_rolls(cat: &mut Catalog) {
    uniform_entries_as_items(cat);
    for b in &mut cat.drop_bands {
        for c in std::mem::take(&mut b.chests) {
            for g in c.groups {
                assert!(g.item_group.is_none() || g.items.is_empty());
                let total: f64 = g.entries.iter().map(|e| e.weight.max(0.0)).sum();
                for e in g.entries.iter().filter(|e| e.weight > 0.0) {
                    b.rolls.push(DropRoll {
                        chance: g.weight / 100.0 * e.weight / total,
                        items: vec![e.item],
                        gear_level: None,
                        min: e.min,
                        max: e.max,
                        quality: g.quality,
                        unlocked: e.unlocked,
                    });
                }
                if !g.entries.is_empty() {
                    continue;
                }
                let items = match &g.item_group {
                    Some(key) => cat_group(&cat.item_groups, key),
                    None => g.items.clone(),
                };
                b.rolls.push(DropRoll {
                    chance: g.weight / 100.0,
                    items,
                    gear_level: g.gear_level,
                    min: g.min,
                    max: g.max,
                    quality: g.quality,
                    unlocked: g.unlocked,
                });
            }
        }
    }
}

fn cat_group(groups: &[ItemGroup], key: &str) -> Vec<u32> {
    groups.iter().find(|g| g.key == key).unwrap().items.clone()
}

/// Các dòng trang bị của world.toml, cả dòng và nhóm trong rương, nhóm `items` hay `entries` (từ 2 món, mọi món là
/// trang bị thường cùng một cấp, như `gearGroup` của admin).
fn gear_rows(cat: &Catalog) -> Vec<(String, u16, Vec<u32>)> {
    let mut out = Vec::new();
    for b in &cat.drop_bands {
        let lists = b
            .rolls
            .iter()
            .map(|r| r.items.clone())
            .chain(b.chests.iter().flat_map(|c| {
                c.groups.iter().map(|g| {
                    if g.entries.is_empty() {
                        g.items.clone()
                    } else {
                        g.entries.iter().map(|e| e.item).collect()
                    }
                })
            }));
        for (i, items) in lists.enumerate() {
            let levels: Vec<Option<u16>> = items
                .iter()
                .map(|&id| {
                    let e = cat.item(id)?.equip.as_ref()?;
                    gear_of_level(cat, e.level).contains(&id).then_some(e.level)
                })
                .collect();
            if items.len() < 2 || levels.iter().any(Option::is_none) {
                continue;
            }
            let level = levels[0].unwrap_or(0);
            if levels.iter().all(|l| *l == Some(level)) {
                let at = format!("drop_band {}–{} dòng {i}", b.min_level, b.max_level);
                out.push((at, level, items));
            }
        }
    }
    out
}

/// So danh sách mở rộng từ `gear_level` với từng dòng trang bị đang có trong world.toml (world.toml không đổi, nên server
/// rơi y như trước). Khác biệt đã biết (08/12), giữ ở đây để biết khi dữ liệu đổi:
/// - cấp 1 (đến 13/12, khi bảng còn nhóm 30 món cấp 1): không có Kiếm gỗ (3), Áo vải (4): đồ mẫu, mua ở cửa hàng;
/// - cấp 51: world.toml không có Băng Kiếm (292): món chế ở Pháp sư (`[[craft]]` 25), không rơi.
///
/// Bảng rơi chủ game chọn (admin production) có 2 nhóm trang bị ghi bằng `entries` (cấp 21, 51); nhóm cấp 101 và nhóm
/// "Đồ cấp 21 ngẫu nhiên" của bậc 1–20 (thay nhóm 30 món cấp 1 từ 13/12) đã là `gear_level` nên không tính. Trước 12/12
/// world.toml có 10 dòng kiểu danh sách.
///
/// Không dòng nào có món thừa, mọi danh sách đã xếp tăng dần như `gear_of_level`. Admin chỉ cho "Chuyển thành tự cập nhật"
/// khi dòng đủ món (cấp 21), dòng cấp 51 vẫn ghi "thiếu N món".
#[test]
fn world_gear_rows_against_gear_level() {
    let cat = Catalog::measured();
    let rows = gear_rows(&cat);
    assert_eq!(rows.len(), 2, "{rows:?}");
    let known: BTreeMap<u16, Vec<u32>> = [(21, vec![]), (51, vec![292])].into();
    for (at, level, items) in &rows {
        let want = gear_of_level(&cat, *level);
        let missing: Vec<u32> = want
            .iter()
            .filter(|id| !items.contains(id))
            .copied()
            .collect();
        let extra: Vec<u32> = items
            .iter()
            .filter(|id| !want.contains(id))
            .copied()
            .collect();
        assert!(
            extra.is_empty(),
            "{at}: món không phải trang bị thường cấp {level}: {extra:?}"
        );
        assert!(
            items.windows(2).all(|w| w[0] < w[1]),
            "{at}: chưa xếp tăng dần"
        );
        assert_eq!(
            Some(&missing),
            known.get(level),
            "{at}: trang bị thường cấp {level} không có trong dòng: {:?}",
            missing
                .iter()
                .map(|&id| format!("{id} {}", cat.item_name(id)))
                .collect::<Vec<_>>()
        );
    }
    // Bảng tính sẵn khớp với tính lại.
    for (level, pool) in &cat.gear_pools {
        assert_eq!(pool, &gear_of_level(&cat, *level));
    }
}

/// Cấp 21 (nhóm đủ món): đổi sang `gear_level = 21` thì kỳ vọng và từng lần bốc y hệt danh sách cũ, cả nhóm trong rương
/// (world.toml) lẫn dòng (bảng kiểu dòng). world.toml chép từ admin production 12/12 ghi nhóm bằng `entries` cùng phần,
/// nên đổi về danh sách `items` trước.
#[test]
fn gear_level_rolls_exactly_like_the_full_list() {
    let mut chests = Catalog::measured();
    uniform_entries_as_items(&mut chests);
    let mut rows = chests.clone();
    measured_rolls(&mut rows);
    for old in [chests, rows] {
        let mut new = old.clone();
        let b = new
            .drop_bands
            .iter_mut()
            .find(|b| b.min_level == 21)
            .expect("nhóm cấp 21");
        let full = gear_of_level(&old, 21);
        if let Some(r) = b.rolls.iter_mut().find(|r| r.items == full) {
            r.items.clear();
            r.gear_level = Some(21);
        } else {
            let g = b
                .chests
                .iter_mut()
                .flat_map(|c| c.groups.iter_mut())
                .find(|g| g.items == full)
                .expect("nhóm trang bị cấp 21");
            g.items.clear();
            g.gear_level = Some(21);
        }
        same_rolls(&old, &new);
    }
}

fn same_rolls(old: &Catalog, new: &Catalog) {
    assert!(new.problems().is_empty(), "{:?}", new.problems());
    let mob = old
        .mobs
        .iter()
        .find(|m| (21..=30).contains(&m.level) && !m.drop_one && !m.boss)
        .expect("quái cấp 21–30")
        .clone();
    let rates = Rates::of(old);
    let (a, b) = (expect(old, &mob, rates), expect(new, &mob, rates));
    assert_eq!(a.items, b.items);
    assert_eq!(a.gear_by_quality, b.gear_by_quality);
    let row = b.rows.iter().find(|x| x.gear_level == Some(21)).unwrap();
    assert_eq!(row.items, gear_of_level(old, 21));
    for seed in 0..200 {
        let x = roll_with(old, &mob, &mut Rng::new(seed), rates);
        let y = roll_with(new, &mob, &mut Rng::new(seed), rates);
        assert_eq!(x, y, "seed {seed}");
    }
}

/// Thêm trang bị thường cấp 51 vào bảng vật phẩm: dòng `gear_level = 51` có món đó sau khi tính lại, dòng danh sách thì không.
#[test]
fn a_new_item_of_the_level_joins_the_row() {
    let mut cat = Catalog::measured();
    let model = gear_of_level(&cat, 51)[0];
    let mut item = cat.item(model).unwrap().clone();
    item.id = 99_990;
    item.name = "Kiếm thử".into();
    cat.items.push(item);
    let roll = DropRoll {
        chance: 1.0,
        items: Vec::new(),
        gear_level: Some(51),
        min: 1,
        max: 1,
        quality: 1,
        unlocked: 0.0,
    };
    // Chưa tính lại: bảng tính sẵn chưa có món mới.
    assert!(!roll.pool(&cat).contains(&99_990));
    cat.refresh_gear_pools();
    assert!(roll.pool(&cat).contains(&99_990));
    assert_eq!(roll.pool(&cat).len(), gear_of_level(&cat, 51).len());
    // Cấp không có trang bị: bảng tính sẵn không có, tính ngay ra rỗng.
    let none = DropRoll {
        gear_level: Some(7),
        ..roll.clone()
    };
    assert!(none.pool(&cat).is_empty());
}

/// Kiểm: không kèm `items`, cấp phải có trang bị, số lượng 1–999; `unlocked`, `quality` như dòng thường.
#[test]
fn gear_level_rows_are_checked() {
    let mut base = Catalog::measured();
    measured_rolls(&mut base);
    let check = |f: &dyn Fn(&mut DropRoll)| {
        let mut cat = base.clone();
        let r = &mut cat.drop_bands[0].rolls[2];
        r.items.clear();
        r.gear_level = Some(1);
        f(r);
        cat.problems()
    };
    assert!(check(&|_| {}).is_empty());
    assert!(check(&|r| r.unlocked = 0.4).is_empty());
    let both = check(&|r| r.items = vec![48]);
    assert!(
        both.iter()
            .any(|x| x.contains("items và gear_level không dùng cùng lúc")),
        "{both:?}"
    );
    let empty = check(&|r| r.gear_level = Some(7));
    assert!(
        empty
            .iter()
            .any(|x| x.contains("gear_level 7: không có trang bị thường nào cấp 7")),
        "{empty:?}"
    );
    let qty = check(&|r| r.max = 1000);
    assert!(
        qty.iter().any(|x| x.contains("cần 1 ≤ min ≤ max ≤ 999")),
        "{qty:?}"
    );
    let q = check(&|r| r.quality = 4);
    assert!(q.iter().any(|x| x.contains("phẩm chất 4")), "{q:?}");
    let u = check(&|r| r.unlocked = 2.0);
    assert!(
        u.iter().any(|x| x.contains("unlocked 2 ngoài 0..1")),
        "{u:?}"
    );
}

/// JSON, TOML của dòng cũ không có `gear_level`; dòng mới có, `items` rỗng vẫn ghi ra; đọc lại được cả hai.
#[test]
fn old_rows_serialize_as_before() {
    let mut cat = Catalog::measured();
    measured_rolls(&mut cat);
    let r = &cat.drop_bands[0].rolls[2];
    let v = serde_json::to_value(r).unwrap();
    assert!(v.get("gear_level").is_none(), "{v}");
    assert!(!toml::to_string(r).unwrap().contains("gear_level"));
    let new = DropRoll {
        items: Vec::new(),
        gear_level: Some(21),
        ..r.clone()
    };
    let v = serde_json::to_value(&new).unwrap();
    assert_eq!(v["gear_level"], 21);
    assert_eq!(v["items"], serde_json::json!([]));
    assert_eq!(serde_json::from_value::<DropRoll>(v).unwrap(), new);
    // Dòng chỉ có `gear_level` (không ghi `items`) cũng đọc được.
    let short: DropRoll =
        serde_json::from_value(serde_json::json!({"chance": 0.1, "gear_level": 21})).unwrap();
    assert_eq!(short.gear_level, Some(21));
    assert!(short.items.is_empty());
}
