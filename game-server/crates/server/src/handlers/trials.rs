//! Thập Nhị Ải (docs/rules/trials.md): lượt leo nằm trong Phúc lợi của nhân vật, trận mở thẳng không cần quái trên bản đồ. Trận
//! ải không đụng máu, EXP, độ bền ngoài bản đồ.

use game_core::battle::rewards::Rewards;
use game_core::battle::BattleResult;
use game_core::npc_menu;
use game_core::rng::Rng;
use game_core::trials::{self, Cut, Fought, TrialError};

use super::fight::{fighter_of, send_mobs};
use crate::packets::battle::{end_body, start_body, Kind};
use crate::packets::trials::{charge_body, info_body};
use crate::prelude::*;

/// Nguồn trong lịch sử đồ và Nhật ký: lượt leo có thể hết trong gói của trận hay của NPC, không chỉ gói Trials.
const SOURCE: &str = "trials";

/// Không chọn thẻ nào, không bỏ thẻ nào.
const NONE: u8 = u8::MAX;

/// Dòng "Thập Nhị Ải" của NPC: TrialInfo có cờ mở, rồi NpcClose tắt hộp chờ (client chưa biết gói này cũng không kẹt).
pub(crate) async fn open<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    let Some(p) = sync(w, shared, conn, peer).await? else {
        return Ok(());
    };
    // Chế độ vừa tắt hay vừa nâng cấp vào: lượt còn quà vẫn mở được để dừng, nhận quà; vào ải thì `enter` kiểm lại.
    let owed =
        trials::today(&p, (shared.clock)()).is_some_and(|r| !r.claimed && !r.gifts.is_empty());
    match Place::of(conn).allows(&shared.cat(), &p) {
        Err(TrialError::Closed | TrialError::LevelTooLow { .. }) if owed => {}
        Err(e) => return refuse_with(w, conn, &e).await,
        Ok(()) => {}
    }
    info(w, shared, &p, true).await?;
    send(w, s2c::NPC_CLOSE, &[]).await
}

/// Nhân vật với lượt leo đã đưa về đúng lúc này (`trials::sync`). `None`: không đọc được, đã báo.
async fn sync<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult<Option<Player>> {
    let now = (shared.clock)();
    let live = conn.fight.as_ref().is_some_and(|f| f.trial.is_some());
    let got = act_as(w, shared, conn, peer, SOURCE, |cat, p, out| {
        trials::sync(cat, p, now, live, out);
        Ok(())
    })
    .await?;
    let Some((p, out)) = got else {
        return Ok(None);
    };
    send_outcome(w, now, &shared.cat(), &p, &out, true).await?;
    Ok(Some(p))
}

async fn info<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    p: &Player,
    open: bool,
) -> SessionResult {
    let now = (shared.clock)();
    let run = trials::today(p, now);
    let body = info_body(&shared.cat(), run, p.character.level, open, now);
    send(w, s2c::TRIAL_INFO, &body).await
}

/// Chỗ nhân vật đang đứng.
#[derive(Clone, Copy)]
struct Place {
    /// Bản đồ và chân nhân vật lúc gói tới; `None` khi chưa vào game (đọc chỗ đã lưu).
    pos: Option<(u16, u16, u16)>,
    zone: u8,
}

impl Place {
    fn of(conn: &Conn) -> Place {
        Place {
            pos: conn.pos.map(|s| (s.map, s.x, s.y)),
            zone: presence::zone(conn),
        }
    }

    /// Nơi đang có luật trận riêng thì không vào được: Đấu Trường, ải Tiễu phỉ, chiến trường Tranh Bá, khu Công thành.
    fn allows(self, cat: &Catalog, p: &Player) -> Result<(), TrialError> {
        let r = &cat.trials;
        if !r.on() {
            return Err(TrialError::Closed);
        }
        if p.character.level < r.min_level {
            return Err(TrialError::LevelTooLow { need: r.min_level });
        }
        let (map, _, _) = self.at(p);
        let special = cat.arena.enabled() && cat.arena.map == map
            || cat.clan_raid.is_raid(map)
            || cat.clan_war.is_map(map)
            || game_core::zones::is_siege_zone(self.zone);
        if special {
            return Err(TrialError::NotHere);
        }
        Ok(())
    }

    fn at(self, p: &Player) -> (u16, u16, u16) {
        let c = &p.character;
        self.pos.unwrap_or((c.map, c.x, c.y))
    }

    /// Xuất trận và vào ải chỉ từ cạnh NPC của chế độ (cửa sổ mở từ dòng "Vượt Tháp"): gói gửi từ bản đồ khác không leo được.
    fn by_npc(self, cat: &Catalog, p: &Player) -> Result<(), CommonError> {
        let (map, x, y) = self.at(p);
        npc_menu::reach(cat, map, x, y, cat.trials.npc).map(|_| ())
    }
}

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> SessionResult {
    // Việc 7 kèm giá đã đồng ý.
    let (what, a, b, agreed) = match *payload {
        [7, a, b, c, d, e, f] => (7, a, b, u32::from_be_bytes([c, d, e, f])),
        [what @ (1..=6 | 8), a, b] => (what, a, b, 0),
        _ => return bad_layout(w, "Trials").await,
    };
    if what != 1 && conn.in_battle() {
        return refuse_with(w, conn, &CommonError::InBattle).await;
    }
    let Some(p) = sync(w, shared, conn, peer).await? else {
        return Ok(());
    };
    if what == 1 {
        return info(w, shared, &p, false).await;
    }
    // Vừa qua 0:00 hay quản trị vừa cho leo lại: cửa sổ còn mở của lượt cũ thì vẽ lại.
    if matches!(what, 3..=8) && trials::today(&p, (shared.clock)()).is_none() {
        info(w, shared, &p, false).await?;
        return match what {
            8 => refuse_with(w, conn, &TrialError::NoGifts).await,
            _ if p.welfare.trial.is_none() => refuse_with(w, conn, &TrialError::NoRun).await,
            _ => Ok(()),
        };
    }
    if matches!(what, 3 | 7) {
        return enter(w, shared, conn, peer, (what == 7).then_some(agreed)).await;
    }
    let now = (shared.clock)();
    let place = Place::of(conn);
    let index = |v: u8| (v != NONE).then_some(v as usize);
    let got = act(w, shared, conn, peer, |cat, p, out| match what {
        2 => {
            place.allows(cat, p)?;
            place.by_npc(cat, p)?;
            trials::start(p, now)
        }
        4 => trials::active(p)?.pick(&cat.trials, index(a), index(b)),
        5 => trials::active(p)?.camp(&cat.trials, a == 1),
        6 => trials::leave(cat, p, now, out),
        _ => trials::claim(cat, p, now, out),
    })
    .await?;
    let Some((p, out)) = got else {
        return Ok(());
    };
    if matches!(what, 6 | 8) {
        send_outcome(w, now, &shared.cat(), &p, &out, true).await?;
    }
    if what == 2 {
        tracing::info!(
            "[{peer}] {} xuất trận Thập Nhị Ải, cấp {}",
            p.character.name,
            p.character.level
        );
    }
    info(w, shared, &p, false).await
}

/// `pay`: trả Kim đánh tiếp ải vừa thua, với giá người chơi đã đồng ý.
async fn enter<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    pay: Option<u32>,
) -> SessionResult {
    let rng = match shared.seed {
        Some(s) => Rng::new(s ^ conn.id),
        None => Rng::from_os(),
    };
    let place = Place::of(conn);
    let mut made = None;
    let got = act(w, shared, conn, peer, |cat, p, out| {
        place.allows(cat, p)?;
        place.by_npc(cat, p)?;
        let now = (shared.clock)();
        if let Some(agreed) = pay {
            trials::resume(cat, p, agreed, now)?;
            out.character_changed = true;
        }
        let fighter = fighter_of(cat, p, true);
        let run = trials::enter(p, now)?;
        let (battle, mob) = trials::battle(cat, run, fighter, rng)?;
        made = Some((battle, mob, run.started));
        Ok(())
    })
    .await?;
    let (Some((p, out)), Some((mut battle, mob, run))) = (got, made) else {
        // Giá hay lượt leo có thể vừa đổi: cửa sổ đang mở phải thấy số mới.
        if pay.is_some() {
            if let Some(p) = sync(w, shared, conn, peer).await? {
                info(w, shared, &p, false).await?;
            }
        }
        return Ok(());
    };
    if pay.is_some() {
        send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
    }
    let secs = shared.cat().battle.turn_secs as u32;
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
        trial: Some(Box::new(TrialFight { mob, run })),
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

/// Người chơi rời trận chưa phân thắng bại: ghi máu sứ quân lúc đó vào lượt leo, [`trials::sync`] tính ở lần đọc sau.
pub(crate) async fn cut(shared: &Shared, conn: &mut Conn, peer: SocketAddr) -> SessionResult {
    let Some((run, cut)) = conn.fight.as_ref().and_then(|f| {
        let cut = Cut {
            mob_hp: f.battle.mob.hp,
            revived: f.battle.player.revived,
        };
        Some((f.trial.as_ref()?.run, cut))
    }) else {
        return Ok(());
    };
    act_as(
        &mut tokio::io::sink(),
        shared,
        conn,
        peer,
        SOURCE,
        |_, p, _| {
            trials::cut(p, run, cut);
            Ok(())
        },
    )
    .await
    .map(|_| ())
}

/// Xong một trận ải: ghi vào lượt leo, BattleEnd không thưởng, Mobs như trận thường (nhân vật không đổi thì không có
/// CharacterInfo), rồi TrialInfo mở lại cửa sổ.
pub(crate) async fn finish<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    let Some(f) = conn.fight.take() else {
        return Ok(());
    };
    let Some(t) = f.trial else {
        return Ok(());
    };
    let b = f.battle;
    let result = b.result.unwrap_or(BattleResult::Fled);
    let fought = Fought {
        started: t.run,
        won: result == BattleResult::Won,
        hp: b.player.hp,
        max_hp: b.player.max_hp,
        mob_hp: b.mob.hp,
        revived: b.player.revived,
        count: b.trial.as_ref().map(|t| t.count).unwrap_or_default(),
    };
    let mut rng = b.rng.clone();
    let now = (shared.clock)();
    let got = act_as(w, shared, conn, peer, SOURCE, |cat, p, _| {
        trials::fought(cat, p, fought, &mut rng, now);
        Ok(())
    })
    .await?;
    let Some((p, out)) = got else {
        return Ok(());
    };
    if let Some(run) = &p.welfare.trial {
        let n = fought.count;
        tracing::info!(
            "[{peer}] Thập Nhị Ải: {} {result:?}, đã qua {} ải, còn {}/1000 máu, {} lượt quái, {} giây, Đỡ đủ {} Đỡ dở {} Phản {} trúng {}, thẻ {:?}",
            t.mob.name,
            run.cleared,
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
    let cat = shared.cat();
    let body = end_body(&cat, result, &Rewards::default(), &[]);
    send(w, s2c::BATTLE_END, &body).await?;
    send_outcome(w, now, &cat, &p, &out, true).await?;
    send_mobs(w, shared, (p.character.map, f.zone)).await?;
    info(w, shared, &p, true).await
}
