//! Gói Chợ trời (c2s/s2c 90–99, luật ở `crate::market`) và việc trả món hết hạn về hòm thư (`run`, chạy cùng
//! `serve`). Mọi gói cần đã vào game, ở bản đồ nào cũng được (như nút Chợ trời của thanh công cụ game gốc); đăng
//! bán, mua, thu hồi, gia hạn thì không làm khi đang trong trận.

use super::mail::{db, push, refresh};
use super::*;
use crate::market::{self, MINE};

/// Bao lâu quét món hết hạn một lần (món quá hạn về hòm thư người bán chậm nhất chừng này).
pub const EXPIRE_EVERY: Duration = Duration::from_secs(30);

/// Một gói Chợ trời.
pub(super) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> Result<(), String> {
    let mut rd = Reader::new(payload);
    let me = conn.character_id.unwrap_or(0);
    let store = shared.store.as_ref();
    let cat = shared.catalog.clone();
    let now = inventory::now_ms();
    let trades = matches!(
        opcode,
        c2s::MARKET_SELL | c2s::MARKET_BUY | c2s::MARKET_CANCEL | c2s::MARKET_EXTEND
    );
    let bad = || format!("Gói Chợ trời {opcode} sai bố cục");
    match opcode {
        c2s::MARKET_OPEN => {
            if !rd.done() {
                return fail(w, &bad()).await;
            }
            let counts = db(w, peer, store.market_counts(now).await).await?;
            send(w, s2c::MARKET_INFO, &market::info_body(&counts)).await
        }
        c2s::MARKET_PAGE => {
            let (Some(category), Some(page)) = (rd.u8(), rd.u16()) else {
                return fail(w, &bad()).await;
            };
            if !rd.done() {
                return fail(w, &bad()).await;
            }
            if category != MINE && category as usize >= market::CATEGORIES.len() {
                return notice(w, "Không có mục này").await;
            }
            send_page(w, shared, me, peer, category, page).await
        }
        _ if trades && conn.fight.is_some() => {
            // Bố cục vẫn phải đúng.
            let ok = match opcode {
                c2s::MARKET_SELL => rd.u8().and(rd.u16()).and(rd.u64()).is_some(),
                _ => rd.u64().is_some(),
            };
            if !ok || !rd.done() {
                return fail(w, &bad()).await;
            }
            notice(w, "Đang trong trận").await
        }
        c2s::MARKET_SELL => {
            let (Some(slot), Some(qty), Some(price)) = (rd.u8(), rd.u16(), rd.u64()) else {
                return fail(w, &bad()).await;
            };
            if !rd.done() {
                return fail(w, &bad()).await;
            }
            let r = store.market_list(&cat, me, slot, qty, price, now).await;
            let Some(t) = trade(w, peer, r).await? else {
                return Ok(());
            };
            refresh(w, shared, conn, peer, &t.bag_before, &t.bag, None).await?;
            let body = market::listed_body(t.listing.id, slot, t.listing.item.qty);
            send(w, s2c::MARKET_LISTED, &body).await?;
            notice(w, "Rao bán vật phẩm thành công").await
        }
        c2s::MARKET_BUY | c2s::MARKET_CANCEL | c2s::MARKET_EXTEND => {
            let Some(id) = rd.u64().filter(|_| rd.done()) else {
                return fail(w, &bad()).await;
            };
            let r = match opcode {
                c2s::MARKET_BUY => store.market_buy(&cat, me, id, now).await,
                c2s::MARKET_CANCEL => store.market_cancel(&cat, me, id, now).await,
                _ => store.market_extend(me, id, now).await,
            };
            let Some(t) = trade(w, peer, r).await? else {
                return Ok(());
            };
            refresh(w, shared, conn, peer, &t.bag_before, &t.bag, None).await?;
            let name = cat.item_name(t.listing.item.item_id);
            match opcode {
                // Người mua: chỉ MarketBought, client tự hiện "Mua vật phẩm thành công!" như game gốc. Người bán
                // nhận thư (đang online thì MailNew ngay, Xu cộng khi nhận thư).
                c2s::MARKET_BUY => {
                    send(w, s2c::MARKET_BOUGHT, &market::id_body(id)).await?;
                    if let Some((to, m)) = &t.mail {
                        push(shared, *to, m);
                    }
                    Ok(())
                }
                c2s::MARKET_CANCEL => {
                    send(w, s2c::MARKET_CANCELLED, &market::id_body(id)).await?;
                    match &t.mail {
                        // Túi đầy: món về hòm thư của chính mình [Đoán].
                        Some((_, m)) => {
                            send(w, s2c::MAIL_NEW, &crate::mail::new_body(m, now)).await?;
                            send(w, s2c::MAIL_UNREAD, &crate::mail::unread_body(true)).await?;
                            notice(w, &format!("Rương đã đầy, {name} đã gửi về hộp thư")).await
                        }
                        None => notice(w, &format!("Đã nhận lại vật phẩm {name}")).await,
                    }
                }
                _ => {
                    send_page(w, shared, me, peer, MINE, 1).await?;
                    notice(w, "Gia hạn vật phẩm thành công").await
                }
            }
        }
        other => fail(w, &format!("Opcode không hỗ trợ: {other}")).await,
    }
}

/// Kết quả của Store: lỗi database đóng kết nối; lời từ chối thành Notice (`None`).
async fn trade<W: AsyncWrite + Unpin>(
    w: &mut W,
    peer: SocketAddr,
    r: Result<market::Done, crate::store::StoreError>,
) -> Result<Option<market::Trade>, String> {
    match db(w, peer, r).await? {
        Ok(t) => Ok(Some(t)),
        Err(e) => notice(w, &e).await.map(|()| None),
    }
}

async fn send_page<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    me: i64,
    peer: SocketAddr,
    category: u8,
    page: u16,
) -> Result<(), String> {
    let now = inventory::now_ms();
    let p = db(
        w,
        peer,
        shared.store.market_page(category, me, page, now).await,
    )
    .await?;
    send(w, s2c::MARKET_PAGE, &market::page_body(&shared.catalog, &p)).await
}

/// Quét món hết hạn suốt đời server (`serve`).
pub(super) async fn run(shared: Shared) {
    let mut every = tokio::time::interval(EXPIRE_EVERY);
    every.set_missed_tick_behavior(tokio::time::MissedTickBehavior::Skip);
    loop {
        every.tick().await;
        expire(&shared, inventory::now_ms()).await;
    }
}

/// Món quá hạn lúc `now`: thôi bán, món về hòm thư người bán (đang online thì MailNew ngay). Lỗi database thì để
/// lần quét sau. Trả số thư đã gửi.
pub(super) async fn expire(shared: &Shared, now: u64) -> usize {
    match shared.store.market_expire(&shared.catalog, now).await {
        Ok(sent) => {
            for (to, m) in &sent {
                push(shared, *to, m);
            }
            sent.len()
        }
        Err(e) => {
            eprintln!("không trả được món hết hạn của Chợ trời: {e:?}; thử lại sau");
            0
        }
    }
}
