//! 12 châu (docs/rules/clan.md#12-châu): vào / rời khu Công thành ở NPC châu, trận với quái thủ thành, việc nền (báo bắt
//! đầu, chốt châu lúc hết giờ, thuế châu và quà Chủ soái mỗi tuần). Luật ở `game_core::clan::siege`.

use game_core::clan::{siege as rules, ClanError, ClanNotice, SiegeMail, SiegeTicket};
use game_core::data::Catalog;
use game_core::zones;
use game_storage::ClanWrite;

use super::fan_out;
use super::raid::members;
use super::write::{self, Wrote};
use crate::packets::quests::notice_body;
use crate::prelude::*;
use crate::session::{ClanTicket, RaidFight};
use crate::text::tr;

/// Việc nền mỗi `[clan_siege] check_secs` giây (đọc lại sau mỗi lần kiểm: quản trị sửa khoá `clan_siege` thì có hiệu
/// lực từ lần chờ sau).
pub(crate) async fn run(shared: Shared) {
    loop {
        tick(&shared).await;
        let secs = shared.cat().clan_siege.check_secs.max(1);
        tokio::time::sleep(Duration::from_secs(secs as u64)).await;
    }
}

/// Một lần kiểm: dòng kênh "Công thành … đã bắt đầu", chốt tuần đã hết giờ (người còn ở khu Công thành về khu thường), thuế
/// châu. Tính trên sổ (`Book::siege_tick` không đổi sổ), ghi qua `write::commit` rồi mới đổi sổ và báo; ghi lỗi (chưa ghi,
/// chưa rõ) thì sổ không đổi, lần kiểm sau tính lại từ sổ (dấu đã chốt / đã thu thuế nằm cùng tài liệu nên không trả hai
/// lần). Rồi gửi thư quà Chủ soái còn chờ.
pub(crate) async fn tick(shared: &Shared) {
    let cat = shared.cat();
    let now = (shared.clock)();
    if !cat.clan_siege.enabled() {
        // Tắt 12 châu: không chốt, không thu thuế, nhưng thư quà đã thu thuế xong vẫn gửi.
        pay(shared, now).await;
        return;
    }
    {
        let mut book = shared.clans.lock().await;
        let t = book.siege_tick(&cat, now);
        if !t.plan.save.is_empty() {
            let cw = ClanWrite {
                charge: None,
                save: t.plan.save.clone(),
                delete: Vec::new(),
                waits: Vec::new(),
                now,
            };
            match write::commit(shared, &mut book, &t.plan, "12 châu", now, || {
                shared.store.clan_commit(cw)
            })
            .await
            {
                Wrote::Done(_) => {
                    fan_out(shared, &mut book, &t.plan, 0, now);
                    if t.ended {
                        // Sứ quân vừa chốt: người còn ở khu Công thành kiểm lại chỗ đứng (`over`).
                        for c in &t.plan.save {
                            shared.presence.raid_over(&members(&book, c.id));
                        }
                    }
                }
                Wrote::Refused(e) => {
                    tracing::warn!("12 châu: chưa ghi được ({e:?}); lần kiểm sau tính lại")
                }
                Wrote::Failed { unsure } => tracing::error!(
                    "12 châu: lỗi database lúc ghi (chưa rõ: {unsure}); lần kiểm sau tính lại"
                ),
            }
        }
    }
    pay(shared, now).await;
}

/// Thư "Thưởng giữ châu" còn chờ: chỉ có trong sổ sau khi lần ghi thuế đã xong (`tick`), mỗi thư một khoá
/// `clan-siege:{sứ quân}:{tuần}:{châu}:{nhân vật}` nên gửi lại (bỏ khỏi danh sách chưa kịp ghi) không thành hai thư; gửi được
/// thì bỏ khỏi danh sách (việc nền ghi sau).
async fn pay(shared: &Shared, now: u64) {
    let cat = shared.cat();
    let pending = shared.clans.lock().await.siege_unpaid();
    for (clan, name, mails) in pending {
        let paid = send_mails(shared, &cat, clan, &name, mails, now, false).await;
        shared.clans.lock().await.siege_paid(clan, &paid);
    }
}

/// Thư quà giữ châu còn chờ của các sứ quân vừa giải tán xong (đã xoá khỏi database và sổ): gửi một lần; không gửi được thì
/// ghi lỗi đủ người nhận, châu, tuần để quản trị gửi tay (không còn sứ quân để thử lại).
pub(crate) async fn pay_gone(shared: &Shared, gone: Vec<(u32, String, Vec<SiegeMail>)>, now: u64) {
    let cat = shared.cat();
    for (clan, name, mails) in gone {
        send_mails(shared, &cat, clan, &name, mails, now, true).await;
    }
}

/// Gửi các thư `mails` của sứ quân `clan`; trả các thư đã gửi (hay đã có từ trước, cùng khoá).
async fn send_mails(
    shared: &Shared,
    cat: &Catalog,
    clan: u32,
    name: &str,
    mails: Vec<SiegeMail>,
    now: u64,
    last: bool,
) -> Vec<SiegeMail> {
    let mut paid = Vec::new();
    for m in mails {
        let mail =
            rules::reward_mail(cat, name, &m, crate::text::translate()).with_key(m.key(clan));
        match shared.store.send_mail(m.character, mail, now).await {
            Ok(Some(sent)) => {
                super::super::mail::push(shared, m.character, &sent);
                paid.push(m);
            }
            Ok(None) => paid.push(m),
            Err(e) if last => tracing::error!(
                "12 châu: MẤT thư thưởng giữ châu (sứ quân {clan} đã giải tán): nhân vật {}, châu {}, tuần {}, \
                 quân lương {} Xu, Thanh thế {}: {e:?}; quản trị gửi tay",
                m.character,
                m.chau,
                m.week,
                m.xu,
                m.prestige
            ),
            Err(e) => tracing::error!(
                "12 châu: không gửi được thư thưởng cho {}: {e:?}; lần kiểm sau gửi lại",
                m.character
            ),
        }
    }
    paid
}

/// Quyền lợi giữ châu của `character` lúc này (Xu khóa nhặt được, đá rơi), đọc bảng không khoá như `clan::bonus`.
pub(crate) fn perks(shared: &Shared, character: i64) -> game_core::clan::SiegePerks {
    let cat = shared.cat();
    let now = (shared.clock)();
    let view = match shared.clans.view.read() {
        Ok(v) => v,
        Err(poisoned) => poisoned.into_inner(),
    };
    rules::view_perks(&view, &cat.clan_siege, character, now)
}

/// Dòng "Vào Công thành" của NPC châu: sứ quân đã khởi binh châu này và đang trong giờ thì vào khu Công thành của sứ quân
/// mình ở bản đồ này.
pub(crate) async fn enter<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    me: i64,
) -> SessionResult {
    send(w, s2c::NPC_CLOSE, &[]).await?;
    let Some(map) = conn.pos.map(|p| p.map) else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    let cat = shared.cat();
    let now = (shared.clock)();
    let room = shared.clans.lock().await.siege_room(&cat, me, map, now);
    let clan = match room {
        Ok(c) => c,
        Err(e) => return notice_with(w, &e).await,
    };
    let chau = cat
        .clan_siege
        .chau_of_map(map)
        .map(|c| c.name.clone())
        .unwrap_or_default();
    if zones::is_siege_zone(presence::zone(conn)) {
        return notice_with(w, &ClanNotice::SiegeEntered { chau }).await;
    }
    if super::super::zones::rejoin(w, shared, conn, peer, presence::Pick::Siege(clan)).await? {
        notice_with(w, &ClanNotice::SiegeEntered { chau }).await?;
    }
    Ok(())
}

/// Dòng "Rời Công thành" của NPC châu: về khu thường đầu còn chỗ của bản đồ này.
pub(crate) async fn leave<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    send(w, s2c::NPC_CLOSE, &[]).await?;
    if !zones::is_siege_zone(presence::zone(conn)) {
        return notice_with(w, &ClanError::SiegeNotInside).await;
    }
    if super::super::zones::rejoin(w, shared, conn, peer, presence::Pick::Auto).await? {
        notice_with(w, &ClanNotice::SiegeLeft).await?;
    }
    Ok(())
}

/// Thách đấu quái thủ thành (`fight::challenge`) ở khu `zone`: chỉ ở khu Công thành, sứ quân đã khởi binh châu này, đang
/// trong giờ; quái mang cấp map của châu, kèm vé.
pub(crate) async fn fight(
    shared: &Shared,
    p: &Player,
    zone: u8,
    mob: u32,
) -> Result<RaidFight, GameError> {
    if !zones::is_siege_zone(zone) {
        return Err(ClanError::SiegeNotInside.into());
    }
    let cat = shared.cat();
    let now = (shared.clock)();
    let c =
        shared
            .clans
            .lock()
            .await
            .siege_fight(&cat, p.character.id, p.character.map, mob, now)?;
    Ok(RaidFight {
        mob: c.mob,
        ticket: ClanTicket::Siege(c.ticket),
    })
}

/// Một trận thắng quái thủ thành (`fight::finish`): cộng điểm (việc nền ghi), báo người đánh điểm của trận, của sứ quân,
/// của mình. Trận không tính (hết giờ, đổi châu, rời sứ quân) thì không báo gì. Xếp hàng (`queue.rs`): gói kết quả trận
/// không chờ khoá sổ.
pub(crate) async fn won(shared: &Shared, character: i64, ticket: SiegeTicket) {
    let job = super::queue::Job::SiegeWon {
        character,
        ticket,
        at: (shared.clock)(),
    };
    super::queue::push(shared, job).await;
}

/// [`won`] dưới khoá sổ (task của hàng việc gọi). `at`: lúc trận thắng; hạn "trước giờ kết thúc Công thành" và mốc "đạt
/// điểm trước" tính theo giờ đó, không theo lúc task làm tới việc này.
pub(super) async fn won_now(shared: &Shared, character: i64, ticket: SiegeTicket, at: u64) {
    let cat = shared.cat();
    let win = shared
        .clans
        .lock()
        .await
        .siege_won(&cat, character, ticket, at);
    if let Some(win) = win {
        let note = ClanNotice::SiegeScored {
            points: win.points,
            total: win.total,
            mine: win.mine,
        };
        shared
            .presence
            .send_to(&[character], s2c::NOTICE, &notice_body(&tr(&note)));
    }
}

/// Chỗ đứng theo sứ quân (`raid::over`): ở khu Công thành mà không còn ở lại được (hết giờ, sứ quân huỷ / đổi châu, rời
/// sứ quân) thì về khu thường của bản đồ này. `true` khi đã xử lý (đang ở khu Công thành).
pub(crate) async fn over<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    me: i64,
    map: u16,
) -> SessionResult<bool> {
    if !zones::is_siege_zone(presence::zone(conn)) {
        return Ok(false);
    }
    let cat = shared.cat();
    let now = (shared.clock)();
    let stay = shared.clans.lock().await.siege_may_stay(&cat, me, map, now);
    if !stay && super::super::zones::rejoin(w, shared, conn, peer, presence::Pick::Auto).await? {
        notice_with(w, &ClanNotice::SiegeOver).await?;
    }
    Ok(true)
}
