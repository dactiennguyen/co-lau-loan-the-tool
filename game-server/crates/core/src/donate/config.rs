//! `[donate]` của `data/world.toml`: ngân hàng nhận, mẫu nội dung chuyển khoản, mức tiền, tỉ lệ Ken, bậc thưởng, đợt
//! khuyến mại và mốc tích luỹ.
//! Luật: docs/rules/donate.md#cấu-hình. Sửa lúc chạy bằng khoá `donate` của trang quản trị (`tuning::DONATE`).

use serde::{Deserialize, Serialize};

use crate::data::Catalog;

/// Chỗ tên tài khoản trong mẫu nội dung chuyển khoản.
pub const USERNAME_SLOT: &str = "{username}";
/// Một giao dịch lớn nhất nhận (đồng): lớn hơn là dữ liệu lạ, không ghi nhận.
pub const AMOUNT_MAX: u64 = 1_000_000_000;
/// Thưởng thêm cao nhất của một bậc, %.
pub const BONUS_PERCENT_MAX: u32 = 1_000;
/// Ken cho mỗi 1.000 đồng, cao nhất.
pub const LUONG_PER_THOUSAND_MAX: u64 = 1_000_000;
/// Số mức gợi ý trên trang web, nhiều nhất.
pub const PRESETS_MAX: usize = 12;
/// Số bậc thưởng, nhiều nhất.
pub const BONUS_TIERS_MAX: usize = 20;
/// Độ dài các ô chữ (ký tự), dài nhất.
pub const TEXT_MAX: usize = 100;
/// Số đợt khuyến mại, nhiều nhất.
pub const PROMOS_MAX: usize = 50;
/// Tên đợt khuyến mại, dài nhất (ký tự): hiện trong thư cảm ơn.
pub const PROMO_NAME_MAX: usize = 60;
/// Số mốc tích luỹ, nhiều nhất.
pub const MILESTONES_MAX: usize = 30;
/// Món quà của một mốc, nhiều nhất (một thư chứa được, `mail::ITEMS_MAX`).
pub const MILESTONE_ITEMS_MAX: usize = crate::mail::ITEMS_MAX;
/// Tổng ủng hộ của một mốc, lớn nhất (đồng).
pub const MILESTONE_AMOUNT_MAX: u64 = 1_000_000_000_000;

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

/// Một bậc thưởng: chuyển từ `min_amount` đồng trở lên thì thêm `percent`% Ken.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct BonusTier {
    pub min_amount: u64,
    pub percent: u32,
}

/// Đợt khuyến mại: giao dịch tới trong `[start, end)` (ms Unix, giờ server nhận giao dịch) được thêm `percent`% Ken thay cho
/// bậc thưởng khi cao hơn (lấy mức cao hơn, không cộng dồn; chủ game chọn 12/12). `first_only`: chỉ lần ủng hộ đầu tiên của
/// tài khoản trong đợt.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct Promo {
    /// Tên hiện trong thư cảm ơn, ví dụ "Mừng Giáng sinh".
    pub name: String,
    pub start: u64,
    pub end: u64,
    pub percent: u32,
    #[serde(default)]
    pub first_only: bool,
}

impl Promo {
    pub fn active(&self, at: u64) -> bool {
        self.start <= at && at < self.end
    }
}

/// Tổng ủng hộ của tài khoản tính trong kỳ nào (giờ Việt Nam).
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(rename_all = "snake_case")]
pub enum MilestonePeriod {
    /// Từ trước tới nay: mỗi mốc một lần cho mỗi tài khoản.
    #[default]
    All,
    /// Từ 00:00 thứ Hai: mỗi tuần nhận lại từ đầu.
    Week,
    /// Từ 00:00 ngày 1: mỗi tháng nhận lại từ đầu.
    Month,
}

/// Một mốc tích luỹ: tổng ủng hộ (đã gửi quà) của tài khoản trong kỳ vượt `amount` đồng thì nhận một thư quà riêng.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct MilestoneTier {
    pub amount: u64,
    #[serde(default)]
    pub luong: u64,
    #[serde(default)]
    pub items: Vec<crate::items::RewardItem>,
}

/// Mốc tích luỹ (`[donate.milestones]`); `tiers` trống thì tắt.
#[derive(Debug, Clone, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields, default)]
pub struct Milestones {
    pub period: MilestonePeriod,
    pub tiers: Vec<MilestoneTier>,
}

/// Nút Donate trong game (`[donate.game_button]`), bật riêng từng nền tảng; bấm thì mở cửa sổ Donate. Mặc định tắt hết
/// (chủ game chọn 14/12). Chỉ ẩn hiện nút trong game, không đụng tới trang web hay giao dịch.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields, default)]
pub struct GameButton {
    pub android: bool,
    pub ios: bool,
    /// Bản máy tính: Windows, macOS (và Linux).
    pub pc: bool,
}

impl GameButton {
    pub const ANDROID: u8 = 1;
    pub const IOS: u8 = 1 << 1;
    pub const PC: u8 = 1 << 2;

    /// Các nền tảng bật, mỗi nền tảng một bit (gói DonateButton).
    pub fn mask(self) -> u8 {
        let bit = |on: bool, bit: u8| if on { bit } else { 0 };
        bit(self.android, Self::ANDROID) | bit(self.ios, Self::IOS) | bit(self.pc, Self::PC)
    }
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
    /// Ken cho mỗi 1.000 đồng (làm tròn xuống). Không hiện trên trang web.
    pub luong_per_thousand: u64,
    /// Bậc thưởng thêm theo số tiền một lần chuyển; lấy bậc cao nhất đạt được. Không hiện trên trang web.
    pub bonus: Vec<BonusTier>,
    /// Đợt khuyến mại theo ngày giờ; trùng nhau thì lấy đợt cao nhất. Không hiện trên trang web.
    pub promos: Vec<Promo>,
    /// Quà khi tổng ủng hộ của tài khoản vượt mốc. Không hiện trên trang web.
    pub milestones: Milestones,
    /// Ken của giao dịch gửi trong thư cảm ơn (`true`) hay cộng thẳng vào nhân vật, kèm Notice nếu đang online
    /// (`false`, mặc định; chủ game chọn 13/12). Ví đầy (`wallet::fits`) thì vẫn gửi thư. Quà mốc tích luỹ luôn qua thư.
    pub via_mail: bool,
    /// Nút Donate trong game theo nền tảng.
    pub game_button: GameButton,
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
            promos: Vec::new(),
            milestones: Milestones::default(),
            via_mail: false,
            game_button: GameButton::default(),
        }
    }
}

impl DonateRules {
    /// Có đủ ngân hàng để hiện mã QR.
    pub fn has_bank(&self) -> bool {
        !self.bank.bin.is_empty() && !self.bank.account_number.is_empty()
    }

    /// Đang nhận ủng hộ: trang web hiện mã QR (`/donate/config` trả `enabled`).
    pub fn open(&self) -> bool {
        self.enabled && self.has_bank()
    }

    /// Nền tảng đang hiện nút Donate trong game (`GameButton::mask`); 0 khi donate chưa mở.
    pub fn button_mask(&self) -> u8 {
        if self.open() {
            self.game_button.mask()
        } else {
            0
        }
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
    promo_problems(r, out);
    milestone_problems(cat, r, out);
}

fn promo_problems(r: &DonateRules, out: &mut Vec<String>) {
    if r.promos.len() > PROMOS_MAX {
        out.push(format!("donate: promos tối đa {PROMOS_MAX} đợt"));
    }
    for (i, p) in r.promos.iter().enumerate() {
        let at = format!("donate: đợt {} ({})", i + 1, p.name);
        let n = p.name.trim().chars().count();
        if n == 0 || p.name.chars().count() > PROMO_NAME_MAX {
            out.push(format!("{at}: tên cần 1–{PROMO_NAME_MAX} ký tự"));
        }
        if p.start == 0 || p.end <= p.start {
            out.push(format!("{at}: giờ kết thúc phải sau giờ bắt đầu"));
        }
        if p.percent == 0 || p.percent > BONUS_PERCENT_MAX {
            out.push(format!("{at}: percent cần 1–{BONUS_PERCENT_MAX}"));
        }
    }
}

fn milestone_problems(cat: &Catalog, r: &DonateRules, out: &mut Vec<String>) {
    let tiers = &r.milestones.tiers;
    if tiers.len() > MILESTONES_MAX {
        out.push(format!("donate: milestones tối đa {MILESTONES_MAX} mốc"));
    }
    let mut seen = Vec::new();
    for t in tiers {
        let at = format!("donate: mốc {}", t.amount);
        if t.amount == 0 || t.amount > MILESTONE_AMOUNT_MAX {
            out.push(format!("{at}: amount cần 1–{MILESTONE_AMOUNT_MAX}"));
        }
        if seen.contains(&t.amount) {
            out.push(format!("{at}: mốc bị trùng"));
        }
        seen.push(t.amount);
        if t.luong == 0 && t.items.is_empty() {
            out.push(format!("{at}: quà rỗng"));
        }
        if t.luong > super::LUONG_MAIL_MAX {
            out.push(format!("{at}: luong tối đa {}", super::LUONG_MAIL_MAX));
        }
        if t.items.len() > MILESTONE_ITEMS_MAX {
            out.push(format!("{at}: tối đa {MILESTONE_ITEMS_MAX} món"));
        }
        for &crate::items::RewardItem { item: id, qty, .. } in &t.items {
            if cat.item(id).is_none() {
                out.push(format!("{at}: vật phẩm {id} không có"));
            }
            if qty == 0 {
                out.push(format!("{at}: số lượng vật phẩm {id} phải lớn hơn 0"));
            }
        }
    }
}
