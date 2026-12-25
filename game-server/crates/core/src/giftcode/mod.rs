//! Mã quà tặng (`docs/rules/giftcode.md`): mã dùng chung khai trong `world.toml` (`[[gift_code]]`) và lô mã dùng một
//! lần (trong database), quà gửi vào hòm thư, mỗi nhân vật một lần (khoá chống trùng của thư `gift:<MÃ>`,
//! `gift-batch:<lô>`).
//!
//! Đo trên game gốc (G1, `docs/app/events/14-npc.md#mã-quà-tặng`): mã không phân biệt hoa thường và bỏ dấu cách hai
//! đầu, tối đa 32 ký tự; 10 lần sai liền thì chặn 5 phút; giữa hai lần nhập có khoảng tối thiểu (1,5–8 giây).

use std::collections::HashSet;
use std::time::{Duration, Instant};

use serde::{Deserialize, Serialize};

use crate::action::{GameError, Translate};
use crate::common::time::{vn_date_minute, vn_date_start, DAY_MS};
use crate::common::Date;
use crate::data::Catalog;
use crate::items::Grant;
use crate::mail::{MailItem, MailText, NewMail};

mod messages;
pub use messages::{GiftCodeError, GiftCodeNotice};

/// Ô mã của client nhận tối đa 32 ký tự (`setMaxLength(32)`). [Đọc code G1]
pub const CODE_MAX: usize = 32;
/// Số lần sai liền thì bị chặn. [Đo G1, Cẩm nang]
pub const WRONG_MAX: u32 = 10;
/// Chặn bao lâu sau lần sai thứ `WRONG_MAX`. [Đo G1: còn chặn lúc 3 phút 10 giây, hết lúc 6 phút 10 giây; Cẩm nang 5 phút]
pub const LOCK: Duration = Duration::from_secs(5 * 60);
/// Khoảng tối thiểu giữa hai lần nhập. [project: game gốc chặn ở 1,5 giây, cho qua ở 8 giây]
pub const GAP: Duration = Duration::from_secs(3);

/// Số nhân vật tối đa trong `characters` của một mã.
pub const CHARACTERS_MAX: usize = 200;
/// Số mã tối đa của một lô.
pub const BATCH_MAX: u32 = 10_000;
/// Tiền tố của mã trong lô: 0–12 ký tự `A–Z 0–9 -`.
pub const PREFIX_MAX: usize = 12;
/// Phần ngẫu nhiên của mã trong lô: 6–20 ký tự.
pub const RANDOM_MIN: usize = 6;
pub const RANDOM_MAX: usize = 20;
/// Chữ của phần ngẫu nhiên: bỏ 0, O, 1, I, L cho khỏi nhầm khi đọc.
pub const ALPHABET: &[u8] = b"ABCDEFGHJKMNPQRSTUVWXYZ23456789";
const _: () = assert!(PREFIX_MAX + RANDOM_MAX <= CODE_MAX);

/// Một mã trong `world.toml`.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct GiftCode {
    /// Chữ hoa, không dấu cách (người chơi gõ thế nào cũng được đưa về dạng này).
    pub code: String,
    /// Tiêu đề thư quà (như "Quà Alpha Test Ngày 1" của game gốc).
    pub title: String,
    #[serde(default)]
    pub body: String,
    #[serde(default)]
    pub xu: u64,
    #[serde(default)]
    pub kim: u64,
    /// `[mã vật phẩm, số lượng]` là món khoá (như thư quà của game gốc); `[mã, số lượng, false]` là món không khoá
    /// (project).
    #[serde(default)]
    pub items: Vec<GiftItem>,
    /// Lúc kết thúc (giờ Việt Nam): `yyyy-MM-dd HH:mm` là hết hạn đúng lúc đó; `yyyy-MM-dd` là dùng được hết ngày đó. Không
    /// khai là vĩnh viễn.
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub until: Option<String>,
    /// Cấp tối thiểu. [project]
    #[serde(default)]
    pub min_level: u16,
    /// Lúc bắt đầu dùng được (giờ Việt Nam): `yyyy-MM-dd HH:mm`, hay `yyyy-MM-dd` là từ 00:00 ngày đó. Không khai là dùng
    /// được ngay. [project]
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub from: Option<String>,
    /// Tổng số lượt của cả server (ai nhập trước được trước); 0 là không giới hạn. [project]
    #[serde(default, skip_serializing_if = "is_zero")]
    pub max_uses: u32,
    /// Chỉ các nhân vật này dùng được (mã nhân vật); trống là mọi người. [project]
    #[serde(default, skip_serializing_if = "Vec::is_empty")]
    pub characters: Vec<i64>,
    /// Tài khoản quản trị đánh dấu clone (`Account::clone`) không dùng được mã này. [project]
    #[serde(default, skip_serializing_if = "std::ops::Not::not")]
    pub no_clone: bool,
}

impl GiftCode {
    /// Lúc bắt đầu, ms Unix; không khai thì `None`.
    pub fn start_ms(&self) -> Option<u64> {
        self.from.as_deref().and_then(start_of)
    }

    /// Lúc hết hạn, ms Unix (đúng lúc đó là hết); không khai (vĩnh viễn) thì `None`.
    pub fn end_ms(&self) -> Option<u64> {
        self.until.as_deref().and_then(end_of)
    }

    pub fn expired(&self, now: u64) -> bool {
        self.end_ms().is_some_and(|end| now >= end)
    }
}

/// `yyyy-MM-dd HH:mm`, hay `yyyy-MM-dd` (00:00 ngày đó).
fn start_of(s: &str) -> Option<u64> {
    vn_date_minute(s).or_else(|| vn_date_start(Date::parse(s)?))
}

/// `yyyy-MM-dd HH:mm`, hay `yyyy-MM-dd` (hết ngày đó, tức 00:00 hôm sau).
fn end_of(s: &str) -> Option<u64> {
    vn_date_minute(s).or_else(|| Some(vn_date_start(Date::parse(s)?)? + DAY_MS))
}

/// Một món quà của mã: `[mã vật phẩm, số lượng]` (khoá) hay `[mã, số lượng, khoá]`. Ghi lại thì món khoá vẫn là hai số,
/// nên world.toml và bản sửa cũ giữ nguyên dạng.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct GiftItem {
    pub id: u32,
    pub qty: u16,
    pub locked: bool,
}

impl GiftItem {
    pub fn locked(id: u32, qty: u16) -> Self {
        GiftItem {
            id,
            qty,
            locked: true,
        }
    }

    pub fn free(id: u32, qty: u16) -> Self {
        GiftItem {
            id,
            qty,
            locked: false,
        }
    }

    pub fn grant(&self) -> Grant {
        Grant {
            locked: self.locked,
            ..Grant::new(self.id, self.qty)
        }
    }
}

impl Serialize for GiftItem {
    fn serialize<S: serde::Serializer>(&self, s: S) -> Result<S::Ok, S::Error> {
        if self.locked {
            (self.id, self.qty).serialize(s)
        } else {
            (self.id, self.qty, false).serialize(s)
        }
    }
}

impl<'de> Deserialize<'de> for GiftItem {
    fn deserialize<D: serde::Deserializer<'de>>(d: D) -> Result<Self, D::Error> {
        #[derive(Deserialize)]
        #[serde(untagged)]
        enum Raw {
            Two(u32, u16),
            Three(u32, u16, bool),
        }
        Ok(
            match Raw::deserialize(d).map_err(|_| {
                serde::de::Error::custom(
                    "món quà là [mã vật phẩm, số lượng] hay [mã, số lượng, khoá]",
                )
            })? {
                Raw::Two(id, qty) => GiftItem::locked(id, qty),
                Raw::Three(id, qty, locked) => GiftItem { id, qty, locked },
            },
        )
    }
}

fn is_zero(v: &u32) -> bool {
    *v == 0
}

/// Mã người chơi gõ, đưa về dạng so sánh: bỏ dấu cách hai đầu, chữ hoa.
pub fn normalize(code: &str) -> String {
    code.trim().to_uppercase()
}

pub fn find<'a>(cat: &'a Catalog, code: &str) -> Option<&'a GiftCode> {
    cat.gift_codes.iter().find(|g| g.code == code)
}

/// Khoá chống trùng của thư quà: mỗi nhân vật nhận mỗi mã một lần.
pub fn mail_key(code: &str) -> String {
    format!("gift:{code}")
}

/// Khoá thư quà của lô `batch`: mỗi nhân vật một mã của lô (`per_character`), hay mỗi mã một khoá (một nhân vật
/// dùng được nhiều mã của lô, mỗi mã vẫn chỉ một lần).
pub fn batch_key(batch: i64, per_character: bool, code: &str) -> String {
    if per_character {
        format!("gift-batch:{batch}")
    } else {
        format!("gift-batch:{batch}:{code}")
    }
}

/// Mã ngẫu nhiên của lô: tiền tố rồi `len` chữ của `ALPHABET`.
pub fn random_code(prefix: &str, len: usize, rng: &mut crate::rng::Rng) -> String {
    let mut s = String::with_capacity(prefix.len() + len);
    s.push_str(prefix);
    for _ in 0..len {
        s.push(ALPHABET[rng.below(ALPHABET.len())] as char);
    }
    s
}

/// Kiểm tiền tố và độ dài phần ngẫu nhiên của lô.
pub fn batch_shape_problem(prefix: &str, len: usize) -> Option<String> {
    if prefix.chars().count() > PREFIX_MAX
        || !prefix
            .chars()
            .all(|c| c.is_ascii_uppercase() || c.is_ascii_digit() || c == '-')
    {
        return Some(format!("Tiền tố cần 0–{PREFIX_MAX} ký tự A–Z, 0–9, dấu -"));
    }
    if !(RANDOM_MIN..=RANDOM_MAX).contains(&len) {
        return Some(format!(
            "Phần ngẫu nhiên cần {RANDOM_MIN}–{RANDOM_MAX} ký tự"
        ));
    }
    // PREFIX_MAX + RANDOM_MAX = CODE_MAX: mã của lô luôn vừa ô nhập của client.
    None
}

/// Mã chặn tài khoản clone (`no_clone`) mà tài khoản đang nhập là clone: `Err(NotForClone)`. Gọi trước [`redeem`]; chỉ
/// cần đọc dấu clone của tài khoản khi mã có `no_clone` ([`GiftCode::no_clone`]).
pub fn clone_check(g: &GiftCode, clone: bool) -> Result<(), GameError> {
    if g.no_clone && clone {
        return Err(GiftCodeError::NotForClone.into());
    }
    Ok(())
}

/// Kiểm mã còn dùng được với nhân vật này lúc `now` (ms Unix): giờ kết thúc, giờ bắt đầu, người được dùng, cấp. `Ok` là
/// thư quà cần gửi, khoá `gift:<MÃ>`. Tổng số lượt và mã đã dùng chưa thì database kiểm lúc gửi
/// (`GiftStore::claim_gift`). `text` dịch tên người gửi (`MailText::Sender`).
pub fn redeem(
    cat: &Catalog,
    g: &GiftCode,
    character_id: i64,
    level: u16,
    now: u64,
    text: Translate,
) -> Result<NewMail, GameError> {
    if g.expired(now) {
        return Err(GiftCodeError::Expired.into());
    }
    if g.start_ms().is_some_and(|start| now < start) {
        return Err(GiftCodeError::NotYet.into());
    }
    if !g.characters.is_empty() && !g.characters.contains(&character_id) {
        return Err(GiftCodeError::NotYours.into());
    }
    if level < g.min_level {
        return Err(GiftCodeError::LowLevel.into());
    }
    let mut m = NewMail::system(text(&MailText::Sender), g.title.clone(), g.body.clone())
        .with_key(mail_key(&g.code));
    (m.xu, m.kim) = (g.xu, g.kim);
    m.items = g
        .items
        .iter()
        .map(|i| MailItem::grant(cat, i.grant()))
        .collect();
    Ok(m.clamped())
}

/// Đếm lần sai và khoảng giữa hai lần nhập của một lần đăng nhập (một kết nối). [Đo G1: đếm theo lần đăng nhập]
#[derive(Debug, Clone, Default)]
pub struct Guard {
    wrong: u32,
    locked_until: Option<Instant>,
    last: Option<Instant>,
}

/// Kết quả một lần nhập, để `Guard` đếm.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Outcome {
    /// Mã không có: cộng một lần sai.
    Unknown,
    /// Mã có (dùng được, đã dùng, hết hạn, chưa đủ cấp): số lần sai về 0. [project: G1 chưa phân biệt]
    Known,
}

impl Guard {
    /// Đang bị chặn hay nhập quá nhanh thì `Err(TooFast)`. Lần bị từ chối không kéo dài thời gian chặn. [Đo G1]
    pub fn check(&mut self, now: Instant) -> Result<(), GameError> {
        if self.locked_until.is_some_and(|t| now < t) {
            return Err(GiftCodeError::TooFast.into());
        }
        if self.last.is_some_and(|t| now.duration_since(t) < GAP) {
            return Err(GiftCodeError::TooFast.into());
        }
        self.last = Some(now);
        Ok(())
    }

    pub fn record(&mut self, outcome: Outcome, now: Instant) {
        match outcome {
            Outcome::Known => self.wrong = 0,
            Outcome::Unknown => {
                self.wrong += 1;
                if self.wrong >= WRONG_MAX {
                    self.wrong = 0;
                    self.locked_until = Some(now + LOCK);
                }
            }
        }
    }
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let mut seen = HashSet::new();
    for g in &cat.gift_codes {
        let at = format!("gift_code {}", g.code);
        if g.code.is_empty() || g.code.chars().count() > CODE_MAX {
            out.push(format!("{at}: mã phải có 1 tới {CODE_MAX} ký tự"));
        }
        if g.code != normalize(&g.code) || g.code.chars().any(char::is_whitespace) {
            out.push(format!("{at}: mã phải là chữ hoa, không có dấu cách"));
        }
        if !seen.insert(g.code.clone()) {
            out.push(format!("{at}: mã bị trùng"));
        }
        gift_problems(cat, &at, g, out);
    }
}

/// Phần quà, thời gian, giới hạn của một mã (cả mẫu của lô; mã không kiểm ở đây).
pub fn gift_problems(cat: &Catalog, at: &str, g: &GiftCode, out: &mut Vec<String>) {
    if g.title.trim().is_empty() {
        out.push(format!("{at}: thiếu tiêu đề thư"));
    }
    time_problems(at, g.from.as_deref(), g.until.as_deref(), out);
    if g.characters.len() > CHARACTERS_MAX {
        out.push(format!("{at}: tối đa {CHARACTERS_MAX} nhân vật"));
    }
    if g.characters.iter().any(|&id| id <= 0) {
        out.push(format!("{at}: mã nhân vật phải lớn hơn 0"));
    }
    if g.items.len() > crate::mail::ITEMS_MAX {
        out.push(format!("{at}: tối đa {} vật phẩm", crate::mail::ITEMS_MAX));
    }
    for &GiftItem { id, qty, .. } in &g.items {
        if cat.item(id).is_none() {
            out.push(format!("{at}: không có vật phẩm {id}"));
        }
        if qty == 0 {
            out.push(format!("{at}: số lượng vật phẩm {id} phải lớn hơn 0"));
        }
    }
    if [g.xu, g.kim].iter().any(|&v| v > crate::data::XU_MAX) {
        out.push(format!("{at}: tiền tối đa {}", crate::data::XU_MAX));
    }
    if g.xu == 0 && g.kim == 0 && g.items.is_empty() {
        out.push(format!("{at}: mã không có quà"));
    }
}

/// Lúc bắt đầu, kết thúc của một mã hay lô: đúng dạng, bắt đầu trước kết thúc.
pub fn time_problems(at: &str, from: Option<&str>, until: Option<&str>, out: &mut Vec<String>) {
    let end = until.map(end_of);
    let start = from.map(start_of);
    for (name, bad) in [
        ("until", end.is_some_and(|t| t.is_none())),
        ("from", start.is_some_and(|t| t.is_none())),
    ] {
        if bad {
            out.push(format!(
                "{at}: {name} phải là yyyy-MM-dd HH:mm hay yyyy-MM-dd (giờ Việt Nam)"
            ));
        }
    }
    if let (Some(Some(a)), Some(Some(b))) = (start, end) {
        if a >= b {
            out.push(format!(
                "{at}: lúc bắt đầu (from) phải trước lúc kết thúc (until)"
            ));
        }
    }
}

#[cfg(test)]
mod tests;
