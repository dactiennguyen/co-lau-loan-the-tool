use game_core::welfare::{self as wf, NO_PICK};

use super::client::*;
use super::*;

/// 20/11/2026 10:00 giờ Việt Nam.
const T: u64 = 1_795_143_600_000;

#[test]
fn info_reads_back() {
    let cat = Catalog::builtin();
    let mut p = Player::default();
    p.character.id = 254;
    p.character.level = 54;
    wf::check_in(&cat, &mut p, T, 0, &mut Outcome::default()).unwrap();
    let v = wf::view(&cat, &p, Some(T), T + 31 * 60_000);
    let i = read_info(&info_body(&cat, &v)).unwrap();
    assert_eq!(
        (
            i.month.as_str(),
            i.checked_today,
            i.day,
            i.month_days,
            i.days
        ),
        ("2026-11", true, 20, 30, 1 << 19)
    );
    assert_eq!(i.reset_at, wf::next_reset(T));
    // Bảng quà chủ game chọn (admin production 12/12): 8 quà ngày đều 1 Tăng Kinh Nghiệm; bảng gốc 10 quà (quà 0 là
    // 1.500 Xu khóa, quà 6 là 1 Đá cấp 6).
    assert_eq!(i.gifts.len(), 8);
    assert_eq!(
        i.gifts[0],
        GiftInfo {
            xu_khoa: 0,
            items: vec![(7, "Tăng Kinh Nghiệm".to_string(), 1)]
        }
    );
    assert_eq!(i.gifts[6], i.gifts[0]);
    let level = i.part(wf::LEVEL).unwrap();
    assert_eq!(
        (level.name.as_str(), level.period.as_str(), level.progress),
        ("Quà thăng cấp", "-", 54)
    );
    assert_eq!(
        level.rows[0].gift,
        GiftInfo {
            xu_khoa: 10_000,
            items: vec![
                (412, "Đá cấp 2".to_string(), 20),
                (10003, "Trứng Gà".to_string(), 5)
            ]
        }
    );
    assert_eq!(i.statuses(wf::LEVEL), [1, 1, 1, 1, 1, 0, 0]);
    assert_eq!(i.statuses(wf::ONLINE), [1, 0, 0, 0]);
    assert_eq!(i.part(wf::ONLINE).unwrap().progress, 31);
    assert_eq!(i.part(wf::MONTH).unwrap().rows[3].gift.items.len(), 2);
}

#[test]
fn result_and_dots_read_back() {
    let d = wf::Done {
        what: wf::ONLINE,
        ok: true,
        text: "Đã nhận 2 phần thưởng".into(),
        pick: NO_PICK,
        claimed: vec![47, 48],
    };
    let r = read_result(&result_body(&d)).unwrap();
    assert_eq!(
        r,
        ResultInfo {
            what: 3,
            ok: true,
            text: crate::text::tr(&d.text),
            pick: 255,
            claimed: vec![47, 48]
        }
    );
    assert_eq!(read_dots(&dots_body(9)), Some(9));
    assert_eq!(read_dots(&[1, 2]), None);
    assert_eq!(claim(2, 0), [2, 0, 0, 0, 0]);
}
