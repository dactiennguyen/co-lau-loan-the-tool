//! Kho đồ (`docs/rules/stash.md`): mở từ dòng "Kho đồ" của NPC, cất vào, lấy ra, sắp xếp.

use game_core::stash;

use crate::packets::stash::stash_body;
use crate::prelude::*;

/// Dòng "Kho đồ" của NPC: Stash có cờ mở, rồi NpcClose tắt hộp chờ (client chưa biết gói Stash cũng không kẹt).
pub(crate) async fn open<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    if let Some((p, _)) = act(w, shared, conn, peer, |_, _, _| Ok(())).await? {
        send(w, s2c::STASH, &stash_body(&shared.cat(), true, &p.stash)).await?;
        send(w, s2c::NPC_CLOSE, &[]).await?;
    }
    Ok(())
}

/// Việc của gói Stash.
enum Op {
    Deposit { slot: u8, item: u32, qty: u16 },
    Withdraw { slot: u8, item: u32, qty: u16 },
    Sort,
}

fn read(payload: &[u8]) -> Option<Op> {
    let mut rd = Reader::new(payload);
    let op = match rd.u8()? {
        1 => Op::Deposit {
            slot: rd.u8()?,
            item: rd.u32()?,
            qty: rd.u16()?,
        },
        2 => Op::Withdraw {
            slot: rd.u8()?,
            item: rd.u32()?,
            qty: rd.u16()?,
        },
        3 => Op::Sort,
        _ => return None,
    };
    rd.done().then_some(op)
}

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> SessionResult {
    let Some(op) = read(payload) else {
        return bad_layout(w, "Stash").await;
    };
    // Bị từ chối vẫn phải trả Stash (tắt hộp chờ của client, và kho đúng như server đang giữ), nên lỗi đi qua đây thay vì
    // để `act` chỉ gửi Notice. Hàm của `stash` trả lỗi trước khi đổi gì.
    let mut refused = None;
    let done = act(w, shared, conn, peer, |cat, p, out| {
        refused = match op {
            Op::Deposit { slot, item, qty } => stash::deposit(cat, p, slot, item, qty, out),
            Op::Withdraw { slot, item, qty } => stash::withdraw(cat, p, slot, item, qty, out),
            Op::Sort => stash::sort(cat, p, out),
        }
        .err();
        out.stash_changed = true;
        Ok(())
    })
    .await?;
    let Some((p, out)) = done else {
        return Ok(());
    };
    if let Some(e) = refused {
        notice_with(w, &e).await?;
    }
    send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await
}
