use super::*;
use crate::model::Character;
use crate::npc_menu::{self, Action};

fn rules() -> ArenaRules {
    Catalog::builtin().arena
}

fn who(id: i64, level: u16, map: u16) -> Who {
    Who {
        id,
        level,
        map,
        zone: 0,
    }
}

#[test]
fn builtin_arena_is_m29_with_measured_numbers() {
    let cat = Catalog::builtin();
    let r = &cat.arena;
    assert_eq!(r.map, 29);
    assert_eq!(cat.map(29).map(|m| (m.width, m.height)), Some((2048, 704)));
    assert_eq!((r.duel_level, r.invite_secs, r.cooldown_secs), (10, 20, 30));
    for npc in [168, 169, 170] {
        assert_eq!(cat.npc(npc).map(|n| n.map), Some(29));
    }
    assert!(r.rules_text.starts_with("Trong Đấu Trường, từ cấp 10"));
    assert!(r.reward_text.ends_with("Thương nhân Lôi Đài."));
    // `[arena.ranked]` của world.toml ghi đúng các số mặc định.
    assert_eq!(r.ranked, ranked::RankedRules::default());
}

#[test]
fn npc_rows_route_to_arena_actions() {
    let cat = Catalog::builtin();
    assert_eq!(
        npc_menu::action(&cat, 111, "Vào Đấu Trường"),
        Some(Action::ArenaEnter)
    );
    assert_eq!(
        npc_menu::action(&cat, 170, "Rời Đấu Trường"),
        Some(Action::ArenaLeave)
    );
    assert_eq!(
        npc_menu::action(&cat, 168, "Luật"),
        Some(Action::ArenaRules)
    );
    assert_eq!(
        npc_menu::action(&cat, 168, "Thưởng"),
        Some(Action::ArenaReward)
    );
    assert_eq!(
        npc_menu::action(&cat, 168, "Danh sách trận đấu"),
        Some(Action::ArenaMatches)
    );
    assert_eq!(npc_menu::action(&cat, 168, "Đóng"), Some(Action::Close));
    // Đấu Trường xếp hạng: bốn dòng đầu của Lôi Đài Quan.
    for (label, action) in [
        ("Báo danh", Action::RankedSignup),
        ("Rời hàng chờ", Action::RankedLeave),
        ("Điểm của tôi", Action::RankedPoints),
        ("Bảng xếp hạng", Action::RankedBoard),
    ] {
        assert_eq!(npc_menu::action(&cat, 168, label), Some(action));
    }
    // Lịch rỗng: tắt, các dòng báo "chưa mở".
    let mut off = cat.clone();
    off.arena.ranked.days.clear();
    assert_eq!(npc_menu::action(&off, 168, "Báo danh"), None);
    // Cửa hàng Lôi Đài: chưa có.
    assert_eq!(npc_menu::action(&cat, 169, "Cửa hàng Lôi Đài"), None);
    // Dòng vào chỉ của Vệ Binh.
    assert_eq!(npc_menu::action(&cat, 102, "Vào Đấu Trường"), None);
}

#[test]
fn enter_and_leave_move_the_character() {
    let cat = Catalog::builtin();
    let mut p = Player {
        character: Character {
            map: 1,
            x: 1183,
            y: 704,
            level: 30,
            ..Character::default()
        },
        ..Player::default()
    };
    let mut out = Outcome::default();
    enter(&cat, &mut p, &mut out).unwrap();
    assert_eq!(
        (p.character.map, p.character.x, p.character.y),
        (29, 392, 544)
    );
    leave(&cat, &mut p, &mut out).unwrap();
    assert_eq!(
        (p.character.map, p.character.x, p.character.y),
        (1, 1183, 704)
    );
}

#[test]
fn check_follows_the_client_order() {
    let r = rules();
    assert_eq!(
        check(&r, who(1, 50, 29), who(1, 50, 29)),
        Err(ArenaError::SelfTarget)
    );
    assert_eq!(
        check(&r, who(1, 9, 29), who(2, 50, 29)),
        Err(ArenaError::LowLevel { level: 10 })
    );
    assert_eq!(
        check(&r, who(1, 50, 29), who(2, 9, 29)),
        Err(ArenaError::TargetLowLevel { level: 10 })
    );
    assert_eq!(
        check(&r, who(1, 50, 1), who(2, 50, 29)),
        Err(ArenaError::NotHere)
    );
    assert_eq!(
        check(&r, who(1, 50, 29), who(2, 50, 1)),
        Err(ArenaError::TargetGone)
    );
    let other_zone = Who {
        zone: 1,
        ..who(2, 50, 29)
    };
    assert_eq!(
        check(&r, who(1, 50, 29), other_zone),
        Err(ArenaError::TargetGone)
    );
    assert_eq!(check(&r, who(1, 10, 29), who(2, 10, 29)), Ok(()));
    let off = ArenaRules::default();
    assert_eq!(
        check(&off, who(1, 50, 29), who(2, 50, 29)),
        Err(ArenaError::Closed)
    );
}

#[test]
fn reinvite_waits_thirty_seconds_from_the_last_invite() {
    let r = rules();
    let mut inv = Invites::default();
    let flags = Flags::default();
    let first = inv.invite(&r, 1, 2, flags, 1_000).unwrap();
    // Từ chối rồi vẫn phải chờ; DT3: 24 giây sau còn 6.
    inv.answer(&r, first.id, 2, false, 3_000).unwrap();
    assert_eq!(
        inv.invite(&r, 1, 2, flags, 21_500),
        Err(ArenaError::Wait { secs: 10 })
    );
    assert_eq!(
        inv.invite(&r, 1, 2, flags, 25_000),
        Err(ArenaError::Wait { secs: 6 })
    );
    // Người khác, chiều ngược lại: không chờ.
    assert!(inv.invite(&r, 2, 1, flags, 2_000).is_ok());
    assert!(inv.invite(&r, 1, 3, flags, 2_000).is_ok());
    assert!(inv.invite(&r, 1, 2, flags, 31_000).is_ok());
}

#[test]
fn answers_expire_after_twenty_seconds_and_only_the_invitee_answers() {
    let r = rules();
    let mut inv = Invites::default();
    let flags = Flags {
        watch: true,
        no_skills: true,
    };
    let i = inv.invite(&r, 1, 2, flags, 0).unwrap();
    assert_eq!(
        inv.answer(&r, i.id, 1, true, 1_000),
        Err(ArenaError::Expired)
    );
    let got = inv.answer(&r, i.id, 2, true, 19_999).unwrap();
    assert_eq!(got.flags, flags);
    assert_eq!(
        inv.answer(&r, i.id, 2, true, 19_999),
        Err(ArenaError::Expired)
    );
    let late = inv.invite(&r, 1, 3, flags, 0).unwrap();
    assert_eq!(
        inv.answer(&r, late.id, 3, true, 20_000),
        Err(ArenaError::Expired)
    );
}

#[test]
fn auto_refusal_at_expiry_still_reaches_the_inviter() {
    // DT3: hết 20 giây client người được mời tự gửi từ chối, người mời nhận "từ chối" như bấm nút. Client đếm từ lúc gói
    // mời tới nên từ chối tới server sau 20 giây một chút.
    let r = rules();
    let mut inv = Invites::default();
    let flags = Flags::default();
    let i = inv.invite(&r, 1, 2, flags, 0).unwrap();
    // Lời mời khác làm `prune` chạy lúc từ chối còn trên đường: lời mời vẫn còn.
    inv.invite(&r, 5, 6, flags, 21_000).unwrap();
    let got = inv.answer(&r, i.id, 2, false, 21_500).unwrap();
    assert_eq!((got.from, got.to), (1, 2));
    // Đồng ý cùng lúc đó: hết hạn.
    let j = inv.invite(&r, 3, 4, flags, 0).unwrap();
    assert_eq!(
        inv.answer(&r, j.id, 4, true, 20_000),
        Err(ArenaError::Expired)
    );
    // Từ chối quá phần chờ thêm: hết hạn như trả lời muộn (DT3, 43 giây).
    let k = inv.invite(&r, 7, 8, flags, 0).unwrap();
    let grace = (r.invite_secs as u64 + REFUSE_GRACE_SECS) * 1000;
    assert_eq!(
        inv.answer(&r, k.id, 8, false, grace),
        Err(ArenaError::Expired)
    );
    let k2 = inv.invite(&r, 9, 8, flags, 0).unwrap();
    assert!(inv.answer(&r, k2.id, 8, false, grace - 1).is_ok());
}

#[test]
fn drop_all_forgets_invites_of_a_player() {
    let r = rules();
    let mut inv = Invites::default();
    inv.invite(&r, 1, 2, Flags::default(), 0).unwrap();
    inv.invite(&r, 3, 1, Flags::default(), 0).unwrap();
    inv.invite(&r, 3, 4, Flags::default(), 0).unwrap();
    inv.drop_all(1);
    assert_eq!(inv.pending().len(), 1);
}

#[test]
fn higher_level_goes_first() {
    assert_eq!(first(121, 105, false), Side::Player);
    assert_eq!(first(105, 121, true), Side::Mob);
    assert_eq!(first(50, 50, true), Side::Player);
    assert_eq!(first(50, 50, false), Side::Mob);
}

#[test]
fn watch_check_needs_the_arena_a_free_viewer_and_a_watchable_match() {
    use crate::action::CommonError;
    let cat = Catalog::builtin();
    let r = &cat.arena;
    let here = Viewer {
        map: r.map,
        busy: false,
    };
    let open = Some(Flags {
        watch: true,
        no_skills: false,
    });
    assert_eq!(watch_check(r, here, open), Ok(()));
    assert_eq!(
        watch_check(r, Viewer { map: 1, ..here }, open),
        Err(ArenaError::WatchNotHere.into())
    );
    assert_eq!(
        watch_check(r, Viewer { busy: true, ..here }, open),
        Err(CommonError::InBattle.into())
    );
    assert_eq!(
        watch_check(r, here, None),
        Err(ArenaError::MatchGone.into())
    );
    let hidden = Some(Flags {
        watch: false,
        no_skills: true,
    });
    assert_eq!(
        watch_check(r, here, hidden),
        Err(ArenaError::MatchGone.into())
    );
    let mut off = r.clone();
    off.map = 0;
    assert_eq!(
        watch_check(&off, here, open),
        Err(ArenaError::Closed.into())
    );
}
