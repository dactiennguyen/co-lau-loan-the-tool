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
    Open::at(161, Some(path.to_vec()))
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
        pick(&npc, &Open::at(111, Some(vec![])), 0),
        Some(Picked::Close)
    );
    assert_eq!(pick(&npc, &Open::at(111, Some(vec![])), 1), None);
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
        crate::action::CommonNotice::Unavailable {
            label: "Tách đá".into()
        }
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
    let quest = Open::at(161, None);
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

#[test]
fn the_stash_row_of_ngoc_nga_opens_the_stash() {
    let cat = crate::data::Catalog::builtin();
    let npc = cat.npc(104).unwrap();
    let labels: Vec<&str> = npc.menu.iter().map(|r| r.label.as_str()).collect();
    assert_eq!(labels, ["Chợ trời", "Bán\nvật phẩm", "Đang bán", "Kho đồ"]);
    assert_eq!(
        choose(&cat, npc, &Open::at(104, Some(vec![])), 3),
        Some(Picked::Action(Action::Stash))
    );
}

#[test]
fn elder_rows_are_routed_to_the_server() {
    let cat = crate::data::Catalog::builtin();
    let elder = cat.npc(102).unwrap();
    let root = Open::at(102, Some(vec![]));
    let labels: Vec<&str> = elder.menu.iter().map(|r| r.label.as_str()).collect();
    assert_eq!(
        labels,
        [
            "Mã quà tặng",
            "Đổi Ken",
            "Nhiệm vụ hàng ngày",
            "Điểm năng động"
        ]
    );
    assert_eq!(
        choose(&cat, elder, &root, 1),
        Some(Picked::Action(Action::Luong))
    );
    assert_eq!(
        choose(&cat, elder, &root, 3),
        Some(Picked::Action(Action::Activity))
    );
    // Mã quà tặng mở tab Giftcode (s2c/1224 của game gốc); Nhiệm vụ hàng ngày là menu con server dựng.
    assert_eq!(
        choose(&cat, elder, &root, 0),
        Some(Picked::Action(Action::GiftCode))
    );
    assert_eq!(
        choose(&cat, elder, &root, 2),
        Some(Picked::Action(Action::Daily))
    );
    assert_eq!(choose(&cat, elder, &root, 4), None);
    // Cùng chữ ở NPC khác, hay tắt trong cấu hình: không định tuyến. Mã quà tặng không cần NPC nên NPC nào cũng mở.
    assert_eq!(action(&cat, 106, "Đổi Ken"), None);
    assert_eq!(action(&cat, 106, "Nhiệm vụ hàng ngày"), None);
    assert_eq!(action(&cat, 106, "Mã quà tặng"), Some(Action::GiftCode));
    let mut off = cat.clone();
    off.activity.npc = 0;
    off.luong_exchange.npc = 0;
    off.daily.npc = 0;
    assert_eq!(
        choose(&off, off.npc(102).unwrap(), &root, 3),
        Some(Picked::Unavailable("Điểm năng động".into()))
    );
    assert_eq!(
        choose(&off, off.npc(102).unwrap(), &root, 2),
        Some(Picked::Unavailable("Nhiệm vụ hàng ngày".into()))
    );
    assert_eq!(action(&off, 102, "Đổi Ken"), None);
    // Pháp sư không có việc server tự làm.
    assert_eq!(
        choose(&cat, &wizard(), &open(&[]), 1),
        Some(Picked::Unavailable("Tách đá".into()))
    );
}

#[test]
fn long_text_wraps_by_words() {
    assert_eq!(wrap("một hai ba bốn", 7), "một hai\nba bốn");
    assert_eq!(wrap("a\nbb cc", 4), "a\nbb\ncc");
    assert_eq!(wrap("dàiquáđộrộng x", 3), "dàiquáđộrộng\nx");
    assert_eq!(wrap("", 5), "");
    // Cách tính điểm của Điểm năng động: câu dài nhất của menu server tự làm.
    let help = "Điểm năng động tính theo tuần (bắt đầu 00:00 thứ Hai): Nhận thưởng nhiệm vụ ngày: 5 điểm (tối đa 3 \
                nhiệm vụ / ngày); Thắng 10 / 20 / 30 trận đánh quái trong ngày: +2 điểm mỗi mốc (quái không quá thấp \
                so với con); Tham gia Bạch Hổ (cấp 30+): 3 điểm / ngày; Nhiệm vụ Bảo Điển ngày (khi có mùa): 1 điểm \
                (tối đa 4 / ngày). Đủ 100 điểm: đổi Xu khóa lấy Xu một lần mỗi tuần, hạn mức theo cấp. Mỗi tuần chỉ \
                500 người đổi đầu tiên có suất.";
    let wrapped = wrap(help, LINE_MAX);
    assert!(wrapped.split('\n').all(|l| l.chars().count() <= LINE_MAX));
    assert_eq!(wrapped.replace('\n', " "), help);
}
