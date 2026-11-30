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
