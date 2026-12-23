//! Trận với boss máu chung: boss thế giới và boss bản đồ (`docs/rules/boss.md`).

use game_core::boss::{BossNotice, End};

use super::*;

/// Trước mỗi lượt: máu trong trận bằng máu chung; phiên đã hết thì trả kết thúc.
pub(crate) fn boss_sync(shared: &Shared, f: &mut Fight) -> Option<End> {
    if let Some(gen) = f.map_boss {
        let hp = shared
            .map_bosses
            .lock()
            .unwrap_or_else(|e| e.into_inner())
            .hp_of(f.battle.spawn_id, f.zone, gen);
        return match hp {
            Some(hp) => {
                f.battle.mob.hp = hp;
                None
            }
            // Người khác đã hạ con này: thắng, không thưởng.
            None => {
                f.battle.no_reward = true;
                Some(End::Killed)
            }
        };
    }
    let session = f.boss?;
    let mut pool = shared.bosses.get(f.battle.spawn_id)?;
    match pool.hp_of(session, common::time::now_ms()) {
        Ok(hp) => {
            f.battle.mob.hp = hp;
            None
        }
        Err(e) => Some(e),
    }
}

/// Boss bản đồ của trận đã chết hay biến mất: đánh dấu không thưởng và trả `End::Killed`.
pub(crate) fn map_boss_gone(shared: &Shared, f: &mut Fight) -> Option<End> {
    let gen = f.map_boss?;
    let alive = shared
        .map_bosses
        .lock()
        .unwrap_or_else(|e| e.into_inner())
        .hp_of(f.battle.spawn_id, f.zone, gen)
        .is_some();
    if alive {
        return None;
    }
    f.battle.no_reward = true;
    Some(End::Killed)
}

/// Trừ phần `dealt` tăng từ `before` vào máu chung dưới khoá boss; chỉ phần trừ được mới tính vào `dealt`.
pub(crate) fn boss_hit(shared: &Shared, id: i64, f: &mut Fight, before: u64) {
    if let Some(gen) = f.map_boss {
        return map_boss_hit(shared, id, f, gen, before);
    }
    let Some(session) = f.boss else {
        return;
    };
    let spawn = f.battle.spawn_id;
    let amount = f.battle.dealt.saturating_sub(before);
    let Some(mut pool) = shared.bosses.get(spawn) else {
        return;
    };
    let h = pool.hit(session, id, amount, common::time::now_ms());
    if let Some(s) = h.broadcast {
        crate::handlers::boss::push_hp(shared, &pool, spawn, &s);
    }
    drop(pool);
    f.battle.dealt -= amount - h.credited as u64;
    f.battle.mob.hp = h.hp;
    match h.over {
        Some(End::Killed) => f.battle.result = Some(BattleResult::Won),
        Some(End::Escaped) => f.battle.result = Some(BattleResult::Fled),
        None => {}
    }
}

/// Chết thì thắng, tẩu thoát thì như bỏ chạy; nước đến sau đó không tính.
pub(crate) async fn boss_end<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    end: End,
) -> SessionResult {
    let Some(f) = conn.fight.as_mut() else {
        return Ok(());
    };
    f.deadline = None;
    if end == End::Escaped {
        f.battle.result = Some(BattleResult::Fled);
        let cat = shared.cat();
        let boss = cat
            .mob(f.battle.mob_id)
            .map_or("Boss", |m| m.name.as_str())
            .to_string();
        notice_with(w, &BossNotice::Escaped { boss }).await?;
    } else {
        f.battle.result = Some(BattleResult::Won);
    }
    finish(w, shared, conn, peer).await
}

pub(crate) async fn boss_over<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    let Some(link) = conn.boss.take() else {
        return Ok(());
    };
    let (spawn, session) = (link.spawn, link.session);
    let fighting = conn
        .fight
        .as_ref()
        .is_some_and(|f| f.boss == Some(session) && f.battle.spawn_id == spawn);
    if fighting {
        let end = shared
            .bosses
            .get(spawn)
            .and_then(|p| p.outcome(session))
            .unwrap_or(End::Escaped);
        return boss_end(w, shared, conn, peer, end).await;
    }
    Ok(())
}

/// Boss bản đồ: trừ phần `dealt` tăng từ `before` vào máu chung của con ở khu đang đánh. Hạ được thì thắng có thưởng
/// (người kết liễu; boss lang thang thì không, đồ chia qua thư: `tasks::map_boss`); con đó đã chết từ trước thì thắng
/// không thưởng.
fn map_boss_hit(shared: &Shared, id: i64, f: &mut Fight, gen: u32, before: u64) {
    let (spawn, zone) = (f.battle.spawn_id, f.zone);
    let amount = f.battle.dealt.saturating_sub(before);
    let cat = shared.cat();
    let hit = shared
        .map_bosses
        .lock()
        .unwrap_or_else(|e| e.into_inner())
        .hit(&cat, spawn, zone, gen, id, amount, common::time::now_ms());
    match hit {
        Some(h) => {
            f.battle.dealt -= amount - h.credited as u64;
            // Tranh Bá: sát thương vào máu chung cộng cho người đánh và sứ quân của họ.
            if cat.clan_war.is_boss(spawn) {
                crate::handlers::clan::war::boss_damage(shared, id, h.credited as u64);
            }
            f.battle.mob.hp = h.hp;
            if h.killed {
                f.battle.result = Some(BattleResult::Won);
                // Con boss biến mất khỏi khu: mọi người trong khu nhận danh sách quái mới.
                if let Some(map) = cat.spawn(spawn).map(|s| s.map) {
                    let body = crate::packets::battle::mobs_body(shared, map, zone);
                    shared.presence.send_in_room((map, zone), s2c::MOBS, &body);
                }
            }
        }
        None => {
            f.battle.dealt = before;
            f.battle.no_reward = true;
            f.battle.result = Some(BattleResult::Won);
        }
    }
}
