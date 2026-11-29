//! Trận đấu trên kết nối: thách đấu quái, nước đi của người chơi, lượt của quái, hết giờ lượt, bỏ chạy, hết trận.
//! Luật trận ở `crate::battle`; ở đây chỉ nối với gói tin, trạng thái quái (`Shared::mobs`) và database.

use super::*;
use crate::battle::{mob_skills, BattleResult, Cast, Fighter, MobAction, Side, SkillUse, Turn};
use crate::items;
use crate::match3::Move;
use crate::rng::Rng;
use crate::stats;
use crate::world::{MobDef, CHALLENGE_RANGE};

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
    let cat = &shared.catalog;
    let now = Instant::now();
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
            .u8(shared.mobs.state(s.id, now).code());
    }
    send(w, s2c::MOBS, &body.into_bytes()).await
}

/// Khối chỉ số trong trận: `u32 HP, u32 HP tối đa, u32 nội lực, u32 nội lực tối đa, u32 nộ`.
fn fighter(w: Writer, f: &Fighter) -> Writer {
    w.u32(f.hp)
        .u32(f.max_hp)
        .u32(f.mp)
        .u32(f.max_mp)
        .u32(f.rage)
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
    if let Err(e) = shared.mobs.reserve(spawn_id, conn.id, Instant::now()) {
        return notice(w, e).await;
    }
    let c = &p.character;
    let rules = &cat.battle;
    let st = stats::of(&cat, &p);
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
    let battle = Battle::new(spawn_id, mob, player, rng);
    let body = Writer::new()
        .u32(spawn_id)
        .u32(mob.id)
        .str(&mob.name)
        .u16(mob.level)
        .u8(mob.element);
    let body = fighter(fighter(body, &battle.player), &battle.mob)
        .u8(rules.turn_secs)
        .u8(side_code(battle.turn));
    let body = board(body, &battle.board).into_bytes();
    eprintln!("[{peer}] {} đánh {} (spawn {spawn_id})", c.name, mob.name);
    // Gán trận trước khi gửi: gửi lỗi thì kết nối đóng, `abandon` thả quái.
    conn.fight = Some(Fight {
        battle,
        deadline: Some(Instant::now() + turn_time(shared)),
    });
    send(w, s2c::BATTLE_START, &body).await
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
    w = fighter(fighter(w, &b.player), &b.mob);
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
/// theo chuỗi), u32 sát thương, u8 hụt, u8 chí mạng, u8 gấp đôi, u32 hồi máu, u32 nội lực thêm, u8 thêm lượt`, khối
/// người chơi, khối quái, `u8 lượt sau (0, 1; 255 hết trận), u8 có xếp lại [+ 64 byte bàn mới], u32 CRC của bàn`.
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
        .u8(c.extra_turn as u8);
    w = fighter(fighter(w, &b.player), &b.mob);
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
    let Some(f) = conn.fight.as_mut() else {
        return notice(w, "Không ở trong trận").await;
    };
    match f.battle.play(Side::Player, mv, &shared.catalog.battle) {
        Err(e) => notice(w, e).await,
        Ok(t) => {
            f.deadline = None;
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
    let skills = mob_skills(&cat, mob);
    while let Some(a) = f.battle.mob_turn(cat.mob_ai(mob), &skills, &cat.battle) {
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
/// (lưu vào database), rồi mất lượt. Gửi BattleItem (`u8 bên, u32 mã, str tên, u32 HP hồi, u32 nội lực hồi`,
/// khối chỉ số người chơi), Bag, rồi lượt của quái.
pub(super) async fn use_item<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    slot: u8,
) -> Result<(), String> {
    let Some(f) = conn.fight.as_ref() else {
        return notice(w, "Không ở trong trận").await;
    };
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
        let hp = e.hp.min(me.max_hp.saturating_sub(me.hp));
        let mp = e.mp.min(me.max_mp.saturating_sub(me.mp));
        if hp == 0 && mp == 0 {
            return Err(match (e.hp, e.mp) {
                (_, 0) => "HP đã đầy",
                (0, _) => "Nội lực đã đầy",
                _ => "HP và nội lực đã đầy",
            }
            .into());
        }
        items::take_at(&mut p.bag, slot, 1);
        out.bag_changed = true;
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
        &fighter(body, &f.battle.player).into_bytes(),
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
    let Some(f) = conn.fight.as_mut() else {
        return Ok(());
    };
    if !k.usable() {
        return notice(w, &format!("{} chưa dùng được trong trận", k.name)).await;
    }
    let skill = SkillUse::of(k, learned);
    match f.battle.cast(Side::Player, &skill, &cat.battle) {
        Err(e) => notice(w, &e).await,
        Ok(c) => {
            f.deadline = None;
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

/// Phần thưởng đã trao cho người chơi.
#[derive(Debug, Default, PartialEq, Eq)]
pub(super) struct Rewards {
    pub exp: u64,
    pub xu: u64,
    pub items: Vec<(u32, u16)>,
    /// EXP mất khi thua.
    pub lost_exp: u64,
}

/// Ghi kết quả trận vào nhân vật: HP (nội lực mất khi hết trận); thắng thì EXP (có thể lên cấp), Xu, đồ rơi,
/// tiến độ nhiệm vụ.
/// Thua thì HP về `lose_hp_percent` phần trăm HP tối đa (mặc định hồi đầy như game gốc), mất EXP, không có thưởng.
pub(super) fn apply_result(
    cat: &Catalog,
    p: &mut Player,
    b: &Battle,
    mob: &MobDef,
    drops: &[(u32, u16)],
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
    if result == BattleResult::Lost {
        // Như game gốc: "Thua trận, mất N kinh nghiệm", N theo cấp; không xuống cấp.
        let lose = (rules.lose_exp_mul * (c.level as f64).powf(rules.lose_exp_pow)).round() as u64;
        r.lost_exp = lose.min(c.exp);
        c.exp -= r.lost_exp;
        out.notices
            .push(format!("Thua trận, mất {} kinh nghiệm", r.lost_exp));
    }
    if result != BattleResult::Won {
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
    for &d in drops {
        if items::add(cat, &mut p.bag, &[d]) {
            r.items.push(d);
            out.bag_changed = true;
        } else {
            out.notices
                .push(format!("Túi đầy: không nhận được {}", cat.item_name(d.0)));
        }
    }
    quests::won_battle(cat, p, mob.id, out);
    r
}

/// Hết trận: thả quái, lưu kết quả, gửi BattleEnd (`u8 kết quả (0 thua, 1 thắng, 2 bỏ chạy), u64 EXP, u64 Xu,
/// u8 n, n × {u32 mã vật phẩm, str tên, u16 số lượng}`), rồi các gói đổi (nhân vật, túi, nhiệm vụ) và Mobs.
async fn finish<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> Result<(), String> {
    let Some(Fight { mut battle, .. }) = conn.fight.take() else {
        return Ok(());
    };
    let cat = shared.catalog.clone();
    let result = battle.result.unwrap_or(BattleResult::Fled);
    let respawn = cat
        .spawn(battle.spawn_id)
        .map(|s| Duration::from_secs(s.respawn_secs as u64));
    let killed = respawn.filter(|_| result == BattleResult::Won);
    // Thả quái trước khi ghi database: lỗi database đóng kết nối, quái không bị giữ mãi.
    shared
        .mobs
        .release(battle.spawn_id, conn.id, killed, Instant::now());
    let Some(mob) = cat.mob(battle.mob_id).cloned() else {
        return Ok(());
    };
    let drops = if result == BattleResult::Won {
        battle.roll_drops(&mob)
    } else {
        Vec::new()
    };
    let mut rewards = Rewards::default();
    let done = act(w, shared, conn, peer, |cat, p, out| {
        rewards = apply_result(cat, p, &battle, &mob, &drops, out);
        Ok(())
    })
    .await?;
    let Some((p, out)) = done else {
        return Ok(());
    };
    let mut body = Writer::new()
        .u8(result_code(result))
        .u64(rewards.exp)
        .u64(rewards.xu)
        .u8(rewards.items.len() as u8);
    for &(item, qty) in &rewards.items {
        body = body.u32(item).str(&cat.item_name(item)).u16(qty);
    }
    send(w, s2c::BATTLE_END, &body.into_bytes()).await?;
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

/// Rời game giữa trận (thoát, mất kết nối, đăng nhập tài khoản khác): tính là bỏ chạy, thả quái, lưu HP và
/// vị trí. Không gửi gói nào.
pub(super) async fn abandon(shared: &Shared, conn: &mut Conn, peer: SocketAddr) {
    let Some(Fight { mut battle, .. }) = conn.fight.take() else {
        return;
    };
    battle.flee();
    shared
        .mobs
        .release(battle.spawn_id, conn.id, None, Instant::now());
    let (Some(id), Some(pos)) = (conn.character_id, conn.pos.as_mut()) else {
        return;
    };
    let (hp, at) = (battle.player.hp, *pos);
    let r = shared
        .store
        .update_player(
            id,
            Box::new(move |p| {
                let c = &mut p.character;
                c.hp = hp.max(1);
                (c.map, c.x, c.y) = (at.map, at.x, at.y);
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
    use crate::store::{BagItem, Character};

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
            bag: crate::items::starter_bag(&Catalog::builtin()),
            quests: Vec::new(),
            equipment: Vec::new(),
            skills: Vec::new(),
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
    fn a_win_pays_exp_xu_and_drops() {
        let cat = Catalog::builtin();
        let mob = cat.mob(1).unwrap().clone();
        let mut p = player(1, 100);
        let b = battle_with(&cat, BattleResult::Won, 42);
        let mut out = Outcome::default();
        let r = apply_result(&cat, &mut p, &b, &mob, &[(1, 1)], &mut out);
        // Lợn Rừng cấp 1: EXP gốc round(1,113 × 1^1,522) = 1, + 10 ăn trong trận; Xu chỉ từ thỏi vàng: 4.
        assert_eq!(
            r,
            Rewards {
                exp: 11,
                xu: 4,
                items: vec![(1, 1)],
                lost_exp: 0
            }
        );
        assert_eq!(
            (p.character.exp, p.character.xu, p.character.hp),
            (11, 4, 42)
        );
        assert_eq!(crate::items::count(&p.bag, 1), 11);
        assert!(out.character_changed && out.bag_changed);
    }

    /// EXP gốc theo chênh cấp, như game gốc: quái cấp 40 cho 305 EXP gốc; phần sao, giọt nước (10) giữ nguyên.
    #[test]
    fn the_level_gap_scales_the_base_exp() {
        let cat = Catalog::builtin();
        let mut mob = cat.mob(1).unwrap().clone();
        mob.level = 40;
        assert_eq!(cat.mob_exp(&mob), 305);
        let b = battle_with(&cat, BattleResult::Won, 50);
        let exp_at = |level| {
            let mut p = player(level, 50);
            let mut out = Outcome::default();
            let r = apply_result(&cat, &mut p, &b, &mob, &[], &mut out);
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
        let cat = Catalog::builtin();
        let mob = cat.mob(1).unwrap().clone();
        // Hỏa cấp 22: HP tối đa 6 × 31; game gốc: cấp 22 thua mất 41 EXP.
        let mut p = player(22, 10);
        p.character.exp = 100;
        let b = battle_with(&cat, BattleResult::Lost, 0);
        let mut out = Outcome::default();
        let r = apply_result(&cat, &mut p, &b, &mob, &[(1, 1)], &mut out);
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
        apply_result(&cat, &mut p, &b, &mob, &[], &mut Outcome::default());
        assert_eq!((p.character.level, p.character.exp), (22, 0));
    }

    #[test]
    fn a_full_bag_loses_the_drop_with_a_notice() {
        let cat = Catalog::builtin();
        let mob = cat.mob(1).unwrap().clone();
        let mut p = player(1, 100);
        p.bag = (0..crate::items::BAG_CAPACITY)
            .map(|slot| BagItem {
                slot,
                item_id: 3,
                qty: 1,
            })
            .collect();
        let b = battle_with(&cat, BattleResult::Won, 50);
        let mut out = Outcome::default();
        let r = apply_result(&cat, &mut p, &b, &mob, &[(1, 1)], &mut out);
        assert!(r.items.is_empty());
        assert_eq!(out.notices, ["Túi đầy: không nhận được Bình máu nhỏ"]);
    }
}
