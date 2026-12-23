//! Khoá `pets`: dòng chỉ số gốc của thú cưng.

use serde_json::json;

use super::*;
use crate::gear::{self, Stat};

fn cat() -> Catalog {
    Catalog::builtin()
}

fn base(c: &Catalog, id: u32) -> Vec<(Stat, u32)> {
    gear::base_lines(c, id, 0, 0)
}

/// Mặc định là đúng dòng của world.toml; sửa số, thêm, bỏ dòng được; chỉ số nhân vật dùng số mới; thú vắng mặt trong bản
/// sửa về world.toml; đặt lại về world.toml.
#[test]
fn pet_lines_edit_and_reset() {
    let def = cat();
    let v = Patch::current(PETS, &def, &def).unwrap().to_json();
    let ids: Vec<u64> = v
        .as_array()
        .unwrap()
        .iter()
        .map(|p| p["id"].as_u64().unwrap())
        .collect();
    assert_eq!(ids, [423, 424, 425, 733, 798, 833, 834, 835, 836, 627, 630]);
    assert_eq!(
        v[0]["lines"],
        json!([{ "stat": "absorb", "value": 2 }, { "stat": "hp_pct", "value": 3 }])
    );

    let mut e = v.clone();
    e[0]["lines"] = json!([{ "stat": "hp_pct", "value": 5 }, { "stat": "crit", "value": 1 }]);
    let next = patched(&def, &def, &Patch::from_json(PETS, &e).unwrap()).unwrap();
    assert_eq!(base(&next, 423), [(Stat::Crit, 1), (Stat::HpPct, 5)]);
    let eq = next.item(423).unwrap().equip.as_ref().unwrap();
    assert_eq!((eq.absorb, eq.pet, eq.durability), (0, 9302, 0));
    assert_eq!(base(&next, 424), base(&def, 424));
    let w = warnings(PETS, &next, &def);
    assert_eq!(w.len(), 1, "{w:?}");
    assert!(
        w[0].starts_with("pets: thú 423 Thú cưng Slime khác mặc định"),
        "{w:?}"
    );
    assert!(warnings(PETS, &def, &def).is_empty());

    // Bản sửa chỉ có thú 424: thú 423 về dòng của world.toml.
    let only = json!([{ "id": 424, "lines": [{ "stat": "attack_pct", "value": 4 }] }]);
    let next2 = patched(&next, &def, &Patch::from_json(PETS, &only).unwrap()).unwrap();
    assert_eq!(base(&next2, 423), base(&def, 423));
    assert_eq!(base(&next2, 424), [(Stat::AttackPct, 4)]);

    let back = reset(&next2, &def, PETS).unwrap();
    assert_eq!(
        Patch::current(PETS, &back, &def),
        Patch::current(PETS, &def, &def)
    );
}

/// Bản sửa sai bị từ chối với câu có mã thú: món không phải thú, thú hai dòng, số dòng, chỉ số trùng, số ngoài khoảng.
#[test]
fn bad_pet_lines_are_rejected() {
    let def = cat();
    let bad = json!([
        { "id": 408, "lines": [{ "stat": "hp", "value": 10 }] },
        { "id": 423, "lines": [] },
        { "id": 423, "lines": [{ "stat": "hp_pct", "value": 3 }] },
        { "id": 424, "lines": [{ "stat": "absorb", "value": 101 }, { "stat": "absorb", "value": 1 }] },
        { "id": 425, "lines": [{ "stat": "hp", "value": 0 }] },
        { "id": 733, "lines": [
            { "stat": "hp", "value": 1 }, { "stat": "attack", "value": 1 }, { "stat": "defense", "value": 1 },
            { "stat": "crit", "value": 1 }
        ] },
        { "id": 627, "lines": [{ "stat": "hp", "value": 1_000_001 }] }
    ]);
    let e = patched(&def, &def, &Patch::from_json(PETS, &bad).unwrap()).unwrap_err();
    assert_eq!(
        e,
        [
            "pets: thú 423 có hơn một dòng",
            "pets: món 408 không phải thú cưng (không thêm được thú)",
            "pets: thú 423 cần 1–3 dòng",
            "pets: thú 424 dòng absorb cần 1–100",
            "pets: thú 424 có hai dòng absorb",
            "pets: thú 425 dòng hp cần 1–1000000",
            "pets: thú 733 cần 1–3 dòng",
            "pets: thú 627 dòng hp cần 1–1000000",
        ]
    );
    assert!(Patch::from_json(PETS, &json!([{ "id": 423, "lines": [], "name": "x" }])).is_err());
    assert!(Patch::from_json(
        PETS,
        &json!([{ "id": 423, "lines": [{ "stat": "luck", "value": 1 }] }])
    )
    .is_err());
}

/// Xuất TOML: dòng `equip` đầy đủ của thú đã đổi, đọc lại ra đúng các dòng; thú không đổi không in.
#[test]
fn pet_toml_is_the_equip_line() {
    let def = cat();
    let mut c = def.clone();
    let eq = c.items.iter_mut().find(|i| i.id == 425).unwrap();
    eq.equip.as_mut().unwrap().crit = 4;
    let text = toml_of(PETS, &c, &def).unwrap();
    assert!(!text.contains("id = 423"), "{text}");
    assert!(
        text.starts_with("# [[item]] id = 425 (Thú cưng Dơi nhỏ)\n"),
        "{text}"
    );
    let t: toml::Table = toml::from_str(&text).unwrap_or_else(|e| panic!("{e}\n{text}"));
    let back: crate::data::EquipDef = t["equip"].clone().try_into().unwrap();
    assert_eq!(
        PetStats::of(425, &back),
        PetStats::of(425, c.item(425).unwrap().equip.as_ref().unwrap())
    );
    assert_eq!(
        (back.slot, back.pet, back.fixed, back.durability),
        (crate::data::EquipSlot::Pet, 9301, true, 0)
    );
    assert!(export(&c, &def)
        .unwrap()
        .contains("pets: thay equip của [[item]] thú cưng"));
    assert!(toml_of(PETS, &def, &def).unwrap().is_empty());
}
