//! Gói Kiểm tra thiết bị (docs/rules/device.md) [project đặt]: DeviceCheck (s2c 260), DeviceReport (c2s 260).

use game_core::device::DeviceReport;

use crate::prelude::*;

/// DeviceCheck: `u8 bật (0: không kiểm, dừng kiểm lại), u16 giây kiểm lại (0: chỉ kiểm một lần)`.
pub(crate) fn check_body(on: bool, recheck_secs: u16) -> Vec<u8> {
    Writer::new().u8(on as u8).u16(recheck_secs).into_bytes()
}

/// Đọc DeviceReport: `u8 nền tảng, u32 cờ, u32 cờ đã kiểm, str phiên bản app, str máy, str hệ điều hành, str mã máy đã băm,
/// u8 n, n × str bằng chứng`, rồi làm sạch (`DeviceReport::new`, `with_machine`). `None` khi sai bố cục hay quá `EVIDENCE_MAX` dòng bằng chứng.
pub(crate) fn read_report(payload: &[u8]) -> Option<DeviceReport> {
    let mut rd = Reader::new(payload);
    let platform = rd.u8()?;
    let (flags, checked) = (rd.u32()?, rd.u32()?);
    let (version, model) = (rd.str()?, rd.str()?);
    let (os, id) = (rd.str()?, rd.str()?);
    let evidence = rd.list_u8(|rd| rd.str())?;
    if !rd.done() {
        return None;
    }
    Some(
        DeviceReport::new(platform, flags, checked, &version, &model, &evidence)?
            .with_machine(&os, &id),
    )
}

pub mod client {
    use super::*;

    /// DeviceCheck đã đọc: (bật, giây kiểm lại).
    pub fn device_check(payload: &[u8]) -> Option<(bool, u16)> {
        let mut rd = Reader::new(payload);
        let (on, secs) = (rd.flag()?, rd.u16()?);
        rd.done().then_some((on, secs))
    }

    /// Máy trong DeviceReport: tên máy, hệ điều hành, mã máy đã băm.
    #[derive(Debug, Clone, Copy, Default)]
    pub struct Machine<'a> {
        pub model: &'a str,
        pub os: &'a str,
        pub id: &'a str,
    }

    /// DeviceReport như client gửi (không làm sạch: test gửi được cả gói xấu).
    pub fn device_report(
        platform: u8,
        flags: u32,
        checked: u32,
        version: &str,
        machine: Machine<'_>,
        evidence: &[&str],
    ) -> Vec<u8> {
        let w = Writer::new()
            .u8(platform)
            .u32(flags)
            .u32(checked)
            .str(version)
            .str(machine.model)
            .str(machine.os)
            .str(machine.id)
            .u8(evidence.len().min(u8::MAX as usize) as u8);
        evidence
            .iter()
            .take(u8::MAX as usize)
            .fold(w, |w, e| w.str(e))
            .into_bytes()
    }
}

#[cfg(test)]
mod tests {
    use super::client::*;
    use super::*;
    use game_core::device::{DeviceFlag, Platform, EVIDENCE_MAX};

    #[test]
    fn report_round_trips_and_is_cleaned() {
        let body = device_report(
            1,
            DeviceFlag::Frida.bit() | 1 << 31,
            DeviceFlag::Root.bit(),
            "0.1.118",
            Machine {
                model: "Pixel 7",
                os: "Android OS 14 / API-34",
                id: "0123456789ABCDEF0123456789abcdef",
            },
            &["maps:frida-agent", "port:27042"],
        );
        let r = read_report(&body).unwrap();
        assert_eq!(r.platform, Platform::Android);
        assert_eq!(r.flags, DeviceFlag::Frida.bit(), "bit lạ bị bỏ");
        assert_eq!(r.checked, DeviceFlag::Root.bit() | DeviceFlag::Frida.bit());
        assert_eq!(
            (r.app_version.as_str(), r.model.as_str()),
            ("0.1.118", "Pixel 7")
        );
        assert_eq!(r.os, "Android OS 14 / API-34");
        assert_eq!(
            r.device_id, "0123456789abcdef0123456789abcdef",
            "mã máy về chữ thường"
        );
        assert_eq!(r.evidence, ["maps:frida-agent", "port:27042"]);
        assert_eq!(device_check(&check_body(true, 300)), Some((true, 300)));
        assert_eq!(device_check(&check_body(false, 300)), Some((false, 300)));
    }

    #[test]
    fn bad_reports_are_refused() {
        let ok = device_report(2, 0, 0, "", Machine::default(), &[]);
        assert!(read_report(&ok).is_some());
        // Thiếu byte, thừa byte.
        assert_eq!(read_report(&ok[..ok.len() - 1]), None);
        let mut long = ok.clone();
        long.push(0);
        assert_eq!(read_report(&long), None);
        // Quá số dòng bằng chứng.
        let many: Vec<String> = (0..=EVIDENCE_MAX).map(|i| format!("e{i}")).collect();
        let many: Vec<&str> = many.iter().map(String::as_str).collect();
        assert_eq!(
            read_report(&device_report(1, 0, 0, "", Machine::default(), &many)),
            None
        );
        // Chữ không phải UTF-8.
        let bad = Writer::new()
            .u8(1)
            .u32(0)
            .u32(0)
            .raw(&[0, 1, 0xff])
            .str("")
            .str("")
            .str("")
            .u8(0)
            .into_bytes();
        assert_eq!(read_report(&bad), None);
        // Mã máy sai dạng: vẫn nhận báo cáo, mã rỗng.
        for id in [
            "abc",
            "zz23456789abcdef0123456789abcdef",
            "0123456789abcdef0123456789abcdef0",
        ] {
            let m = Machine {
                id,
                ..Machine::default()
            };
            assert_eq!(
                read_report(&device_report(1, 0, 0, "", m, &[]))
                    .unwrap()
                    .device_id,
                ""
            );
        }
    }
}
