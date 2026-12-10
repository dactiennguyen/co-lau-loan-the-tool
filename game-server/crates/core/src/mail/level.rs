//! Thư quà đạt cấp (docs/rules/mail.md#thư-quà-đạt-cấp): lên tới mốc cấp thì Hệ Thống gửi thư quà, như thư
//! "Quà đạt cấp 20" của game gốc (14-npc.md#hòm-thư, Ttuananh). Mỗi mốc một lần (khoá `level:<cấp>`), chỉ khi lên cấp
//! lúc chơi: nhân vật đã quá mốc từ trước không được gửi bù.

use std::collections::HashSet;

use serde::{Deserialize, Serialize};

use crate::data::{Catalog, REWARD_ITEMS_MAX, XU_MAX};
use crate::mail::{MailItem, MailText, NewMail};
use crate::welfare::Gift;

/// Một mốc của bảng `[[level_mail]]`.
#[derive(Debug, Clone, PartialEq, Eq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct LevelMail {
    pub level: u16,
    /// Xu khóa và vật phẩm; món khoá giao dịch như thư quà của game gốc, trừ món đặt không khoá (`items::RewardItem`).
    pub gift: Gift,
}

pub const MAX_ROWS: usize = 255;

/// Khoá chống trùng của thư mốc `level` (mỗi nhân vật một thư mỗi mốc, kể cả khi đã nhận rồi xoá thư).
pub fn key(level: u16) -> String {
    format!("level:{level}")
}

/// `text` dịch người gửi, tiêu đề và nội dung (`MailText::Sender`, `LevelTitle`, `LevelBody`): thư lưu câu đã dịch.
pub fn mail(cat: &Catalog, m: &LevelMail, text: impl Fn(&MailText) -> String) -> NewMail {
    let title = text(&MailText::LevelTitle { level: m.level });
    let body = text(&MailText::LevelBody { level: m.level });
    let mut out = NewMail::system(text(&MailText::Sender), title, body).with_key(key(m.level));
    out.xu_khoa = m.gift.xu_khoa;
    out.items = m
        .gift
        .items
        .iter()
        .map(|r| MailItem::grant(cat, r.grant()))
        .collect();
    out.clamped()
}

/// Thư của các mốc vừa vượt qua khi lên từ cấp `from` tới cấp `to` (mốc thấp trước). Không lên cấp thì rỗng.
pub fn due(cat: &Catalog, from: u16, to: u16, text: impl Fn(&MailText) -> String) -> Vec<NewMail> {
    cat.level_mails
        .iter()
        .filter(|m| from < m.level && m.level <= to)
        .map(|m| mail(cat, m, &text))
        .collect()
}

pub fn problems(cat: &Catalog, out: &mut Vec<String>) {
    let rows = &cat.level_mails;
    if rows.len() > MAX_ROWS {
        out.push(format!("level_mail: tối đa {MAX_ROWS} mốc"));
    }
    let top = cat.max_level();
    let mut seen = HashSet::new();
    for m in rows {
        let at = format!("level_mail {}", m.level);
        if m.level < 2 || m.level > top {
            out.push(format!("{at}: level phải từ 2 tới {top}"));
        }
        if !seen.insert(m.level) {
            out.push(format!("{at}: mốc bị trùng"));
        }
        let g = &m.gift;
        if g.is_empty() {
            out.push(format!("{at}: quà rỗng"));
        }
        if g.xu_khoa > XU_MAX {
            out.push(format!("{at}: xu_khoa quá lớn (tối đa {XU_MAX})"));
        }
        if g.items.len() > REWARD_ITEMS_MAX {
            out.push(format!("{at}: tối đa {REWARD_ITEMS_MAX} món"));
        }
        for &crate::items::RewardItem { item: id, qty, .. } in &g.items {
            if cat.item(id).is_none() {
                out.push(format!("{at}: vật phẩm {id} không có"));
            }
            if qty == 0 {
                out.push(format!("{at}: số lượng vật phẩm {id} phải lớn hơn 0"));
            }
        }
    }
}

#[cfg(test)]
mod tests;
