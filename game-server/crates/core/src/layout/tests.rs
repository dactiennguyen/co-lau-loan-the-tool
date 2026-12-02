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
