//! Danh hiệu và danh vọng của nhân vật: thẻ danh hiệu (`[[arena.titles]]` của world.toml), Sổ danh hiệu (`Player::titles`),
//! danh hiệu đang đeo và hạn, Đeo / Tháo, hết hạn, danh vọng.
//! Luật: docs/rules/arena.md#danh-hiệu, docs/rules/arena.md#danh-vọng. Hàm thuần: giờ là tham số (ms Unix).

use serde::{Deserialize, Serialize};

use crate::action::{GameError, Outcome};
use crate::common::time::DAY_MS;
use crate::data::Catalog;
use crate::model::{Character, OwnedTitle, Player};

mod messages;
#[cfg(test)]
mod tests;

pub use messages::{TitlesError, TitlesNotice};

/// Hạn dài nhất của một thẻ (kiểm dữ liệu) [project đặt].
pub const DAYS_MAX: u32 = 3650;
/// Danh vọng tối đa [project đặt]: cộng quá thì dừng ở đây (admin cũng không đặt quá).
pub const FAME_MAX: u32 = 2_000_000_000;

/// Một thẻ danh hiệu: dùng món `item` trong túi thì đeo danh hiệu `title` (mã vật phẩm danh hiệu, hình `vfx/battle/<graphic>`
/// của bảng vật phẩm client) `days` ngày. Danh hiệu vào Sổ danh hiệu: đã có và còn hạn thì cộng dồn hạn; danh hiệu khác đang
/// đeo thì ở lại trong sổ với hạn của nó [project đặt].
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct TitleCard {
    pub item: u32,
    pub title: u32,
    pub days: u32,
}

/// Thẻ của world.toml (`[[arena.titles]]`), cho test: 723–725 thẻ hạng 1–3 thưởng tuần 7 ngày [Mô tả game], 726 Dũng Sĩ
/// Lôi Đài của Cửa hàng Lôi Đài 30 ngày [Mô tả game], 737 cũng danh hiệu đó 7 ngày cho hạng 4–10 thưởng tuần, 804–815 là 12
/// danh hiệu ngoài Đấu Trường, 30 ngày (docs/remake/title-art.md#8-gắn-vào-game) [project đặt].
pub fn world_cards() -> Vec<TitleCard> {
    let card = |item, title, days| TitleCard { item, title, days };
    let mut cards = vec![
        card(723, 723, 7),
        card(724, 724, 7),
        card(725, 725, 7),
        card(726, 726, 30),
        card(737, 726, 7),
    ];
    cards.extend((804..=815).map(|id| card(id, id, 30)));
    cards
}

/// Thẻ của món `item`, nếu có.
pub fn card(cat: &Catalog, item: u32) -> Option<TitleCard> {
    cat.arena.titles.iter().find(|c| c.item == item).copied()
}

/// Mã danh hiệu có trong cấu hình (là `title` của một thẻ): admin chỉ đặt được các mã này.
pub fn is_title(cat: &Catalog, title: u32) -> bool {
    cat.arena.titles.iter().any(|c| c.title == title)
}

/// Danh hiệu đang đeo còn tác dụng lúc `now`; 0 khi không đeo hay đã hết hạn.
pub fn active(c: &Character, now: u64) -> u32 {
    if c.title != 0 && now < c.title_until {
        c.title
    } else {
        0
    }
}

/// Số ngày còn lại (làm tròn lên) của một hạn; 0 khi đã hết.
pub fn days_until(until: u64, now: u64) -> u32 {
    until.saturating_sub(now).div_ceil(DAY_MS) as u32
}

/// Số ngày còn lại (làm tròn lên) của danh hiệu đang đeo; 0 khi không có.
pub fn days_left(c: &Character, now: u64) -> u32 {
    if active(c, now) == 0 {
        return 0;
    }
    days_until(c.title_until, now)
}

/// Dòng của danh hiệu đang đeo theo `Character` (kể cả đã hết hạn).
fn worn_row(c: &Character) -> Option<OwnedTitle> {
    (c.title != 0).then_some(OwnedTitle {
        title: c.title,
        until: c.title_until,
    })
}

/// Đặt hạn của `title` trong sổ (thêm dòng nếu chưa có); sổ giữ thứ tự theo mã.
fn put(rows: &mut Vec<OwnedTitle>, title: u32, until: u64) {
    match rows.iter_mut().find(|t| t.title == title) {
        Some(t) => t.until = until,
        None => {
            rows.push(OwnedTitle { title, until });
            rows.sort_by_key(|t| t.title);
        }
    }
}

/// Đưa danh hiệu đang đeo của `Character` vào sổ với đúng hạn của nó. Hai chỗ chỉ lệch khi server bản cũ (trước giao thức
/// 14, chỉ biết `characters.title`, `title_until`) hay ai đó sửa thẳng database: khi đó nhân vật là bản mới hơn.
fn sync(p: &mut Player) {
    if let Some(w) = worn_row(&p.character) {
        put(&mut p.titles, w.title, w.until);
    }
}

/// Sổ danh hiệu lúc `now`: các danh hiệu còn hạn, theo mã (gói Titles, trang quản trị). Không sửa gì: dòng hết hạn chỉ bị
/// bỏ khỏi `Player::titles` ở lần đổi sổ kế tiếp (`expire`).
pub fn book(p: &Player, now: u64) -> Vec<OwnedTitle> {
    let mut rows = p.titles.clone();
    if let Some(w) = worn_row(&p.character) {
        put(&mut rows, w.title, w.until);
    }
    rows.retain(|t| t.title != 0 && t.until > now);
    rows.sort_by_key(|t| t.title);
    rows.dedup_by_key(|t| t.title);
    rows
}

/// Hạn của `title` trong sổ, khi có và còn hạn lúc `now`.
pub fn owned(p: &Player, title: u32, now: u64) -> Option<u64> {
    book(p, now)
        .into_iter()
        .find(|t| t.title == title)
        .map(|t| t.until)
}

/// Hạn sớm nhất trong sổ (đeo hay không): lúc server phải báo hết hạn (`server::handlers::titles`). `None` khi sổ rỗng.
pub fn next_expiry(p: &Player) -> Option<u64> {
    p.titles
        .iter()
        .copied()
        .chain(worn_row(&p.character))
        .filter(|t| t.title != 0)
        .map(|t| t.until)
        .min()
}

/// Kết quả bỏ các danh hiệu hết hạn.
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq)]
pub struct Expired {
    /// Danh hiệu đang đeo vừa hết hạn (đã tháo); 0 khi không có.
    pub worn: u32,
    /// Số dòng đã bỏ khỏi sổ (kể cả dòng đang đeo).
    pub removed: usize,
}

/// Bỏ khỏi sổ các danh hiệu đã hết hạn lúc `now` (`now ≥ hạn`); danh hiệu đang đeo hết hạn thì tháo luôn.
pub fn expire(p: &mut Player, now: u64) -> Expired {
    sync(p);
    let before = p.titles.len();
    p.titles.retain(|t| t.title != 0 && t.until > now);
    let c = &mut p.character;
    let mut worn = 0;
    if c.title != 0 && c.title_until <= now {
        worn = c.title;
        (c.title, c.title_until) = (0, 0);
    }
    Expired {
        worn,
        removed: before - p.titles.len(),
    }
}

/// `expire` cho phiên đang online (`server::handlers::titles::watch`, lúc hạn sớm nhất của sổ tới): danh hiệu đang đeo hết
/// hạn thì báo `TitlesNotice::Expired` và gửi lại CharacterInfo; sổ đổi thì gửi lại Titles.
pub fn expire_now(cat: &Catalog, p: &mut Player, now: u64, out: &mut Outcome) -> Expired {
    let e = expire(p, now);
    if e.worn != 0 {
        out.notices.push(TitlesNotice::Expired {
            title: cat.item_name(e.worn),
        });
        out.character_changed = true;
    }
    out.titles_changed |= e.removed > 0;
    e
}

/// Kết quả dùng thẻ: danh hiệu đang đeo trước đó (0 nếu không đeo hay đã hết hạn) và có phải cộng dồn hạn không.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Granted {
    pub before: u32,
    pub extended: bool,
    /// Hạn mới của danh hiệu.
    pub until: u64,
}

/// Dùng thẻ lúc `now`: danh hiệu của thẻ vào sổ (đã có và còn hạn thì hạn cộng thêm `days` ngày, không thì hạn tính từ
/// `now`) rồi được đeo. Danh hiệu khác đang đeo ở lại trong sổ với hạn của nó.
pub fn grant(p: &mut Player, card: TitleCard, now: u64) -> Granted {
    expire(p, now);
    let before = p.character.title;
    let left = owned(p, card.title, now);
    let until = left
        .unwrap_or(now)
        .saturating_add(card.days as u64 * DAY_MS);
    put(&mut p.titles, card.title, until);
    (p.character.title, p.character.title_until) = (card.title, until);
    Granted {
        before,
        extended: left.is_some(),
        until,
    }
}

/// Đeo danh hiệu `title` đang có trong sổ và còn hạn (C2S TitleWear với mã khác 0). Đang đeo đúng danh hiệu đó thì vẫn báo
/// đã đeo.
pub fn wear(
    cat: &Catalog,
    p: &mut Player,
    title: u32,
    now: u64,
    out: &mut Outcome,
) -> Result<(), GameError> {
    out.titles_changed |= expire(p, now).removed > 0;
    let Some(until) = owned(p, title, now) else {
        return Err(if title != 0 && is_title(cat, title) {
            TitlesError::NotOwned {
                title: cat.item_name(title),
            }
        } else {
            TitlesError::Unknown
        }
        .into());
    };
    (p.character.title, p.character.title_until) = (title, until);
    out.notices.push(TitlesNotice::Worn {
        title: cat.item_name(title),
    });
    out.character_changed = true;
    out.titles_changed = true;
    Ok(())
}

/// Tháo danh hiệu đang đeo (C2S TitleWear với mã 0): danh hiệu ở lại trong sổ với hạn của nó.
pub fn unwear(cat: &Catalog, p: &mut Player, now: u64, out: &mut Outcome) -> Result<(), GameError> {
    out.titles_changed |= expire(p, now).removed > 0;
    let c = &mut p.character;
    if c.title == 0 {
        return Err(TitlesError::NotWearing.into());
    }
    let title = std::mem::take(&mut c.title);
    c.title_until = 0;
    out.notices.push(TitlesNotice::Unworn {
        title: cat.item_name(title),
    });
    out.character_changed = true;
    out.titles_changed = true;
    Ok(())
}

/// Quản trị: đặt hạn của `title` trong sổ (cấp mới, gia hạn hay rút ngắn); đang đeo danh hiệu đó thì hạn đang đeo đổi theo.
pub fn set_until(p: &mut Player, title: u32, until: u64) {
    sync(p);
    put(&mut p.titles, title, until);
    if p.character.title == title {
        p.character.title_until = until;
    }
}

/// Quản trị: bỏ `title` khỏi sổ; đang đeo thì tháo. `false` khi sổ không có.
pub fn remove(p: &mut Player, title: u32) -> bool {
    sync(p);
    let before = p.titles.len();
    p.titles.retain(|t| t.title != title);
    if p.character.title == title {
        (p.character.title, p.character.title_until) = (0, 0);
    }
    p.titles.len() != before
}

/// Quản trị: đặt danh hiệu đang đeo; 0 là tháo (sổ giữ nguyên). `false` khi sổ không có `title` (không đổi gì).
pub fn set_worn(p: &mut Player, title: u32) -> bool {
    sync(p);
    if title == 0 {
        (p.character.title, p.character.title_until) = (0, 0);
        return true;
    }
    let Some(t) = p.titles.iter().find(|t| t.title == title) else {
        return false;
    };
    (p.character.title, p.character.title_until) = (t.title, t.until);
    true
}

/// Cộng danh vọng, dừng ở `FAME_MAX`.
pub fn add_fame(c: &mut Character, n: u32) {
    c.fame = c.fame.saturating_add(n).min(FAME_MAX);
}

pub(crate) fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let mut seen = std::collections::HashSet::new();
    for c in &cat.arena.titles {
        let at = format!("arena.titles item = {}", c.item);
        if cat.item(c.item).is_none() || cat.item(c.title).is_none() {
            out.push(format!(
                "{at}: vật phẩm {} hay {} không có",
                c.item, c.title
            ));
        }
        if c.title == 0 || c.title > u32::from(u16::MAX) {
            out.push(format!(
                "{at}: title {} cần 1–{} (gửi client bằng u16)",
                c.title,
                u16::MAX
            ));
        }
        if c.days == 0 || c.days > DAYS_MAX {
            out.push(format!("{at}: days cần 1–{DAYS_MAX}"));
        }
        if !seen.insert(c.item) {
            out.push(format!("{at}: trùng thẻ"));
        }
        if cat.item(c.item).is_some_and(|d| d.use_effect.is_some()) {
            out.push(format!("{at}: món đã có công dụng khác (use)"));
        }
    }
}
