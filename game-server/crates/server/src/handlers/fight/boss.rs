//! Trận với boss thế giới, máu chung (`docs/rules/boss.md`).

use game_core::boss::End;

use super::*;

/// Trước mỗi lượt: máu trong trận bằng máu chung; phiên đã hết thì trả kết thúc.
pub(crate) fn boss_sync(shared: &Shared, f: &mut Fight) -> Option<End> {
    let session = f.boss?;
    let mut pool = shared.bosses.get(f.battle.spawn_id)?;
    match pool.hp_of(session, inventory::now_ms()) {
        Ok(hp) => {
            f.battle.mob.hp = hp;
            None
        }
        Err(e) => Some(e),
    }
}

/// Trừ phần `dealt` tăng từ `before` vào máu chung dưới khoá boss; chỉ phần trừ được mới tính vào `dealt`.
pub(crate) fn boss_hit(shared: &Shared, id: i64, f: &mut Fight, before: u64) {
    let Some(session) = f.boss else {
        return;
    };
    let spawn = f.battle.spawn_id;
    let amount = f.battle.dealt.saturating_sub(before);
    let Some(mut pool) = shared.bosses.get(spawn) else {
        return;
    };
    let h = pool.hit(session, id, amount, inventory::now_ms());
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
) -> Result<(), String> {
    let Some(f) = conn.fight.as_mut() else {
        return Ok(());
    };
    f.deadline = None;
    if end == End::Escaped {
        f.battle.result = Some(BattleResult::Fled);
        let name = shared
            .catalog
            .mob(f.battle.mob_id)
            .map_or("Boss", |m| m.name.as_str());
        notice(w, &format!("{name} đã tẩu thoát")).await?;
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
) -> Result<(), String> {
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
