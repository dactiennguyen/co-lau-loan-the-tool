use super::*;
use crate::match3::AiWeights;

#[test]
fn the_bundled_data_is_valid() {
    let cat = Catalog::parse(BUILTIN).unwrap();
    assert_eq!(cat.maps.len(), 33); // 26 bản đồ của game gốc (kể cả M26 Doanh Trại, M27 Sơn Trại) + M16 Thiên Môn, M17 Mẫu Sơn, M30 Tuyết Lĩnh, M31 Hỏa Diệm Sơn, M33 Vạn Độc Trạch, M34 Bích Hải Đảo vẽ mới, M32 chiến trường Tranh Bá
    assert_eq!(
        cat.maps[..2]
            .iter()
            .map(|m| (m.id, m.name.as_str(), m.width, m.height))
            .collect::<Vec<_>>(),
        [
            (1, "Làng Thanh Khê", 4992, 736),
            (2, "Trại Vân Sơn", 2880, 1120)
        ]
    );
    assert_eq!(
        cat.quests.iter().map(|q| q.id).collect::<Vec<_>>(),
        (1..=112).collect::<Vec<_>>(),
        "1 là Nhiệm vụ tân thủ; 63–80 chuỗi Thiên Môn – Mẫu Sơn, 81–88 chuỗi Tuyết Lĩnh, 89–96 chuỗi Hỏa Diệm Sơn, 97–104 chuỗi Vạn Độc Trạch, 105–112 chuỗi Bích Hải Đảo của project"
    );
    assert!(cat.inside(cat.start.map, cat.start.x, cat.start.y));
    assert!(cat.spawns.iter().all(|s| cat.inside(s.map, s.x, s.y)));
    assert_eq!(Catalog::sample().quests.len(), 3);
}

#[test]
fn the_exp_table_is_the_owners() {
    let cat = Catalog::measured();
    // Chủ game chọn (admin production 13/12): cấp tối đa 300 (game gốc 251). Cấp 1–20 như game gốc [Đo hồ sơ nhân vật:
    // cấp 1: 0 → 50, cấp 3: 150 → 300]; từ cấp 21 EXP tăng dần tới gấp đôi game gốc ở cấp 100 (cấp 21 gốc 2.041);
    // cấp 251–299 thêm 42.000 mỗi cấp; cấp 300 giữ mốc cuối của game gốc.
    assert_eq!(cat.max_level(), 300);
    assert_eq!(
        (cat.exp_to_next(1), cat.exp_to_next(3), cat.exp_to_next(21)),
        (50, 150, 2065)
    );
    assert_eq!(
        (cat.exp_to_next(100), cat.exp_to_next(250)),
        (259_684, 3_958_000)
    );
    assert_eq!(
        (
            cat.exp_to_next(251),
            cat.exp_to_next(299),
            cat.exp_to_next(300)
        ),
        (4_000_000, 6_016_000, 2_022_973_247)
    );
    assert_eq!(cat.exp_to_next(0), 50);
    let mut plain = cat.clone();
    plain.level_exp.clear();
    assert_eq!((plain.max_level(), plain.exp_to_next(10)), (150, 10_000));
}

#[test]
fn mobs_get_smarter_with_level_and_bosses_are_smartest() {
    let cat = Catalog::measured();
    let mut m = cat.mob(1).unwrap().clone();
    let smart = |m: &MobDef| crate::match3::smartness(cat.mob_ai(m));
    let mut last = 0.0;
    // Một cấp trong mỗi bậc của world.toml (chủ game chọn, admin production 12/12): 1–10, 11–50, 51–100, 101–150, 151+
    // khôn 10 / 50 / 70 / 80 / 90%. Trước đó (09/12) bậc 1–9 khôn 20%; game gốc [Đo] cấp 7–29: 33–45%.
    for (level, want) in [(1, 0.10), (20, 0.50), (60, 0.70), (120, 0.80), (160, 0.90)] {
        m.level = level;
        assert!(smart(&m) > last, "cấp {level}");
        assert!(
            (smart(&m) - want).abs() < 0.01,
            "cấp {level} khôn {want}: {}",
            smart(&m)
        );
        last = smart(&m);
    }
    m.boss = true;
    assert_eq!(cat.mob_ai(&m), &cat.ai_boss);
    assert!(smart(&m) > last, "boss khôn nhất");
    m.ai = Some(AiWeights::default());
    assert_eq!(
        cat.mob_ai(&m),
        &AiWeights::default(),
        "ai khai trong dữ liệu thì dùng"
    );
}

#[test]
fn near_uses_straight_line_distance() {
    assert!(near(0, 0, 96, 0, TALK_RANGE));
    assert!(!near(0, 0, 97, 0, TALK_RANGE));
    assert!(near(100, 100, 160, 180, 100)); // 60, 80 → 100
    assert!(!near(100, 100, 161, 180, 100));
}

/// Kỹ năng chủ game đổi số so với game gốc: chỉ hiệu ứng, còn tên, điểm, cấp, nội lực vẫn như gốc.
/// Rỗng từ 28/12/2026: Hỏa Kiếm Thuật 1001 trả về số kiếm lửa gốc (`tools/skills-to-toml.py` FIRE).
const OWNER_CHANGED: [u32; 0] = [];

// Đo: gói `s2c/30` của game gốc (`data/skills.json` ở gốc repo).
#[test]
fn skills_are_the_original_games() {
    let cat = Catalog::measured();
    let text = std::fs::read_to_string(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../data/skills.json"
    ))
    .unwrap();
    let json: serde_json::Value = serde_json::from_str(&text).unwrap();
    let mut levels = 0;
    for (el, tree) in json["trees"].as_object().unwrap() {
        for s in tree.as_array().unwrap() {
            let id = s["id"].as_u64().unwrap() as u32;
            let k = cat
                .skill(id)
                .unwrap_or_else(|| panic!("thiếu kỹ năng {id}"));
            assert_eq!(k.name, s["name"].as_str().unwrap());
            assert_eq!(k.element.to_string(), *el);
            let pre = s["prerequisite"].as_i64().unwrap();
            assert_eq!(k.requires, (pre >= 0).then_some(pre as u32), "{id}");
            let lv = s["levels"].as_array().unwrap();
            assert_eq!(k.max_level as usize, lv.len());
            for l in lv {
                let n = l["level"].as_u64().unwrap() as u8;
                assert_eq!(k.points.at(n) as u64, l["cost"].as_u64().unwrap());
                assert_eq!(k.level.at(n) as u64, l["requiredLevel"].as_u64().unwrap());
                assert_eq!(k.mp.at(n) as u64, l["mana"].as_u64().unwrap());
                if !OWNER_CHANGED.contains(&id) {
                    assert_eq!(
                        k.describe(n),
                        l["description"].as_str().unwrap(),
                        "{id} cấp {n}"
                    );
                }
                levels += 1;
            }
        }
    }
    assert_eq!((cat.skills.len(), levels), (27, 540));
    let not_yet: Vec<u32> = cat
        .skills
        .iter()
        .filter(|k| !k.usable())
        .map(|k| k.id)
        .collect();
    assert!(not_yet.is_empty(), "{not_yet:?}");
    for id in [1002, 2001, 2002, 4002] {
        let k = cat.skill(id).unwrap();
        assert!(k.usable() && (k.buff.is_some() || k.sap.is_some()), "{id}");
    }
}

// Chủ game 18/12/2026: nâng cấp nào cũng phải được gì đó. Trừ Hỏa Kiếm Thuật 1001: 28/12/2026 trả về game gốc, có 9 lần
// nâng không đổi gì (số kiếm dừng ở 8–10 từ cấp 9, % đi tiếp tăng mỗi 2 cấp).
#[test]
fn every_level_up_changes_the_skill() {
    let cat = Catalog::measured();
    for k in cat.skills.iter().filter(|k| k.id != 1001) {
        for n in 2..=k.max_level {
            assert_ne!(k.describe(n - 1), k.describe(n), "{} cấp {n}", k.id);
        }
    }
}

#[test]
fn fire_sword_skill_never_gets_weaker() {
    let cat = Catalog::measured();
    let k = cat.skill(1001).unwrap();
    let f = k.fire.as_ref().unwrap();
    assert_eq!((f.min.at(1), f.max.at(1)), (5, 7), "cấp 1 như game gốc");
    assert_eq!(
        (f.min.at(20), f.max.at(20), k.keep_turn.at(20)),
        (8, 10, 60)
    );
    for n in 2..=k.max_level {
        assert!(
            f.min.at(n) >= f.min.at(n - 1) && f.max.at(n) >= f.max.at(n - 1),
            "cấp {n}"
        );
        assert!(f.min.at(n) <= f.max.at(n), "cấp {n}");
        assert!(k.keep_turn.at(n) >= k.keep_turn.at(n - 1), "cấp {n}");
    }
}

#[test]
fn bad_data_lists_every_problem() {
    let text = r#"
            start = { map = 1, x = 900, y = 10 }
            [[map]]
            id = 1
            name = "A"
            width = 800
            height = 600
            [[npc]]
            id = 1
            name = "N"
            map = 9
            x = 0
            y = 0
            [[npc]]
            id = 2
            name = "M"
            map = 1
            x = 10
            y = 600
            [[mob]]
            id = 4
            name = "Q"
            level = 0
            hp = 0
            attack = 1
            skills = [12]
            drops = [{ item = 77, qty = 1, chance = 1.5 }]
            [[spawn]]
            id = 1
            mob = 9
            map = 1
            x = 5000
            y = 0
            [[portal]]
            id = 1
            name = "Cổng"
            map = 1
            x = 10
            y = 10
            to_map = 5
            to_x = 0
            to_y = 0
            [[quest]]
            id = 1
            name = "Một"
            giver = 7
            requires = { quest = 2 }
            steps = [ { kind = "talk", npc = 5, text = "x" }, { kind = "give", npc = 1, item = 99, count = 0, text = "y" } ]
            reward = { items = [[42, 1]] }
            [[quest]]
            id = 2
            name = "Hai"
            giver = 1
            requires = { quest = 1 }
            steps = [ { kind = "kill", mob = 3, count = 1, text = "z" } ]
        "#;
    let err = Catalog::parse(text).unwrap_err();
    for want in [
        "start: (900, 10) nằm ngoài bản đồ 1 (800 × 600)",
        "NPC 1: bản đồ 9 không có",
        "NPC 2: (10, 600) nằm ngoài bản đồ 1 (800 × 600)",
        "cổng 1, chỗ đến: bản đồ 5 không có",
        "nhiệm vụ 1: NPC giao nhiệm vụ 7 không có",
        "nhiệm vụ 1, bước 1: NPC 5 không có",
        "nhiệm vụ 1, bước 2: vật phẩm 99 không có",
        "nhiệm vụ 1, bước 2: count phải lớn hơn 0",
        "nhiệm vụ 1: phần thưởng vật phẩm 42 không có",
        "nhiệm vụ 2, bước 1: quái 3 không có",
        "nhiệm vụ 1 → 2 yêu cầu nhau thành vòng",
        "quái 4: cấp 0 ngoài 1..=150",
        "quái 4: hp phải lớn hơn 0",
        "quái 4: đồ rơi vật phẩm 77 không có",
        "quái 4: kỹ năng 12 không có",
        "quái 4: đồ rơi vật phẩm 77 chance 1.5 ngoài 0..1",
        "spawn 1: quái 9 không có",
        "spawn 1: (5000, 0) nằm ngoài bản đồ 1 (800 × 600)",
    ] {
        assert!(err.contains(want), "thiếu \"{want}\" trong:\n{err}");
    }
    let long_name = format!(
            "start = {{ map = 1, x = 0, y = 0 }}\n[[map]]\nid = 1\nname = \"{}\"\nwidth = 64\nheight = 64",
            "a".repeat(NAME_MAX + 1)
        );
    assert_eq!(
        Catalog::parse(&long_name).unwrap_err(),
        "bản đồ 1: tên dài 101 ký tự, tối đa 100"
    );
    assert!(Catalog::parse("[[quest]]\nid = 1\nkhongco = 2")
        .unwrap_err()
        .starts_with("Sai cú pháp"));
}

#[test]
fn items_with_durability_percent_heal_exp_x2_and_hammers() {
    let cat = Catalog::measured();
    let hoan = cat.item(0).unwrap();
    assert_eq!(hoan.name, "Hoàn Linh Dược");
    assert_eq!(
        hoan.use_effect.as_ref().unwrap().heal(145),
        36,
        "A1, P5: +36 ở 145"
    );
    assert_eq!(
        hoan.use_effect.as_ref().unwrap().heal(682),
        170,
        "F3: +170 ở 682"
    );
    assert_eq!(
        cat.item(7).unwrap().use_effect.as_ref().unwrap().exp_hours,
        24
    );
    assert!(cat.item(10002).unwrap().repair);
    let bag_levels: Vec<u8> = [432, 433, 619, 620, 621]
        .map(|id| cat.item(id).unwrap().use_effect.as_ref().unwrap().bag_level)
        .into();
    assert_eq!(bag_levels, [1, 2, 3, 4, 5], "Túi vải cấp 1–5");
    assert!(
        cat.item(47)
            .unwrap()
            .use_effect
            .as_ref()
            .unwrap()
            .reset_points
    );
    assert!(
        cat.item(645)
            .unwrap()
            .use_effect
            .as_ref()
            .unwrap()
            .reset_skills
    );
    assert_eq!(
        cat.max_durability(48),
        60,
        "Nón Lá: độ bền 60 như data/items.json"
    );
    assert_eq!(cat.max_durability(1), 0);

    let text = r#"
            start = { map = 1, x = 0, y = 0 }
            [[map]]
            id = 1
            name = "A"
            width = 64
            height = 64
            [[item]]
            id = 1
            name = "Rỗng"
            use = {}
            [[item]]
            id = 2
            name = "Quá tay"
            use = { hp_percent = 101 }
            [[item]]
            id = 3
            name = "Búa lạ"
            repair = true
            equip = { slot = "weapon" }
            [[item]]
            id = 4
            name = "Túi lạ"
            use = { bag_level = 6 }
            [[item]]
            id = 5
            name = "Túi hồi máu"
            use = { bag_level = 1, hp = 10 }
            [[item]]
            id = 6
            name = "Tẩy cả hai"
            use = { reset_points = true, reset_skills = true }
            [[item]]
            id = 7
            name = "Bình quá to"
            use = { exp = 100000000001 }
            [[item]]
            id = 8
            name = "Bình hồi máu"
            use = { exp = 5, hp = 10 }
            [battle]
            wear_hit_chance = 1.5
        "#;
    let err = Catalog::parse(text).unwrap_err();
    for want in [
        "vật phẩm 1: use không có công dụng nào",
        "vật phẩm 2: use.hp_percent phải trong 0..=100",
        "vật phẩm 3: búa sửa đồ (repair) không thể mặc hay dùng được",
        "vật phẩm 4: use.bag_level phải trong 0..=5",
        "vật phẩm 5: use.exp, exp_hours, exp_lock_days, bag_level, reset_points, reset_skills, auto_minutes không đi cùng nhau",
        "vật phẩm 6: use.exp, exp_hours, exp_lock_days, bag_level, reset_points, reset_skills, auto_minutes không đi cùng nhau",
        "vật phẩm 7: use.exp phải trong 0..=100000000000",
        "vật phẩm 8: use.exp, exp_hours, exp_lock_days, bag_level, reset_points, reset_skills, auto_minutes không đi cùng nhau",
        "battle: wear_skill_chance, wear_hit_chance phải trong 0..=1",
    ] {
        assert!(err.contains(want), "thiếu \"{want}\" trong:\n{err}");
    }
}

#[test]
fn numbers_too_big_for_the_database_are_rejected() {
    let text = r#"
            start = { map = 1, x = 0, y = 0 }
            [character]
            mp_max = 2000000
            [battle]
            exp_per_star = 2000000000000
            [[map]]
            id = 1
            name = "A"
            width = 64
            height = 64
            [[item]]
            id = 3000000000
            name = "Kiếm"
            price = 2000000000000
            equip = { slot = "weapon", attack = 1000001 }
            [[mob]]
            id = 1
            name = "Q"
            level = 1
            hp = 1000001
            attack = 1
        "#;
    let err = Catalog::parse(text).unwrap_err();
    for want in [
        "vật phẩm 3000000000: mã 3000000000 lớn hơn 2147483647",
        "vật phẩm 3000000000: equip.attack = 1000001 lớn hơn 1000000",
        "vật phẩm 3000000000: price = 2000000000000 lớn hơn 1000000000000",
        "quái 1: hp = 1000001 lớn hơn 1000000",
        "character: mp_max = 2000000 lớn hơn 1000000",
        "battle: exp_per_star = 2000000000000 lớn hơn 1000000000000",
    ] {
        assert!(err.contains(want), "thiếu \"{want}\" trong:\n{err}");
    }
}

// Đo: bảng `it1` của game gốc (`data/items.json` ở gốc repo, bản 33): mọi món còn dùng có trong world.toml với đúng
// tên, xếp chồng, ô mặc, cấp mặc, giới tính, độ bền, mã hình thú cưng, mã tấm hình nón/áo/vũ khí. Mã 1–4 của bộ mẫu
// chiếm chỗ nên món game mã 1–4 lấy 10000 + mã.
#[test]
fn items_are_the_original_games() {
    use crate::data::EquipSlot;
    let cat = Catalog::measured();
    let text = std::fs::read_to_string(concat!(
        env!("CARGO_MANIFEST_DIR"),
        "/../../../data/items.json"
    ))
    .unwrap();
    let json: serde_json::Value = serde_json::from_str(&text).unwrap();
    let game = json["items"].as_array().unwrap();
    let server_id = |id: u32| {
        if (1..=4).contains(&id) {
            10_000 + id
        } else {
            id
        }
    };
    let mut checked = 0;
    let mut wrong = Vec::new();
    for g in game {
        let id = g["id"].as_u64().unwrap() as u32;
        let name = g["name"].as_str().unwrap();
        let desc = g["desc"].as_str().unwrap();
        if format!("{name} {desc}")
            .to_lowercase()
            .contains("ngừng dùng")
            || [40, 41, 42, 44].contains(&id)
        {
            continue;
        }
        let Some(it) = cat.item(server_id(id)) else {
            wrong.push(format!("thiếu {id} {name}"));
            continue;
        };
        checked += 1;
        let ty = g["type"].as_u64().unwrap();
        let mut bad = |what: &str, ok: bool| {
            if !ok {
                wrong.push(format!("{id} {name}: {what}"));
            }
        };
        bad("tên", it.name == name);
        // Món xếp chồng của game gốc (99, 999, 9999) chồng tới 999 ở bản làm lại (docs/rules/items.md#gộp-chồng).
        let stack = match g["stack"].as_u64().unwrap() {
            1 => 1,
            _ => crate::items::STACK_MAX as u64,
        };
        bad("xếp chồng", it.stack as u64 == stack);
        let slot = match ty {
            0 => Some(EquipSlot::Hat),
            1 => Some(EquipSlot::Armor),
            2 => Some(EquipSlot::Weapon),
            3 => Some(EquipSlot::Ring),
            4 => Some(EquipSlot::Wing),
            6 => Some(EquipSlot::Costume),
            8 => Some(EquipSlot::Shoes),
            9 => Some(EquipSlot::Necklace),
            5 if (9300..=9399).contains(&g["graphic"].as_i64().unwrap()) => Some(EquipSlot::Pet),
            _ => None,
        };
        bad("ô mặc", it.equip.as_ref().map(|e| e.slot) == slot);
        if let Some(e) = &it.equip {
            bad(
                "mã hình thú cưng",
                slot != Some(EquipSlot::Pet) || e.pet as i64 == g["graphic"].as_i64().unwrap(),
            );
            let shown = matches!(
                slot,
                Some(
                    EquipSlot::Hat
                        | EquipSlot::Armor
                        | EquipSlot::Weapon
                        | EquipSlot::Wing
                        | EquipSlot::Costume
                )
            );
            bad(
                "mã tấm hình",
                e.graphic as i64
                    == if shown {
                        g["graphic"].as_i64().unwrap().max(0)
                    } else {
                        0
                    },
            );
            // Cánh: game gốc cấp 101, chủ game đặt 51 (07/12, docs/rules/items.md#cánh).
            let level = match slot {
                Some(EquipSlot::Wing) => 51,
                _ => g["level"].as_u64().unwrap(),
            };
            bad("cấp mặc", e.level as u64 == level);
            let gender = g["gender"].as_u64().unwrap();
            bad(
                "giới tính",
                e.gender.map(u64::from) == (gender < 2).then_some(gender),
            );
            bad(
                "độ bền",
                e.durability as u64 == g["durability"].as_u64().unwrap(),
            );
            bad(
                "số búa",
                e.durability == 0 || e.hammers as i64 == g["g"].as_i64().unwrap(),
            );
        }
    }
    let names: std::collections::HashMap<u32, &str> = game
        .iter()
        .map(|g| {
            (
                g["id"].as_u64().unwrap() as u32,
                g["name"].as_str().unwrap(),
            )
        })
        .collect();
    for it in &cat.items {
        let sample = it.id <= 4 && names.get(&it.id).is_none_or(|n| *n != it.name);
        let gid = if it.id > 10_000 {
            it.id - 10_000
        } else {
            it.id
        };
        if !sample && names.get(&gid) != Some(&it.name.as_str()) {
            wrong.push(format!(
                "{} {} không có trong bảng của game",
                it.id, it.name
            ));
        }
    }
    assert!(
        wrong.is_empty(),
        "{} lỗi:\n{}",
        wrong.len(),
        wrong.join("\n")
    );
    assert_eq!(checked, 413); // 919, 920 Bình Kinh Nghiệm Nhỏ, Lớn (docs/rules/items.md#bình-kinh-nghiệm), 915–918 Hộp Như Ý Thú Cưng, Thần Thú, Phi Vũ, Thiên Dực (docs/rules/open.md#hộp-chọn-món), 913, 914 cải trang Titan Lò Lửa, Thợ Săn Rồng (docs/rules/items.md#cải-trang), 900–912 bảo thạch, búa đục lỗ, Đá Tăng Sao (docs/rules/smith.md#bảo-thạch), 841, 842 Cánh Liên Hoa / Điệp Vương (docs/remake/wing-pet-art.md#6c), 837–840 Hộp Như Ý +14 … +20 (docs/rules/open.md#hộp-tự-chọn), 833–836 bốn thú cưng Thỏ Ngọc, Kỳ Lân, Mèo Mây, Gấu Trúc (docs/remake/pet-art.md#5d), 831, 832 phù tẩy cánh, cải trang (docs/rules/smith.md#tẩy-cánh-cải-trang), 830 Chuyển hoá trang bị siêu cấp (docs/rules/smith.md#vũ-khí-17-20), 825–828 Bảo rương đồ cấp 151 +17 … +20 (docs/rules/open.md#bảo-rương-151), 817–824 đồ Sự kiện Noel (docs/rules/snow.md), 816 Bùa bảo vệ thần cấp (docs/rules/smith.md#vũ-khí-17-20), bỏ 39 danh hiệu gốc, + 12 danh hiệu mới 804–815 (docs/remake/title-art.md), 802 Rương Cải Trang, 803 Rương Thiên Diện (docs/rules/open.md#rương-cải-trang), 799–801 cải trang (docs/rules/items.md#cải-trang), 798 Thú cưng Hồ Ly (design/pet-art, docs/remake/pet-art.md#5b), 750–797 đồ 6 bộ cấp 151 (design/gear-art, docs/remake/gear-151-art.md), 748/749 Nhẫn Luyện Ngục Tầng 5 / 6 (docs/rules/luyen-nguc.md), 746/747 Rương Phi Vũ / Rương Thiên Dực, 744/745 Rương Thú Cưng / Rương Thần Thú (docs/rules/open.md), 733 Thú cưng Kim Thiềm (design/pet-art), 734/735 Cánh Phượng Hoàng / Thanh Long, 736 Cánh Tinh Hà (design/wing-art), 737 Dũng Sĩ Lôi Đài 7 ngày (thẻ danh hiệu), 738–743 vũ khí cấp 151 (design/gear-art, docs/remake/gear-151-art.md)
}

#[test]
fn world_map_and_portal_kinds_are_checked() {
    let mut cat = Catalog::measured();
    // 34 dòng (M1–M25 của game gốc, M26–M29 và M32 Chiến Trường Tranh Bá đóng giữ chỗ, M30 Tuyết Lĩnh, M31 Hỏa Diệm Sơn có ô
    // từ 10/12, M33 Vạn Độc Trạch, M34 Bích Hải Đảo từ 30/12), 13 biển mở Bản đồ thế giới (+ biển của M16 Thiên Môn, M17 Mẫu
    // Sơn, M30, M31, M33, M34 vẽ mới); 2 cổng ra bị chặn của Luyện Ngục 5, 6 bản làm lại mở về M15 (docs/app/map-travel.md).
    assert_eq!(cat.world_map.rows(), 34);
    assert_eq!(
        [26, 27, 28, 29, 32].map(|m| cat.world_map.region(m).map(|r| r.closed)),
        [Some(true); 5]
    );
    assert_eq!(
        [30, 31, 33, 34].map(|m| cat.world_map.region(m).map(|r| (r.level, r.closed))),
        [
            Some((190, false)),
            Some((210, false)),
            Some((230, false)),
            Some((250, false))
        ]
    );
    let kinds = |k: PortalKind| cat.portals.iter().filter(|p| p.kind == k).count();
    assert_eq!(
        (kinds(PortalKind::WorldMap), kinds(PortalKind::Closed)),
        (19, 0)
    );
    assert_eq!(
        cat.world_map
            .regions
            .iter()
            .filter(|r| r.quest != 0)
            .map(|r| (r.map, r.quest))
            .collect::<Vec<_>>(),
        [
            (3, 60),
            (4, 14),
            (6, 51),
            (7, 46),
            (8, 26),
            (11, 33),
            (12, 38),
            (13, 29),
            (14, 42),
            (16, 67), // M16 Thiên Môn, M17 Mẫu Sơn: mốc của chuỗi 63–80 (project đặt)
            (17, 74),
            (30, 81),  // M30 Tuyết Lĩnh: mốc của chuỗi 81–88 (project đặt)
            (33, 97),  // M33 Vạn Độc Trạch: mốc của chuỗi 97–104 (project đặt)
            (34, 105)  // M34 Bích Hải Đảo: mốc của chuỗi 105–112 (project đặt)
        ]
    );

    cat.world_map.regions.retain(|r| r.map != 5);
    cat.world_map.regions[0].quest = 999;
    cat.world_map.arrive_x = 60_000;
    let portal = cat.portals.iter_mut().find(|p| p.id == 101001).unwrap();
    portal.min_level = 120; // cổng Cổ Phong của M1: Bản đồ thế giới ghi 130
    let wrong_kind = cat.portals.iter_mut().find(|p| p.id == 1).unwrap();
    wrong_kind.kind = PortalKind::Map; // biển "Bản đồ" thành cổng thường: không có chỗ đến
    let problems = cat.problems();
    for want in [
        "Bản đồ thế giới: thiếu dòng của bản đồ 5",
        "Bản đồ thế giới, bản đồ 1: nhiệm vụ 999 không có",
        "Bản đồ thế giới, bản đồ 1, chỗ đến: (60000, 64) nằm ngoài bản đồ 1 (4992 × 736)",
        "cổng 101001: min_level 120 khác cấp 130 của bản đồ 3 trên Bản đồ thế giới",
        "cổng 1, chỗ đến: bản đồ 0 không có",
    ] {
        assert!(
            problems.iter().any(|p| p == want),
            "thiếu {want:?} trong {problems:#?}"
        );
    }
}

/// `data/world.toml` mang số chủ game chỉnh trên production tới 23/12/2026 (docs/rules/world-data.md), không còn là số đo
/// game gốc (`Catalog::measured`). Xu khóa của bản cũ gộp vào Xu: quà phát cả hai thì cộng số, dòng bốc theo trọng số thì
/// cộng trọng số, giá đổi Kim giữ số Xu.
#[test]
fn the_world_carries_the_owners_production_numbers() {
    use crate::tuning::{self, Patch};
    let cat = Catalog::builtin();
    let json = |key: &str| Patch::current(key, &cat, &cat).unwrap().to_json();
    assert_eq!(json(tuning::BATTLE)["crit_multiplier"], 1.8);
    assert_eq!(json(tuning::CLAN_CORE)["create_fee"], 200);
    assert_eq!(
        json(tuning::KIM_EXCHANGE),
        serde_json::json!({"kim": 10, "npc": 102, "xu": 100_000})
    );
    // Nhiệm vụ ngày: 2.000 Xu khóa + 2.000 Xu của bản cũ.
    assert_eq!(json(tuning::DAILY)["rewards"][0]["xu"], 4000);
    // Boss thế giới, người hạ: 20.000 Xu khóa + 2.000 Xu.
    assert_eq!(json(tuning::WORLD_BOSSES)[0]["killer_reward"]["xu"], 22_000);
    // Rương tiền cấp 1: dòng Xu khóa (60) và dòng Xu (40) cùng 400–800 thành một dòng Xu trọng số 100.
    assert_eq!(
        json(tuning::DROP_BANDS)[0]["chests"][1]["groups"][0]["entries"],
        serde_json::json!([{"item": 40, "max": 800, "min": 400, "weight": 100.0}])
    );
    // Mốc hộp sự kiện tuyết: 10.000 Xu khóa + 10.000 Xu.
    assert_eq!(
        json(tuning::SNOW_EVENT)["box_milestones"][0]["items"][0],
        serde_json::json!({"item": 40, "locked": true, "qty": 20_000})
    );
    assert_eq!(cat.exp_to_next(1), 55);
    assert_ne!(json(tuning::SMITH), {
        let old = Catalog::measured();
        Patch::current(tuning::SMITH, &old, &old).unwrap().to_json()
    });
}
