use super::*;

const MIN: u64 = MINUTE_MS;
/// 00:00 giờ Việt Nam của một ngày (17:00 UTC hôm trước).
const MIDNIGHT_VN: u64 = 1_800_000_000_000 / DAY_MS * DAY_MS + DAY_MS - VN_MS;

fn ann(repeat: Repeat, start_at: u64) -> Announcement {
    Announcement {
        id: 1,
        text: "Bảo trì lúc 22:00".into(),
        start_at,
        end_at: None,
        repeat,
        mail_title: None,
        enabled: true,
        last_slot: None,
        sent_at: None,
        sent_count: 0,
        mailed_at: None,
        created_by: "quantri".into(),
        created_at: 0,
        updated_by: "quantri".into(),
        updated_at: 0,
    }
}

#[test]
fn once_is_due_at_start_and_never_again() {
    let start = MIDNIGHT_VN + 8 * 60 * MIN;
    let mut a = ann(Repeat::Once, start);
    assert_eq!(due(&a, start - 1), None);
    assert_eq!(next(&a, start - 1), Some(start));
    assert_eq!(due(&a, start), Some(start));
    assert_eq!(
        due(&a, start + LATE_MS),
        Some(start),
        "trễ đúng 10 phút vẫn gửi"
    );
    assert_eq!(due(&a, start + LATE_MS + 1), None, "trễ hơn thì bỏ");
    assert_eq!(status(&a, start + LATE_MS + 1), Status::Done, "lỡ giờ");
    a.last_slot = Some(start);
    assert_eq!(due(&a, start + 1), None, "đã gửi mốc này");
    assert_eq!(next(&a, start + 1), None);
    assert_eq!(status(&a, start + 1), Status::Done);
    a.enabled = false;
    assert_eq!(status(&a, start - 1), Status::Off);
}

#[test]
fn every_n_minutes_sends_the_latest_slot_only() {
    let start = MIDNIGHT_VN;
    let mut a = ann(Repeat::Every { mins: 30 }, start);
    a.end_at = Some(start + 120 * MIN);
    assert_eq!(due(&a, start + 35 * MIN), Some(start + 30 * MIN));
    assert_eq!(
        next(&a, start + 35 * MIN),
        Some(start + 30 * MIN),
        "đang tới giờ"
    );
    a.last_slot = Some(start + 30 * MIN);
    assert_eq!(due(&a, start + 35 * MIN), None);
    assert_eq!(next(&a, start + 45 * MIN), Some(start + 60 * MIN));
    // Server tắt từ mốc 60 tới 95: không gửi bù mốc 60, gửi mốc 90.
    assert_eq!(due(&a, start + 95 * MIN), Some(start + 90 * MIN));
    assert_eq!(due(&a, start + 72 * MIN), None, "mốc 60 trễ quá 10 phút");
    // Mốc 120 = giờ kết thúc vẫn gửi; sau đó hết.
    a.last_slot = Some(start + 90 * MIN);
    assert_eq!(due(&a, start + 121 * MIN), Some(start + 120 * MIN));
    a.last_slot = Some(start + 120 * MIN);
    assert_eq!(next(&a, start + 121 * MIN), None);
    assert_eq!(status(&a, start + 121 * MIN), Status::Done);
    assert_eq!(due(&a, start + 150 * MIN), None);
}

#[test]
fn daily_uses_vietnam_time_and_skips_days_before_start() {
    // Bắt đầu 10:00 ngày 1, hằng ngày lúc 08:30: mốc đầu là 08:30 ngày 2.
    let start = MIDNIGHT_VN + 10 * 60 * MIN;
    let mut a = ann(
        Repeat::Daily {
            minute: 8 * 60 + 30,
        },
        start,
    );
    let day2 = MIDNIGHT_VN + DAY_MS + (8 * 60 + 30) * MIN;
    assert_eq!(slot_before(&a, start + 60 * MIN), None);
    assert_eq!(next(&a, start - 1), Some(day2));
    assert_eq!(next(&a, start + 60 * MIN), Some(day2));
    assert_eq!(due(&a, day2 + 5 * MIN), Some(day2));
    a.last_slot = Some(day2);
    assert_eq!(next(&a, day2 + 5 * MIN), Some(day2 + DAY_MS));
    // 20:00 ngày 3, server vừa bật lại: không gửi mốc 08:30 ngày 3.
    assert_eq!(due(&a, day2 + DAY_MS + 11 * 60 * MIN), None);
    // Bắt đầu đúng 08:30 thì gửi ngay hôm đó.
    let b = ann(
        Repeat::Daily {
            minute: 8 * 60 + 30,
        },
        day2,
    );
    assert_eq!(next(&b, day2 - MIN), Some(day2));
    assert_eq!(due(&b, day2), Some(day2));
    // 01:00 giờ Việt Nam là 18:00 UTC hôm trước.
    let c = ann(Repeat::Daily { minute: 60 }, MIDNIGHT_VN);
    assert_eq!(next(&c, MIDNIGHT_VN), Some(MIDNIGHT_VN + 60 * MIN));
}

#[test]
fn check_rejects_bad_schedules() {
    let now = MIDNIGHT_VN + 12 * 60 * MIN;
    let ok = ann(Repeat::Once, now + MIN);
    assert_eq!(check(&ok, now), Ok(()));
    let mut a = ok.clone();
    a.text = String::new();
    assert_eq!(check(&a, now), Err(AnnounceError::EmptyText));
    a.text = "x".repeat(TEXT_MAX + 1);
    assert_eq!(
        check(&a, now),
        Err(AnnounceError::TextTooLong { max: TEXT_MAX })
    );
    a.text = "x".repeat(TEXT_MAX);
    assert_eq!(check(&a, now), Ok(()));
    let mut a = ok.clone();
    a.start_at = now - LATE_MS - 1;
    assert_eq!(check(&a, now), Err(AnnounceError::StartPassed));
    a.enabled = false;
    assert_eq!(check(&a, now), Ok(()), "tắt thì giữ được");
    let mut a = ok.clone();
    a.end_at = Some(now + DAY_MS);
    assert_eq!(check(&a, now), Err(AnnounceError::EndForOnce));
    for mins in [EVERY_MIN - 1, EVERY_MAX + 1] {
        let a = ann(Repeat::Every { mins }, now);
        assert_eq!(
            check(&a, now),
            Err(AnnounceError::EveryRange {
                min: EVERY_MIN,
                max: EVERY_MAX
            })
        );
    }
    let mut a = ann(Repeat::Every { mins: 60 }, now - DAY_MS);
    assert_eq!(check(&a, now), Ok(()), "lặp thì bắt đầu trong quá khứ được");
    a.end_at = Some(now - DAY_MS);
    assert_eq!(check(&a, now), Err(AnnounceError::EndBeforeStart));
    a.end_at = Some(now - MIN);
    assert_eq!(check(&a, now), Err(AnnounceError::EndPassed));
    let a = ann(Repeat::Daily { minute: 24 * 60 }, now);
    assert_eq!(check(&a, now), Err(AnnounceError::BadTime));
    let mut a = ok.clone();
    a.mail_title = Some("  ".into());
    assert_eq!(check(&a, now), Err(AnnounceError::NeedMailTitle));
    a.mail_title = Some("t".repeat(101));
    assert_eq!(
        check(&a, now),
        Err(AnnounceError::MailTitleTooLong { max: 100 })
    );
}

#[test]
fn times_and_repeat_round_trip() {
    assert_eq!(parse_time("08:30"), Some(510));
    assert_eq!(parse_time("8:05"), Some(485));
    assert_eq!(parse_time("23:59"), Some(1439));
    for bad in ["24:00", "12:60", "12:5", "ab:cd", "", "12"] {
        assert_eq!(parse_time(bad), None, "{bad}");
    }
    assert_eq!(format_time(485), "08:05");
    for r in [
        Repeat::Once,
        Repeat::Every { mins: 45 },
        Repeat::Daily { minute: 510 },
    ] {
        assert_eq!(Repeat::from_parts(r.kind(), r.value()), Some(r));
    }
    assert_eq!(Repeat::from_parts(3, 0), None);
    assert_eq!(clean(" a\u{200B}\n  b "), "a b");
}
