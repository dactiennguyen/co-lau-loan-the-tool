//! Chỉ số một món đang mặc, trong túi hay trong kho (`docs/rules/items.md#chỉ-số-riêng-từng-món`). Chỉ đọc, dùng được trong trận.

use game_core::gear;

use crate::packets::character::{bag_body, durability_body, equipment_body, info_body};
use crate::packets::gear::{bonus_body, detail_body};
use crate::packets::map::map_graph_body;
use crate::packets::quests::{quest_goals_body, quest_maps_body, quests_body};
use crate::prelude::*;

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    let (Some(place), Some(slot)) = (rd.u8(), rd.u8()) else {
        return bad_layout(w, "ItemDetail").await;
    };
    if !rd.done() || place > gear::STASH {
        return bad_layout(w, "ItemDetail").await;
    }
    let mut found = None;
    act(w, shared, conn, peer, |cat, p, _| {
        let d = gear::detail(cat, p, place, slot)?;
        let b = gear::bonus(cat, p, &d);
        found = Some((d, b));
        Ok(())
    })
    .await?;
    if let Some((d, b)) = found {
        send(w, s2c::ITEM_DETAIL, &detail_body(&shared.cat(), &d)).await?;
        send(w, s2c::GEAR_BONUS, &bonus_body(&b)).await?;
    }
    Ok(())
}

/// Bản `[gear]` hay bảng EXP đổi lúc chạy (khoá `gear`, `level_exp`; `presence::Event::Refresh`): đọc lại nhân vật trong
/// vòng của phiên (không lẫn với gói đang xử lý), gửi CharacterInfo (EXP cần lên cấp), Equipment, Bag, Durability tính
/// theo bản mới. EXP đã vượt mốc mới thì lên cấp ngay như lúc vào game (có thể nhiều cấp: điểm, Notice lên cấp, nhiệm vụ
/// mở theo cấp; không gửi thư quà mốc, như lên cấp lúc vào game, docs/rules/mail.md#thư-quà-đạt-cấp). Chưa vào game thì
/// bỏ qua.
pub(crate) async fn refresh<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    if conn.character_id.is_none() || conn.pos.is_none() {
        return Ok(());
    }
    // Đang trong trận (quái hay khiêu chiến): trận giữ chỉ số lúc vào trận, gửi CharacterInfo giữa trận dễ làm client vẽ
    // sai máu. Trận xong vòng phiên (`router`) gọi lại.
    if conn.in_battle() {
        conn.gear_stale = true;
        return Ok(());
    }
    conn.gear_stale = false;
    let Some((p, out)) = act_with(w, shared, conn, peer, false, |cat, p, out| {
        if characters::gain_exp(&mut p.character, 0, cat) > 0 {
            out.notices.push(game_core::action::CommonNotice::LevelUp {
                level: p.character.level,
            });
            quests::refresh(cat, p, out);
        }
        Ok(())
    })
    .await?
    else {
        return Ok(());
    };
    let cat = shared.cat();
    // Notice lên cấp, nhiệm vụ vừa xong (không gửi lại gói nào: các gói đó gửi đủ ngay dưới).
    send_outcome(w, (shared.clock)(), &cat, &p, &out, false).await?;
    if out.quests_changed {
        let (quests, goals) = (quests_body(&cat, &p), quest_goals_body(&cat, &p));
        send(w, s2c::QUESTS, &quests).await?;
        send(w, s2c::QUEST_GOALS, &goals).await?;
        send(w, s2c::QUEST_MAPS, &quest_maps_body(&cat, &p)).await?;
        send(w, s2c::MAP_GRAPH, &map_graph_body(&cat, &p)).await?;
    }
    send(
        w,
        s2c::CHARACTER_INFO,
        &info_body(&cat, &p, (shared.clock)()),
    )
    .await?;
    send_costume(w, &cat, &p).await?;
    send(w, s2c::EQUIPMENT, &equipment_body(&cat, &p)).await?;
    let cap = game_core::items::capacity(&p.character);
    send(w, s2c::BAG, &bag_body(&cat, cap, &p.bag)).await?;
    send(w, s2c::DURABILITY, &durability_body(&cat, &p)).await
}
