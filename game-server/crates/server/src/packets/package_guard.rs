//! Gói App nguy hiểm (docs/rules/package-guard.md) [project đặt 27/12]: PackageCheck (s2c 360), PackageReport (c2s 360).

use game_core::package_guard::{CheckGroup, REPORT_MAX};

use crate::prelude::*;

/// PackageCheck: `u8 n, n × (str lời nhắn, u8 cho vào game, u8 m, m × str gói)`. Giới hạn số nhóm, số gói đã kiểm ở cấu
/// hình (`package_guard::problems`).
pub(crate) fn check_body(groups: &[CheckGroup]) -> Vec<u8> {
    let w = Writer::new().u8(groups.len().min(u8::MAX as usize) as u8);
    groups
        .iter()
        .take(u8::MAX as usize)
        .fold(w, |w, g| {
            let w = w
                .str(&g.message)
                .u8(g.allow as u8)
                .u8(g.packages.len().min(u8::MAX as usize) as u8);
            g.packages
                .iter()
                .take(u8::MAX as usize)
                .fold(w, |w, p| w.str(p))
        })
        .into_bytes()
}

/// Đọc PackageReport: `u8 n, n × str gói`. Bỏ khoảng trắng hai đầu, bỏ dòng rỗng. `None` khi sai bố cục hay quá
/// `REPORT_MAX` gói (client đúng không gửi thế).
pub(crate) fn read_report(payload: &[u8]) -> Option<Vec<String>> {
    let mut rd = Reader::new(payload);
    let found = rd.list_u8(|rd| rd.str())?;
    if !rd.done() || found.len() > REPORT_MAX {
        return None;
    }
    Some(
        found
            .iter()
            .map(|p| p.trim().to_string())
            .filter(|p| !p.is_empty())
            .collect(),
    )
}

pub mod client {
    use super::*;

    /// Một nhóm của PackageCheck đã đọc: (lời nhắn, cho vào game, các gói).
    pub type Group = (String, bool, Vec<String>);

    pub fn package_check(payload: &[u8]) -> Option<Vec<Group>> {
        let mut rd = Reader::new(payload);
        let groups = rd.list_u8(|rd| {
            let message = rd.str()?;
            let allow = rd.flag()?;
            let packages = rd.list_u8(|rd| rd.str())?;
            Some((message, allow, packages))
        })?;
        rd.done().then_some(groups)
    }

    /// PackageReport như client gửi.
    pub fn package_report(found: &[&str]) -> Vec<u8> {
        let w = Writer::new().u8(found.len().min(u8::MAX as usize) as u8);
        found
            .iter()
            .take(u8::MAX as usize)
            .fold(w, |w, p| w.str(p))
            .into_bytes()
    }
}

#[cfg(test)]
mod tests {
    use super::client::*;
    use super::*;

    #[test]
    fn check_round_trips() {
        let groups = vec![
            CheckGroup {
                message: "Gỡ app hack\nrồi vào lại".into(),
                allow: false,
                packages: vec!["catch_.me_.if_.you_.can_".into(), "com.cih.game_cih".into()],
            },
            CheckGroup {
                message: "Không nên dùng app nhân bản".into(),
                allow: true,
                packages: vec!["com.lbe.parallel.intl".into()],
            },
        ];
        let got = package_check(&check_body(&groups)).unwrap();
        assert_eq!(got.len(), 2);
        assert_eq!(got[0].0, "Gỡ app hack\nrồi vào lại");
        assert!(!got[0].1);
        assert_eq!(got[0].2, ["catch_.me_.if_.you_.can_", "com.cih.game_cih"]);
        assert!(got[1].1);
    }

    #[test]
    fn check_bytes_is_the_body_length() {
        use game_core::device::Platform;
        use game_core::package_guard::{PackageGroup, PackageGuardRules};
        let rules = PackageGuardRules {
            enabled: true,
            android: vec![
                PackageGroup {
                    name: "Hack".into(),
                    allow: false,
                    message: "  Gỡ app hack\r\nrồi vào lại ".into(),
                    packages: vec!["com.cih.game_cih".into(), "cn.mc.sq".into()],
                },
                PackageGroup {
                    name: "Trống".into(),
                    allow: true,
                    message: "Không gửi".into(),
                    packages: vec![],
                },
            ],
            ios: vec![],
        };
        let body = check_body(&rules.check(Platform::Android).unwrap());
        assert_eq!(body.len(), rules.check_bytes(Platform::Android));
    }

    #[test]
    fn report_reads_and_limits() {
        assert_eq!(read_report(&package_report(&[])), Some(vec![]));
        assert_eq!(
            read_report(&package_report(&[" com.a.b ", "", "cydia"])),
            Some(vec!["com.a.b".to_string(), "cydia".to_string()])
        );
        let many: Vec<String> = (0..=REPORT_MAX).map(|i| format!("com.a.p{i}")).collect();
        let refs: Vec<&str> = many.iter().map(String::as_str).collect();
        assert_eq!(
            read_report(&package_report(&refs[..REPORT_MAX])).map(|v| v.len()),
            Some(REPORT_MAX)
        );
        assert_eq!(read_report(&package_report(&refs)), None);
        let mut extra = package_report(&["com.a.b"]);
        extra.push(0);
        assert_eq!(read_report(&extra), None);
        assert_eq!(read_report(&[]), None);
    }
}
