use super::*;

#[test]
fn map_packet_carries_the_layout_of_its_map() {
    let cat = Catalog::builtin();
    let layouts = Layouts::builtin();
    let c = Character {
        map: 1,
        x: 200,
        y: 400,
        ..Default::default()
    };
    let map = client::map(&map_body(&cat, &layouts, &c)).unwrap();
    assert_eq!((map.id, map.x, map.y), (1, 200, 400));
    let layout = map
        .layout
        .expect("bản đồ 1 dùng lưới M1 (data/maps/maps.toml)");
    assert_eq!(&layout, layouts.get(1).unwrap());
    assert_eq!(
        (
            layout.tileset,
            layout.far,
            layout.near,
            layout.rows,
            layout.cols
        ),
        (1, 10019, 10020, 23, 156)
    );
}

#[test]
fn a_map_without_layout_says_so() {
    let cat = Catalog::builtin();
    let c = Character {
        map: 2,
        ..Default::default()
    };
    let body = map_body(&cat, &Layouts::default(), &c);
    assert_eq!(body.last(), Some(&0));
    assert_eq!(client::map(&body).unwrap().layout, None);
}

#[test]
fn layout_is_written_after_its_header() {
    let layout = MapLayout {
        tileset: 1,
        far: 10019,
        near: 10020,
        rows: 1,
        cols: 2,
        tiles: vec![7, 0],
        types: vec![27, 15],
        extra: vec![1, 1],
    };
    let bytes = write_layout(Writer::new(), &layout).into_bytes();
    assert_eq!(
        bytes,
        [0, 1, 0x27, 0x23, 0x27, 0x24, 0, 1, 0, 2, 7, 0, 27, 15, 1, 1]
    );
}

#[test]
fn layout_frame_limit_is_the_protocols() {
    assert_eq!(game_core::layout::MAX_FRAME, game_protocol::MAX_FRAME);
}

#[test]
fn npcs_and_portals_are_sent_at_their_feet() {
    // Hương Lão Trần Bá: bản ghi s2c/11 của game gốc là ô (336, 576); game gốc vẽ chân ở (352, 608), đứng trên bục.
    let cat = Catalog::builtin();
    let c = Character {
        map: 1,
        ..Default::default()
    };
    let map = client::map(&map_body(&cat, &Layouts::default(), &c)).unwrap();
    let npc = cat.npcs.iter().find(|n| n.id == 102).unwrap();
    assert_eq!((npc.x, npc.y), (336, 576));
    assert!(map
        .npcs
        .iter()
        .any(|(id, _, x, y)| (*id, *x, *y) == (102, 352, 608)));
    for p in cat.portals.iter().filter(|p| p.map == 1) {
        assert!(map
            .portals
            .iter()
            .any(|(id, _, x, y)| (*id, *x, *y) == (p.id, p.x + 16, p.y + 32)));
    }
}

#[test]
fn luyen_nguc_gates_are_sent_as_vortices() {
    // Game gốc (LN1, REA 04/12): năm cổng của M15 và cổng ra của M18–M24 là bản ghi loại 1 (vòng xoáy 9206); biển "Trở Về",
    // "Sơn Vi" vẫn là loại 0.
    let cat = Catalog::builtin();
    let at = |map| {
        let c = Character {
            map,
            ..Default::default()
        };
        client::map(&map_body(&cat, &Layouts::default(), &c)).unwrap()
    };
    let m15 = at(15);
    let mut vortices = m15.vortices.clone();
    vortices.sort_unstable();
    assert_eq!(
        vortices,
        [100015, 100115, 100215, 100315, 100415, 100515, 100615]
    );
    assert!(
        m15.portals.len() > vortices.len(),
        "M15 còn biển Trở Về, Sơn Vi"
    );
    for (map, exit) in [
        (18, 1718),
        (19, 1819),
        (20, 1920),
        (21, 2021),
        (22, 2122),
        (23, 2223),
        (24, 2324),
    ] {
        assert_eq!(at(map).vortices, [exit], "cổng ra của M{map}");
    }
    assert!(at(1).vortices.is_empty());
}

#[test]
fn map_graph_has_the_map_portals_in_file_order_and_the_open_region_levels() {
    let cat = Catalog::builtin();
    let (edges, levels) = client::map_graph(&map_graph_body(&cat, &on_quest(170, 80))).unwrap();
    // Chỉ cổng kind = "map": không có biển "Bản đồ" (mã 1 ở M1). Cổng ra Luyện Ngục 5, 6 (2122, 2223) mở từ 12/12 (game gốc
    // đóng) nên có cạnh về M15.
    assert!(edges.iter().all(|&(_, id, _)| id != 1));
    assert!(edges.contains(&(22, 2122, 15)) && edges.contains(&(23, 2223, 15)));
    assert_eq!(
        edges.len(),
        cat.portals.iter().filter(|p| p.kind.is_map()).count()
    );
    // Thứ tự world.toml: ba cổng đầu của M1 (Cổ Phong, Lạc Cốc, Vân Sơn).
    assert_eq!(
        &edges[..3],
        &[(1, 101001, 3), (1, 101301, 5), (1, 101501, 2)]
    );
    assert!(edges.contains(&(15, 100615, 24)), "vòng xoáy Hang Bạch Hổ");
    // Cổng thật của chuỗi 63–80: Cổ Phong ↔ Thiên Môn ↔ Mẫu Sơn, để tìm đường nhiệm vụ tới được M16, M17.
    for edge in [
        (3, 102503, 16),
        (16, 101016, 3),
        (16, 102616, 17),
        (17, 102517, 16),
    ] {
        assert!(edges.contains(&edge), "{edge:?}");
    }
    // Cấp theo Bản đồ thế giới; M16 Thiên Môn, M17 Mẫu Sơn vẽ mới, mở cấp 150, 170.
    assert!(levels.contains(&(5, 40)));
    assert!(levels.contains(&(3, 130)));
    assert!(levels.contains(&(16, 150)));
    assert!(levels.contains(&(17, 170)));
}

/// Nhân vật cấp `level` đang làm nhiệm vụ chính `quest` (đã xong mọi nhiệm vụ trước).
fn on_quest(level: u16, quest: u32) -> Player {
    Player {
        character: Character {
            level,
            ..Default::default()
        },
        quests: (1..=quest)
            .map(|id| game_core::model::QuestProgress {
                quest_id: id,
                step: 0,
                progress: 0,
                done: id < quest,
            })
            .collect(),
        ..Default::default()
    }
}

/// Người dùng 07/12: cấp 115 ở nhiệm vụ 37 (báo cáo Tướng Quân Lê Viễn, Rìa Hồng Giang) tìm đường từ Tiên Cốc đi qua
/// Nguyệt Đàm (khoá tới nhiệm vụ 46) rồi bị chặn ở cổng. MapGraph riêng từng nhân vật: bản đồ còn khoá theo nhiệm vụ có cấp
/// không ai đạt, nên BFS của client đi Cửu Phong.
#[test]
fn map_graph_marks_quest_locked_maps_unreachable_for_this_player() {
    let cat = Catalog::builtin();
    let (_, levels) = client::map_graph(&map_graph_body(&cat, &on_quest(115, 37))).unwrap();
    assert!(
        levels.contains(&(7, QUEST_LOCKED_LEVEL)),
        "Nguyệt Đàm cần nhiệm vụ 46"
    );
    assert!(levels.contains(&(10, 30)), "Cửu Phong không khoá nhiệm vụ");
    assert!(levels.contains(&(4, 20)), "Hồng Giang: nhiệm vụ 14 đã nhận");
    assert!(
        levels.contains(&(12, QUEST_LOCKED_LEVEL)),
        "Tam Khê cần nhiệm vụ 38"
    );
    let (_, levels) = client::map_graph(&map_graph_body(&cat, &on_quest(115, 46))).unwrap();
    assert!(
        levels.contains(&(7, 100)),
        "nhận nhiệm vụ 46 thì Nguyệt Đàm mở"
    );
}
