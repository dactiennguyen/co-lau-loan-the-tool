//! Khoá `exp_potions`: số EXP của Bình Kinh Nghiệm.

use serde_json::json;

use super::*;

fn exp(c: &Catalog, id: u32) -> u64 {
    c.item(id).unwrap().use_effect.as_ref().unwrap().exp
}

/// Mặc định là số của world.toml; sửa số được; bình vắng mặt trong bản sửa về world.toml; xuất TOML chỉ bình đã đổi; đặt lại.
#[test]
fn exp_potions_edit_export_and_reset() {
    let def = Catalog::builtin();
    let v = Patch::current(EXP_POTIONS, &def, &def).unwrap().to_json();
    assert_eq!(
        v,
        json!([{ "id": 919, "exp": 1_000_000 }, { "id": 920, "exp": 10_000_000 }])
    );

    let e = json!([{ "id": 919, "exp": 2_500_000 }, { "id": 920, "exp": 10_000_000 }]);
    let next = patched(&def, &def, &Patch::from_json(EXP_POTIONS, &e).unwrap()).unwrap();
    assert_eq!((exp(&next, 919), exp(&next, 920)), (2_500_000, 10_000_000));
    assert!(warnings(EXP_POTIONS, &next, &def).is_empty());
    let toml = export(&next, &def).unwrap();
    assert!(
        toml.contains("# [[item]] id = 919 (Bình Kinh Nghiệm Nhỏ)\nuse = { exp = 2500000 }"),
        "{toml}"
    );
    assert!(
        !toml.contains("id = 920 ("),
        "bình không đổi không in: {toml}"
    );

    let only = json!([{ "id": 920, "exp": 7 }]);
    let next2 = patched(&next, &def, &Patch::from_json(EXP_POTIONS, &only).unwrap()).unwrap();
    assert_eq!((exp(&next2, 919), exp(&next2, 920)), (1_000_000, 7));

    let back = reset(&next2, &def, EXP_POTIONS).unwrap();
    assert_eq!(
        Patch::current(EXP_POTIONS, &back, &def),
        Patch::current(EXP_POTIONS, &def, &def)
    );
}

/// Không thêm bình mới (món không có `use.exp`), không lặp bình, số trong 1..=EXP_POTION_MAX.
#[test]
fn exp_potions_reject_bad_rows() {
    let def = Catalog::builtin();
    let bad = |v: serde_json::Value| {
        patched(&def, &def, &Patch::from_json(EXP_POTIONS, &v).unwrap()).unwrap_err()
    };
    let e = bad(json!([{ "id": 7, "exp": 5 }]));
    assert!(
        e.iter()
            .any(|m| m.contains("món 7 không phải Bình Kinh Nghiệm")),
        "{e:?}"
    );
    let e = bad(json!([{ "id": 919, "exp": 0 }]));
    assert!(e.iter().any(|m| m.contains("bình 919 cần 1–")), "{e:?}");
    let e = bad(json!([{ "id": 919, "exp": EXP_POTION_MAX + 1 }]));
    assert!(e.iter().any(|m| m.contains("bình 919 cần 1–")), "{e:?}");
    let e = bad(json!([{ "id": 919, "exp": 5 }, { "id": 919, "exp": 6 }]));
    assert!(e.iter().any(|m| m.contains("919")), "{e:?}");
    assert!(Patch::from_json(EXP_POTIONS, &json!([{ "id": 919, "exp": 5, "x": 1 }])).is_err());
}
