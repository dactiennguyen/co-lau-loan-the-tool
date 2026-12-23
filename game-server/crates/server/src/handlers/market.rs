//! Chợ trời: bản đồ nào cũng được; đổi túi, tiền thì không trong trận (`docs/rules/market.md`).

use game_core::market::{self, Filter, MarketError, MarketNotice, Sort, MINE};
use game_core::wallet::Currency;

use super::mail::{db, push, refresh};
use crate::packets::mail::{new_body, unread_body};
use crate::packets::market::{id_body, info_body, listed_body, page_body};
use crate::prelude::*;
use crate::text::translate;

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    let me = conn.character_id.unwrap_or(0);
    let store = shared.store.as_ref();
    let cat = shared.cat();
    let now = common::time::now_ms();
    let trades = matches!(
        opcode,
        c2s::MARKET_SELL | c2s::MARKET_BUY | c2s::MARKET_CANCEL | c2s::MARKET_EXTEND
    );
    let packet = format!("Chợ trời {opcode}");
    match opcode {
        c2s::MARKET_OPEN => {
            if !rd.done() {
                return bad_layout(w, &packet).await;
            }
            let counts = db(w, peer, store.market_counts(now).await).await?;
            send(w, s2c::MARKET_INFO, &info_body(&cat, &counts)).await
        }
        c2s::MARKET_PAGE => {
            let (Some(category), Some(page)) = (rd.u8(), rd.u16()) else {
                return bad_layout(w, &packet).await;
            };
            if !rd.done() {
                return bad_layout(w, &packet).await;
            }
            if category != MINE && category as usize >= market::CATEGORIES.len() {
                return notice_with(w, &MarketError::NoCategory).await;
            }
            send_page(w, shared, me, peer, category, page, &Filter::default()).await
        }
        // Tìm theo tên, xếp theo giá: game gốc không có (yêu cầu người dùng 03/12, docs/rules/market.md#tìm-và-xếp).
        c2s::MARKET_SEARCH => {
            let (Some(category), Some(page), Some(sort), Some(query)) =
                (rd.u8(), rd.u16(), rd.u8(), rd.str())
            else {
                return bad_layout(w, &packet).await;
            };
            // Lọc theo tiền (18/12): byte cuối không bắt buộc, client cũ không gửi thì xem mọi loại tiền.
            let currency = if rd.done() { None } else { rd.u8() };
            if !rd.done() {
                return bad_layout(w, &packet).await;
            }
            if category != MINE && category as usize >= market::CATEGORIES.len() {
                return notice_with(w, &MarketError::NoCategory).await;
            }
            let currency = match currency.map(sale_currency) {
                None => None,
                Some(Some(c)) => Some(c),
                Some(None) => return notice_with(w, &MarketError::NoCurrency).await,
            };
            let Some(sort) = Sort::from_u8(sort) else {
                return notice_with(w, &MarketError::NoSort).await;
            };
            let items = match market::matching_items(&cat, &query) {
                Ok(v) => v,
                Err(e) => return notice_with(w, &e).await,
            };
            let filter = Filter {
                items,
                currency,
                sort,
            };
            send_page(w, shared, me, peer, category, page, &filter).await
        }
        _ if trades && conn.in_battle() => {
            // Trong trận vẫn kiểm bố cục: gói sai thì đóng kết nối như ngoài trận.
            let ok = match opcode {
                c2s::MARKET_SELL => rd.u8().and(rd.u16()).and(rd.u64()).and(rd.u8()).is_some(),
                _ => rd.u64().is_some(),
            };
            if !ok || !rd.done() {
                return bad_layout(w, &packet).await;
            }
            notice_with(w, &CommonError::InBattle).await
        }
        c2s::MARKET_SELL => {
            let (Some(slot), Some(qty), Some(price), Some(currency)) =
                (rd.u8(), rd.u16(), rd.u64(), rd.u8())
            else {
                return bad_layout(w, &packet).await;
            };
            if !rd.done() {
                return bad_layout(w, &packet).await;
            }
            // Xu hay Kim (giao thức 17, docs/rules/market.md#bán-bằng-kim); mã khác: Notice, không đổi gì.
            let Some(currency) = sale_currency(currency) else {
                return notice_with(w, &MarketError::NoCurrency).await;
            };
            let r = store
                .market_list(&cat, me, slot, qty, price, currency, now)
                .await;
            let Some(t) = trade(w, peer, r).await? else {
                return Ok(());
            };
            refresh(w, shared, conn, peer, &t.bag_before, &t.bag, None).await?;
            let body = listed_body(t.listing.id, slot, t.listing.item.qty);
            send(w, s2c::MARKET_LISTED, &body).await?;
            notice_with(w, &MarketNotice::Listed).await
        }
        c2s::MARKET_BUY | c2s::MARKET_CANCEL | c2s::MARKET_EXTEND => {
            let Some(id) = rd.u64().filter(|_| rd.done()) else {
                return bad_layout(w, &packet).await;
            };
            let r = match opcode {
                c2s::MARKET_BUY => store.market_buy(&cat, me, id, now, translate()).await,
                c2s::MARKET_CANCEL => store.market_cancel(&cat, me, id, now, translate()).await,
                _ => store.market_extend(&cat.market, me, id, now).await,
            };
            let Some(t) = trade(w, peer, r).await? else {
                return Ok(());
            };
            refresh(w, shared, conn, peer, &t.bag_before, &t.bag, None).await?;
            let item = cat.item_name(t.listing.item.item_id);
            match opcode {
                c2s::MARKET_BUY => {
                    send(w, s2c::MARKET_BOUGHT, &id_body(id)).await?;
                    if let Some((to, m)) = &t.mail {
                        push(shared, *to, m);
                    }
                    Ok(())
                }
                c2s::MARKET_CANCEL => {
                    send(w, s2c::MARKET_CANCELLED, &id_body(id)).await?;
                    match &t.mail {
                        // Túi đầy: món về hòm thư của chính mình [Đoán].
                        Some((_, m)) => {
                            send(w, s2c::MAIL_NEW, &new_body(m, now)).await?;
                            send(w, s2c::MAIL_UNREAD, &unread_body(true)).await?;
                            notice_with(w, &MarketNotice::CancelledToMail { item }).await
                        }
                        None => notice_with(w, &MarketNotice::Cancelled { item }).await,
                    }
                }
                _ => {
                    send_page(w, shared, me, peer, MINE, 1, &Filter::default()).await?;
                    notice_with(w, &MarketNotice::Extended).await
                }
            }
        }
        other => unknown_opcode(w, other).await,
    }
}

/// Tiền rao bán được (Xu, Kim) theo mã trong gói; mã khác: `None`.
fn sale_currency(code: u8) -> Option<Currency> {
    Currency::from_u8(code).filter(|c| market::sellable(*c))
}

/// Lỗi database đóng kết nối; lời từ chối thành Notice (`None`).
async fn trade<W: AsyncWrite + Unpin>(
    w: &mut W,
    peer: SocketAddr,
    r: Result<market::Done, game_storage::StoreError>,
) -> SessionResult<Option<market::Trade>> {
    match db(w, peer, r).await? {
        Ok(t) => Ok(Some(t)),
        Err(e) => notice_with(w, &e).await.map(|()| None),
    }
}

async fn send_page<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    me: i64,
    peer: SocketAddr,
    category: u8,
    page: u16,
    filter: &Filter,
) -> SessionResult {
    let now = common::time::now_ms();
    let p = db(
        w,
        peer,
        shared
            .store
            .market_page(category, me, page, filter, now)
            .await,
    )
    .await?;
    send(w, s2c::MARKET_PAGE, &page_body(&shared.cat(), &p)).await
}
