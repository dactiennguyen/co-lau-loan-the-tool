//! Tiễu phỉ, Phỉ tướng (docs/rules/clan.md#tiễu-phỉ, #phỉ-tướng): khởi binh ở Quân Sư Trại, vào ải ở Tiên Phong Trại, trận
//! trong ải, việc nền hết giờ và đưa người về Doanh Trại. Luật ở `game_core::clan::raid`.

use game_core::clan::{
    camp, raid as rules, Book, ClanError, ClanNotice, Plan, RaidEnd, RaidEvent, RaidKind,
    RaidTicket,
};
use game_storage::ClanWrite;

use super::fan_out;
use super::write::{self, Wrote};
use crate::packets::clan::{activity_body, raid_body};
use crate::packets::quests::notice_body;
use crate::prelude::*;
use crate::session::RaidFight;
use crate::text::tr;

/// Việc nền: lượt hết giờ, đưa người về, mỗi `[clan_raid] check_secs` giây (đọc lại sau mỗi lần kiểm: quản trị sửa khoá
/// `clan_raid` thì có hiệu lực từ lần chờ sau).
pub(crate) async fn run(shared: Shared) {
    loop {
        tick(&shared).await;
        let secs = shared.cat().clan_raid.check_secs.max(1);
        tokio::time::sleep(Duration::from_secs(secs as u64)).await;
    }
}

/// Một lần kiểm: lượt hết giờ thì kết thúc (thưởng, báo), kết thúc đủ `return_secs` thì người ở ải về Doanh Trại; thư
/// thưởng còn chờ thì gửi.
pub(crate) async fn tick(shared: &Shared) {
    let cat = shared.cat();
    if !cat.clan_raid.enabled() {
        return;
    }
    let now = (shared.clock)();
    {
        let mut book = shared.clans.lock().await;
        let (events, says) = book.raid_tick(&cat, now);
        if events.is_empty() {
            drop(book);
            return pay(shared, now).await;
        }
        let plan = Plan {
            says,
            ..Plan::default()
        };
        fan_out(shared, &mut book, &plan, 0, now);
        let mut changed = Vec::new();
        let mut ends = Vec::new();
        for ev in events {
            match ev {
                RaidEvent::Ended(end) => {
                    changed.push(end.clan);
                    ends.push(end);
                }
                RaidEvent::Return { clan } => {
                    changed.push(clan);
                    let ids = members(&book, clan);
                    shared.presence.raid_over(&ids);
                }
            }
        }
        persist(shared, &mut book, &changed, now).await;
        for end in &ends {
            tell_end(shared, &book, end);
        }
    }
    pay(shared, now).await;
}

pub(super) fn members(book: &Book, clan: u32) -> Vec<i64> {
    book.clan(clan)
        .map(|c| c.members.iter().map(|m| m.id).collect())
        .unwrap_or_default()
}

/// Ghi ngay các sứ quân vừa đổi vì Tiễu phỉ (Thanh thế, quân lương, quân công, lượt, ải); lỗi thì để việc nền ghi sau.
/// `true` khi đã ghi.
async fn persist(shared: &Shared, book: &mut Book, ids: &[u32], now: u64) -> bool {
    let save: Vec<_> = ids
        .iter()
        .filter_map(|id| book.clan(*id).cloned())
        .collect();
    if save.is_empty() {
        return false;
    }
    let cw = ClanWrite {
        charge: None,
        save: save.clone(),
        delete: Vec::new(),
        waits: Vec::new(),
        now,
    };
    let plan = Plan {
        save,
        ..Plan::default()
    };
    match write::commit(shared, book, &plan, "Tiễu phỉ", now, || {
        shared.store.clan_commit(cw)
    })
    .await
    {
        Wrote::Done(_) => true,
        Wrote::Refused(e) => {
            tracing::error!("Tiễu phỉ: ghi sứ quân bị từ chối: {e:?}");
            false
        }
        Wrote::Failed { .. } => {
            tracing::error!("Tiễu phỉ: không ghi được sứ quân; việc nền ghi sau");
            false
        }
    }
}

/// Raid (loại 103) cho mọi thành viên đang online của sứ quân `clan`, mỗi người số trận của mình [Đo gói DP1: lúc khởi
/// binh, mỗi lần ai đó thách đấu hay hạ một con].
fn broadcast(shared: &Shared, book: &Book, clan: u32) {
    let cat = shared.cat();
    for id in members(book, clan) {
        let body = raid_body(book.raid_status(&cat, id).as_ref());
        shared.presence.send_to(&[id], s2c::CLAN, &body);
    }
}

/// Lượt vừa kết thúc: Raid không còn lượt cho cả sứ quân; người đang ở ải nhận "Lượt đánh phỉ đã kết thúc, sau 10 giây sẽ
/// về doanh trại" [Đo gói DP1].
fn tell_end(shared: &Shared, book: &Book, end: &RaidEnd) {
    let cat = shared.cat();
    let r = &cat.clan_raid;
    let ids = members(book, end.clan);
    shared.presence.send_to(&ids, s2c::CLAN, &raid_body(None));
    let over = notice_body(&tr(&ClanNotice::RaidOver {
        secs: r.return_secs,
    }));
    for id in ids {
        if shared.presence.info(id).is_some_and(|i| r.is_raid(i.map)) {
            shared.presence.send_to(&[id], s2c::NOTICE, &over);
        }
    }
}

/// Thư "Thưởng Tiễu phỉ" / "Thưởng Phỉ tướng" còn chờ (`RaidWeek::unpaid`; quân công đã cộng trong sổ, thư chỉ ghi lại)
/// [Đo gói DP2]: chỉ gửi khi sổ của sứ quân đã ghi (khởi động lại không mất quân công mà thư đã đi), mỗi thư một khoá
/// `clan-raid:…` / `clan-warlord:{sứ quân}:{lúc khởi binh}:{nhân vật}` nên gửi lại không thành hai thư; gửi được thì bỏ
/// khỏi danh sách.
async fn pay(shared: &Shared, now: u64) {
    let cat = shared.cat();
    let pending = shared.clans.lock().await.raid_unpaid();
    for (clan, name, mails) in pending {
        let saved = {
            let mut book = shared.clans.lock().await;
            persist(shared, &mut book, &[clan], now).await
        };
        if !saved {
            continue;
        }
        let mut paid = Vec::new();
        for m in mails {
            let mail =
                rules::mail_of(&cat, &name, &m, crate::text::translate()).with_key(m.key(clan));
            match shared.store.send_mail(m.character, mail, now).await {
                Ok(Some(sent)) => {
                    super::super::mail::push(shared, m.character, &sent);
                    paid.push(m);
                }
                // Đã có thư cùng khoá (lần trước gửi được mà chưa kịp bỏ khỏi danh sách).
                Ok(None) => paid.push(m),
                Err(e) => tracing::error!(
                    "Tiễu phỉ: không gửi được thư thưởng cho {}: {e:?}; lần kiểm sau gửi lại",
                    m.character
                ),
            }
        }
        shared.clans.lock().await.raid_paid(clan, &paid);
    }
}

/// Sứ quân của `character` đang có lượt đánh phỉ. Đọc bảng sổ chép sang (không lấy khoá sổ: vào game gọi hàm này).
pub(crate) async fn running(shared: &Shared, character: i64) -> bool {
    game_core::clan::view_raiding(&shared.clans.view(), character)
}

/// Dòng "Tiễu phỉ" / "Phỉ tướng" của Quân Sư Trại: khởi binh ngay, không hỏi lại [Đo gói DP1]. Người làm nhận Notice và
/// Activity; cả sứ quân nhận Raid và dòng kênh; người khác đang online nhận "X khởi binh Tiễu phỉ…" / "X khởi binh đánh Phỉ
/// tướng…" (lệnh 105 của game gốc).
pub(crate) async fn start<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    me: i64,
    peer: SocketAddr,
    kind: RaidKind,
) -> SessionResult {
    send(w, s2c::NPC_CLOSE, &[]).await?;
    let cat = shared.cat();
    let now = (shared.clock)();
    let (activity, notice) = {
        let mut book = shared.clans.lock().await;
        let started = match kind {
            RaidKind::Bandits => book.start_raid(&cat, me, now),
            RaidKind::Warlord => book.start_warlord(&cat, me, now),
        };
        let plan = match started {
            Ok(p) => p,
            Err(e) => {
                drop(book);
                return notice_with(w, &e).await;
            }
        };
        let cw = ClanWrite {
            charge: None,
            save: plan.save.clone(),
            delete: Vec::new(),
            waits: Vec::new(),
            now,
        };
        match write::commit(shared, &mut book, &plan, "khởi binh", now, || {
            shared.store.clan_commit(cw)
        })
        .await
        {
            Wrote::Done(_) => {}
            Wrote::Refused(e) => {
                drop(book);
                return notice_with(w, &e).await;
            }
            Wrote::Failed { .. } => {
                drop(book);
                tracing::error!("[{peer}] lỗi database (Tiễu phỉ)");
                return fail_with(w, &CommonError::ServerError).await;
            }
        }
        fan_out(shared, &mut book, &plan, me, now);
        let clan = book.clan_of(me).map_or(0, |c| c.id);
        broadcast(shared, &book, clan);
        let name = book
            .clan_of(me)
            .and_then(|c| c.member(me))
            .map(|m| m.name.clone())
            .unwrap_or_default();
        let called = match kind {
            RaidKind::Bandits => ClanNotice::RaidCalled { name },
            RaidKind::Warlord => ClanNotice::WarlordCalled { name },
        };
        let called = notice_body(&tr(&called));
        let others: Vec<i64> = members(&book, clan)
            .into_iter()
            .filter(|&id| id != me)
            .collect();
        shared.presence.send_to(&others, s2c::NOTICE, &called);
        // Tab Hoạt động của mọi người đang online đổi theo (lượt tuần còn lại, thẻ lượt).
        for &id in &others {
            shared
                .presence
                .send_to(&[id], s2c::CLAN, &activity_of(&book, &cat, id, now));
        }
        (activity_of(&book, &cat, me, now), plan.notice)
    };
    if let Some(n) = &notice {
        notice_with(w, n).await?;
    }
    send(w, s2c::CLAN, &activity).await
}

/// Activity (loại 23) của `me`: mục tiêu tuần, lượt Tiễu phỉ / Phỉ tướng còn, lượt đang diễn ra.
pub(super) fn activity_of(book: &Book, cat: &Catalog, me: i64, now: u64) -> Vec<u8> {
    activity_body(
        &book.goals(me),
        book.raid_turns(cat, me, now),
        book.raid_status(cat, me).as_ref(),
    )
}

/// Dòng "Vào ải" của Tiên Phong Trại: sứ quân có lượt đang đánh thì vào Sơn Trại, khu của sứ quân mình [Đo gói DP1].
pub(crate) async fn enter<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    me: i64,
) -> SessionResult {
    if !running(shared, me).await {
        send(w, s2c::NPC_CLOSE, &[]).await?;
        return notice_with(w, &ClanError::RaidNone).await;
    }
    if !super::room_for(shared, me, shared.cat().clan_raid.map).await {
        send(w, s2c::NPC_CLOSE, &[]).await?;
        return notice_with(w, &game_core::zones::ZonesError::CampFull).await;
    }
    let Some((p, out)) = act(w, shared, conn, peer, rules::enter).await? else {
        return Ok(());
    };
    send(w, s2c::NPC_CLOSE, &[]).await?;
    super::super::world::arrive(w, shared, conn, &p, &out).await?;
    let body = {
        let book = shared.clans.lock().await;
        raid_body(book.raid_status(&shared.cat(), me).as_ref())
    };
    send(w, s2c::CLAN, &body).await
}

/// Thách đấu quái trong ải (`fight::challenge`): tính trận và ghi ngay (khởi động lại server không cho đánh quá
/// `battles` trận), báo cả sứ quân; trả quái mang cấp người đánh kèm vé của trận và % Trận pháp. Không ghi được thì không
/// mở trận.
pub(crate) async fn fight(
    shared: &Shared,
    p: &Player,
    mob: u32,
    peer: SocketAddr,
) -> Result<(RaidFight, u32), GameError> {
    let cat = shared.cat();
    let now = (shared.clock)();
    let me = p.character.id;
    let mut book = shared.clans.lock().await;
    let c = book.raid_fight(&cat, me, mob, p.character.level, now)?;
    let cw = ClanWrite {
        charge: None,
        save: c.plan.save.clone(),
        delete: Vec::new(),
        waits: Vec::new(),
        now,
    };
    match write::commit(
        shared,
        &mut book,
        &c.plan,
        "thách đấu Tiễu phỉ",
        now,
        || shared.store.clan_commit(cw),
    )
    .await
    {
        Wrote::Done(_) => {}
        Wrote::Refused(e) => return Err(e),
        Wrote::Failed { .. } => {
            tracing::error!("[{peer}] lỗi database (thách đấu Tiễu phỉ)");
            return Err(CommonError::ServerError.into());
        }
    }
    let power = book.raid_power(&cat, me);
    if let Some(clan) = book.clan_of(me) {
        broadcast(shared, &book, clan.id);
    }
    Ok((
        RaidFight {
            mob: c.mob,
            ticket: crate::session::ClanTicket::Raid(c.ticket),
        },
        power,
    ))
}

/// Một trận thắng trong ải (`fight::finish`) thách đấu bằng `ticket`: trừ một con của ải, dòng kênh, Raid cho cả sứ quân;
/// phá ải thì ghi ngay; hạ Thủ lĩnh thì lượt kết thúc ngay. Trận của ải hay lượt khác không trừ gì (chỉ có EXP). Xếp
/// hàng (`queue.rs`): gói kết quả trận không chờ khoá sổ hay lần ghi phá ải.
pub(crate) async fn won(shared: &Shared, character: i64, ticket: RaidTicket) {
    let job = super::queue::Job::RaidWon {
        character,
        ticket,
        at: (shared.clock)(),
    };
    super::queue::push(shared, job).await;
}

/// [`won`] dưới khoá sổ (task của hàng việc gọi); `at`: lúc trận thắng. Việc của hàng chỉ gồm phần đổi sổ và lần ghi sổ
/// (phá ải, lượt kết thúc). Thư thưởng của lượt vừa kết thúc gửi ở một việc riêng ([`pay_later`]): mọi người khoá sổ
/// qua `Clans::lock` chờ hàng việc, không được chờ thêm từng lá thư.
pub(super) async fn won_now(shared: &Shared, character: i64, ticket: RaidTicket, at: u64) {
    let cat = shared.cat();
    {
        let mut book = shared.clans.lock().await;
        let Some(win) = book.raid_won(&cat, character, ticket, at) else {
            return;
        };
        let plan = Plan {
            says: win.says.iter().map(|s| (win.clan, s.clone())).collect(),
            ..Plan::default()
        };
        fan_out(shared, &mut book, &plan, character, at);
        broadcast(shared, &book, win.clan);
        if win.broke || win.end.is_some() {
            let now = (shared.clock)();
            persist(shared, &mut book, &[win.clan], now).await;
        }
        let Some(end) = win.end else {
            return;
        };
        tell_end(shared, &book, &end);
    }
    pay_later(shared);
}

/// Gửi thư thưởng còn chờ ([`pay`]) ở task riêng, ngoài task của hàng việc. Là việc `Shared::spawn_job`: lúc dừng server
/// `serve` chờ nó xong. Chạy cùng lúc với lần kiểm của [`tick`] cũng không thành hai thư (khoá của từng thư).
fn pay_later(shared: &Shared) {
    let later = shared.clone();
    shared.spawn_job(async move {
        let now = (later.clock)();
        pay(&later, now).await;
    });
}

/// Chỗ đứng theo sứ quân (`presence::Event::RaidOver`: lượt kết thúc đủ `return_secs`, hay sứ quân của người này đổi:
/// rời, bị trục xuất, giải tán). Ở ải Tiễu phỉ: sứ quân còn lượt (đang đánh hay đang chờ về) thì ở lại, không còn lượt thì
/// về Doanh Trại [Đo gói DP1: `s2c/13` "M26"], không còn sứ quân thì về chỗ rời trại. Ở Doanh Trại mà không còn sứ
/// quân: về chỗ rời trại [project đặt]. Đang trong trận thì chờ trận xong (`Conn::raid_back`, vòng chính gọi lại).
pub(crate) async fn over<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    if conn.in_battle() {
        conn.raid_back = true;
        return Ok(());
    }
    conn.raid_back = false;
    let (Some(me), Some(here)) = (conn.character_id, conn.pos.map(|p| p.map)) else {
        return Ok(());
    };
    // Chiến trường Tranh Bá (docs/rules/clan.md#tranh-bá-sứ-quân): hết buổi, rời sứ quân, thua trận Tàn Sát.
    if super::war::over(w, shared, conn, peer, me, here).await? {
        return Ok(());
    }
    // Khu Công thành của 12 châu (docs/rules/clan.md#12-châu).
    if super::siege::over(w, shared, conn, peer, me, here).await? {
        return Ok(());
    }
    let cat = shared.cat();
    let (in_raid, in_camp) = (cat.clan_raid.is_raid(here), cat.clan_camp.is_camp(here));
    if !in_raid && !in_camp {
        return Ok(());
    }
    let place = {
        let book = shared.clans.lock().await;
        book.clan_of(me).map(|c| c.raid.current.is_some())
    };
    let camp_room = super::room_for(shared, me, cat.clan_camp.map).await;
    let go: fn(&Catalog, &mut Player, &mut Outcome) -> Result<(), GameError> = match place {
        None => camp::leave,
        // Doanh Trại hết khu: về chỗ rời trại.
        Some(false) if in_raid && camp_room => rules::back,
        Some(false) if in_raid => camp::leave,
        Some(_) => return Ok(()),
    };
    if let Some((p, out)) = act(w, shared, conn, peer, go).await? {
        super::super::world::arrive(w, shared, conn, &p, &out).await?;
    }
    Ok(())
}
