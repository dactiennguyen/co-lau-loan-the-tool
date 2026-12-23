//! Pháp sư, Đổi Kim, cửa hàng; mỗi gói mang đủ món, server không giữ cửa sổ (`docs/rules/smith.md`).

use game_core::shops;
use game_core::smith::{self as sm, Job};

use crate::packets::gear::detail_body;
use crate::packets::smith::{charm_limits_body, kim_menu_body, quote_body, result_body, shop_body};
use crate::prelude::*;
use crate::text::tr;

/// Chữ của gói SmithQuote: các dòng của báo giá đã dịch, nối bằng `\n`.
fn quote_text(lines: &[sm::QuoteLine]) -> String {
    lines.iter().map(tr).collect::<Vec<_>>().join("\n")
}

/// 0..100.
fn roll(shared: &Shared, conn: &mut Conn) -> u32 {
    sm::roll(super::conn_rng(shared, conn))
}

enum Request {
    Upgrade(sm::UpgradeRequest),
    Fuse(sm::FuseRequest),
    Split(u8),
    Transmute(sm::TransmuteRequest),
    Reelement(Vec<u8>),
    RingMerge(Vec<u8>),
    Charm(Vec<(u8, u16)>),
    /// Việc, các ô, (Tẩy Linh) dòng giữ lại bằng Định Linh Phù.
    Spirit(sm::SpiritJob, Vec<u8>, Option<u8>),
    GearWash(Vec<u8>),
}

/// `u8 n, n × u8 ô`.
fn read_slots(rd: &mut Reader) -> Option<Vec<u8>> {
    rd.list_u8(|rd| rd.u8())
}

/// `u8 n, n × {u8 ô, u16 số viên}`.
fn read_stones(rd: &mut Reader) -> Option<Vec<(u8, u16)>> {
    rd.list_u8(|rd| Some((rd.u8()?, rd.u16()?)))
}

/// `(bắt đầu?, yêu cầu)` của gói 110–113, 116–119, 124; sai bố cục là `None`.
fn parse(op: u16, payload: &[u8]) -> Option<(bool, Request)> {
    let mut rd = Reader::new(payload);
    let start = rd.flag()?;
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
        c2s::SMITH_REELEMENT => Request::Reelement(read_slots(&mut rd)?),
        c2s::SMITH_RING_MERGE => Request::RingMerge(read_slots(&mut rd)?),
        c2s::SMITH_CHARM => Request::Charm(read_stones(&mut rd)?),
        c2s::SMITH_GEAR_WASH => Request::GearWash(read_slots(&mut rd)?),
        c2s::SMITH_SPIRIT => {
            let job = sm::SpiritJob::from_u8(rd.u8()?)?;
            let slots = read_slots(&mut rd)?;
            // Tẩy Linh: thêm `u8 dòng giữ lại` khi người chơi đã chọn (client từ 11/12).
            let keep = if job == sm::SpiritJob::Wash && !rd.done() {
                Some(rd.u8()?)
            } else {
                None
            };
            Request::Spirit(job, slots, keep)
        }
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
) -> SessionResult
where
    W: AsyncWrite + Unpin,
{
    if op == c2s::KIM_MENU || op == c2s::KIM_EXCHANGE {
        return kim(w, shared, conn, peer, op, payload).await;
    }
    let Some((start, req)) = parse(op, payload) else {
        return bad_layout(w, &format!("{op} (Pháp sư)")).await;
    };
    let job = match &req {
        Request::Upgrade(_) => Job::Upgrade,
        Request::Fuse(_) => Job::Fuse,
        Request::Split(_) => Job::Split,
        Request::Transmute(_) => Job::Transmute,
        Request::Reelement(_) => Job::Reelement,
        Request::RingMerge(_) => Job::RingMerge,
        Request::Charm(_) => Job::CharmMerge,
        Request::GearWash(_) => Job::GearWash,
        Request::Spirit(sm::SpiritJob::Open, ..) => Job::SpiritOpen,
        Request::Spirit(sm::SpiritJob::Wash, ..) => Job::SpiritWash,
        Request::Spirit(sm::SpiritJob::Release, ..) => Job::SpiritRelease,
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
                Request::Reelement(s) => sm::quote_reelement(cat, p, s),
                Request::RingMerge(s) => sm::quote_ring(cat, p, s),
                Request::Charm(s) => sm::quote_charm(cat, p, s),
                Request::GearWash(s) => sm::quote_gear_wash(cat, p, s),
                Request::Spirit(sm::SpiritJob::Open, s, _) => sm::quote_open(cat, p, s),
                Request::Spirit(sm::SpiritJob::Wash, s, k) => sm::quote_wash(cat, p, s, *k),
                Request::Spirit(sm::SpiritJob::Release, s, _) => sm::quote_release(cat, p, s),
            });
            Ok(())
        })
        .await?;
        if matches!(&req, Request::Charm(picks) if picks.is_empty()) {
            let body = charm_limits_body(&sm::charm_limits(&shared.cat()));
            send(w, s2c::SMITH_CHARM_LIMITS, &body).await?;
        }
        if let Some(q) = quote {
            let q = q.map_text(|lines| quote_text(&lines));
            send(w, s2c::SMITH_QUOTE, &quote_body(&shared.cat(), job, &q)).await?;
        }
        if let Some(d) = preview {
            send(w, s2c::UPGRADE_PREVIEW, &detail_body(&shared.cat(), &d)).await?;
        }
        return Ok(());
    }
    let dice = match job {
        Job::Upgrade | Job::Fuse | Job::RingMerge | Job::CharmMerge => roll(shared, conn),
        // Hạt giống dòng Khai Linh mới, mã bốc mới của món tẩy.
        Job::SpiritOpen | Job::GearWash => game_core::gear::new_roll(super::conn_rng(shared, conn)),
        _ => 0,
    };
    let lock_seed = match job {
        Job::CharmMerge => game_core::gear::new_roll(super::conn_rng(shared, conn)),
        _ => 0,
    };
    let mut done = None;
    let r = act(w, shared, conn, peer, |cat, p, out| {
        done = Some(match &req {
            Request::Upgrade(r) => sm::upgrade(cat, p, r, dice, out)?,
            Request::Fuse(r) => sm::fuse(cat, p, r, dice, out)?,
            Request::Split(s) => sm::split(cat, p, *s, out)?,
            Request::Transmute(r) => sm::transmute(cat, p, r, out)?,
            Request::Reelement(s) => sm::reelement(cat, p, s, out)?,
            Request::RingMerge(s) => sm::ring_merge(cat, p, s, dice, out)?,
            Request::Charm(s) => sm::charm_merge(cat, p, s, dice, lock_seed, out)?,
            Request::GearWash(s) => sm::gear_wash(cat, p, s, dice, out)?,
            Request::Spirit(sm::SpiritJob::Open, s, _) => sm::spirit_open(cat, p, s, dice, out)?,
            Request::Spirit(sm::SpiritJob::Wash, s, k) => sm::spirit_wash(cat, p, s, *k, out)?,
            Request::Spirit(sm::SpiritJob::Release, s, _) => sm::spirit_release(cat, p, s, out)?,
        });
        Ok(())
    })
    .await?;
    if let (Some((p, out)), Some(d)) = (r, done) {
        super::log_action(shared, conn, d.log.clone());
        let d = d.map_text(|t| tr(&t));
        send(w, s2c::SMITH_RESULT, &result_body(&shared.cat(), job, &d)).await?;
        send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
    }
    Ok(())
}

async fn kim<W>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    op: u16,
    payload: &[u8],
) -> SessionResult
where
    W: AsyncWrite + Unpin,
{
    let mut rd = Reader::new(payload);
    let npc = rd.u32();
    let option = if op == c2s::KIM_EXCHANGE {
        rd.u8()
    } else {
        Some(0)
    };
    let (Some(npc), Some(option)) = (npc, option) else {
        return bad_layout(w, "Đổi Kim").await;
    };
    if !rd.done() {
        return bad_layout(w, "Đổi Kim").await;
    }
    if op == c2s::KIM_EXCHANGE {
        let Some(seen) = seen(shared, conn) else {
            notice_with(w, &shops::ShopsError::Stale).await?;
            return kim_menu(w, shared, conn, peer, npc).await;
        };
        let mut changed = false;
        let r = act(w, shared, conn, peer, |cat, p, out| {
            // Admin đổi xen giữa lúc kiểm và lúc đổi: không đổi theo tỉ giá chưa thấy.
            if cat.kim_exchange != seen.kim_exchange {
                changed = true;
                return Err(shops::ShopsError::Stale.into());
            }
            shops::exchange(cat, p, npc, option, out)
        })
        .await?;
        if let Some((p, out)) = r {
            send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
        } else if changed {
            kim_menu(w, shared, conn, peer, npc).await?;
        }
        return Ok(());
    }
    kim_menu(w, shared, conn, peer, npc).await
}

/// Bản dữ liệu ứng với cửa hàng client đang thấy; `None` khi admin đã đổi cửa hàng hay Đổi Kim sau lúc client mở.
/// Chưa mở lần nào (0) thì lấy bản đang chạy.
fn seen(shared: &Shared, conn: &Conn) -> Option<Arc<Catalog>> {
    let (cat, version) = shared.catalog.load_versioned();
    (conn.shop_version == 0 || conn.shop_version == version).then_some(cat)
}

async fn kim_menu<W>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    npc: u32,
) -> SessionResult
where
    W: AsyncWrite + Unpin,
{
    // Menu và phiên bản lấy từ cùng một bản dữ liệu (`load_versioned`).
    let (snap, version) = shared.catalog.load_versioned();
    let mut menu = None;
    act(w, shared, conn, peer, |_, p, _| {
        menu = Some(shops::exchange_menu(&snap, p, npc)?);
        Ok(())
    })
    .await?;
    if let Some(m) = menu {
        send(w, s2c::KIM_MENU, &kim_menu_body(&snap, npc, &m)).await?;
        conn.shop_version = version;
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
) -> SessionResult
where
    W: AsyncWrite + Unpin,
{
    let mut rd = Reader::new(payload);
    if op == c2s::BUY {
        let (npc, shop_id, slot, qty) = (rd.u32(), rd.u16(), rd.u32(), rd.u16());
        let (Some(npc), Some(shop_id), Some(slot), Some(qty)) = (npc, shop_id, slot, qty) else {
            return bad_layout(w, "Buy").await;
        };
        if !rd.done() {
            return bad_layout(w, "Buy").await;
        }
        let Some(seen) = seen(shared, conn) else {
            notice_with(w, &shops::ShopsError::Stale).await?;
            return open_shop(w, shared, conn, peer, npc).await;
        };
        let req = shops::BuyRequest {
            npc,
            shop: shop_id,
            slot,
            qty,
        };
        // Chỉ lấy số ngẫu nhiên khi dòng cần (trang bị bốc chỉ số, tỉ lệ khoá lưng chừng), để mua thuốc không làm lệch dãy
        // số của Pháp sư.
        let rolls = {
            let cat = shared.cat();
            shops::BuyRolls {
                gear: if shops::sells_rolled_gear(&cat, req) {
                    game_core::gear::new_roll(super::conn_rng(shared, conn))
                } else {
                    0
                },
                lock: if shops::sells_random_lock(&cat, req) {
                    super::conn_rng(shared, conn).next_u64()
                } else {
                    0
                },
            }
        };
        let mut changed = false;
        let mut limited = false;
        let today = (shared.today)();
        let r = act(w, shared, conn, peer, |cat, p, out| {
            // Admin đổi xen giữa lúc kiểm và lúc mua: không mua theo giá chưa thấy.
            if cat.shops != seen.shops {
                changed = true;
                return Err(shops::ShopsError::Stale.into());
            }
            limited = shops::of_npc(cat, npc)
                .iter()
                .any(|s| s.id == shop_id && s.limited());
            shops::buy(cat, p, req, rolls, today, out)
        })
        .await?;
        if let Some((p, mut out)) = r {
            if limited {
                // DS1: túi, rồi cả bảng với số còn mua được mới, rồi "Đã mua …".
                let notices = std::mem::take(&mut out.notices);
                send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
                // Gói Shop và phiên bản cùng một bản dữ liệu, như `open_shop`: Buy sau đó so với đúng bảng client vừa nhận.
                let (snap, version) = shared.catalog.load_versioned();
                send(
                    w,
                    s2c::SHOP,
                    &shop_body(&snap, npc, &p.welfare.shop_week, today),
                )
                .await?;
                conn.shop_version = version;
                for n in &notices {
                    notice_with(w, n).await?;
                }
            } else {
                send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
            }
        } else if changed {
            open_shop(w, shared, conn, peer, npc).await?;
        }
        return Ok(());
    }
    let Some(npc) = rd.u32().filter(|_| rd.done()) else {
        return bad_layout(w, "OpenShop").await;
    };
    open_shop(w, shared, conn, peer, npc).await
}

async fn open_shop<W>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    npc: u32,
) -> SessionResult
where
    W: AsyncWrite + Unpin,
{
    // Gói Shop và phiên bản lấy từ cùng một bản dữ liệu (`load_versioned`); Buy sau đó so cửa hàng với bản này.
    let (snap, version) = shared.catalog.load_versioned();
    let today = (shared.today)();
    let mut found = None;
    act(w, shared, conn, peer, |_, p, _| {
        let id = inventory::shop_near(&snap, p, npc)?.id;
        found = Some((id, p.welfare.shop_week.clone()));
        Ok(())
    })
    .await?;
    if let Some((id, week)) = found {
        send(w, s2c::SHOP, &shop_body(&snap, id, &week, today)).await?;
        conn.shop_version = version;
    }
    Ok(())
}
