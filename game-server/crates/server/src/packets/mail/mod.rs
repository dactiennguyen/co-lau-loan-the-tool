//! Gói hòm thư (README.md, bảng giao thức).

use game_core::mail::{Mail, MailItem};

use crate::packets::gear::stat_lines;
use crate::prelude::*;

fn header(w: Writer, m: &Mail, now: u64) -> Writer {
    w.u64(m.id)
        .str(&m.title)
        .str(&m.sender)
        .u8(m.read as u8)
        .u8(m.has_gift() as u8)
        .u8(m.claimed as u8)
        .u8(m.expired(now) as u8)
        .u64(m.sent_at)
        .u64(m.expires_at.unwrap_or(0))
}

pub(crate) fn list_body(mails: &[Mail], now: u64) -> Vec<u8> {
    mails
        .iter()
        .take(u8::MAX as usize)
        .fold(Writer::new().u8(mails.len().min(255) as u8), |w, m| {
            header(w, m, now)
        })
        .into_bytes()
}

pub(crate) fn new_body(m: &Mail, now: u64) -> Vec<u8> {
    header(Writer::new(), m, now).into_bytes()
}

pub(crate) fn content_body(cat: &Catalog, m: &Mail, now: u64) -> Vec<u8> {
    let w = Writer::new()
        .u64(m.id)
        .str(&m.title)
        .str(&m.body)
        .str(&m.sender)
        .u8(m.claimed as u8)
        .u8(m.expired(now) as u8)
        .u64(m.xu)
        .u64(m.xu_khoa)
        .u64(m.luong)
        .u8(m.items.len() as u8);
    m.items
        .iter()
        .fold(w, |w, it| mail_item(cat, w, it))
        .into_bytes()
}

/// Một món của MailContent, MailSentList: `u32 mã, str tên, u16 số lượng, u8 khoá, u8 cấp cường hoá, u8 hệ,
/// u8 phẩm chất`, rồi chỉ số món ([`stat_lines`]). Cải trang có hạn mang số ngày trong tên (`costume::name`).
pub(crate) fn mail_item(cat: &Catalog, w: Writer, it: &MailItem) -> Writer {
    let w = w
        .u32(it.item_id)
        .str(&game_core::costume::name(cat, it.item_id, it.term))
        .u16(it.qty)
        .u8(it.locked as u8)
        .u8(it.plus)
        .u8(it.element)
        .u8(it.quality);
    stat_lines(cat, w, it.item_id, it.roll, it.quality, it.plus)
}

pub(crate) fn result_body(id: u64, ok: bool) -> Vec<u8> {
    Writer::new().u64(id).u8(ok as u8).into_bytes()
}

pub(crate) fn unread_body(any: bool) -> Vec<u8> {
    vec![any as u8]
}

pub mod client {
    use super::*;

    pub fn mail_id(id: u64) -> Vec<u8> {
        id.to_be_bytes().to_vec()
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct MailHeader {
        pub id: u64,
        pub title: String,
        pub sender: String,
        pub read: bool,
        pub has_gift: bool,
        pub claimed: bool,
        pub expired: bool,
        pub sent_at: u64,
        pub expires_at: u64,
    }

    fn read_header(rd: &mut Reader) -> Option<MailHeader> {
        Some(MailHeader {
            id: rd.u64()?,
            title: rd.str()?,
            sender: rd.str()?,
            read: rd.u8()? != 0,
            has_gift: rd.u8()? != 0,
            claimed: rd.u8()? != 0,
            expired: rd.u8()? != 0,
            sent_at: rd.u64()?,
            expires_at: rd.u64()?,
        })
    }

    pub fn mail_list(payload: &[u8]) -> Option<Vec<MailHeader>> {
        let mut rd = Reader::new(payload);
        let v = rd.list_u8(|rd| read_header(rd))?;
        rd.done().then_some(v)
    }

    pub fn mail_new(payload: &[u8]) -> Option<MailHeader> {
        let mut rd = Reader::new(payload);
        let h = read_header(&mut rd)?;
        rd.done().then_some(h)
    }

    /// Một món trong thư: `(mã, tên, số lượng, khoá)`, cấp cường hoá, hệ, phẩm chất và chỉ số món.
    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct MailItemRow {
        pub item_id: u32,
        pub name: String,
        pub qty: u16,
        pub locked: bool,
        pub plus: u8,
        pub element: u8,
        pub quality: u8,
        /// `(mã chỉ số it0, tổng)`.
        pub stats: Vec<(u8, u32)>,
    }

    /// Một món của MailContent, MailSentList.
    pub(crate) fn read_mail_item(rd: &mut Reader) -> Option<MailItemRow> {
        Some(MailItemRow {
            item_id: rd.u32()?,
            name: rd.str()?,
            qty: rd.u16()?,
            locked: rd.u8()? != 0,
            plus: rd.u8()?,
            element: rd.u8()?,
            quality: rd.u8()?,
            stats: crate::packets::gear::client::read_stat_lines(rd)?,
        })
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct MailContent {
        pub id: u64,
        pub title: String,
        pub body: String,
        pub sender: String,
        pub claimed: bool,
        pub expired: bool,
        pub xu: u64,
        pub xu_khoa: u64,
        pub luong: u64,
        pub items: Vec<MailItemRow>,
    }

    pub fn mail_content(payload: &[u8]) -> Option<MailContent> {
        let mut rd = Reader::new(payload);
        let mut m = MailContent {
            id: rd.u64()?,
            title: rd.str()?,
            body: rd.str()?,
            sender: rd.str()?,
            claimed: rd.u8()? != 0,
            expired: rd.u8()? != 0,
            xu: rd.u64()?,
            xu_khoa: rd.u64()?,
            luong: rd.u64()?,
            items: Vec::new(),
        };
        for _ in 0..rd.u8()? {
            m.items.push(read_mail_item(&mut rd)?);
        }
        rd.done().then_some(m)
    }

    /// MailClaimed, MailDeleted: `(mã thư, được hay không)`.
    pub fn mail_result(payload: &[u8]) -> Option<(u64, bool)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u64()?, rd.u8()? != 0);
        rd.done().then_some(v)
    }

    pub fn mail_unread(payload: &[u8]) -> Option<bool> {
        match payload {
            [v] => Some(*v != 0),
            _ => None,
        }
    }
}

#[cfg(test)]
mod tests;
