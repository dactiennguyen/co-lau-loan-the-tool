use serde_json::json;

use super::*;

fn cat() -> Catalog {
    Catalog::builtin()
}

#[test]
fn every_key_round_trips_through_json() {
    let c = cat();
    for key in KEYS {
        let p = Patch::current(key, &c, &c).unwrap();
        let back = Patch::from_json(key, &p.to_json()).unwrap();
        assert_eq!(back, p, "{key}");
        assert_eq!(back.key(), key);
    }
    assert!(Patch::current("khong_co", &c, &c).is_none());
    assert!(Patch::from_json("khong_co", &json!([])).is_err());
}

#[test]
fn a_bad_patch_is_refused_with_the_catalog_problems() {
    let c = cat();
    let mut shops = c.shops.clone();
    shops[0].rows[0].price = 0;
    let err = patched(&c, &c, &Patch::Shops(shops)).unwrap_err();
    assert!(err.iter().any(|e| e.contains("giá phải trong")), "{err:?}");

    let mut bands = c.drop_bands.clone();
    let mut copy = bands[0].clone();
    copy.max_level = copy.min_level;
    bands.push(copy);
    let err = patched(&c, &c, &Patch::DropBands(bands)).unwrap_err();
    assert!(err.iter().any(|e| e.contains("chồng lên")), "{err:?}");

    let err = Patch::from_json(
        SHOPS,
        &json!([{ "id": 1, "npc": 1, "name": "x", "rows": [], "gia": 1 }]),
    )
    .unwrap_err();
    assert!(err.starts_with("Sai dạng"), "{err}");
}

#[test]
fn mob_drops_replace_only_the_listed_mobs_and_reset_restores_world_toml() {
    let c = cat();
    let mob = c.mobs[0].id;
    let other = c.mobs[1].clone();
    let item = c.items[0].id;
    let p = Patch::from_json(
        MOB_DROPS,
        &json!({ mob.to_string(): [{ "item": item, "qty": 2, "chance": 0.5 }] }),
    )
    .unwrap();
    let next = patched(&c, &c, &p).unwrap();
    assert_eq!(next.mob(mob).unwrap().drops.len(), 1);
    assert_eq!(next.mob(mob).unwrap().drops[0].qty, 2);
    assert_eq!(next.mob(other.id).unwrap().drops, other.drops);
    // Bản đang chạy chỉ gồm quái khác mặc định.
    assert_eq!(Patch::current(MOB_DROPS, &next, &c), Some(p));

    let back = reset(&next, &c, MOB_DROPS).unwrap();
    assert_eq!(back.mob(mob).unwrap().drops, c.mob(mob).unwrap().drops);
    assert_eq!(
        Patch::current(MOB_DROPS, &back, &c),
        Some(Patch::MobDrops(MobDrops::new()))
    );

    let err = Patch::MobDrops([(999_999, Vec::new())].into())
        .apply(&mut c.clone(), &c)
        .unwrap_err();
    assert_eq!(err, ["mob_drops: quái 999999 không có"]);
}

#[test]
fn diff_matches_rows_by_their_id_not_their_position() {
    let before = json!([
        { "id": 1, "rows": [{ "slot": 1, "price": 10 }, { "slot": 2, "price": 20 }] },
        { "id": 2, "rows": [] },
    ]);
    let after = json!([
        { "id": 1, "rows": [{ "slot": 2, "price": 25 }] },
        { "id": 2, "rows": [] },
        { "id": 3, "rows": [] },
    ]);
    let d = diff(&before, &after);
    let paths: Vec<&str> = d.iter().map(|c| c.path.as_str()).collect();
    assert_eq!(
        paths,
        [
            "[id=1].rows[slot=1].price",
            "[id=1].rows[slot=1].slot",
            "[id=1].rows[slot=2].price",
            "[id=3].id",
            "[id=3].rows",
        ]
    );
    assert_eq!(d[0].after, None);
    assert_eq!(d[2].before, Some(json!(20)));
    assert_eq!(d[2].after, Some(json!(25)));
    assert_eq!(d[3].before, None);
    assert!(diff(&before, &before).is_empty());
}

#[test]
fn shop_warnings_flag_big_price_jumps_and_cheap_xu_khoa() {
    use crate::wallet::Currency;
    let c = cat();
    assert!(
        warnings(SHOPS, &c, &c).is_empty(),
        "{:?}",
        warnings(SHOPS, &c, &c)
    );
    let mut next = c.clone();
    let s = next
        .shops
        .iter_mut()
        .find(|s| s.currency == Currency::Xu as u8)
        .unwrap();
    let (id, item, price) = (s.id, s.rows[0].item, s.rows[0].price);
    s.rows[0].price = price * 3;
    let w = warnings(SHOPS, &next, &c);
    assert!(
        w.iter()
            .any(|x| x.contains(&format!("cửa hàng {id}")) && x.contains("300%")),
        "{w:?}"
    );

    // Bán cùng món bằng Xu khóa rẻ hơn giá Xu.
    let mut next = c.clone();
    let k = next
        .shops
        .iter_mut()
        .find(|s| s.currency == Currency::XuKhoa as u8)
        .unwrap();
    k.rows.push(crate::shops::ShopRowDef {
        slot: 9999,
        item,
        price: 1,
        currency: None,
    });
    let w = warnings(SHOPS, &next, &c);
    assert!(
        w.iter().any(|x| x.contains("rẻ hơn mức thấp nhất")),
        "{w:?}"
    );
    assert_eq!(w.len(), 1, "chỉ dòng mới: {w:?}");
    assert!(warnings(DROP_BANDS, &next, &c).is_empty());
}

/// TOML xuất ra đọc lại được thành đúng mục đó (cùng dạng world.toml).
#[test]
fn exported_toml_reads_back() {
    let def = cat();
    let mut c = def.clone();
    c.mobs[0].drops = vec![crate::data::Drop {
        item: c.drop_bands[0].rolls[0].items[0],
        qty: 2,
        chance: 0.25,
    }];
    c.luong_exchange.xu += 1;
    c.map_bosses[0].hp = Some(5_000);
    c.map_bosses[0].respawn_secs = Some(600);
    c.map_bosses[1].enabled = false;
    for key in KEYS {
        let text = toml_of(key, &c, &def).unwrap();
        let t: toml::Table = toml::from_str(&text).unwrap_or_else(|e| panic!("{key}: {e}\n{text}"));
        let v = match key {
            DROP_BANDS => t["drop_band"].clone(),
            DROP_QUALITY => t["gear"]["drop_quality"].clone(),
            SHOPS => t["shop"].clone(),
            LUONG_EXCHANGE => t["luong_exchange"].clone(),
            MAP_BOSSES => t["map_boss"].clone(),
            _ => {
                let mut m = toml::Table::new();
                m.insert(c.mobs[0].id.to_string(), t["drops"].clone());
                toml::Value::Table(m)
            }
        };
        let back = Patch::from_json(key, &serde_json::to_value(v).unwrap()).unwrap();
        assert_eq!(back, Patch::current(key, &c, &def).unwrap(), "{key}");
    }
    let all = export(&c, &def).unwrap();
    assert!(
        all.contains("luong_exchange: thay [luong_exchange]"),
        "{all}"
    );
    assert!(all.contains("mob_drops"));
    assert!(all.contains("map_bosses: thay [[map_boss]]"), "{all}");
    assert!(!all.contains("===== shops"));
    assert!(export(&def, &def).unwrap().contains("Không có mục nào"));
}

/// Boss bản đồ: bản sửa sai bị từ chối bằng câu của `map_problems`; khác biệt so theo `spawn`.
#[test]
fn map_bosses_patch_is_checked_and_diffed_by_spawn() {
    let c = cat();
    let mut b = c.map_bosses.clone();
    b[0].zones = vec![0, 100];
    let err = patched(&c, &c, &Patch::MapBosses(b)).unwrap_err();
    assert!(
        err.iter().any(|e| e.contains("khu phải nhỏ hơn")),
        "{err:?}"
    );

    let mut b = c.map_bosses.clone();
    b[0].count = 11;
    let err = patched(&c, &c, &Patch::MapBosses(b)).unwrap_err();
    assert!(err.iter().any(|e| e.contains("count lớn hơn")), "{err:?}");

    let normal = c
        .spawns
        .iter()
        .find(|s| c.mob(s.mob).is_some_and(|m| !m.boss))
        .unwrap();
    let mut b = c.map_bosses.clone();
    b[0].spawn = normal.id;
    let err = patched(&c, &c, &Patch::MapBosses(b)).unwrap_err();
    assert!(err.iter().any(|e| e.contains("không phải boss")), "{err:?}");

    let mut b = c.map_bosses.clone();
    let spawn = b[1].spawn;
    b[1].enabled = false;
    b.remove(0);
    let next = patched(&c, &c, &Patch::MapBosses(b)).unwrap();
    let before = Patch::current(MAP_BOSSES, &c, &c).unwrap().to_json();
    let after = Patch::current(MAP_BOSSES, &next, &c).unwrap().to_json();
    let ch = diff(&before, &after);
    let paths: Vec<&str> = ch.iter().map(|x| x.path.as_str()).collect();
    assert!(
        paths.contains(&format!("[spawn={spawn}].enabled").as_str()),
        "{paths:?}"
    );
    // Bỏ một dòng chỉ là các ô của dòng đó, không đẩy các dòng sau thành "đổi".
    assert!(ch.iter().filter(|x| x.after.is_none()).all(|x| x
        .path
        .starts_with(&format!("[spawn={}]", c.map_bosses[0].spawn))));
    assert_eq!(ch.iter().filter(|x| x.after.is_some()).count(), 1, "{ch:?}");
}
