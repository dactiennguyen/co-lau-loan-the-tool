//! Pháp sư, Đổi lượng, cửa hàng; mỗi gói mang đủ món, server không giữ cửa sổ (`docs/rules/smith.md`).

use game_core::shops;
use game_core::smith::{self as sm, Job};

use crate::packets::gear::detail_body;
use crate::packets::smith::{luong_menu_body, quote_body, result_body, shop_body};
use crate::prelude::*;

/// 0..100.
fn roll(shared: &Shared, conn: &mut Conn) -> u32 {
    sm::roll(super::conn_rng(shared, conn))
}

enum Request {
    Upgrade(sm::UpgradeRequest),
    Fuse(sm::FuseRequest),
    Split(u8),
    Transmute(sm::TransmuteRequest),
}

/// `u8 n, n × {u8 ô, u16 số viên}`.
fn read_stones(rd: &mut Reader) -> Option<Vec<(u8, u16)>> {
    (0..rd.u8()?).map(|_| Some((rd.u8()?, rd.u16()?))).collect()
}

/// `(bắt đầu?, yêu cầu)` của gói 110–113; sai bố cục là `None`.
fn parse(op: u16, payload: &[u8]) -> Option<(bool, Request)> {
    let mut rd = Reader::new(payload);
    let start = match rd.u8()? {
        0 => false,
        1 => true,
        _ => return None,
    };
    let req = match op {
        c2s::SMITH_UPGRADE => {
            let careful = rd.u8()? != 0;
            let item = rd.u8()?;
            let charm = Some(rd.u8()?).filter(|&s| s != u8::MAX);
            let stones = read_stones(&mut rd)?;
            Request::Upgrade(sm::UpgradeRequest {
                careful,
                item,
                charm,
                stones,
            })
        }
        c2s::SMITH_FUSE => {
            let xu_mode = rd.u8()? != 0;
            let stones = read_stones(&mut rd)?;
            Request::Fuse(sm::FuseRequest { xu_mode, stones })
        }
        c2s::SMITH_SPLIT => Request::Split(rd.u8()?),
        c2s::SMITH_TRANSMUTE => Request::Transmute(sm::TransmuteRequest {
            source: rd.u8()?,
            target: rd.u8()?,
            item: rd.u8()?,
        }),
        _ => return None,
    };
    rd.done().then_some((start, req))
}

pub(crate) async fn handle<W>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    op: u16,
    payload: &[u8],
) -> Result<(), String>
where
    W: AsyncWrite + Unpin,
{
    if op == c2s::LUONG_MENU || op == c2s::LUONG_EXCHANGE {
        return luong(w, shared, conn, peer, op, payload).await;
    }
    let Some((start, req)) = parse(op, payload) else {
        return fail(w, &format!("Gói {op} (Pháp sư) sai bố cục")).await;
    };
    let job = match &req {
        Request::Upgrade(_) => Job::Upgrade,
        Request::Fuse(_) => Job::Fuse,
        Request::Split(_) => Job::Split,
        Request::Transmute(_) => Job::Transmute,
    };
    if !start {
        let mut quote = None;
        let mut preview = None;
        act(w, shared, conn, peer, |cat, p, _| {
            if let Request::Upgrade(r) = &req {
                preview = game_core::gear::upgrade_preview(cat, p, r.item);
            }
            quote = Some(match &req {
                Request::Upgrade(r) => sm::quote_upgrade(cat, p, r),
                Request::Fuse(r) => sm::quote_fuse(cat, p, r),
                Request::Split(s) => sm::quote_split(cat, p, *s),
                Request::Transmute(r) => sm::quote_transmute(cat, p, r),
            });
            Ok(())
        })
        .await?;
        if let Some(q) = quote {
            send(w, s2c::SMITH_QUOTE, &quote_body(&shared.catalog, job, &q)).await?;
        }
        if let Some(d) = preview {
            send(w, s2c::UPGRADE_PREVIEW, &detail_body(&shared.catalog, &d)).await?;
        }
        return Ok(());
    }
    let dice = match job {
        Job::Upgrade | Job::Fuse => roll(shared, conn),
        _ => 0,
    };
    let mut done = None;
    let r = act(w, shared, conn, peer, |cat, p, out| {
        done = Some(match &req {
            Request::Upgrade(r) => sm::upgrade(cat, p, r, dice, out)?,
            Request::Fuse(r) => sm::fuse(cat, p, r, dice, out)?,
            Request::Split(s) => sm::split(cat, p, *s, out)?,
            Request::Transmute(r) => sm::transmute(cat, p, r, out)?,
        });
        Ok(())
    })
    .await?;
    if let (Some((p, out)), Some(d)) = (r, done) {
        send(w, s2c::SMITH_RESULT, &result_body(&shared.catalog, job, &d)).await?;
        send_outcome(w, &shared.catalog, &p, &out, true).await?;
    }
    Ok(())
}

async fn luong<W>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    op: u16,
    payload: &[u8],
) -> Result<(), String>
where
    W: AsyncWrite + Unpin,
{
    let mut rd = Reader::new(payload);
    let npc = rd.u32();
    let option = if op == c2s::LUONG_EXCHANGE {
        rd.u8()
    } else {
        Some(0)
    };
    let (Some(npc), Some(option)) = (npc, option) else {
        return fail(w, "Gói Đổi lượng sai bố cục").await;
    };
    if !rd.done() {
        return fail(w, "Gói Đổi lượng sai bố cục").await;
    }
    if op == c2s::LUONG_EXCHANGE {
        return plain(w, shared, conn, peer, |cat, p, out| {
            shops::exchange(cat, p, npc, option, out)
        })
        .await;
    }
    let mut menu = None;
    act(w, shared, conn, peer, |cat, p, _| {
        menu = Some(shops::exchange_menu(cat, p, npc)?);
        Ok(())
    })
    .await?;
    if let Some(m) = menu {
        send(
            w,
            s2c::LUONG_MENU,
            &luong_menu_body(&shared.catalog, npc, &m),
        )
        .await?;
    }
    Ok(())
}

pub(crate) async fn shop<W>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    op: u16,
    payload: &[u8],
) -> Result<(), String>
where
    W: AsyncWrite + Unpin,
{
    let mut rd = Reader::new(payload);
    if op == c2s::BUY {
        let (npc, shop_id, slot, qty) = (rd.u32(), rd.u16(), rd.u32(), rd.u16());
        let (Some(npc), Some(shop_id), Some(slot), Some(qty)) = (npc, shop_id, slot, qty) else {
            return fail(w, "Gói Buy sai bố cục").await;
        };
        if !rd.done() {
            return fail(w, "Gói Buy sai bố cục").await;
        }
        let req = shops::BuyRequest {
            npc,
            shop: shop_id,
            slot,
            qty,
        };
        // Chỉ lấy số ngẫu nhiên khi mua trang bị bốc chỉ số, để mua thuốc không làm lệch dãy số của Pháp sư.
        let gear_roll = if shops::sells_rolled_gear(&shared.catalog, req) {
            game_core::gear::new_roll(super::conn_rng(shared, conn))
        } else {
            0
        };
        return plain(w, shared, conn, peer, |cat, p, out| {
            shops::buy(cat, p, req, gear_roll, out)
        })
        .await;
    }
    let Some(npc) = rd.u32().filter(|_| rd.done()) else {
        return fail(w, "Gói OpenShop sai bố cục").await;
    };
    let mut found = None;
    act(w, shared, conn, peer, |cat, p, _| {
        found = Some(inventory::shop_near(cat, p, npc)?.id);
        Ok(())
    })
    .await?;
    if let Some(id) = found {
        send(w, s2c::SHOP, &shop_body(&shared.catalog, id)).await?;
    }
    Ok(())
}
