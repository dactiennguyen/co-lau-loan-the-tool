//! Sự kiện Noel (`docs/rules/snow.md`): NPC của sự kiện, gửi SnowInfo lúc vào game và mỗi khi đổi, các việc trong cửa sổ.

use std::sync::{Arc, Weak};

use game_core::data::Catalog;
use game_core::model::Snow;
use game_core::npc_menu::{self, Dynamic, Open};
use game_core::ranking;
use game_core::snow::{self, MenuAction, Track};

use crate::packets::quests::npc_say_body;
use crate::packets::snow::{info_body, limits_body, off_body, op, ranking_body};
use crate::prelude::*;

#[derive(Default)]
pub(crate) struct Watch {
    /// Số đếm đọc lần cuối (lúc vào game, sau mỗi `act`); có khi đã vào game.
    seen: Option<Snow>,
    /// Bản cấu hình, đang mở hay không và số đếm của lần dựng gói gần nhất: không đổi thì khỏi dựng lại.
    built: Option<(Weak<Catalog>, snow::Phase, Snow)>,
    /// SnowInfo đã gửi; không gửi gì thì như gói tắt.
    sent: Vec<u8>,
    /// SnowLimits đã gửi; lúc vào game coi như đã gửi bản trống.
    limits: Vec<u8>,
}

pub(crate) fn seen(conn: &mut Conn, p: &Player) {
    if conn.snow.seen.is_some() {
        conn.snow.seen = Some(p.welfare.snow.clone());
    }
}

/// Lúc vào game: sự kiện đang mở thì gửi SnowInfo (client thêm NPC vào bản đồ).
pub(crate) async fn enter<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    p: &Player,
) -> SessionResult {
    conn.snow = Watch {
        seen: Some(p.welfare.snow.clone()),
        built: None,
        sent: off_body(),
        limits: limits_body(&[]),
    };
    watch(w, shared, conn).await
}

/// Gửi lại SnowLimits rồi SnowInfo khi đổi: số đếm, ngày mới, sự kiện mở hay đóng, quản trị sửa cấu hình. Router gọi trước mỗi lần chờ.
pub(crate) async fn watch<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
) -> SessionResult {
    let Some(s) = conn.snow.seen.as_ref() else {
        return Ok(());
    };
    let now = (shared.clock)();
    let cat: Arc<Catalog> = shared.cat();
    let phase = cat.snow_event.phase(now);
    // Sang ngày mới thì `current` khác bản đã dựng.
    let s = snow::current(&cat.snow_event, s, now);
    let same = |(c, ph, sn): &(Weak<Catalog>, snow::Phase, Snow)| {
        std::ptr::eq(c.as_ptr(), Arc::as_ptr(&cat)) && *ph == phase && *sn == s
    };
    if conn.snow.built.as_ref().is_some_and(same) {
        return Ok(());
    }
    let limits = limits_body(&snow::limits(&cat.snow_event, &s, now));
    let body = info_body(&cat, &cat.snow_event, &s, now, snow::TAB_NONE);
    conn.snow.built = Some((Arc::downgrade(&cat), phase, s));
    if limits != conn.snow.limits {
        send(w, s2c::SNOW_LIMITS, &limits).await?;
        conn.snow.limits = limits;
    }
    if body == conn.snow.sent {
        return Ok(());
    }
    send(w, s2c::SNOW_INFO, &body).await?;
    conn.snow.sent = body;
    Ok(())
}

/// Lúc sự kiện đổi giai đoạn, để router thức dậy gửi.
pub(crate) fn due(shared: &Shared, conn: &Conn) -> Option<Instant> {
    conn.snow.seen.as_ref()?;
    let now = (shared.clock)();
    let at = shared.cat().snow_event.next_change(now)?;
    Some(Instant::now() + Duration::from_millis(at.saturating_sub(now)))
}

/// `npc` là NPC của sự kiện (đang mở hay không)?
pub(crate) fn is_npc(shared: &Shared, npc: u32) -> bool {
    npc != 0 && shared.cat().snow_event.npc.id == npc
}

/// TalkNpc với NPC của sự kiện: lời và các nút.
pub(crate) async fn talk<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    let now = (shared.clock)();
    let near = act(w, shared, conn, peer, |cat, p, _| {
        snow::near(cat, p, now, false)
    })
    .await?;
    if near.is_none() {
        return Ok(()); // `act` đã báo
    }
    let cat = shared.cat();
    let npc = &cat.snow_event.npc;
    let (text, rows) = snow::menu(&cat.snow_event);
    send(
        w,
        s2c::NPC_SAY,
        &npc_say_body(npc.id, &npc.name, &text, &rows),
    )
    .await?;
    conn.npc_menu = Some(Open {
        npc: npc.id,
        path: None,
        dynamic: Some(Dynamic::Snow),
    });
    Ok(())
}

/// Bấm nút `row` trong hộp thoại của NPC sự kiện (menu `open` đang mở).
pub(crate) async fn choose<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    open: Open,
    row: u8,
) -> SessionResult {
    conn.npc_menu = None;
    let cat = shared.cat();
    // Hộp Hướng dẫn chỉ có nút OK (`dynamic` trống).
    let picked = open
        .dynamic
        .and_then(|_| snow::pick(&cat.snow_event, row))
        .unwrap_or(MenuAction::Close);
    match picked {
        MenuAction::Close => send(w, s2c::NPC_CLOSE, &[]).await,
        MenuAction::Guide => {
            let npc = &cat.snow_event.npc;
            let text = npc_menu::wrap(&cat.snow_event.labels.guide_text, npc_menu::LINE_MAX);
            let body = npc_say_body(npc.id, &npc.name, &text, &npc_menu::ok());
            send(w, s2c::NPC_SAY, &body).await?;
            conn.npc_menu = Some(Open::at(npc.id, None));
            Ok(())
        }
        MenuAction::Tab(tab) => {
            let now = (shared.clock)();
            let near = act(w, shared, conn, peer, |cat, p, _| {
                snow::near(cat, p, now, false)
            })
            .await?;
            if let Some((p, _)) = near {
                let cat = shared.cat();
                let body = info_body(&cat, &cat.snow_event, &p.welfare.snow, now, tab);
                send(w, s2c::SNOW_INFO, &body).await?;
                send(w, s2c::NPC_CLOSE, &[]).await?;
            }
            Ok(())
        }
    }
}

enum Op {
    Info,
    Craft { item: u32, qty: u16 },
    Free,
    Buy { qty: u16 },
    Build { qty: u16 },
    Claim { track: Track, id: u32 },
    Ranking,
}

fn read(payload: &[u8]) -> Option<Op> {
    let mut rd = Reader::new(payload);
    let op = match rd.u8()? {
        op::INFO => Op::Info,
        op::CRAFT => Op::Craft {
            item: rd.u32()?,
            qty: rd.u16()?,
        },
        op::FREE => Op::Free,
        op::BUY => Op::Buy { qty: rd.u16()? },
        op::BUILD => Op::Build { qty: rd.u16()? },
        op::CLAIM => Op::Claim {
            track: Track::from_id(rd.u8()?)?,
            id: rd.u32()?,
        },
        op::RANKING => Op::Ranking,
        _ => return None,
    };
    rd.done().then_some(op)
}

/// Gói Snow: làm một việc, trả các gói đổi, Notice, rồi luôn một SnowInfo để client hết chờ (kể cả khi bị từ chối).
pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> SessionResult {
    let Some(op) = read(payload) else {
        return bad_layout(w, "Snow").await;
    };
    let now = (shared.clock)();
    if matches!(op, Op::Ranking) {
        return ranking(w, shared, conn, peer, now).await;
    }
    let text = crate::text::translate();
    if !matches!(op, Op::Info) {
        plain(w, shared, conn, peer, |cat, p, out| match op {
            Op::Info => Ok(()),
            Op::Craft { item, qty } => snow::craft(cat, p, item, qty, now, text, out),
            Op::Free => snow::take_free(cat, p, now, text, out),
            Op::Buy { qty } => snow::buy(cat, p, qty, now, text, out),
            Op::Build { qty } => snow::build(cat, p, qty, now, text, out),
            Op::Claim { track, id } => snow::claim(cat, p, track, id, now, text, out),
            Op::Ranking => Ok(()),
        })
        .await?;
    }
    resend(w, shared, conn).await
}

/// SnowInfo cả khi không có gì đổi: client đang chờ trả lời.
pub(crate) async fn resend<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
) -> SessionResult {
    conn.snow.built = None;
    conn.snow.sent = Vec::new();
    watch(w, shared, conn).await
}

/// Việc 6: bảng xếp hạng Người Tuyết của đợt đang có (đang diễn ra hay thu dọn), chỉ đọc, không cần đứng cạnh NPC. Không có sự
/// kiện thì gửi SnowInfo tắt (client đóng cửa sổ).
async fn ranking<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    now: u64,
) -> SessionResult {
    let cat = shared.cat();
    let r = &cat.snow_event;
    if !r.phase(now).visible() {
        return resend(w, shared, conn).await;
    }
    let event = r.event_key();
    let store = shared.store.as_ref();
    let rows = match shared.ranking.snow(event, Instant::now()) {
        Some(rows) => rows,
        None => {
            let rows = Arc::new(
                super::ranking::db(w, peer, store.snow_top(event, ranking::TOP).await).await?,
            );
            shared.ranking.put_snow(event, Instant::now(), rows.clone());
            rows
        }
    };
    let me = conn.character_id.unwrap_or(0);
    let mine = super::ranking::db(w, peer, store.snow_mine(event, me).await).await?;
    send(w, s2c::SNOW_RANKING, &ranking_body(&rows, &mine)).await
}
