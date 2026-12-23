use super::*;

fn report(flags: u32) -> DeviceReport {
    DeviceReport::new(1, flags, 0, "0.1.118", "Pixel 7", &[]).unwrap()
}

#[test]
fn codes_and_bits_are_stable() {
    // Bit là số trên gói tin và trong database: không đổi thứ tự.
    let codes: Vec<(&str, u32)> = DeviceFlag::all().map(|f| (f.code(), f.bit())).collect();
    assert_eq!(
        codes,
        [
            ("root", 1),
            ("jailbreak", 2),
            ("emulator", 4),
            ("frida", 8),
            ("hook", 16),
            ("debugger", 32),
            ("injected_lib", 64),
            ("cheat_process", 128),
            ("sip_off", 256),
            ("system_debuggable", 512),
            ("check_crashed", 1024),
        ]
    );
    assert_eq!(DeviceFlag::known(), 0x7ff);
    assert_eq!(
        DeviceFlag::of(0b1001),
        [DeviceFlag::Root, DeviceFlag::Frida]
    );
    for p in Platform::all() {
        assert_eq!(Platform::from_id(p.id()), p);
    }
    assert_eq!(Platform::from_id(2), Platform::Ios);
    assert_eq!(Platform::from_id(200), Platform::Unknown);
}

#[test]
fn kinds_split_rooted_and_tamper() {
    assert_eq!(
        DeviceFlag::of(DeviceFlag::mask(DeviceKind::Rooted)),
        [
            DeviceFlag::Root,
            DeviceFlag::Jailbreak,
            DeviceFlag::Emulator,
            DeviceFlag::SipOff,
            DeviceFlag::SystemDebuggable
        ]
    );
    assert_eq!(
        DeviceFlag::mask(DeviceKind::Rooted)
            | DeviceFlag::mask(DeviceKind::Tamper)
            | DeviceFlag::mask(DeviceKind::Info),
        DeviceFlag::known()
    );
    assert_eq!(
        DeviceFlag::of(DeviceFlag::mask(DeviceKind::Info)),
        [DeviceFlag::CheckCrashed]
    );
    assert_eq!(
        DeviceFlag::mask(DeviceKind::Rooted) & DeviceFlag::mask(DeviceKind::Tamper),
        0
    );
}

#[test]
fn new_cleans_untrusted_input() {
    let long = "x".repeat(200);
    let ev: Vec<String> = vec![
        "maps:frida-agent".into(),
        "  maps:frida-agent ".into(),
        "".into(),
        "port:\u{0}27042\n".into(),
        long.clone(),
    ];
    let r = DeviceReport::new(3, 0xffff_ffff, 0, &long, "Win\u{7}PC", &ev).unwrap();
    assert_eq!(r.platform, Platform::Windows);
    assert_eq!(r.flags, DeviceFlag::known(), "bit lạ bị bỏ");
    assert_eq!(
        r.checked,
        DeviceFlag::known(),
        "cờ thấy thì cũng là đã kiểm"
    );
    assert_eq!(r.app_version.chars().count(), VERSION_LEN);
    assert_eq!(r.model, "WinPC");
    assert_eq!(
        r.evidence,
        [
            "maps:frida-agent".to_string(),
            "port:27042".into(),
            "x".repeat(EVIDENCE_LEN)
        ],
        "bỏ dòng trống, trùng, ký tự điều khiển; cắt dòng dài"
    );
    // Cắt theo ký tự, không theo byte (chữ có dấu không vỡ).
    assert_eq!(clean(&"ệ".repeat(100), 3), "ệệệ");
}

#[test]
fn too_many_evidence_lines_is_a_bad_packet() {
    let ev: Vec<String> = (0..EVIDENCE_MAX).map(|i| format!("e{i}")).collect();
    assert!(DeviceReport::new(1, 0, 0, "", "", &ev).is_some());
    let ev: Vec<String> = (0..=EVIDENCE_MAX).map(|i| format!("e{i}")).collect();
    assert_eq!(DeviceReport::new(1, 0, 0, "", "", &ev), None);
}

#[test]
fn guard_rate_limits_reports() {
    let mut g = Guard::default();
    assert!(g.admit(1_000), "lần đầu luôn nhận");
    assert!(!g.admit(1_000 + REPORT_GAP_MS - 1));
    assert!(g.admit(1_000 + REPORT_GAP_MS));
    let mut t = 1_000 + REPORT_GAP_MS;
    for _ in 2..REPORTS_PER_SESSION {
        t += REPORT_GAP_MS;
        assert!(g.admit(t));
    }
    assert!(!g.admit(t + 10 * REPORT_GAP_MS), "quá số báo cáo của phiên");
}

#[test]
fn guard_alerts_once_per_flag_and_warns_once() {
    let mut g = Guard::default();
    // Sạch: không cảnh báo, không nhắc.
    let v = g.judge(7, &report(0), 1);
    assert!(v.alerts.is_empty() && !v.warn);

    // Root: cảnh báo device_rooted mức Thấp, không nhắc người chơi.
    let v = g.judge(7, &report(DeviceFlag::Root.bit()), 2);
    assert_eq!(v.alerts.len(), 1);
    assert_eq!(v.alerts[0].rule, AlertRule::DeviceRooted);
    assert_eq!(v.alerts[0].severity, Severity::Low);
    assert_eq!(v.alerts[0].character_id, 7);
    assert!(!v.warn);

    // Root lại: đã ghi trong phiên, không ghi nữa. Thêm Frida: chỉ cảnh báo device_tamper mức Cao, nhắc một lần.
    let both = DeviceFlag::Root.bit() | DeviceFlag::Frida.bit();
    let v = g.judge(7, &report(both), 3);
    assert_eq!(v.alerts.len(), 1);
    assert_eq!(v.alerts[0].rule, AlertRule::DeviceTamper);
    assert_eq!(v.alerts[0].severity, Severity::High);
    assert_eq!(v.alerts[0].evidence["flags"], json!(["root", "frida"]));
    assert_eq!(v.alerts[0].evidence["platform"], "android");
    assert!(v.warn);

    // Cùng cờ: không gì. Thêm debugger (cờ mới cùng loại): ghi cập nhật, không nhắc lại.
    let v = g.judge(7, &report(both), 4);
    assert!(v.alerts.is_empty() && !v.warn);
    let v = g.judge(7, &report(both | DeviceFlag::Debugger.bit()), 5);
    assert_eq!(v.alerts.len(), 1);
    assert!(!v.warn, "một phiên chỉ nhắc một lần");
}

#[test]
fn a_failed_alert_write_is_retried_by_the_next_report() {
    let mut g = Guard::default();
    let both = DeviceFlag::Root.bit() | DeviceFlag::Frida.bit();
    let r = report(both);
    assert_eq!(g.judge(7, &r, 1).alerts.len(), 2);
    g.alert_failed(&r, AlertRule::DeviceTamper);
    let v = g.judge(7, &r, 2);
    assert_eq!(v.alerts.len(), 1, "chỉ loại ghi lỗi được ghi lại");
    assert_eq!(v.alerts[0].rule, AlertRule::DeviceTamper);
    assert!(!v.warn, "lời nhắc vẫn một lần mỗi phiên");
    assert!(g.judge(7, &r, 3).alerts.is_empty());
}

#[test]
fn a_crashed_check_is_stored_but_not_alerted() {
    let mut g = Guard::default();
    let v = g.judge(7, &report(DeviceFlag::CheckCrashed.bit()), 1);
    assert!(v.alerts.is_empty() && !v.warn);
}

#[test]
fn severity_by_flag() {
    let t = DeviceKind::Tamper;
    assert_eq!(severity(t, DeviceFlag::Debugger.bit()), Severity::Medium);
    assert_eq!(
        severity(t, DeviceFlag::CheatProcess.bit()),
        Severity::Medium
    );
    assert_eq!(severity(t, DeviceFlag::Hook.bit()), Severity::High);
    assert_eq!(severity(t, DeviceFlag::InjectedLib.bit()), Severity::High);
    assert_eq!(
        severity(DeviceKind::Rooted, DeviceFlag::Emulator.bit()),
        Severity::Low
    );
}

#[test]
fn rules_use_device_span() {
    let r = crate::alerts::AlertRules::default();
    assert_eq!(AlertRule::DeviceTamper.span_ms(&r), ALERT_SPAN_MS);
    assert_eq!(AlertRule::DeviceRooted.span_ms(&r), ALERT_SPAN_MS);
    assert_eq!(
        AlertRule::from_code("device_tamper"),
        Some(AlertRule::DeviceTamper)
    );
    assert_eq!(
        AlertRule::from_code("device_rooted"),
        Some(AlertRule::DeviceRooted)
    );
}

#[test]
fn machine_is_cleaned_and_device_id_must_be_hex() {
    let r = report(0).with_machine(" iOS\u{7} 17.5 ", "0123456789ABCDEF0123456789abcdef");
    assert_eq!(r.os, "iOS 17.5");
    assert_eq!(r.device_id, "0123456789abcdef0123456789abcdef");
    for bad in [
        "",
        "n/a",
        "0123456789abcdef",
        "g123456789abcdef0123456789abcdef",
    ] {
        assert_eq!(device_id(bad), "", "{bad}");
    }
    assert_eq!(
        report(0).with_machine(&"x".repeat(100), "").os.len(),
        OS_LEN
    );
    let e = r.evidence_json(1);
    assert_eq!(
        (e["os"].as_str(), e["deviceId"].as_str()),
        (Some("iOS 17.5"), Some(r.device_id.as_str()))
    );
}

#[test]
fn a_session_identifies_its_machine_once() {
    let mut g = Guard::default();
    assert!(g.identify());
    assert!(!g.identify());
    assert!(!report(0).scanned(), "chỉ thông tin máy: chưa kiểm cờ nào");
    assert!(report(DeviceFlag::Root.bit()).scanned());
}
