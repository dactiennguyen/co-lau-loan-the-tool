//! Trận đấu trên kết nối: thách đấu quái, nước đi của người chơi, lượt của quái, hết giờ lượt, bỏ chạy, hết trận.
//! Luật trận ở `crate::battle`; ở đây chỉ nối với gói tin, trạng thái quái (`Shared::mobs`) và database.

use super::*;
use crate::battle::{mob_skills, BattleResult, Cast, Fighter, MobAction, Side, SkillUse, Turn};
use crate::boss::{End, JoinError, Joined, Phase};
use crate::items;
use crate::match3::Move;
use crate::rng::Rng;
use crate::stats;
use crate::world::{BuffStat, MobDef, CHALLENGE_RANGE};

fn side_code(side: Side) -> u8 {
    match side {
        Side::Player => 0,
        Side::Mob => 1,
    }
}

fn result_code(r: BattleResult) -> u8 {
    match r {
        BattleResult::Lost => 0,
        BattleResult::Won => 1,
        BattleResult::Fled => 2,
    }
}

fn turn_time(shared: &Shared) -> Duration {
    Duration::from_secs(shared.catalog.battle.turn_secs as u64)
}

/// Mobs: quái của bản đồ `map`. `u16 n`; mỗi con: `u32 mã spawn, u32 mã quái, str tên, u16 cấp, u8 hệ, u16 x,
/// u16 y, u8 trạng thái (0 sẵn sàng, 1 đang bị đánh, 2 chưa hồi sinh)`.
pub(super) async fn send_mobs<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    map: u16,
) -> Result<(), String> {
    send(w, s2c::MOBS, &mobs_body(shared, map)).await
}

/// Thân gói Mobs của bản đồ `map`. Boss thế giới (máu chung) không ai giữ riêng: 0 khi đang mở (ai cũng thách đấu
/// được), 2 khi chưa xuất hiện, đã chết hay đã tẩu thoát.
pub(super) fn mobs_body(shared: &Shared, map: u16) -> Vec<u8> {
    let cat = &shared.catalog;
    let now = Instant::now();
    let now_ms = inventory::now_ms();
    let here: Vec<_> = cat
        .spawns
        .iter()
        .filter(|s| s.map == map)
        .filter_map(|s| Some((s, cat.mob(s.mob)?)))
        .collect();
    let mut body = Writer::new().u16(here.len() as u16);
    for (s, m) in here {
        body = body
            .u32(s.id)
            .u32(m.id)
            .str(&m.name)
            .u16(m.level)
            .u8(m.element)
            .u16(s.x)
            .u16(s.y)
            .u8(match shared.bosses.get(s.id) {
                Some(mut pool) => {
                    pool.advance(now_ms);
                    if pool.phase == Phase::Open {
                        0
                    } else {
                        2
                    }
                }
                None => shared.mobs.state(s.id, now).code(),
            });
    }
    body.into_bytes()
}

fn stat_code(s: BuffStat) -> u8 {
    match s {
        BuffStat::Attack => 0,
        BuffStat::Defense => 1,
        BuffStat::Evasion => 2,
    }
}

/// Khối chỉ số trong trận của bên `side`: `u32 HP, u32 HP tối đa, u32 nội lực, u32 nội lực tối đa, u32 nộ, u8 n`,
/// rồi n hiệu ứng đang có, mỗi cái `u32 mã kỹ năng, u8 chỉ số (0 Tấn công, 1 P.Thủ, 2 Né tránh), u8 hướng (0 tăng,
/// 1 giảm), u32 lượng, u8 số nước còn tác dụng (kể cả nước sắp tới)`.
fn fighter(w: Writer, b: &Battle, side: Side) -> Writer {
    let f: &Fighter = match side {
        Side::Player => &b.player,
        Side::Mob => &b.mob,
    };
    let fx: Vec<_> = b.effects.iter().filter(|e| e.side == side).collect();
    let w = w
        .u32(f.hp)
        .u32(f.max_hp)
        .u32(f.mp)
        .u32(f.max_mp)
        .u32(f.rage)
        .u8(fx.len() as u8);
    fx.iter().fold(w, |w, e| {
        w.u32(e.skill)
            .u8(stat_code(e.stat))
            .u8((e.amount < 0) as u8)
            .u32(e.amount.unsigned_abs().min(u32::MAX as u64) as u32)
            .u8(e.left)
    })
}

/// Khối chỉ số của người chơi rồi của quái.
fn fighters(w: Writer, b: &Battle) -> Writer {
    fighter(fighter(w, b, Side::Player), b, Side::Mob)
}

fn board(w: Writer, b: &crate::match3::Board) -> Writer {
    b.to_bytes().iter().fold(w, |w, &v| w.u8(v))
}

/// Thách đấu con quái `spawn_id`: phải đứng gần (`CHALLENGE_RANGE`), quái sẵn sàng.
pub(super) async fn challenge<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    spawn_id: u32,
) -> Result<(), String> {
    let cat = shared.catalog.clone();
    let Some(sp) = cat.spawn(spawn_id) else {
        return notice(w, &format!("Không có quái {spawn_id}")).await;
    };
    let Some(mob) = cat.mob(sp.mob) else {
        return notice(w, &format!("Không có quái {spawn_id}")).await;
    };
    let Some(pos) = conn.pos else {
        return fail(w, "Chưa vào game").await;
    };
    if sp.map != pos.map || !near(pos.x, pos.y, sp.x, sp.y, CHALLENGE_RANGE) {
        return notice(w, &format!("Hãy lại gần {} để thách đấu", mob.name)).await;
    }
    // Đọc nhân vật (và lưu vị trí).
    let Some((p, _)) = act(w, shared, conn, peer, |_, _, _| Ok(())).await? else {
        return Ok(());
    };
    if shared.bosses.is_boss(spawn_id) {
        // Boss thế giới: không ai giữ riêng, mọi người cùng đánh vào máu chung.
        let c = &p.character;
        let joined = shared
            .bosses
            .get(spawn_id)
            .map(|mut pool| pool.join(c.id, &c.name, c.level, inventory::now_ms()));
        return match joined {
            Some(Ok(j)) => begin(w, shared, conn, peer, &p, spawn_id, mob, Some(j)).await,
            Some(Err(JoinError::Closed { opens_at })) => {
                let at = boss::clock_vn(opens_at);
                notice(
                    w,
                    &format!("{} chưa xuất hiện (lần tới lúc {at})", mob.name),
                )
                .await
            }
            Some(Err(JoinError::TooLow { min_level })) => {
                notice(w, &format!("Cần đạt cấp {min_level} để đánh {}", mob.name)).await
            }
            None => notice(w, &format!("Không có quái {spawn_id}")).await,
        };
    }
    if let Err(e) = shared.mobs.reserve(spawn_id, conn.id, Instant::now()) {
        return notice(w, e).await;
    }
    begin(w, shared, conn, peer, &p, spawn_id, mob, None).await
}

/// Bước tỷ thí: vào trận với quái `mob_id` của NPC (không đứng trên bản đồ, BattleStart có mã spawn 0).
pub(super) async fn duel<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    p: &Player,
    mob_id: u32,
) -> Result<(), String> {
    let cat = shared.catalog.clone();
    let Some(mob) = cat.mob(mob_id) else {
        return notice(w, &format!("Không có quái {mob_id}")).await;
    };
    if conn.fight.is_some() {
        return notice(w, "Đang trong trận").await;
    }
    begin(w, shared, conn, peer, p, 0, mob, None).await
}

/// Mở trận với quái `mob` (spawn `spawn_id`, 0 khi tỷ thí) cho nhân vật `p`, gửi BattleStart. Boss thế giới
/// (`boss`): máu của boss trong trận là máu chung lúc vào.
#[allow(clippy::too_many_arguments)]
async fn begin<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    p: &Player,
    spawn_id: u32,
    mob: &MobDef,
    boss: Option<Joined>,
) -> Result<(), String> {
    let cat = &shared.catalog;
    let c = &p.character;
    let rules = &cat.battle;
    let st = stats::of(cat, p);
    let player = Fighter {
        hp: c.hp.clamp(1, st.max_hp),
        max_hp: st.max_hp,
        mp: 0,
        max_mp: cat.character.mp_max,
        rage: 0,
        level: c.level,
        attack: st.attack,
        defense: st.defense,
        accuracy: st.accuracy.min(i32::MAX as u32) as i32,
        evasion: st.evasion.min(i32::MAX as u32) as i32,
        crit: st.crit,
        heart: st.heart,
        yin: st.yin,
        peach: st.peach,
    };
    let rng = match shared.seed {
        Some(s) => Rng::new(s ^ ((spawn_id as u64) << 32) ^ conn.id),
        None => Rng::from_os(),
    };
    let mut battle = Battle::new(spawn_id, mob, player, rng);
    if let Some(j) = boss {
        battle.mob.hp = j.hp;
        battle.mob.max_hp = j.max_hp;
        // Tim của boss không hồi máu chung (máu trong trận đặt lại bằng máu chung trước mỗi lượt).
        battle.mob.heart = 0.0;
    }
    let body = Writer::new()
        .u32(spawn_id)
        .u32(mob.id)
        .str(&mob.name)
        .u16(mob.level)
        .u8(mob.element);
    let body = fighters(body, &battle)
        .u8(rules.turn_secs)
        .u8(side_code(battle.turn));
    let body = board(body, &battle.board).into_bytes();
    eprintln!("[{peer}] {} đánh {} (spawn {spawn_id})", c.name, mob.name);
    // Gán trận trước khi gửi: gửi lỗi thì kết nối đóng, `abandon` thả quái.
    conn.fight = Some(Fight {
        battle,
        deadline: Some(Instant::now() + turn_time(shared)),
        boss: boss.map(|j| j.session),
    });
    if let Some(j) = boss {
        conn.boss = boss::link(shared, spawn_id, j.session);
    }
    send(w, s2c::BATTLE_START, &body).await
}

/// Trận với boss thế giới, trước một lượt: đặt máu boss trong trận bằng máu chung. Phiên đã hết (boss chết, tẩu
/// thoát) thì trả kết thúc. Quái thường: không làm gì.
fn boss_sync(shared: &Shared, f: &mut Fight) -> Option<End> {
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

/// Sau một nước của người chơi `id` với boss thế giới: trừ phần sát thương vừa gây (`dealt` tăng từ `before`) vào
/// máu chung, dưới khoá của boss. Chỉ phần thật sự trừ được mới tính (`dealt`, bước nhiệm vụ "Gây N sát thương");
/// máu boss trong trận là máu chung sau lần trừ; boss chết thì trận thắng, boss tẩu thoát thì như bỏ chạy.
fn boss_hit(shared: &Shared, id: i64, f: &mut Fight, before: u64) {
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
        boss::push_hp(shared, &pool, spawn, &s);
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

/// Phiên boss thế giới của trận đang đánh đã hết: boss chết thì trận thắng, tẩu thoát thì như bỏ chạy (có báo).
/// Nước đi đến sau lúc đó không được tính.
async fn boss_end<W: AsyncWrite + Unpin>(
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

/// Phiên boss thế giới mà kết nối này đã vào đánh vừa hết (`boss::ended`): trận đang đánh với boss đó kết thúc;
/// không trong trận thì nhận quà (nếu có) ngay, gửi BossReward và các gói đổi.
pub(super) async fn boss_over<W: AsyncWrite + Unpin>(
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
    // Đã ra trận: quà (nếu có) đi bằng thư lúc boss chết (`server::boss::pay`).
    Ok(())
}

/// BattleTurn: `u8 bên (0 người chơi, 1 quái), u8 r1, u8 c1, u8 r2, u8 c2, u16 n, n × u8 viên mới,
/// u16 × 7 số viên đã ăn (kiếm, tim, âm dương, đào, giọt, sao, vàng), u32 sát thương, u8 hụt, u8 chí mạng,
/// u8 gấp đôi, u32 hồi máu,
/// u32 nội lực thêm, u8 thêm lượt`, khối chỉ số người chơi, khối chỉ số quái, `u8 lượt sau (0, 1; 255 hết trận),
/// u8 có xếp lại [+ 64 byte bàn mới], u32 CRC của bàn`.
fn turn_body(t: &Turn, b: &Battle) -> Vec<u8> {
    let mut w = Writer::new()
        .u8(side_code(t.side))
        .u8(t.mv.r1 as u8)
        .u8(t.mv.c1 as u8)
        .u8(t.mv.r2 as u8)
        .u8(t.mv.c2 as u8)
        .u16(t.spawns.len() as u16);
    w = t.spawns.iter().fold(w, |w, &v| w.u8(v as u8));
    w = t.cleared.iter().fold(w, |w, &n| w.u16(n as u16));
    w = w
        .u32(t.damage)
        .u8(t.missed as u8)
        .u8(t.crit as u8)
        .u8(t.doubled as u8)
        .u32(t.heal)
        .u32(t.mana)
        .u8(t.extra_turn as u8);
    w = fighters(w, b);
    w = w.u8(if b.result.is_some() {
        255
    } else {
        side_code(b.turn)
    });
    w = match &t.reshuffled {
        Some(nb) => board(w.u8(1), nb),
        None => w.u8(0),
    };
    w.u32(t.crc).into_bytes()
}

/// BattleCast: `u8 bên, u32 mã, str tên, u8 cấp, u32 nội lực tốn, u8 cách (0 không đụng bàn, 1 phá ô, 2 biến
/// thành kiếm lửa), u16 n, n × u8 ô (hàng × 8 + cột), u16 m, m × u8 viên mới, u16 × 7 số viên đã ăn (bị phá và rơi
/// theo chuỗi), u32 sát thương, u8 hụt, u8 chí mạng, u8 gấp đôi, u32 hồi máu, u32 nội lực thêm, u8 thêm lượt,
/// u32 HP hút được, u32 nội lực đối phương bị trừ, u8 đối phương bị giảm P.Thủ`, khối người chơi, khối quái (có các
/// hiệu ứng đang có, kể cả hiệu ứng vừa thêm), `u8 lượt sau (0, 1; 255 hết trận), u8 có xếp lại [+ 64 byte bàn
/// mới], u32 CRC của bàn`.
fn cast_body(side: Side, k: &SkillUse, name: &str, level: u8, c: &Cast, b: &Battle) -> Vec<u8> {
    let mode = match (c.fire, c.cells.is_empty()) {
        (true, _) => 2,
        (false, false) => 1,
        (false, true) => 0,
    };
    let mut w = Writer::new()
        .u8(side_code(side))
        .u32(k.id)
        .str(name)
        .u8(level)
        .u32(k.mp)
        .u8(mode)
        .u16(c.cells.len() as u16);
    w = c.cells.iter().fold(w, |w, &i| w.u8(i));
    w = w.u16(c.spawns.len() as u16);
    w = c.spawns.iter().fold(w, |w, &v| w.u8(v as u8));
    w = c.cleared.iter().fold(w, |w, &n| w.u16(n as u16));
    w = w
        .u32(c.damage)
        .u8(c.missed as u8)
        .u8(c.crit as u8)
        .u8(c.doubled as u8)
        .u32(c.heal)
        .u32(c.mana)
        .u8(c.extra_turn as u8)
        .u32(c.drained)
        .u32(c.sapped)
        .u8(c.weakened as u8);
    w = fighters(w, b);
    w = w.u8(if b.result.is_some() {
        255
    } else {
        side_code(b.turn)
    });
    w = match &c.reshuffled {
        Some(nb) => board(w.u8(1), nb),
        None => w.u8(0),
    };
    w.u32(c.crc).into_bytes()
}

/// Người chơi đi một nước. Sai luật, chưa tới lượt: chỉ báo, không đóng kết nối.
pub(super) async fn player_move<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    mv: Move,
) -> Result<(), String> {
    let id = conn.character_id.unwrap_or(0);
    let Some(f) = conn.fight.as_mut() else {
        return notice(w, "Không ở trong trận").await;
    };
    if let Some(end) = boss_sync(shared, f) {
        return boss_end(w, shared, conn, peer, end).await;
    }
    let before = f.battle.dealt;
    match f.battle.play(Side::Player, mv, &shared.catalog.battle) {
        Err(e) => notice(w, e).await,
        Ok(t) => {
            f.deadline = None;
            boss_hit(shared, id, f, before);
            send(w, s2c::BATTLE_TURN, &turn_body(&t, &f.battle)).await?;
            next(w, shared, conn, peer).await
        }
    }
}

/// Sau lượt người chơi (hoặc khi người chơi mất lượt): quái đi (BattleTurn) hay dùng kỹ năng (BattleCast, bên 1)
/// tới khi hết lượt của nó; hết trận thì kết thúc,
/// không thì bắt đầu đếm giờ lượt mới của người chơi.
async fn next<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> Result<(), String> {
    let cat = shared.catalog.clone();
    let Some(f) = conn.fight.as_mut() else {
        return Ok(());
    };
    let Some(mob) = cat.mob(f.battle.mob_id) else {
        f.battle.flee();
        return finish(w, shared, conn, peer).await;
    };
    if f.battle.result.is_none() {
        if let Some(end) = boss_sync(shared, f) {
            return boss_end(w, shared, conn, peer, end).await;
        }
    }
    // Boss thế giới: quái hồi máu (tim, kỹ năng) không hồi máu chung.
    let shared_hp = f.boss.map(|_| f.battle.mob.hp);
    let skills = mob_skills(&cat, mob);
    while let Some(a) = f.battle.mob_turn(cat.mob_ai(mob), &skills, &cat.battle) {
        if let Some(hp) = shared_hp {
            f.battle.mob.hp = hp;
        }
        match a {
            MobAction::Move(t) => send(w, s2c::BATTLE_TURN, &turn_body(&t, &f.battle)).await?,
            MobAction::Cast(k, c) => {
                let name = cat.skill(k.id).map_or("", |d| d.name.as_str());
                let level = cat.battle.mob_skill_level;
                let body = cast_body(Side::Mob, &k, name, level, &c, &f.battle);
                send(w, s2c::BATTLE_CAST, &body).await?
            }
        }
    }
    if f.battle.result.is_some() {
        return finish(w, shared, conn, peer).await;
    }
    if f.battle.turn == Side::Mob {
        // Quái không đi được (không xảy ra vì hết nước thì bàn được xếp lại): trả lượt cho người chơi.
        f.battle.skip();
    }
    f.deadline = Some(Instant::now() + turn_time(shared));
    Ok(())
}

/// Hết giờ lượt người chơi: mất lượt, gửi BattleSkip (`u8 bên`), quái đi.
pub(super) async fn turn_timeout<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> Result<(), String> {
    let Some(f) = conn.fight.as_mut() else {
        return Ok(());
    };
    f.deadline = None;
    let side = f.battle.skip();
    send(w, s2c::BATTLE_SKIP, &[side_code(side)]).await?;
    next(w, shared, conn, peer).await
}

/// Dùng bình trong trận, ở lượt của người chơi: hồi HP, nội lực của người chơi trong trận, bình bị trừ ngay
/// (lưu vào database), rồi mất lượt (tính là một nước: hiệu ứng bớt một nước). Gửi BattleItem (`u8 bên, u32 mã,
/// str tên, u32 HP hồi, u32 nội lực hồi`, khối chỉ số người chơi), Bag, rồi lượt của quái.
pub(super) async fn use_item<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    slot: u8,
) -> Result<(), String> {
    let Some(f) = conn.fight.as_mut() else {
        return notice(w, "Không ở trong trận").await;
    };
    if let Some(end) = boss_sync(shared, f) {
        return boss_end(w, shared, conn, peer, end).await;
    }
    if f.battle.turn != Side::Player || f.battle.result.is_some() {
        return notice(w, "Chưa tới lượt").await;
    }
    let me = f.battle.player;
    let mut used = None;
    let done = act(w, shared, conn, peer, |cat, p, out| {
        let it = items::at(&p.bag, slot).ok_or("Ô này không có đồ")?;
        let def = cat
            .item(it.item_id)
            .ok_or("Vật phẩm không còn trong dữ liệu")?;
        let e = def
            .use_effect
            .as_ref()
            .ok_or(format!("{} không dùng được", def.name))?;
        if !e.heals() && e.mp == 0 {
            return Err(format!("{} chỉ dùng được ngoài trận", def.name));
        }
        // Hoàn Linh Dược: ⌊25% HP tối đa trong trận⌋ (344/344 lần dùng trong F3).
        let hp = e.heal(me.max_hp).min(me.max_hp.saturating_sub(me.hp));
        let mp = e.mp.min(me.max_mp.saturating_sub(me.mp));
        if hp == 0 && mp == 0 {
            return Err(match (e.heals(), e.mp) {
                (_, 0) => "HP đã đầy",
                (false, _) => "Nội lực đã đầy",
                _ => "HP và nội lực đã đầy",
            }
            .into());
        }
        items::take_at(&mut p.bag, slot, 1);
        out.bag_changed = true;
        crate::daily::used_item(cat, p, out);
        used = Some((it.item_id, def.name.clone(), hp, mp));
        Ok(())
    })
    .await?;
    let (Some((p, out)), Some((item, name, hp, mp))) = (done, used) else {
        return Ok(());
    };
    let Some(f) = conn.fight.as_mut() else {
        return Ok(());
    };
    f.battle.player.hp += hp;
    f.battle.player.mp += mp;
    f.deadline = None;
    f.battle.skip();
    let body = Writer::new()
        .u8(side_code(Side::Player))
        .u32(item)
        .str(&name)
        .u32(hp)
        .u32(mp);
    send(
        w,
        s2c::BATTLE_ITEM,
        &fighter(body, &f.battle, Side::Player).into_bytes(),
    )
    .await?;
    send_outcome(w, &shared.catalog, &p, &out, true).await?;
    next(w, shared, conn, peer).await
}

/// Dùng kỹ năng đã học ở lượt của người chơi. Gửi BattleCast (`cast_body`), rồi lượt quái hoặc hết trận.
pub(super) async fn cast<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    skill_id: u32,
) -> Result<(), String> {
    if conn.fight.is_none() {
        return notice(w, "Không ở trong trận").await;
    }
    // Cấp kỹ năng đọc từ database (học ngoài trận, không đổi trong trận).
    let mut learned = 0u8;
    if act(w, shared, conn, peer, |_, p, _| {
        learned = p
            .skills
            .iter()
            .find(|s| s.skill_id == skill_id)
            .map_or(0, |s| s.level);
        Ok(())
    })
    .await?
    .is_none()
    {
        return Ok(());
    }
    let cat = shared.catalog.clone();
    let Some(k) = cat.skill(skill_id) else {
        return notice(w, &format!("Không có kỹ năng {skill_id}")).await;
    };
    if learned == 0 {
        return notice(w, &format!("Chưa học {}", k.name)).await;
    }
    let id = conn.character_id.unwrap_or(0);
    let Some(f) = conn.fight.as_mut() else {
        return Ok(());
    };
    if !k.usable() {
        return notice(w, &format!("{} không có tác dụng trong trận", k.name)).await;
    }
    if let Some(end) = boss_sync(shared, f) {
        return boss_end(w, shared, conn, peer, end).await;
    }
    let skill = SkillUse::of(k, learned);
    let before = f.battle.dealt;
    match f.battle.cast(Side::Player, &skill, &cat.battle) {
        Err(e) => notice(w, &e).await,
        Ok(c) => {
            f.deadline = None;
            boss_hit(shared, id, f, before);
            let body = cast_body(Side::Player, &skill, &k.name, learned, &c, &f.battle);
            send(w, s2c::BATTLE_CAST, &body).await?;
            next(w, shared, conn, peer).await
        }
    }
}

pub(super) async fn flee<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> Result<(), String> {
    let Some(f) = conn.fight.as_mut() else {
        return notice(w, "Không ở trong trận").await;
    };
    f.battle.flee();
    finish(w, shared, conn, peer).await
}

/// Phần thưởng đã trao cho người chơi (đồ rơi không ở đây: rơi xuống đất, `ground.rs`).
#[derive(Debug, Default, PartialEq, Eq)]
pub(super) struct Rewards {
    pub exp: u64,
    pub xu: u64,
    /// EXP mất khi thua.
    pub lost_exp: u64,
}

/// Ghi kết quả trận vào nhân vật, lúc này (`apply_result_at`).
pub(super) fn apply_result(
    cat: &Catalog,
    p: &mut Player,
    b: &Battle,
    mob: &MobDef,
    out: &mut Outcome,
) -> Rewards {
    apply_result_at(cat, p, b, mob, inventory::now_ms(), out)
}

/// Ghi kết quả trận vào nhân vật lúc `now` (ms Unix): HP (nội lực mất khi hết trận); thắng thì EXP (có thể lên cấp;
/// đang có x2 EXP thì nhân đôi cả EXP gốc lẫn sao, giọt nước, Xu giữ nguyên, như game gốc), Xu, tiến độ nhiệm vụ.
/// Đồ rơi không vào túi mà rơi xuống đất (`finish`, `ground.rs`).
/// Thua thì HP về `lose_hp_percent` phần trăm HP tối đa (mặc định hồi đầy như game gốc), mất EXP, không có thưởng.
pub(super) fn apply_result_at(
    cat: &Catalog,
    p: &mut Player,
    b: &Battle,
    mob: &MobDef,
    now: u64,
    out: &mut Outcome,
) -> Rewards {
    let result = b.result.unwrap_or(BattleResult::Fled);
    let rules = &cat.battle;
    let st = stats::of(cat, p);
    let c = &mut p.character;
    c.hp = match result {
        BattleResult::Lost => (st.max_hp as u64 * rules.lose_hp_percent as u64 / 100).max(1) as u32,
        _ => b.player.hp.clamp(1, st.max_hp),
    };
    out.character_changed = true;
    let mut r = Rewards::default();
    // Boss thế giới (máu chung): thua không mất EXP; thắng không có EXP, Xu, đồ rơi (quà chia theo sát thương khi
    // boss chết, `boss.rs`), như Bạch Hổ của game gốc.
    let world = cat.world_boss(b.spawn_id).is_some();
    if result == BattleResult::Lost && !mob.boss && !world {
        // Như game gốc: "Thua trận, mất N kinh nghiệm", N theo cấp; không xuống cấp. Thua boss thì không mất.
        let lose = (rules.lose_exp_mul * (c.level as f64).powf(rules.lose_exp_pow)).round() as u64;
        r.lost_exp = lose.min(c.exp);
        c.exp -= r.lost_exp;
        out.notices
            .push(format!("Thua trận, mất {} kinh nghiệm", r.lost_exp));
    }
    if result != BattleResult::Won {
        quests::battle_over(cat, p, mob.id, b.dealt, false, out);
        return r;
    }
    if world {
        quests::battle_over(cat, p, mob.id, b.dealt, true, out);
        crate::daily::battle_won(cat, p, mob, false, out);
        return r;
    }
    // Như game gốc (78.625 trận): EXP gốc theo chênh cấp, phần sao và giọt nước giữ nguyên; cao hơn quái quá
    // `reward_max_gap` cấp thì không được gì.
    let d = c.level as i32 - mob.level as i32;
    if d <= rules.reward_max_gap as i32 {
        let factor = if d > 0 {
            (1.0 - rules.exp_gap_penalty * d as f64).max(0.0)
        } else {
            1.0 + rules.exp_gap_bonus * (-d).min(rules.exp_bonus_levels as i32) as f64
        };
        r.exp = (cat.mob_exp(mob) as f64 * factor).round() as u64 + b.exp;
        if inventory::exp_x2_left(c, now) > 0 {
            r.exp = r.exp.saturating_mul(inventory::EXP_X2);
        }
        r.xu = mob.xu + b.xu;
    } else {
        out.notices.push(format!(
            "Cao hơn {} quá {} cấp: không có thưởng",
            mob.name, rules.reward_max_gap
        ));
    }
    c.xu = c.xu.saturating_add(r.xu);
    if characters::gain_exp(c, r.exp, cat) > 0 {
        stats::refill(cat, p);
        out.notices.push(format!("Lên cấp {}!", p.character.level));
    }
    quests::battle_over(cat, p, mob.id, b.dealt, true, out);
    let rewarded = d <= rules.reward_max_gap as i32;
    crate::daily::battle_won(cat, p, mob, rewarded, out);
    r
}

/// Hết trận: thả quái, lưu kết quả, gửi BattleEnd (`u8 kết quả (0 thua, 1 thắng, 2 bỏ chạy), u64 EXP, u64 Xu,
/// u8 n, n × {u32 mã vật phẩm, str tên, u16 số lượng}` của đồ vừa rơi xuống đất), GroundAdd (`ground.rs`), rồi các
/// gói đổi (nhân vật, túi, nhiệm vụ) và Mobs.
async fn finish<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> Result<(), String> {
    let Some(Fight {
        mut battle, boss, ..
    }) = conn.fight.take()
    else {
        return Ok(());
    };
    let cat = shared.catalog.clone();
    let result = battle.result.unwrap_or(BattleResult::Fled);
    let id = conn.character_id.unwrap_or(0);
    let spawn = battle.spawn_id;
    // Boss thế giới: thôi tính là đang đánh (quà đi bằng thư lúc boss chết, `server::boss::pay`).
    match boss {
        Some(session) => {
            if let Some(mut pool) = shared.bosses.get(spawn) {
                pool.leave(session, id);
            }
        }
        None => {
            let respawn = cat
                .spawn(spawn)
                .map(|s| Duration::from_secs(s.respawn_secs as u64));
            let killed = respawn.filter(|_| result == BattleResult::Won);
            // Thả quái trước khi ghi database: lỗi database đóng kết nối, quái không bị giữ mãi.
            shared.mobs.release(spawn, conn.id, killed, Instant::now());
        }
    }
    let Some(mob) = cat.mob(battle.mob_id).cloned() else {
        return Ok(());
    };
    // Đồ rơi xuống đất: chỉ trận thắng với quái trên bản đồ, không quá thấp so với mình (`ground::drops_allowed`).
    let won = result == BattleResult::Won && boss.is_none();
    let drops = if won && crate::ground::drops_allowed(&cat, spawn, &mob, battle.player.level) {
        crate::ground::roll(&cat, &mob, &mut battle.rng)
    } else {
        Vec::new()
    };
    let extra_wear = battle.roll_wear(&cat.battle);
    let mut rewards = Rewards::default();
    let done = act(w, shared, conn, peer, |cat, p, out| {
        rewards = apply_result(cat, p, &battle, &mob, out);
        wear_after(cat, p, &extra_wear, out);
        Ok(())
    })
    .await;
    let Some((p, out)) = done? else {
        return Ok(());
    };
    let mut body = Writer::new()
        .u8(result_code(result))
        .u64(rewards.exp)
        .u64(rewards.xu)
        .u8(drops.len() as u8);
    for d in &drops {
        let qty = d.qty.min(u16::MAX as u32) as u16;
        body = body
            .u32(d.item_id)
            .str(&crate::ground::name(&cat, d.item_id))
            .u16(qty);
    }
    send(w, s2c::BATTLE_END, &body.into_bytes()).await?;
    ground::dropped(w, shared, conn, &drops).await?;
    send_outcome(w, &cat, &p, &out, true).await?;
    send_mobs(w, shared, p.character.map).await?;
    eprintln!(
        "[{peer}] {} {} {} (+{} EXP, +{} Xu)",
        p.character.name,
        match result {
            BattleResult::Won => "thắng",
            BattleResult::Lost => "thua",
            BattleResult::Fled => "bỏ chạy khỏi",
        },
        mob.name,
        rewards.exp,
        rewards.xu
    );
    Ok(())
}

/// Hao độ bền sau trận (mọi kết quả, như game gốc: B1 đầu hàng cũng mòn), báo "sắp hỏng"/"đã hỏng"; món vừa hỏng
/// thôi cộng chỉ số nên HP được giới hạn lại.
pub(super) fn wear_after(cat: &Catalog, p: &mut Player, extra: &[u32; 6], out: &mut Outcome) {
    if p.equipment.is_empty() {
        return;
    }
    let notices = items::wear(cat, p, extra);
    stats::clamp(cat, p);
    out.notices.extend(notices);
    out.durability_changed = true;
    out.character_changed = true;
}

/// Rời game giữa trận (thoát, mất kết nối, đăng nhập tài khoản khác): tính là bỏ chạy, thả quái, lưu HP và
/// vị trí. Không gửi gói nào.
pub(super) async fn abandon(shared: &Shared, conn: &mut Conn, peer: SocketAddr) {
    // Boss thế giới: sát thương đã trừ vào máu chung từng nước nên vẫn giữ; quà (nếu boss chết sau đó) được trả
    // thẳng vào nhân vật (`boss::run`).
    conn.boss = None;
    let Some(Fight {
        mut battle, boss, ..
    }) = conn.fight.take()
    else {
        return;
    };
    battle.flee();
    if let (Some(session), Some(id)) = (boss, conn.character_id) {
        if let Some(mut pool) = shared.bosses.get(battle.spawn_id) {
            pool.leave(session, id);
        }
    }
    shared
        .mobs
        .release(battle.spawn_id, conn.id, None, Instant::now());
    let (Some(id), Some(pos)) = (conn.character_id, conn.pos.as_mut()) else {
        return;
    };
    let (hp, at) = (battle.player.hp, *pos);
    let cat = shared.catalog.clone();
    let extra_wear = battle.roll_wear(&cat.battle);
    let (mob_id, dealt) = (battle.mob_id, battle.dealt);
    let r = shared
        .store
        .update_player(
            id,
            Box::new(move |p| {
                let c = &mut p.character;
                c.hp = hp.max(1);
                (c.map, c.x, c.y) = (at.map, at.x, at.y);
                let mut out = Outcome::default();
                wear_after(&cat, p, &extra_wear, &mut out);
                // Như bỏ chạy: sát thương đã gây vẫn cộng vào bước "Gây N sát thương".
                quests::battle_over(&cat, p, mob_id, dealt, false, &mut out);
            }),
        )
        .await;
    match r {
        Ok(()) => pos.dirty = false,
        Err(e) => eprintln!("[{peer}] không lưu được kết quả trận bỏ dở: {e:?}"),
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::store::Character;

    fn player(level: u16, hp: u32) -> Player {
        Player {
            character: Character {
                id: 1,
                username: "an".into(),
                name: "An".into(),
                element: 1,
                level,
                exp: 0,
                hp,
                xu: 0,
                map: 2,
                x: 800,
                y: 400,
                appearance: [0; 6],
                ..Default::default()
            },
            bag: crate::items::starter_bag(&Catalog::sample()),
            quests: Vec::new(),
            equipment: Vec::new(),
            skills: Vec::new(),
            daily: Default::default(),
        }
    }

    fn battle_with(cat: &Catalog, result: BattleResult, hp: u32) -> Battle {
        let mob = cat.mob(1).unwrap();
        let f = Fighter {
            hp,
            max_hp: 100,
            mp: 7,
            max_mp: 100,
            rage: 0,
            level: 1,
            attack: 20,
            defense: 0,
            accuracy: 0,
            evasion: 0,
            crit: 0,
            heart: 3.0,
            yin: 2.0,
            peach: 5.0,
        };
        let mut b = Battle::new(1, mob, f, Rng::new(1));
        b.exp = 10;
        b.xu = 4;
        b.result = Some(result);
        b
    }

    #[test]
    fn a_win_pays_exp_and_xu_but_drops_stay_off_the_bag() {
        let cat = Catalog::sample();
        let mob = cat.mob(1).unwrap().clone();
        let mut p = player(1, 100);
        let b = battle_with(&cat, BattleResult::Won, 42);
        let mut out = Outcome::default();
        let r = apply_result(&cat, &mut p, &b, &mob, &mut out);
        // Lợn Rừng cấp 1: EXP gốc round(1,113 × 1^1,522) = 1, + 10 ăn trong trận; Xu chỉ từ thỏi vàng: 4.
        assert_eq!(
            r,
            Rewards {
                exp: 11,
                xu: 4,
                lost_exp: 0
            }
        );
        assert_eq!(
            (p.character.exp, p.character.xu, p.character.hp),
            (11, 4, 42)
        );
        // Đồ rơi xuống đất (`ground.rs`), túi không đổi.
        assert_eq!(crate::items::count(&p.bag, 1), 10);
        assert!(out.character_changed && !out.bag_changed);
    }

    /// EXP gốc theo chênh cấp, như game gốc: quái cấp 40 cho 305 EXP gốc; phần sao, giọt nước (10) giữ nguyên.
    #[test]
    fn the_level_gap_scales_the_base_exp() {
        let cat = Catalog::sample();
        let mut mob = cat.mob(1).unwrap().clone();
        mob.level = 40;
        assert_eq!(cat.mob_exp(&mob), 305);
        let b = battle_with(&cat, BattleResult::Won, 50);
        let exp_at = |level| {
            let mut p = player(level, 50);
            let mut out = Outcome::default();
            let r = apply_result(&cat, &mut p, &b, &mob, &mut out);
            (r.exp, r.xu, out.notices)
        };
        assert_eq!(exp_at(40).0, 305 + 10);
        assert_eq!(exp_at(45).0, 290 + 10, "cao hơn 5 cấp: 95%");
        assert_eq!(exp_at(60).0, 244 + 10, "cao hơn 20 cấp: 80%");
        assert_eq!(exp_at(38).0, 320 + 10, "thấp hơn 2 cấp: 105%");
        assert_eq!(
            exp_at(28).0,
            366 + 10,
            "thấp hơn 12 cấp: chỉ tính 8 cấp, 120%"
        );
        let (exp, xu, notices) = exp_at(61);
        assert_eq!((exp, xu), (0, 0), "cao hơn quá 20 cấp: không được gì");
        assert_eq!(notices, ["Cao hơn Lợn Rừng quá 20 cấp: không có thưởng"]);
    }

    #[test]
    fn a_loss_refills_hp_and_costs_exp() {
        let cat = Catalog::sample();
        let mob = cat.mob(1).unwrap().clone();
        // Hỏa cấp 22: HP tối đa 6 × 31; game gốc: cấp 22 thua mất 41 EXP.
        let mut p = player(22, 10);
        p.character.exp = 100;
        let b = battle_with(&cat, BattleResult::Lost, 0);
        let mut out = Outcome::default();
        let r = apply_result(&cat, &mut p, &b, &mob, &mut out);
        assert_eq!(
            r,
            Rewards {
                lost_exp: 41,
                ..Default::default()
            }
        );
        assert_eq!(
            (p.character.hp, p.character.exp, p.character.xu),
            (186, 59, 0)
        );
        assert_eq!(out.notices, ["Thua trận, mất 41 kinh nghiệm"]);
        // Không xuống cấp: EXP trong cấp không âm.
        p.character.exp = 3;
        apply_result(&cat, &mut p, &b, &mob, &mut Outcome::default());
        assert_eq!((p.character.level, p.character.exp), (22, 0));
    }

    /// Boss thế giới (máu chung): thua không mất EXP; thắng không có EXP, Xu, đồ rơi (quà chia khi boss chết); bước
    /// "Gây N sát thương" và nhiệm vụ ngày "Tiêu diệt Boss" vẫn đếm.
    #[test]
    fn world_boss_battles_pay_no_exp_but_count_for_quests() {
        use crate::store::{DailyQuest, QuestProgress};
        let extra = r#"
[[quest]]
id = 900
name = "Săn Hổ"
description = "Gây sát thương lên Hổ Trắng."
giver = 1
steps = [{ kind = "damage", mob = 3, amount = 100, text = "Gây 100 sát thương lên Hổ Trắng" }]
"#;
        let cat = Catalog::parse(&format!("{}{extra}", crate::world::SAMPLE)).unwrap();
        assert!(cat.world_boss(6).is_some());
        let mob = cat.mob(3).unwrap().clone();
        let mut p = player(22, 10);
        p.character.exp = 100;
        p.quests = vec![QuestProgress {
            quest_id: 900,
            step: 0,
            progress: 0,
            done: false,
        }];
        p.daily.quest = Some(DailyQuest {
            quest_id: 114,
            level: 22,
            progress: 0,
            target: 1,
        });
        let mut b = battle_with(&cat, BattleResult::Lost, 0);
        (b.spawn_id, b.mob_id, b.dealt) = (6, 3, 40);
        let mut out = Outcome::default();
        let r = apply_result(&cat, &mut p, &b, &mob, &mut out);
        assert_eq!(r, Rewards::default());
        assert!(out.notices.is_empty(), "thua boss thế giới không mất EXP");
        assert_eq!((p.character.exp, p.quests[0].progress), (100, 40));
        assert_eq!(p.daily.quest.unwrap().progress, 0);

        b.result = Some(BattleResult::Won);
        b.dealt = 70;
        let r = apply_result(&cat, &mut p, &b, &mob, &mut Outcome::default());
        assert_eq!(r, Rewards::default(), "không EXP, Xu dù đã ăn sao, vàng");
        assert_eq!((p.character.exp, p.character.xu), (100, 0));
        assert!(
            p.quests[0].done || p.quests[0].step == 1,
            "đủ 100 sát thương"
        );
        assert_eq!(p.daily.quest.unwrap().progress, 1, "Tiêu diệt Boss");
    }

    /// BattleCast và BattleTurn mang hiệu ứng đang có trong khối chỉ số của từng bên; client đọc lại được (số nước
    /// còn lại giảm sau mỗi nước, giảm P.Thủ là lượng âm).
    #[test]
    fn effects_ride_in_the_fighter_blocks() {
        use crate::battle::Effect;
        use crate::server::client::{self, EffectInfo};
        let cat = Catalog::sample();
        let mut b = battle_with(&cat, BattleResult::Won, 100);
        b.result = None;
        b.player.hp = 10_000;
        b.player.max_hp = 10_000;
        b.turn = Side::Mob;
        b.mob.mp = 50;
        let d = cat.skill(2001).unwrap();
        let k = SkillUse::of(d, 1);
        let c = b.cast(Side::Mob, &k, &cat.battle).unwrap();
        b.effects.push(Effect {
            side: Side::Player,
            skill: 2004,
            stat: BuffStat::Defense,
            amount: -35,
            left: 2,
        });
        let got = client::battle_cast(&cast_body(Side::Mob, &k, &d.name, 1, &c, &b)).unwrap();
        assert_eq!(
            (got.skill, got.drained, got.sapped, got.weakened),
            (2001, 0, 0, false)
        );
        assert_eq!(
            got.foe.effects,
            [EffectInfo {
                skill: 2001,
                stat: 1,
                amount: 10,
                left: 6
            }]
        );
        assert_eq!(
            got.player.effects,
            [EffectInfo {
                skill: 2004,
                stat: 1,
                amount: -35,
                left: 2
            }]
        );
        let mv = crate::match3::legal_moves(&b.board)[0];
        let t = b.play(Side::Player, mv, &cat.battle).unwrap();
        let got = client::battle_turn(&turn_body(&t, &b)).unwrap();
        assert_eq!(got.foe.effects[0].left, 5);
        assert_eq!(got.player.effects[0].left, 1);
    }

    /// x2 EXP nhân đôi EXP gốc lẫn sao, giọt nước; Xu giữ nguyên (07-auto-battle.md).
    #[test]
    fn exp_x2_doubles_the_exp_but_not_the_xu() {
        let cat = Catalog::sample();
        let mut mob = cat.mob(1).unwrap().clone();
        mob.level = 40;
        let b = battle_with(&cat, BattleResult::Won, 50);
        let now = 1_795_000_000_000;
        let win = |until| {
            let mut p = player(40, 50);
            p.character.exp_x2_until = until;
            apply_result_at(&cat, &mut p, &b, &mob, now, &mut Outcome::default())
        };
        assert_eq!((win(0).exp, win(0).xu), (305 + 10, 4));
        assert_eq!((win(now + 1).exp, win(now + 1).xu), (2 * (305 + 10), 4));
        assert_eq!(win(now).exp, 305 + 10, "vừa hết hạn");
    }

    /// Mỗi trận mọi món đang mặc mất 1 độ bền (thêm phần bốc thăm), món vừa hỏng thôi cộng HP.
    #[test]
    fn every_battle_wears_the_gear() {
        use crate::store::Equipped;
        let cat = Catalog::sample();
        let mut p = player(1, 80);
        p.equipment = vec![Equipped {
            slot: 1,
            item_id: 4, // Áo vải +20 HP
            durability: 2,
            ..Default::default()
        }];
        let mut out = Outcome::default();
        wear_after(&cat, &mut p, &[0; 6], &mut out);
        assert_eq!(p.equipment[0].durability, 1);
        assert!(out.durability_changed);
        let mut out = Outcome::default();
        wear_after(&cat, &mut p, &[0; 6], &mut out);
        assert_eq!(out.notices, ["Áo vải đã hỏng"]);
        assert_eq!(p.character.hp, 60, "HP tối đa 80 → 60");

        // Bốc thăm: vũ khí theo số lần dùng kỹ năng, ô khác theo số lượt của quái.
        let mut b = battle_with(&cat, BattleResult::Won, 50);
        let rules = crate::world::BattleRules {
            wear_skill_chance: 1.0,
            wear_hit_chance: 0.0,
            ..Default::default()
        };
        b.casts = 3;
        b.mob_actions = 9;
        assert_eq!(b.roll_wear(&rules), [3, 0, 0, 0, 0, 0]);
        let rules = crate::world::BattleRules {
            wear_skill_chance: 0.0,
            wear_hit_chance: 1.0,
            ..Default::default()
        };
        assert_eq!(b.roll_wear(&rules), [0, 9, 9, 9, 9, 9]);
    }
}
