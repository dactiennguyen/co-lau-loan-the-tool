use std::net::{IpAddr, Ipv4Addr};

use super::*;
use crate::data::Catalog;
use crate::device::Platform;

fn group(name: &str, allow: bool, message: &str, packages: &[&str]) -> PackageGroup {
    PackageGroup {
        name: name.into(),
        allow,
        message: message.into(),
        packages: packages.iter().map(|p| p.to_string()).collect(),
    }
}

fn rules() -> PackageGuardRules {
    PackageGuardRules {
        enabled: true,
        android: vec![
            group(
                "Hack",
                false,
                " Gỡ app hack\r\nrồi vào lại ",
                &["catch_.me_.if_.you_.can_", "com.cih.game_cih"],
            ),
            group(
                "Nhân bản",
                true,
                "Không nên dùng app nhân bản",
                &["com.lbe.parallel.intl"],
            ),
            group("Trống", true, "Chưa có gói", &[]),
            group(
                "Hack 2",
                false,
                "Gỡ app hack\nrồi vào lại",
                &["com.cih.game_cih"],
            ),
        ],
        ios: vec![group(
            "Jailbreak",
            true,
            "Máy đã jailbreak",
            &["cydia", "sileo"],
        )],
    }
}

fn problems_of(r: PackageGuardRules) -> Vec<String> {
    let mut cat = Catalog::builtin();
    cat.package_guard = r;
    let mut out = Vec::new();
    problems(&cat, &mut out);
    out
}

fn found(list: &[&str]) -> Vec<String> {
    list.iter().map(|p| p.to_string()).collect()
}

#[test]
fn off_sends_nothing_and_matches_nothing() {
    let mut r = rules();
    r.enabled = false;
    assert_eq!(r.check(Platform::Android), None);
    assert!(!r
        .judge(Platform::Android, &found(&["com.cih.game_cih"]))
        .found());
    assert_eq!(PackageGuardRules::default().check(Platform::Android), None);
    assert!(problems_of(PackageGuardRules::default()).is_empty());
}

#[test]
fn check_sends_groups_of_the_platform_with_packages() {
    let r = rules();
    let android = r.check(Platform::Android).unwrap();
    assert_eq!(android.len(), 3, "nhóm trống không gửi");
    assert_eq!(android[0].message, "Gỡ app hack\nrồi vào lại");
    assert!(!android[0].allow);
    assert!(android[1].allow);
    assert_eq!(
        r.check(Platform::Ios).unwrap()[0].packages,
        ["cydia", "sileo"]
    );
    assert_eq!(r.check(Platform::Windows), None);
    assert_eq!(r.check(Platform::Unknown), None);
}

#[test]
fn judge_keeps_only_listed_packages() {
    let r = rules();
    let v = r.judge(
        Platform::Android,
        &found(&["com.lbe.parallel.intl", "com.other"]),
    );
    assert!(v.found());
    assert!(!v.blocked);
    assert_eq!(v.refusal, "");
    assert_eq!(
        v.groups,
        vec![HitGroup {
            name: "Nhân bản".into(),
            allow: true,
            packages: found(&["com.lbe.parallel.intl"])
        }]
    );
    assert!(!r
        .judge(Platform::Android, &found(&["com.other", "cydia"]))
        .found());
    assert!(!r.judge(Platform::Android, &[]).found());
}

#[test]
fn judge_blocks_and_joins_distinct_messages() {
    let r = rules();
    let v = r.judge(
        Platform::Android,
        &found(&["com.cih.game_cih", "com.lbe.parallel.intl"]),
    );
    assert!(v.blocked);
    assert_eq!(v.groups.len(), 3);
    assert_eq!(v.groups[0].packages, ["com.cih.game_cih"]);
    // Hai nhóm chặn cùng lời nhắn: câu từ chối chỉ có một lần.
    assert_eq!(v.refusal, "Gỡ app hack\nrồi vào lại");
    // Android phân biệt hoa thường, iOS không.
    assert!(!r
        .judge(Platform::Android, &found(&["COM.CIH.GAME_CIH"]))
        .found());
    let ios = r.judge(Platform::Ios, &found(&["Cydia"]));
    assert_eq!(ios.groups[0].packages, ["cydia"]);
    assert!(!ios.blocked);
}

#[test]
fn device_key_falls_back_to_ip() {
    let ip = IpAddr::V4(Ipv4Addr::new(1, 2, 3, 4));
    assert_eq!(device_key("ab12", ip), "ab12");
    assert_eq!(device_key("", ip), "ip:1.2.3.4");
}

#[test]
fn package_formats() {
    assert!(valid_android("com.example.app"));
    assert!(valid_android("catch_.me_.if_.you_.can_"));
    assert!(!valid_android("com"));
    assert!(!valid_android("com..app"));
    assert!(!valid_android("com.example-app"));
    assert!(!valid_android(&format!("com.{}", "a".repeat(PACKAGE_LEN))));
    assert!(valid_scheme("cydia"));
    assert!(valid_scheme("apple-magnifier"));
    assert!(valid_scheme("a1+.-"));
    assert!(!valid_scheme("Cydia"));
    assert!(!valid_scheme("1cydia"));
    assert!(!valid_scheme("cydia://"));
    assert!(!valid_scheme(""));
}

#[test]
fn limits() {
    assert!(
        problems_of(rules()).is_empty(),
        "{:?}",
        problems_of(rules())
    );
    let bad = PackageGuardRules {
        enabled: true,
        android: vec![
            group("", true, "", &["com.a.b", "com.a.b", "bad"]),
            group(
                &"n".repeat(NAME_MAX + 1),
                true,
                &"m".repeat(MESSAGE_MAX + 1),
                &[],
            ),
            group("Dòng", true, &["d"; MESSAGE_LINES_MAX + 1].join("\n"), &[]),
            group("Tab", true, "a\tb", &[]),
        ],
        ios: vec![group("Hoa", true, "x", &["Cydia"])],
    };
    let out = problems_of(bad);
    assert_eq!(out.len(), 9, "{out:?}");
    let many = PackageGuardRules {
        enabled: true,
        android: (0..=GROUPS_MAX)
            .map(|i| group(&format!("G{i}"), true, "x", &[]))
            .collect(),
        ios: vec![],
    };
    assert_eq!(problems_of(many).len(), 1);
    // Tên nhóm trùng trong một nền tảng (so sau khi bỏ khoảng trắng); khác nền tảng thì được.
    let twins = PackageGuardRules {
        enabled: true,
        android: vec![
            group("Hack", true, "x", &[]),
            group(" Hack ", true, "y", &[]),
        ],
        ios: vec![group("Hack", true, "x", &[])],
    };
    let out = problems_of(twins);
    assert_eq!(
        out,
        ["package_guard.android[2]: tên nhóm \"Hack\" trùng"],
        "{out:?}"
    );
    let packages: Vec<String> = (0..=PACKAGES_MAX).map(|i| format!("com.a.p{i}")).collect();
    let refs: Vec<&str> = packages.iter().map(String::as_str).collect();
    let big = PackageGuardRules {
        enabled: true,
        android: vec![group("A", true, "x", &refs)],
        ios: vec![],
    };
    assert_eq!(problems_of(big).len(), 1);
    // Mỗi nhóm đều trong giới hạn mà cả danh sách vượt CHECK_BYTES_MAX.
    let long: Vec<String> = (0..PACKAGES_MAX)
        .map(|i| format!("com.{}.p{i:02}", "a".repeat(PACKAGE_LEN - 10)))
        .collect();
    let refs: Vec<&str> = long.iter().map(String::as_str).collect();
    let huge = PackageGuardRules {
        enabled: true,
        android: (0..GROUPS_MAX)
            .map(|i| group(&format!("G{i}"), true, "x", &refs))
            .collect(),
        ios: vec![],
    };
    assert!(huge.check_bytes(Platform::Android) > CHECK_BYTES_MAX);
    let out = problems_of(huge);
    assert_eq!(out.len(), 1, "{out:?}");
    assert!(out[0].contains("byte"), "{out:?}");
}
