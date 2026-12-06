//! Sứ quân (`docs/rules/clan.md`): lệnh `c2s` 250, thẻ trên đầu (`s2c` 251), kênh chat 3, Thanh thế từ trận thắng, việc nền
//! sang tuần và giải tán. Luật ở `game_core::clan`; sổ mọi sứ quân giữ trong bộ nhớ (`Clans`), mỗi lệnh ghi database
//! (`ClanStore::clan_commit`) rồi mới đổi sổ, giữ khoá sổ suốt lúc ghi.

use std::collections::HashMap;
use std::sync::Mutex;

use game_core::action::Notice;
use game_core::chat::Channel;
use game_core::clan::{Actor, Admission, Book, ClanError, ClanNotice, Plan, Role, INVITE_SECONDS};
use game_storage::{ClanWrite, StoreError};

use crate::packets::clan::{
    activity_body, applications_body, config_body, invite_body, list_body, logs_body, members_body,
    mine_body, mine_none_body, tags_body,
};
use crate::packets::players::chat_body;
use crate::prelude::*;

/// Việc nền: sang tuần, bỏ đơn hết hạn, giải tán tới giờ, ghi Thanh thế của trận thắng.
pub const SWEEP_EVERY: Duration = Duration::from_secs(60);

/// Lời mời đang chờ trả lời (chỉ trong bộ nhớ, [`INVITE_SECONDS`]).
#[derive(Debug, Clone)]
struct Invite {
    clan: u32,
    inviter: String,
    until: u64,
}

#[derive(Default)]
pub(crate) struct Clans {
    book: tokio::sync::Mutex<Book>,
    /// Theo người được mời; mời lần mới thay lời mời cũ.
    invites: Mutex<HashMap<i64, Invite>>,
}

/// Nạp sổ từ database (`serve` gọi trước khi nhận kết nối).
pub(crate) async fn load(shared: &Shared) -> Result<(), StoreError> {
    let now = (shared.clock)();
    let (clans, waits) = shared.store.clan_load(now).await?;
    tracing::info!("Sứ quân: nạp {} sứ quân", clans.len());
    *shared.clans.book.lock().await = Book::load(clans, waits);
    Ok(())
}

pub(crate) async fn run(shared: Shared) {
    let mut every = tokio::time::interval(SWEEP_EVERY);
    every.set_missed_tick_behavior(tokio::time::MissedTickBehavior::Skip);
    loop {
        every.tick().await;
        sweep(&shared).await;
    }
}

/// Một lần quét; lỗi database thì để lần sau (sổ không đổi).
pub(crate) async fn sweep(shared: &Shared) {
    let now = (shared.clock)();
    let mut book = shared.clans.book.lock().await;
    let plan = book.tick(now);
    if plan.is_empty() {
        return;
    }
    let write = ClanWrite {
        charge: None,
        save: plan.save.clone(),
        delete: plan.delete.clone(),
        waits: plan.waits.clone(),
        now,
    };
    match shared.store.clan_commit(write).await {
        Ok(Ok(())) => {
            book.apply(&plan);
            fan_out(shared, &book, &plan, 0, now);
        }
        Ok(Err(e)) => tracing::error!("Sứ quân: việc nền bị từ chối: {e:?}"),
        Err(e) => tracing::error!("Sứ quân: không ghi được việc nền: {e:?}; thử lại sau"),
    }
}

/// Lúc vào game: cấp, tên mới vào sổ; gửi Config (client xin Mine khi nhận).
pub(crate) async fn enter<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    c: &Character,
) -> SessionResult {
    shared.clans.book.lock().await.touch(&Actor {
        id: c.id,
        name: c.name.clone(),
        level: c.level,
    });
    send(w, s2c::CLAN, &config_body()).await
}

/// Sau Players (vào game, qua cổng, đổi khu): thẻ của mình và của người cùng khu cho mình; thẻ của mình cho người cùng khu.
pub(crate) async fn arrived<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    me: i64,
    others: &[presence::PlayerInfo],
) -> SessionResult {
    let (mine, list) = {
        let book = shared.clans.book.lock().await;
        let mine = book.tag(me);
        let mut list: Vec<_> = others
            .iter()
            .filter_map(|o| book.tag(o.id).map(|t| (o.id, Some(t))))
            .collect();
        if let Some(t) = &mine {
            list.insert(0, (me, Some(t.clone())));
        }
        (mine, list)
    };
    if mine.is_some() {
        if let Some(info) = shared.presence.info(me) {
            let body = tags_body(&[(me, mine)]);
            shared
                .presence
                .send_in_room_except(info.room(), me, s2c::CLAN_TAGS, &body);
        }
    }
    if list.is_empty() {
        return Ok(());
    }
    send(w, s2c::CLAN_TAGS, &tags_body(&list)).await
}

/// Một trận thắng quái (`fight::finish`): Thanh thế, mục tiêu tuần; việc nền ghi sau.
pub(crate) async fn battle_won(shared: &Shared, character: i64) {
    let now = (shared.clock)();
    let mut book = shared.clans.book.lock().await;
    if let Some((id, say)) = book.battle_won(character, now) {
        let plan = Plan {
            says: vec![(id, say)],
            ..Plan::default()
        };
        fan_out(shared, &book, &plan, character, now);
    }
}

/// Tab Sứ quân của Bảng xếp hạng (docs/rules/clan.md#bảng-xếp-hạng): top 100 sứ quân, dòng của mình là sứ quân của
/// `me` (mã dòng là mã sứ quân, giá trị là cấp, mốc là lúc đạt cấp).
pub(crate) async fn ranking(
    shared: &Shared,
    me: i64,
) -> (Vec<game_core::ranking::Row>, game_core::ranking::Mine) {
    let book = shared.clans.book.lock().await;
    let all = book.ranking();
    let my = book.clan_of(me).map(|c| c.id);
    let row = |i: usize, r: &game_core::clan::RankRow| game_core::ranking::Row {
        rank: i as u32 + 1,
        id: r.id as i64,
        name: r.name.clone(),
        value: r.level as u32,
        at: r.level_at,
    };
    let mine = all
        .iter()
        .enumerate()
        .find(|(_, r)| Some(r.id) == my)
        .map(|(i, r)| game_core::ranking::Mine {
            rank: i as u32 + 1,
            value: r.level as u32,
            at: r.level_at,
        })
        .unwrap_or_default();
    let rows = all
        .iter()
        .take(game_core::ranking::TOP)
        .enumerate()
        .map(|(i, r)| row(i, r))
        .collect();
    (rows, mine)
}

/// Chat kênh 3: thành viên đang online của sứ quân người gửi (`presence::chat` đã làm sạch chữ, kiểm tần suất).
pub(crate) async fn mates(shared: &Shared, character: i64) -> Vec<i64> {
    shared.clans.book.lock().await.mates(character)
}

/// Sau khi sổ đổi: dòng chat hệ thống, thẻ mới cho người cùng khu, Mine cho người bị đổi đang online (trừ `actor`, người
/// làm nhận riêng).
fn fan_out(shared: &Shared, book: &Book, plan: &Plan, actor: i64, now: u64) {
    for (id, say) in &plan.says {
        if let Some(c) = book.clan(*id) {
            let ids: Vec<i64> = c.members.iter().map(|m| m.id).collect();
            let body = chat_body(Channel::Clan, 0, "", &crate::text::tr(say));
            shared.presence.send_to(&ids, s2c::CHAT, &body);
        }
    }
    for &id in &plan.tags {
        let Some(info) = shared.presence.info(id) else {
            continue;
        };
        let body = tags_body(&[(id, book.tag(id))]);
        shared
            .presence
            .send_in_room(info.room(), s2c::CLAN_TAGS, &body);
        if id != actor {
            shared
                .presence
                .send_to(&[id], s2c::CLAN, &mine_of(book, id, now));
        }
    }
}

fn mine_of(book: &Book, id: i64, now: u64) -> Vec<u8> {
    match book.clan_of(id) {
        Some(c) => mine_body(c, id),
        None => mine_none_body(book.wait_until(id, now), &book.applied(id, now)),
    }
}

/// Lệnh đã đọc của `c2s` 250.
enum Cmd {
    Mine,
    List(String, u16),
    Create(String, u8),
    Apply(u32),
    Cancel(u32),
    Applications,
    Approve(i64),
    Reject(i64),
    Invite(String),
    Answer(u32, bool),
    Members,
    Kick(i64),
    SetRole(i64, u8),
    Transfer(i64),
    Leave,
    Disband(String),
    CancelDisband,
    Notice(String),
    Admission(u8, u16),
    Donate(u32),
    Upgrade,
    Logs,
    Activity,
    /// Lệnh của phần chưa làm (2, 24–31).
    NotYet,
}

fn parse(payload: &[u8]) -> Option<Cmd> {
    let mut rd = Reader::new(payload);
    let id = |v: u64| v.min(i64::MAX as u64) as i64;
    let cmd = match rd.u8()? {
        0 => Cmd::Mine,
        1 => Cmd::List(rd.str()?, rd.u16()?),
        3 => Cmd::Create(rd.str()?, rd.u8()?),
        4 => Cmd::Apply(rd.u32()?),
        5 => Cmd::Cancel(rd.u32()?),
        6 => Cmd::Applications,
        7 => Cmd::Approve(id(rd.u64()?)),
        8 => Cmd::Reject(id(rd.u64()?)),
        9 => Cmd::Invite(rd.str()?),
        10 => Cmd::Answer(rd.u32()?, rd.u8()? != 0),
        11 => Cmd::Members,
        12 => Cmd::Kick(id(rd.u64()?)),
        13 => Cmd::SetRole(id(rd.u64()?), rd.u8()?),
        14 => Cmd::Transfer(id(rd.u64()?)),
        15 => Cmd::Leave,
        16 => Cmd::Disband(rd.str()?),
        17 => Cmd::CancelDisband,
        18 => Cmd::Notice(rd.str()?),
        19 => Cmd::Admission(rd.u8()?, rd.u16()?),
        20 => Cmd::Donate(rd.u32()?),
        21 => Cmd::Upgrade,
        22 => Cmd::Logs,
        23 => Cmd::Activity,
        // Chi tiết một sứ quân, Binh pháp, Quân nhu, Tiễu phỉ, 12 châu: trường của game gốc, bỏ qua.
        2 | 24..=31 => {
            rd.rest();
            Cmd::NotYet
        }
        _ => return None,
    };
    rd.done().then_some(cmd)
}

/// Gửi thêm gì cho người làm sau khi lệnh làm được (ngoài Notice và Mine).
#[derive(Clone, Copy, PartialEq, Eq)]
enum Then {
    /// Chỉ Mine.
    Mine,
    Applications,
    Members,
    ApplicationsMembers,
}

pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    payload: &[u8],
) -> SessionResult {
    let Some(me) = conn.character_id else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    let Some(cmd) = parse(payload) else {
        return bad_layout(w, "Clan").await;
    };
    let Some(info) = shared.presence.info(me) else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    let actor = Actor {
        id: me,
        name: info.name.clone(),
        level: info.level,
    };
    let now = (shared.clock)();
    let clans = &shared.clans;
    match cmd {
        Cmd::Mine => {
            let body = mine_of(&*clans.book.lock().await, me, now);
            send(w, s2c::CLAN, &body).await
        }
        Cmd::List(q, page) => {
            let body = list_body(&clans.book.lock().await.list(&q, page, me, now));
            send(w, s2c::CLAN, &body).await
        }
        Cmd::Applications => {
            let body = {
                let book = clans.book.lock().await;
                match book.clan_of(me) {
                    Some(c) if c.member(me).is_some_and(|m| m.role.can_review()) => {
                        Ok(applications_body(c))
                    }
                    Some(_) => Err(ClanError::NoRight),
                    None => Err(ClanError::NotInClan),
                }
            };
            match body {
                Ok(b) => send(w, s2c::CLAN, &b).await,
                Err(e) => notice_with(w, &e).await,
            }
        }
        Cmd::Members => {
            let body = {
                let book = clans.book.lock().await;
                book.clan_of(me)
                    .map(|c| members_body(c, |id| shared.presence.is_online(id)))
            };
            match body {
                Some(b) => send(w, s2c::CLAN, &b).await,
                None => notice_with(w, &ClanError::NotInClan).await,
            }
        }
        Cmd::Logs => {
            let body = clans.book.lock().await.clan_of(me).map(logs_body);
            match body {
                Some(b) => send(w, s2c::CLAN, &b).await,
                None => notice_with(w, &ClanError::NotInClan).await,
            }
        }
        Cmd::Activity => {
            let body = activity_body(&clans.book.lock().await.goals(me));
            send(w, s2c::CLAN, &body).await
        }
        Cmd::NotYet => notice_with(w, &ClanError::NotYet).await,
        Cmd::Invite(name) => invite(w, shared, &actor, &name, now).await,
        Cmd::Answer(clan, accept) => {
            let found = {
                let mut invites = clans.invites.lock().unwrap();
                match invites.get(&me) {
                    Some(i) if i.clan == clan => invites.remove(&me),
                    _ => None,
                }
            };
            let Some(inv) = found.filter(|i| i.until > now) else {
                return notice_with(w, &ClanError::NoInvite).await;
            };
            if !accept {
                if let Some(by) = shared.presence.find_by_name(&inv.inviter) {
                    let note = crate::text::tr(&ClanNotice::InviteDeclined {
                        name: actor.name.clone(),
                    });
                    shared.presence.send_to(
                        &[by.id],
                        s2c::NOTICE,
                        &crate::packets::quests::notice_body(&note),
                    );
                }
                return send(w, s2c::CLAN, &mine_of(&*clans.book.lock().await, me, now)).await;
            }
            let inviter = inv.inviter.clone();
            command(w, shared, conn, peer, Then::Mine, |b| {
                b.accept_invite(&actor, clan, &inviter, now)
            })
            .await
        }
        Cmd::Create(name, flag) => {
            command(w, shared, conn, peer, Then::Mine, |b| {
                b.create(&actor, &name, flag, now)
            })
            .await
        }
        Cmd::Apply(id) => {
            command(w, shared, conn, peer, Then::Mine, |b| {
                b.apply_to(&actor, id, now)
            })
            .await
        }
        Cmd::Cancel(id) => {
            command(w, shared, conn, peer, Then::Mine, |b| {
                b.cancel_application(me, id, now)
            })
            .await
        }
        Cmd::Approve(t) => {
            command(w, shared, conn, peer, Then::ApplicationsMembers, |b| {
                b.approve(me, t, now)
            })
            .await
        }
        Cmd::Reject(t) => {
            command(w, shared, conn, peer, Then::Applications, |b| {
                b.reject(me, t, now)
            })
            .await
        }
        Cmd::Kick(t) => command(w, shared, conn, peer, Then::Members, |b| b.kick(me, t, now)).await,
        Cmd::SetRole(t, role) => {
            let Some(role) = Role::from_id(role) else {
                return notice_with(w, &ClanError::BadRole).await;
            };
            command(w, shared, conn, peer, Then::Members, |b| {
                b.set_role(me, t, role, now)
            })
            .await
        }
        Cmd::Transfer(t) => {
            command(w, shared, conn, peer, Then::Members, |b| {
                b.transfer(me, t, now)
            })
            .await
        }
        Cmd::Leave => command(w, shared, conn, peer, Then::Mine, |b| b.leave(me, now)).await,
        Cmd::Disband(typed) => {
            command(w, shared, conn, peer, Then::Mine, |b| {
                b.disband(me, &typed, now)
            })
            .await
        }
        Cmd::CancelDisband => {
            command(w, shared, conn, peer, Then::Mine, |b| {
                b.cancel_disband(me, now)
            })
            .await
        }
        Cmd::Notice(text) => {
            command(w, shared, conn, peer, Then::Mine, |b| {
                b.set_notice(me, &text, now)
            })
            .await
        }
        Cmd::Admission(a, min) => {
            let Some(a) = Admission::from_id(a) else {
                return bad_layout(w, "Clan(admission)").await;
            };
            command(w, shared, conn, peer, Then::Mine, |b| {
                b.set_admission(me, a, min, now)
            })
            .await
        }
        Cmd::Donate(xu) => {
            command(w, shared, conn, peer, Then::Mine, |b| {
                b.donate(me, xu as u64, now)
            })
            .await
        }
        Cmd::Upgrade => command(w, shared, conn, peer, Then::Mine, |b| b.upgrade(me, now)).await,
    }
}

/// Một lệnh đổi sổ: luật (`f`), ghi database cùng tiền của người làm, đổi sổ, báo người khác; rồi Notice (hay
/// CharacterInfo kèm Notice khi có tiền) và các gói `then` cho người làm. Mine (`Then::Mine`) luôn gửi để client vẽ lại.
async fn command<W, F>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    then: Then,
    f: F,
) -> SessionResult
where
    W: AsyncWrite + Unpin,
    F: FnOnce(&Book) -> Result<Plan, GameError>,
{
    let me = conn.character_id.unwrap_or(0);
    let now = (shared.clock)();
    let mut extra: Vec<Vec<u8>> = Vec::new();
    let plan = {
        let mut book = shared.clans.book.lock().await;
        let plan = match f(&book) {
            Ok(p) => p,
            Err(e) => {
                drop(book);
                return notice_with(w, &e).await;
            }
        };
        let write = ClanWrite {
            charge: plan.charge.map(|c| (me, c)),
            save: plan.save.clone(),
            delete: plan.delete.clone(),
            waits: plan.waits.clone(),
            now,
        };
        match shared.store.clan_commit(write).await {
            Ok(Ok(())) => {}
            Ok(Err(e)) => {
                drop(book);
                return notice_with(w, &e).await;
            }
            Err(e) => {
                drop(book);
                tracing::error!("[{peer}] lỗi database (sứ quân): {e:?}");
                return fail_with(w, &CommonError::ServerError).await;
            }
        }
        book.apply(&plan);
        fan_out(shared, &book, &plan, me, now);
        let clan = book.clan_of(me);
        if matches!(then, Then::Applications | Then::ApplicationsMembers) {
            if let Some(c) = clan {
                extra.push(applications_body(c));
            }
        }
        if matches!(then, Then::Members | Then::ApplicationsMembers) {
            if let Some(c) = clan {
                extra.push(members_body(c, |id| shared.presence.is_online(id)));
            }
        }
        extra.push(mine_of(&book, me, now));
        plan
    };
    let note = plan.notice.clone().map(Notice::from);
    if plan.charge.is_some() {
        // Tiền đã trừ trong `clan_commit`: gửi lại CharacterInfo (và ghi lịch sử nguồn `clan`) kèm Notice.
        let empty: Vec<BagItem> = Vec::new();
        super::mail::refresh(w, shared, conn, peer, &empty, &empty, note).await?;
    } else if let Some(n) = &note {
        notice_with(w, n).await?;
    }
    for b in extra {
        send(w, s2c::CLAN, &b).await?;
    }
    Ok(())
}

/// Mời một người đang online vào sứ quân của mình.
async fn invite<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    actor: &Actor,
    name: &str,
    now: u64,
) -> SessionResult {
    let Some(target) = shared.presence.find_by_name(name.trim()) else {
        return notice_with(w, &ClanError::NotOnline).await;
    };
    let t = Actor {
        id: target.id,
        name: target.name.clone(),
        level: target.level,
    };
    let body = {
        let book = shared.clans.book.lock().await;
        match book.check_invite(actor.id, &t, now) {
            Ok(c) => {
                shared.clans.invites.lock().unwrap().insert(
                    t.id,
                    Invite {
                        clan: c.id,
                        inviter: actor.name.clone(),
                        until: now + INVITE_SECONDS as u64 * 1000,
                    },
                );
                invite_body(c, &actor.name, INVITE_SECONDS)
            }
            Err(e) => {
                drop(book);
                return notice_with(w, &e).await;
            }
        }
    };
    shared.presence.send_to(&[t.id], s2c::CLAN, &body);
    notice_with(w, &ClanNotice::Invited { name: t.name }).await
}
