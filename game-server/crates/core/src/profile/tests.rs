use super::*;
use crate::action::{CommonError, GameError, Notice, Outcome};
use crate::characters::CharactersError;
use crate::model::Character;

/// Bảng mặc định với hai việc đã bật (world.toml để tắt).
fn cat() -> Catalog {
    let mut c = Catalog::builtin();
    c.profile.rename_enabled = true;
    c.profile.look_enabled = true;
    c
}

fn player(kim: u64) -> Player {
    Player {
        character: Character {
            id: 7,
            name: "TenCu01".into(),
            level: 30,
            kim,
            appearance: [1, 2, 0, 3, 4, 2],
            ..Default::default()
        },
        ..Default::default()
    }
}

#[test]
fn defaults_are_100_and_50_kim_and_both_off() {
    let r = ProfileRules::default();
    assert_eq!(
        (
            r.rename_enabled,
            r.rename_price,
            r.look_enabled,
            r.look_price
        ),
        (false, 100, false, 50)
    );
    assert_eq!(
        (r.rename_currency(), r.look_currency()),
        (Currency::Kim, Currency::Kim)
    );
    let mut problems = Vec::new();
    config::problems(&cat(), &mut problems);
    assert!(problems.is_empty(), "{problems:?}");
}

#[test]
fn prices_over_the_cap_are_reported() {
    let mut c = cat();
    c.profile.rename_price = PRICE_MAX + 1;
    c.profile.look_price = PRICE_MAX;
    let mut problems = Vec::new();
    config::problems(&c, &mut problems);
    assert_eq!(
        problems,
        vec![format!("profile: rename_price tối đa {PRICE_MAX}")]
    );
}

#[test]
fn an_unknown_currency_is_reported() {
    let mut c = cat();
    // 1 từng là loại tiền thứ ba (đã bỏ): cũng là mã lạ.
    for code in [3, 1] {
        c.profile.look_currency = code;
        let mut problems = Vec::new();
        config::problems(&c, &mut problems);
        assert_eq!(
            problems,
            vec!["profile: look_currency phải là 0 (Xu) hay 2 (Kim)".to_string()]
        );
    }
}

#[test]
fn each_feature_pays_in_its_own_currency() {
    let mut c = cat();
    c.profile.rename_currency = Currency::Xu as u8;
    c.profile.rename_price = 5_000_000;
    c.profile.look_currency = Currency::Kim as u8;
    c.profile.look_price = 1_001;
    let mut p = player(1_000);
    p.character.xu = 5_000_000;
    assert_eq!(
        rename(&c, &mut p, "TenMoi01", &mut Outcome::default()),
        Ok((Currency::Xu, 5_000_000))
    );
    assert_eq!((p.character.xu, p.character.kim), (0, 1_000));
    assert_eq!(
        change_look(&c, &mut p, [0, 0, 3, 4], &mut Outcome::default()),
        Err(CommonError::NoMoney {
            currency: Currency::Kim
        }
        .into())
    );
    p.character.kim = 1_001;
    assert_eq!(
        change_look(&c, &mut p, [0, 0, 3, 4], &mut Outcome::default()),
        Ok((Currency::Kim, 1_001))
    );
    assert_eq!((p.character.xu, p.character.kim), (0, 0));
}

#[test]
fn action_ids_round_trip() {
    for a in [Action::Info, Action::Rename, Action::Look] {
        assert_eq!(Action::from_id(a.id()), Some(a));
    }
    assert_eq!(Action::from_id(3), None);
}

#[test]
fn rename_charges_kim_and_sets_the_normalised_name() {
    let c = cat();
    let mut p = player(150);
    let mut out = Outcome::default();
    assert_eq!(
        rename(&c, &mut p, "  TenMoi01 ", &mut out),
        Ok((Currency::Kim, 100))
    );
    assert_eq!(p.character.name, "TenMoi01");
    assert_eq!(p.character.kim, 50);
    assert!(out.character_changed);
    let notices: Vec<Notice> = out.notices.iter().cloned().collect();
    assert_eq!(
        notices,
        vec![Notice::from(ProfileNotice::Renamed {
            name: "TenMoi01".into()
        })]
    );
}

#[test]
fn rename_uses_the_character_creation_name_rules() {
    let c = cat();
    let cases: [(&str, GameError); 4] = [
        ("", CharactersError::NameEmpty.into()),
        ("abcd", CharactersError::NameLength.into()),
        ("abcdefghijklmnop", CharactersError::NameLength.into()),
        ("Tên Mới", CharactersError::NameChars.into()),
    ];
    for (name, err) in cases {
        let mut p = player(1_000);
        let before = p.clone();
        assert_eq!(
            rename(&c, &mut p, name, &mut Outcome::default()),
            Err(err),
            "{name}"
        );
        assert_eq!(p, before);
    }
}

#[test]
fn the_same_name_is_refused_but_a_case_change_is_a_rename() {
    let c = cat();
    let mut p = player(1_000);
    assert_eq!(
        rename(&c, &mut p, "TenCu01", &mut Outcome::default()),
        Err(ProfileError::SameName.into())
    );
    assert_eq!(p.character.kim, 1_000);
    assert_eq!(
        rename(&c, &mut p, "tencu01", &mut Outcome::default()),
        Ok((Currency::Kim, 100))
    );
    assert_eq!(p.character.name, "tencu01");
}

#[test]
fn rename_without_enough_kim_changes_nothing() {
    let c = cat();
    let mut p = player(99);
    assert_eq!(
        rename(&c, &mut p, "TenMoi01", &mut Outcome::default()),
        Err(CommonError::NoMoney {
            currency: Currency::Kim
        }
        .into())
    );
    assert_eq!(p.character.name, "TenCu01");
    assert_eq!(p.character.kim, 99);
}

#[test]
fn a_free_rename_needs_no_kim_and_off_is_refused() {
    let mut c = cat();
    c.profile.rename_price = 0;
    let mut p = player(0);
    assert_eq!(
        rename(&c, &mut p, "TenMoi01", &mut Outcome::default()),
        Ok((Currency::Kim, 0))
    );
    c.profile.rename_enabled = false;
    assert_eq!(
        rename(&c, &mut p, "TenMoi02", &mut Outcome::default()),
        Err(ProfileError::RenameOff.into())
    );
    assert_eq!(p.character.name, "TenMoi01");
}

#[test]
fn look_changes_only_face_hair_skin_and_hair_colour() {
    let c = cat();
    let mut p = player(60);
    let mut out = Outcome::default();
    assert_eq!(
        change_look(&c, &mut p, [4, 2, 1, 14], &mut out),
        Ok((Currency::Kim, 50))
    );
    // Giới tính (1) và hệ (2) giữ nguyên.
    assert_eq!(p.character.appearance, [1, 4, 2, 1, 14, 2]);
    assert_eq!(p.character.kim, 10);
    assert!(out.character_changed);
    let notices: Vec<Notice> = out.notices.iter().cloned().collect();
    assert_eq!(notices, vec![Notice::from(ProfileNotice::Looked)]);
}

#[test]
fn look_out_of_the_option_table_is_refused() {
    let c = cat();
    let opts = characters::options();
    for (i, row) in LOOK_ROWS.iter().enumerate() {
        let mut look = [1, 0, 3, 4];
        look[i] = opts[*row as usize].len() as u8;
        let mut p = player(1_000);
        assert_eq!(
            change_look(&c, &mut p, look, &mut Outcome::default()),
            Err(CharactersError::NotChosen { row: *row }.into())
        );
        assert_eq!(p.character.appearance, [1, 2, 0, 3, 4, 2]);
        assert_eq!(p.character.kim, 1_000);
    }
}

#[test]
fn the_same_look_no_kim_or_off_changes_nothing() {
    let mut c = cat();
    let mut p = player(49);
    assert_eq!(
        change_look(&c, &mut p, [2, 0, 3, 4], &mut Outcome::default()),
        Err(ProfileError::SameLook.into())
    );
    assert_eq!(
        change_look(&c, &mut p, [0, 0, 3, 4], &mut Outcome::default()),
        Err(CommonError::NoMoney {
            currency: Currency::Kim
        }
        .into())
    );
    c.profile.look_enabled = false;
    assert_eq!(
        change_look(&c, &mut p, [0, 0, 3, 4], &mut Outcome::default()),
        Err(ProfileError::LookOff.into())
    );
    assert_eq!(p, player(49));
}

#[test]
fn with_look_keeps_gender_and_element() {
    assert_eq!(
        with_look(&[1, 0, 0, 0, 0, 2], [5, 6, 7, 8]),
        [1, 5, 6, 7, 8, 2]
    );
}
