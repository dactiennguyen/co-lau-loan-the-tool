use super::*;

#[test]
fn builtin_layouts_load_and_m1_is_the_village() {
    let all = Layouts::builtin();
    assert!(!all.is_empty());
    let bytes = std::fs::read(format!("{DEFAULT_DIR}/M1.bin")).unwrap();
    let m1 = MapLayout::parse(&bytes).unwrap();
    assert_eq!(
        (m1.tileset, m1.far, m1.near, m1.rows, m1.cols),
        (1, 10019, 10020, 23, 156)
    );
    assert_eq!(m1.size(), (4992, 736));
    assert_eq!(m1.tiles.iter().max(), Some(&140));
    assert_eq!(m1.tiles[21 * 156], 7);
}

// M6 Tân Trạch chưa bắt được gói s2c/11 nên chưa có lưới.
#[test]
fn real_maps_have_layouts_of_their_size() {
    let cat = crate::data::Catalog::builtin();
    let all = Layouts::builtin();
    let mut missing = Vec::new();
    for m in &cat.maps {
        match all.get(m.id) {
            Some(l) => assert_eq!(
                l.size(),
                (m.width as u32, m.height as u32),
                "lưới của bản đồ {} {}",
                m.id,
                m.name
            ),
            None => missing.push(m.id),
        }
    }
    assert!(missing.is_empty(), "bản đồ chưa có lưới: {missing:?}");
}

#[test]
fn every_exported_layout_parses() {
    for entry in std::fs::read_dir(DEFAULT_DIR).unwrap() {
        let path = entry.unwrap().path();
        if path.extension().is_some_and(|e| e == "bin") {
            MapLayout::parse(&std::fs::read(&path).unwrap())
                .unwrap_or_else(|e| panic!("{}: {e}", path.display()));
        }
    }
}

// Đường quái ở bảng M1 của docs/app/mob-paths.md (cột L–R, ô 32 đơn vị server).
#[test]
fn mob_lanes_match_the_m1_table() {
    let all = Layouts::builtin();
    let m1 = all.get(1).unwrap();
    let lane = |col: u16, row: u16| m1.mob_lane(col * 32, (row + 1) * 32);
    assert_eq!(lane(5, 10), (2 * 32, 8 * 32), "Gà Điên (5, 10): cột 2–7");
    assert_eq!(
        lane(15, 20),
        (8 * 32, 22 * 32),
        "Gà Điên (15, 20): cột 8–21"
    );
    assert_eq!(
        lane(65, 19),
        (58 * 32, 68 * 32),
        "Kẻ Gây Rối (65, 19): cột 58–67"
    );
    assert_eq!(
        lane(84, 21),
        (81 * 32, 94 * 32),
        "Kẻ Gây Rối (84, 21): cột 81–93, qua ô thang"
    );
    assert_eq!(m1.mob_lane(100, 10), (100, 100), "hàng −1: chỉ chỗ đó");
    assert_eq!(m1.mob_lane(200 * 32, 352), (6400, 6400), "ngoài lưới");
}

#[test]
fn every_spawn_walks_a_lane_around_its_cell() {
    let cat = crate::data::Catalog::builtin();
    let all = Layouts::builtin();
    for s in &cat.spawns {
        let Some(l) = all.get(s.map) else { continue };
        let (left, right) = l.mob_lane(s.x, s.y);
        assert!(
            left <= s.x && s.x < right,
            "spawn {} ({}, {}): {:?}",
            s.id,
            s.x,
            s.y,
            (left, right)
        );
    }
}

/// NPC của M16 Thiên Môn, M17 Mẫu Sơn (chuỗi 63–80), M30 Tuyết Lĩnh (chuỗi 81–88) và M31 Hỏa Diệm Sơn (đặt tay):
/// chân (x + 16, y + 32) đứng đúng trên mặt đất của lưới, không đứng trên làn quái (lớp 3 không mở). Vẽ lại map thì kiểm
/// lại chỗ NPC trong world.toml.
#[test]
fn npcs_of_the_new_maps_stand_on_ground() {
    let cat = crate::data::Catalog::builtin();
    let all = Layouts::builtin();
    let npcs: Vec<_> = cat
        .npcs
        .iter()
        .filter(|n| matches!(n.map, 16 | 17 | 30 | 31 | 33 | 34))
        .collect();
    assert_eq!(npcs.len(), 28);
    for n in npcs {
        let l = all.get(n.map).unwrap();
        let (fx, fy) = (n.x + 16, n.y + 32);
        assert_eq!(
            crate::movement::drop_to_ground(l, fx, fy - 16),
            fy,
            "NPC {} {}: chân ({fx}, {fy}) không trên mặt đất",
            n.id,
            n.name
        );
        assert_eq!(
            l.mob_lane(fx, fy),
            (fx, fx),
            "NPC {} {}: đứng trên làn quái",
            n.id,
            n.name
        );
    }
}

/// Cổng thật Cổ Phong ↔ Thiên Môn ↔ Mẫu Sơn (đặt tay): vòng xoáy đứng như NPC (chân trên mặt đất, ngoài làn quái), biển ở
/// mép bản đồ với chân cách mặt đất nửa ô như các biển gốc (y = hàng · 32 − 16), chỗ tới nằm đúng trên mặt đất.
#[test]
fn new_portals_stand_on_ground() {
    use crate::data::PortalLook;
    use crate::movement::drop_to_ground;
    let cat = crate::data::Catalog::builtin();
    let all = Layouts::builtin();
    for id in [
        102503, 101016, 102616, 102517, 102830, 102731, 102931, 102833, 103033, 102934,
    ] {
        let p = cat.portal(id).unwrap();
        let l = all.get(p.map).unwrap();
        let fx = p.x + 16;
        match p.look {
            PortalLook::Vortex => {
                let fy = p.y + 32;
                assert_eq!(drop_to_ground(l, fx, fy - 16), fy, "cổng {id}");
                assert_eq!(l.mob_lane(fx, fy), (fx, fx), "cổng {id}: trên làn quái");
            }
            PortalLook::Sign => {
                let fy = p.y + 16;
                assert_eq!(drop_to_ground(l, fx, fy - 16), fy, "biển {id}");
                let cols = l.cols as u32;
                assert!(
                    fx as u32 / TILE <= 1 || fx as u32 / TILE >= cols - 2,
                    "biển {id} không ở mép"
                );
            }
        }
        let to = all.get(p.to_map).unwrap();
        assert_eq!(
            drop_to_ground(to, p.to_x, p.to_y - 16),
            p.to_y,
            "cổng {id}: chỗ tới"
        );
    }
}

#[test]
fn broken_files_are_refused() {
    assert!(MapLayout::parse(b"NOPE").is_err());
    let mut ok = b"CLMP\x01".to_vec();
    ok.extend([0, 1, 0, 2, 0, 3, 0, 1, 0, 2]);
    ok.extend([1, 2, 15, 15, 0, 0]);
    let layout = MapLayout::parse(&ok).unwrap();
    assert_eq!(
        (layout.rows, layout.cols, layout.tiles.clone()),
        (1, 2, vec![1, 2])
    );
    assert!(MapLayout::parse(&ok[..ok.len() - 1]).is_err(), "thiếu byte");
    let mut v2 = ok.clone();
    v2[4] = 2;
    assert!(MapLayout::parse(&v2).is_err(), "phiên bản lạ");
}

/// Quái M31 Hỏa Diệm Sơn (design/mob-art/wire.py `ZONES`, `AVOID`): mỗi loại chỉ đi trên mặt đất riêng của nó (bảng ở
/// design/map-art/ai/m31/README.md), Hỏa Môn Vệ và boss Hắc Viêm Ma trên đỉnh trước Hỏa Môn; NPC 184–188 và 2 cột mỗi bên
/// không có làn quái.
#[test]
fn m31_mobs_walk_their_own_ground_and_leave_the_npc_spots_free() {
    let cat = crate::data::Catalog::builtin();
    let all = Layouts::builtin();
    let m31 = all.get(31).unwrap();
    // (quái, hàng mặt đất, cột đầu, cột cuối)
    let zones: [(u32, u16, u16, u16); 8] = [
        (323, 22, 25, 35),
        (324, 25, 39, 55),
        (325, 21, 65, 75),
        (326, 24, 79, 94),
        (327, 20, 99, 114),
        (328, 23, 118, 131),
        (329, 5, 50, 73),
        (330, 5, 59, 72),
    ];
    let spawns: Vec<_> = cat.spawns.iter().filter(|s| s.map == 31).collect();
    assert_eq!(
        spawns.len(),
        6 * 2 + 3 + 1,
        "6 loại × 2 làn, 3 Hỏa Môn Vệ, 1 boss"
    );
    for s in spawns {
        let &(_, ground, c0, c1) = zones
            .iter()
            .find(|z| z.0 == s.mob)
            .unwrap_or_else(|| panic!("spawn {}: quái {} không thuộc M31", s.id, s.mob));
        let (left, right) = m31.mob_lane(s.x, s.y);
        assert_eq!(
            s.y,
            ground * 32,
            "spawn {}: chân trên mặt đất hàng {ground}",
            s.id
        );
        assert!(
            c0 * 32 <= left && right <= (c1 + 1) * 32,
            "spawn {} (quái {}): làn {left}–{right} ra ngoài cột {c0}–{c1}",
            s.id,
            s.mob
        );
    }
    let npcs: Vec<_> = cat.npcs.iter().filter(|n| n.map == 31).collect();
    assert_eq!(npcs.len(), 5, "NPC 184–188");
    for n in npcs {
        let (col, foot) = ((n.x + 16) / 32, n.y + 32);
        for c in col - 2..=col + 2 {
            assert_eq!(
                m31.mob_lane(c * 32, foot),
                (c * 32, c * 32),
                "NPC {} {}: cột {c} (mặt y {foot}) có làn quái",
                n.id,
                n.name
            );
        }
    }
}

/// Quái M33 Vạn Độc Trạch (design/mob-art/wire.py `ZONES`, `GUARD`, `AVOID`): mỗi loại đi trên mặt đất riêng (Độc Thiềm, Độc
/// Phong, Cổ Độc Sư mỗi làn một mặt), Nê Thủy Quái và boss Vạn Độc Xà Vương trên đỉnh trước Độc Môn; NPC 190–194 và 2 cột mỗi
/// bên không có làn quái.
#[test]
fn m33_mobs_walk_their_own_ground_and_leave_the_npc_spots_free() {
    let cat = crate::data::Catalog::builtin();
    let all = Layouts::builtin();
    let m33 = all.get(33).unwrap();
    // (quái, hàng mặt đất, cột đầu, cột cuối); một quái có thể có nhiều mặt
    let zones: [(u32, u16, u16, u16); 11] = [
        (339, 21, 25, 34),
        (339, 7, 12, 19),
        (340, 24, 37, 54),
        (341, 26, 56, 73),
        (342, 25, 96, 113),
        (343, 21, 121, 131),
        (343, 20, 115, 121),
        (344, 13, 77, 85),
        (344, 7, 89, 98),
        (345, 5, 60, 87),
        (346, 5, 69, 75),
    ];
    let spawns: Vec<_> = cat.spawns.iter().filter(|s| s.map == 33).collect();
    assert_eq!(
        spawns.len(),
        6 * 2 + 3 + 1,
        "6 loại × 2 làn, 3 Nê Thủy Quái, 1 boss"
    );
    for s in spawns {
        let (left, right) = m33.mob_lane(s.x, s.y);
        assert!(
            zones.iter().any(|&(mob, ground, c0, c1)| mob == s.mob
                && s.y == ground * 32
                && c0 * 32 <= left
                && right <= (c1 + 1) * 32),
            "spawn {} (quái {}): chân y {}, làn {left}–{right} ngoài mặt đất của nó",
            s.id,
            s.mob,
            s.y
        );
    }
    let npcs: Vec<_> = cat.npcs.iter().filter(|n| n.map == 33).collect();
    assert_eq!(npcs.len(), 5, "NPC 190–194");
    for n in npcs {
        let (col, foot) = ((n.x + 16) / 32, n.y + 32);
        for c in col - 2..=col + 2 {
            assert_eq!(
                m33.mob_lane(c * 32, foot),
                (c * 32, c * 32),
                "NPC {} {}: cột {c} (mặt y {foot}) có làn quái",
                n.id,
                n.name
            );
        }
    }
}

/// Quái M34 Bích Hải Đảo (design/mob-art/wire.py `ZONES`, `GUARD`, `AVOID`): mỗi loại đi trên mặt đất riêng (Cá Nóc Gai, Sa
/// Ngư Đao Khách mỗi làn một mặt), Dạ Xoa Long Cung và boss Ngư Long Vương trên đỉnh trước cổng Long Cung; NPC 195–199 và 2
/// cột mỗi bên không có làn quái.
#[test]
fn m34_mobs_walk_their_own_ground_and_leave_the_npc_spots_free() {
    let cat = crate::data::Catalog::builtin();
    let all = Layouts::builtin();
    let m34 = all.get(34).unwrap();
    // (quái, hàng mặt đất, cột đầu, cột cuối); một quái có thể có nhiều mặt
    let zones: [(u32, u16, u16, u16); 10] = [
        (349, 22, 19, 35),
        (350, 21, 60, 70),
        (351, 25, 80, 95),
        (352, 24, 120, 131),
        (353, 12, 79, 86),
        (353, 16, 83, 88),
        (354, 13, 111, 116),
        (354, 19, 127, 135),
        (355, 5, 60, 87),
        (356, 5, 69, 75),
    ];
    let spawns: Vec<_> = cat.spawns.iter().filter(|s| s.map == 34).collect();
    assert_eq!(
        spawns.len(),
        6 * 2 + 3 + 1,
        "6 loại × 2 làn, 3 Dạ Xoa Long Cung, 1 boss"
    );
    for s in spawns {
        let (left, right) = m34.mob_lane(s.x, s.y);
        assert!(
            zones.iter().any(|&(mob, ground, c0, c1)| mob == s.mob
                && s.y == ground * 32
                && c0 * 32 <= left
                && right <= (c1 + 1) * 32),
            "spawn {} (quái {}): chân y {}, làn {left}–{right} ngoài mặt đất của nó",
            s.id,
            s.mob,
            s.y
        );
    }
    let npcs: Vec<_> = cat.npcs.iter().filter(|n| n.map == 34).collect();
    assert_eq!(npcs.len(), 5, "NPC 195–199");
    for n in npcs {
        let (col, foot) = ((n.x + 16) / 32, n.y + 32);
        for c in col - 2..=col + 2 {
            assert_eq!(
                m34.mob_lane(c * 32, foot),
                (c * 32, c * 32),
                "NPC {} {}: cột {c} (mặt y {foot}) có làn quái",
                n.id,
                n.name
            );
        }
    }
}
