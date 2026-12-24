//! Nạp Kim (docs/rules/donate.md): người chơi mở cửa sổ Nạp Kim trong game, chuyển khoản theo mã VietQR với nội dung có
//! tên tài khoản, dịch vụ báo biến động số dư gọi webhook, server ghi lại từng giao dịch và cộng Kim cho nhân vật của
//! tài khoản (hoặc gửi thư kèm Kim). Mã vẫn mang tên `donate` từ thời nút này còn tên Donate.
//!
//! Luật thuần ở đây: trạng thái giao dịch, quyết định ghi nhận (`decide`), số Kim (`quote`: bậc thưởng hay đợt khuyến
//! mại, lấy mức cao hơn), thư (`thank_mail`), mốc tích luỹ (`milestone_window`, `crossed`, `milestone_mail`).
//! Ghi database và gửi thư: `game_server::donate`.

mod config;
pub mod memo;
mod messages;
mod webhook;

pub use config::*;
pub use messages::{DonateError, DonateText};
pub use webhook::*;

use strum::EnumIter;

use crate::action::Translate;
use crate::common::time::{DAY_MS, VN_OFFSET_MS};
use crate::common::Date;
use crate::data::Catalog;
use crate::mail::{MailItem, MailText, NewMail};

/// Kim của một thư, nhiều nhất (như thư quản trị viên gửi).
pub const KIM_MAIL_MAX: u64 = 1_000_000_000;
/// Độ dài mã giao dịch và nội dung lưu lại, dài nhất (ký tự).
pub const TX_ID_MAX: usize = 120;
pub const DESCRIPTION_MAX: usize = 500;
pub const NOTE_MAX: usize = 255;

/// Trạng thái một giao dịch. Mã (`code`) lưu trong database và trả ra API.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, EnumIter)]
pub enum DonationStatus {
    /// Đang gửi quà (hay lần gửi trước dừng giữa chừng: gửi lại an toàn, thư có khoá chống trùng).
    Processing,
    Credited,
    /// Nội dung không có tên tài khoản nào khớp.
    NoMatch,
    /// Tài khoản chưa tạo nhân vật.
    NoCharacter,
    BelowMin,
    /// Nhận lúc đang tắt ủng hộ.
    Disabled,
    /// Tiền ra khỏi tài khoản: chỉ ghi lại.
    Outgoing,
    /// Số tiền lạ hay gửi thư lỗi.
    Failed,
    /// Quản trị viên bỏ qua.
    Ignored,
}

impl DonationStatus {
    pub fn code(self) -> &'static str {
        match self {
            Self::Processing => "processing",
            Self::Credited => "credited",
            Self::NoMatch => "no_match",
            Self::NoCharacter => "no_character",
            Self::BelowMin => "below_min",
            Self::Disabled => "disabled",
            Self::Outgoing => "outgoing",
            Self::Failed => "failed",
            Self::Ignored => "ignored",
        }
    }

    pub fn from_code(s: &str) -> Option<Self> {
        use strum::IntoEnumIterator;
        Self::iter().find(|v| v.code() == s)
    }

    /// Quản trị viên chọn được người nhận rồi gửi quà (giao dịch chưa có người nhận chắc chắn, chưa gửi).
    pub fn assignable(self) -> bool {
        matches!(
            self,
            Self::NoMatch | Self::NoCharacter | Self::BelowMin | Self::Disabled
        )
    }

    /// Gửi lại cho đúng nhân vật đã chọn (lần trước dừng giữa chừng hay lỗi).
    pub fn retryable(self) -> bool {
        matches!(self, Self::Processing | Self::Failed)
    }

    /// Cần quản trị viên xem (thống kê "đang chờ").
    pub fn pending(self) -> bool {
        self.assignable() || self.retryable()
    }

    /// Mã các trạng thái `pending` (câu SQL).
    pub fn pending_codes() -> Vec<&'static str> {
        use strum::IntoEnumIterator;
        Self::iter()
            .filter(|s| s.pending())
            .map(|s| s.code())
            .collect()
    }
}

impl crate::action::Msg for DonationStatus {
    fn key(&self) -> &'static str {
        match self {
            Self::Processing => "donate.status.processing",
            Self::Credited => "donate.status.credited",
            Self::NoMatch => "donate.status.no_match",
            Self::NoCharacter => "donate.status.no_character",
            Self::BelowMin => "donate.status.below_min",
            Self::Disabled => "donate.status.disabled",
            Self::Outgoing => "donate.status.outgoing",
            Self::Failed => "donate.status.failed",
            Self::Ignored => "donate.status.ignored",
        }
    }
}

/// Một giao dịch ngân hàng báo về.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct BankTx {
    pub tx_id: String,
    pub description: String,
    /// Đồng; số âm hay quá `AMOUNT_MAX` là dữ liệu lạ.
    pub amount: i64,
    /// Tiền vào (`IN`) hay ra.
    pub incoming: bool,
}

/// Một giao dịch đã ghi.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Donation {
    pub id: u64,
    pub tx_id: String,
    pub description: String,
    pub amount: u64,
    pub incoming: bool,
    pub status: DonationStatus,
    /// Tên tài khoản tìm được trong nội dung (hay quản trị viên chọn).
    pub username: Option<String>,
    pub character_id: Option<i64>,
    /// Kim gửi (hay sẽ gửi) kèm thư, đã gồm thưởng.
    pub kim: u64,
    pub bonus_percent: u32,
    /// Tên đợt khuyến mại cho `bonus_percent` (`None`: bậc thưởng hay không thưởng).
    pub promo: Option<String>,
    pub note: Option<String>,
    /// Quản trị viên đã gửi tay hay bỏ qua.
    pub actor: Option<String>,
    pub created_at: u64,
    pub updated_at: u64,
}

impl Donation {
    /// Khoá chống trùng của thư cảm ơn: một giao dịch không gửi hai thư cho một nhân vật.
    pub fn mail_key(&self) -> String {
        mail_key(&self.tx_id)
    }
}

pub fn mail_key(tx_id: &str) -> String {
    format!("donate:{tx_id}")
}

/// Số Kim của một lần ủng hộ.
#[derive(Debug, Clone, PartialEq, Eq, Default)]
pub struct Quote {
    pub kim: u64,
    pub bonus_percent: u32,
    /// Đợt khuyến mại cho `bonus_percent`; `None` khi bậc thưởng cao hơn hay bằng.
    pub promo: Option<String>,
}

/// Các đợt `first_only` đang chạy lúc `at` (vị trí trong `r.promos`): server hỏi database tài khoản đã ủng hộ trong đợt
/// chưa rồi đưa vào [`quote`].
pub fn first_only_promos(r: &DonateRules, at: u64) -> Vec<usize> {
    r.promos
        .iter()
        .enumerate()
        .filter(|(_, p)| p.first_only && p.active(at))
        .map(|(i, _)| i)
        .collect()
}

/// Kim gốc của `amount` đồng, chưa gồm bậc thưởng hay khuyến mại (làm tròn xuống).
fn base(r: &DonateRules, amount: u64) -> u128 {
    amount as u128 * r.kim_per_thousand as u128 / 1000
}

/// Kim gốc của `amount` đồng (thưởng mã giới thiệu tính trên số này), tối đa `KIM_MAIL_MAX`.
pub fn base_kim(r: &DonateRules, amount: u64) -> u64 {
    base(r, amount).min(KIM_MAIL_MAX as u128) as u64
}

/// Đợt khuyến mại `percent` cao nhất đang chạy lúc `at` mà tài khoản còn được (bỏ đợt `first_only` có `used(i)`); bằng
/// nhau thì đợt đứng trước trong danh sách. [`quote`] so nó với bậc thưởng; cửa sổ Nạp Kim gửi nó cho client.
pub fn best_promo(r: &DonateRules, at: u64, used: impl Fn(usize) -> bool) -> Option<&Promo> {
    r.promos
        .iter()
        .enumerate()
        .filter(|(i, p)| p.active(at) && !(p.first_only && used(*i)))
        .fold(None::<&Promo>, |best, (_, p)| match best {
            Some(b) if b.percent >= p.percent => Some(b),
            _ => Some(p),
        })
}

/// `amount` đồng tới lúc `at` ra Kim: `kim_per_thousand` mỗi 1.000 đồng (làm tròn xuống), cộng `percent`% của mức cao
/// hơn giữa bậc thưởng cao nhất đạt được và đợt khuyến mại cao nhất đang chạy (không cộng dồn; bằng nhau thì tính là
/// bậc thưởng), làm tròn xuống, tối đa `KIM_MAIL_MAX`. `used(i)`: tài khoản đã ủng hộ trong đợt `first_only` thứ `i`
/// (đợt đó không tính).
pub fn quote(r: &DonateRules, amount: u64, at: u64, used: impl Fn(usize) -> bool) -> Quote {
    let base = base(r, amount);
    let tier = r
        .bonus
        .iter()
        .filter(|t| amount >= t.min_amount)
        .max_by_key(|t| t.min_amount)
        .map_or(0, |t| t.percent);
    let (bonus_percent, promo) = match best_promo(r, at, used) {
        Some(p) if p.percent > tier => (p.percent, Some(p.name.clone())),
        _ => (tier, None),
    };
    let total = base + base * bonus_percent as u128 / 100;
    Quote {
        kim: total.min(KIM_MAIL_MAX as u128) as u64,
        bonus_percent,
        promo,
    }
}

/// Người nhận tìm được cho một giao dịch.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum Recipient {
    /// Không có tên trong nội dung, không có tài khoản, hay nhiều tài khoản cùng khớp.
    None,
    NoCharacter {
        username: String,
    },
    Character {
        username: String,
        id: i64,
    },
}

/// Kết quả xét một giao dịch: trạng thái ghi lại, người nhận, số Kim, ghi chú.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Decision {
    pub status: DonationStatus,
    pub username: Option<String>,
    pub character_id: Option<i64>,
    pub quote: Quote,
    pub note: Option<String>,
}

/// Xét giao dịch `tx` tới lúc `at` với người nhận `to`. `Processing` là cần gửi quà. `used`: như [`quote`].
pub fn decide(
    r: &DonateRules,
    tx: &BankTx,
    to: &Recipient,
    at: u64,
    used: impl Fn(usize) -> bool,
) -> Decision {
    let amount = u64::try_from(tx.amount).unwrap_or(0);
    let (username, character_id) = match to {
        Recipient::None => (None, None),
        Recipient::NoCharacter { username } => (Some(username.clone()), None),
        Recipient::Character { username, id } => (Some(username.clone()), Some(*id)),
    };
    let quote = quote(r, amount, at, used);
    let mut d = Decision {
        status: DonationStatus::Processing,
        username,
        character_id,
        quote,
        note: None,
    };
    d.status = if !tx.incoming {
        d.quote = Quote::default();
        DonationStatus::Outgoing
    } else if amount == 0 || amount > AMOUNT_MAX {
        d.quote = Quote::default();
        // Không giữ người nhận: dòng này không bao giờ được gửi lại (gửi lại sẽ thành thư 0 Kim).
        d.username = None;
        d.character_id = None;
        // Ghi chú cho người vận hành (trang quản trị), không phải lời cho người chơi.
        d.note = Some(format!("amount={}", tx.amount));
        DonationStatus::Failed
    } else {
        match to {
            Recipient::None => DonationStatus::NoMatch,
            Recipient::NoCharacter { .. } => DonationStatus::NoCharacter,
            Recipient::Character { .. } if !r.enabled => DonationStatus::Disabled,
            Recipient::Character { .. } if amount < r.min_amount => DonationStatus::BelowMin,
            Recipient::Character { .. } => DonationStatus::Processing,
        }
    };
    d
}

/// Thư cảm ơn kèm `kim` Kim cho lần ủng hộ `amount` đồng (có `promo` thì thêm câu đợt khuyến mại); khoá chống trùng
/// theo mã giao dịch.
pub fn thank_mail(
    tx_id: &str,
    amount: u64,
    kim: u64,
    promo: Option<&str>,
    text: Translate,
) -> NewMail {
    let amount = crate::wallet::amount_text(amount);
    let body = match promo {
        Some(p) => DonateText::MailBodyPromo {
            amount,
            promo: p.to_string(),
        },
        None => DonateText::MailBody { amount },
    };
    NewMail {
        kim,
        ..NewMail::system(
            text(&MailText::Sender),
            text(&DonateText::MailTitle),
            text(&body),
        )
    }
    .with_key(mail_key(tx_id))
    .clamped()
}

/// Notice khi Kim của giao dịch được cộng thẳng (`DonateRules::via_mail` tắt).
pub fn credited_notice(amount: u64, kim: u64, promo: Option<&str>) -> DonateText {
    let amount = crate::wallet::amount_text(amount);
    let kim = crate::wallet::amount_text(kim);
    match promo {
        Some(p) => DonateText::CreditedPromo {
            amount,
            kim,
            promo: p.to_string(),
        },
        None => DonateText::Credited { amount, kim },
    }
}

/// Kỳ tính tổng của mốc tích luỹ chứa lúc `at`: mã kỳ (trong khoá thư), `[from, to)` ms Unix.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct MilestoneWindow {
    /// `all`, `w2026-12-07` (thứ Hai đầu tuần), `m2026-12`.
    pub key: String,
    pub from: u64,
    pub to: u64,
}

/// 00:00 giờ Việt Nam của ngày `d`, ms Unix.
fn vn_start(d: Date) -> u64 {
    (d.days().max(0) as u64 * DAY_MS).saturating_sub(VN_OFFSET_MS)
}

pub fn milestone_window(period: MilestonePeriod, at: u64) -> MilestoneWindow {
    let today = Date::from_days(crate::common::time::vn_day(at));
    match period {
        MilestonePeriod::All => MilestoneWindow {
            key: "all".into(),
            from: 0,
            to: u64::MAX,
        },
        MilestonePeriod::Week => {
            let monday = crate::activity::week_of(today);
            let from = vn_start(monday);
            MilestoneWindow {
                key: format!("w{:04}-{:02}-{:02}", monday.year, monday.month, monday.day),
                from,
                to: from + 7 * DAY_MS,
            }
        }
        MilestonePeriod::Month => {
            let first = Date { day: 1, ..today };
            let next = if first.month == 12 {
                Date {
                    year: first.year + 1,
                    month: 1,
                    day: 1,
                }
            } else {
                Date {
                    month: first.month + 1,
                    ..first
                }
            };
            MilestoneWindow {
                key: format!("m{:04}-{:02}", first.year, first.month),
                from: vn_start(first),
                to: vn_start(next),
            }
        }
    }
}

/// Mốc vượt qua khi tổng ủng hộ trong kỳ đi từ `before` lên `after` (`before < amount ≤ after`), mốc nhỏ trước.
pub fn crossed(r: &DonateRules, before: u64, after: u64) -> Vec<&MilestoneTier> {
    let mut out: Vec<&MilestoneTier> = r
        .milestones
        .tiers
        .iter()
        .filter(|t| before < t.amount && t.amount <= after)
        .collect();
    out.sort_by_key(|t| t.amount);
    out
}

/// Khoá chống trùng của thư mốc: mỗi nhân vật một thư mỗi mốc mỗi kỳ (kể cả khi đã xoá thư, hay hai giao dịch cùng vượt
/// một mốc).
pub fn milestone_key(window: &str, amount: u64) -> String {
    format!("donate_ms:{window}:{amount}")
}

/// Thư quà mốc `t` của kỳ `window`.
pub fn milestone_mail(cat: &Catalog, t: &MilestoneTier, window: &str, text: Translate) -> NewMail {
    let body = DonateText::MilestoneBody {
        amount: crate::wallet::amount_text(t.amount),
    };
    NewMail {
        kim: t.kim,
        items: t
            .items
            .iter()
            .map(|r| MailItem::grant(cat, r.grant()))
            .collect(),
        ..NewMail::system(
            text(&MailText::Sender),
            text(&DonateText::MilestoneTitle),
            text(&body),
        )
    }
    .with_key(milestone_key(window, t.amount))
    .clamped()
}

/// Cắt chuỗi còn tối đa `max` ký tự.
pub fn cut(s: &str, max: usize) -> String {
    s.chars().take(max).collect()
}

#[cfg(test)]
mod tests;
