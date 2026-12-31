//! Trận đấu trên kết nối: luật `game_core::battle`, quái `Shared::mobs`, database (`docs/rules/battle.md`).

mod boss;

pub(crate) use boss::boss_over;
use boss::{boss_end, boss_hit, boss_sync, map_boss_gone};

use game_core::alerts::shown;
use game_core::battle::rewards::{apply_result_scaled, wear_after, Rewards, PERMILLE};
use game_core::battle::{
    mob_skills, BattleError, BattleResult, Fighter, MobAction, Side, SkillUse,
};
use game_core::boss::{BossError, End, JoinError, Joined, MapBosses, MapJoined, RoamFight};
use game_core::data::{near_span, MobDef, CHALLENGE_RANGE};
use game_core::events::{self as game_events, GameEvent};
use game_core::match3::Move;
use game_core::mobs::MobState;
use game_core::rng::Rng;

use crate::packets::battle::{
    blow_body, cast_body, end_body, item_body, mobs_body, skip_body, start_body, turn_body, Kind,
};
use crate::packets::boss::hp_body;
use crate::prelude::*;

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
        c2s::CHALLENGE => {
            let Some(spawn) = rd.u32().filter(|_| rd.done()) else {
                return bad_layout(w, "Challenge").await;
            };
            challenge(w, shared, conn, peer, spawn).await?;
        }
        c2s::BATTLE_MOVE => {
            let cells = (rd.u8(), rd.u8(), rd.u8(), rd.u8(), rd.u32());
            let (Some(r1), Some(c1), Some(r2), Some(c2), Some(seq)) = cells else {
                return bad_layout(w, "BattleMove").await;
            };
            if !rd.done() {
                return bad_layout(w, "BattleMove").await;
            }
            let mv = Move::new(r1 as usize, c1 as usize, r2 as usize, c2 as usize);
            player_move(w, shared, conn, peer, mv, seq).await?;
        }
        c2s::FLEE => {
            if !rd.done() {
                return bad_layout(w, "Flee").await;
            }
            flee(w, shared, conn, peer).await?;
        }
        c2s::BATTLE_SKILL => {
            let (Some(skill), Some(seq)) = (rd.u32(), rd.u32()) else {
                return bad_layout(w, "BattleSkill").await;
            };
            if !rd.done() {
                return bad_layout(w, "BattleSkill").await;
            }
            cast(w, shared, conn, peer, skill, seq).await?;
        }
        other => return unknown_opcode(w, other).await,
    }
    Ok(())
}

/// Số thứ tự cho gói trận kế tiếp.
fn next_seq(f: &mut Fight) -> u32 {
    f.seq += 1;
    f.seq
}

/// Nước, kỹ năng, bình gửi theo một gói trận cũ (client chưa nhận BattleSkip hay lượt quái server đã gửi): bỏ, không trả lời,
/// như `seq` của c2s/19 trong game gốc (docs/app/events/07-auto-battle.md: nước sai `seq` không được trả lời).
fn stale(f: &Fight, seq: u32) -> bool {
    seq != f.seq
}

pub(crate) async fn send_mobs<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    room: game_core::zones::Room,
) -> SessionResult {
    // Mã boss trước Mobs: client dựng quái với tên đỏ ngay từ gói Mobs đầu tiên.
    let bosses = crate::packets::battle::mob_bosses_body(shared, room.0, room.1);
    send(w, s2c::MOB_BOSSES, &bosses).await?;
    send(w, s2c::MOBS, &mobs_body(shared, room.0, room.1)).await
}

pub(crate) async fn challenge<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    spawn_id: u32,
) -> SessionResult {
    let cat = shared.cat();
    let no_mob = BattleError::NoSuchMob { mob: spawn_id };
    let Some(sp) = cat.spawn(spawn_id) else {
        return refuse_with(w, conn, &no_mob).await;
    };
    let Some(mob) = cat.mob(sp.mob) else {
        return refuse_with(w, conn, &no_mob).await;
    };
    let Some(pos) = conn.pos else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    let (sx, sy) = shared
        .map_bosses
        .lock()
        .unwrap_or_else(|e| e.into_inner())
        .position(spawn_id, presence::zone(conn))
        .unwrap_or((sp.x, sp.y));
    // Quái đi qua lại trên đường của nó theo nhịp riêng của client (tốc độ, hướng bốc ngẫu nhiên), nên server so với cả đường
    // (docs/rules/battle.md#thách-đấu).
    let lane = physics(&cat, &shared.layouts, sp.map).map_or((sx, sx), |l| l.mob_lane(sx, sy));
    if sp.map != pos.map || !near_span(pos.x, pos.y, lane, sy, CHALLENGE_RANGE) {
        let far = BattleError::ComeCloser {
            mob: mob.name.clone(),
        };
        return refuse_with(w, conn, &far).await;
    }
    let Some((p, _)) = act(w, shared, conn, peer, |_, _, _| Ok(())).await? else {
        return Ok(());
    };
    // Luyện Ngục thiếu nhẫn: chặn, không mở trận (game gốc mở rồi thua ngay; người dùng 04/12 chọn chặn).
    if let Err(e) = game_core::luyen_nguc::check(&cat, &p, sp.map) {
        return refuse_with(w, conn, &e).await;
    }
    // Quái thủ thành của 12 châu: chỉ ở khu Công thành của sứ quân mình, mang cấp map của châu; khu Công thành chỉ có
    // quái thủ thành (gói Mobs không gửi quái khác, gói tự chế cũng không đánh được) (docs/rules/clan.md#12-châu).
    let zone = presence::zone(conn);
    if game_core::zones::is_siege_zone(zone) && !cat.clan_siege.is_guard(sp.mob) {
        return refuse_with(w, conn, &game_core::clan::ClanError::SiegeWrongMob).await;
    }
    if cat.clan_siege.is_guard(sp.mob) {
        return match super::clan::siege::fight(shared, &p, zone, sp.mob).await {
            Ok(fight) => begin_with(w, shared, conn, peer, &p, spawn_id, fight, 0).await,
            Err(e) => refuse_with(w, conn, &e).await,
        };
    }
    // Ải Tiễu phỉ: mỗi người đánh bản riêng của con quái, mang cấp của mình; tính trận ngay khi thách đấu
    // (docs/rules/clan.md#tiễu-phỉ).
    if cat.clan_raid.is_raid(sp.map) {
        return match super::clan::raid::fight(shared, &p, sp.mob, peer).await {
            Ok((raid, power)) => begin_with(w, shared, conn, peer, &p, spawn_id, raid, power).await,
            Err(e) => refuse_with(w, conn, &e).await,
        };
    }
    // Đại Thú Vương của Tranh Bá: chỉ trong giai đoạn săn boss, mang cấp và sức đánh theo bậc cấp người đánh, không thưởng
    // theo trận (docs/rules/clan.md#tranh-bá-sứ-quân).
    let war_mob;
    let mob = if cat.clan_war.is_boss(spawn_id) {
        if let Err(e) = super::clan::war::boss_check(shared, &p) {
            return refuse_with(w, conn, &e).await;
        }
        let (attack, defense) = cat.clan_war.tier(p.character.level);
        war_mob = MobDef {
            level: p.character.level,
            attack,
            defense,
            ..mob.clone()
        };
        &war_mob
    } else {
        mob
    };
    if MapBosses::is_map_boss(&cat, spawn_id) {
        let joined = shared
            .map_bosses
            .lock()
            .unwrap_or_else(|e| e.into_inner())
            .join(spawn_id, zone, p.character.id);
        return match joined {
            Some(j) => begin(w, shared, conn, peer, &p, spawn_id, mob, None, Some(j)).await,
            None => {
                let gone = BossError::NotHere {
                    boss: mob.name.clone(),
                };
                refuse_with(w, conn, &gone).await
            }
        };
    }
    if shared.bosses.is_boss(spawn_id) {
        let c = &p.character;
        let joined = shared
            .bosses
            .get(spawn_id)
            .map(|mut pool| pool.join(c.id, &c.name, c.level, common::time::now_ms()));
        return match joined {
            Some(Ok(j)) => {
                // Điểm năng động: vào trận boss thế giới (Bạch Hổ) một lần mỗi ngày (docs/rules/activity.md).
                let today = (shared.today)();
                let due = game_core::activity::boss_due(
                    &cat.activity,
                    &p.welfare.activity,
                    today,
                    p.character.level,
                );
                if due {
                    // Chỉ đổi phúc lợi (không đụng túi, ví): ghi thẳng, lỗi database thì chỉ ghi log, trận vẫn bắt đầu
                    // (không gửi thêm câu lỗi trước BattleStart).
                    let mut gained = 0;
                    let r = shared
                        .store
                        .update_player(
                            p.character.id,
                            Box::new(|p| {
                                let level = p.character.level;
                                let joined = GameEvent::BossJoined { today, level };
                                let mut out = Outcome::default();
                                game_events::apply(&cat, p, &joined, &mut out);
                                gained = out.activity;
                            }),
                        )
                        .await;
                    match r {
                        // Mục tiêu tuần 2 của sứ quân (docs/rules/clan.md#mục-tiêu-tuần).
                        Ok(_) => super::clan::activity(shared, p.character.id, gained).await,
                        Err(e) => {
                            tracing::error!("[{peer}] không lưu được điểm năng động Bạch Hổ: {e:?}")
                        }
                    }
                }
                begin(w, shared, conn, peer, &p, spawn_id, mob, Some(j), None).await?;
                // Ngay sau BattleStart: BossHp cho người vừa vào, để client biết đây là trận boss thế giới (nút Bảng công
                // trạng trong trận) và có máu chung trước lần trừ máu đầu tiên. Gửi qua kênh presence trong khoá bể như
                // `push_hp`, để không tới sau một BossHp cũ hơn của người khác đang chờ trong kênh; chưa hiện trên bản đồ
                // (không có kênh) thì ghi thẳng.
                if conn.fight.as_ref().is_some_and(|f| f.boss.is_some()) {
                    let id = conn.character_id.unwrap_or(0);
                    let direct = shared.bosses.get(spawn_id).and_then(|pool| {
                        let body = hp_body(spawn_id, &pool.snapshot());
                        (shared.presence.send_to(&[id], s2c::BOSS_HP, &body) == 0).then_some(body)
                    });
                    if let Some(body) = direct {
                        send(w, s2c::BOSS_HP, &body).await?;
                    }
                }
                Ok(())
            }
            Some(Err(JoinError::Closed { opens_at })) => {
                let closed = BossError::NotOpen {
                    boss: mob.name.clone(),
                    at: super::boss::clock_vn(opens_at),
                };
                refuse_with(w, conn, &closed).await
            }
            Some(Err(JoinError::TooLow { min_level })) => {
                let low = BossError::TooLow {
                    level: min_level,
                    boss: mob.name.clone(),
                };
                refuse_with(w, conn, &low).await
            }
            None => refuse_with(w, conn, &no_mob).await,
        };
    }
    // Quái nhỏ: mỗi người đánh một bản riêng, không giữ chỗ (người dùng 04/12). Quái to (`boss = true` không qua bể boss)
    // dùng chung: một người đánh một lúc, giữ hay thả thì báo cả khu.
    if mob.boss {
        let zone = presence::zone(conn);
        if let Err(e) = shared.mobs.reserve(spawn_id, zone, conn.id, Instant::now()) {
            return refuse_with(w, conn, &e).await;
        }
        tell_zone(shared, conn.character_id, spawn_id, zone);
    }
    begin(w, shared, conn, peer, &p, spawn_id, mob, None, None).await
}

/// Báo trạng thái quái của khu cho mọi người ở đó, trừ `except` (người đang đánh nhận Mobs sau trận của mình).
fn tell_zone(shared: &Shared, except: Option<i64>, spawn_id: u32, zone: u8) {
    let Some(map) = shared.cat().spawn(spawn_id).map(|s| s.map) else {
        return;
    };
    let body = mobs_body(shared, map, zone);
    match except {
        Some(id) => shared
            .presence
            .send_in_room_except((map, zone), id, s2c::MOBS, &body),
        None => shared.presence.send_in_room((map, zone), s2c::MOBS, &body),
    }
}

/// Thả quái to người này đang giữ và báo cả khu; thắng thì quái chờ `respawn_secs` rồi báo cả khu lần nữa lúc hồi sinh.
/// Quái nhỏ không giữ chỗ nên không làm gì.
fn release_mob(shared: &Shared, conn: &Conn, spawn: u32, zone: u8, killed: Option<Duration>) {
    if !shared
        .mobs
        .release(spawn, zone, conn.id, killed, Instant::now())
    {
        return;
    }
    tell_zone(shared, conn.character_id, spawn, zone);
    if let Some(wait) = killed {
        let shared = shared.clone();
        tokio::spawn(async move {
            tokio::time::sleep(wait).await;
            if shared.mobs.state(spawn, zone, Instant::now()) == MobState::Ready {
                tell_zone(&shared, None, spawn, zone);
            }
        });
    }
}

/// Quái của NPC không đứng trên bản đồ: BattleStart có mã spawn 0.
pub(crate) async fn duel<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    p: &Player,
    mob_id: u32,
) -> SessionResult {
    let cat = shared.cat();
    let Some(mob) = cat.mob(mob_id) else {
        return refuse_with(w, conn, &BattleError::NoSuchMob { mob: mob_id }).await;
    };
    if conn.in_battle() {
        return refuse_with(w, conn, &CommonError::InBattle).await;
    }
    begin(w, shared, conn, peer, p, 0, mob, None, None).await
}

/// Chỉ số trận của nhân vật: HP hiện có (ít nhất 1), hay đầy khi `full_hp` (Khiêu chiến: cả hai vào trận máu đầy, DT2);
/// nội lực, nộ từ 0.
pub(crate) fn fighter_of(cat: &Catalog, p: &Player, full_hp: bool) -> Fighter {
    let c = &p.character;
    let st = stats::of(cat, p);
    Fighter {
        hp: if full_hp {
            st.max_hp
        } else {
            c.hp.clamp(1, st.max_hp)
        },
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
        absorb: st.absorb,
        pierce: st.pierce,
        block: st.block,
        normal_vs_mob: st.normal_vs_mob,
        skill_vs_mob: st.skill_vs_mob,
        revive: st.revive,
        revived: false,
    }
}

/// Trận ở ải Tiễu phỉ với quái đã mang cấp người đánh: `power` là % sinh lực và sát thương thêm của Binh pháp Trận pháp.
#[allow(clippy::too_many_arguments)]
async fn begin_with<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    p: &Player,
    spawn_id: u32,
    raid: RaidFight,
    power: u32,
) -> SessionResult {
    let mob = raid.mob.clone();
    start(
        w,
        shared,
        conn,
        peer,
        p,
        spawn_id,
        &mob,
        None,
        None,
        Some((raid, power)),
    )
    .await
}

#[allow(clippy::too_many_arguments)]
pub(crate) async fn begin<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    p: &Player,
    spawn_id: u32,
    mob: &MobDef,
    boss: Option<Joined>,
    map_boss: Option<MapJoined>,
) -> SessionResult {
    start(
        w, shared, conn, peer, p, spawn_id, mob, boss, map_boss, None,
    )
    .await
}

#[allow(clippy::too_many_arguments)]
async fn start<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    p: &Player,
    spawn_id: u32,
    mob: &MobDef,
    boss: Option<Joined>,
    map_boss: Option<MapJoined>,
    raid: Option<(RaidFight, u32)>,
) -> SessionResult {
    let cat = &shared.cat();
    let (raid, raid_power) = raid.map_or((None, None), |(r, p)| (Some(r), Some(p)));
    let c = &p.character;
    let rules = &cat.battle;
    let mut player = fighter_of(cat, p, false);
    // Trận pháp: +% sinh lực (tối đa và hiện có) và tấn công trong ải [project đặt: chữ hiệu ứng "+2% sát thương, +2%
    // sinh lực" Đo gói; cách cộng chưa đo].
    if let Some(pct) = raid_power.filter(|&p| p > 0) {
        let up = |v: u32| (v as u64 * (100 + pct as u64) / 100).min(u32::MAX as u64) as u32;
        player.max_hp = up(player.max_hp);
        player.hp = up(player.hp).min(player.max_hp);
        player.attack = up(player.attack);
    }
    let rng = match shared.seed {
        Some(s) => Rng::new(s ^ ((spawn_id as u64) << 32) ^ conn.id),
        None => Rng::from_os(),
    };
    let mut battle = Battle::new(spawn_id, mob, player, rng);
    // Trận tính giờ: Bạch Hổ (boss thế giới), quái Luyện Ngục và boss lang thang nào admin đặt tính giờ (chủ game 19/12:
    // mặc định theo lượt); boss bản đồ thường vẫn theo lượt (người dùng 04/12).
    let luyen_nguc = cat
        .spawn(spawn_id)
        .is_some_and(|s| game_core::luyen_nguc::floor(cat, s.map).is_some());
    let roam = map_boss.and_then(|j| j.roam);
    battle.timed = boss.is_some()
        || roam.is_some_and(|r| r.fight == RoamFight::Timed)
        || (map_boss.is_none() && luyen_nguc);
    // Boss lang thang: đòn theo % máu; trận không EXP, Xu, đồ rơi, đồ chia qua thư khi boss chết
    // (docs/rules/boss.md#boss-lang-thang).
    battle.pct_blow = roam.map(|r| r.blow);
    battle.no_reward = roam.is_some() || cat.clan_war.is_boss(spawn_id);
    if let Some(j) = boss {
        battle.world_boss(&j);
    }
    if let Some(j) = map_boss {
        battle.mob.hp = j.hp;
        battle.mob.max_hp = j.max_hp;
        battle.mob.heart = 0.0;
    }
    // Trận tính giờ: byte giây lượt là giây tới đòn đầu của quái.
    let (kind, secs) = if battle.timed {
        (Kind::Timed, battle.next_blow_secs(rules))
    } else {
        (Kind::Normal, rules.turn_secs as u32)
    };
    let body = start_body(spawn_id, mob, &battle, secs.min(u8::MAX as u32) as u8, kind);
    tracing::info!("[{peer}] {} đánh {} (spawn {spawn_id})", c.name, mob.name);
    // Gán trận trước khi gửi: gửi lỗi thì kết nối đóng, `abandon` thả quái.
    conn.fight = Some(Fight {
        battle,
        deadline: Some(Instant::now() + Duration::from_secs(secs as u64)),
        turn: Duration::from_secs(rules.turn_secs as u64),
        seq: 0,
        boss: boss.map(|j| j.session),
        map_boss: map_boss.map(|j| j.gen),
        zone: presence::zone(conn),
        started: Instant::now(),
        ready: Some(Instant::now()),
        reacts: Vec::new(),
        floors: Vec::new(),
        shown: 0,
        floor: 0,
        raid: raid.map(Box::new),
        trial: None,
    });
    if let Some(j) = boss {
        conn.boss = super::boss::link(shared, spawn_id, j.session);
    }
    send(w, s2c::BATTLE_START, &body).await
}

pub(crate) async fn player_move<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    mv: Move,
    seq: u32,
) -> SessionResult {
    let id = conn.character_id.unwrap_or(0);
    let Some(f) = conn.fight.as_mut() else {
        return refuse_with(w, conn, &BattleError::NotInBattle).await;
    };
    if stale(f, seq) {
        return Ok(());
    }
    f.acted();
    if let Some(end) = boss_sync(shared, f) {
        return boss_end(w, shared, conn, peer, end).await;
    }
    let before = f.battle.dealt;
    match f.battle.play(Side::Player, mv, &shared.cat().battle) {
        Err(e) => refuse_with(w, conn, &e).await,
        Ok(t) => {
            if !f.battle.timed {
                f.deadline = None;
            }
            boss_hit(shared, id, f, before);
            f.shown(shown::PLAYER_MOVE);
            let seq = next_seq(f);
            super::trials::charge(w, &mut f.battle).await?;
            send(w, s2c::BATTLE_TURN, &turn_body(&t, &f.battle, seq)).await?;
            // Nước đã có kết quả: việc sau đó (lượt quái, hết trận) không còn là lời từ chối của nước này.
            conn.request = None;
            next(w, shared, conn, peer).await
        }
    }
}

pub(crate) async fn next<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    let cat = shared.cat();
    let Some(f) = conn.fight.as_mut() else {
        return Ok(());
    };
    let trial = f.trial.clone();
    let Some(mob) = trial
        .as_deref()
        .map(|t| &t.mob)
        .or_else(|| cat.mob(f.battle.mob_id))
    else {
        f.battle.flee();
        return finish(w, shared, conn, peer).await;
    };
    if f.battle.result.is_none() {
        if let Some(end) = boss_sync(shared, f) {
            return boss_end(w, shared, conn, peer, end).await;
        }
    }
    // Boss: quái hồi máu (tim, kỹ năng) không hồi máu chung.
    let shared_hp = (f.boss.is_some() || f.map_boss.is_some()).then_some(f.battle.mob.hp);
    let skills = mob_skills(&cat, mob);
    let mut mob_acted = false;
    while let Some(a) = f.battle.mob_turn(cat.mob_ai(mob), &skills, &cat.battle) {
        if let Some(hp) = shared_hp {
            f.battle.mob.hp = hp;
        }
        f.shown(match a {
            MobAction::Move(_) => shown::MOB_MOVE,
            MobAction::Cast(..) => shown::MOB_CAST,
        });
        mob_acted = true;
        match a {
            MobAction::Move(t) => {
                let seq = next_seq(f);
                super::trials::charge(w, &mut f.battle).await?;
                send(w, s2c::BATTLE_TURN, &turn_body(&t, &f.battle, seq)).await?
            }
            MobAction::Cast(k, c) => {
                let seq = next_seq(f);
                super::trials::charge(w, &mut f.battle).await?;
                let blow = f.battle.trial.as_ref().map(|t| t.blow().name.as_str());
                let name = blow
                    .or_else(|| cat.skill(k.id).map(|d| d.name.as_str()))
                    .unwrap_or("");
                let level = cat.battle.mob_skill_level;
                let body = cast_body(Side::Mob, &k, name, level, &c, &f.battle, seq);
                send(w, s2c::BATTLE_CAST, &body).await?
            }
        }
    }
    if f.battle.result == Some(BattleResult::Lost) {
        // Trong lúc gửi các nước của quái, người khác có thể đã hạ con boss: tính thắng không thưởng, không tính thua.
        if let Some(End::Killed) = map_boss_gone(shared, f) {
            f.battle.result = Some(BattleResult::Won);
        }
    }
    if f.battle.result.is_some() {
        return finish(w, shared, conn, peer).await;
    }
    if f.battle.turn == Side::Mob {
        // Không xảy ra (hết nước thì bàn được xếp lại); phòng hờ thì trả lượt cho người chơi.
        f.battle.skip();
    }
    // Trận tính giờ: đồng hồ là của đòn quái, nước của mình không đặt lại.
    if !f.battle.timed {
        f.deadline = Some(Instant::now() + f.turn);
    }
    if mob_acted {
        f.shown(shown::TURN_BACK);
    }
    f.ready();
    Ok(())
}

pub(crate) async fn turn_timeout<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    let Some(f) = conn.fight.as_mut() else {
        return Ok(());
    };
    if f.battle.timed {
        return blow(w, shared, conn, peer).await;
    }
    f.deadline = None;
    let side = f.battle.skip();
    let seq = next_seq(f);
    super::trials::charge(w, &mut f.battle).await?;
    send(w, s2c::BATTLE_SKIP, &skip_body(side, seq)).await?;
    next(w, shared, conn, peer).await
}

/// Trận tính giờ: tới giờ thì quái đánh một đòn (BattleBlow), hẹn đòn kế; hết HP thì thua.
async fn blow<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    let Some(f) = conn.fight.as_mut() else {
        return Ok(());
    };
    f.deadline = None;
    if let Some(end) = boss_sync(shared, f) {
        return boss_end(w, shared, conn, peer, end).await;
    }
    let rules = &shared.cat().battle;
    let Some(hit) = f.battle.timed_blow(rules) else {
        return Ok(());
    };
    let secs = if f.battle.result.is_none() {
        let s = f.battle.next_blow_secs(rules);
        f.deadline = Some(Instant::now() + Duration::from_secs(s as u64));
        s
    } else {
        0
    };
    send(w, s2c::BATTLE_BLOW, &blow_body(&hit, &f.battle, secs)).await?;
    if f.battle.result.is_some() {
        return finish(w, shared, conn, peer).await;
    }
    Ok(())
}

/// Bình bị trừ và lưu ngay, rồi tốn một lượt (`Battle::spend_turn`: còn lượt thêm thì đi tiếp, không thì quái đi).
pub(crate) async fn use_item<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    slot: u8,
    seq: Option<u32>,
) -> SessionResult {
    let Some(f) = conn.fight.as_mut() else {
        return refuse_with(w, conn, &BattleError::NotInBattle).await;
    };
    match seq {
        Some(s) if !stale(f, s) => f.acted(),
        _ => return Ok(()),
    }
    if let Some(end) = boss_sync(shared, f) {
        return boss_end(w, shared, conn, peer, end).await;
    }
    if f.battle.turn != Side::Player || f.battle.result.is_some() {
        return refuse_with(w, conn, &BattleError::NotYourTurn).await;
    }
    if f.trial.is_some() {
        return refuse_with(w, conn, &game_core::trials::TrialError::NoPotions).await;
    }
    let me = f.battle.player;
    let mut used = None;
    let done = act(w, shared, conn, peer, |cat, p, out| {
        let it = items::at(&p.bag, slot).ok_or(CommonError::SlotEmpty)?;
        let def = cat.item(it.item_id).ok_or(CommonError::ItemGone)?;
        let e = def
            .use_effect
            .as_ref()
            .ok_or_else(|| inventory::InventoryError::NotUsable {
                item: def.name.clone(),
            })?;
        if !e.heals() && e.mp == 0 {
            return Err(BattleError::OutOfBattleOnly {
                item: def.name.clone(),
            }
            .into());
        }
        // Hồi theo HP tối đa trong trận (Hoàn Linh Dược: `docs/rules/items.md`).
        let hp = e.heal(me.max_hp).min(me.max_hp.saturating_sub(me.hp));
        let mp = e.mp.min(me.max_mp.saturating_sub(me.mp));
        if hp == 0 && mp == 0 {
            return Err(match (e.heals(), e.mp) {
                (_, 0) => inventory::InventoryError::HpFull.into(),
                (false, _) => BattleError::MpFull.into(),
                _ => BattleError::HpMpFull.into(),
            });
        }
        items::take_at(&mut p.bag, slot, 1);
        out.bag_changed = true;
        game_events::apply(cat, p, &GameEvent::ItemUsed, out);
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
    if !f.battle.timed {
        f.deadline = None;
    }
    f.battle.spend_turn();
    let seq = next_seq(f);
    let body = item_body(item, &name, hp, mp, &f.battle, seq);
    send(w, s2c::BATTLE_ITEM, &body).await?;
    conn.request = None;
    send_outcome(w, (shared.clock)(), &shared.cat(), &p, &out, true).await?;
    next(w, shared, conn, peer).await
}

pub(crate) async fn cast<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    skill_id: u32,
    seq: u32,
) -> SessionResult {
    match conn.fight.as_mut() {
        None => return refuse_with(w, conn, &BattleError::NotInBattle).await,
        Some(f) if stale(f, seq) => return Ok(()),
        Some(f) => f.acted(),
    }
    // Cấp kỹ năng đọc từ database: chỉ học ngoài trận nên không đổi giữa trận.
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
    let cat = shared.cat();
    let Some(k) = cat.skill(skill_id) else {
        let unknown = inventory::InventoryError::NoSuchSkill { skill: skill_id };
        return refuse_with(w, conn, &unknown).await;
    };
    if learned == 0 {
        let skill = k.name.clone();
        return refuse_with(w, conn, &BattleError::NotLearned { skill }).await;
    }
    let id = conn.character_id.unwrap_or(0);
    let Some(f) = conn.fight.as_mut() else {
        return Ok(());
    };
    if !k.usable() {
        let skill = k.name.clone();
        return refuse_with(w, conn, &BattleError::NoBattleEffect { skill }).await;
    }
    if let Some(end) = boss_sync(shared, f) {
        return boss_end(w, shared, conn, peer, end).await;
    }
    let skill = f.battle.priced(SkillUse::of(k, learned));
    let before = f.battle.dealt;
    match f.battle.cast(Side::Player, &skill, &cat.battle) {
        Err(e) => refuse_with(w, conn, &e).await,
        Ok(c) => {
            if !f.battle.timed {
                f.deadline = None;
            }
            boss_hit(shared, id, f, before);
            let seq = next_seq(f);
            super::trials::charge(w, &mut f.battle).await?;
            let body = cast_body(Side::Player, &skill, &k.name, learned, &c, &f.battle, seq);
            send(w, s2c::BATTLE_CAST, &body).await?;
            conn.request = None;
            next(w, shared, conn, peer).await
        }
    }
}

pub(crate) async fn flee<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    let Some(f) = conn.fight.as_mut() else {
        return refuse_with(w, conn, &BattleError::NotInBattle).await;
    };
    f.battle.surrender();
    finish(w, shared, conn, peer).await
}

/// Thứ tự gói ở README, mục "Đồ rơi".
pub(crate) async fn finish<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    if conn.fight.as_ref().is_some_and(|f| f.trial.is_some()) {
        return super::trials::finish(w, shared, conn, peer).await;
    }
    let Some(Fight {
        mut battle,
        boss,
        map_boss,
        zone,
        started,
        reacts,
        floors,
        raid,
        ..
    }) = conn.fight.take()
    else {
        return Ok(());
    };
    let cat = shared.cat();
    let in_raid = raid.is_some();
    let result = battle.result.unwrap_or(BattleResult::Fled);
    let id = conn.character_id.unwrap_or(0);
    let spawn = battle.spawn_id;
    match (boss, map_boss) {
        (Some(session), _) => {
            if let Some(mut pool) = shared.bosses.get(spawn) {
                pool.leave(session, id);
            }
        }
        (None, Some(gen)) => {
            shared
                .map_bosses
                .lock()
                .unwrap_or_else(|e| e.into_inner())
                .leave(spawn, zone, gen, id);
        }
        (None, None) => {
            // Quái thường thắng xong vẫn đứng đó, đánh lại được ngay như game gốc (người dùng 04/12); chỉ quái to
            // (`boss = true` không qua bể boss) mới chờ `respawn_secs`.
            let respawn = cat
                .spawn(spawn)
                .map(|s| Duration::from_secs(s.respawn_secs as u64));
            let killed = respawn.filter(|_| result == BattleResult::Won);
            // Thả quái trước khi ghi database: lỗi database đóng kết nối, quái không bị giữ mãi.
            release_mob(shared, conn, spawn, zone, killed);
        }
    }
    let ticket = raid.as_ref().map(|r| r.ticket);
    let Some(mob) = raid
        .map(|r| r.mob)
        .or_else(|| cat.mob(battle.mob_id).cloned())
    else {
        return Ok(());
    };
    let won = result == BattleResult::Won && boss.is_none() && !battle.no_reward;
    let rates = shared.events.rates();
    // Ải Tiễu phỉ: không rơi đồ, không rơi tiền [Đo gói DP1]; quái thủ thành cũng vậy [project đặt].
    let rolled =
        won && !in_raid && game_core::ground::drops_allowed(&cat, spawn, &mob, battle.player.level);
    let mut drops = if rolled {
        // Giữ châu: dòng bốc đá rơi ít nhất % của châu (docs/rules/clan.md#12-châu).
        let stone = super::clan::siege::perks(shared, id).stone_percent;
        game_core::ground::roll_stones(&cat, &mob, &mut battle.rng, rates, stone)
    } else {
        Vec::new()
    };
    let extra_wear = battle.roll_wear(&cat.battle);
    // Món của Sự kiện Noel: bốc riêng ngoài bảng rơi, đếm vào nhân vật (docs/rules/snow.md#đồ-rơi).
    let mut event_rng = rolled.then(|| Rng::new(battle.rng.next_u64()));
    let mut event_drop = None;
    let mut rewards = Rewards::default();
    // Luyện binh của sứ quân: +% EXP trận thắng quái, nhân cùng hệ số sự kiện (docs/rules/clan.md#binh-pháp).
    let drill = super::clan::bonus(shared, id, game_core::clan::TacticEffect::MobExp);
    let exp_percent = game_core::clan::camp::drill_exp_percent(shared.events.exp_percent(), drill);
    let exp_permille = match ticket {
        Some(ClanTicket::Raid(_)) => cat.clan_raid.exp_permille,
        Some(ClanTicket::Siege(_)) => cat.clan_siege.exp_permille,
        None => PERMILLE,
    };
    // Bình Huyết Linh: sát thương trận boss thế giới vừa rồi (docs/rules/boss.md#bình-huyết-linh).
    let mut vial = boss.and_then(|session| {
        let pool = shared.bosses.get(spawn)?;
        Some((session, pool.vial(session, id)?))
    });
    let vial_before = vial.map(|(_, v)| v);
    let dealt = battle.dealt;
    let done = act(w, shared, conn, peer, |cat, p, out| {
        if let Some((_, v)) = vial.as_mut() {
            game_core::boss::vial::fill(cat, p, v, dealt, out);
        }
        rewards = apply_result_scaled(
            cat,
            p,
            &battle,
            &mob,
            common::time::now_ms(),
            exp_percent,
            exp_permille,
            out,
        );
        wear_after(cat, p, &extra_wear, out);
        if let Some(rng) = event_rng.as_mut() {
            let text = crate::text::translate();
            event_drop = game_core::snow::roll_drop(cat, p, &mob, (shared.clock)(), rng, text);
        }
        Ok(())
    })
    .await;
    drops.extend(event_drop);
    let Some((mut p, mut out)) = done? else {
        return Ok(());
    };
    if let Some((session, v)) = vial.filter(|(_, v)| Some(*v) != vial_before) {
        if let Some(mut pool) = shared.bosses.get(spawn) {
            pool.set_vial(session, id, &v);
        }
    }
    let mut bar_mailed = false;
    if won {
        // Thanh vàng đầy thì đổi thưởng ngay (docs/rules/gold-bar.md#đổi-thưởng).
        bar_mailed = super::gold_bar::settle(shared, conn, peer, &mut p, &mut out).await;
        super::clan::battle_won(shared, id).await;
        match ticket {
            Some(ClanTicket::Raid(t)) => super::clan::raid::won(shared, id, t).await,
            Some(ClanTicket::Siege(t)) => super::clan::siege::won(shared, id, t).await,
            None => {}
        }
    }
    shared.history.battle(game_storage::BattleRow {
        id: 0,
        at: (shared.clock)(),
        character_id: id,
        mob_id: mob.id,
        spawn,
        map: p.character.map,
        level: battle.player.level,
        mob_level: mob.level,
        result: match result {
            BattleResult::Won => game_storage::RESULT_WON,
            BattleResult::Lost => game_storage::RESULT_LOST,
            BattleResult::Fled => game_storage::RESULT_FLED,
        },
        turns: battle.mob_actions,
        ms: started.elapsed().as_millis().min(u64::MAX as u128) as u64,
        exp: if rewards.lost_exp > 0 {
            -(rewards.lost_exp.min(i64::MAX as u64) as i64)
        } else {
            rewards.exp.min(i64::MAX as u64) as i64
        },
        xu: rewards.xu,
        drops: drops
            .iter()
            .map(|d| game_storage::DropRow {
                item: d.item_id,
                qty: d.qty,
                quality: d.quality,
                unlocked: d.unlocked,
            })
            .collect(),
        rolled,
        drop_percent: rates.drop_percent,
        xu_percent: rates.xu_percent,
        auto: Some(conn.auto.is_some()),
        pace: Fight::pace(&reacts, &floors, cat.alerts.too_early_margin_ms),
    });
    send(
        w,
        s2c::BATTLE_END,
        &end_body(&cat, result, &rewards, &drops),
    )
    .await?;
    super::ground::dropped(w, shared, conn, &drops).await?;
    send_outcome(w, (shared.clock)(), &cat, &p, &out, true).await?;
    if bar_mailed {
        super::mail::send_outbox(w, shared, peer, &p).await?;
    }
    send_mobs(w, shared, (p.character.map, zone)).await?;
    tracing::info!(
        "[{peer}] {} {} {} (+{} EXP, +{} Xu, +{} điểm thanh vàng)",
        p.character.name,
        match result {
            BattleResult::Won => "thắng",
            BattleResult::Lost => "thua",
            BattleResult::Fled => "bỏ chạy khỏi",
        },
        mob.name,
        rewards.exp,
        rewards.xu,
        rewards.gold_bar
    );
    Ok(())
}

/// Tính là bỏ chạy, thả quái, lưu HP và vị trí; không gửi gói.
pub(crate) async fn abandon(shared: &Shared, conn: &mut Conn, peer: SocketAddr) {
    // Trận ải không đụng máu, độ bền, EXP ngoài bản đồ; lượt leo còn cờ `fighting` nên lần đọc sau biết trận đã mất.
    if let Some(f) = conn.fight.as_ref().filter(|f| f.trial.is_some()) {
        // Đã phân thắng bại, chỉ chưa gửi được: vẫn ghi vào lượt leo. Server đang tắt thì để yên: trận coi như chưa đánh.
        if f.battle.result.is_none() {
            let saved = if shared.shutdown.stopping().is_some() {
                Ok(())
            } else {
                super::trials::cut(shared, conn, peer).await
            };
            conn.fight = None;
            if let Err(e) = saved {
                tracing::error!("[{peer}] không ghi được trận Vượt Tháp bỏ dở: {e}");
            }
        } else if let Err(e) =
            super::trials::finish(&mut tokio::io::sink(), shared, conn, peer).await
        {
            tracing::error!("[{peer}] không ghi được kết quả trận Vượt Tháp: {e}");
        }
        return;
    }
    // Boss: sát thương đã trừ vào máu chung từng nước; quà vẫn đi bằng thư (`tasks::boss::pay`).
    conn.boss = None;
    // Boss bản đồ: nước kết liễu đã làm con boss biến mất; rớt mạng trước khi kịp gửi kết quả thì vẫn ghi thưởng cho
    // người kết liễu (gói gửi vào chỗ bỏ đi). Boss lang thang trận nào cũng không thưởng (`no_reward` từ đầu), nên trận đã
    // xong cũng ghi kết quả như thường (nhiệm vụ Diệt Boss của người kết liễu).
    let killed = conn.fight.as_ref().is_some_and(|f| {
        f.map_boss.is_some()
            && f.battle.result.is_some()
            && (!f.battle.no_reward || f.battle.pct_blow.is_some())
    });
    if killed {
        if let Err(e) = finish(&mut tokio::io::sink(), shared, conn, peer).await {
            tracing::error!("[{peer}] không ghi được kết quả boss bản đồ: {e}");
        }
        return;
    }
    let Some(Fight {
        mut battle,
        boss,
        map_boss,
        zone,
        started,
        reacts,
        floors,
        ..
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
    if let (Some(gen), Some(id)) = (map_boss, conn.character_id) {
        shared
            .map_bosses
            .lock()
            .unwrap_or_else(|e| e.into_inner())
            .leave(battle.spawn_id, zone, gen, id);
    }
    release_mob(shared, conn, battle.spawn_id, zone, None);
    let (Some(id), Some(pos)) = (conn.character_id, conn.pos.as_mut()) else {
        return;
    };
    let (hp, at) = (battle.player.hp, *pos);
    let cat = shared.cat();
    let rates = shared.events.rates();
    shared.history.battle(game_storage::BattleRow {
        id: 0,
        at: (shared.clock)(),
        character_id: id,
        mob_id: battle.mob_id,
        spawn: battle.spawn_id,
        map: at.map,
        level: battle.player.level,
        mob_level: cat.mob(battle.mob_id).map_or(0, |m| m.level),
        result: game_storage::RESULT_FLED,
        turns: battle.mob_actions,
        ms: started.elapsed().as_millis().min(u64::MAX as u128) as u64,
        exp: 0,
        xu: 0,
        drops: Vec::new(),
        rolled: false,
        drop_percent: rates.drop_percent,
        xu_percent: rates.xu_percent,
        auto: Some(conn.auto.is_some()),
        pace: Fight::pace(&reacts, &floors, cat.alerts.too_early_margin_ms),
    });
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
                let lost = GameEvent::BattleLost { mob_id, dealt };
                game_events::apply(&cat, p, &lost, &mut out);
            }),
        )
        .await;
    match r {
        Ok(()) => pos.dirty = false,
        Err(e) => tracing::error!("[{peer}] không lưu được kết quả trận bỏ dở: {e:?}"),
    }
}
