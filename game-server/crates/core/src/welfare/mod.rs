//! Phúc lợi: Điểm danh tháng, Quà thăng cấp, Quà online, chấm đỏ. Luật: docs/rules/welfare.md
//! Hàm chỉ đổi `Player` (`Player::welfare`, túi, Xu khóa); server chạy trong `Store::update_player`, nên một mốc
//! không nhận được hai lần kể cả khi hai gói tới cùng lúc (khoá dòng nhân vật). Giờ là ms Unix, ngày theo giờ Việt Nam.

mod config;
mod messages;

pub use config::*;
pub use messages::{GiftPart, PartName, WelfareError, WelfareNotice};

use crate::action::{GameError, Notice, Outcome};
use crate::common::{days_in_month, Date};
use crate::data::Catalog;
use crate::items::{self, Grant};
use crate::model::{Player, Welfare};
use crate::wallet::{self, Currency};

/// Việc trong gói WelfareResult; 1–3 cũng là phần của gói WelfareClaim.
pub const CHECK_IN: u8 = 0;
pub const MONTH: u8 = 1;
pub const LEVEL: u8 = 2;
pub const ONLINE: u8 = 3;

/// Mã mốc 0 trong WelfareClaim: mọi mốc đang nhận được của phần đó ("Nhận quà" của game gốc).
pub const ALL: u32 = 0;

/// Trạng thái mốc, như game gốc.
pub const NOT_YET: u8 = 0;
pub const READY: u8 = 1;
pub const CLAIMED: u8 = 2;

/// Chỉ số quà ngày khi không điểm danh được.
pub const NO_PICK: u8 = u8::MAX;

/// Bit của gói WelfareDots. Bit 0 và 3 như `s2c/1279` của game gốc; bit 1, 2 của project.
pub const DOT_ONLINE: u8 = 1 << 0;
pub const DOT_LEVEL: u8 = 1 << 1;
pub const DOT_MONTH: u8 = 1 << 2;
pub const DOT_CHECK_IN: u8 = 1 << 3;

pub const DAY_MS: u64 = 86_400_000;
const VN_MS: u64 = 7 * 3_600_000;

/// Ngày theo giờ Việt Nam, như `Date::today_vn` của nhiệm vụ hằng ngày.
pub fn day_of(now: u64) -> Date {
    Date::from_days(((now + VN_MS) / DAY_MS) as i64)
}

/// 00:00 giờ Việt Nam của ngày chứa `now`.
pub fn day_start(now: u64) -> u64 {
    ((now + VN_MS) / DAY_MS * DAY_MS).saturating_sub(VN_MS)
}

/// 00:00 hôm sau: điểm danh lại được, phút online về 0.
pub fn next_reset(now: u64) -> u64 {
    day_start(now) + DAY_MS
}

fn month_key(d: Date) -> u32 {
    d.year.max(0) as u32 * 100 + d.month
}

fn rows(cat: &Catalog, part: u8) -> Option<&[Milestone]> {
    let r = &cat.welfare;
    match part {
        MONTH => Some(&r.month),
        LEVEL => Some(&r.level),
        ONLINE => Some(&r.online),
        _ => None,
    }
}

/// Sang tháng hay ngày mới thì bỏ phần cũ.
fn roll(w: &mut Welfare, now: u64) {
    let today = day_of(now);
    if w.month != month_key(today) {
        w.month = month_key(today);
        w.days = 0;
        w.month_claimed.clear();
    }
    if w.online_day != Some(today) {
        w.online_day = Some(today);
        w.online_secs = 0;
        w.online_claimed.clear();
    }
}

/// Cộng thời gian online từ `since` tới `now` vào `w` (chỉ phần của hôm nay). Trả mốc mới cho lần cộng sau: phần
/// lẻ dưới một giây giữ lại, không mất.
pub fn credit(w: &mut Welfare, since: u64, now: u64) -> u64 {
    roll(w, now);
    let start = since.max(day_start(now)).min(now);
    let secs = (now - start) / 1000;
    w.online_secs = (w.online_secs as u64 + secs).min(u32::MAX as u64) as u32;
    start + secs * 1000
}

/// ms online hôm nay: phần đã cộng và phần của phiên đang chạy từ `since` (không đổi `w`).
pub fn online_ms(w: &Welfare, since: Option<u64>, now: u64) -> u64 {
    let stored = if w.online_day == Some(day_of(now)) {
        w.online_secs as u64 * 1000
    } else {
        0
    };
    stored + since.map_or(0, |s| now.saturating_sub(s.max(day_start(now))))
}

pub fn online_minutes(w: &Welfare, since: Option<u64>, now: u64) -> u32 {
    (online_ms(w, since, now) / 60_000).min(u32::MAX as u64) as u32
}

/// Mặt nạ ngày và mốc đã nhận của tháng này.
fn month_of(w: &Welfare, now: u64) -> (u32, &[u32]) {
    if w.month == month_key(day_of(now)) {
        (w.days, &w.month_claimed)
    } else {
        (0, &[])
    }
}

fn online_claimed(w: &Welfare, now: u64) -> &[u32] {
    if w.online_day == Some(day_of(now)) {
        &w.online_claimed
    } else {
        &[]
    }
}

pub fn checked_today(w: &Welfare, now: u64) -> bool {
    let (days, _) = month_of(w, now);
    days & (1 << (day_of(now).day - 1)) != 0
}

/// Số ngày đã điểm danh, cấp, hay số phút online hôm nay.
pub fn progress(part: u8, level: u16, w: &Welfare, since: Option<u64>, now: u64) -> u32 {
    match part {
        MONTH => month_of(w, now).0.count_ones(),
        LEVEL => level as u32,
        ONLINE => online_minutes(w, since, now),
        _ => 0,
    }
}

fn claimed_of(part: u8, w: &Welfare, now: u64) -> &[u32] {
    match part {
        MONTH => month_of(w, now).1,
        LEVEL => &w.level_claimed,
        ONLINE => online_claimed(w, now),
        _ => &[],
    }
}

/// `(mốc, trạng thái)` theo thứ tự trong `world.toml`.
pub fn statuses<'a>(
    cat: &'a Catalog,
    part: u8,
    level: u16,
    w: &Welfare,
    since: Option<u64>,
    now: u64,
) -> Vec<(&'a Milestone, u8)> {
    let have = progress(part, level, w, since, now);
    let claimed = claimed_of(part, w, now);
    rows(cat, part)
        .unwrap_or_default()
        .iter()
        .map(|m| {
            let s = if claimed.contains(&m.id) {
                CLAIMED
            } else if have >= m.need {
                READY
            } else {
                NOT_YET
            };
            (m, s)
        })
        .collect()
}

/// Chấm đỏ của nút Phúc lợi.
pub fn dots(cat: &Catalog, level: u16, w: &Welfare, since: Option<u64>, now: u64) -> u8 {
    let mut m = 0;
    if !cat.welfare.day.is_empty() && !checked_today(w, now) {
        m |= DOT_CHECK_IN;
    }
    for (part, bit) in [(MONTH, DOT_MONTH), (LEVEL, DOT_LEVEL), (ONLINE, DOT_ONLINE)] {
        if statuses(cat, part, level, w, since, now)
            .iter()
            .any(|(_, s)| *s == READY)
        {
            m |= bit;
        }
    }
    m
}

/// Lúc sớm nhất sau `now` chấm đỏ có thể đổi mà không có gói nào: 00:00 hôm sau, hay lúc đủ phút của mốc online kế
/// tiếp (chỉ khi đang online, `since`). Lên cấp đi qua `update_player` nên server tự thấy.
pub fn next_change(cat: &Catalog, w: &Welfare, since: Option<u64>, now: u64) -> Option<u64> {
    if !cat.welfare.enabled() {
        return None;
    }
    let mut t = next_reset(now);
    if since.is_some() {
        let have = online_ms(w, since, now);
        let claimed = online_claimed(w, now);
        for m in &cat.welfare.online {
            let need = m.need as u64 * 60_000;
            if have < need && !claimed.contains(&m.id) {
                t = t.min(now + (need - have));
            }
        }
    }
    Some(t)
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Row {
    pub id: u32,
    pub need: u32,
    pub status: u8,
    pub gift: Gift,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Part {
    pub part: u8,
    pub name: PartName,
    /// "2026-11", "-", "2026-11-20" như kỳ của game gốc.
    pub period: String,
    pub progress: u32,
    pub rows: Vec<Row>,
}

/// Nội dung bảng Phúc lợi (gói WelfareInfo).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct View {
    pub month: String,
    pub checked_today: bool,
    pub day: u8,
    pub month_days: u8,
    /// Bit `ngày − 1`.
    pub days: u32,
    pub reset_at: u64,
    pub gifts: Vec<Gift>,
    pub parts: Vec<Part>,
}

pub fn view(cat: &Catalog, p: &Player, since: Option<u64>, now: u64) -> View {
    let w = &p.welfare;
    let level = p.character.level;
    let today = day_of(now);
    let month = format!("{:04}-{:02}", today.year, today.month);
    let periods = [
        (MONTH, PartName::Month, month.clone()),
        (LEVEL, PartName::Level, "-".to_string()),
        (
            ONLINE,
            PartName::Online,
            format!("{:04}-{:02}-{:02}", today.year, today.month, today.day),
        ),
    ];
    let parts = periods
        .into_iter()
        .map(|(part, name, period)| Part {
            part,
            name,
            period,
            progress: progress(part, level, w, since, now),
            rows: statuses(cat, part, level, w, since, now)
                .into_iter()
                .map(|(m, status)| Row {
                    id: m.id,
                    need: m.need,
                    status,
                    gift: m.gift.clone(),
                })
                .collect(),
        })
        .collect();
    View {
        month,
        checked_today: checked_today(w, now),
        day: today.day as u8,
        month_days: days_in_month(today.year, today.month) as u8,
        days: month_of(w, now).0,
        reset_at: next_reset(now),
        gifts: cat.welfare.day.clone(),
        parts,
    }
}

/// Kết quả một lần bấm (gói WelfareResult).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Done {
    pub what: u8,
    pub ok: bool,
    /// Cùng lời với thông báo (`WelfareNotice`); server dịch khi ghi gói.
    pub text: Notice,
    /// Chỉ số quà ngày vừa nhận; `NO_PICK` khi không phải điểm danh hay không được.
    pub pick: u8,
    pub claimed: Vec<u32>,
}

impl Done {
    fn refused(what: u8, text: WelfareNotice) -> Self {
        Done {
            what,
            ok: false,
            text: text.into(),
            pick: NO_PICK,
            claimed: Vec::new(),
        }
    }
}

/// Cả hoặc không gì. Xu khóa vượt trần hay túi đầy thì không đổi gì và trả câu báo.
fn give(cat: &Catalog, p: &mut Player, g: &Gift, out: &mut Outcome) -> Result<(), GameError> {
    if !wallet::fits(&p.character, Currency::XuKhoa, g.xu_khoa) {
        return Err(wallet::over_cap(Currency::XuKhoa).into());
    }
    if !g.items.is_empty() {
        let grants: Vec<Grant> = g
            .items
            .iter()
            .map(|&(id, qty)| Grant::locked(id, qty))
            .collect();
        if !items::give(cat, p, &grants) {
            return Err(crate::action::CommonError::FullBag.into());
        }
        out.bag_changed = true;
    }
    if g.xu_khoa > 0 {
        wallet::gain(&mut p.character, Currency::XuKhoa, g.xu_khoa);
        out.character_changed = true;
    }
    Ok(())
}

/// Quà ngày bốc theo mã nhân vật, ngày và `seed` của server: túi đầy rồi điểm danh lại vẫn ra đúng món đó, không bốc
/// lại được.
pub fn day_pick(n: usize, character_id: i64, today: Date, seed: u64) -> usize {
    let day = today.year.max(0) as u64 * 10_000 + today.month as u64 * 100 + today.day as u64;
    let mut rng = crate::rng::Rng::new(
        (character_id as u64).wrapping_mul(0x9E37_79B9_7F4A_7C15) ^ (day << 16) ^ seed,
    );
    rng.below(n.max(1))
}

pub fn check_in(
    cat: &Catalog,
    p: &mut Player,
    now: u64,
    seed: u64,
    out: &mut Outcome,
) -> Result<Done, GameError> {
    let gifts = &cat.welfare.day;
    if gifts.is_empty() {
        return Err(WelfareError::Closed.into());
    }
    roll(&mut p.welfare, now);
    let today = day_of(now);
    let bit = 1u32 << (today.day - 1);
    if p.welfare.days & bit != 0 {
        out.notices.push(WelfareNotice::Checked);
        return Ok(Done::refused(CHECK_IN, WelfareNotice::Checked));
    }
    let pick = day_pick(gifts.len(), p.character.id, today, seed);
    let g = &gifts[pick];
    if let Err(e) = give(cat, p, g, out) {
        let n = WelfareNotice::Refused {
            reason: Box::new(e),
        };
        out.notices.push(n.clone());
        return Ok(Done::refused(CHECK_IN, n));
    }
    p.welfare.days |= bit;
    let claimed = month_auto(cat, p, now, out);
    Ok(Done {
        what: CHECK_IN,
        ok: true,
        text: WelfareNotice::CheckedIn {
            day: today.day,
            gift: g.text(cat),
        }
        .into(),
        pick: pick as u8,
        claimed,
    })
}

/// Mốc tháng tự nhận lúc điểm danh đủ ngày, như game gốc: client 1.1.2 không có gói nhận mốc tháng, hộp mốc ghi "Tự
/// nhận khi điểm danh đủ N ngày trong tháng" (`com.g.g.sql.a(FF)Z` 0x2f51244, docs/app/events/18-players-checkin.md).
/// Mốc không trao được (túi đầy, Xu khóa vượt trần) giữ trạng thái nhận được: lần điểm danh sau trao tiếp, WelfareClaim
/// phần 1 vẫn nhận được. Trả mã các mốc vừa trao.
fn month_auto(cat: &Catalog, p: &mut Player, now: u64, out: &mut Outcome) -> Vec<u32> {
    let ready: Vec<&Milestone> = statuses(cat, MONTH, p.character.level, &p.welfare, None, now)
        .into_iter()
        .filter(|(_, s)| *s == READY)
        .map(|(m, _)| m)
        .collect();
    let mut claimed = Vec::new();
    for m in ready {
        match give(cat, p, &m.gift, out) {
            Ok(()) => {
                claimed.push(m.id);
                out.notices.push(WelfareNotice::MonthReward {
                    need: m.need,
                    gift: m.gift.text(cat),
                });
            }
            Err(e) => out.notices.push(WelfareNotice::Refused {
                reason: Box::new(e),
            }),
        }
    }
    p.welfare.month_claimed.extend(&claimed);
    claimed
}

/// `id` là `ALL` hay mã một mốc của phần. Mốc không nhận được (túi đầy, Xu khóa vượt trần) giữ trạng thái nhận
/// được, lần sau nhận tiếp.
pub fn claim(
    cat: &Catalog,
    p: &mut Player,
    part: u8,
    id: u32,
    since: Option<u64>,
    now: u64,
    out: &mut Outcome,
) -> Result<Done, GameError> {
    let (Some(_), Some(name)) = (rows(cat, part), PartName::of(part)) else {
        return Err(WelfareError::NoPart { part }.into());
    };
    roll(&mut p.welfare, now);
    let all = statuses(cat, part, p.character.level, &p.welfare, since, now);
    let targets: Vec<&Milestone> = if id == ALL {
        all.iter()
            .filter(|(_, s)| *s == READY)
            .map(|(m, _)| *m)
            .collect()
    } else {
        let Some(&(m, s)) = all.iter().find(|(m, _)| m.id == id) else {
            return Err(WelfareError::NoMilestone { id, part: name }.into());
        };
        let refused = match s {
            CLAIMED => Some(WelfareNotice::Already),
            NOT_YET => Some(WelfareNotice::NotYet),
            _ => None,
        };
        if let Some(text) = refused {
            out.notices.push(text.clone());
            return Ok(Done::refused(part, text));
        }
        vec![m]
    };
    if targets.is_empty() {
        out.notices.push(WelfareNotice::Nothing);
        return Ok(Done::refused(part, WelfareNotice::Nothing));
    }
    let mut claimed = Vec::new();
    let mut skipped = 0;
    let mut reason = None;
    for m in targets {
        match give(cat, p, &m.gift, out) {
            Ok(()) => claimed.push(m.id),
            Err(e) => {
                skipped += 1;
                reason.get_or_insert(e);
            }
        }
    }
    let w = &mut p.welfare;
    match part {
        MONTH => w.month_claimed.extend(&claimed),
        LEVEL => w.level_claimed.extend(&claimed),
        _ => w.online_claimed.extend(&claimed),
    }
    let n = claimed.len() as u32;
    let text = match reason {
        None => WelfareNotice::Claimed { n },
        Some(e) if n == 0 => WelfareNotice::Refused {
            reason: Box::new(e),
        },
        Some(e) => WelfareNotice::ClaimedSome {
            n,
            skipped,
            reason: Box::new(e),
        },
    };
    out.notices.push(text.clone());
    Ok(Done {
        what: part,
        ok: n > 0,
        text: text.into(),
        pick: NO_PICK,
        claimed,
    })
}

#[cfg(test)]
mod tests;
