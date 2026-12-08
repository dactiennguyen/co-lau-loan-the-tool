//! `[donate]` của `data/world.toml`: ngân hàng nhận, mẫu nội dung chuyển khoản, mức tiền, tỉ lệ Lượng và bậc thưởng.
//! Luật: docs/rules/donate.md#cấu-hình. Sửa lúc chạy bằng khoá `donate` của trang quản trị (`tuning::DONATE`).

use serde::{Deserialize, Serialize};

use crate::data::Catalog;

/// Chỗ tên tài khoản trong mẫu nội dung chuyển khoản.
pub const USERNAME_SLOT: &str = "{username}";
/// Một giao dịch lớn nhất nhận (đồng): lớn hơn là dữ liệu lạ, không ghi nhận.
pub const AMOUNT_MAX: u64 = 1_000_000_000;
/// Thưởng thêm cao nhất của một bậc, %.
pub const BONUS_PERCENT_MAX: u32 = 1_000;
/// Lượng cho mỗi 1.000 đồng, cao nhất.
pub const LUONG_PER_THOUSAND_MAX: u64 = 1_000_000;
/// Số mức gợi ý trên trang web, nhiều nhất.
pub const PRESETS_MAX: usize = 12;
/// Số bậc thưởng, nhiều nhất.
pub const BONUS_TIERS_MAX: usize = 20;
/// Độ dài các ô chữ (ký tự), dài nhất.
pub const TEXT_MAX: usize = 100;

/// Tài khoản ngân hàng nhận tiền (hiện trên trang Ủng hộ và trong mã VietQR).
#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields, default)]
pub struct BankInfo {
    /// Tên ngân hàng hiện cho người chơi, ví dụ "MB Bank".
    pub name: String,
    /// Mã BIN 6 số của ngân hàng (chuẩn VietQR/NAPAS), ví dụ "970422".
    pub bin: String,
    pub account_number: String,
    /// Tên chủ tài khoản, chữ in hoa không dấu như ngân hàng ghi.
    pub account_name: String,
}

/// Một bậc thưởng: chuyển từ `min_amount` đồng trở lên thì thêm `percent`% Lượng.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct BonusTier {
    pub min_amount: u64,
    pub percent: u32,
}

/// Luật Ủng hộ. Mặc định tắt và chưa có ngân hàng: trang web hiện "chưa mở", giao dịch tới chỉ được ghi lại.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields, default)]
pub struct DonateRules {
    pub enabled: bool,
    pub bank: BankInfo,
    /// Nội dung chuyển khoản, có đúng một `{username}`, ví dụ "AHLT {username}". Phần chữ trước `{username}` cần ít
    /// nhất 2 chữ hay số để tìm được tên trong nội dung ngân hàng gửi về (docs/rules/donate.md#nội-dung-chuyển-khoản).
    pub memo_template: String,
    /// Nhận từ số này (đồng); ít hơn thì ghi lại, không gửi quà.
    pub min_amount: u64,
    /// Bước của ô nhập số tiền trên trang web (đồng).
    pub step_amount: u64,
    /// Các mức chọn nhanh trên trang web (đồng).
    pub presets: Vec<u64>,
    /// Lượng cho mỗi 1.000 đồng (làm tròn xuống). Không hiện trên trang web.
    pub luong_per_thousand: u64,
    /// Bậc thưởng thêm theo số tiền một lần chuyển; lấy bậc cao nhất đạt được. Không hiện trên trang web.
    pub bonus: Vec<BonusTier>,
}

impl Default for DonateRules {
    fn default() -> Self {
        DonateRules {
            enabled: false,
            bank: BankInfo::default(),
            memo_template: format!("AHLT {USERNAME_SLOT}"),
            min_amount: 10_000,
            step_amount: 1_000,
            presets: vec![20_000, 50_000, 100_000, 200_000, 500_000, 1_000_000],
            luong_per_thousand: 1,
            bonus: Vec::new(),
        }
    }
}

impl DonateRules {
    /// Có đủ ngân hàng để hiện mã QR.
    pub fn has_bank(&self) -> bool {
        !self.bank.bin.is_empty() && !self.bank.account_number.is_empty()
    }
}

fn digits(s: &str) -> bool {
    !s.is_empty() && s.bytes().all(|b| b.is_ascii_digit())
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let r = &cat.donate;
    let b = &r.bank;
    for (name, v) in [
        ("bank.name", &b.name),
        ("bank.account_name", &b.account_name),
        ("memo_template", &r.memo_template),
    ] {
        if v.chars().count() > TEXT_MAX {
            out.push(format!("donate: {name} dài tối đa {TEXT_MAX} ký tự"));
        }
    }
    if !b.bin.is_empty() && (b.bin.len() != 6 || !digits(&b.bin)) {
        out.push("donate: bank.bin là mã BIN 6 chữ số (ví dụ 970422)".into());
    }
    if !b.account_number.is_empty() && (b.account_number.len() > 19 || !digits(&b.account_number)) {
        out.push("donate: bank.account_number chỉ gồm chữ số, tối đa 19".into());
    }
    if r.enabled && !r.has_bank() {
        out.push("donate: bật ủng hộ cần bank.bin và bank.account_number".into());
    }
    match super::memo::Template::parse(&r.memo_template) {
        Some(_) => {}
        None => out.push(format!(
            "donate: memo_template cần đúng một {USERNAME_SLOT}, ít nhất 2 chữ hay số đứng trước nó và không có chữ dính ngay sau nó (ví dụ \"AHLT {USERNAME_SLOT}\")"
        )),
    }
    if r.min_amount == 0 || r.min_amount > AMOUNT_MAX {
        out.push(format!("donate: min_amount cần 1–{AMOUNT_MAX}"));
    }
    if r.step_amount == 0 || r.step_amount > AMOUNT_MAX {
        out.push(format!("donate: step_amount cần 1–{AMOUNT_MAX}"));
    }
    if r.presets.len() > PRESETS_MAX {
        out.push(format!("donate: presets tối đa {PRESETS_MAX} mức"));
    }
    if r.presets
        .iter()
        .any(|&p| p < r.min_amount || p > AMOUNT_MAX)
    {
        out.push(format!(
            "donate: mỗi mức của presets cần từ min_amount tới {AMOUNT_MAX}"
        ));
    }
    if r.luong_per_thousand > LUONG_PER_THOUSAND_MAX {
        out.push(format!(
            "donate: luong_per_thousand tối đa {LUONG_PER_THOUSAND_MAX}"
        ));
    }
    if r.bonus.len() > BONUS_TIERS_MAX {
        out.push(format!("donate: bonus tối đa {BONUS_TIERS_MAX} bậc"));
    }
    let mut seen = Vec::new();
    for t in &r.bonus {
        if t.percent > BONUS_PERCENT_MAX {
            out.push(format!("donate: bonus percent tối đa {BONUS_PERCENT_MAX}"));
        }
        if t.min_amount == 0 || t.min_amount > AMOUNT_MAX {
            out.push(format!("donate: bonus min_amount cần 1–{AMOUNT_MAX}"));
        }
        if seen.contains(&t.min_amount) {
            out.push(format!(
                "donate: bonus có hai bậc cùng min_amount {}",
                t.min_amount
            ));
        }
        seen.push(t.min_amount);
    }
}
