//! Đi lại trên bản đồ, nói chuyện với NPC, qua cổng, Bản đồ thế giới (`docs/rules/movement.md`).

use crate::packets::map::{map_body, position_body, world_map_body};
use crate::packets::quests::npc_say_body;
use crate::prelude::*;
use game_core::npc_menu::{self, Open, Picked};
use game_core::travel::{self, Passage};

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    match opcode {
        c2s::TALK_NPC => {
            let Some(npc) = rd.u32().filter(|_| rd.done()) else {
                return bad_layout(w, "TalkNpc").await;
            };
            // Nói chuyện lại thì bỏ menu cũ (như `c2s/13` của game gốc đặt về menu gốc).
            conn.npc_menu = None;
            if super::snow::is_npc(shared, npc) {
                return super::snow::talk(w, shared, conn, peer).await;
            }
            if let Some((p, out)) = act(w, shared, conn, peer, |cat, p, out| {
                quests::talk(cat, p, npc, out)
            })
            .await?
            {
                send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
                // Hộp thoại client đang hiện là gói NpcSay cuối: menu gốc khi NPC chỉ chào, không thì lời nhiệm vụ với nút OK.
                conn.npc_menu = if out.greeted.is_some() {
                    out.greeted.map(|npc| Open::at(npc, Some(Vec::new())))
                } else {
                    out.says.last().map(|&(npc, _)| Open::at(npc, None))
                };
                if let Some((_, mob)) = out.duel {
                    super::fight::duel(w, shared, conn, peer, &p, mob).await?;
                }
            }
        }
        c2s::NPC_CHOOSE => {
            let (Some(npc), Some(row)) = (rd.u32(), rd.u8()) else {
                return bad_layout(w, "NpcChoose").await;
            };
            if !rd.done() {
                return bad_layout(w, "NpcChoose").await;
            }
            choose(w, shared, conn, peer, npc, row).await?;
        }
        c2s::MOVE => {
            let (Some(x), Some(y)) = (rd.u16(), rd.u16()) else {
                return bad_layout(w, "Move").await;
            };
            // Move bản cũ chỉ có x, y (README, bảng giao thức).
            let (state, facing) = match (rd.u8(), rd.u8()) {
                (Some(st), Some(f)) if movement::state::valid(st) && f <= 1 => (st, Some(f)),
                (None, None) => (movement::state::RUN, None),
                _ => return bad_layout(w, "Move").await,
            };
            if !rd.done() {
                return bad_layout(w, "Move").await;
            }
            // Mặc cánh thì client bay ở trạng thái đứng, chạy (docs/rules/movement.md#bay-bằng-cánh).
            let check = if presence::winged(conn) {
                movement::check_winged
            } else {
                movement::check
            };
            let Some(pos) = conn.pos.as_mut() else {
                return fail_with(w, &CommonError::NotInGame).await;
            };
            let state = if facing.is_none() && x == pos.x {
                movement::state::STAND
            } else {
                state
            };
            let facing = facing.unwrap_or(match x.cmp(&pos.x) {
                std::cmp::Ordering::Less => 0,
                std::cmp::Ordering::Greater => 1,
                std::cmp::Ordering::Equal => pos.facing,
            });
            let now = Instant::now();
            let layout = physics(&shared.cat(), &shared.layouts, pos.map);
            // Client đứng ở đáy bản đồ là y = cao; toạ độ hợp lệ là 0..cao.
            let y = match (layout, shared.cat().map(pos.map)) {
                (Some(_), Some(m)) if y == m.height => y - 1,
                _ => y,
            };
            let from = movement::Spot {
                x: pos.x,
                y: pos.y,
                state: pos.state,
            };
            let to = movement::Spot { x, y, state };
            // Nhảy tiếp thì giữ lúc bắt đầu (`JUMP_TIME`); trạng thái khác rồi nhảy là đã chạm đất ở giữa hai gói.
            let jump_at = match state {
                movement::state::JUMP if pos.state == movement::state::JUMP => pos.jump_at,
                movement::state::JUMP => Some(now),
                _ => None,
            };
            // Đổ thời gian vào thùng quãng đi cả khi bước bị từ chối.
            let gap = now - pos.at;
            pos.budget.fill(gap, shared.walk_speed);
            pos.at = now;
            let pace = conn.run_meter.claim(now, x, pos.x, shared.walk_speed);
            // Xét theo thứ tự; chỉ trừ thùng quãng đi khi mọi luật khác qua.
            let reject = if !shared.cat().inside(pos.map, x, y) {
                Some(movement::Reject::Outside)
            } else if jump_at.is_some_and(|t| now - t > movement::JUMP_TIME) {
                Some(movement::Reject::JumpTime)
            } else if layout.is_some_and(|l| check(l, from, pos.ground_y, to).is_err()) {
                Some(movement::Reject::Physics)
            } else if !pos.budget.spend((pos.x, pos.y), (x, y)) {
                Some(movement::Reject::Speed)
            } else {
                None
            };
            if let Some(r) = reject {
                let lag = pos.lag.rejected(now, r, pace, gap);
                let (map, back) = (pos.map, position_body(pos.x, pos.y));
                rejected(shared, conn, r, lag, map);
                send(w, s2c::POSITION, &back).await?;
            } else {
                (pos.x, pos.y, pos.dirty) = (x, y, true);
                (pos.state, pos.facing, pos.jump_at) = (state, facing, jump_at);
                pos.lag.accepted();
                if movement::state::grounded(state)
                    || movement::state::ladder(state)
                    || layout.is_some_and(|l| movement::standing(l, x, y))
                {
                    pos.ground_y = y;
                }
                presence::moved(shared, conn, x, y, state, facing, now);
            }
        }
        c2s::USE_PORTAL => {
            let Some(id) = rd.u32().filter(|_| rd.done()) else {
                return bad_layout(w, "UsePortal").await;
            };
            let mut passage = Passage::Moved;
            if let Some((p, out)) = act(w, shared, conn, peer, |cat, p, out| {
                passage = travel::use_portal(cat, p, id, out)?;
                Ok(())
            })
            .await?
            {
                match passage {
                    // Biển "Bản đồ": game gốc trả s2c/13 ("M99", …) rồi client xin s2c/11 "M99"; ở đây một gói.
                    Passage::WorldMap => {
                        let body = world_map_body(&shared.cat(), &p, true);
                        send(w, s2c::WORLD_MAP, &body).await?;
                    }
                    Passage::Moved => arrive(w, shared, conn, &p, &out).await?,
                }
            }
        }
        c2s::WORLD_MAP => {
            if !rd.done() {
                return bad_layout(w, "WorldMap").await;
            }
            // Chỉ đọc nhân vật (cấp, nhiệm vụ); `act` cũng lấy chỗ đứng của kết nối.
            if let Some((p, _)) = act(w, shared, conn, peer, |_, _, _| Ok(())).await? {
                send(w, s2c::WORLD_MAP, &world_map_body(&shared.cat(), &p, false)).await?;
            }
        }
        c2s::ENTER_REGION => {
            let Some(row) = rd.u8().filter(|_| rd.done()) else {
                return bad_layout(w, "EnterRegion").await;
            };
            if let Some((p, out)) = act(w, shared, conn, peer, |cat, p, out| {
                travel::enter_region(cat, p, row, out)
            })
            .await?
            {
                arrive(w, shared, conn, &p, &out).await?;
            }
        }
        other => return unknown_opcode(w, other).await,
    }
    Ok(())
}

/// Sau khi đổi bản đồ (cổng, Bản đồ thế giới): Map, Zone, Mobs, Players, GroundList rồi các gói của `out`.
pub(crate) async fn arrive<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    p: &Player,
    out: &Outcome,
) -> SessionResult {
    let look = items::look_of(&shared.cat(), p, (shared.clock)());
    let hp = presence::Hp::of(&shared.cat(), p);
    let others = super::clan::join(shared, conn, &p.character, look, hp).await;
    let room = (p.character.map, presence::zone(conn));
    send(
        w,
        s2c::MAP,
        &map_body(&shared.cat(), &shared.layouts, &p.character),
    )
    .await?;
    super::zones::send_zone(w, room).await?;
    super::fight::send_mobs(w, shared, room).await?;
    presence::send_players(w, &others).await?;
    super::clan::arrived(w, shared, p.character.id, &others).await?;
    super::ground::send_list(w, shared, room).await?;
    send_outcome(w, (shared.clock)(), &shared.cat(), p, out, true).await
}

/// NpcChoose (`docs/rules/npc-menu.md`): chỉ làm nút của hộp thoại đang mở (đúng NPC, đúng mã dòng). Lần nào cũng trả
/// một gói (NpcSay, Notice hay NpcClose) vì client chờ trả lời với hộp "Vui lòng chờ..." không hẹn giờ. Menu khai trong
/// dữ liệu không đổi gì của nhân vật; dòng server tự làm (Mã quà tặng, Đổi Kim, Nhiệm vụ hàng ngày, Điểm năng động)
/// đi qua `elder`.
async fn choose<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    npc: u32,
    row: u8,
) -> SessionResult {
    let Some(open) = conn.npc_menu.clone().filter(|o| o.npc == npc) else {
        return send(w, s2c::NPC_CLOSE, &[]).await;
    };
    if super::snow::is_npc(shared, npc) {
        if row == npc_menu::BACK {
            return super::snow::talk(w, shared, conn, peer).await;
        }
        return super::snow::choose(w, shared, conn, peer, open, row).await;
    }
    let Some(pos) = conn.pos else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    let cat = shared.cat();
    let def = match npc_menu::reach(&cat, pos.map, pos.x, pos.y, npc) {
        Ok(d) => d,
        Err(e) => {
            conn.npc_menu = None;
            return notice_with(w, &e).await;
        }
    };
    if row == npc_menu::BACK {
        let Some(Picked::Menu { path, text, rows }) = npc_menu::back(&cat, def, &open) else {
            return send(w, s2c::NPC_CLOSE, &[]).await;
        };
        send(w, s2c::NPC_SAY, &npc_say_body(npc, &def.name, &text, &rows)).await?;
        conn.npc_menu = Some(Open::at(npc, Some(path)));
        return Ok(());
    }
    if let Some(dynamic) = open.dynamic.clone() {
        let name = def.name.clone();
        return super::elder::choose(w, shared, conn, peer, npc, &name, dynamic, row).await;
    }
    match npc_menu::choose(&cat, def, &open, row) {
        None => send(w, s2c::NPC_CLOSE, &[]).await?,
        Some(Picked::Action(action)) => {
            let name = def.name.clone();
            super::elder::open(w, shared, conn, peer, npc, &name, action).await?;
        }
        Some(Picked::Close) => {
            conn.npc_menu = None;
            send(w, s2c::NPC_CLOSE, &[]).await?;
        }
        Some(Picked::Unavailable(label) | Picked::Off(label)) => {
            conn.npc_menu = None;
            notice_with(w, &npc_menu::unavailable_notice(&label)).await?;
        }
        Some(Picked::Menu { path, text, rows }) => {
            send(w, s2c::NPC_SAY, &npc_say_body(npc, &def.name, &text, &rows)).await?;
            conn.npc_menu = Some(Open::at(npc, Some(path)));
        }
    }
    Ok(())
}

/// Đếm một bước đi bị chặn; đủ `Rejects::FLUSH` thì ghi một dòng Nhật ký nhân vật (luật cảnh báo `move_reject`).
pub(crate) fn rejected(shared: &Shared, conn: &mut Conn, r: movement::Reject, lag: bool, map: u16) {
    if conn.rejects.add(r, lag, map) {
        flush_rejects(shared, conn);
    }
}

/// Nhịp Ping cho biết đồng hồ của client; chạy nhanh thì ghi ngay vào dòng Nhật ký `move_reject`.
pub(crate) fn clock_ping(shared: &Shared, conn: &mut Conn) {
    let rate = conn.clock_meter.ping(Instant::now());
    if let (Some(rate), Some(pos)) = (rate, conn.pos) {
        conn.rejects.add_clock(rate, pos.map);
        flush_rejects(shared, conn);
    }
}

/// Ghi các bước bị chặn còn đếm (đủ `Rejects::FLUSH`, hay lúc rời game).
pub(crate) fn flush_rejects(shared: &Shared, conn: &mut Conn) {
    let (Some(id), Some(r)) = (conn.character_id, conn.rejects.take()) else {
        return;
    };
    // Nguồn `other`: nguồn của gói Move là `quest` (Đến chỗ của nhiệm vụ), không hợp với dòng này.
    let entry = game_core::history::move_rejects(&r);
    shared
        .history
        .journal(id, "other", (shared.clock)(), vec![entry]);
}
