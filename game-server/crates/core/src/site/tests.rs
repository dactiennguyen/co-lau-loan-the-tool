use super::*;
use crate::data::Catalog;

fn problems_of(edit: impl FnOnce(&mut SiteRules)) -> Vec<String> {
    let mut cat = Catalog::measured();
    cat.site = SiteRules::default();
    edit(&mut cat.site);
    let mut out = Vec::new();
    config::problems(&cat, &mut out);
    out
}

#[test]
fn without_a_site_section_everything_is_open_and_nothing_is_announced() {
    let r = Catalog::measured().site;
    assert_eq!(r, SiteRules::default());
    assert!(r.login && r.register && r.downloads);
    assert!(r.android_show && r.ios_show && r.pc_show && r.mac_show);
    assert!(r.zalo_show && r.facebook_show && r.telegram_show);
    // Chưa có link nào: ba kênh cộng đồng vẫn hiện, ghi "Sắp ra mắt". TikTok thêm sau nên mặc định ẩn.
    assert!(r.zalo_url.is_empty() && r.facebook_url.is_empty() && r.telegram_url.is_empty());
    assert!(!r.tiktok_show && r.tiktok_url.is_empty());
    assert_eq!(r.notice(), None);
    assert!(problems_of(|_| {}).is_empty());
}

#[test]
fn before_the_opening_the_world_only_announces_the_open_beta() {
    let r = Catalog::builtin().site;
    // Trước ngày mở cửa web chỉ hiện hộp thông báo: đăng nhập, đăng ký, nút tải và kênh cộng đồng tắt.
    assert!(!r.login && !r.register && !r.downloads);
    assert_eq!(r.notice(), Some(("OPEN BETA", "Mở cửa lúc 12h ngày 27/12")));
    // Hai mốc đếm ngược có tên sẵn nhưng chưa có giờ: quản trị đặt giờ rồi bật.
    assert!(r.countdowns().is_empty());
    assert_eq!(
        (r.countdown1_title.as_str(), r.countdown2_title.as_str()),
        ("Open Test", "Open Alpha")
    );
    assert!(!r.zalo_show && !r.facebook_show && !r.telegram_show && !r.tiktok_show);
    // Link cộng đồng vẫn điền sẵn: quản trị bật kênh là có link ngay.
    assert!(r.zalo_url.starts_with("https://zalo.me/"));
    assert!(r.facebook_url.starts_with("https://www.facebook.com/"));
    assert!(r.telegram_url.is_empty() && r.tiktok_url.is_empty());
    // Link tải để trống: bật lại nút tải thì nút ghi "Sắp ra mắt" tới khi quản trị điền.
    for url in [&r.android_url, &r.ios_url, &r.pc_url, &r.mac_url] {
        assert!(url.is_empty());
    }
}

#[test]
fn a_notice_shows_only_when_on_and_titled() {
    let mut r = SiteRules {
        notice_title: "  OPEN BETA  ".into(),
        notice_text: "  Mở cửa 12h  ".into(),
        ..SiteRules::default()
    };
    assert_eq!(r.notice(), None);
    r.notice_show = true;
    assert_eq!(r.notice(), Some(("OPEN BETA", "Mở cửa 12h")));
    // Lời trống vẫn hiện, tiêu đề trống thì không.
    r.notice_text = "   ".into();
    assert_eq!(r.notice(), Some(("OPEN BETA", "")));
    r.notice_title = "   ".into();
    assert_eq!(r.notice(), None);
}

#[test]
fn links_must_be_https() {
    for ok in [
        "",
        "https://zalo.me/g/abc",
        "https://www.facebook.com/profile.php?id=1",
        "https://testflight.apple.com/join/ABC#x",
    ] {
        assert_eq!(url_problem(ok), None, "{ok}");
    }
    for bad in [
        "http://zalo.me/g/abc",
        "javascript:alert(1)",
        "data:text/html,x",
        "//zalo.me",
        "zalo.me/g/abc",
        "https://",
        "https:///path",
        "https://a b.com",
        "https://a.com/\"><script>",
        "https://user@evil.com",
        "https://a.com/\n",
    ] {
        assert!(url_problem(bad).is_some(), "{bad}");
    }
    let long = format!("https://a.com/{}", "x".repeat(URL_MAX));
    assert!(url_problem(&long).is_some());
}

#[test]
fn every_link_field_is_checked() {
    type Field = fn(&mut SiteRules) -> &mut String;
    let fields: [(&str, Field); 9] = [
        ("android_url", |r| &mut r.android_url),
        ("ios_url", |r| &mut r.ios_url),
        ("pc_url", |r| &mut r.pc_url),
        ("mac_url", |r| &mut r.mac_url),
        ("zalo_url", |r| &mut r.zalo_url),
        ("facebook_url", |r| &mut r.facebook_url),
        ("telegram_url", |r| &mut r.telegram_url),
        ("tiktok_url", |r| &mut r.tiktok_url),
        ("notice_url", |r| &mut r.notice_url),
    ];
    for (name, field) in fields {
        let out = problems_of(|r| *field(r) = "javascript:alert(1)".into());
        assert_eq!(out.len(), 1, "{name}: {out:?}");
        assert!(out[0].contains(name), "{out:?}");
    }
}

#[test]
fn the_notice_has_a_short_title_and_one_paragraph() {
    assert!(problems_of(|r| {
        r.notice_title = "x".repeat(NOTICE_TITLE_MAX);
        r.notice_text = "x".repeat(NOTICE_MAX);
    })
    .is_empty());
    assert_eq!(
        problems_of(|r| r.notice_title = "x".repeat(NOTICE_TITLE_MAX + 1)).len(),
        1
    );
    assert_eq!(
        problems_of(|r| r.notice_text = "x".repeat(NOTICE_MAX + 1)).len(),
        1
    );
    assert_eq!(problems_of(|r| r.notice_text = "a\nb".into()).len(), 1);
    assert_eq!(problems_of(|r| r.notice_title = "a\nb".into()).len(), 1);
    // Bật mà chưa có tiêu đề: báo, kể cả khi đã có lời; tắt thì để trống cũng được.
    assert_eq!(problems_of(|r| r.notice_show = true).len(), 1);
    assert_eq!(
        problems_of(|r| {
            r.notice_show = true;
            r.notice_text = "Mở cửa".into();
        })
        .len(),
        1
    );
    assert!(problems_of(|r| {
        r.notice_show = true;
        r.notice_title = "OPEN BETA".into();
    })
    .is_empty());
}

#[test]
fn a_saved_site_without_tiktok_keeps_the_channel_hidden() {
    // Bản `site` lưu trước khi có TikTok (dev, production 24/12) không có hai ô mới: đọc được, kênh TikTok ẩn.
    let r: SiteRules = serde_json::from_value(serde_json::json!({
        "zalo_show": true,
        "zalo_url": "https://zalo.me/g/abc",
    }))
    .expect("bản cũ đọc được");
    assert!(r.zalo_show);
    assert!(!r.tiktok_show && r.tiktok_url.is_empty());
}

#[test]
fn opening_times_are_read_as_vietnam_time() {
    // 12:00 ngày 27/12/2026 ở Việt Nam là 05:00 UTC.
    assert_eq!(vn_time_to_unix("2026-12-27T12:00"), Some(1_798_347_600));
    assert_eq!(vn_time_to_unix("1970-01-01T07:00"), None); // trước năm 2000: coi như gõ nhầm
    assert_eq!(vn_time_to_unix("2028-02-29T00:00").map(|t| t % 60), Some(0));
    for bad in [
        "",
        "2026-12-27",
        "2026-12-27 12:00",
        "2026-12-27T12:00:00",
        "2026-02-29T12:00",
        "2026-13-01T00:00",
        "2026-12-27T24:00",
        "2026-12-27T12:60",
        "2026-1a-27T12:00",
        "+026-12-27T12:00",
    ] {
        assert_eq!(vn_time_to_unix(bad), None, "{bad}");
    }
}

#[test]
fn countdowns_show_only_when_on_titled_and_timed_soonest_first() {
    let mut r = SiteRules {
        countdown1_title: "  Open Alpha ".into(),
        countdown1_at: "2027-01-03T12:00".into(),
        countdown2_title: "Open Test".into(),
        countdown2_at: "2026-12-27T12:00".into(),
        ..SiteRules::default()
    };
    assert!(r.countdowns().is_empty());
    r.countdown1_show = true;
    assert_eq!(r.countdowns(), vec![("Open Alpha", 1_798_952_400)]);
    r.countdown2_show = true;
    // Mốc gần nhất đứng đầu dù nằm ở ô thứ hai.
    assert_eq!(
        r.countdowns(),
        vec![("Open Test", 1_798_347_600), ("Open Alpha", 1_798_952_400)]
    );
    // Chỉ mở một trong hai.
    r.countdown1_show = false;
    assert_eq!(r.countdowns(), vec![("Open Test", 1_798_347_600)]);
}

#[test]
fn a_countdown_needs_a_title_and_a_readable_time() {
    assert!(problems_of(|r| {
        r.countdown1_title = "Open Test".into();
        r.countdown1_at = "2026-12-27T12:00".into();
        r.countdown1_show = true;
    })
    .is_empty());
    // Tắt thì để trống được, nhưng giờ đã ghi vẫn phải đúng dạng.
    assert!(problems_of(|r| r.countdown2_title = "Open Alpha".into()).is_empty());
    assert_eq!(
        problems_of(|r| r.countdown2_at = "27/12/2026 12:00".into()),
        vec!["site: countdown2_at phải có dạng 2026-12-27T12:00"]
    );
    assert_eq!(
        problems_of(|r| r.countdown1_show = true),
        vec![
            "site: bật countdown1 cần có countdown1_title",
            "site: bật countdown1 cần có countdown1_at"
        ]
    );
    assert_eq!(
        problems_of(|r| r.countdown2_title = "x".repeat(31)),
        vec!["site: countdown2_title tối đa 30 ký tự"]
    );
    assert_eq!(
        problems_of(|r| r.countdown1_title = "Open\nTest".into()),
        vec!["site: countdown1_title không xuống dòng"]
    );
}

#[test]
fn a_platform_turned_off_has_no_download_link_but_keeps_it() {
    let mut r = SiteRules {
        android_url: "https://a.example/app.apk".into(),
        ios_url: "https://testflight.apple.com/join/x".into(),
        pc_url: "https://a.example/Setup.exe".into(),
        ..SiteRules::default()
    };
    assert_eq!(
        r.download_urls(),
        [
            "https://a.example/app.apk",
            "https://testflight.apple.com/join/x",
            "https://a.example/Setup.exe",
            ""
        ]
    );
    r.ios_show = false;
    r.pc_show = false;
    assert_eq!(r.download_urls(), ["https://a.example/app.apk", "", "", ""]);
    // Link vẫn giữ: bật lại là có ngay.
    assert_eq!(r.ios_url, "https://testflight.apple.com/join/x");
    r.ios_show = true;
    assert_eq!(r.download_urls()[1], "https://testflight.apple.com/join/x");
}

#[test]
fn a_saved_site_without_the_platform_switches_keeps_every_platform_on() {
    // Bản `site` lưu trước 26/12 không có bốn ô *_show: nút theo link như cũ.
    let r: SiteRules =
        serde_json::from_str(r#"{"downloads": false, "pc_url": "https://a.example/Setup.exe"}"#)
            .unwrap();
    assert!(r.android_show && r.ios_show && r.pc_show && r.mac_show);
    assert_eq!(r.download_urls()[2], "https://a.example/Setup.exe");
}
