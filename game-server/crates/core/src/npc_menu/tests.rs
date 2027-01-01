use super::*;
use crate::smith::Job;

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
    open_menu(161, path)
}

fn open_menu(npc: u32, path: &[u8]) -> Open {
    Open::at(npc, Some(path.to_vec()))
}

#[test]
fn root_has_the_npc_text_and_one_button_per_row() {
    let (text, rows) = root(&Catalog::sample(), &wizard());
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
    assert_eq!(
        root(&Catalog::sample(), &npc),
        ("Xin chào".to_string(), ok())
    );
    assert_eq!(
        pick(&Catalog::sample(), &npc, &Open::at(111, Some(vec![])), 0),
        Some(Picked::Close)
    );
    assert_eq!(
        pick(&Catalog::sample(), &npc, &Open::at(111, Some(vec![])), 1),
        None
    );
}

#[test]
fn a_submenu_keeps_the_parent_text_unless_it_has_its_own() {
    let npc = wizard();
    assert_eq!(
        pick(&Catalog::sample(), &npc, &open(&[]), 0),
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
        pick(&Catalog::sample(), &npc, &open(&[2]), 1),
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
        pick(&Catalog::sample(), &npc, &open(&[]), 1),
        Some(Picked::Unavailable("Tách đá".into()))
    );
    assert_eq!(
        pick(&Catalog::sample(), &npc, &open(&[2, 1]), 1),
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
    assert_eq!(pick(&Catalog::sample(), &npc, &open(&[]), 3), None);
    assert_eq!(pick(&Catalog::sample(), &npc, &open(&[0]), 2), None);
    // Đường đi cũ không còn đúng (admin sửa menu): bỏ qua.
    assert_eq!(pick(&Catalog::sample(), &npc, &open(&[1]), 0), None);
    assert_eq!(pick(&Catalog::sample(), &npc, &open(&[9]), 0), None);
}

#[test]
fn a_quest_line_has_only_ok() {
    let npc = wizard();
    let quest = Open::at(161, None);
    assert_eq!(
        pick(&Catalog::sample(), &npc, &quest, 0),
        Some(Picked::Close)
    );
    assert_eq!(pick(&Catalog::sample(), &npc, &quest, 1), None);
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
            "Nhiệm vụ hàng ngày",
            "Điểm năng động",
            "Đổi Kim",
            "Mã quà tặng"
        ]
    );
    assert_eq!(
        choose(&cat, elder, &root, 2),
        Some(Picked::Action(Action::Kim))
    );
    assert_eq!(
        choose(&cat, elder, &root, 1),
        Some(Picked::Action(Action::Activity))
    );
    // Mã quà tặng mở tab Giftcode (s2c/1224 của game gốc); Nhiệm vụ hàng ngày là menu con server dựng.
    assert_eq!(
        choose(&cat, elder, &root, 3),
        Some(Picked::Action(Action::GiftCode))
    );
    assert_eq!(
        choose(&cat, elder, &root, 0),
        Some(Picked::Action(Action::Daily))
    );
    assert_eq!(choose(&cat, elder, &root, 4), None);
    // Cùng chữ ở NPC khác, hay tắt trong cấu hình: không định tuyến. Mã quà tặng không cần NPC nên NPC nào cũng mở.
    assert_eq!(action(&cat, 106, "Đổi Kim"), None);
    assert_eq!(action(&cat, 106, "Nhiệm vụ hàng ngày"), None);
    assert_eq!(action(&cat, 106, "Mã quà tặng"), Some(Action::GiftCode));
    let mut off = cat.clone();
    off.activity.npc = 0;
    off.kim_exchange.npc = 0;
    off.daily.npc = 0;
    assert_eq!(
        choose(&off, off.npc(102).unwrap(), &root, 1),
        Some(Picked::Unavailable("Điểm năng động".into()))
    );
    assert_eq!(
        choose(&off, off.npc(102).unwrap(), &root, 0),
        Some(Picked::Unavailable("Nhiệm vụ hàng ngày".into()))
    );
    assert_eq!(action(&off, 102, "Đổi Kim"), None);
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
                (tối đa 4 / ngày). Đủ 100 điểm: đổi Xu lấy Xu một lần mỗi tuần, hạn mức theo cấp. Mỗi tuần chỉ \
                500 người đổi đầu tiên có suất.";
    let wrapped = wrap(help, LINE_MAX);
    assert!(wrapped.split('\n').all(|l| l.chars().count() <= LINE_MAX));
    assert_eq!(wrapped.replace('\n', " "), help);
}

/// Dữ liệu thật với các nút `off` của Thợ Rèn bị tắt.
fn with_off(off: &[(u32, &str)]) -> Catalog {
    let mut cat = Catalog::builtin();
    cat.npc_menu.off = off
        .iter()
        .map(|&(npc, label)| OffRow {
            npc,
            label: label.into(),
        })
        .collect();
    cat
}

fn labels(rows: &[Row]) -> Vec<&str> {
    rows.iter().map(|(_, l)| l.as_str()).collect()
}

fn every_leaf<'a>(rows: &'a [MenuRow], out: &mut Vec<&'a str>) {
    for r in rows {
        if r.menu.is_empty() {
            out.push(&r.label);
        } else {
            every_leaf(&r.menu, out);
        }
    }
}

#[test]
fn the_smith_menu_puts_the_common_jobs_first() {
    let cat = Catalog::builtin();
    let npc = cat.npc(161).unwrap();
    let (_, rows) = root(&cat, npc);
    assert_eq!(
        labels(&rows),
        [
            "Nâng cấp [Thường]",
            "Nâng cấp [Cẩn thận]",
            "Luyện đá",
            "Chế tạo",
            "Trang bị",
            "Bảo thạch",
            "Linh thú & cánh"
        ]
    );
    // App xếp tối đa 6 nút một menu ở màn dọc (hai dòng Nâng cấp vẽ thành một).
    for r in &npc.menu {
        assert!(r.menu.len() <= 6, "{}", r.label);
    }
}

#[test]
fn every_job_has_its_button() {
    let cat = Catalog::builtin();
    let mut leaves = Vec::new();
    every_leaf(&cat.npc(161).unwrap().menu, &mut leaves);
    let mut wanted: Vec<&str> = [
        Job::Fuse,
        Job::Split,
        Job::Transmute,
        Job::Reelement,
        Job::RingMerge,
        Job::SpiritOpen,
        Job::SpiritWash,
        Job::SpiritRelease,
        Job::CharmMerge,
        Job::GearWash,
        Job::Drill,
        Job::StarUp,
        Job::Inlay,
        Job::Unsocket,
        Job::GemCraft,
        Job::GemFuse,
        Job::Upgrade,
    ]
    .iter()
    .map(|j| j.menu_label(false))
    .collect();
    wanted.push(Job::Upgrade.menu_label(true));
    wanted.extend(crate::craft::GEAR_TYPES);
    wanted.extend(["Chế tạo cánh", "Chế Băng Kiếm"]);
    wanted.sort_unstable();
    leaves.sort_unstable();
    assert_eq!(leaves, wanted);
}

#[test]
fn no_npc_uses_a_label_twice() {
    fn all<'a>(rows: &'a [MenuRow], out: &mut Vec<&'a str>) {
        for r in rows.iter().filter(|r| r.label != CLOSE_LABEL) {
            out.push(&r.label);
            all(&r.menu, out);
        }
    }
    // `[npc_menu] off` nhận nút theo chữ.
    for n in &Catalog::builtin().npcs {
        let mut v = Vec::new();
        all(&n.menu, &mut v);
        let count = v.len();
        v.sort_unstable();
        v.dedup();
        assert_eq!(v.len(), count, "NPC {}", n.id);
    }
}

#[test]
fn an_off_button_is_hidden_and_the_others_keep_their_row() {
    let cat = with_off(&[(161, "Luyện đá"), (103, "Nón Nam [Xu]"), (106, "Bảo thạch")]);
    let smith = cat.npc(161).unwrap();
    let at_root = open_menu(161, &[]);
    let (_, rows) = root(&cat, smith);
    assert!(!labels(&rows).contains(&"Luyện đá"));
    assert_eq!(rows[2], (3, "Chế tạo".to_string()));
    // Nút vừa tắt lúc menu đang mở: báo chưa mở; nút khác vẫn đúng mã dòng.
    assert_eq!(
        choose(&cat, smith, &at_root, 2),
        Some(Picked::Off("Luyện đá".into()))
    );
    assert!(matches!(
        choose(&cat, smith, &at_root, 3),
        Some(Picked::Menu { .. })
    ));
    // Chữ có xuống dòng, và chữ của NPC khác không ảnh hưởng.
    let (_, rows) = root(&cat, cat.npc(103).unwrap());
    assert_eq!(rows[0], (1, "Nón Nữ\n[Xu]".to_string()));
    assert!(super::open(&cat, 161, "Đục lỗ"));
}

#[test]
fn an_off_group_closes_every_job_in_it() {
    let cat = with_off(&[(161, "Bảo thạch"), (161, "Chế tạo trang bị")]);
    for l in ["Đục lỗ", "Dung hợp bảo thạch", "Nhẫn"] {
        assert_eq!(
            check(&cat, 161, l),
            Err(CommonError::MenuOff { label: l.into() })
        );
    }
    for l in ["Nâng sao", "Chế tạo cánh", "Luyện đá"] {
        assert_eq!(check(&cat, 161, l), Ok(()));
    }
    assert!(crate::smith::check_open(&cat, Job::Drill, false).is_err());
    assert!(crate::smith::check_open(&cat, Job::Upgrade, true).is_ok());
}

#[test]
fn a_group_with_every_button_off_is_hidden() {
    let gone = ["Khai Linh", "Tẩy Linh", "Phóng sinh", "Tẩy cánh, cải trang"];
    let cat = with_off(&gone.map(|l| (161, l)));
    let (_, rows) = root(&cat, cat.npc(161).unwrap());
    assert!(!labels(&rows).contains(&"Linh thú & cánh"));
    // Tắt hết menu của một NPC: còn một nút OK.
    let cat = with_off(&[
        (106, "Vũ khí [Xu]"),
        (106, "Dược phẩm"),
        (106, "Cửa hàng [Kim]"),
    ]);
    let npc = cat.npc(106).unwrap();
    assert_eq!(root(&cat, npc).1, ok());
    assert_eq!(
        choose(&cat, npc, &open_menu(106, &[]), 0),
        Some(Picked::Close)
    );
}

#[test]
fn careful_upgrade_is_closed_on_its_own() {
    let cat = with_off(&[(161, "Nâng cấp [Cẩn thận]")]);
    assert!(crate::smith::check_open(&cat, Job::Upgrade, false).is_ok());
    assert!(crate::smith::check_open(&cat, Job::Upgrade, true).is_err());
}

#[test]
fn back_goes_up_one_menu() {
    let cat = Catalog::builtin();
    let smith = cat.npc(161).unwrap();
    let path_of = |p| match p {
        Some(Picked::Menu { path, .. }) => path,
        other => panic!("{other:?}"),
    };
    assert_eq!(path_of(back(&cat, smith, &open_menu(161, &[3, 0]))), [3]);
    assert!(path_of(back(&cat, smith, &open_menu(161, &[3]))).is_empty());
    assert_eq!(back(&cat, smith, &open_menu(161, &[])), None);
    // Menu server dựng (Đổi Kim, Nhiệm vụ hàng ngày) và lời chỉ có nút OK: về menu gốc.
    assert!(path_of(back(&cat, smith, &Open::at(161, None))).is_empty());
}

#[test]
fn unknown_off_rows_are_accepted_and_blank_ones_are_not() {
    let mut cat = with_off(&[(161, "Nút đã bỏ"), (9999, "Kho đồ")]);
    assert_eq!(cat.problems(), Vec::<String>::new());
    cat.npc_menu.off[0].label = " ".into();
    assert_eq!(cat.problems(), ["npc_menu: off 0: chữ trên nút trống"]);
}

#[test]
fn a_child_row_is_off_when_its_group_was_switched_off_while_open() {
    // Người chơi đang mở nhóm "Chế tạo" (đường [2]) thì admin tắt cả nhóm: bấm nút con cũng báo "chưa mở".
    let npc = wizard();
    let cat = with_off(&[(161, "Chế tạo")]);
    assert_eq!(
        pick(&cat, &npc, &open(&[2]), 0),
        Some(Picked::Off("Chế tạo".into()))
    );
    assert_eq!(
        pick(&cat, &npc, &open(&[2, 1]), 0),
        Some(Picked::Off("Chế tạo".into()))
    );
    // Nhóm khác vẫn bấm được.
    assert_eq!(
        pick(&cat, &npc, &open(&[0]), 0),
        Some(Picked::Unavailable("Nâng cấp [Thường]".into()))
    );
}
