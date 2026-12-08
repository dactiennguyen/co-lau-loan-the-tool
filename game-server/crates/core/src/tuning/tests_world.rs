//! Các mục thêm 08/12: `battle`, `character`, `auto`, `activity`, `arena`, `clan_camp`, `clan_raid`, và `[gear.wing]` trong
//! khoá `gear`.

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
    w["wing"]["lines"] = json!(9);
    let e = patched(&def, &def, &Patch::from_json(GEAR, &w).unwrap()).unwrap_err();
    assert!(e.iter().any(|x| x.contains("nhiều hơn pool")), "{e:?}");
}
