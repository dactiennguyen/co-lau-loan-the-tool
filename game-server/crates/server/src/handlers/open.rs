//! Đập trứng, mở rương (`docs/rules/open.md`): bảng phí, đập một món ở một ô, mở nhiều món một lần, hộp chọn loại đồ,
//! hộp chọn món.

use game_core::action::{GameError, Outcome};
use game_core::data::{Catalog, EquipSlot};
use game_core::open;

use crate::packets::open::{batch_body, choosers_body, fees_body, pickers_body, result_body};
use crate::prelude::*;

/// Vừa mở `n` món `item`: tính vào Sự kiện Noel (mốc hộp, Khối Tuyết rơi thêm).
pub(crate) fn count_for_events(
    cat: &Catalog,
    p: &mut Player,
    item: u32,
    n: u32,
    seed: u64,
    now: u64,
    out: &mut Outcome,
) {
    game_core::snow::opened(cat, p, item, n, seed, now, crate::text::translate(), out);
}

/// Ba số cho `open::open`.
fn dice(shared: &Shared, conn: &mut Conn) -> open::Dice {
    let rng = super::conn_rng(shared, conn);
    (rng.next_u64(), rng.next_u64(), rng.next_u64())
}

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    if opcode == c2s::OPEN_FEES {
        if !rd.done() {
            return bad_layout(w, "OpenFees").await;
        }
        let cat = shared.cat();
        send(w, s2c::OPEN_FEES, &fees_body(&cat)).await?;
        send(w, s2c::OPEN_CHOOSERS, &choosers_body(&cat)).await?;
        return send(w, s2c::OPEN_PICKERS, &pickers_body(&cat)).await;
    }
    let Some(slot) = rd.u8() else {
        return bad_layout(w, "OpenItem").await;
    };
    if opcode == c2s::OPEN_CHOOSE {
        return match (rd.u32(), rd.u8().and_then(EquipSlot::from_index)) {
            (Some(boxed), Some(kind)) if rd.done() => {
                let how = |cat: &Catalog, p: &mut Player, dice, out: &mut Outcome| {
                    open::choose(cat, p, slot, boxed, kind, dice, out)
                };
                open_one(w, shared, conn, peer, how).await
            }
            _ => bad_layout(w, "OpenChoose").await,
        };
    }
    if opcode == c2s::OPEN_PICK {
        return match (rd.u32(), rd.u32()) {
            (Some(boxed), Some(item)) if rd.done() => {
                let how = |cat: &Catalog, p: &mut Player, dice, out: &mut Outcome| {
                    open::pick_item(cat, p, slot, boxed, item, dice, out)
                };
                open_one(w, shared, conn, peer, how).await
            }
            _ => bad_layout(w, "OpenPick").await,
        };
    }
    if rd.done() {
        let how = |cat: &Catalog, p: &mut Player, dice, out: &mut Outcome| {
            open::open(cat, p, slot, dice, out)
        };
        return open_one(w, shared, conn, peer, how).await;
    }
    // Client mới thêm `u16 số món`; client cũ chỉ gửi ô và nhận OpenResult như trước.
    match rd.u16().filter(|&n| n > 0 && rd.done()) {
        Some(count) => open_batch(w, shared, conn, peer, slot, count).await,
        None => bad_layout(w, "OpenItem").await,
    }
}

/// Mở tới `count` món cùng loại với món ở ô `slot` (cắt theo `open::MAX_BATCH`).
async fn open_batch<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    slot: u8,
    count: u16,
) -> SessionResult {
    let dice: Vec<open::Dice> = (0..count.min(open::MAX_BATCH))
        .map(|_| dice(shared, conn))
        .collect();
    let seed = super::conn_rng(shared, conn).next_u64();
    let now = (shared.clock)();
    let mut done = None;
    let r = act(w, shared, conn, peer, |cat, p, out| {
        let b = open::open_many(cat, p, slot, &dice, out)?;
        count_for_events(cat, p, b.item, b.opened.len() as u32, seed, now, out);
        done = Some(b);
        Ok(())
    })
    .await?;
    if let (Some((p, out)), Some(b)) = (r, done) {
        super::log_action(shared, conn, b.action());
        send(w, s2c::OPEN_BATCH, &batch_body(&b)).await?;
        send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
    }
    Ok(())
}

/// Mở một món bằng `how`: bốc quà (OpenItem; UseItem đi đường riêng ở `handlers/items.rs`) hay bốc trong loại đã chọn.
async fn open_one<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    how: impl FnOnce(&Catalog, &mut Player, open::Dice, &mut Outcome) -> Result<open::Opened, GameError>
        + Send,
) -> SessionResult {
    let dice = dice(shared, conn);
    let seed = super::conn_rng(shared, conn).next_u64();
    let now = (shared.clock)();
    let mut done = None;
    let r = act(w, shared, conn, peer, |cat, p, out| {
        let d = how(cat, p, dice, out)?;
        count_for_events(cat, p, d.item, 1, seed, now, out);
        done = Some(d);
        Ok(())
    })
    .await?;
    if let (Some((p, out)), Some(d)) = (r, done) {
        super::log_action(shared, conn, d.action());
        send(w, s2c::OPEN_RESULT, &result_body(&d)).await?;
        send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
    }
    Ok(())
}
