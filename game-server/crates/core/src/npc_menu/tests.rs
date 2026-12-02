use super::*;

/// Pháp sư của `world.toml`, rút gọn: lời gốc giữ ở menu con, Chế tạo trang bị có lời riêng.
fn wizard() -> NpcDef {
    toml::from_str(
        r#"
id = 161
name = "Pháp sư"
map = 1
x = 712
y = 512
text = "Cậu muốn ta giúp việc gì."
[[menu]]
label = "Nâng cấp"
[[menu.menu]]
label = "Nâng cấp [Thường]"
[[menu.menu]]
label = "Nâng cấp [Cẩn thận]"
[[menu]]
label = "Tách đá"
[[menu]]
label = "Chế tạo"
[[menu.menu]]
label = "Chế tạo cánh"
[[menu.menu]]
label = "Chế tạo trang bị"
text = "Cậu muốn chế tạo món gì?"
[[menu.menu.menu]]
label = "Nón"
[[menu.menu.menu]]
label = "Nhẫn\n[Xu]"
"#,
    )
    .unwrap()
}

fn open(path: &[u8]) -> Open {
    Open {
        npc: 161,
        path: Some(path.to_vec()),
    }
}

#[test]
fn root_has_the_npc_text_and_one_button_per_row() {
    let (text, rows) = root(&wizard());
    assert_eq!(text, "Cậu muốn ta giúp việc gì.");
    assert_eq!(
        rows,
        [
            (0, "Nâng cấp".to_string()),
            (1, "Tách đá".to_string()),
            (2, "Chế tạo".to_string())
        ]
    );
}

#[test]
fn an_npc_without_menu_says_hello_with_ok() {
    let npc: NpcDef =
        toml::from_str("id = 111\nname = \"Vệ Binh\"\nmap = 1\nx = 1\ny = 1").unwrap();
    assert_eq!(root(&npc), ("Xin chào".to_string(), ok()));
    assert_eq!(
        pick(
            &npc,
            &Open {
                npc: 111,
                path: Some(vec![])
            },
            0
        ),
        Some(Picked::Close)
    );
    assert_eq!(
        pick(
            &npc,
            &Open {
                npc: 111,
                path: Some(vec![])
            },
            1
        ),
        None
    );
}

#[test]
fn a_submenu_keeps_the_parent_text_unless_it_has_its_own() {
    let npc = wizard();
    assert_eq!(
        pick(&npc, &open(&[]), 0),
        Some(Picked::Menu {
            path: vec![0],
            text: "Cậu muốn ta giúp việc gì.".into(),
            rows: vec![
                (0, "Nâng cấp [Thường]".into()),
                (1, "Nâng cấp [Cẩn thận]".into())
            ],
        })
    );
    assert_eq!(
        pick(&npc, &open(&[2]), 1),
        Some(Picked::Menu {
            path: vec![2, 1],
            text: "Cậu muốn chế tạo món gì?".into(),
            rows: vec![(0, "Nón".into()), (1, "Nhẫn\n[Xu]".into())],
        })
    );
}

#[test]
fn a_leaf_is_unavailable_without_line_breaks() {
    let npc = wizard();
    assert_eq!(
        pick(&npc, &open(&[]), 1),
        Some(Picked::Unavailable("Tách đá".into()))
    );
    assert_eq!(
        pick(&npc, &open(&[2, 1]), 1),
        Some(Picked::Unavailable("Nhẫn [Xu]".into()))
    );
    assert_eq!(
        unavailable_notice("Tách đá"),
        "Tách đá: chức năng này chưa mở."
    );
}

#[test]
fn a_row_outside_the_open_menu_is_ignored() {
    let npc = wizard();
    assert_eq!(pick(&npc, &open(&[]), 3), None);
    assert_eq!(pick(&npc, &open(&[0]), 2), None);
    // Đường đi cũ không còn đúng (admin sửa menu): bỏ qua.
    assert_eq!(pick(&npc, &open(&[1]), 0), None);
    assert_eq!(pick(&npc, &open(&[9]), 0), None);
}

#[test]
fn a_quest_line_has_only_ok() {
    let npc = wizard();
    let quest = Open {
        npc: 161,
        path: None,
    };
    assert_eq!(pick(&npc, &quest, 0), Some(Picked::Close));
    assert_eq!(pick(&npc, &quest, 1), None);
}

#[test]
fn menus_are_checked() {
    let mut npc = wizard();
    npc.menu[0].label = " ".into();
    npc.menu[2].menu[1].menu[0].menu = vec![MenuRow {
        label: "Sâu".into(),
        text: None,
        menu: vec![MenuRow {
            label: "Sâu hơn".into(),
            text: None,
            menu: vec![],
        }],
    }];
    let mut cat = crate::data::Catalog::sample();
    cat.npcs[0].text = "a".repeat(crate::data::TEXT_MAX + 1);
    cat.npcs[0].menu = npc.menu;
    let problems = cat.problems();
    let id = cat.npcs[0].id;
    for want in [
        format!("NPC {id}: text dài"),
        format!("NPC {id}, nút 0: chữ trên nút trống"),
        format!("NPC {id}, nút 2, nút 1, nút 0, nút 0: menu quá 4 tầng"),
    ] {
        assert!(
            problems.iter().any(|p| p.starts_with(&want)),
            "thiếu {want:?} trong {problems:?}"
        );
    }
}
