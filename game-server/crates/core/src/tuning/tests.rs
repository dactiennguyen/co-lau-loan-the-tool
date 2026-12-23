use serde_json::json;

use super::*;
use crate::data::{NpcDef, SpawnDef};

fn cat() -> Catalog {
    Catalog::builtin()
}

/// `cat()` với bảng Mở hộp trong code (`open::defaults`, số đo game gốc): `[[open]]` của world.toml mang bảng chủ game chọn
/// (admin production 12/12), test cảnh báo và kiểm tra cần đúng các món đã đo.
fn measured_opens() -> Catalog {
    let mut c = cat();
    c.opens = crate::open::defaults();
    c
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

    let err = Patch::MobDrops([(999_999, Vec::new().into())].into())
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
        .find(|s| s.pay_item == 0 && s.currency == Currency::Xu as u8)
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
        week: 0,
        lock_rate: None,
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
    // Nhóm rơi của world.toml dùng `entries` (chủ game chọn, admin production 12/12): lấy món qua `pool`.
    let item = c.drop_bands[0].chests[0].groups[0].pool(&c)[0];
    c.mobs[0].drops = vec![crate::data::Drop {
        item,
        qty: 2,
        chance: 0.25,
        unlocked: 0.0,
    }];
    c.kim_exchange.xu += 1;
    c.map_bosses[0].hp = Some(5_000);
    c.map_bosses[0].respawn_secs = Some(600);
    c.map_bosses[1].enabled = false;
    c.mobs[1].hp += 7;
    c.mobs[1].exp = None;
    c.maps[0].name = "Bản đồ đổi tên".into();
    c.smith.steps[2].cap = 66;
    c.crafts[0].xu += 1;
    c.welfare.day[0].xu_khoa += 1;
    c.daily.per_day += 1;
    c.world_bosses[0].hp += 1;
    // Ô ngẫu nhiên của quà boss (bảng lồng trong mảng, `lock_rate` có và không): xuất ra đọc lại nguyên dạng.
    let pick = |item, max, lock_rate| crate::boss::PrizePick {
        item,
        min: 1,
        max,
        weight: 3,
        locked: true,
        lock_rate,
    };
    c.world_bosses[0].top_reward.random = vec![crate::boss::PrizeDraw {
        picks: vec![
            pick(40, 20_000, None),
            pick(crate::boss::STONE_5, 2, Some(2_500)),
        ],
    }];
    c.opens[0].fee += 1;
    c.gear.shop_quality = 2;
    c.gear.plus[0].add[0] += 1;
    c.level_mails[0].gift.xu_khoa += 1;
    // Cấp 3 cần thêm 7 EXP: mọi mốc từ cấp 4 lên 7.
    for v in &mut c.level_exp[3..] {
        *v += 7;
    }
    c.market.fee_percent = 9;
    c.gear.wing.step = (2, 4);
    c.gear.wing.pool[0].cap += 1;
    c.gear.wing.items = vec![crate::gear::WingItem {
        item: 736,
        lines: 4,
        pool: c.gear.wing.pool.clone(),
    }];
    c.gear.costume.plus_percent = Some(15);
    c.gear.costume.items = vec![crate::gear::WingItem {
        item: 799,
        lines: 2,
        pool: c.gear.costume.pool.clone(),
    }];
    c.battle.turn_secs = 25;
    c.character.points_per_level = 5;
    c.auto.free_minutes += 1;
    c.activity.need += 1;
    c.arena.ranked.k += 1;
    c.arena.ranked.weekly_rewards[0].xu[0] += 1;
    c.clan_camp.stay_days += 1;
    c.clan_camp.tactics[0].costs[0] += 1;
    c.clan_raid.weekly += 1;
    c.ground.expire_secs = 900;
    c.clan_rules.boss.merit += 1;
    c.clan_rules.filter.words.push("tu cam".into());
    c.clan_core.goal_wins += 1;
    c.clan_core.capacity[9] += 5;
    c.gold_bar.cap += 1;
    c.gold_bar.period = crate::gold_bar::Period::Month;
    c.ai_tiers[0].max_level = 8;
    c.ai_boss.extra_turn += 1.0;
    c.mobs[1].ai = Some(c.ai_boss.clone());
    c.elements[1].attack_mul += 0.1;
    let first = c.item_groups[0].items[0];
    c.item_groups[0].items.push(first);
    // Nhóm trang bị theo cấp trong rương: TOML có `gear_level`, `items = []`.
    c.drop_bands[1].chests[0].groups[1].items.clear();
    c.drop_bands[1].chests[0].groups[1].gear_level = Some(1);
    for key in KEYS {
        let text = toml_of(key, &c, &def).unwrap();
        if key == LEVEL_EXP {
            // world.toml lưu mốc tích luỹ: đọc lại thành đúng `level_exp` của catalog.
            let t: toml::Table = toml::from_str(&text).unwrap_or_else(|e| panic!("{e}\n{text}"));
            let back: Vec<u64> = t["level_exp"].clone().try_into().unwrap();
            assert_eq!(back, c.level_exp);
            continue;
        }
        if key == MOBS {
            assert!(
                text.contains(&format!("# [[mob]] id = {}", c.mobs[1].id)),
                "{text}"
            );
            assert!(text.contains(&format!("hp = {}", c.mobs[1].hp)), "{text}");
            assert!(text.contains("ai = {"), "{text}");
            continue;
        }
        if key == PETS {
            // Dòng `equip` của từng thú: tests_pets.rs đọc lại.
            assert!(text.is_empty(), "{text}");
            continue;
        }
        if key == MOB_AI {
            let t: toml::Table = toml::from_str(&text).unwrap_or_else(|e| panic!("{e}\n{text}"));
            let v = serde_json::json!({ "tiers": t["ai_tier"], "boss": t["ai_boss"] });
            let back = Patch::from_json(key, &v).unwrap();
            assert_eq!(back, Patch::current(key, &c, &def).unwrap(), "{key}");
            continue;
        }
        let t: toml::Table = toml::from_str(&text).unwrap_or_else(|e| panic!("{key}: {e}\n{text}"));
        let v = match key {
            DROP_BANDS => t["drop_band"].clone(),
            DROP_QUALITY => t["gear"]["drop_quality"].clone(),
            SHOPS => t["shop"].clone(),
            KIM_EXCHANGE => t["kim_exchange"].clone(),
            LUCKY_FLIP => t["lucky_flip"].clone(),
            SPEND_EVENT => t["spend_event"].clone(),
            SNOW_EVENT => t["snow_event"].clone(),
            SMITH => t["smith"].clone(),
            WELFARE => t["welfare"].clone(),
            DAILY => t["daily"].clone(),
            CRAFTS => t["craft"].clone(),
            WORLD_BOSSES => t["world_boss"].clone(),
            OPEN => t["open"].clone(),
            GEAR => t["gear"].clone(),
            BATTLE | CHARACTER | AUTO | ACTIVITY | ARENA | CLAN_CAMP | CLAN_RAID | CLAN_SIEGE
            | GROUND | LUYEN_NGUC => t[key].clone(),
            CLAN_RULES | GOLD_BAR | CLAN_CORE | PIN_LOCK | REFERRAL | CLAN_WAR | PROFILE => {
                t[key].clone()
            }
            LEVEL_MAIL => t["level_mail"].clone(),
            MARKET => t["market"].clone(),
            ALERTS => t["alerts"].clone(),
            DONATE => t["donate"].clone(),
            MAP_BOSSES => t["map_boss"].clone(),
            ELEMENTS => t["element"].clone(),
            ITEM_GROUPS => t["item_group"].clone(),
            MAPS | NPCS | PORTALS | SPAWNS | QUESTS | GIFT_CODES => {
                let name = &section(key)[2..section(key).len() - 2];
                t.get(name)
                    .cloned()
                    .unwrap_or(toml::Value::Array(Vec::new()))
            }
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
    assert!(all.contains("kim_exchange: thay [kim_exchange]"), "{all}");
    assert!(all.contains("mob_drops"));
    assert!(all.contains("map_bosses: thay [[map_boss]]"), "{all}");
    assert!(!all.contains("===== shops"));
    assert!(all.contains("ground: thay [ground]"), "{all}");
    assert!(all.contains("gear_level = 1"), "{all}");
    assert!(
        all.contains("mob_ai: thay [[ai_tier]] và [ai_boss]"),
        "{all}"
    );
    assert!(all.contains("elements: thay [[element]]"), "{all}");
    assert!(all.contains("item_groups: thay [[item_group]]"), "{all}");
    assert!(all.contains("clan_core: thay [clan_core]"), "{all}");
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

/// Chỉ số quái: không thêm quái được; quái không có trong bản sửa về chỉ số `world.toml`; đồ rơi giữ nguyên.
#[test]
fn mobs_patch_edits_stats_only() {
    let def = cat();
    let mut c = def.clone();
    c.mobs[0].drops.clear();
    let mut list: Vec<MobStats> = c.mobs.iter().map(MobStats::of).collect();
    list[0].hp = 12_345;
    list[0].name = "Quái mới tên".into();
    list.remove(1);
    let next = patched(&c, &def, &Patch::Mobs(list.clone())).unwrap();
    assert_eq!(next.mobs[0].hp, 12_345);
    assert_eq!(next.mobs[0].name, "Quái mới tên");
    assert!(next.mobs[0].drops.is_empty(), "đồ rơi không đổi theo mobs");
    assert_eq!(next.mobs[1].hp, def.mobs[1].hp);

    let mut bad = list.clone();
    bad[0].id = 999_999;
    let err = patched(&c, &def, &Patch::Mobs(bad)).unwrap_err();
    assert!(err[0].contains("không thêm được quái"), "{err:?}");

    let mut bad = list.clone();
    bad.push(bad[0].clone());
    let err = patched(&c, &def, &Patch::Mobs(bad)).unwrap_err();
    assert!(err[0].contains("có hơn một dòng"), "{err:?}");

    let mut bad = list;
    bad[0].hp = 0;
    let err = patched(&c, &def, &Patch::Mobs(bad)).unwrap_err();
    assert!(
        err.iter().any(|e| e.contains("hp phải lớn hơn 0")),
        "{err:?}"
    );

    let back = reset(&next, &def, MOBS).unwrap();
    assert_eq!(back.mobs[0].hp, def.mobs[0].hp);
    assert!(
        back.mobs[0].drops.is_empty(),
        "về mặc định chỉ số, đồ rơi vẫn của mob_drops"
    );
}

/// Bản đồ chỉ đổi tên; không thêm bản đồ, không đổi kích thước.
#[test]
fn maps_patch_renames_only() {
    let c = cat();
    let mut maps = c.maps.clone();
    maps[0].name = "Tên mới".into();
    let next = patched(&c, &c, &Patch::Maps(maps.clone())).unwrap();
    assert_eq!(next.maps[0].name, "Tên mới");

    let mut bad = maps.clone();
    bad[0].width += 1;
    let err = patched(&c, &c, &Patch::Maps(bad)).unwrap_err();
    assert!(err[0].contains("chỉ đổi được tên"), "{err:?}");

    let mut bad = maps;
    bad[0].id = 60_000;
    let err = patched(&c, &c, &Patch::Maps(bad)).unwrap_err();
    assert!(err[0].contains("không thêm được bản đồ"), "{err:?}");
}

/// NPC, chỗ quái đứng, cổng, nhiệm vụ, mã quà: thay cả mục, kiểm chéo bằng `Catalog::problems`.
#[test]
fn world_lists_are_checked_against_each_other() {
    let c = cat();
    // Bỏ NPC đang giao nhiệm vụ.
    let giver = c.quests[0].giver;
    let npcs: Vec<NpcDef> = c.npcs.iter().filter(|n| n.id != giver).cloned().collect();
    let err = patched(&c, &c, &Patch::Npcs(npcs)).unwrap_err();
    assert!(
        err.iter()
            .any(|e| e.contains(&format!("NPC giao nhiệm vụ {giver} không có"))),
        "{err:?}"
    );

    // Bỏ chỗ đứng của boss bản đồ.
    let spawn = c.map_bosses[0].spawn;
    let spawns: Vec<SpawnDef> = c.spawns.iter().filter(|s| s.id != spawn).cloned().collect();
    assert!(patched(&c, &c, &Patch::Spawns(spawns)).is_err());

    // Thêm một chỗ đứng mới.
    let mut spawns = c.spawns.clone();
    let mut extra = spawns[0].clone();
    extra.id = spawns.iter().map(|s| s.id).max().unwrap() + 1;
    spawns.push(extra);
    let next = patched(&c, &c, &Patch::Spawns(spawns)).unwrap();
    assert_eq!(next.spawns.len(), c.spawns.len() + 1);

    // Cổng ra ngoài bản đồ.
    let mut portals = c.portals.clone();
    portals[0].to_x = u16::MAX;
    assert!(patched(&c, &c, &Patch::Portals(portals)).is_err());

    // Nhiệm vụ giết quái không có.
    let mut quests = c.quests.clone();
    quests[0].steps = vec![crate::data::Step::Kill {
        mob: 999_999,
        count: 1,
        text: "Giết".into(),
        say: None,
    }];
    let err = patched(&c, &c, &Patch::Quests(quests)).unwrap_err();
    assert!(
        err.iter().any(|e| e.contains("quái 999999 không có")),
        "{err:?}"
    );

    // Mã quà: chữ thường bị từ chối, mã đúng thì áp dụng.
    let mut g = crate::giftcode::GiftCode {
        code: "tet2027".into(),
        title: "Quà Tết".into(),
        body: String::new(),
        xu: 1_000,
        xu_khoa: 0,
        kim: 0,
        items: Vec::new(),
        until: Some("2027-02-28".into()),
        min_level: 0,
        from: None,
        max_uses: 0,
        characters: Vec::new(),
    };
    assert!(patched(&c, &c, &Patch::GiftCodes(vec![g.clone()])).is_err());
    g.code = "TET2027".into();
    let next = patched(&c, &c, &Patch::GiftCodes(vec![g])).unwrap();
    assert_eq!(next.gift_codes.len(), 1);
}

/// Bỏ nhiệm vụ hay bớt bước: cảnh báo, không chặn.
#[test]
fn quest_cuts_warn() {
    let c = cat();
    let long = c.quests.iter().find(|q| q.steps.len() >= 2).unwrap().id;
    let mut quests = c.quests.clone();
    for q in quests.iter_mut().filter(|q| q.id == long) {
        q.steps.truncate(1);
    }
    let next = patched(&c, &c, &Patch::Quests(quests)).unwrap();
    let w = warnings(QUESTS, &next, &c);
    assert!(w.iter().any(|x| x.contains("còn 1 bước")), "{w:?}");
    assert!(warnings(QUESTS, &c, &c).is_empty());
}

/// Mục được nhắc tới áp dụng trước mục nhắc tới nó lúc khởi động.
#[test]
fn keys_apply_referenced_lists_first() {
    let at = |k: &str| KEYS.iter().position(|x| *x == k).unwrap();
    assert!(at(NPCS) < at(QUESTS) && at(NPCS) < at(SHOPS));
    assert!(at(MOBS) < at(SPAWNS) && at(SPAWNS) < at(QUESTS));
    assert!(at(SPAWNS) < at(MAP_BOSSES));
    assert!(at(NPCS) < at(SMITH) && at(NPCS) < at(DAILY));
    assert!(at(SPAWNS) < at(WORLD_BOSSES));
    assert!(at(ITEM_GROUPS) < at(DROP_BANDS) && at(ITEM_GROUPS) < at(LUYEN_NGUC));
}

/// Pháp sư, Chế tạo, Phúc lợi, nhiệm vụ ngày, boss thế giới: bản sửa đúng thì thay mục, sai thì báo câu của
/// `Catalog::problems`; boss thế giới không thêm, bớt được.
#[test]
fn round_two_keys_patch_and_check() {
    let def = cat();
    let mut smith = serde_json::to_value(&def.smith).unwrap();
    smith["steps"][0]["fee_ring"] = json!(99);
    let p = Patch::from_json(SMITH, &smith).unwrap();
    let next = patched(&def, &def, &p).unwrap();
    assert_eq!(next.smith.steps[0].fee_ring, 99);
    let d = diff(
        &Patch::current(SMITH, &def, &def).unwrap().to_json(),
        &Patch::current(SMITH, &next, &def).unwrap().to_json(),
    );
    assert_eq!(d.len(), 1, "{d:?}");
    assert_eq!(d[0].path, "steps[0].fee_ring");
    smith["fuse_min"] = json!(1);
    let e = patched(&def, &def, &Patch::from_json(SMITH, &smith).unwrap()).unwrap_err();
    assert!(e.iter().any(|x| x.contains("fuse_min")), "{e:?}");

    let mut crafts = def.crafts.clone();
    crafts[0].inputs[0].0 = 999_999;
    let e = patched(&def, &def, &Patch::Crafts(crafts)).unwrap_err();
    assert!(e.iter().any(|x| x.starts_with("craft ")), "{e:?}");

    let mut bosses = def.world_bosses.clone();
    bosses[0].hp = 123;
    let next = patched(&def, &def, &Patch::WorldBosses(bosses.clone())).unwrap();
    assert_eq!(next.world_bosses[0].hp, 123);
    bosses[0].spawn += 1;
    let e = patched(&def, &def, &Patch::WorldBosses(bosses)).unwrap_err();
    assert!(e[0].starts_with("world_bosses: không thêm"), "{e:?}");
    let e = patched(&def, &def, &Patch::WorldBosses(Vec::new())).unwrap_err();
    assert!(e[0].starts_with("world_bosses: không thêm"), "{e:?}");

    let mut daily = def.daily.clone();
    daily.npc = 999_999;
    assert!(patched(&def, &def, &Patch::Daily(daily)).is_err());
    let mut welfare = def.welfare.clone();
    welfare.day[0].items = vec![(999_999, 1).into()];
    assert!(patched(&def, &def, &Patch::Welfare(welfare)).is_err());
}

#[test]
fn default_canonical_is_stable_sorted_and_follows_world_toml() {
    let c = cat();
    for key in KEYS {
        let a = default_canonical(key, &c).unwrap();
        assert_eq!(Some(a.clone()), default_canonical(key, &c.clone()), "{key}");
        // Đọc lại được, ra đúng JSON của mục.
        let v: Value = serde_json::from_str(&a).unwrap();
        assert!(!v.is_null(), "{key}");
    }
    assert!(default_canonical("khong_co", &c).is_none());

    let mut s = String::new();
    canonical(
        &json!({ "b": [1, { "z": 1, "a": "x" }], "a": null }),
        &mut s,
    );
    assert_eq!(s, r#"{"a":null,"b":[1,{"a":"x","z":1}]}"#);

    // Đổi world.toml của một mục: chỉ mục đó đổi chuỗi.
    let mut d = c.clone();
    d.kim_exchange.xu += 1;
    assert_ne!(
        default_canonical(KIM_EXCHANGE, &c),
        default_canonical(KIM_EXCHANGE, &d)
    );
    assert_eq!(default_canonical(SHOPS, &c), default_canonical(SHOPS, &d));

    // mob_drops phủ đồ rơi của mọi quái, dù `Patch::current` của mặc định là bảng rỗng.
    let mob = c.mobs.iter().position(|m| !m.drops.is_empty()).unwrap();
    let mut d = c.clone();
    d.mobs[mob].drops.clear();
    assert_ne!(
        default_canonical(MOB_DROPS, &c),
        default_canonical(MOB_DROPS, &d)
    );
}

/// Đợt 3: Mở hộp. Bản sửa đúng thì thay mục, sai thì báo đúng câu của `open::problems`.
#[test]
fn open_patch_replaces_the_tables_and_each_check_refuses() {
    use crate::open::{OpenDef, OpenGift};
    let def = measured_opens();
    assert_eq!(def.opens[0].item, 10003);
    let mut opens = def.opens.clone();
    opens[0].fee = 777;
    opens[0].gifts = vec![OpenGift::item(1, 9, 7, 7)];
    let next = patched(&def, &def, &Patch::Open(opens.clone())).unwrap();
    assert_eq!(next.opens[0].fee, 777);
    assert_eq!(next.opens[0].gifts.len(), 1);
    assert_eq!(next.opens[1..], def.opens[1..]);
    let back = Patch::from_json(OPEN, &Patch::Open(opens).to_json()).unwrap();
    assert_eq!(back, Patch::current(OPEN, &next, &def).unwrap());
    // Về mặc định: đúng bảng world.toml.
    assert_eq!(reset(&next, &def, OPEN).unwrap().opens, def.opens);

    let single = def
        .items
        .iter()
        .find(|i| {
            i.stack <= 1 && i.equip.is_none() && crate::wallet::Currency::of_item(i.id).is_none()
        })
        .unwrap()
        .id;
    type Case = (Box<dyn Fn(&mut Vec<OpenDef>)>, String);
    let cases: Vec<Case> = vec![
        (
            Box::new(|o| o[0].gifts[0].weight = 0),
            "10003: phần quà 1 cần weight > 0".into(),
        ),
        (
            Box::new(move |o| o[0].gifts[0] = OpenGift::item(5, single, 1, 2)),
            format!("10003: quà {single} cần 1 ≤ min ≤ max ≤ 1"),
        ),
        (
            Box::new(|o| o[0].gifts[1].min = 0),
            "quà 10002 cần 1 ≤ min ≤ max".into(),
        ),
        (
            Box::new(|o| o[0].currency = 3),
            "10003: currency 3 ngoài 0..=2".into(),
        ),
        (
            Box::new(|o| o[0].fee = 1_000_000_001),
            "10003: phí quá 1000000000".into(),
        ),
        (
            Box::new(|o| o[0].level = 1001),
            "10003: level quá 1000".into(),
        ),
        (
            Box::new(|o| o[1].item = 10003),
            "open 10003: khai hai lần".into(),
        ),
        (
            Box::new(|o| o[0].item = 999_999),
            "open 999999: vật phẩm không có".into(),
        ),
        (
            Box::new(|o| o[0].gifts[0].item = Some(999_999)),
            "quà 999999 không có".into(),
        ),
        (
            Box::new(|o| o[0].gifts.clear()),
            "10003: cần 1–50 phần quà".into(),
        ),
        (
            Box::new(|o| o[0].gifts[0].gear = o[8].gifts[0].gear.clone()),
            "10003: mỗi phần quà cần đúng một trong item, gear".into(),
        ),
        (
            Box::new(|o| o[8].gifts[0].gear.as_mut().unwrap().plus = 17),
            "720: gear plus 17: không món nào".into(),
        ),
        (
            Box::new(|o| o[8].gifts[0].gear.as_mut().unwrap().plus = 21),
            "720: gear plus 21 ngoài 0..=20".into(),
        ),
        (
            Box::new(|o| o[8].gifts[0].gear.as_mut().unwrap().quality = 4),
            "720: gear quality 4 ngoài 0..=3".into(),
        ),
        (
            Box::new(|o| o[8].gifts[0].gear.as_mut().unwrap().pools[0].items = vec![9]),
            "món 9 không có hay không phải trang bị".into(),
        ),
    ];
    for (f, want) in cases {
        let mut o = def.opens.clone();
        f(&mut o);
        let e = patched(&def, &def, &Patch::Open(o)).unwrap_err();
        assert!(e.iter().any(|x| x.contains(&want)), "{want}: {e:?}");
    }
}

/// Quà hiếm ra nhiều hơn 3 lần, quà hiếm mới, kỳ vọng vượt phí: cảnh báo, không chặn; bảng mặc định không cảnh báo.
#[test]
fn open_warnings_flag_rare_jumps_and_expected_value_above_fee() {
    use crate::open::{expected_value, OpenGift};
    let def = measured_opens();
    assert!(warnings(OPEN, &def, &def).is_empty());
    let mut next = def.clone();
    // Trứng Gà: Trứng Linh Điểu 7/1000 → 100/1093 (≈ 13 lần).
    let g = next.opens[0]
        .gifts
        .iter_mut()
        .find(|g| g.item == Some(10004))
        .unwrap();
    g.weight = 100;
    let w = warnings(OPEN, &next, &def);
    assert!(
        w.iter()
            .any(|x| x.contains("Trứng Linh Điểu") && x.contains("gấp")),
        "{w:?}"
    );
    assert!(!w.iter().any(|x| x.contains("kỳ vọng")), "{w:?}");
    // Rương nguyên liệu hiếm thêm Đá cấp 8: quà hiếm mới.
    assert_eq!(next.opens[6].item, 642);
    next.opens[6].gifts.push(OpenGift::item(10, 418, 1, 1));
    let w = warnings(OPEN, &next, &def);
    assert!(w.iter().any(|x| x.contains("mặc định không có")), "{w:?}");
    // Trứng Gà ra 1.000 Xu khóa mỗi lần: kỳ vọng 1.000 > phí 500.
    next.opens[0].gifts = vec![OpenGift::item(1, 41, 1000, 1000)];
    assert_eq!(expected_value(&next, &next.opens[0]), (1000.0, false));
    let w = warnings(OPEN, &next, &def);
    assert!(
        w.iter().any(|x| x.contains("kỳ vọng mỗi lần mở 1000 Xu")),
        "{w:?}"
    );
    // Bảo rương: kỳ vọng là ước.
    assert!(expected_value(&def, &def.opens[8]).1);
    // Giá một món: giá mua lại, không có thì giá rẻ nhất ở cửa hàng NPC; đá chưa có giá nào.
    use crate::open::unit_value;
    assert_eq!(
        unit_value(&def, 10002),
        // Chủ game chọn (admin production 12/12); game gốc [Đo] 73 Xu.
        Some(100.0),
        "Búa Sửa Chữa 100 Xu ở Dược phẩm"
    );
    assert_eq!(unit_value(&def, 416), None, "Đá cấp 6");
    assert_eq!(unit_value(&def, 41), Some(1.0));
    // Trứng Gà mặc định: có quà chưa có giá (đá, trứng) nên kỳ vọng là ước.
    assert!(expected_value(&def, &def.opens[0]).1);
}

#[test]
fn open_warnings_flag_xu_khoa_boxes_that_may_give_unlocked_gifts() {
    let def = measured_opens();
    let mut next = def.clone();
    // Trứng Gà trả Xu khóa: Búa 40% không khoá thì cảnh báo; Trứng Thần Ưng trả Xu thì không.
    assert_eq!(next.opens[0].item, 10003);
    next.opens[0].gifts[1].lock_rate = Some(6_000);
    assert_eq!(next.opens[2].item, 5);
    next.opens[2].gifts[1].lock_rate = Some(0);
    let w = warnings(OPEN, &next, &def);
    let leaks: Vec<&String> = w.iter().filter(|x| x.contains("không khoá")).collect();
    assert_eq!(leaks.len(), 1, "{w:?}");
    assert!(leaks[0].contains("Búa Sửa Chữa ra 40% không khoá"), "{w:?}");
}

/// `[gear]` trừ `drop_quality`: đổi số thì giữ phần khác, sai thì báo câu của `gear::problems`.
#[test]
fn gear_patch_keeps_drop_quality_and_checks() {
    let def = cat();
    let v = Patch::current(GEAR, &def, &def).unwrap().to_json();
    assert!(v.get("drop_quality").is_none(), "{v}");
    let mut v = v;
    v["shop_quality"] = json!(2);
    v["element_match_percent"] = json!([0, 1, 6, 9]);
    let next = patched(&def, &def, &Patch::from_json(GEAR, &v).unwrap()).unwrap();
    assert_eq!(next.gear.shop_quality, 2);
    assert_eq!(next.gear.element_match_percent, [0, 1, 6, 9]);
    assert_eq!(next.gear.drop_quality, def.gear.drop_quality);
    assert_eq!(next.gear.kinds, def.gear.kinds);
    assert!(warnings(GEAR, &next, &def).is_empty());
    // Đổi khoảng chỉ số: món đã có đổi theo, cảnh báo.
    let mut k = v.clone();
    k["kinds"][0]["main"]["max"] = json!(k["kinds"][0]["main"]["max"].as_u64().unwrap() + 5);
    let n2 = patched(&def, &def, &Patch::from_json(GEAR, &k).unwrap()).unwrap();
    assert!(warnings(GEAR, &n2, &def)[0].starts_with("gear.kinds"));
    // `drop_quality` có khoá riêng: không nhận ở đây.
    let mut dq = v.clone();
    dq["drop_quality"] = json!([]);
    assert!(Patch::from_json(GEAR, &dq)
        .unwrap_err()
        .starts_with("Sai dạng"));
    for (field, value, want) in [
        (
            "quality_percent",
            json!([0, 100, 115, 130]),
            "gear: quality_percent cần 1–1000",
        ),
        ("shop_quality", json!(4), "gear: shop_quality ngoài 0..=3"),
        (
            "element_match_percent",
            json!([0, 0, 0, 1001]),
            "gear: element_match_percent cần 0–1000",
        ),
        (
            "sets",
            json!([{ "need": 4, "attack_percent": 8, "hp_percent": 8 },
                   { "need": 3, "attack_percent": 1, "hp_percent": 1 }]),
            "gear.sets need 3: cần 2–8, tăng dần",
        ),
    ] {
        let mut b = v.clone();
        b[field] = value;
        let e = patched(&def, &def, &Patch::from_json(GEAR, &b).unwrap()).unwrap_err();
        assert!(e.iter().any(|x| x.contains(want)), "{field}: {e:?}");
    }
    let mut b = v.clone();
    b["plus"][0]["add"] = json!([5, 3]);
    let e = patched(&def, &def, &Patch::from_json(GEAR, &b).unwrap()).unwrap_err();
    assert!(
        e.iter().any(|x| x.contains("add cần 1–20 số không giảm")),
        "{e:?}"
    );
    // Về mặc định.
    assert_eq!(reset(&next, &def, GEAR).unwrap().gear, def.gear);
}

/// Quà lên cấp: mốc không trùng, món có thật, quà không rỗng.
#[test]
fn level_mail_patch_checks_levels_and_items() {
    use crate::mail::level::LevelMail;
    use crate::welfare::Gift;
    let def = cat();
    assert!(!def.level_mails.is_empty());
    let row = |level, xu_khoa, items: Vec<(u32, u16)>| LevelMail {
        level,
        gift: Gift {
            xu_khoa,
            items: items.into_iter().map(Into::into).collect(),
        },
    };
    let good = vec![row(5, 100, vec![(7, 1)]), row(30, 0, vec![(415, 2)])];
    let next = patched(&def, &def, &Patch::LevelMail(good.clone())).unwrap();
    assert_eq!(next.level_mails, good);
    let d = diff(
        &Patch::current(LEVEL_MAIL, &def, &def).unwrap().to_json(),
        &Patch::current(LEVEL_MAIL, &next, &def).unwrap().to_json(),
    );
    assert!(d.iter().any(|c| c.path.starts_with("[level=5]")), "{d:?}");
    for (rows, want) in [
        (
            vec![row(5, 1, vec![]), row(5, 2, vec![])],
            "level_mail 5: mốc bị trùng",
        ),
        (
            vec![row(5, 0, vec![(999_999, 1)])],
            "level_mail 5: vật phẩm 999999 không có",
        ),
        (
            vec![row(5, 0, vec![(7, 0)])],
            "level_mail 5: số lượng vật phẩm 7 phải lớn hơn 0",
        ),
        (vec![row(1, 10, vec![])], "level_mail 1: level phải từ 2"),
        (vec![row(5, 0, vec![])], "level_mail 5: quà rỗng"),
    ] {
        let e = patched(&def, &def, &Patch::LevelMail(rows)).unwrap_err();
        assert!(e.iter().any(|x| x.contains(want)), "{want}: {e:?}");
    }
    assert_eq!(
        reset(&next, &def, LEVEL_MAIL).unwrap().level_mails,
        def.level_mails
    );
}

/// Bảng EXP (khoá `level_exp`): bản sửa là EXP cần mỗi cấp, số dòng là cấp tối đa; world.toml giữ mốc tích luỹ.
#[test]
fn level_exp_patch_is_exp_per_level_and_sets_the_max_level() {
    let def = cat();
    let rows = levels::rows_of(&def);
    assert_eq!(rows.len(), 300, "cấp tối đa 300 (chủ game chọn 13/12)");
    assert_eq!(
        (rows[0], rows[2]),
        (
            LevelExpRow { level: 1, exp: 50 },
            LevelExpRow { level: 3, exp: 150 }
        )
    );
    assert_eq!(levels::table_of(&rows).unwrap(), def.level_exp);
    assert!(warnings(LEVEL_EXP, &def, &def).is_empty());

    // Cấp 3 cần 300 (mặc định 150), thêm cấp 301 cần 5.000.000.
    let mut next_rows = rows.clone();
    next_rows[2].exp = 300;
    next_rows.push(LevelExpRow {
        level: 301,
        exp: 5_000_000,
    });
    let next = patched(&def, &def, &Patch::LevelExp(next_rows.clone())).unwrap();
    assert_eq!(next.max_level(), 301);
    assert_eq!(next.exp_to_next(3), 300);
    assert_eq!(next.exp_to_next(301), 5_000_000);
    assert_eq!(next.level_exp[3], def.level_exp[3] + 150);
    assert_eq!(
        Patch::current(LEVEL_EXP, &next, &def).unwrap(),
        Patch::LevelExp(next_rows)
    );
    let d = diff(
        &Patch::current(LEVEL_EXP, &def, &def).unwrap().to_json(),
        &Patch::current(LEVEL_EXP, &next, &def).unwrap().to_json(),
    );
    assert!(d.iter().any(|c| c.path == "[level=3].exp"), "{d:?}");
    assert!(
        d.iter()
            .any(|c| c.path == "[level=301].exp" && c.before.is_none()),
        "{d:?}"
    );
    let w = warnings(LEVEL_EXP, &next, &def);
    assert!(w.iter().any(|x| x.contains("cấp tối đa 301")), "{w:?}");
    assert!(
        w.iter().any(|x| x.contains("cấp 3 150 → 300 (200%)")),
        "{w:?}"
    );
    assert!(!w.iter().any(|x| x.contains("ít EXP hơn")), "{w:?}");
    // Mốc thấp hơn: cảnh báo lên cấp ngay.
    let mut cheaper = rows.clone();
    cheaper[9].exp /= 3;
    let n2 = patched(&def, &def, &Patch::LevelExp(cheaper)).unwrap();
    let w = warnings(LEVEL_EXP, &n2, &def);
    assert!(
        w.iter().any(|x| x.contains("1 cấp cần ít EXP hơn")),
        "{w:?}"
    );
    assert!(w.iter().any(|x| x.contains("cấp 10")), "{w:?}");
    assert_eq!(
        reset(&next, &def, LEVEL_EXP).unwrap().level_exp,
        def.level_exp
    );

    // Sai: cấp không liền, exp 0, rỗng, quá 1000 cấp, tổng quá XU_MAX.
    let mut gap = rows.clone();
    gap[4].level = 7;
    let mut zero = rows.clone();
    zero[0].exp = 0;
    let many: Vec<LevelExpRow> = (1..=1001)
        .map(|level| LevelExpRow { level, exp: 1 })
        .collect();
    let mut huge = rows.clone();
    huge[0].exp = crate::data::XU_MAX;
    for (rows, want) in [
        (gap, "level_exp: dòng 5 phải là cấp 5 (đang là cấp 7)"),
        (zero, "level_exp cấp 1: exp phải lớn hơn 0"),
        (Vec::new(), "level_exp: cần ít nhất 1 cấp"),
        (many, "level_exp: tối đa 1000 cấp"),
        (huge, "level_exp: tổng EXP tối đa"),
    ] {
        let e = patched(&def, &def, &Patch::LevelExp(rows)).unwrap_err();
        assert!(e.iter().any(|x| x.contains(want)), "{want}: {e:?}");
    }
    // Hạ cấp tối đa dưới cấp quái, nhiệm vụ, quà theo cấp đang có: các mục đó báo lỗi (kiểm cả catalog).
    let e = patched(&def, &def, &Patch::LevelExp(rows[..20].to_vec())).unwrap_err();
    assert!(e.iter().any(|x| x.contains("ngoài 1..=20")), "{e:?}");
    assert!(e.iter().any(|x| x.contains("level_mail")), "{e:?}");
}

/// Chợ trời (khoá `market`): thay cả `[market]`, sai thì báo câu của `market::problems`.
#[test]
fn market_patch_replaces_the_rules_and_checks() {
    let def = cat();
    let v = Patch::current(MARKET, &def, &def).unwrap().to_json();
    assert_eq!(
        v,
        json!({ "list_fee": 1000, "list_hours": 24, "fee_percent": 5, "price_min": 1000,
                "price_max": 100_000_000, "listings_max": 20, "kim_enabled": true,
                "kim_price_min": 1, "kim_price_max": 100_000, "kim_fee_percent": 5 })
    );
    // Bản đã lưu trước khi có Kim (13/12) không có 4 khoá kim_*: đọc được, Kim lấy mặc định.
    let mut old = v.clone();
    for k in [
        "kim_enabled",
        "kim_price_min",
        "kim_price_max",
        "kim_fee_percent",
    ] {
        old.as_object_mut().unwrap().remove(k);
    }
    let read = patched(&def, &def, &Patch::from_json(MARKET, &old).unwrap()).unwrap();
    assert_eq!(read.market, def.market);
    let mut kim = v.clone();
    kim["kim_price_min"] = json!(500);
    kim["kim_price_max"] = json!(100);
    kim["kim_fee_percent"] = json!(101);
    let e = patched(&def, &def, &Patch::from_json(MARKET, &kim).unwrap()).unwrap_err();
    assert!(
        e.iter().any(|x| x.contains("kim_fee_percent cần 0–100")),
        "{e:?}"
    );
    assert!(
        e.iter()
            .any(|x| x.contains("kim_price_min ≤ kim_price_max")),
        "{e:?}"
    );
    let mut off = v.clone();
    off["kim_enabled"] = json!(false);
    let next = patched(&def, &def, &Patch::from_json(MARKET, &off).unwrap()).unwrap();
    let w = warnings(MARKET, &next, &def);
    assert!(w.iter().any(|x| x.contains("kim_enabled tắt")), "{w:?}");
    let mut m = v.clone();
    m["fee_percent"] = json!(10);
    m["list_hours"] = json!(1);
    let next = patched(&def, &def, &Patch::from_json(MARKET, &m).unwrap()).unwrap();
    assert_eq!(
        (next.market.fee_percent, next.market.list_ms()),
        (10, 3_600_000)
    );
    let w = warnings(MARKET, &next, &def);
    assert!(w.iter().any(|x| x.contains("fee_percent 10%")), "{w:?}");
    let mut bad = v.clone();
    bad["fee_percent"] = json!(101);
    let e = patched(&def, &def, &Patch::from_json(MARKET, &bad).unwrap()).unwrap_err();
    assert!(
        e.iter().any(|x| x.contains("fee_percent cần 0–100")),
        "{e:?}"
    );
    let mut extra = v.clone();
    extra["thue"] = json!(1);
    assert!(Patch::from_json(MARKET, &extra)
        .unwrap_err()
        .starts_with("Sai dạng"));
    assert_eq!(reset(&next, &def, MARKET).unwrap().market, def.market);
}

/// `mob_drops` đọc cả danh sách (dạng cũ) và `{drops, none}`; `none` = 0 ghi lại thành danh sách để bản đã lưu và dấu
/// mặc định không đổi; `unlocked` = 0 không có trong JSON.
#[test]
fn mob_drops_carry_the_none_weight_and_old_lists_stay_the_same() {
    let def = cat();
    let boss = def.mobs.iter().find(|m| m.drop_one).unwrap().clone();
    let item = def.items[0].id;
    let list = json!([{ "item": item, "qty": 1, "chance": 0.5 }]);
    let p = Patch::from_json(MOB_DROPS, &json!({ boss.id.to_string(): list })).unwrap();
    assert_eq!(p.to_json(), json!({ boss.id.to_string(): list }));

    let full = json!({ "drops": [{ "item": item, "qty": 1, "chance": 0.5, "unlocked": 0.25 }], "none": 0.5 });
    let p = Patch::from_json(MOB_DROPS, &json!({ boss.id.to_string(): full })).unwrap();
    assert_eq!(p.to_json(), json!({ boss.id.to_string(): full }));
    let next = patched(&def, &def, &p).unwrap();
    let m = next.mob(boss.id).unwrap();
    assert_eq!((m.drop_none, m.drops[0].unlocked), (0.5, 0.25));
    assert_eq!(Patch::current(MOB_DROPS, &next, &def), Some(p.clone()));
    let text = toml_of(MOB_DROPS, &next, &def).unwrap();
    assert!(text.contains("drop_none = 0.5"), "{text}");
    assert!(text.contains("unlocked = 0.25"), "{text}");

    // Chỉ đổi `none` cũng là khác mặc định; về mặc định thì lấy lại `drop_none` của world.toml.
    let only_none = json!({ boss.id.to_string(): { "drops": serde_json::to_value(&boss.drops).unwrap(), "none": 0.1 } });
    let next = patched(
        &def,
        &def,
        &Patch::from_json(MOB_DROPS, &only_none).unwrap(),
    )
    .unwrap();
    assert_eq!(next.mob(boss.id).unwrap().drop_none, 0.1);
    assert!(
        matches!(Patch::current(MOB_DROPS, &next, &def), Some(Patch::MobDrops(m)) if m.len() == 1)
    );
    let back = reset(&next, &def, MOB_DROPS).unwrap();
    assert_eq!(back.mob(boss.id).unwrap().drop_none, boss.drop_none);

    // Dấu mặc định như trước khi có `drop_none`, `unlocked`: danh sách `drops` của mọi quái có `drop_none` = 0. Chỉ boss
    // 287 có `drop_none` (chủ game chọn, admin production 12/12): quái đó mang `{drops, none}`.
    let with_none: Vec<u32> = def
        .mobs
        .iter()
        .filter(|m| m.drop_none != 0.0)
        .map(|m| m.id)
        .collect();
    assert_eq!(with_none, [287]);
    let old: BTreeMap<u32, Value> = def
        .mobs
        .iter()
        .map(|m| {
            let drops = serde_json::to_value(&m.drops).unwrap();
            let v = if m.drop_none == 0.0 {
                drops
            } else {
                json!({ "drops": drops, "none": m.drop_none })
            };
            (m.id, v)
        })
        .collect();
    let mut want = String::new();
    canonical(&serde_json::to_value(old).unwrap(), &mut want);
    assert_eq!(default_canonical(MOB_DROPS, &def), Some(want));

    let bad = Patch::from_json(
        MOB_DROPS,
        &json!({ boss.id.to_string(): { "drops": [], "khac": 1 } }),
    );
    assert!(bad.unwrap_err().starts_with("Sai dạng"));
}

#[test]
fn gold_bar_patch_replaces_the_rules_and_checks() {
    use crate::gold_bar::{GoldBarRules, Period};
    let def = cat();
    assert_eq!(def.gold_bar, GoldBarRules::default());
    let mut v = Patch::current(GOLD_BAR, &def, &def).unwrap().to_json();
    assert_eq!(
        v,
        json!({ "points_per_gold": 2, "cap": 10000, "period": "week",
            "first": { "currency": 2, "amount": 10 }, "next": { "currency": 0, "amount": 10000 },
            "via_mail": true })
    );
    v["cap"] = json!(100_000);
    v["period"] = json!("month");
    v["next"] = json!({ "currency": 1, "amount": 500 });
    let next = patched(&def, &def, &Patch::from_json(GOLD_BAR, &v).unwrap()).unwrap();
    assert_eq!(
        (next.gold_bar.cap, next.gold_bar.period),
        (100_000, Period::Month)
    );
    assert_eq!(
        (next.gold_bar.next.currency, next.gold_bar.next.amount),
        (1, 500)
    );
    let d = diff(
        &Patch::current(GOLD_BAR, &def, &def).unwrap().to_json(),
        &Patch::current(GOLD_BAR, &next, &def).unwrap().to_json(),
    );
    let mut paths: Vec<&str> = d.iter().map(|c| c.path.as_str()).collect();
    paths.sort();
    assert_eq!(
        paths,
        ["cap", "next.amount", "next.currency", "period"],
        "{d:?}"
    );
    // Về mặc định.
    assert_eq!(
        reset(&next, &def, GOLD_BAR).unwrap().gold_bar,
        GoldBarRules::default()
    );

    v["cap"] = json!(99);
    let e = patched(&def, &def, &Patch::from_json(GOLD_BAR, &v).unwrap()).unwrap_err();
    assert_eq!(e, ["gold_bar: cap cần 100–1000000000"]);
    v["period"] = json!("day");
    assert!(Patch::from_json(GOLD_BAR, &v)
        .unwrap_err()
        .starts_with("Sai dạng"));
}

/// `[battle] xu_per_gold` đã bỏ (thỏi vàng cộng điểm thanh vàng): bản sửa `battle` đã lưu còn ô này vẫn đọc và áp dụng
/// được, ô bị bỏ qua.
#[test]
fn a_saved_battle_patch_with_the_dropped_xu_per_gold_still_applies() {
    let def = cat();
    let mut v = Patch::current(BATTLE, &def, &def).unwrap().to_json();
    assert!(v.get("xu_per_gold").is_none(), "{v}");
    v["xu_per_gold"] = json!(2);
    v["exp_per_star"] = json!(9);
    let p = Patch::from_json(BATTLE, &v).unwrap();
    let next = patched(&def, &def, &p).unwrap();
    assert_eq!(next.battle.exp_per_star, 9);
    assert!(p.to_json().get("xu_per_gold").is_none());
}

/// Độ khôn quái (`mob_ai`): thay cả bậc cấp lẫn boss; bậc sai thứ tự bị từ chối; quái theo bậc mới.
#[test]
fn mob_ai_patch_replaces_the_tiers_and_the_boss() {
    let def = cat();
    let mut v = Patch::current(MOB_AI, &def, &def).unwrap().to_json();
    // Chủ game chọn (admin production 12/12); bản đo game gốc bậc đầu 1–9.
    assert_eq!(
        v["tiers"][0]["max_level"],
        json!(10),
        "bậc 1–10 có sẵn trong world.toml"
    );
    assert_eq!(v["tiers"].as_array().unwrap().len(), 5);
    let mut mob = def
        .mobs
        .iter()
        .find(|m| !m.boss && m.ai.is_none())
        .unwrap()
        .clone();
    mob.level = 5;
    v["tiers"][0]["max_level"] = json!(4);
    v["tiers"][0]["ai"]["extra_turn"] = json!(9.5);
    v["boss"]["extra_turn"] = json!(0.0);
    let next = patched(&def, &def, &Patch::from_json(MOB_AI, &v).unwrap()).unwrap();
    assert_eq!(next.ai_tiers[0].max_level, 4);
    assert_eq!(next.ai_boss.extra_turn, 0.0);
    assert_eq!(
        next.mob_ai(&mob),
        &next.ai_tiers[1].ai,
        "cấp 5 sang bậc tới 50"
    );
    mob.level = 3;
    assert_eq!(next.mob_ai(&mob).extra_turn, 9.5);

    let mut bad = v.clone();
    bad["tiers"][1]["max_level"] = json!(2);
    let err = patched(&def, &def, &Patch::from_json(MOB_AI, &bad).unwrap()).unwrap_err();
    assert!(
        err.iter().any(|e| e.contains("max_level tăng dần")),
        "{err:?}"
    );
    bad["tiers"] = json!([]);
    assert!(patched(&def, &def, &Patch::from_json(MOB_AI, &bad).unwrap()).is_err());

    let mut huge = v.clone();
    huge["boss"]["piece"][0] = json!(1e300);
    let err = patched(&def, &def, &Patch::from_json(MOB_AI, &huge).unwrap()).unwrap_err();
    assert!(err.iter().any(|e| e.contains("±1000")), "{err:?}");
}

/// Ô độ khôn riêng của quái trong `mobs`: không có thì JSON không có ô `ai` (dấu mặc định không đổi), có thì quái dùng.
#[test]
fn mobs_patch_carries_a_mob_own_ai() {
    let def = cat();
    let v = Patch::current(MOBS, &def, &def).unwrap().to_json();
    assert!(v.as_array().unwrap().iter().all(|m| m.get("ai").is_none()));
    let mut v2 = v.clone();
    v2[0]["ai"] =
        json!({ "piece": [0, 0, 0, 0, 0, 0, 0], "cascade": 0, "extra_turn": 0, "first_found": 0 });
    let next = patched(&def, &def, &Patch::from_json(MOBS, &v2).unwrap()).unwrap();
    let id = v[0]["id"].as_u64().unwrap() as u32;
    let m = next.mob(id).unwrap();
    assert_eq!(next.mob_ai(m), &crate::match3::AiWeights::default());
    let back = patched(&next, &def, &Patch::from_json(MOBS, &v).unwrap()).unwrap();
    assert!(
        back.mob(id).unwrap().ai.is_none(),
        "bỏ ô ai thì về theo bậc"
    );
}

#[test]
fn shop_warnings_flag_xu_khoa_rows_that_may_sell_unlocked() {
    use crate::wallet::Currency;
    let c = cat();
    let mut next = c.clone();
    let s = next
        .shops
        .iter_mut()
        .find(|s| s.pay_item == 0 && s.currency == Currency::XuKhoa as u8)
        .unwrap();
    s.rows[0].lock_rate = Some(7_000);
    s.rows[1].lock_rate = Some(crate::shops::LOCK_SCALE);
    let w = warnings(SHOPS, &next, &c);
    assert_eq!(w.len(), 1, "{w:?}");
    assert!(
        w[0].contains("trả Xu khóa mà 30% món ra không khoá"),
        "{w:?}"
    );
}

/// Luật chung sứ quân (`clan_core`): mặc định là đúng các số cũ; bảng theo cấp, phí, góp sửa được; bảng sai, chia cho 0,
/// cấp lập quá cấp tối đa bị từ chối bằng câu của `clan::base::problems`; về mặc định lấy lại world.toml.
#[test]
fn clan_core_patch_edits_checks_and_resets() {
    let def = cat();
    assert_eq!(def.clan_core, crate::clan::ClanCore::default());
    let mut v = Patch::current(CLAN_CORE, &def, &def).unwrap().to_json();
    v["create_fee"] = json!(800);
    v["capacity"] = json!([10, 12, 14, 16, 18, 20, 22, 24, 26, 28]);
    v["prestige_need"][8] = json!(200_000);
    v["xu_per_merit"] = json!(500);
    let next = patched(&def, &def, &Patch::from_json(CLAN_CORE, &v).unwrap()).unwrap();
    let r = &next.clan_core;
    assert_eq!((r.create_fee, r.capacity(1), r.capacity(10)), (800, 10, 28));
    assert_eq!(r.next_level(9), Some((200_000, 1_500_000)));
    assert_eq!(r.xu_per_merit, 500);
    assert_eq!(
        Patch::current(CLAN_CORE, &reset(&next, &def, CLAN_CORE).unwrap(), &def),
        Patch::current(CLAN_CORE, &def, &def)
    );

    let mut bad = Patch::current(CLAN_CORE, &def, &def).unwrap().to_json();
    bad["capacity"] = json!([20, 25, 30, 35, 30, 45, 50, 55, 60, 65]);
    bad["prestige_need"] = json!([0, 4000, 9500, 18000, 29500, 45000, 65000, 90000, 120000]);
    bad["upkeep"] = json!([0, 10000]);
    bad["xu_per_merit"] = json!(0);
    bad["create_level"] = json!(def.max_level() + 1);
    bad["invite_seconds"] = json!(5);
    let e = patched(&def, &def, &Patch::from_json(CLAN_CORE, &bad).unwrap()).unwrap_err();
    for want in [
        "clan_core: capacity không được giảm dần",
        "clan_core: prestige_need ô 1 phải từ 1",
        "clan_core: upkeep cần đúng 10 số",
        "clan_core: xu_per_merit phải từ 1",
        "clan_core: create_level phải từ 1",
        "clan_core: invite_seconds phải từ 10",
    ] {
        assert!(e.iter().any(|x| x.starts_with(want)), "{want}: {e:?}");
    }
    // Ô lạ bị từ chối khi đọc.
    let mut odd = Patch::current(CLAN_CORE, &def, &def).unwrap().to_json();
    odd["max_level"] = json!(12);
    assert!(Patch::from_json(CLAN_CORE, &odd).is_err());
}

/// Quà cấu hình nhận `[mã, số lượng, false]` (món không khoá) qua bản sửa của admin; quà ai cũng nhận lại được bằng nick phụ
/// thì cảnh báo, quà phải thắng mới có (top, kết liễu Boss) thì không.
#[test]
fn unlocked_gift_items_go_through_the_patch_and_warn_where_alts_can_farm() {
    let def = cat();
    let mut v = Patch::current(WELFARE, &def, &def).unwrap().to_json();
    let with_items: Vec<usize> = (0..def.welfare.day.len())
        .filter(|&i| !def.welfare.day[i].items.is_empty())
        .collect();
    let (d, other) = (with_items[0], with_items[1]);
    let first = v["day"][d]["items"][0].clone();
    v["day"][d]["items"][0] = json!([first[0], first[1], false]);
    let next = patched(&def, &def, &Patch::from_json(WELFARE, &v).unwrap()).unwrap();
    assert!(!next.welfare.day[d].items[0].locked);
    assert!(next.welfare.day[other].items.iter().all(|r| r.locked));
    let back = Patch::current(WELFARE, &next, &def).unwrap().to_json();
    assert_eq!(
        back["day"][d]["items"][0], v["day"][d]["items"][0],
        "ghi lại giữ cờ"
    );
    assert_eq!(
        back["day"][other]["items"],
        def_json(&def)["day"][other]["items"],
        "dòng khoá giữ dạng ngắn"
    );
    assert_eq!(back["day"][other]["items"][0].as_array().unwrap().len(), 2);
    let w = warnings(WELFARE, &next, &def);
    assert_eq!(w.len(), 1, "{w:?}");
    assert!(
        w[0].starts_with(&format!("Điểm danh quà ngày {}: ", d + 1)) && w[0].contains("không khoá"),
        "{w:?}"
    );
    assert!(warnings(WELFARE, &def, &def).is_empty());

    let mut boss = def.clone();
    boss.world_bosses[0].top_reward.items = vec![crate::items::RewardItem {
        item: 7,
        qty: 1,
        locked: false,
    }];
    assert!(
        warnings(WORLD_BOSSES, &boss, &def).is_empty(),
        "quà top phải thắng mới có"
    );
    boss.world_bosses[0].tiers[0].reward.items[0].locked = false;
    let w = warnings(WORLD_BOSSES, &boss, &def);
    assert_eq!(w.len(), 1, "{w:?}");
    assert!(w[0].contains("quà tham gia"), "{w:?}");

    // Ô ngẫu nhiên của quà tham gia: món khoá hẳn và tiền không cảnh báo; món không khoá hay khoá theo % thì có.
    let mut boss = def.clone();
    let pick = |item, locked, lock_rate| crate::boss::PrizePick {
        item,
        min: 1,
        max: 1,
        weight: 1,
        locked,
        lock_rate,
    };
    let draw = |picks: Vec<crate::boss::PrizePick>| vec![crate::boss::PrizeDraw { picks }];
    boss.world_bosses[0].tiers[0].reward.random =
        draw(vec![pick(7, true, None), pick(40, false, None)]);
    assert!(warnings(WORLD_BOSSES, &boss, &def).is_empty());
    boss.world_bosses[0].top_reward.random = draw(vec![pick(7, false, None)]);
    assert!(
        warnings(WORLD_BOSSES, &boss, &def).is_empty(),
        "ô ngẫu nhiên của quà top: phải thắng mới có"
    );
    for loose in [pick(7, false, None), pick(7, true, Some(5_000))] {
        boss.world_bosses[0].tiers[0].reward.random = draw(vec![pick(8, true, None), loose]);
        let w = warnings(WORLD_BOSSES, &boss, &def);
        assert_eq!(w.len(), 1, "{w:?}");
        assert!(
            w[0].contains("quà tham gia") && w[0].contains(&def.item_name(7)),
            "{w:?}"
        );
    }
}

fn def_json(def: &Catalog) -> serde_json::Value {
    Patch::current(WELFARE, def, def).unwrap().to_json()
}
