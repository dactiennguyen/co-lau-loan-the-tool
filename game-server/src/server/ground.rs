//! Đồ rơi trên đất trên kết nối: đặt đồ của trận thắng xuống đất và báo cả bản đồ, gửi danh sách khi vào bản đồ,
//! nhặt (c2s PickUp), dọn món hết hạn. Luật ở `crate::ground`; bảng gói ở README.md, mục "Đồ rơi".
//!
//! Người làm rơi, người nhặt nhận gói đồ trên đất thẳng trong lượt trả lời của mình (ghi ra `w`); người khác cùng bản
//! đồ nhận qua kênh của `presence`. Món hết hạn do `run` báo cho cả bản đồ.

use super::*;
use crate::ground::{self, Drop, GroundItem, EXPIRED, PER_PACKET, PICKED};

/// Mỗi bấy nhiêu thì dọn món hết hạn một lần (món hết hạn mà chưa dọn cũng không nhặt được, không có trong danh sách).
pub const SWEEP_EVERY: Duration = Duration::from_millis(500);

/// Dọn món hết hạn mãi mãi (chạy cùng `serve`): báo GroundRemove (lý do 1) cho người trên bản đồ đó.
pub(super) async fn run(shared: Shared) {
    let mut tick = tokio::time::interval(SWEEP_EVERY);
    tick.set_missed_tick_behavior(tokio::time::MissedTickBehavior::Delay);
    loop {
        tick.tick().await;
        for (map, id) in shared.ground.sweep() {
            let body = ground::remove_body(map, id, EXPIRED);
            shared.presence.send_on_map(map, s2c::GROUND_REMOVE, &body);
        }
    }
}

/// Vào bản đồ `map` (vào game, qua cổng): gửi GroundList các món đang nằm đó, sau Players. Không có món nào thì không
/// gửi (client bỏ hết đồ trên đất mỗi khi nhận Map). Quá `PER_PACKET` món thì phần sau đến bằng GroundAdd.
pub(super) async fn send_list<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    map: u16,
) -> Result<(), String> {
    let items = shared.ground.list(map);
    let cat = &shared.catalog;
    for (i, chunk) in items.chunks(PER_PACKET).enumerate() {
        let op = if i == 0 {
            s2c::GROUND_LIST
        } else {
            s2c::GROUND_ADD
        };
        send(w, op, &ground::items_body(cat, &shared.ground, map, chunk)).await?;
    }
    Ok(())
}

/// Đồ của trận thắng rơi xuống chỗ nhân vật đứng: báo GroundAdd (và GroundRemove cho món bị bỏ) cho người khác cùng
/// bản đồ qua kênh của họ, cho mình thì gửi thẳng.
pub(super) async fn dropped<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &Conn,
    drops: &[Drop],
) -> Result<(), String> {
    let (Some(id), Some(pos)) = (conn.character_id, conn.pos) else {
        return Ok(());
    };
    if drops.is_empty() {
        return Ok(());
    }
    let cat = &shared.catalog;
    let max_x = cat
        .map(pos.map)
        .map_or(u16::MAX, |m| m.width.saturating_sub(1));
    let placed = shared
        .ground
        .place(pos.map, id, (pos.x, pos.y), max_x, drops);
    let mut bodies = Vec::new();
    for &(gone, reason) in &placed.removed {
        bodies.push((
            s2c::GROUND_REMOVE,
            ground::remove_body(pos.map, gone, reason),
        ));
    }
    for chunk in placed.added.chunks(PER_PACKET) {
        let body = ground::items_body(cat, &shared.ground, pos.map, chunk);
        bodies.push((s2c::GROUND_ADD, body));
    }
    for (op, body) in &bodies {
        shared.presence.send_on_map_except(pos.map, id, *op, body);
    }
    for (op, body) in &bodies {
        send(w, *op, body).await?;
    }
    Ok(())
}

/// Món vừa rời khỏi đất vì có người nhặt: báo người khác cùng bản đồ, rồi mình.
async fn picked<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    who: i64,
    map: u16,
    it: &GroundItem,
    reason: u8,
) -> Result<(), String> {
    let body = ground::remove_body(map, it.id, reason);
    shared
        .presence
        .send_on_map_except(map, who, s2c::GROUND_REMOVE, &body);
    send(w, s2c::GROUND_REMOVE, &body).await
}

/// PickUp: nhặt món `id` trên bản đồ đang đứng (đứng đâu cũng được, như game gốc). Lấy món ra khỏi đất dưới khoá
/// trước (hai người cùng nhặt thì chỉ một người được), rồi cộng vào nhân vật; bị từ chối (túi đầy, ví đã tối đa)
/// thì trả món về đất, lỗi database thì không (xem dưới). Từ chối thì chỉ báo (Notice), như `s2c/1256` của game gốc.
pub(super) async fn pick_up<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    id: u64,
) -> Result<(), String> {
    let (Some(who), Some(pos)) = (conn.character_id, conn.pos) else {
        return fail(w, "Chưa vào game").await;
    };
    let map = pos.map;
    let it = match shared.ground.take(map, id, who) {
        Ok(it) => it,
        Err(e) => return notice(w, e.text()).await,
    };
    let done = act(w, shared, conn, peer, |cat, p, out| {
        ground::grant(cat, p, &it, out)
    })
    .await;
    match done {
        Ok(Some((p, out))) => {
            picked(w, shared, who, map, &it, PICKED).await?;
            send_outcome(w, &shared.catalog, &p, &out, true).await
        }
        // Từ chối (túi đầy, đã báo): món nằm lại chỗ cũ; vừa hết hạn thì báo mất.
        Ok(None) => {
            if !shared.ground.put_back(map, it) {
                picked(w, shared, who, map, &it, EXPIRED).await?;
            }
            Ok(())
        }
        // Lỗi database (kết nối sắp đóng): không biết transaction đã ghi hay chưa (commit có thể đã xong mà báo lỗi),
        // nên không trả món về đất, kẻo thành hai món. Mất một món trên đất còn hơn nhân đôi.
        Err(e) => {
            picked(w, shared, who, map, &it, PICKED).await.ok();
            Err(e)
        }
    }
}

/// Gói đồ trên đất cho test và client thử (`server::client` có lại các hàm này).
pub mod client {
    pub use crate::ground::client::*;
}
