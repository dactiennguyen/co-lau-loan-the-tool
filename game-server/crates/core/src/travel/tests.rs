use super::*;
use crate::data::{Catalog, Step};
use crate::model::{Character, Player, QuestProgress};

/// Nhân vật cấp `level` đang làm nhiệm vụ chính `quest` (đã xong mọi nhiệm vụ trước), đứng ở `map`.
fn hero(level: u16, quest: u32, map: u16) -> Player {
    Player {
        character: Character {
            id: 1,
            name: "Thử".into(),
            level,
            map,
            x: 100,
            y: 100,
            ..Default::default()
        },
        quests: (1..=quest)
            .map(|id| QuestProgress {
                quest_id: id,
                step: 0,
                progress: 0,
                done: id < quest,
            })
            .collect(),
        ..Default::default()
    }
}

fn at_portal(cat: &Catalog, p: &mut Player, id: u32) {
    let portal = cat
        .portal(id)
        .unwrap_or_else(|| panic!("không có cổng {id}"));
    p.character.map = portal.map;
    (p.character.x, p.character.y) = portal.feet();
}

/// Mã server của cổng gốc `code` trên bản đồ `map` (tools/world-from-data.py).
fn portal_id(code: u32, map: u16) -> u32 {
    code * 100 + map as u32
}

fn locked_maps(cat: &Catalog, p: &Player) -> Vec<u16> {
    rows(cat, p)
        .iter()
        .enumerate()
        .filter(|(_, &(_, locked))| locked)
        .map(|(row, _)| row as u16 + 1)
        .filter(|&map| map <= 25) // gói "M99" của game gốc chỉ có 25 dòng; M26–M31 kiểm riêng
        .collect()
}

#[test]
fn level_refusals_name_the_maps_of_world_toml() {
    // Byte của lời từ chối so với s2c/1256 bắt được: crates/i18n (movement_refusals_are_the_bytes_of_the_original).
    // Tên trong lời cấp là tên bản đồ của world.toml.
    let cat = Catalog::builtin();
    for (map, name) in [
        (3, "Cổ Phong"),
        (5, "Lạc Cốc"),
        (6, "Tân Trạch"),
        (7, "Nguyệt Đàm"),
        (9, "Lam Lĩnh"),
    ] {
        assert_eq!(cat.map_name(map), name);
    }
}

#[test]
fn world_map_locks_match_every_captured_m99_packet() {
    // (cấp, nhiệm vụ chính, bản đồ khoá trong s2c/11 "M99") của mọi gói đã bắt (docs/app/map-travel.md).
    let cat = Catalog::builtin();
    let seen: [(u16, u32, &[u16]); 8] = [
        (79, 25, &[3, 6, 7, 8, 9, 11, 12, 13, 14, 16, 17]), // B6 symap
        (146, 59, &[3, 16, 17]),                            // HB1 hoangbt
        (98, 35, &[3, 6, 7, 9, 12, 14, 16, 17]),            // MP1 manina3
        (98, 42, &[3, 6, 7, 9, 16, 17]),                    // MP3 tiheo1
        (110, 49, &[3, 6, 9, 16, 17]),                      // 23/11 wangot
        (105, 49, &[3, 6, 9, 16, 17]),                      // MT1 Tiheo2
        (99, 42, &[3, 6, 7, 9, 16, 17]),                    // v111
        (
            2,
            2,
            &[
                2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20, 21, 22, 23, 24,
                25,
            ],
        ), // MT1 phamnguyen
    ];
    for (level, quest, locked) in seen {
        let p = hero(level, quest, 1);
        assert_eq!(
            locked_maps(&cat, &p),
            locked,
            "cấp {level}, nhiệm vụ {quest}"
        );
    }
    let p = hero(146, 59, 1);
    // + M26–M29 đóng giữ chỗ, M30, M31 (ô thêm 10/12), M32 đóng giữ chỗ, M33, M34 (ô thêm 30/12)
    assert_eq!(rows(&cat, &p).len(), 34);
    assert_eq!(
        rows(&cat, &p)[25..],
        [
            (0, true),
            (0, true),
            (0, true),
            (0, true),
            (190, true),
            (210, true),
            (0, true),
            (230, true),
            (250, true)
        ]
    );
    // Cấp 210 chưa nhận nhiệm vụ 81: M30 khoá theo nhiệm vụ, M31 chưa có mốc nhiệm vụ.
    assert_eq!(
        rows(&cat, &hero(210, 0, 1))[29..31],
        [(190, true), (210, false)]
    );
    assert_eq!(
        rows(&cat, &hero(210, 81, 1))[29..31],
        [(190, false), (210, false)]
    );
    // M33 Vạn Độc Trạch khoá tới cấp 230 và nhiệm vụ 97 như M30.
    assert_eq!(rows(&cat, &hero(230, 96, 1))[32], (230, true));
    assert_eq!(rows(&cat, &hero(230, 97, 1))[32], (230, false));
    // M34 Bích Hải Đảo khoá tới cấp 250 và nhiệm vụ 105 như M33.
    assert_eq!(rows(&cat, &hero(250, 104, 1))[33], (250, true));
    assert_eq!(rows(&cat, &hero(250, 105, 1))[33], (250, false));
    assert_eq!(rows(&cat, &p)[2], (130, true));
    assert_eq!(rows(&cat, &p)[15], (150, true)); // M16 Thiên Môn: bản làm lại mở cấp 150 (game gốc 0, khoá)
    assert_eq!(rows(&cat, &p)[16], (170, true)); // M17 Mẫu Sơn: bản làm lại mở cấp 170
}

#[test]
fn portals_refuse_like_the_original() {
    let cat = Catalog::builtin();
    // (cấp, nhiệm vụ, cổng gốc, bản đồ đứng, lời; None là sang được) từ captures (docs/app/map-travel.md).
    let level = |level, map: &str| {
        Some(TravelError::Level {
            level,
            map: map.to_string(),
        })
    };
    let quest = Some(TravelError::Quest);
    let cases = [
        (79, 25, 1011, 10, quest.clone()),        // B6: Bạch Nham
        (79, 25, 1012, 10, quest.clone()),        // B6: Phong Nguyên
        (79, 25, 1021, 10, quest.clone()),        // B6: Tiên Cốc
        (79, 25, 1022, 10, level(80, "Tam Khê")), // S3: cấp trước nhiệm vụ
        (79, 25, 1020, 4, None),                  // B6: Cửu Phong
        (98, 35, 1021, 10, None),                 // MP1: Tiên Cốc
        (98, 35, 1022, 13, quest.clone()),        // MP1: Tam Khê
        (98, 35, 1023, 13, quest.clone()),        // MP1: Huyền Hồ
        (98, 35, 1018, 11, level(100, "Nguyệt Đàm")),
        (100, 35, 1018, 11, quest.clone()),          // MP2
        (110, 49, 1017, 5, quest.clone()),           // 23/11 wangot: Tân Trạch
        (105, 49, 1017, 5, level(110, "Tân Trạch")), // MT1 Tiheo2
        (105, 49, 1019, 8, level(120, "Lam Lĩnh")),
        (105, 49, 1018, 4, None),
        (2, 2, 1010, 1, level(130, "Cổ Phong")), // MT1 phamnguyen
        (146, 59, 1019, 8, None),
    ];
    for (lv, q, code, map, want) in cases {
        let mut p = hero(lv, q, map);
        at_portal(&cat, &mut p, portal_id(code, map));
        let got = use_portal(&cat, &mut p, portal_id(code, map), &mut Outcome::default());
        match &want {
            Some(e) => assert_eq!(
                got,
                Err(e.clone().into()),
                "cấp {lv}, nhiệm vụ {q}, cổng {code}"
            ),
            None => assert_eq!(
                got,
                Ok(Passage::Moved),
                "cấp {lv}, nhiệm vụ {q}, cổng {code}"
            ),
        }
    }
}

#[test]
fn quest_60_opens_ko_phong_and_its_first_step_is_done_on_arrival() {
    let cat = Catalog::builtin();
    let mut p = hero(146, 59, 1);
    assert_eq!(
        enter_region(&cat, &mut p, 2, &mut Outcome::default()),
        Err(TravelError::Quest.into())
    );
    let mut p = hero(146, 60, 1);
    let mut out = Outcome::default();
    assert_eq!(enter_region(&cat, &mut p, 2, &mut out), Ok(()));
    let c = &p.character;
    assert_eq!((c.map, c.x, c.y), (3, 108, 64));
    let q = p.quests.iter().find(|s| s.quest_id == 60).unwrap();
    assert!(q.step >= 1, "bước \"Đến vùng đất Cổ Phong\" xong khi vào");
}

/// Cổng thật của chuỗi 63–80 (bản làm lại): Cổ Phong → Thiên Môn khoá tới khi nhận nhiệm vụ 67, Thiên Môn → Mẫu Sơn tới
/// khi nhận 74, như dòng Bản đồ thế giới của bản đồ đến; cấp kiểm trước. Cổng về thì mở.
#[test]
fn the_new_gates_to_thien_mon_and_mau_son_are_quest_locked() {
    let cat = Catalog::builtin();
    let go = |p: &mut Player, id: u32| {
        at_portal(&cat, p, id);
        use_portal(&cat, p, id, &mut Outcome::default())
    };
    let thien_mon = portal_id(1025, 3);
    let mau_son = portal_id(1026, 16);
    assert_eq!(
        go(&mut hero(149, 67, 3), thien_mon),
        Err(TravelError::Level {
            level: 150,
            map: "Thiên Môn".into()
        }
        .into())
    );
    assert_eq!(
        go(&mut hero(150, 66, 3), thien_mon),
        Err(TravelError::Quest.into())
    );
    let mut p = hero(150, 67, 3);
    assert_eq!(go(&mut p, thien_mon), Ok(Passage::Moved));
    assert_eq!(
        (p.character.map, p.character.x, p.character.y),
        (16, 176, 832)
    );
    assert_eq!(go(&mut p, portal_id(1010, 16)), Ok(Passage::Moved));
    assert_eq!(p.character.map, 3);

    assert_eq!(
        go(&mut hero(170, 73, 16), mau_son),
        Err(TravelError::Quest.into())
    );
    let mut p = hero(170, 74, 16);
    assert_eq!(go(&mut p, mau_son), Ok(Passage::Moved));
    assert_eq!(
        (p.character.map, p.character.x, p.character.y),
        (17, 144, 832)
    );
    assert_eq!(go(&mut p, portal_id(1025, 17)), Ok(Passage::Moved));
    assert_eq!(
        (p.character.map, p.character.x, p.character.y),
        (16, 4336, 192)
    );
    // Mẫu Sơn → Tuyết Lĩnh: cấp 190 và nhiệm vụ 81 "Hơi Lạnh Phương Bắc" (project đặt, như M16, M17).
    let tuyet_linh = portal_id(1027, 17);
    assert_eq!(
        go(&mut hero(189, 81, 17), tuyet_linh),
        Err(TravelError::Level {
            level: 190,
            map: "Tuyết Lĩnh".into()
        }
        .into())
    );
    assert_eq!(
        go(&mut hero(195, 80, 17), tuyet_linh),
        Err(TravelError::Quest.into())
    );
    let mut p = hero(195, 81, 17);
    assert_eq!(go(&mut p, tuyet_linh), Ok(Passage::Moved));
    assert_eq!(p.character.map, 30);
}

/// Hỏa Diệm Sơn (M31) cấp 210: cổng xoáy từ Tuyết Lĩnh và ô trên Bản đồ thế giới đều chặn người dưới 210, kể cả khi đã xong
/// cả chuỗi nhiệm vụ (nhân vật cấp 151, 209).
#[test]
fn hoa_diem_son_needs_level_210_by_every_way() {
    let cat = Catalog::builtin();
    let hoa_diem_son = portal_id(1028, 30);
    for level in [151, 209] {
        let mut p = hero(level, 88, 30);
        at_portal(&cat, &mut p, hoa_diem_son);
        let refused: Result<Passage, GameError> = Err(TravelError::Level {
            level: 210,
            map: "Hỏa Diệm Sơn".into(),
        }
        .into());
        assert_eq!(
            use_portal(&cat, &mut p, hoa_diem_son, &mut Outcome::default()),
            refused
        );
        assert_eq!(
            enter_region(&cat, &mut p, 30, &mut Outcome::default()),
            Err(TravelError::Level {
                level: 210,
                map: "Hỏa Diệm Sơn".into()
            }
            .into())
        );
        assert!(row_locked(&cat, &p, 30));
        assert_eq!(p.character.map, 30);
    }
    let mut p = hero(210, 88, 30);
    at_portal(&cat, &mut p, hoa_diem_son);
    assert_eq!(
        use_portal(&cat, &mut p, hoa_diem_son, &mut Outcome::default()),
        Ok(Passage::Moved)
    );
    assert_eq!(p.character.map, 31);
}

#[test]
fn closed_regions_blocked_exits_and_world_map_signs() {
    let cat = Catalog::builtin();
    let mut p = hero(146, 62, 1);
    // M17 Mẫu Sơn: game gốc chưa mở, bản làm lại mở cấp 170.
    assert_eq!(
        enter_region(&cat, &mut p, 16, &mut Outcome::default()),
        Err(TravelError::Level {
            level: 170,
            map: "Mẫu Sơn".into()
        }
        .into())
    );
    // M16 Thiên Môn: game gốc chưa mở, bản làm lại mở cấp 150.
    assert_eq!(
        enter_region(&cat, &mut p, 15, &mut Outcome::default()),
        Err(TravelError::Level {
            level: 150,
            map: "Thiên Môn".into()
        }
        .into())
    );
    // Đủ cấp mà chưa nhận nhiệm vụ mốc (67 "Cổng Trời", 74 "Sương Mù Mẫu Sơn" của chuỗi 63–80): khoá theo nhiệm vụ.
    let mut early = hero(170, 66, 1);
    for row in [15, 16] {
        assert_eq!(
            enter_region(&cat, &mut early, row, &mut Outcome::default()),
            Err(TravelError::Quest.into())
        );
    }
    let mut high = hero(150, 67, 1);
    assert_eq!(
        enter_region(&cat, &mut high, 15, &mut Outcome::default()),
        Ok(())
    );
    assert_eq!(high.character.map, 16);
    let mut top = hero(170, 73, 1);
    assert_eq!(
        enter_region(&cat, &mut top, 16, &mut Outcome::default()),
        Err(TravelError::Quest.into())
    );
    let mut top = hero(170, 74, 1);
    assert_eq!(
        enter_region(&cat, &mut top, 16, &mut Outcome::default()),
        Ok(())
    );
    assert_eq!(top.character.map, 17);
    // Dòng 25–28 (M26–M29, vào bằng NPC) và 31 (M32 Chiến Trường Tranh Bá) đóng giữ chỗ; sau dòng cuối (M34 dòng 33) là
    // không có dòng.
    for row in [25, 26, 27, 28, 31] {
        assert_eq!(
            enter_region(&cat, &mut p, row, &mut Outcome::default()),
            Err(TravelError::Closed.into())
        );
    }
    assert_eq!(
        enter_region(&cat, &mut p, 34, &mut Outcome::default()),
        Err(TravelError::Blocked.into())
    );
    // M30 Tuyết Lĩnh dòng 29 (cấp 190, mốc nhiệm vụ 81), M31 Hỏa Diệm Sơn dòng 30 (cấp 210): ô thêm 10/12, cấp như cổng xoáy.
    let mut snow = hero(189, 81, 1);
    assert_eq!(
        enter_region(&cat, &mut snow, 29, &mut Outcome::default()),
        Err(TravelError::Level {
            level: 190,
            map: "Tuyết Lĩnh".into()
        }
        .into())
    );
    snow.character.level = 209;
    assert_eq!(
        enter_region(&cat, &mut snow, 29, &mut Outcome::default()),
        Ok(())
    );
    assert_eq!(
        (snow.character.map, current_row(&cat, &snow)),
        (30, Some(29))
    );
    assert_eq!(
        enter_region(&cat, &mut snow, 30, &mut Outcome::default()),
        Err(TravelError::Level {
            level: 210,
            map: "Hỏa Diệm Sơn".into()
        }
        .into())
    );
    snow.character.level = 210;
    assert_eq!(
        enter_region(&cat, &mut snow, 30, &mut Outcome::default()),
        Ok(())
    );
    assert_eq!(
        (snow.character.map, current_row(&cat, &snow)),
        (31, Some(30))
    );
    // M33 Vạn Độc Trạch dòng 32: cấp 230 như cổng M31 → M33, mốc nhiệm vụ 97.
    let mut swamp = hero(229, 97, 1);
    assert_eq!(
        enter_region(&cat, &mut swamp, 32, &mut Outcome::default()),
        Err(TravelError::Level {
            level: 230,
            map: "Vạn Độc Trạch".into()
        }
        .into())
    );
    let mut early = hero(230, 96, 1);
    assert_eq!(
        enter_region(&cat, &mut early, 32, &mut Outcome::default()),
        Err(TravelError::Quest.into())
    );
    swamp.character.level = 230;
    assert_eq!(
        enter_region(&cat, &mut swamp, 32, &mut Outcome::default()),
        Ok(())
    );
    assert_eq!(
        (swamp.character.map, current_row(&cat, &swamp)),
        (33, Some(32))
    );
    // M34 Bích Hải Đảo dòng 33: cấp 250 như cổng M33 → M34, mốc nhiệm vụ 105.
    let mut coast = hero(249, 105, 1);
    assert_eq!(
        enter_region(&cat, &mut coast, 33, &mut Outcome::default()),
        Err(TravelError::Level {
            level: 250,
            map: "Bích Hải Đảo".into()
        }
        .into())
    );
    let mut early = hero(250, 104, 1);
    assert_eq!(
        enter_region(&cat, &mut early, 33, &mut Outcome::default()),
        Err(TravelError::Quest.into())
    );
    coast.character.level = 250;
    assert_eq!(
        enter_region(&cat, &mut coast, 33, &mut Outcome::default()),
        Ok(())
    );
    assert_eq!(
        (coast.character.map, current_row(&cat, &coast)),
        (34, Some(33))
    );
    // Vào Luyện Ngục 5 bằng Bản đồ thế giới được. Cổng ra của Luyện Ngục 5, 6 game gốc chặn; bản làm lại mở về
    // Cổng Luyện Ngục M15 (12/12, docs/rules/luyen-nguc.md#tầng-5-6).
    assert_eq!(
        enter_region(&cat, &mut p, 21, &mut Outcome::default()),
        Ok(())
    );
    assert_eq!(p.character.map, 22);
    for (code, map) in [(21, 22), (22, 23)] {
        p.character.map = map;
        at_portal(&cat, &mut p, portal_id(code, map));
        assert_eq!(
            use_portal(&cat, &mut p, portal_id(code, map), &mut Outcome::default()),
            Ok(Passage::Moved)
        );
        assert_eq!(p.character.map, 15, "cổng {code} của M{map}");
    }
    // Biển "Bản đồ", "Trở Về", "Sơn Vi": không đổi chỗ, mở Bản đồ thế giới; người cấp 2 cũng dùng được.
    let mut p = hero(2, 2, 1);
    for (code, map) in [(0, 1), (14, 15), (1008, 15), (2, 3)] {
        at_portal(&cat, &mut p, portal_id(code, map));
        let before = p.clone();
        assert_eq!(
            use_portal(&cat, &mut p, portal_id(code, map), &mut Outcome::default()),
            Ok(Passage::WorldMap)
        );
        assert_eq!(p, before);
    }
    // Đứng xa biển thì như mọi cổng.
    p.character.map = 1;
    (p.character.x, p.character.y) = (2000, 400);
    assert!(use_portal(&cat, &mut p, 1, &mut Outcome::default()).is_err());
}

#[test]
fn current_row_and_reentering_the_same_map() {
    let cat = Catalog::builtin();
    let mut p = hero(60, 30, 13);
    assert_eq!(current_row(&cat, &p), Some(12));
    assert_eq!(
        enter_region(&cat, &mut p, 12, &mut Outcome::default()),
        Ok(())
    );
    assert_eq!((p.character.map, p.character.x), (13, 108));
    let mut sample = hero(50, 30, 1);
    sample.character.map = 1;
    assert_eq!(current_row(&Catalog::sample(), &sample), None);
    assert_eq!(rows(&Catalog::sample(), &sample), []);
}

/// Khoá theo nhiệm vụ không được chặn chính cốt truyện: lúc nhận mỗi nhiệm vụ, mọi NPC, quái, bản đồ mà bước của nó cần đều
/// có ít nhất một bản đồ vào được (cấp đủ, chỉ xét nhiệm vụ).
#[test]
fn quest_locks_never_block_the_main_story() {
    let cat = Catalog::builtin();
    for q in &cat.quests {
        let p = hero(cat.max_level(), q.id, 1);
        let open = |map: u16| refusal(&cat, &p, map, 0).is_none();
        let spawn_maps = |mob: u32| -> Vec<u16> {
            cat.spawns
                .iter()
                .filter(|s| s.mob == mob)
                .map(|s| s.map)
                .collect()
        };
        for (i, step) in q.steps.iter().enumerate() {
            let maps: Vec<u16> = match step {
                Step::Talk { npc, .. } | Step::Give { npc, .. } | Step::Duel { npc, .. } => {
                    vec![cat.npc(*npc).unwrap().map]
                }
                Step::Kill { mob, .. } | Step::Damage { mob, .. } => spawn_maps(*mob),
                Step::Reach { map, .. } => vec![*map],
                _ => continue,
            };
            if maps.is_empty() {
                continue; // quái chưa có chỗ đứng (kiểm ở dữ liệu nhiệm vụ)
            }
            assert!(
                maps.iter().any(|&m| open(m)),
                "nhiệm vụ {} bước {i}: bản đồ {maps:?} đều khoá",
                q.id
            );
        }
    }
}
