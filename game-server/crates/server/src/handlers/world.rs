//! Đi lại trên bản đồ, nói chuyện với NPC, qua cổng (`docs/rules/movement.md`).

use crate::packets::map::{map_body, position_body};
use crate::packets::quests::npc_say_body;
use crate::prelude::*;
use game_core::npc_menu::{self, Open, Picked};

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    opcode: u16,
    payload: &[u8],
) -> Result<(), String> {
    let mut rd = Reader::new(payload);
    match opcode {
        c2s::TALK_NPC => {
            let Some(npc) = rd.u32().filter(|_| rd.done()) else {
                return fail(w, "Gói TalkNpc sai bố cục").await;
            };
            // Nói chuyện lại thì bỏ menu cũ (như `c2s/13` của game gốc đặt về menu gốc).
            conn.npc_menu = None;
            if let Some((p, out)) = act(w, shared, conn, peer, |cat, p, out| {
                quests::talk(cat, p, npc, out)
            })
            .await?
            {
                send_outcome(w, &shared.cat(), &p, &out, true).await?;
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
                return fail(w, "Gói NpcChoose sai bố cục").await;
            };
            if !rd.done() {
                return fail(w, "Gói NpcChoose sai bố cục").await;
            }
            choose(w, shared, conn, peer, npc, row).await?;
        }
        c2s::MOVE => {
            let (Some(x), Some(y)) = (rd.u16(), rd.u16()) else {
                return fail(w, "Gói Move sai bố cục").await;
            };
            // Move bản cũ chỉ có x, y (README, bảng giao thức).
            let (state, facing) = match (rd.u8(), rd.u8()) {
                (Some(st), Some(f)) if movement::state::valid(st) && f <= 1 => (st, Some(f)),
                (None, None) => (movement::state::RUN, None),
                _ => return fail(w, "Gói Move sai bố cục").await,
            };
            if !rd.done() {
                return fail(w, "Gói Move sai bố cục").await;
            }
            let Some(pos) = conn.pos.as_mut() else {
                return fail(w, "Chưa vào game").await;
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
            pos.budget.fill(now - pos.at, shared.walk_speed);
            pos.at = now;
            let ok = shared.cat().inside(pos.map, x, y)
                && jump_at.is_none_or(|t| now - t <= movement::JUMP_TIME)
                && layout.is_none_or(|l| movement::check(l, from, pos.ground_y, to).is_ok())
                && pos.budget.spend((pos.x, pos.y), (x, y));
            if ok {
                (pos.x, pos.y, pos.dirty) = (x, y, true);
                (pos.state, pos.facing, pos.jump_at) = (state, facing, jump_at);
                if movement::state::grounded(state)
                    || movement::state::ladder(state)
                    || layout.is_some_and(|l| movement::standing(l, x, y))
                {
                    pos.ground_y = y;
                }
                presence::moved(shared, conn, x, y, state, facing, now);
            } else {
                send(w, s2c::POSITION, &position_body(pos.x, pos.y)).await?;
            }
        }
        c2s::USE_PORTAL => {
            let Some(id) = rd.u32().filter(|_| rd.done()) else {
                return fail(w, "Gói UsePortal sai bố cục").await;
            };
            if let Some((p, out)) = act(w, shared, conn, peer, |cat, p, out| {
                use_portal(cat, p, id, out)
            })
            .await?
            {
                let look = items::look_of(&shared.cat(), &p);
                let others = presence::join(shared, conn, &p.character, Some(look), None)
                    .unwrap_or_default();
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
                super::ground::send_list(w, shared, room).await?;
                send_outcome(w, &shared.cat(), &p, &out, true).await?;
            }
        }
        other => return fail(w, &format!("Opcode không hỗ trợ: {other}")).await,
    }
    Ok(())
}

pub(crate) fn use_portal(
    cat: &Catalog,
    p: &mut Player,
    id: u32,
    out: &mut Outcome,
) -> Result<(), String> {
    let portal = cat
        .portal(id)
        .ok_or_else(|| format!("Không có cổng {id}"))?;
    let c = &p.character;
    if portal.map != c.map || !portal.reaches(c.x, c.y, PORTAL_RANGE) {
        return Err(format!("Hãy lại gần {} để đi qua", portal.name));
    }
    if c.level < portal.min_level {
        return Err(format!(
            "Cần đạt cấp {} để đi qua {}",
            portal.min_level, portal.name
        ));
    }
    quests::entered_map(cat, p, portal.to_map, portal.to_x, portal.to_y, out);
    Ok(())
}

/// NpcChoose (`docs/rules/npc-menu.md`): chỉ làm nút của hộp thoại đang mở (đúng NPC, đúng mã dòng). Lần nào cũng trả
/// một gói (NpcSay, Notice hay NpcClose) vì client chờ trả lời với hộp "Vui lòng chờ..." không hẹn giờ. Menu khai trong
/// dữ liệu không đổi gì của nhân vật; dòng server tự làm (Mã quà tặng, Đổi lượng, Nhiệm vụ hàng ngày, Điểm năng động)
/// đi qua `elder`.
async fn choose<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    npc: u32,
    row: u8,
) -> Result<(), String> {
    let Some(open) = conn.npc_menu.clone().filter(|o| o.npc == npc) else {
        return send(w, s2c::NPC_CLOSE, &[]).await;
    };
    let Some(pos) = conn.pos else {
        return fail(w, "Chưa vào game").await;
    };
    let cat = shared.cat();
    let def = match npc_menu::reach(&cat, pos.map, pos.x, pos.y, npc) {
        Ok(d) => d,
        Err(e) => {
            conn.npc_menu = None;
            return notice(w, &e).await;
        }
    };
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
        Some(Picked::Unavailable(label)) => {
            conn.npc_menu = None;
            notice(w, &npc_menu::unavailable_notice(&label)).await?;
        }
        Some(Picked::Menu { path, text, rows }) => {
            send(w, s2c::NPC_SAY, &npc_say_body(npc, &def.name, &text, &rows)).await?;
            conn.npc_menu = Some(Open::at(npc, Some(path)));
        }
    }
    Ok(())
}
