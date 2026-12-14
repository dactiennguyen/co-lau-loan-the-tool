use super::*;

/// Server dịch bằng i18n; ở đây giữ enum dạng chữ để so.
fn text(t: &MailText) -> String {
    format!("{t:?}")
}

#[test]
fn builtin_table_matches_the_original_level_20_mail() {
    let cat = Catalog::builtin();
    let levels: Vec<u16> = cat.level_mails.iter().map(|m| m.level).collect();
    assert_eq!(levels, [20, 40, 60, 80, 100, 120, 140, 160, 180, 200]);
    let m = &due(&cat, 19, 20, text)[0];
    assert_eq!(m.title, text(&MailText::LevelTitle { level: 20 }));
    assert_eq!(m.body, text(&MailText::LevelBody { level: 20 }));
    assert_eq!(m.sender, text(&MailText::Sender));
    assert_eq!(m.key.as_deref(), Some("level:20"));
    // Quà chủ game chọn (admin production 12/12); thư gốc [Đo] cấp 20: 4.350 Xu khóa, 1 Tăng Kinh Nghiệm, 1 Đá cấp 5.
    assert_eq!(m.xu_khoa, 4_000);
    let items: Vec<(u32, u16)> = m.items.iter().map(|i| (i.item_id, i.qty)).collect();
    assert_eq!(items, [(7, 1), (415, 10)], "Tăng Kinh Nghiệm, Đá cấp 5");
    assert!(m.items.iter().all(|i| i.locked), "món đã khoá");
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert!(out.is_empty(), "{out:?}");
}

#[test]
fn only_milestones_crossed_now() {
    let cat = Catalog::builtin();
    assert!(due(&cat, 20, 20, text).is_empty(), "không lên cấp");
    assert!(
        due(&cat, 20, 39, text).is_empty(),
        "đã quá mốc 20 từ trước: không gửi bù"
    );
    assert!(due(&cat, 21, 25, text).is_empty());
    let keys: Vec<String> = due(&cat, 18, 61, text)
        .into_iter()
        .filter_map(|m| m.key)
        .collect();
    assert_eq!(
        keys,
        ["level:20", "level:40", "level:60"],
        "lên nhiều mốc một lần"
    );
}

#[test]
fn config_problems() {
    let mut cat = Catalog::builtin();
    let top = cat.max_level();
    cat.level_mails = vec![
        LevelMail {
            level: 1,
            gift: Gift {
                xu_khoa: 1,
                items: vec![],
            },
        },
        LevelMail {
            level: 30,
            gift: Gift::default(),
        },
        LevelMail {
            level: 30,
            gift: Gift {
                xu_khoa: 0,
                items: vec![(999_999, 1).into(), (7, 0).into()],
            },
        },
    ];
    let mut out = Vec::new();
    problems(&cat, &mut out);
    assert_eq!(
        out,
        [
            format!("level_mail 1: level phải từ 2 tới {top}"),
            "level_mail 30: quà rỗng".to_string(),
            "level_mail 30: mốc bị trùng".to_string(),
            "level_mail 30: vật phẩm 999999 không có".to_string(),
            "level_mail 30: số lượng vật phẩm 7 phải lớn hơn 0".to_string(),
        ]
    );
}

#[test]
fn each_gift_item_keeps_its_own_lock() {
    let cat = Catalog::builtin();
    let m = LevelMail {
        level: 20,
        gift: Gift {
            xu_khoa: 0,
            items: vec![
                (7, 1).into(),
                crate::items::RewardItem {
                    item: 415,
                    qty: 2,
                    locked: false,
                },
            ],
        },
    };
    let got: Vec<(u32, u16, bool)> = mail(&cat, &m, text)
        .items
        .iter()
        .map(|i| (i.item_id, i.qty, i.locked))
        .collect();
    assert_eq!(
        got,
        [(7, 1, true), (415, 2, false)],
        "món không khoá vào thư không khoá"
    );
}
