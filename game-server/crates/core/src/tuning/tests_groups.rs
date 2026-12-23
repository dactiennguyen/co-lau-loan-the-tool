//! Khoá `elements` (`[[element]]`) và `item_groups` (`[[item_group]]`).

use serde_json::json;

use super::*;
use crate::ground::item_group_uses;

fn cat() -> Catalog {
    Catalog::builtin()
}

/// Bảng rơi của world.toml (chủ game chọn, admin production 12/12) liệt kê từng món (`entries`), không nhóm nào trỏ tới
/// `[[item_group]]`: cho nhóm đầu bảng rơi cấp 1–20 trỏ tới `nguyen_lieu_1` và nhóm đầu bảng rơi Luyện Ngục đầu trỏ tới
/// `linh_chau`, như world.toml trước 12/12.
fn grouped() -> Catalog {
    fn point(g: &mut crate::ground::ChestGroup, key: &str) {
        g.entries.clear();
        g.items.clear();
        g.gear_level = None;
        g.item_group = Some(key.into());
    }
    let mut c = cat();
    point(&mut c.drop_bands[0].chests[0].groups[0], "nguyen_lieu_1");
    point(
        &mut c.luyen_nguc.drop_bands[0].chests[0].groups[0],
        "linh_chau",
    );
    c
}

/// Hệ số theo hệ: sửa được số của hệ đã có; tên theo world.toml (`locked` báo); không thêm, bỏ hệ.
#[test]
fn element_numbers_edit_and_name_stays() {
    let def = cat();
    let mut v = Patch::current(ELEMENTS, &def, &def).unwrap().to_json();
    assert_eq!(v.as_array().unwrap().len(), 3);
    v[0]["attack_mul"] = json!(1.2);
    v[1]["hp_per_vitality"] = json!(7);
    v[2]["start"] = json!([10, 25, 10, 10]);
    v[2]["name"] = json!("Băng");
    let p = Patch::from_json(ELEMENTS, &v).unwrap();
    let l = locked(&p, &def);
    assert_eq!(l.len(), 1, "{l:?}");
    assert!(
        l[0].starts_with("elements: [id=4].name chỉ sửa được trong world.toml"),
        "{l:?}"
    );
    let next = patched(&def, &def, &p).unwrap();
    assert_eq!(next.element(1).unwrap().attack_mul, 1.2);
    assert_eq!(next.element(2).unwrap().hp_per_vitality, 7);
    assert_eq!(next.element(4).unwrap().start, [10, 25, 10, 10]);
    assert_eq!(next.element(4).unwrap().name, def.element(4).unwrap().name);
    // Chỉ `start` có cảnh báo (đổi cả nhân vật đã tạo).
    let w = warnings(ELEMENTS, &next, &def);
    assert_eq!(w.len(), 1, "{w:?}");
    assert!(
        w[0].contains("hệ 4") && w[0].contains("cả nhân vật đã tạo"),
        "{w:?}"
    );
    assert!(warnings(ELEMENTS, &def, &def).is_empty());
    // Về mặc định: đúng world.toml.
    assert_eq!(reset(&next, &def, ELEMENTS).unwrap().elements, def.elements);
    // Xuất TOML đọc lại được.
    let t: toml::Table = toml::from_str(&toml_of(ELEMENTS, &next, &def).unwrap()).unwrap();
    let back = Patch::from_json(ELEMENTS, &serde_json::to_value(&t["element"]).unwrap()).unwrap();
    assert_eq!(back, Patch::current(ELEMENTS, &next, &def).unwrap());

    // Hệ lạ, thiếu hệ, trùng hệ.
    let mut extra = v.clone();
    extra.as_array_mut().unwrap().push(json!({ "id": 3, "name": "Mộc", "start": [10, 10, 10, 10],
        "attack_stat": "power", "attack_mul": 1.0, "attack_power_mul": 0.0, "attack_add": 0.0, "hp_per_vitality": 5,
        "accuracy_per_agility": 2.0, "evasion_per_agility": 2.0, "crit_agility_divisor": 8.0 }));
    let e = patched(&def, &def, &Patch::from_json(ELEMENTS, &extra).unwrap()).unwrap_err();
    assert_eq!(e, ["elements: hệ 3 không có (không thêm được hệ)"]);
    let mut fewer = v.clone();
    fewer.as_array_mut().unwrap().pop();
    let e = patched(&def, &def, &Patch::from_json(ELEMENTS, &fewer).unwrap()).unwrap_err();
    assert_eq!(e.len(), 1, "{e:?}");
    assert!(e[0].starts_with("elements: thiếu hệ 4"), "{e:?}");
    let mut twice = v.clone();
    twice[1]["id"] = json!(1);
    let e = patched(&def, &def, &Patch::from_json(ELEMENTS, &twice).unwrap()).unwrap_err();
    assert!(
        e.contains(&"elements: hệ 1 có hơn một dòng".to_string()),
        "{e:?}"
    );
    // Trường lạ.
    let mut odd = v.clone();
    odd[0]["defense_mul"] = json!(1);
    assert!(Patch::from_json(ELEMENTS, &odd).is_err());
}

/// Khoảng hợp lý của từng số một hệ (`data::character::element_range_problems`).
#[test]
fn element_numbers_out_of_range_are_refused() {
    let def = cat();
    let v = Patch::current(ELEMENTS, &def, &def).unwrap().to_json();
    let cases = [
        (
            "start",
            json!([1001, 10, 10, 10]),
            "hệ 1: start mỗi tiềm năng cần 0–1000",
        ),
        (
            "attack_stat",
            json!("vitality"),
            "hệ 1: attack_stat chỉ là power, agility hay inner",
        ),
        ("attack_mul", json!(101.0), "hệ 1: attack_mul cần 0–100"),
        (
            "attack_power_mul",
            json!(-0.5),
            "hệ 1: attack_power_mul cần 0–100",
        ),
        (
            "attack_add",
            json!(10_001.0),
            "hệ 1: attack_add cần 0–10000",
        ),
        (
            "hp_per_vitality",
            json!(0),
            "hệ 1: hp_per_vitality cần 1–1000",
        ),
        (
            "accuracy_per_agility",
            json!(100.5),
            "hệ 1: accuracy_per_agility cần 0–100",
        ),
        (
            "evasion_per_agility",
            json!(-1.0),
            "hệ 1: evasion_per_agility cần 0–100",
        ),
        (
            "crit_agility_divisor",
            json!(0.05),
            "hệ 1: crit_agility_divisor cần 0.1–1000",
        ),
    ];
    for (field, value, want) in cases {
        let mut bad = v.clone();
        bad[0][field] = value;
        let e = patched(&def, &def, &Patch::from_json(ELEMENTS, &bad).unwrap()).unwrap_err();
        assert!(e.iter().any(|x| x == want), "{field}: {e:?}");
    }
}

/// Nhóm vật phẩm: thêm, sửa, bỏ được; bảng rơi trỏ tới nhóm không có thì `Catalog::problems` báo; món lạ, danh sách rỗng,
/// mã sai dạng bị từ chối.
#[test]
fn item_groups_add_edit_remove_and_check() {
    let def = grouped();
    let uses = item_group_uses(&def);
    assert!(
        uses["nguyen_lieu_1"]
            .iter()
            .any(|p| p.starts_with("drop_band ")),
        "{uses:?}"
    );
    assert!(
        uses["linh_chau"]
            .iter()
            .all(|p| p.starts_with("luyen_nguc.drop_bands ")),
        "{uses:?}"
    );
    let unused = def
        .item_groups
        .iter()
        .find(|g| !uses.contains_key(&g.key))
        .unwrap()
        .key
        .clone();

    let mut v = Patch::current(ITEM_GROUPS, &def, &def).unwrap().to_json();
    let list = v.as_array_mut().unwrap();
    list.retain(|g| g["key"] != json!(unused));
    list[0]["items"] = json!([592, 592, 598]);
    list.push(json!({ "key": "da_moi", "name": "Đá mới", "items": [1, 2] }));
    let p = Patch::from_json(ITEM_GROUPS, &v).unwrap();
    assert!(locked(&p, &def).is_empty());
    let next = patched(&def, &def, &p).unwrap();
    assert!(next.item_groups.iter().all(|g| g.key != unused));
    assert_eq!(next.item_groups[0].items, [592, 592, 598]);
    assert!(next.item_groups.iter().any(|g| g.key == "da_moi"));
    // Bảng rơi bốc theo danh sách mới.
    let at = next
        .drop_bands
        .iter()
        .flat_map(|b| b.chests.iter().flat_map(|c| c.groups.iter()))
        .find(|g| g.item_group.as_deref() == Some(next.item_groups[0].key.as_str()))
        .unwrap();
    assert_eq!(&*at.pool(&next), &[592, 592, 598]);
    // Xuất TOML đọc lại được.
    let t: toml::Table = toml::from_str(&toml_of(ITEM_GROUPS, &next, &def).unwrap()).unwrap();
    let back = Patch::from_json(
        ITEM_GROUPS,
        &serde_json::to_value(&t["item_group"]).unwrap(),
    )
    .unwrap();
    assert_eq!(back, Patch::current(ITEM_GROUPS, &next, &def).unwrap());

    // Bỏ (hay đổi mã) nhóm bảng rơi đang trỏ tới: bảng rơi báo không có nhóm.
    let mut gone = def.item_groups.clone();
    gone.retain(|g| g.key != "linh_chau");
    let e = patched(&def, &def, &Patch::ItemGroups(gone)).unwrap_err();
    assert!(
        e.iter().any(|x| x.starts_with("luyen_nguc.drop_bands ")
            && x.ends_with("không có nhóm vật phẩm linh_chau")),
        "{e:?}"
    );

    type Case = (Box<dyn Fn(&mut ItemGroup)>, &'static str);
    let cases: Vec<Case> = vec![
        (
            Box::new(|g| g.items = vec![999_999]),
            "vật phẩm 999999 không có",
        ),
        (Box::new(|g| g.items.clear()), "không có món nào"),
        (Box::new(|g| g.items = vec![1; 101]), "tối đa 100 món"),
        (Box::new(|g| g.name = " ".into()), "tên nhóm rỗng"),
        (
            Box::new(|g| g.key = "Đá Mới".into()),
            "mã chỉ gồm chữ thường không dấu, số, dấu _",
        ),
        (
            Box::new(|g| g.key = String::new()),
            "mã nhóm rỗng hay trùng",
        ),
    ];
    for (edit, want) in cases {
        let mut list = def.item_groups.clone();
        list.push(ItemGroup {
            key: "nhom_thu".into(),
            name: "Nhóm thử".into(),
            items: vec![1],
        });
        edit(list.last_mut().unwrap());
        let e = patched(&def, &def, &Patch::ItemGroups(list)).unwrap_err();
        assert!(e.iter().any(|x| x.contains(want)), "{want}: {e:?}");
    }
    let mut dup = def.item_groups.clone();
    dup.push(dup[0].clone());
    let e = patched(&def, &def, &Patch::ItemGroups(dup)).unwrap_err();
    assert!(
        e.iter().any(|x| x.contains("mã nhóm rỗng hay trùng")),
        "{e:?}"
    );
}

/// Về mặc định cũng kiểm như bản sửa: bảng rơi đã trỏ tới nhóm chỉ bản sửa có thì `item_groups` không về mặc định được.
#[test]
fn reset_is_checked_against_the_other_keys() {
    let def = grouped();
    let mut groups = def.item_groups.clone();
    groups.push(ItemGroup {
        key: "da_moi".into(),
        name: "Đá mới".into(),
        items: vec![1, 2],
    });
    let c = patched(&def, &def, &Patch::ItemGroups(groups)).unwrap();
    let mut bands = c.drop_bands.clone();
    let g = bands
        .iter_mut()
        .flat_map(|b| b.chests.iter_mut().flat_map(|c| c.groups.iter_mut()))
        .find(|g| g.item_group.is_some())
        .unwrap();
    g.item_group = Some("da_moi".into());
    let c = patched(&c, &def, &Patch::DropBands(bands)).unwrap();
    assert_eq!(item_group_uses(&c)["da_moi"].len(), 1);
    let e = reset(&c, &def, ITEM_GROUPS).unwrap_err();
    assert!(
        e.iter()
            .any(|x| x.ends_with("không có nhóm vật phẩm da_moi")),
        "{e:?}"
    );
    // Bảng rơi về mặc định trước thì được.
    let c = reset(&c, &def, DROP_BANDS).unwrap();
    assert_eq!(
        reset(&c, &def, ITEM_GROUPS).unwrap().item_groups,
        def.item_groups
    );
    assert_eq!(
        reset(&c, &def, "khong_co").unwrap_err(),
        Vec::<String>::new()
    );
}
