//! Gói Gửi thư và Thư đã gửi (README.md, bảng giao thức; như `s2c/1280`, `s2c/1281` của game gốc).

use game_core::mail::send::Sent;

use crate::prelude::*;

/// MailSendResult: `u8 kết quả (0 đã gửi, 1 không gửi được), str lời` (như `s2c/1280`: byte 0 khi gửi được).
pub(crate) fn result_body(sent: bool, text: &str) -> Vec<u8> {
    Writer::new().u8(!sent as u8).str(text).into_bytes()
}

/// MailSentList: `u8 n`, mỗi thư `u64 mã thư, str người nhận, str chủ đề, str nội dung, u64 giờ gửi, u8 trạng thái
/// (0 chưa nhận, 2 đã nhận), u8 k`, mỗi món như một món của MailContent.
pub(crate) fn sent_list_body(cat: &Catalog, list: &[Sent]) -> Vec<u8> {
    let list = &list[..list.len().min(u8::MAX as usize)];
    list.iter()
        .fold(Writer::new().u8(list.len() as u8), |w, s| {
            let items = &s.items[..s.items.len().min(u8::MAX as usize)];
            let w = w
                .u64(s.id)
                .str(&s.to)
                .str(&s.title)
                .str(&s.body)
                .u64(s.sent_at)
                .u8(s.status())
                .u8(items.len() as u8);
            items.iter().fold(w, |w, it| {
                w.u32(it.item_id)
                    .str(&cat.item_name(it.item_id))
                    .u16(it.qty)
                    .u8(it.locked as u8)
                    .u8(it.plus)
                    .u8(it.element)
                    .u8(it.quality)
            })
        })
        .into_bytes()
}

pub mod client {
    use super::*;
    pub use crate::packets::mail::client::MailItemRow;

    /// MailSend: `items` là `(ô túi, số lượng)`.
    pub fn mail_send(to: &str, title: &str, body: &str, items: &[(u8, u16)]) -> Vec<u8> {
        items
            .iter()
            .fold(
                Writer::new()
                    .str(to)
                    .str(title)
                    .str(body)
                    .u8(items.len().min(255) as u8),
                |w, &(slot, qty)| w.u8(slot).u16(qty),
            )
            .into_bytes()
    }

    /// MailSendResult: `(đã gửi, lời)`.
    pub fn send_result(payload: &[u8]) -> Option<(bool, String)> {
        let mut rd = Reader::new(payload);
        let v = (rd.u8()? == 0, rd.str()?);
        rd.done().then_some(v)
    }

    #[derive(Debug, Clone, PartialEq, Eq)]
    pub struct SentRow {
        pub id: u64,
        pub to: String,
        pub title: String,
        pub body: String,
        pub sent_at: u64,
        /// 0 chưa nhận, 2 đã nhận.
        pub status: u8,
        pub items: Vec<MailItemRow>,
    }

    pub fn sent_list(payload: &[u8]) -> Option<Vec<SentRow>> {
        let mut rd = Reader::new(payload);
        let mut list = Vec::new();
        for _ in 0..rd.u8()? {
            let mut s = SentRow {
                id: rd.u64()?,
                to: rd.str()?,
                title: rd.str()?,
                body: rd.str()?,
                sent_at: rd.u64()?,
                status: rd.u8()?,
                items: Vec::new(),
            };
            for _ in 0..rd.u8()? {
                s.items.push(MailItemRow {
                    item_id: rd.u32()?,
                    name: rd.str()?,
                    qty: rd.u16()?,
                    locked: rd.u8()? != 0,
                    plus: rd.u8()?,
                    element: rd.u8()?,
                    quality: rd.u8()?,
                });
            }
            list.push(s);
        }
        rd.done().then_some(list)
    }
}
