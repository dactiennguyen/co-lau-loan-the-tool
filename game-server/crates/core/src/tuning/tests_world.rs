//! Các mục thêm 08/12: `battle`, `character`, `auto`, `activity`, `arena`, `clan_camp`, `clan_raid`, `ground`, và
//! `[gear.wing]` trong khoá `gear`.

use serde_json::json;

use super::*;

fn cat() -> Catalog {
    Catalog::builtin()
}

/// Luật trận: số sửa được; `rage_full` (client giữ 100) lấy theo world.toml, gửi lên thì `locked` báo.
#[test]
fn battle_numbers_edit_and_rage_full_stays() {
    let def = cat();
    let mut v = Patch::current(BATTLE, &def, &def).unwrap().to_json();
    v["turn_secs"] = json!(20);
    v["exp_per_star"] = json!(6);
    v["rage_full"] = json!(50);
    let p = Patch::from_json(BATTLE, &v).unwrap();
    let l = locked(&p, &def);
    assert_eq!(l.len(), 1, "{l:?}");
    assert!(
        l[0].starts_with("battle: rage_full chỉ sửa được trong world.toml"),
        "{l:?}"
    );
    let next = patched(&def, &def, &p).unwrap();
    assert_eq!((next.battle.turn_secs, next.battle.exp_per_star), (20, 6));
    assert_eq!(next.battle.rage_full, def.battle.rage_full);
    let mut bad = v.clone();
    bad["crit_multiplier"] = json!(0.5);
    let e = patched(&def, &def, &Patch::from_json(BATTLE, &bad).unwrap()).unwrap_err();
    assert!(
        e.iter().any(|x| x.contains("crit_multiplier phải ≥ 1")),
        "{e:?}"
    );
    let mut bad = v.clone();
    bad["mob_exp_pow"] = json!(5.0);
    let e = patched(&def, &def, &Patch::from_json(BATTLE, &bad).unwrap()).unwrap_err();
    assert!(e.iter().any(|x| x.contains("mob_exp_pow")), "{e:?}");
}

/// Chỉ số nhân vật: không ô nào khoá; điểm mỗi cấp và thanh nội lực nhỏ hơn kỹ năng có cảnh báo; 0 là lỗi.
#[test]
fn character_rules_edit_with_warnings() {
    let def = cat();
    let mut v = Patch::current(CHARACTER, &def, &def).unwrap().to_json();
    v["points_per_level"] = json!(5);
    v["mp_max"] = json!(10);
    let p = Patch::from_json(CHARACTER, &v).unwrap();
    assert!(locked(&p, &def).is_empty());
    let next = patched(&def, &def, &p).unwrap();
    assert_eq!(next.character.points_per_level, 5);
    let w = warnings(CHARACTER, &next, &def);
    assert!(w.iter().any(|x| x.contains("lần lên cấp sau")), "{w:?}");
    assert!(w.iter().any(|x| x.contains("thanh nội lực 10")), "{w:?}");
    v["mp_max"] = json!(0);
    let e = patched(&def, &def, &Patch::from_json(CHARACTER, &v).unwrap()).unwrap_err();
    assert!(
        e.iter().any(|x| x.contains("mp_max phải lớn hơn 0")),
        "{e:?}"
    );
}

/// Giờ tự động sửa hết; Điểm năng động giữ NPC, chữ dòng menu của world.toml.
#[test]
fn auto_and_activity_edit() {
    let def = cat();
    let mut v = Patch::current(AUTO, &def, &def).unwrap().to_json();
    v["free_minutes"] = json!(90);
    v["unlimited"] = json!(false);
    let next = patched(&def, &def, &Patch::from_json(AUTO, &v).unwrap()).unwrap();
    assert_eq!((next.auto.free_minutes, next.auto.unlimited), (90, false));

    let mut v = Patch::current(ACTIVITY, &def, &def).unwrap().to_json();
    v["need"] = json!(80);
    v["npc"] = json!(101);
    let p = Patch::from_json(ACTIVITY, &v).unwrap();
    assert!(locked(&p, &def)[0].starts_with("activity: npc"));
    let next = patched(&def, &def, &p).unwrap();
    assert_eq!(
        (next.activity.need, next.activity.npc),
        (80, def.activity.npc)
    );
    v["boss_level"] = json!(60_000);
    let e = patched(&def, &def, &Patch::from_json(ACTIVITY, &v).unwrap()).unwrap_err();
    assert!(e.iter().any(|x| x.contains("boss_level")), "{e:?}");
}

/// Bản sửa `activity` lưu trước khi có Đổi vật phẩm, không có `items` (Đổi vật phẩm): chạy dòng của world.toml, lưu lại không thêm khoá, không
/// báo khác world.toml; bản có `items` thì admin sửa được, `items: []` là bỏ hết dòng; dòng sai bị từ chối.
#[test]
fn an_old_activity_patch_without_items_takes_world_toml_and_items_are_editable() {
    let def = cat();
    assert_eq!(def.activity.items.len(), 1, "world.toml có dòng Đá cấp 5");
    let mut v = Patch::current(ACTIVITY, &def, &def).unwrap().to_json();
    assert!(v.get("items").is_some());
    v.as_object_mut().unwrap().remove("items");
    v["need"] = json!(90);
    let p = Patch::from_json(ACTIVITY, &v).unwrap();
    assert_eq!(p.to_json(), v, "lưu lại như bản gốc, không thêm khoá");
    assert!(locked(&p, &def).is_empty(), "{:?}", locked(&p, &def));
    let next = patched(&def, &def, &p).unwrap();
    assert_eq!(next.activity.need, 90);
    assert_eq!(next.activity.items, def.activity.items);
    assert!(!next.activity.missing_items);
    assert!(
        toml_of(ACTIVITY, &next, &def)
            .unwrap()
            .contains("[[activity.items]]"),
        "Xuất TOML có dòng đang chạy"
    );

    let mut v = Patch::current(ACTIVITY, &def, &def).unwrap().to_json();
    v["items"] = json!([
        { "item": 415, "qty": 3, "locked": false, "points": 40, "weekly": 2, "slots": 100 },
        { "item": 416, "qty": 1, "points": 90, "weekly": 1, "slots": 10 }
    ]);
    let p = Patch::from_json(ACTIVITY, &v).unwrap();
    assert!(locked(&p, &def).is_empty(), "{:?}", locked(&p, &def));
    let next = patched(&def, &def, &p).unwrap();
    let items = &next.activity.items;
    assert_eq!(items.len(), 2);
    assert_eq!(
        (
            items[0].qty,
            items[0].locked,
            items[0].points,
            items[0].weekly,
            items[0].slots
        ),
        (3, false, 40, 2, 100)
    );
    assert!(items[1].locked, "không ghi locked: khoá như quà cấu hình");

    v["items"] = json!([]);
    let next = patched(&def, &def, &Patch::from_json(ACTIVITY, &v).unwrap()).unwrap();
    assert!(
        next.activity.items.is_empty(),
        "admin bỏ hết dòng: giữ rỗng"
    );

    v["items"] = json!([{ "item": 415, "qty": 5, "points": 101, "weekly": 1, "slots": 500 }]);
    let e = patched(&def, &def, &Patch::from_json(ACTIVITY, &v).unwrap()).unwrap_err();
    assert!(e.iter().any(|x| x.contains("points cần 1–100")), "{e:?}");
    v["items"] =
        json!([{ "item": 415, "qty": 5, "points": 10, "weekly": 1, "slots": 500, "foo": 1 }]);
    assert!(Patch::from_json(ACTIVITY, &v).is_err(), "trường lạ");
}

/// Đấu Trường: thưởng tuần, số trận sửa được; cấp khiêu chiến (client giữ 10), chữ dòng menu theo world.toml; lời
/// Luật/Thưởng chưa sửa và quá 5 trận một phiên có cảnh báo; mốc thưởng không tăng dần là lỗi.
#[test]
fn arena_rewards_edit_and_menu_rows_stay() {
    let def = cat();
    let mut v = Patch::current(ARENA, &def, &def).unwrap().to_json();
    v["ranked"]["weekly_rewards"][0]["xu"][0] = json!(31_000);
    v["ranked"]["daily_matches"] = json!(6);
    v["duel_level"] = json!(5);
    v["ranked"]["board_label"] = json!("BXH");
    let p = Patch::from_json(ARENA, &v).unwrap();
    let l = locked(&p, &def);
    assert_eq!(l.len(), 2, "{l:?}");
    let next = patched(&def, &def, &p).unwrap();
    assert_eq!(next.arena.ranked.weekly_rewards[0].xu[0], 31_000);
    assert_eq!(next.arena.duel_level, def.arena.duel_level);
    assert_eq!(next.arena.ranked.board_label, def.arena.ranked.board_label);
    let w = warnings(ARENA, &next, &def);
    assert!(w.iter().any(|x| x.contains("lời Luật, Thưởng")), "{w:?}");
    assert!(w.iter().any(|x| x.contains("5 chấm")), "{w:?}");
    v["ranked"]["weekly_rewards"][1]["to"] = json!(1);
    let e = patched(&def, &def, &Patch::from_json(ARENA, &v).unwrap()).unwrap_err();
    assert!(e.iter().any(|x| x.contains("tăng dần")), "{e:?}");
}

/// Bản sửa `arena` lưu trước khi có danh hiệu, danh vọng (không có `titles`, `fame` của mốc tuần, thẻ trong món): chạy với
/// thẻ, danh vọng và thẻ thưởng tuần của world.toml; lưu lại vẫn không có các khoá đó; không bị báo khác world.toml.
#[test]
fn an_old_arena_patch_without_titles_or_fame_takes_world_toml() {
    let def = cat();
    assert!(!def.arena.titles.is_empty());
    let mut v = Patch::current(ARENA, &def, &def).unwrap().to_json();
    v.as_object_mut().unwrap().remove("titles");
    let cards: Vec<u32> = def.arena.titles.iter().map(|c| c.item).collect();
    for t in v["ranked"]["weekly_rewards"].as_array_mut().unwrap() {
        t.as_object_mut().unwrap().remove("fame");
        for items in t["items"].as_array_mut().unwrap() {
            items
                .as_array_mut()
                .unwrap()
                .retain(|x| !cards.contains(&(x[0].as_u64().unwrap() as u32)));
        }
    }
    v["ranked"]["weekly_rewards"][0]["xu"][0] = json!(31_000);
    let p = Patch::from_json(ARENA, &v).unwrap();
    assert_eq!(p.to_json(), v, "lưu lại như bản gốc, không thêm khoá");
    assert!(locked(&p, &def).is_empty(), "{:?}", locked(&p, &def));
    let next = patched(&def, &def, &p).unwrap();
    assert_eq!(next.arena.titles, def.arena.titles);
    // Thẻ lấy lại được thêm vào cuối món từng bậc; world.toml (chủ game chọn, admin production 12/12) để thẻ giữa danh sách
    // nên so không theo thứ tự món.
    let sorted = |mut w: Vec<crate::arena::ranked::WeeklyTier>| {
        for t in &mut w {
            for items in &mut t.items {
                items.sort_by_key(|r| r.item);
            }
        }
        w
    };
    assert_eq!(sorted(next.arena.ranked.weekly_rewards.clone()), {
        let mut w = def.arena.ranked.weekly_rewards.clone();
        w[0].xu[0] = 31_000;
        sorted(w)
    });
    assert!(!next.arena.missing.any());
}

/// Bản sửa `arena` lưu trước 19/12 không có `prize` (phần thưởng khiêu chiến): lấy theo world.toml, lưu lại không thêm khoá;
/// có thì admin bật, sửa được.
#[test]
fn an_old_arena_patch_without_prize_takes_world_toml_and_prize_is_editable() {
    let mut def = cat();
    assert!(
        !def.arena.prize.enabled,
        "world.toml: ẩn tới khi chủ game bật"
    );
    def.arena.prize.fee_percent = 7;
    let mut v = Patch::current(ARENA, &def, &def).unwrap().to_json();
    v.as_object_mut().unwrap().remove("prize");
    let p = Patch::from_json(ARENA, &v).unwrap();
    assert_eq!(p.to_json(), v, "lưu lại như bản gốc, không thêm khoá");
    assert!(locked(&p, &def).is_empty(), "{:?}", locked(&p, &def));
    let next = patched(&def, &def, &p).unwrap();
    assert_eq!(next.arena.prize, def.arena.prize);

    v["prize"] = json!({ "enabled": true, "xu": true, "ken": false, "fee_percent": 12 });
    let p = Patch::from_json(ARENA, &v).unwrap();
    assert!(locked(&p, &def).is_empty(), "{:?}", locked(&p, &def));
    let next = patched(&def, &def, &p).unwrap().arena.prize;
    assert_eq!(
        (next.enabled, next.ken, next.fee_percent),
        (true, false, 12)
    );
    v["prize"]["fee_percent"] = json!(60);
    let p = Patch::from_json(ARENA, &v).unwrap();
    assert!(patched(&def, &def, &p).is_err(), "phí trên 50% bị từ chối");
}

/// Bản sửa `arena` lưu trước 12/12 không có `first` (ai đi trước): lấy theo world.toml, lưu lại không thêm khoá; bản có
/// `first` thì admin sửa được.
#[test]
fn an_old_arena_patch_without_first_takes_world_toml_and_first_is_editable() {
    use crate::arena::FirstBy;
    let mut def = cat();
    def.arena.first.duel = FirstBy::Level;
    def.arena.first.cap = 65;
    let mut v = Patch::current(ARENA, &def, &def).unwrap().to_json();
    v.as_object_mut().unwrap().remove("first");
    let p = Patch::from_json(ARENA, &v).unwrap();
    assert_eq!(p.to_json(), v, "lưu lại như bản gốc, không thêm khoá");
    assert!(locked(&p, &def).is_empty(), "{:?}", locked(&p, &def));
    let next = patched(&def, &def, &p).unwrap();
    assert_eq!(next.arena.first, def.arena.first);
    assert!(!next.arena.missing.any());

    let mut v = Patch::current(ARENA, &def, &def).unwrap().to_json();
    v["first"] = json!({ "duel": "coin", "ranked": "level", "cap": 90 });
    let p = Patch::from_json(ARENA, &v).unwrap();
    assert!(locked(&p, &def).is_empty(), "{:?}", locked(&p, &def));
    let next = patched(&def, &def, &p).unwrap();
    assert_eq!(next.arena.first.duel, FirstBy::Coin);
    assert_eq!(next.arena.first.ranked, FirstBy::Level);
    assert_eq!(next.arena.first.cap, 90);

    v["first"]["cap"] = json!(40);
    let p = Patch::from_json(ARENA, &v).unwrap();
    assert!(
        patched(&def, &def, &p).is_err(),
        "cap ngoài 50–100 bị từ chối"
    );
}

/// Bản sửa mới có `titles: []`, `fame: 0`: admin chọn như vậy, giữ nguyên.
#[test]
fn a_new_arena_patch_with_empty_titles_and_zero_fame_is_kept() {
    let def = cat();
    let mut v = Patch::current(ARENA, &def, &def).unwrap().to_json();
    v["titles"] = json!([]);
    for t in v["ranked"]["weekly_rewards"].as_array_mut().unwrap() {
        t["fame"] = json!(0);
    }
    let p = Patch::from_json(ARENA, &v).unwrap();
    assert_eq!(p.to_json(), v);
    let next = patched(&def, &def, &p).unwrap();
    assert!(next.arena.titles.is_empty());
    assert!(next.arena.ranked.weekly_rewards.iter().all(|t| t.fame == 0));
    assert_eq!(
        next.arena.ranked.weekly_rewards[0].items, def.arena.ranked.weekly_rewards[0].items,
        "món (cả thẻ) giữ như bản sửa"
    );
}

/// Doanh Trại: giá, % từng cấp, Quân nhu sửa được; mã, số cấp, món theo world.toml; số ngày gửi bằng một byte.
#[test]
fn clan_camp_numbers_edit_and_rows_stay() {
    let def = cat();
    let mut v = Patch::current(CLAN_CAMP, &def, &def).unwrap().to_json();
    v["tactic"][0]["costs"][0] = json!(1234);
    v["tactic"][0]["bonus"][0] = json!(3);
    v["supply"][0]["price"] = json!(9);
    v["supply"][0]["item"] = json!(21);
    v["stay_days"] = json!(5);
    let p = Patch::from_json(CLAN_CAMP, &v).unwrap();
    let l = locked(&p, &def);
    assert_eq!(l.len(), 1, "{l:?}");
    let next = patched(&def, &def, &p).unwrap();
    let c = &next.clan_camp;
    assert_eq!((c.tactics[0].costs[0], c.tactics[0].bonus[0]), (1234, 3));
    assert_eq!(
        (c.supplies[0].price, c.supplies[0].item),
        (9, def.clan_camp.supplies[0].item)
    );
    assert_eq!(c.stay_days, 5);
    v["stay_days"] = json!(300);
    let e = patched(&def, &def, &Patch::from_json(CLAN_CAMP, &v).unwrap()).unwrap_err();
    assert!(
        e.iter().any(|x| x.contains("stay_days tối đa 255")),
        "{e:?}"
    );
}

/// Tiễu phỉ: số quái mỗi ải, thưởng, giây kiểm sửa được; thêm ải thì giữ số ải của world.toml. Về mặc định mọi mục mới.
#[test]
fn clan_raid_edits_and_every_new_key_resets() {
    let def = cat();
    let mut v = Patch::current(CLAN_RAID, &def, &def).unwrap().to_json();
    v["stages"] = json!([10, 20, 30, 40]);
    v["end_merit"] = json!(8);
    v["check_secs"] = json!(3);
    let p = Patch::from_json(CLAN_RAID, &v).unwrap();
    assert!(locked(&p, &def)[0].starts_with("clan_raid: stages"));
    let next = patched(&def, &def, &p).unwrap();
    let r = &next.clan_raid;
    assert_eq!(
        (r.stages.clone(), r.end_merit, r.check_secs),
        (def.clan_raid.stages.clone(), 8, 3)
    );
    v["stages"] = json!([10, 20, 30]);
    let next = patched(&def, &def, &Patch::from_json(CLAN_RAID, &v).unwrap()).unwrap();
    assert_eq!(next.clan_raid.stages, vec![10, 20, 30]);
    for key in [
        BATTLE, CHARACTER, AUTO, ACTIVITY, ARENA, CLAN_CAMP, CLAN_RAID,
    ] {
        assert_eq!(
            Patch::current(key, &reset(&next, &def, key).unwrap(), &def),
            Patch::current(key, &def, &def),
            "{key}"
        );
    }
}

/// 12 châu: lịch, điểm, thuế, số của từng châu sửa được; mã, tên, bản đồ, NPC của châu và quái thủ thành theo world.toml.
#[test]
fn clan_siege_edits_numbers_and_pins_the_world() {
    let def = cat();
    assert_eq!(def.clan_siege.chaus.len(), 12);
    let mut v = Patch::current(CLAN_SIEGE, &def, &def).unwrap().to_json();
    v["start_minute"] = json!(1080);
    v["general_points"] = json!(5);
    v["chau"][3]["stone_percent"] = json!(40);
    v["chau"][3]["name"] = json!("Đổi tên");
    v["soldier"] = json!(def.clan_siege.general);
    let p = Patch::from_json(CLAN_SIEGE, &v).unwrap();
    let errs = locked(&p, &def);
    assert!(
        errs.iter().any(|e| e.starts_with("clan_siege: soldier")),
        "{errs:?}"
    );
    assert!(errs.iter().any(|e| e.contains("name")), "{errs:?}");
    let next = patched(&def, &def, &p).unwrap();
    let r = &next.clan_siege;
    assert_eq!((r.start_minute, r.general_points), (1080, 5));
    assert_eq!(r.chaus[3].stone_percent, 40);
    assert_eq!(r.chaus[3].name, def.clan_siege.chaus[3].name);
    assert_eq!(r.soldier, def.clan_siege.soldier);
    assert_eq!(
        Patch::current(CLAN_SIEGE, &reset(&next, &def, CLAN_SIEGE).unwrap(), &def),
        Patch::current(CLAN_SIEGE, &def, &def)
    );
}

/// `[gear.wing]` trong khoá `gear`: bản sửa cũ không có `wing` giữ cánh của world.toml; có thì thay, kiểm, cảnh báo.
#[test]
fn gear_patch_carries_the_wing_rules() {
    let def = cat();
    assert!(def.gear.wing.lines > 0);
    let v = Patch::current(GEAR, &def, &def).unwrap().to_json();
    let mut old = v.clone();
    old.as_object_mut().unwrap().remove("wing");
    let mut c = def.clone();
    c.gear.wing.lines = 1;
    let next = patched(&c, &def, &Patch::from_json(GEAR, &old).unwrap()).unwrap();
    assert_eq!(next.gear.wing, def.gear.wing);

    let mut w = v.clone();
    w["wing"]["step"] = json!([2, 5]);
    w["wing"]["pool"][0]["max"] = json!(12);
    let next = patched(&def, &def, &Patch::from_json(GEAR, &w).unwrap()).unwrap();
    assert_eq!(next.gear.wing.step, (2, 5));
    assert_eq!(next.gear.wing.pool[0].max, 12);
    assert!(warnings(GEAR, &next, &def)
        .iter()
        .any(|x| x.starts_with("gear.wing khác mặc định")));
    // Bảng riêng của một cánh: lưu, đọc lại, cảnh báo đúng cánh; sai thì báo.
    assert!(v["wing"].get("items").is_none(), "chưa đặt thì không in");
    let mut own = v.clone();
    own["wing"]["items"] = json!([{ "item": 736, "lines": 4, "pool": v["wing"]["pool"] }]);
    let next = patched(&def, &def, &Patch::from_json(GEAR, &own).unwrap()).unwrap();
    assert_eq!(next.gear.wing.lines_of(736).0, 4);
    assert_eq!(next.gear.wing.lines_of(393).0, def.gear.wing.lines);
    assert_eq!(
        Patch::current(GEAR, &next, &def).unwrap().to_json()["wing"],
        own["wing"]
    );
    let warn = warnings(GEAR, &next, &def);
    assert!(
        warn.iter()
            .any(|x| x.starts_with("gear.wing.items") && x.contains("cánh 736 ")),
        "{warn:?}"
    );
    assert!(
        !warn.iter().any(|x| x.starts_with("gear.wing khác")),
        "{warn:?}"
    );
    own["wing"]["items"] = json!([
        { "item": 736, "lines": 1, "pool": [{ "stat": "hp", "min": 1, "max": 2, "cap": 3, "weight": 1 }] },
        { "item": 736, "lines": 0, "pool": [] },
        { "item": 423, "lines": 2, "pool": [{ "stat": "crit", "min": 1, "max": 2, "cap": 3, "weight": 1 }] },
    ]);
    let e = patched(&def, &def, &Patch::from_json(GEAR, &own).unwrap()).unwrap_err();
    for want in [
        "chỉ nhận chỉ số %",
        "cánh 736: khai hai lần",
        "ít nhất một dòng",
        "cánh 423: món này không phải cánh",
        "nhiều hơn pool",
    ] {
        assert!(e.iter().any(|x| x.contains(want)), "{want}: {e:?}");
    }
    w["wing"]["lines"] = json!(9);
    let e = patched(&def, &def, &Patch::from_json(GEAR, &w).unwrap()).unwrap_err();
    assert!(e.iter().any(|x| x.contains("nhiều hơn pool")), "{e:?}");
}

/// `[gear.costume]` trong khoá `gear`: `plus_percent` lưu và đọc lại được; bản sửa kiểu cũ (dòng %, `step`, `cap`, không có
/// `plus_percent`) vẫn áp dụng và chạy đúng kiểu cũ; không có `costume` thì lấy của world.toml.
#[test]
fn gear_patch_carries_both_kinds_of_costume_tables() {
    let def = cat();
    let v = Patch::current(GEAR, &def, &def).unwrap().to_json();
    assert_eq!(v["costume"]["plus_percent"], json!(10));
    assert!(v["wing"].get("plus_percent").is_none(), "cánh không in");

    let mut new = v.clone();
    new["costume"]["plus_percent"] = json!(20);
    new["costume"]["pool"][6]["max"] = json!(5_000);
    let next = patched(&def, &def, &Patch::from_json(GEAR, &new).unwrap()).unwrap();
    assert_eq!(next.gear.costume.plus_percent, Some(20));
    assert_eq!(
        Patch::current(GEAR, &next, &def).unwrap().to_json()["costume"],
        new["costume"]
    );

    let mut old = v.clone();
    old["costume"] = json!({
        "lines": 1, "step": [1, 2], "plus_cap": [{ "max_level": 1000, "plus": 8 }],
        "pool": [{ "stat": "hp_pct", "min": 2, "max": 5, "cap": 13, "weight": 1 }],
    });
    let next = patched(&def, &def, &Patch::from_json(GEAR, &old).unwrap()).unwrap();
    assert_eq!(next.gear.costume.plus_percent, None);
    let line = |plus| crate::gear::lines(&next, 799, 7, 0, plus)[0];
    assert_eq!(line(0).stat, crate::gear::Stat::HpPct);
    for plus in 1..=8 {
        let (a, b) = (line(plus - 1).total(), line(plus).total());
        assert!(b <= 13 && ((1..=2).contains(&(b - a)) || b == 13));
    }
    // Trộn dòng thẳng vào bảng kiểu cũ thì báo, không lưu được.
    old["costume"]["pool"][0]["stat"] = json!("hp");
    let e = patched(&def, &def, &Patch::from_json(GEAR, &old).unwrap()).unwrap_err();
    assert!(
        e.iter().any(|x| x.contains("cải trang chỉ nhận chỉ số %")),
        "{e:?}"
    );

    old.as_object_mut().unwrap().remove("costume");
    let next = patched(&next, &def, &Patch::from_json(GEAR, &old).unwrap()).unwrap();
    assert_eq!(next.gear.costume, def.gear.costume);
}

/// Đồ rơi trên đất: bốn số sửa được, kiểm bằng `ground::problems`; `xu_khoa_percent` (mức gốc của trang Sự kiện) theo
/// world.toml, gửi khác thì `locked` báo; bản đã lưu có số khác vẫn áp dụng (lấy số world.toml).
#[test]
fn ground_numbers_edit_and_xu_khoa_stays() {
    let def = cat();
    let mut v = Patch::current(GROUND, &def, &def).unwrap().to_json();
    // Chủ game chọn (admin production 12/12); game gốc protect_secs 16, expire_secs 600.
    assert_eq!(
        v,
        json!({"protect_secs": 15, "expire_secs": 20, "max_per_map": 200, "spacing": 32, "xu_khoa_percent": 100})
    );
    v["protect_secs"] = json!(10);
    v["expire_secs"] = json!(12);
    v["max_per_map"] = json!(150);
    v["spacing"] = json!(40);
    let p = Patch::from_json(GROUND, &v).unwrap();
    assert!(locked(&p, &def).is_empty());
    let next = patched(&def, &def, &p).unwrap();
    assert_eq!(
        (
            next.ground.protect_secs,
            next.ground.expire_secs,
            next.ground.max_per_map,
            next.ground.spacing
        ),
        (10, 12, 150, 40)
    );
    let w = warnings(GROUND, &next, &def);
    assert_eq!(w.len(), 3, "{w:?}");
    assert!(
        w[0].contains("expire_secs 12 nhỏ hơn world.toml (20)"),
        "{w:?}"
    );

    v["xu_khoa_percent"] = json!(200);
    let p = Patch::from_json(GROUND, &v).unwrap();
    let l = locked(&p, &def);
    assert_eq!(l.len(), 1, "{l:?}");
    assert!(
        l[0].starts_with("ground: xu_khoa_percent chỉ sửa được trong world.toml"),
        "{l:?}"
    );
    assert_eq!(patched(&def, &def, &p).unwrap().ground.xu_khoa_percent, 100);

    for (field, bad, want) in [
        ("expire_secs", 0, "expire_secs phải từ 1 tới 86400"),
        ("protect_secs", 601, "protect_secs không quá expire_secs"),
        ("max_per_map", 0, "max_per_map phải từ 1 tới 1000"),
        ("spacing", 1001, "spacing tối đa 1000"),
    ] {
        let mut b = Patch::current(GROUND, &def, &def).unwrap().to_json();
        b[field] = json!(bad);
        let e = patched(&def, &def, &Patch::from_json(GROUND, &b).unwrap()).unwrap_err();
        assert!(e.iter().any(|x| x.contains(want)), "{field}: {e:?}");
    }
    let mut odd = Patch::current(GROUND, &def, &def).unwrap().to_json();
    odd["la"] = json!(1);
    assert!(
        Patch::from_json(GROUND, &odd).is_err(),
        "deny_unknown_fields"
    );
    assert!(reset(&next, &def, GROUND).unwrap().ground == def.ground);
}

/// Bản `gear` đổi loại, bậc thì dòng `gear_level` tính lại món theo bản mới (`Patch::apply` gọi `refresh_gear_pools`); bản
/// làm cấp đó hết trang bị thường bị từ chối.
#[test]
fn a_gear_patch_refreshes_gear_level_rows() {
    let def = cat();
    let mut c = def.clone();
    // Nhóm trang bị cấp 1 của Rương đồ; world.toml (chủ game chọn, admin production 12/12) liệt kê từng món ở `entries`.
    let g = &mut c.drop_bands[0].chests[0].groups[1];
    g.items.clear();
    g.entries.clear();
    g.gear_level = Some(1);
    c.refresh_gear_pools();
    assert!(c.problems().is_empty(), "{:?}", c.problems());
    let level1 = crate::ground::gear_of_level(&c, 1);
    assert!(!level1.is_empty());
    let mut g = Patch::current(GEAR, &c, &def).unwrap().to_json();
    // Bỏ mọi loại bậc 1: trang bị cấp 1 không còn bốc được chỉ số, nên không còn là trang bị thường.
    let kinds = g["kinds"].as_array().unwrap().clone();
    g["kinds"] = json!(kinds
        .into_iter()
        .filter(|k| k["tier"] != json!(1))
        .collect::<Vec<_>>());
    let p = Patch::from_json(GEAR, &g).unwrap();
    let e = patched(&c, &def, &p).unwrap_err();
    assert!(
        e.iter()
            .any(|x| x.contains("gear_level 1: không có trang bị thường nào cấp 1")),
        "{e:?}"
    );
    let mut next = c.clone();
    p.apply(&mut next, &def).unwrap();
    assert!(
        !next.gear_pools.contains_key(&1),
        "bảng tính lại sau bản sửa"
    );
}

/// Luyện Ngục: % EXP, % Xu, % bảng rơi theo cấp sửa được (docs/rules/luyen-nguc.md#cấu-hình); tầng theo world.toml,
/// gửi khác thì `locked` báo và bản đã lưu vẫn chạy tầng của world.toml.
#[test]
fn luyen_nguc_percents_edit_and_floors_stay() {
    let def = cat();
    let mut v = Patch::current(LUYEN_NGUC, &def, &def).unwrap().to_json();
    assert_eq!(
        (&v["exp_percent"], &v["xu_percent"], &v["band_drop_percent"]),
        (&json!(200), &json!(100), &json!(100))
    );
    v["exp_percent"] = json!(300);
    v["xu_percent"] = json!(150);
    v["band_drop_percent"] = json!(0);
    let p = Patch::from_json(LUYEN_NGUC, &v).unwrap();
    assert!(locked(&p, &def).is_empty());
    let next = patched(&def, &def, &p).unwrap();
    let r = &next.luyen_nguc;
    assert_eq!(
        (r.exp_percent, r.xu_percent, r.band_drop_percent),
        (300, 150, 0)
    );
    assert_eq!(r.floors, def.luyen_nguc.floors);

    v["floors"] = json!([[18, 1]]);
    let p = Patch::from_json(LUYEN_NGUC, &v).unwrap();
    let l = locked(&p, &def);
    assert!(
        l.iter().all(|x| x.starts_with("luyen_nguc: floors")) && !l.is_empty(),
        "{l:?}"
    );
    assert_eq!(
        patched(&def, &def, &p).unwrap().luyen_nguc.floors,
        def.luyen_nguc.floors
    );

    for (field, bad, want) in [
        ("exp_percent", 0, "exp_percent cần 1–10000"),
        ("xu_percent", 10_001, "xu_percent cần 0–10000"),
        ("band_drop_percent", 10_001, "band_drop_percent cần 0–10000"),
    ] {
        let mut b = Patch::current(LUYEN_NGUC, &def, &def).unwrap().to_json();
        b[field] = json!(bad);
        let e = patched(&def, &def, &Patch::from_json(LUYEN_NGUC, &b).unwrap()).unwrap_err();
        assert!(e.iter().any(|x| x.contains(want)), "{field}: {e:?}");
    }
    // Bảng rơi riêng: world.toml có sẵn; bản sửa không có bảng (bản lưu cũ, hay xoá hết nhóm) chạy bảng của world.toml,
    // không báo `locked`; gửi lên thì lưu, sai thì từ chối như `drop_bands`.
    let mut b = Patch::current(LUYEN_NGUC, &def, &def).unwrap().to_json();
    assert!(!def.luyen_nguc.drop_bands.is_empty());
    assert_eq!(
        b["drop_bands"].as_array().map(Vec::len),
        Some(def.luyen_nguc.drop_bands.len())
    );
    let mut old = b.clone();
    old.as_object_mut().unwrap().remove("drop_bands");
    let p = Patch::from_json(LUYEN_NGUC, &old).unwrap();
    assert!(locked(&p, &def).is_empty());
    assert_eq!(
        patched(&def, &def, &p).unwrap().luyen_nguc.drop_bands,
        def.luyen_nguc.drop_bands
    );
    b["drop_bands"] = json!([{ "min_level": 100, "max_level": 110,
        "rolls": [{ "chance": 0.2, "items": [41], "min": 10, "max": 20, "quality": 0 }] }]);
    let own = patched(&def, &def, &Patch::from_json(LUYEN_NGUC, &b).unwrap()).unwrap();
    assert_eq!(own.luyen_nguc.drop_bands.len(), 1);
    assert_eq!(
        Patch::current(LUYEN_NGUC, &own, &def).unwrap().to_json()["drop_bands"],
        b["drop_bands"]
    );
    b["drop_bands"][0]["rolls"][0]["unlocked"] = json!(0.5);
    let e = patched(&def, &def, &Patch::from_json(LUYEN_NGUC, &b).unwrap()).unwrap_err();
    assert!(
        e.iter()
            .any(|x| x.starts_with("luyen_nguc.drop_bands 100–110")
                && x.contains("unlocked phải là 0")),
        "{e:?}"
    );
    assert!(reset(&next, &def, LUYEN_NGUC).unwrap().luyen_nguc == def.luyen_nguc);
}

/// Chí mạng kỹ năng (project đặt 11/12): bốn ô mới sửa được ở khoá `battle`, có kiểm biên.
#[test]
fn battle_skill_crit_edits_and_checks() {
    let def = cat();
    assert_eq!(
        (
            def.battle.skill_crit_rate,
            def.battle.crit_cap,
            def.battle.skill_crit_multiplier,
            def.battle.skill_crit_on_k
        ),
        // Chủ game chọn (admin production 12/12); game gốc (0, 100, 1.5, true).
        (100, 100, 1.2, true),
        "world.toml mang số chủ game chọn"
    );
    let mut v = Patch::current(BATTLE, &def, &def).unwrap().to_json();
    for k in [
        "skill_crit_rate",
        "crit_cap",
        "skill_crit_multiplier",
        "skill_crit_on_k",
    ] {
        assert!(v.get(k).is_some(), "trang quản trị thấy {k}");
    }
    v["skill_crit_rate"] = json!(150);
    v["crit_cap"] = json!(60);
    v["skill_crit_multiplier"] = json!(2.25);
    v["skill_crit_on_k"] = json!(false);
    v["crit_multiplier"] = json!(1.8);
    let p = Patch::from_json(BATTLE, &v).unwrap();
    assert!(locked(&p, &def).is_empty());
    let next = patched(&def, &def, &p).unwrap();
    let b = &next.battle;
    assert_eq!(
        (
            b.skill_crit_rate,
            b.crit_cap,
            b.skill_crit_multiplier,
            b.skill_crit_on_k,
            b.crit_multiplier
        ),
        (150, 60, 2.25, false, 1.8)
    );
    for (k, val, msg) in [
        (
            "skill_crit_multiplier",
            json!(0.9),
            "skill_crit_multiplier phải ≥ 1",
        ),
        (
            "skill_crit_multiplier",
            json!(101.0),
            "skill_crit_multiplier cần 1–100",
        ),
        (
            "crit_multiplier",
            json!(150.0),
            "crit_multiplier, skill_crit_multiplier cần 1–100",
        ),
        ("crit_cap", json!(101), "crit_cap cần 0–100"),
        ("skill_crit_rate", json!(501), "skill_crit_rate cần 0–500"),
    ] {
        let mut bad = v.clone();
        bad[k] = val;
        let e = patched(&def, &def, &Patch::from_json(BATTLE, &bad).unwrap()).unwrap_err();
        assert!(e.iter().any(|x| x.contains(msg)), "{k}: {e:?}");
    }
    // Bản sửa `battle` lưu trước khi có bốn ô vẫn đọc được: ô thiếu lấy mặc định (như game gốc).
    let mut old = Patch::current(BATTLE, &def, &def).unwrap().to_json();
    for k in [
        "skill_crit_rate",
        "crit_cap",
        "skill_crit_multiplier",
        "skill_crit_on_k",
    ] {
        old.as_object_mut().unwrap().remove(k);
    }
    let next = patched(&def, &def, &Patch::from_json(BATTLE, &old).unwrap()).unwrap();
    assert_eq!(
        (next.battle.skill_crit_rate, next.battle.crit_cap),
        (0, 100)
    );
}

/// `skill_miss_rate` (né kỹ năng, project đặt 11/12) sửa được ở khoá `battle`, kiểm 0–100, bản sửa cũ thiếu ô thì 0.
#[test]
fn battle_skill_miss_edits_and_checks() {
    let def = cat();
    // Chủ game chọn (admin production 12/12); game gốc 0.
    assert_eq!(
        def.battle.skill_miss_rate, 100,
        "world.toml mang số chủ game chọn"
    );
    let mut v = Patch::current(BATTLE, &def, &def).unwrap().to_json();
    assert!(v.get("skill_miss_rate").is_some(), "trang quản trị thấy ô");
    v["skill_miss_rate"] = json!(60);
    let next = patched(&def, &def, &Patch::from_json(BATTLE, &v).unwrap()).unwrap();
    assert_eq!(next.battle.skill_miss_rate, 60);
    let mut bad = v.clone();
    bad["skill_miss_rate"] = json!(101);
    let e = patched(&def, &def, &Patch::from_json(BATTLE, &bad).unwrap()).unwrap_err();
    assert!(
        e.iter().any(|x| x.contains("skill_miss_rate cần 0–100")),
        "{e:?}"
    );
    let mut old = v;
    old.as_object_mut().unwrap().remove("skill_miss_rate");
    let next = patched(&def, &def, &Patch::from_json(BATTLE, &old).unwrap()).unwrap();
    assert_eq!(next.battle.skill_miss_rate, 0);
}

/// Công thức hụt (`miss_mode`, `miss_k`, `miss_min`, `miss_max`; project đặt 11/12) sửa được ở khoá `battle`; bản sửa cũ
/// thiếu ô thì như game gốc.
#[test]
fn battle_miss_formula_edits_and_checks() {
    let def = cat();
    assert_eq!(
        (
            def.battle.miss_mode,
            def.battle.miss_min,
            def.battle.miss_max
        ),
        // Chủ game chọn (admin production 12/12); game gốc (Logistic, 0, 100).
        (crate::data::MissMode::Ratio, 5, 50),
        "world.toml mang số chủ game chọn"
    );
    let mut v = Patch::current(BATTLE, &def, &def).unwrap().to_json();
    assert_eq!(v["miss_mode"], json!("ratio"), "trang quản trị thấy ô");
    let mut logistic = v.clone();
    logistic["miss_mode"] = json!("logistic");
    let next = patched(&def, &def, &Patch::from_json(BATTLE, &logistic).unwrap()).unwrap();
    assert_eq!(next.battle.miss_mode, crate::data::MissMode::Logistic);
    v["miss_mode"] = json!("ratio");
    v["miss_k"] = json!(2.5);
    v["miss_min"] = json!(2);
    v["miss_max"] = json!(40);
    let next = patched(&def, &def, &Patch::from_json(BATTLE, &v).unwrap()).unwrap();
    assert_eq!(next.battle.miss_mode, crate::data::MissMode::Ratio);
    assert_eq!(
        (
            next.battle.miss_k,
            next.battle.miss_min,
            next.battle.miss_max
        ),
        (2.5, 2, 40)
    );
    for (k, val, why) in [
        ("miss_min", json!(50), "miss_min, miss_max cần"),
        ("miss_max", json!(101), "miss_min, miss_max cần"),
        ("miss_k", json!(0), "miss_k và crit_k phải lớn hơn 0"),
    ] {
        let mut bad = v.clone();
        bad[k] = val;
        let e = patched(&def, &def, &Patch::from_json(BATTLE, &bad).unwrap()).unwrap_err();
        assert!(e.iter().any(|x| x.contains(why)), "{k}: {e:?}");
    }
    let mut wrong = v.clone();
    wrong["miss_mode"] = json!("linear");
    assert!(Patch::from_json(BATTLE, &wrong).is_err());
    let mut old = v;
    for k in ["miss_mode", "miss_k", "miss_min", "miss_max"] {
        old.as_object_mut().unwrap().remove(k);
    }
    let next = patched(&def, &def, &Patch::from_json(BATTLE, &old).unwrap()).unwrap();
    assert_eq!(
        (
            next.battle.miss_mode,
            next.battle.miss_k,
            next.battle.miss_min,
            next.battle.miss_max
        ),
        (crate::data::MissMode::Logistic, 3.0, 0, 100)
    );
}

/// `crit_mode`, `crit_k` sửa được ở khoá `battle`; `crit_k` phải lớn hơn 0; bản sửa cũ không có hai ô thì giữ như game
/// gốc (`flat`, 100).
#[test]
fn battle_crit_formula_edits_and_checks() {
    let def = cat();
    // Chủ game chọn (admin production 12/12); game gốc `flat`.
    assert_eq!(
        def.battle.crit_mode,
        crate::data::CritMode::Ratio,
        "world.toml mang số chủ game chọn"
    );
    let mut v = Patch::current(BATTLE, &def, &def).unwrap().to_json();
    assert_eq!(v["crit_mode"], json!("ratio"), "trang quản trị thấy ô");
    let mut flat = v.clone();
    flat["crit_mode"] = json!("flat");
    let next = patched(&def, &def, &Patch::from_json(BATTLE, &flat).unwrap()).unwrap();
    assert_eq!(next.battle.crit_mode, crate::data::CritMode::Flat);
    v["crit_mode"] = json!("ratio");
    v["crit_k"] = json!(80.0);
    let next = patched(&def, &def, &Patch::from_json(BATTLE, &v).unwrap()).unwrap();
    assert_eq!(
        (next.battle.crit_mode, next.battle.crit_k),
        (crate::data::CritMode::Ratio, 80.0)
    );
    let mut bad = v.clone();
    bad["crit_k"] = json!(0);
    let e = patched(&def, &def, &Patch::from_json(BATTLE, &bad).unwrap()).unwrap_err();
    assert!(
        e.iter().any(|x| x.contains("crit_k phải lớn hơn 0")),
        "{e:?}"
    );
    let mut wrong = v.clone();
    wrong["crit_mode"] = json!("diff");
    assert!(Patch::from_json(BATTLE, &wrong).is_err());
    let mut old = v;
    for k in ["crit_mode", "crit_k"] {
        old.as_object_mut().unwrap().remove(k);
    }
    let next = patched(&def, &def, &Patch::from_json(BATTLE, &old).unwrap()).unwrap();
    assert_eq!(
        (next.battle.crit_mode, next.battle.crit_k),
        (crate::data::CritMode::Flat, 100.0)
    );
}
