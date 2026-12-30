//! Thập Nhị Ải (docs/remake/thap-nhi-ai-plan.md): lượt leo giữ trên kết nối, trận mở thẳng không cần quái trên bản đồ. Trận ải
//! không ghi gì vào nhân vật: máu, EXP, độ bền ngoài bản đồ giữ nguyên.

use game_core::battle::rewards::Rewards;
use game_core::battle::BattleResult;
use game_core::rng::Rng;
use game_core::trials::{self, Run, TrialError};

use super::fight::{fighter_of, send_mobs};
use crate::packets::battle::{end_body, start_body, Kind};
use crate::packets::trials::{charge_body, info_body};
use crate::prelude::*;

/// Không chọn thẻ nào, không bỏ thẻ nào.
const NONE: u8 = u8::MAX;

/// Dòng "Thập Nhị Ải" của NPC: TrialInfo có cờ mở, rồi NpcClose tắt hộp chờ (client chưa biết gói này cũng không kẹt).
pub(crate) async fn open<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    let Some((p, _)) = act(w, shared, conn, peer, |_, _, _| Ok(())).await? else {
        return Ok(());
    };
    if let Err(e) = allowed(&shared.cat(), &p, conn) {
        return refuse_with(w, conn, &e).await;
    }
    info(w, shared, conn, true).await?;
    send(w, s2c::NPC_CLOSE, &[]).await
}

async fn info<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &Conn,
    open: bool,
) -> SessionResult {
    let body = info_body(&shared.cat().trials, conn.trial.as_ref(), open);
    send(w, s2c::TRIAL_INFO, &body).await
}

/// Nơi đang có luật trận riêng thì không vào được: Đấu Trường, ải Tiễu phỉ, chiến trường Tranh Bá, khu Công thành.
fn allowed(cat: &Catalog, p: &Player, conn: &Conn) -> Result<(), TrialError> {
    let r = &cat.trials;
    if !r.on() {
        return Err(TrialError::Closed);
    }
    if p.character.level < r.min_level {
        return Err(TrialError::LevelTooLow { need: r.min_level });
    }
    let map = conn.pos.map_or(p.character.map, |s| s.map);
    let special = cat.arena.enabled() && cat.arena.map == map
        || cat.clan_raid.is_raid(map)
        || cat.clan_war.is_map(map)
        || game_core::zones::is_siege_zone(presence::zone(conn));
    if special {
        return Err(TrialError::NotHere);
    }
    Ok(())
}

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> SessionResult {
    let &[what @ 1..=6, a, b] = payload else {
        return bad_layout(w, "Trials").await;
    };
    if what == 1 {
        return info(w, shared, conn, false).await;
    }
    if conn.in_battle() {
        return refuse_with(w, conn, &CommonError::InBattle).await;
    }
    let cat = shared.cat();
    let r = &cat.trials;
    let index = |v: u8| (v != NONE).then_some(v as usize);
    let done = match what {
        2 => return start(w, shared, conn, peer).await,
        3 => return enter(w, shared, conn, peer).await,
        4 => run_of(conn).and_then(|run| run.pick(r, index(a), index(b))),
        5 => run_of(conn).and_then(|run| run.camp(r, a == 1)),
        _ => run_of(conn).map(Run::lost),
    };
    match done {
        Ok(()) => info(w, shared, conn, false).await,
        Err(e) => refuse_with(w, conn, &e).await,
    }
}

fn run_of(conn: &mut Conn) -> Result<&mut Run, GameError> {
    conn.trial
        .as_mut()
        .filter(|r| !r.over())
        .ok_or_else(|| TrialError::NoRun.into())
}

async fn start<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    let Some((p, _)) = act(w, shared, conn, peer, |_, _, _| Ok(())).await? else {
        return Ok(());
    };
    if let Err(e) = allowed(&shared.cat(), &p, conn) {
        return refuse_with(w, conn, &e).await;
    }
    if conn.trial.as_ref().is_some_and(|r| !r.over()) {
        return refuse_with(w, conn, &TrialError::AlreadyRunning).await;
    }
    conn.trial = Some(Run::new(p.character.level));
    tracing::info!(
        "[{peer}] {} xuất trận Thập Nhị Ải, cấp {}",
        p.character.name,
        p.character.level
    );
    info(w, shared, conn, false).await
}

async fn enter<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    let Some((p, _)) = act(w, shared, conn, peer, |_, _, _| Ok(())).await? else {
        return Ok(());
    };
    let cat = shared.cat();
    if let Err(e) = allowed(&cat, &p, conn) {
        return refuse_with(w, conn, &e).await;
    }
    let rng = match shared.seed {
        Some(s) => Rng::new(s ^ conn.id),
        None => Rng::from_os(),
    };
    let fighter = fighter_of(&cat, &p, true);
    let made = run_of(conn).and_then(|run| {
        run.check_enter()?;
        Ok(trials::battle(&cat, run, fighter, rng)?)
    });
    let (mut battle, mob) = match made {
        Ok(v) => v,
        Err(e) => return refuse_with(w, conn, &e).await,
    };
    let secs = cat.battle.turn_secs as u32;
    let body = start_body(
        0,
        &mob,
        &battle,
        secs.min(u8::MAX as u32) as u8,
        Kind::Normal,
    );
    charge(w, &mut battle).await?;
    let turn = Duration::from_secs(secs as u64);
    let now = Instant::now();
    conn.fight = Some(Fight {
        battle,
        deadline: Some(now + turn),
        turn,
        seq: 0,
        boss: None,
        map_boss: None,
        zone: presence::zone(conn),
        started: now,
        ready: Some(now),
        reacts: Vec::new(),
        floors: Vec::new(),
        shown: 0,
        floor: 0,
        raid: None,
        trial: Some(Box::new(mob)),
    });
    send(w, s2c::BATTLE_START, &body).await
}

/// TrialCharge ngay trước gói trận nó đi kèm; trận khác thì không gửi gì.
pub(crate) async fn charge<W: AsyncWrite + Unpin>(w: &mut W, battle: &mut Battle) -> SessionResult {
    match battle.trial.as_deref_mut() {
        Some(t) => send(w, s2c::TRIAL_CHARGE, &charge_body(t)).await,
        None => Ok(()),
    }
}

/// Xong một trận ải: BattleEnd không thưởng, Mobs như trận thường (nhân vật không đổi thì không có CharacterInfo), rồi TrialInfo mở lại cửa sổ.
pub(crate) async fn finish<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    let Some(f) = conn.fight.take() else {
        return Ok(());
    };
    let cat = shared.cat();
    let b = f.battle;
    let result = b.result.unwrap_or(BattleResult::Fled);
    if let Some(run) = conn.trial.as_mut() {
        let gate = run.gate() + 1;
        if result == BattleResult::Won {
            let mut rng = b.rng.clone();
            run.won(
                &cat.trials,
                b.player.hp,
                b.player.max_hp,
                b.player.revived,
                &mut rng,
            );
        } else {
            run.lost();
        }
        let n = b.trial.as_ref().map(|t| t.count).unwrap_or_default();
        tracing::info!(
            "[{peer}] Thập Nhị Ải: ải {gate} {result:?}, còn {}/1000 máu, {} lượt quái, {} giây, Đỡ đủ {} Đỡ dở {} Phản {} trúng {}, thẻ {:?}",
            run.hp,
            b.mob_actions,
            f.started.elapsed().as_secs(),
            n.guarded,
            n.partial,
            n.countered,
            n.hit,
            run.hand,
        );
    }
    let body = end_body(&cat, result, &Rewards::default(), &[]);
    send(w, s2c::BATTLE_END, &body).await?;
    let Some((p, out)) = act(w, shared, conn, peer, |_, _, _| Ok(())).await? else {
        return Ok(());
    };
    send_outcome(w, (shared.clock)(), &cat, &p, &out, true).await?;
    send_mobs(w, shared, (p.character.map, f.zone)).await?;
    info(w, shared, conn, true).await
}
