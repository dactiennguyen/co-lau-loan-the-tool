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
        .collect()
}

#[test]
fn refusal_texts_are_the_bytes_of_the_original() {
    // Phần chữ của s2c/1256 (u8 1; i32 độ dài; chữ) bắt được: captures/hb1-2026-12-02/trace2.jsonl (lời nhiệm vụ),
    // captures/mt1-2026-12-03/probe/trace.jsonl (còn lại).
    let hex = |s: &str| s.bytes().map(|b| format!("{b:02x}")).collect::<String>();
    let seen = [
        (QUEST.to_string(), "42e1baa16e2063e1baa76e20686fc3a06e207468c3a06e68206e6869e1bb876d2076e1bba5207472c6b0e1bb9b63206b68692074e1bb9b6920c491c3a279"),
        (CLOSED.to_string(), "4b68752076e1bbb163206ec3a079206869e1bb876e2074e1baa169206368c6b061206de1bb9f"),
        (BLOCKED.to_string(), "4b68c3b46e67207468e1bb832063687579e1bb836e206b68752076e1bbb163"),
        (level_text(130, "Cổ Phong"), "42e1baa16e207068e1baa36920c491e1baa1742063e1baa57020313330206de1bb9b692076c3a06f20c491c6b0e1bba3632043e1bb952050686f6e67"),
        (level_text(110, "Tân Trạch"), "42e1baa16e207068e1baa36920c491e1baa1742063e1baa57020313130206de1bb9b692076c3a06f20c491c6b0e1bba3632054c3a26e205472e1baa16368"),
        (level_text(120, "Lam Lĩnh"), "42e1baa16e207068e1baa36920c491e1baa1742063e1baa57020313230206de1bb9b692076c3a06f20c491c6b0e1bba363204c616d204cc4a96e68"),
    ];
    for (text, bytes) in seen {
        assert_eq!(hex(&text), bytes, "{text}");
    }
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
    assert_eq!(rows(&cat, &p).len(), 25);
    assert_eq!(rows(&cat, &p)[2], (130, true));
    assert_eq!(rows(&cat, &p)[15], (0, true));
}

#[test]
fn portals_refuse_like_the_original() {
    let cat = Catalog::builtin();
    // (cấp, nhiệm vụ, cổng gốc, bản đồ đứng, lời; None là sang được) từ captures (docs/app/map-travel.md).
    let level = |l, n| Some(level_text(l, n));
    let quest = Some(QUEST.to_string());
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
            Some(e) => assert_eq!(got, Err(e.clone()), "cấp {lv}, nhiệm vụ {q}, cổng {code}"),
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
        Err(QUEST.into())
    );
    let mut p = hero(146, 60, 1);
    let mut out = Outcome::default();
    assert_eq!(enter_region(&cat, &mut p, 2, &mut out), Ok(()));
    let c = &p.character;
    assert_eq!((c.map, c.x, c.y), (3, 108, 64));
    let q = p.quests.iter().find(|s| s.quest_id == 60).unwrap();
    assert!(q.step >= 1, "bước \"Đến vùng đất Cổ Phong\" xong khi vào");
}

#[test]
fn closed_regions_blocked_exits_and_world_map_signs() {
    let cat = Catalog::builtin();
    let mut p = hero(146, 62, 1);
    for row in [15, 16] {
        assert_eq!(
            enter_region(&cat, &mut p, row, &mut Outcome::default()),
            Err(CLOSED.into())
        );
    }
    assert_eq!(
        enter_region(&cat, &mut p, 25, &mut Outcome::default()),
        Err(BLOCKED.into())
    );
    // Vào Luyện Ngục 5 bằng Bản đồ thế giới được, cổng ra bị chặn.
    assert_eq!(
        enter_region(&cat, &mut p, 21, &mut Outcome::default()),
        Ok(())
    );
    assert_eq!(p.character.map, 22);
    for (code, map) in [(21, 22), (22, 23)] {
        at_portal(&cat, &mut p, portal_id(code, map));
        assert_eq!(
            use_portal(&cat, &mut p, portal_id(code, map), &mut Outcome::default()),
            Err(BLOCKED.into())
        );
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
