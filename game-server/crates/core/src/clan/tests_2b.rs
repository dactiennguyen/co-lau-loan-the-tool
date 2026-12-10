use super::*;

/// Thứ Tư 2026-12-02 12:00 giờ Việt Nam (ms).
const NOW: u64 = 1_796_187_600_000;

fn actor(id: i64, level: u16) -> Actor {
    Actor {
        id,
        name: format!("NguoiChoi{id}"),
        level,
    }
}

/// Sổ có sứ quân `id` "SuQuanA" do nhân vật 1 lập, nhân vật 2 đã vào.
fn book(id: u32) -> Book {
    let mut b = Book::default();
    let plan = b.create(&actor(1, 40), "SuQuanA", 2, id, NOW).unwrap();
    b.apply(&plan);
    let plan = b.apply_to(&actor(2, 50), id, NOW).unwrap();
    b.apply(&plan);
    let plan = b.approve(1, 2, NOW).unwrap();
    b.apply(&plan);
    b
}

#[test]
fn create_uses_the_given_id_never_an_existing_one() {
    let b = book(40);
    assert_eq!(b.clan(40).unwrap().name, "SuQuanA");
    // Mã đã có trong sổ (sequence lùi): lấy lớn nhất + 1; mã 0 (test cũ) như trước.
    let plan = b.create(&actor(3, 40), "SuQuanB", 0, 40, NOW).unwrap();
    assert_eq!(plan.save.last().unwrap().id, 41);
    let plan = b.create(&actor(3, 40), "SuQuanB", 0, 0, NOW).unwrap();
    assert_eq!(plan.save.last().unwrap().id, 41);
    let plan = b.create(&actor(3, 40), "SuQuanB", 0, 7, NOW).unwrap();
    assert_eq!(plan.save.last().unwrap().id, 7);
}

#[test]
fn detail_has_the_fields_of_sqn() {
    let mut b = book(1);
    let plan = b.set_notice(1, "Tối nay  đánh boss", NOW).unwrap();
    b.apply(&plan);
    let plan = b.apply_to(&actor(3, 60), 1, NOW).unwrap();
    b.apply(&plan);
    let d = b.detail(1, 3, NOW).unwrap();
    assert_eq!(
        (
            d.id,
            d.name.as_str(),
            d.flag,
            d.level,
            d.members,
            d.capacity
        ),
        (1, "SuQuanA", 2, 1, 2, 20)
    );
    assert_eq!(
        (d.admission, d.min_level, d.leader.as_str()),
        (Admission::Review, MIN_LEVEL_LOW, "NguoiChoi1")
    );
    assert_eq!(
        (d.notice.as_str(), d.applied, d.rank),
        ("Tối nay đánh boss", true, 1)
    );
    // Đơn hết hạn thì không còn "đã xin"; người khác không có đơn.
    assert!(!b.detail(1, 3, NOW + APPLICATION_MS).unwrap().applied);
    assert!(!b.detail(1, 9, NOW).unwrap().applied);
    assert_eq!(b.detail(2, 3, NOW), None);
    // Đang giải tán: không xem được (danh sách cũng không hiện).
    let plan = b.disband(1, "SuQuanA", NOW).unwrap();
    b.apply(&plan);
    assert_eq!(b.detail(1, 3, NOW), None);
}

#[test]
fn chat_keeps_the_last_30_lines_oldest_first() {
    let mut b = book(1);
    assert!(b.chat_of(1).is_empty());
    b.said(9, "không ở sứ quân", NOW);
    for i in 0..CHAT_KEEP + 5 {
        b.said(2, &format!("dòng {i}"), NOW + i as u64);
    }
    b.heard(
        &[(1, ClanSay::NewNotice), (99, ClanSay::NewNotice)],
        NOW + 100,
    );
    let chat = b.chat_of(2);
    assert_eq!(chat.len(), CHAT_KEEP);
    assert_eq!(chat[0].text, ChatText::Said("dòng 6".into()));
    assert_eq!(
        (chat[0].from, chat[0].name.as_str(), chat[0].role),
        (2, "NguoiChoi2", Role::Soldier)
    );
    let last = chat.last().unwrap();
    assert_eq!(
        (last.at, last.from, last.name.as_str(), &last.text),
        (NOW + 100, 0, "", &ChatText::System(ClanSay::NewNotice))
    );
    assert_eq!(b.chat_of(1), chat);
    assert!(b.chat_of(9).is_empty());
    // Ghi cùng tài liệu sứ quân (việc nền), đọc lại được.
    assert_eq!(b.dirty().len(), 1);
    let json = serde_json::to_string(b.clan(1).unwrap()).unwrap();
    let back: Clan = serde_json::from_str(&json).unwrap();
    assert_eq!(back.chat, b.clan(1).unwrap().chat);
}

#[test]
fn old_documents_load_without_the_new_fields() {
    let b = book(1);
    let mut v = serde_json::to_value(b.clan(1).unwrap()).unwrap();
    let o = v.as_object_mut().unwrap();
    for k in ["chat", "activity_week", "activity_done"] {
        o.remove(k);
    }
    for m in o["members"].as_array_mut().unwrap() {
        m.as_object_mut().unwrap().remove("activity_week");
    }
    let c: Clan = serde_json::from_value(v).unwrap();
    assert!(c.chat.is_empty() && c.activity_week == 0 && !c.activity_done);
}

#[test]
fn activity_points_reach_goal_2() {
    let mut b = book(1);
    let prestige = b.clan(1).unwrap().prestige;
    assert_eq!(b.activity(9, 50, NOW), None);
    assert_eq!(b.activity(2, 0, NOW), None);
    assert_eq!(b.activity(2, (def().goal_activity - 1) as u32, NOW), None);
    assert_eq!(b.activity(1, 5, NOW), Some((1, ClanSay::GoalActivity)));
    assert_eq!(b.activity(1, 5, NOW), None);
    let c = b.clan(1).unwrap();
    assert_eq!(c.prestige, prestige + def().goal_prestige);
    assert_eq!(
        c.logs[0].line,
        ClanLog::Goal {
            prestige: def().goal_prestige
        }
    );
    // Tiến độ không chặn ở mục tiêu (như game gốc); "bạn góp" của từng người.
    assert_eq!(
        b.goals(2),
        vec![
            (GOAL_WIN_BATTLES, 0, def().goal_wins, 0),
            (
                GOAL_ACTIVITY_POINTS,
                def().goal_activity + 9,
                def().goal_activity,
                def().goal_activity - 1
            ),
            (GOAL_RAID, 0, 1, 0),
        ]
    );
    assert_eq!(b.goals(1)[1].3, 10);
    // Tuần sau đặt lại.
    let next = NOW + 7 * crate::common::time::DAY_MS;
    assert_eq!(b.activity(2, 1, next), None);
    assert_eq!(
        b.goals(2)[1],
        (GOAL_ACTIVITY_POINTS, 1, def().goal_activity, 1)
    );
}

#[test]
fn admin_notice_rename_disband() {
    let mut b = book(1);
    let plan = b.create(&actor(3, 40), "SuQuanB", 0, 2, NOW).unwrap();
    b.apply(&plan);

    let plan = b.admin_notice(1, "  Cáo thị   mới ", NOW).unwrap();
    assert_eq!(plan.says, vec![(1, ClanSay::NewNotice)]);
    b.apply(&plan);
    let c = b.clan(1).unwrap();
    assert_eq!(
        (c.notice.as_str(), &c.logs[0].line),
        ("Cáo thị mới", &ClanLog::AdminNotice)
    );
    let long = "a".repeat(NOTICE_MAX + 1);
    assert_eq!(
        b.admin_notice(1, &long, NOW),
        Err(ClanError::NoticeTooLong { max: NOTICE_MAX }.into())
    );
    assert_eq!(
        b.admin_notice(9, "x", NOW),
        Err(ClanError::NoSuchClan.into())
    );

    assert_eq!(
        b.admin_rename(1, "suquanb", NOW),
        Err(ClanError::NameTaken.into())
    );
    assert_eq!(
        b.admin_rename(1, "x", NOW),
        Err(ClanError::BadName {
            min: NAME_MIN,
            max: NAME_MAX
        }
        .into())
    );
    let plan = b.admin_rename(1, "Ten Moi", NOW).unwrap();
    assert_eq!(plan.tags, vec![1, 2]);
    b.apply(&plan);
    assert_eq!(b.tag(&CampRules::default(), 2).unwrap().name, "Ten Moi");
    assert_eq!(
        b.clan(1).unwrap().logs[0].line,
        ClanLog::AdminRename {
            from: "SuQuanA".into(),
            to: "Ten Moi".into()
        }
    );
    // Đổi hoa thường tên của chính mình được.
    assert!(b.admin_rename(1, "TEN MOI", NOW).is_ok());

    let plan = b.admin_disband(1).unwrap();
    assert_eq!(
        (plan.delete.clone(), plan.tags.clone(), plan.waits.clone()),
        (vec![1], vec![1, 2], vec![])
    );
    b.apply(&plan);
    assert!(b.clan(1).is_none() && b.tag(&CampRules::default(), 2).is_none());
    assert_eq!(b.wait_until(2, NOW), 0);
    assert_eq!(b.admin_disband(1), Err(ClanError::NoSuchClan.into()));
}

#[test]
fn admin_kick_and_leader() {
    let mut b = book(1);
    // Chủ soái không mời ra được; người ngoài báo không ở sứ quân.
    assert_eq!(
        b.admin_kick(1, 1, NOW),
        Err(ClanError::AdminKickLeader.into())
    );
    assert_eq!(b.admin_kick(1, 9, NOW), Err(ClanError::NoSuchMember.into()));
    assert_eq!(
        b.admin_leader(1, 1, NOW),
        Err(ClanError::AlreadyLeader.into())
    );

    // Trao chức ngay (người 2 mới vào, chưa đủ 3 ngày): Chủ soái cũ về Quân sĩ.
    let plan = b.admin_leader(1, 2, NOW).unwrap();
    assert_eq!(plan.tags, vec![2, 1]);
    b.apply(&plan);
    let c = b.clan(1).unwrap();
    assert_eq!(c.leader().unwrap().id, 2);
    assert_eq!(c.member(1).unwrap().role, Role::Soldier);
    assert_eq!(
        c.logs[0].line,
        ClanLog::AdminLeader {
            from: "NguoiChoi1".into(),
            to: "NguoiChoi2".into()
        }
    );

    // Mời ra: rời sổ, không phải chờ để vào sứ quân khác, kênh sứ quân báo rời.
    let plan = b.admin_kick(1, 1, NOW).unwrap();
    assert_eq!(plan.tags, vec![1]);
    assert!(plan.waits.is_empty());
    assert_eq!(
        plan.says,
        vec![(
            1,
            ClanSay::Left {
                name: "NguoiChoi1".into()
            }
        )]
    );
    b.apply(&plan);
    assert!(b.tag(&CampRules::default(), 1).is_none());
    assert_eq!(b.wait_until(1, NOW), 0);
    assert_eq!(
        b.clan(1).unwrap().logs[0].line,
        ClanLog::AdminKicked {
            name: "NguoiChoi1".into()
        }
    );
}

#[test]
fn admin_adjust_and_clear_chat() {
    let mut b = book(1);
    let plan = b
        .admin_adjust(
            1,
            Adjust {
                prestige: 1_000,
                fund: 50_000,
                level: Some(3),
            },
            NOW + 1,
        )
        .unwrap();
    // Thành viên online nhận lại Mine; lên cấp thì kênh sứ quân báo như khi nâng cấp.
    assert_eq!(plan.tags, vec![1, 2]);
    assert_eq!(plan.says, vec![(1, ClanSay::LevelUp { level: 3 })]);
    b.apply(&plan);
    let c = b.clan(1).unwrap();
    assert_eq!(
        (c.prestige, c.fund, c.level, c.level_at),
        (1_000, 50_000, 3, NOW + 1)
    );
    assert_eq!(c.logs[0].line, ClanLog::AdminLevel { from: 1, to: 3 });
    assert_eq!(
        c.logs[1].line,
        ClanLog::AdminFunds {
            prestige: 1_000,
            fund: 50_000
        }
    );
    assert_eq!(
        crate::action::Msg::args(&c.logs[1].line),
        vec![("prestige", "+1.000".into()), ("fund", "+50.000".into())]
    );

    // Trừ quá số đang có, cấp ngoài 1…10, không đổi gì: từ chối.
    let minus = |prestige, fund| Adjust {
        prestige,
        fund,
        level: None,
    };
    assert_eq!(
        b.admin_adjust(1, minus(-1_001, 0), NOW),
        Err(ClanError::AdminBelowZero.into())
    );
    assert_eq!(
        b.admin_adjust(1, minus(0, -50_001), NOW),
        Err(ClanError::AdminBelowZero.into())
    );
    assert_eq!(
        b.admin_adjust(
            1,
            Adjust {
                level: Some(0),
                ..Adjust::default()
            },
            NOW
        ),
        Err(ClanError::AdminBadLevel { max: MAX_LEVEL }.into())
    );
    assert_eq!(
        b.admin_adjust(
            1,
            Adjust {
                level: Some(MAX_LEVEL + 1),
                ..Adjust::default()
            },
            NOW
        ),
        Err(ClanError::AdminBadLevel { max: MAX_LEVEL }.into())
    );
    assert_eq!(
        b.admin_adjust(
            1,
            Adjust {
                level: Some(3),
                ..Adjust::default()
            },
            NOW
        ),
        Err(ClanError::AdminNothing.into())
    );
    let plan = b.admin_adjust(1, minus(-1_000, -50_000), NOW).unwrap();
    assert!(plan.says.is_empty());
    b.apply(&plan);
    assert_eq!(
        (b.clan(1).unwrap().prestige, b.clan(1).unwrap().fund),
        (0, 0)
    );
    assert_eq!(
        crate::action::Msg::args(&b.clan(1).unwrap().logs[0].line),
        vec![("prestige", "−1.000".into()), ("fund", "−50.000".into())]
    );

    // Cấp không đủ chỗ cho số người đang có.
    let mut c = b.clan(1).unwrap().clone();
    for i in 0..def().capacity(1) as i64 {
        let mut m = c.members[1].clone();
        m.id = 100 + i;
        c.members.push(m);
    }
    let n = c.members.len();
    b.apply(&Plan::saving(c));
    assert_eq!(
        b.admin_adjust(
            1,
            Adjust {
                level: Some(1),
                ..Adjust::default()
            },
            NOW
        ),
        Err(ClanError::AdminLevelTooSmall { members: n }.into())
    );

    // Xoá kênh sứ quân: rỗng thì không có gì để xoá.
    assert_eq!(
        b.admin_clear_chat(1, NOW),
        Err(ClanError::AdminNothing.into())
    );
    b.heard(&[(1, ClanSay::NewNotice)], NOW);
    let plan = b.admin_clear_chat(1, NOW).unwrap();
    b.apply(&plan);
    assert!(b.clan(1).unwrap().chat.is_empty());
    assert_eq!(b.clan(1).unwrap().logs[0].line, ClanLog::AdminChatCleared);
    assert_eq!(
        b.admin_clear_chat(9, NOW),
        Err(ClanError::NoSuchClan.into())
    );
}
