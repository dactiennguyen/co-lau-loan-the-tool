//! `[referral]` của `data/world.toml`: mã giới thiệu. Luật: docs/rules/referral.md

use serde::{Deserialize, Serialize};

use crate::data::Catalog;

/// % Kim gốc cao nhất cho mỗi bên.
pub const PERCENT_MAX: u32 = 100;
/// Số ngày dài nhất của `days` và `entry_days`.
pub const DAYS_MAX: u32 = 3_650;
/// `cap` lớn nhất (Kim).
pub const CAP_MAX: u64 = super::KIM_MAX;

/// Sửa lúc chạy bằng khoá `referral` của trang quản trị (`tuning::REFERRAL`). Mặc định tắt.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(default, deny_unknown_fields)]
pub struct ReferralRules {
    /// Tắt: không nhập được mã, không ai nhận thưởng; quan hệ đã có vẫn giữ.
    pub enabled: bool,
    /// Người giới thiệu nhận chừng này % Kim gốc của mỗi lần ủng hộ. Kim gốc chưa gồm bậc thưởng và khuyến mại.
    pub percent: u32,
    /// Người nhập mã nhận thêm chừng này % Kim gốc của lần ủng hộ đó.
    pub invitee_percent: u32,
    /// Chỉ thưởng các lần ủng hộ trong chừng này ngày sau khi nhập mã; 0 là mãi mãi.
    pub days: u32,
    /// Một người giới thiệu nhận tối đa chừng này Kim từ mỗi người nhập mã; 0 là không giới hạn.
    pub cap: u64,
    /// Chỉ tài khoản tạo chưa quá chừng này ngày nhập được mã; 0 là ai cũng nhập được.
    pub entry_days: u32,
    /// Từ chối khi hai tài khoản từng vào game trên cùng một máy.
    pub block_same_device: bool,
    /// Bật: thưởng nằm trong thư, người chơi tự nhận. Tắt: cộng thẳng vào ví, người đang online thấy thông báo; ví đầy thì
    /// vẫn gửi thư.
    pub via_mail: bool,
}

impl Default for ReferralRules {
    fn default() -> Self {
        ReferralRules {
            enabled: false,
            percent: 5,
            invitee_percent: 5,
            days: 0,
            cap: 0,
            entry_days: 7,
            block_same_device: true,
            via_mail: true,
        }
    }
}

pub(crate) fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.referral;
    for (name, v) in [
        ("percent", r.percent),
        ("invitee_percent", r.invitee_percent),
    ] {
        if v > PERCENT_MAX {
            out.push(format!("referral: {name} tối đa {PERCENT_MAX}"));
        }
    }
    for (name, v) in [("days", r.days), ("entry_days", r.entry_days)] {
        if v > DAYS_MAX {
            out.push(format!("referral: {name} tối đa {DAYS_MAX}"));
        }
    }
    if r.cap > CAP_MAX {
        out.push(format!("referral: cap tối đa {CAP_MAX}"));
    }
    if r.enabled && r.percent == 0 && r.invitee_percent == 0 {
        out.push("referral: bật mã giới thiệu cần percent hay invitee_percent lớn hơn 0".into());
    }
}
