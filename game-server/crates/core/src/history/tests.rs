use super::*;

fn item(slot: u8, item_id: u32, qty: u16) -> BagItem {
    BagItem {
        slot,
        item_id,
        qty,
        ..Default::default()
    }
}

#[test]
fn unchanged_is_empty() {
    let p = Player {
        bag: vec![item(0, 100, 3)],
        ..Default::default()
    };
    let h = Holdings::of_player(&p);
    assert!(diff(&h, &h).is_empty());
}

#[test]
fn money_and_stacks() {
    let mut p = Player {
        bag: vec![item(0, 100, 3), item(1, 100, 2)],
        ..Default::default()
    };
    p.character.xu = 500;
    let before = Holdings::of_player(&p);
    p.character.xu = 200;
    p.bag[1].qty = 1;
    p.bag.push(item(2, 7, 1));
    let d = diff(&before, &Holdings::of_player(&p));
    let pick = |id: u32| d.iter().find(|x| x.item_id == id).cloned().unwrap();
    assert_eq!(d.len(), 3);
    assert_eq!(
        (pick(MONEY_XU).qty, pick(MONEY_XU).balance_after),
        (-300, 200)
    );
    assert_eq!((pick(100).qty, pick(100).balance_after), (-1, 4));
    assert_eq!((pick(7).qty, pick(7).balance_after), (1, 1));
}

#[test]
fn equip_is_not_a_change() {
    let mut p = Player {
        bag: vec![BagItem {
            plus: 3,
            ..item(0, 301, 1)
        }],
        ..Default::default()
    };
    let before = Holdings::of_player(&p);
    p.bag.clear();
    p.equipment.push(Equipped {
        item_id: 301,
        plus: 3,
        ..Default::default()
    });
    assert!(diff(&before, &Holdings::of_player(&p)).is_empty());
}

#[test]
fn upgrade_is_one_lost_one_gained() {
    let mut p = Player {
        bag: vec![BagItem {
            plus: 4,
            ..item(0, 301, 1)
        }],
        ..Default::default()
    };
    let before = Holdings::of_player(&p);
    p.bag[0].plus = 5;
    let d = diff(&before, &Holdings::of_player(&p));
    assert_eq!(
        d.iter()
            .map(|x| (x.plus, x.qty, x.balance_after))
            .collect::<Vec<_>>(),
        [(4, -1, 1), (5, 1, 1)]
    );
}

#[test]
fn action_result_is_a_downgrade_only_when_a_failure_lowers_the_plus() {
    assert_eq!(ActionResult::of(true, 9, 10), ActionResult::Success);
    assert_eq!(ActionResult::of(false, 9, 4), ActionResult::Downgraded);
    assert_eq!(ActionResult::of(false, 3, 3), ActionResult::Failed);
    for k in ActionKind::all() {
        assert_eq!(ActionKind::from_code(k.code()), Some(k));
    }
    for k in JournalKind::all() {
        assert_eq!(JournalKind::from_code(k.code()), Some(k));
    }
    for k in LoginResult::all() {
        assert_eq!(LoginResult::from_code(k.code()), Some(k));
    }
    for k in SessionEnd::all() {
        assert_eq!(SessionEnd::from_code(k.code()), Some(k));
    }
    assert_eq!(ActionKind::from_code("vo"), None);
}

fn quest(quest_id: u32, done: bool) -> crate::model::QuestProgress {
    crate::model::QuestProgress {
        quest_id,
        step: 0,
        progress: 0,
        done,
    }
}

fn skill(skill_id: u32, level: u8) -> crate::model::SkillLevel {
    crate::model::SkillLevel { skill_id, level }
}

fn kinds(v: &[JournalEntry]) -> Vec<JournalKind> {
    v.iter().map(|e| e.kind).collect()
}

#[test]
fn journal_lists_level_exp_quests_points_and_skills() {
    use serde_json::json;
    let cat = crate::data::Catalog::builtin();
    let mut before = Player::default();
    (before.character.level, before.character.exp) = (9, 10);
    before.quests = vec![quest(1, false), quest(2, false)];
    let mut after = before.clone();
    (after.character.level, after.character.exp) = (10, 5);
    after.quests = vec![quest(1, true), quest(3, false)];
    let j = journal(&cat, &before, &after, true, None);
    assert_eq!(
        kinds(&j),
        [
            JournalKind::Level,
            JournalKind::Exp,
            JournalKind::QuestDone,
            JournalKind::QuestAccepted,
            JournalKind::QuestRemoved
        ]
    );
    assert_eq!(j[0].detail, json!({ "from": 9, "to": 10 }));
    let gained = cat.exp_to_next(9) - 10 + 5;
    assert_eq!(
        j[1].detail,
        json!({ "exp": gained, "level": 10, "expAfter": 5 })
    );
    assert_eq!(
        (
            j[2].detail.clone(),
            j[3].detail.clone(),
            j[4].detail.clone()
        ),
        (
            json!({ "quest": 1 }),
            json!({ "quest": 3 }),
            json!({ "quest": 2 })
        )
    );
    // Thao tác của trận: EXP đã ở lịch sử trận, lên cấp vẫn ghi.
    let j = journal(&cat, &before, &after, false, None);
    assert_eq!(j[0].kind, JournalKind::Level);
    assert!(!kinds(&j).contains(&JournalKind::Exp));
    assert!(journal(&cat, &before, &before, true, None).is_empty());

    // Điểm tiềm năng cộng thêm, rồi Tẩy điểm.
    let mut a = before.clone();
    a.character.alloc = [2, 1, 0, 0];
    a.character.points = 7;
    let j = journal(&cat, &before, &a, true, None);
    assert_eq!(kinds(&j), [JournalKind::Points]);
    assert_eq!(j[0].detail, json!({ "added": [2, 1, 0, 0], "left": 7 }));
    let mut b = a.clone();
    b.character.alloc = [0; 4];
    b.character.points = 10;
    let j = journal(&cat, &a, &b, true, None);
    assert_eq!(kinds(&j), [JournalKind::PointsReset]);
    assert_eq!(
        j[0].detail,
        json!({ "before": [2, 1, 0, 0], "after": [0, 0, 0, 0], "left": 10 })
    );

    // Kỹ năng: học mới, nâng cấp, rồi Tẩy Kinh Đan.
    let mut s0 = before.clone();
    s0.skills = vec![skill(5, 2)];
    let mut s1 = s0.clone();
    s1.skills = vec![skill(5, 3), skill(8, 1)];
    s1.character.skill_points = 4;
    let j = journal(&cat, &s0, &s1, true, None);
    assert_eq!(kinds(&j), [JournalKind::Skill, JournalKind::Skill]);
    assert_eq!(
        j[0].detail,
        json!({ "skill": 5, "from": 2, "to": 3, "left": 4 })
    );
    assert_eq!(
        j[1].detail,
        json!({ "skill": 8, "from": 0, "to": 1, "left": 4 })
    );
    let mut s2 = s1.clone();
    s2.skills.clear();
    s2.character.skill_points = 8;
    let j = journal(&cat, &s1, &s2, true, None);
    assert_eq!(kinds(&j), [JournalKind::SkillReset]);
    assert_eq!(
        j[0].detail,
        json!({ "skills": [{ "skill": 5, "from": 3, "to": 0 }, { "skill": 8, "from": 1, "to": 0 }], "left": 8 })
    );
}

#[test]
fn a_daily_quest_that_goes_away_is_done_or_cancelled() {
    use crate::action::Outcome;
    use crate::daily::News;
    let cat = crate::data::Catalog::builtin();
    let mut before = Player::default();
    before.daily.quest = Some(crate::model::DailyQuest {
        quest_id: 115,
        level: 10,
        progress: 1,
        target: 1,
    });
    let after = Player::default();
    let done = Outcome {
        daily: vec![News::Done {
            name: "Nâng cấp".into(),
            rewards: vec![],
        }],
        ..Default::default()
    };
    let j = journal(&cat, &before, &after, true, Some(&done));
    assert_eq!(kinds(&j), [JournalKind::DailyDone]);
    let j = journal(&cat, &before, &after, true, Some(&Outcome::default()));
    assert_eq!(kinds(&j), [JournalKind::DailyCancelled], "huỷ");
    // Quản trị viên xoá (không qua hàm luật): đủ tiến độ thì coi là xong.
    let j = journal(&cat, &before, &after, true, None);
    assert_eq!(kinds(&j), [JournalKind::DailyDone]);
    let j = journal(&cat, &after, &before, true, None);
    assert_eq!(kinds(&j), [JournalKind::DailyAccepted]);
    assert_eq!(j[0].detail, serde_json::json!({ "quest": 115 }));
}

#[test]
fn element_and_lock_changes_are_one_lost_one_gained() {
    let mut p = Player {
        bag: vec![BagItem {
            element: 1,
            roll: 9,
            ..item(0, 301, 1)
        }],
        ..Default::default()
    };
    let before = Holdings::of_player(&p);
    p.bag[0].element = 4;
    p.bag[0].locked = true;
    let d = diff(&before, &Holdings::of_player(&p));
    assert_eq!(
        d.iter()
            .map(|x| (x.qty, x.element, x.locked, x.roll))
            .collect::<Vec<_>>(),
        [(-1, 1, false, 9), (1, 4, true, 9)]
    );
}
