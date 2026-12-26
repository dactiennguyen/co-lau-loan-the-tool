use super::*;
use crate::data::Catalog;

fn rules(show: bool, title: &str, text: &str) -> LoginNoticeRules {
    LoginNoticeRules {
        show,
        title: title.into(),
        text: text.into(),
    }
}

fn problems_of(r: LoginNoticeRules) -> Vec<String> {
    let mut cat = Catalog::builtin();
    cat.login_notice = r;
    let mut out = Vec::new();
    problems(&cat, &mut out);
    out
}

#[test]
fn off_by_default_and_builtin_has_no_problems() {
    assert_eq!(LoginNoticeRules::default().notice(), None);
    assert!(problems_of(LoginNoticeRules::default()).is_empty());
}

#[test]
fn shows_only_when_on_and_has_text() {
    assert_eq!(rules(false, "OPEN TEST", "8h ngày 27").notice(), None);
    assert_eq!(rules(true, "OPEN TEST", "   ").notice(), None);
    assert_eq!(
        rules(true, "  OPEN TEST ", " Mở cửa 8h\r\nngày 27 ").notice(),
        Some(("OPEN TEST".into(), "Mở cửa 8h\nngày 27".into()))
    );
    // Tiêu đề trống được: game ghi "Thông báo".
    assert_eq!(
        rules(true, "", "Bảo trì").notice(),
        Some((String::new(), "Bảo trì".into()))
    );
}

#[test]
fn limits() {
    assert!(problems_of(rules(true, &"a".repeat(TITLE_MAX), &"x".repeat(TEXT_MAX))).is_empty());
    assert_eq!(
        problems_of(rules(false, &"a".repeat(TITLE_MAX + 1), "")).len(),
        1
    );
    assert_eq!(problems_of(rules(false, "a\nb", "")).len(), 1);
    assert_eq!(
        problems_of(rules(false, "", &"x".repeat(TEXT_MAX + 1))).len(),
        1
    );
    assert_eq!(problems_of(rules(false, "", "a\tb")).len(), 1);
    let eight = ["dòng"; TEXT_LINES_MAX].join("\n");
    assert!(problems_of(rules(true, "", &eight)).is_empty());
    assert!(problems_of(rules(true, "", &eight.replace('\n', "\r\n"))).is_empty());
    assert_eq!(
        problems_of(rules(true, "", &format!("{eight}\nthêm"))).len(),
        1
    );
    assert_eq!(problems_of(rules(true, "Tiêu đề", " ")).len(), 1);
}
