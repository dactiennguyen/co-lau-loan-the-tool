//! Sứ quân (`docs/rules/clan.md`): lệnh `c2s` 250, thẻ trên đầu (`s2c` 251), kênh chat 3, Thanh thế từ trận thắng, việc nền
//! sang tuần và giải tán. Luật ở `game_core::clan`; sổ mọi sứ quân giữ trong bộ nhớ (`Clans`), mỗi lệnh ghi database
//! (`ClanStore::clan_commit`, qua `write::commit`) rồi mới đổi sổ, giữ khoá sổ suốt lúc ghi.
//!
//! Vào game và hết trận không bao giờ chờ khoá sổ (một lệnh sứ quân có thể đang giữ nó suốt lúc ghi database): những gì
//! cần **đọc** ở đó (mã sứ quân, thẻ trên đầu, có lượt Tiễu phỉ không, Binh pháp của trận thắng quái và Xu khóa nhặt được)
//! lấy ở bảng sổ chép sang sau mỗi lần đổi ([`bonus`], [`clan_id`], [`arrived`]); những gì phải **đổi** sổ (trận thắng, điểm
//! năng động, cấp và tên lúc vào game) xếp vào hàng việc cho một task làm đúng thứ tự (`queue.rs`).

use std::collections::HashMap;
use std::sync::Mutex;

use game_core::action::Notice;
use game_core::chat::Channel;
use game_core::clan::{
    camp, view_bonus, view_clan, view_tag, Actor, Admission, Book, ClanCore, ClanError, ClanNotice,
    Plan, RaidKind, Role, SharedView, TacticEffect, TacticView,
};
use game_core::npc_menu::{self, Action};
use game_storage::{ClanWrite, StoreError};

use crate::packets::clan::{
    applications_body, board_body, config_body, invite_body, kind, list_body, logs_body,
    members_body, mine_body, mine_none_body, open_logistics_body, supplies_body, tab, tactics_body,
    tags_body,
};
use crate::packets::players::chat_body;
use crate::prelude::*;

pub(crate) mod admin;
pub(crate) mod boss;
mod ops;
pub(crate) mod queue;
pub(crate) mod raid;
pub(crate) mod siege;
#[cfg(test)]
mod tests_rules;
#[cfg(test)]
mod tests_war_mail;
pub(crate) mod war;
pub(crate) mod write;
pub(crate) use ops::{activity, said};
use write::Wrote;

/// Việc nền: sang tuần, bỏ đơn hết hạn, giải tán tới giờ, ghi Thanh thế của trận thắng.
pub const SWEEP_EVERY: Duration = Duration::from_secs(60);

/// Lời mời đang chờ trả lời (chỉ trong bộ nhớ, `invite_seconds` của `[clan_core]`).
#[derive(Debug, Clone)]
struct Invite {
    clan: u32,
    inviter: String,
    until: u64,
}

pub(crate) struct Clans {
    book: tokio::sync::Mutex<Book>,
    /// Binh pháp theo nhân vật, sổ chép sang mỗi lần đổi: đọc không lấy khoá sổ ([`bonus`]).
    view: SharedView,
    /// Theo người được mời; mời lần mới thay lời mời cũ.
    invites: Mutex<HashMap<i64, Invite>>,
    /// Việc đổi sổ từ đường nóng (trận thắng, điểm năng động, vào game), làm lần lượt ngoài phiên (`queue.rs`).
    queue: queue::Queue,
}

impl Clans {
    /// Khoá sổ, sau khi mọi việc đã xếp hàng trước lúc gọi (`queue.rs`) vào sổ xong: lệnh, việc nền, quản trị luôn thấy
    /// trận vừa thắng. Giữ khoá suốt lúc ghi database được; đường vào game, hết trận không gọi hàm này.
    pub(crate) async fn lock(&self) -> tokio::sync::MutexGuard<'_, Book> {
        self.queue.settled().await;
        self.book.lock().await
    }

    /// Bảng sổ chép sang sau mỗi lần đổi (`game_core::clan::sync`): đọc không lấy khoá sổ.
    fn view(&self) -> std::sync::RwLockReadGuard<'_, TacticView> {
        match self.view.read() {
            Ok(v) => v,
            Err(poisoned) => poisoned.into_inner(),
        }
    }
}

impl Default for Clans {
    fn default() -> Self {
        let view = SharedView::default();
        let mut book = Book::default();
        book.share_view(view.clone());
        Clans {
            book: tokio::sync::Mutex::new(book),
            view,
            invites: Mutex::default(),
            queue: queue::Queue::default(),
        }
    }
}

/// Đặt luật chung `[clan_core]` của sổ (quản trị vừa lưu khoá `clan_core`).
pub(crate) async fn set_core(shared: &Shared, core: &ClanCore) {
    shared.clans.lock().await.set_core(core);
}

/// Nạp sổ từ database (`serve` gọi trước khi nhận kết nối).
pub(crate) async fn load(shared: &Shared) -> Result<(), StoreError> {
    let now = (shared.clock)();
    let (clans, waits) = shared.store.clan_load(now).await?;
    tracing::info!("Sứ quân: nạp {} sứ quân", clans.len());
    let mut book = Book::load(clans, waits);
    book.share_view(shared.clans.view.clone());
    book.set_core(&shared.cat().clan_core);
    // Mốc Uy danh lúc nạp: chưa ai online nên không gửi thẻ nào.
    book.renown_sync(&shared.cat().clan_camp);
    *shared.clans.lock().await = book;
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

/// Một lần quét: đọc lại sứ quân chưa rõ (`write::resync`), rồi việc nền; lỗi database thì để lần sau (sổ không đổi).
/// `true` khi không còn gì chưa ghi hay chưa rõ.
pub(crate) async fn sweep(shared: &Shared) -> bool {
    let mut book = shared.clans.lock().await;
    // Giờ lấy sau khi đã giữ khoá: chờ hàng việc, chờ khoá có thể qua 00:00 thứ Hai, mà việc trong hàng đã sang tuần mới
    // theo giờ lúc nó chạy. Giờ lấy trước lúc chờ sẽ cũ hơn sổ.
    let now = (shared.clock)();
    // Luật chung theo bản đang chạy (quản trị lưu `clan_core` thì đặt ngay, đây chỉ là chốt an toàn).
    book.set_core(&shared.cat().clan_core);
    if !write::resync(shared, &mut book, now).await {
        return false;
    }
    let plan = book.tick(now);
    if plan.is_empty() {
        return true;
    }
    let cw = ClanWrite {
        charge: None,
        save: plan.save.clone(),
        delete: plan.delete.clone(),
        waits: plan.waits.clone(),
        now,
    };
    match write::commit(shared, &mut book, &plan, "việc nền", now, || {
        shared.store.clan_commit(cw)
    })
    .await
    {
        Wrote::Done(_) => {
            fan_out(shared, &mut book, &plan, 0, now);
            true
        }
        Wrote::Refused(e) => {
            tracing::error!("Sứ quân: việc nền bị từ chối: {e:?}");
            false
        }
        Wrote::Failed { .. } => false,
    }
}

/// Lúc vào game: cấp, tên mới vào sổ (xếp hàng, không chờ khoá sổ); gửi Config (client xin Mine khi nhận) và lịch sử
/// kênh sứ quân.
pub(crate) async fn enter<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    c: &Character,
) -> SessionResult {
    let me = Actor {
        id: c.id,
        name: c.name.clone(),
        level: c.level,
    };
    queue::push(shared, queue::Job::Touch(me)).await;
    let cat = shared.cat();
    send(
        w,
        s2c::CLAN,
        &config_body(&cat.clan_core, &cat.clan_camp, cat.clan_war.map),
    )
    .await?;
    ops::history(w, shared, c.id).await
}

/// Nhân vật vừa đổi tên (docs/rules/profile.md): tên mới vào sổ sứ quân như lúc vào game (`Book::touch`, lần quét nền ghi bằng
/// `write::commit`), vào các đơn xin đang chờ, và vào sổ Tranh Bá đang giữ.
pub(crate) async fn renamed(shared: &Shared, c: &Character) {
    {
        let mut book = shared.clans.book.lock().await;
        book.touch(&Actor {
            id: c.id,
            name: c.name.clone(),
            level: c.level,
        });
        book.rename_applicant(c.id, &c.name);
    }
    war::renamed(shared, c.id, &c.name);
}

/// Khu khi vào bản đồ của `c`: ở Doanh Trại và ải Tiễu phỉ là khu của sứ quân mình (docs/rules/clan.md#doanh-trại), nơi
/// khác như thường.
pub(crate) async fn pick(shared: &Shared, c: &Character) -> presence::Pick {
    let cat = shared.cat();
    if cat.clan_war.is_map(c.map) {
        let clan = clan_id(shared, c.id).await;
        return presence::Pick::War(war::pick(shared, c.id, clan, false));
    }
    if !cat.clan_camp.is_camp(c.map) && !cat.clan_raid.is_raid(c.map) {
        return presence::Pick::Auto;
    }
    presence::Pick::Camp(clan_id(shared, c.id).await)
}

/// Còn khu cho `character` ở bản đồ `map`: bản đồ chia khu theo sứ quân (Doanh Trại, ải Tiễu phỉ) có giới hạn
/// `zones::ZONES` sứ quân cùng lúc; bản đồ khác luôn còn.
pub(crate) async fn room_for(shared: &Shared, character: i64, map: u16) -> bool {
    let cat = shared.cat();
    if !cat.clan_camp.is_camp(map) && !cat.clan_raid.is_raid(map) {
        return true;
    }
    let clan = clan_id(shared, character).await;
    shared.presence.camp_has_room(character, map, clan)
}

/// Hiện `c` ở bản đồ đang đứng, khu theo [`pick`]. Bản đồ chia khu theo sứ quân hết khu (người khác vào trước sau lần kiểm
/// [`room_for`]): vào khu thường như bản đồ khác, để kết nối không kẹt ở bản đồ cũ.
pub(crate) async fn join(
    shared: &Shared,
    conn: &mut Conn,
    c: &Character,
    look: game_core::items::Look,
    hp: presence::Hp,
) -> Vec<presence::PlayerInfo> {
    let zone = pick(shared, c).await;
    match presence::join(shared, conn, c, Some(look), Some(hp), zone) {
        Ok(others) => others,
        Err(e) => {
            tracing::warn!("{} vào M{}: {e:?}; vào khu thường", c.name, c.map);
            // Chiến trường Tranh Bá: khu ít người nhất còn chỗ cho sứ quân mình; hết chỗ thì vào tạm khu ít người
            // nhất rồi về chỗ rời ngay (`war::evict`).
            let auto = match zone {
                presence::Pick::War(w) => {
                    presence::Pick::War(presence::WarPick { force: true, ..w })
                }
                _ => presence::Pick::Auto,
            };
            let others =
                presence::join(shared, conn, c, Some(look), Some(hp), auto).unwrap_or_default();
            if let presence::Pick::War(w) = zone {
                // Khu vừa vào còn chỗ khi chọn lại với khu đó là khu cũ.
                let landed = presence::zone(conn);
                let again = presence::WarPick {
                    prev: Some(landed),
                    ..w
                };
                if shared.presence.war_room(c.id, c.map, &again) != Ok(landed) {
                    war::evict(shared, c.id);
                } else {
                    war::set_zone(shared, c.id, landed);
                }
            }
            others
        }
    }
}

/// Mã sứ quân của `character` (0 khi chưa ở sứ quân nào). Đọc bảng sổ chép sang (không lấy khoá sổ, nên không chờ lệnh
/// đang ghi database): thành viên chỉ đổi qua `Book::apply`, bảng chép lại ngay lúc đó.
pub(crate) async fn clan_id(shared: &Shared, character: i64) -> u32 {
    view_clan(&shared.clans.view(), character)
}

/// % thêm của Binh pháp `effect` cho `character` (Luyện binh: EXP trận thắng quái; Lương thảo: Xu khóa nhặt trên bản đồ).
/// Đọc bảng Binh pháp sổ chép sang (không lấy khoá sổ: mỗi trận thắng, mỗi lần nhặt chờ lệnh sứ quân đang ghi database);
/// kết quả luôn như `Book::bonus` (`game_core::clan::sync`).
pub(crate) fn bonus(shared: &Shared, character: i64, effect: TacticEffect) -> u32 {
    let cat = shared.cat();
    view_bonus(&shared.clans.view(), &cat.clan_camp, character, effect)
}

/// Dòng NPC của Doanh Trại (`npc_menu::Action`): vào, ra, mở Hậu cần ở thẻ Binh pháp / Quân nhu.
pub(crate) async fn npc<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    action: Action,
) -> SessionResult {
    conn.npc_menu = None;
    let Some(me) = conn.character_id else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    let member = clan_id(shared, me).await != 0;
    match action {
        // Người chưa có sứ quân: game gốc chưa đo [project đặt: Notice "Bạn chưa ở sứ quân nào"].
        Action::CampEnter
        | Action::CampTactics
        | Action::CampSupplies
        | Action::RaidStart
        | Action::WarlordStart
        | Action::RaidEnter
        | Action::SiegeEnter
            if !member =>
        {
            send(w, s2c::NPC_CLOSE, &[]).await?;
            notice_with(w, &ClanError::NotInClan).await
        }
        Action::RaidStart => raid::start(w, shared, me, peer, RaidKind::Bandits).await,
        Action::WarlordStart => raid::start(w, shared, me, peer, RaidKind::Warlord).await,
        Action::RaidEnter => raid::enter(w, shared, conn, peer, me).await,
        Action::SiegeEnter => siege::enter(w, shared, conn, peer, me).await,
        Action::SiegeLeave => siege::leave(w, shared, conn, peer).await,
        Action::CampEnter | Action::CampLeave => {
            let enter = action == Action::CampEnter;
            if enter && !room_for(shared, me, shared.cat().clan_camp.map).await {
                send(w, s2c::NPC_CLOSE, &[]).await?;
                return notice_with(w, &game_core::zones::ZonesError::CampFull).await;
            }
            let r = act(w, shared, conn, peer, |cat, p, out| {
                if enter {
                    camp::enter(cat, p, out)
                } else {
                    camp::leave(cat, p, out)
                }
            })
            .await?;
            if let Some((p, out)) = r {
                // Tắt hộp chờ của hộp thoại rồi sang bản đồ như qua cổng.
                send(w, s2c::NPC_CLOSE, &[]).await?;
                super::world::arrive(w, shared, conn, &p, &out).await?;
            }
            Ok(())
        }
        Action::CampTactics | Action::CampSupplies => {
            let t = if action == Action::CampTactics {
                tab::TACTICS
            } else {
                tab::SUPPLIES
            };
            send(w, s2c::NPC_CLOSE, &[]).await?;
            send(w, s2c::CLAN, &open_logistics_body(t)).await
        }
        _ => send(w, s2c::NPC_CLOSE, &[]).await,
    }
}

/// Sau Players (vào game, qua cổng, đổi khu): thẻ của mình và của người cùng khu cho mình; thẻ của mình cho người cùng khu.
pub(crate) async fn arrived<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    me: i64,
    others: &[presence::PlayerInfo],
) -> SessionResult {
    let cat = shared.cat();
    let camp = &cat.clan_camp;
    let (mine, list) = {
        // Bảng sổ chép sang (không lấy khoá sổ): vào game, qua cổng không chờ lệnh sứ quân đang ghi database.
        let view = shared.clans.view();
        let mine = view_tag(&view, camp, me);
        let mut list: Vec<_> = others
            .iter()
            .filter_map(|o| view_tag(&view, camp, o.id).map(|t| (o.id, Some(t))))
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

/// Một trận thắng quái (`fight::finish`): Thanh thế, mục tiêu tuần; việc nền ghi sau. Xếp hàng (`queue.rs`): gói kết quả
/// trận không chờ khoá sổ.
pub(crate) async fn battle_won(shared: &Shared, character: i64) {
    let at = (shared.clock)();
    queue::push(shared, queue::Job::BattleWon { character, at }).await;
}

/// [`battle_won`] dưới khoá sổ (task của hàng việc gọi); `at`: lúc trận thắng.
async fn battle_won_now(shared: &Shared, character: i64, at: u64) {
    let mut book = shared.clans.lock().await;
    if let Some((id, say)) = book.battle_won(character, at) {
        let plan = Plan {
            says: vec![(id, say)],
            ..Plan::default()
        };
        fan_out(shared, &mut book, &plan, character, at);
    }
}

/// Tab Sứ quân của Bảng xếp hạng (docs/rules/clan.md#bảng-xếp-hạng): top 100 sứ quân, dòng của mình là sứ quân của
/// `me` (mã dòng là mã sứ quân, giá trị là cấp, mốc là lúc đạt cấp).
pub(crate) async fn ranking(
    shared: &Shared,
    me: i64,
) -> (Vec<game_core::ranking::Row>, game_core::ranking::Mine) {
    let book = shared.clans.lock().await;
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

/// Tab "12 châu" của Bảng xếp hạng (docs/rules/clan.md#12-châu): mỗi châu một dòng theo thứ tự `[clan_siege]` [Đo RK1:
/// "Hồng Giang: chưa có chủ"]; châu có chủ: mã dòng là mã sứ quân, chữ "châu: sứ quân", mốc là lúc chiếm; giá trị là cấp map
/// của châu [project đặt]. Dòng của mình là châu đầu tiên sứ quân của `me` đang giữ.
pub(crate) async fn siege_ranking(
    shared: &Shared,
    me: i64,
) -> (Vec<game_core::ranking::Row>, game_core::ranking::Mine) {
    let cat = shared.cat();
    let book = shared.clans.lock().await;
    let my = book.clan_of(me).map(|c| c.id);
    let mut rows = Vec::new();
    let mut mine = game_core::ranking::Mine::default();
    for (d, holder) in book.siege_ranking(&cat) {
        let rank = rows.len() as u32 + 1;
        let Some(c) = holder else {
            let name = crate::text::tr(&game_core::clan::ClanLabel::SiegeRankEmpty {
                chau: d.name.clone(),
            });
            rows.push(game_core::ranking::Row {
                rank,
                id: 0,
                name,
                value: d.level as u32,
                at: 0,
            });
            continue;
        };
        let since = c
            .siege
            .holds
            .iter()
            .find(|h| h.chau == d.id)
            .map_or(0, |h| h.since);
        if Some(c.id) == my && mine.rank == 0 {
            mine = game_core::ranking::Mine {
                rank,
                value: d.level as u32,
                at: since,
            };
        }
        let name = crate::text::tr(&game_core::clan::ClanLabel::SiegeRankRow {
            chau: d.name.clone(),
            clan: c.name.clone(),
        });
        rows.push(game_core::ranking::Row {
            rank,
            id: c.id as i64,
            name,
            value: d.level as u32,
            at: since,
        });
    }
    (rows, mine)
}

/// Chat kênh 3: thành viên đang online của sứ quân người gửi (`presence::chat` đã làm sạch chữ, kiểm tần suất).
pub(crate) async fn mates(shared: &Shared, character: i64) -> Vec<i64> {
    shared.clans.lock().await.mates(character)
}

/// Sau khi sổ đổi: dòng chat hệ thống (cả vào lịch sử), thẻ mới cho người cùng khu, Mine cho người bị đổi đang online (trừ
/// `actor`, người làm nhận riêng), lịch sử kênh sứ quân cho người bị đổi (cả `actor`). Người bị đổi đang ở Doanh Trại hay
/// ải Tiễu phỉ mà không còn sứ quân (rời, bị trục xuất, giải tán) thì về chỗ rời trại (`raid::over`). Sứ quân vừa đổi Uy
/// danh (nghiên cứu, thiếu lương, trả lại duy trì): thẻ mới của mọi thành viên đang online cho người cùng khu.
fn fan_out(shared: &Shared, book: &mut Book, plan: &Plan, actor: i64, now: u64) {
    let cat = shared.cat();
    let camp = &cat.clan_camp;
    book.heard(&plan.says, now);
    for id in book.renown_sync(camp) {
        if plan.tags.contains(&id) {
            continue;
        }
        if let Some(info) = shared.presence.info(id) {
            let body = tags_body(&[(id, book.tag(camp, id))]);
            shared
                .presence
                .send_in_room(info.room(), s2c::CLAN_TAGS, &body);
        }
    }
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
        let body = tags_body(&[(id, book.tag(camp, id))]);
        shared
            .presence
            .send_in_room(info.room(), s2c::CLAN_TAGS, &body);
        shared
            .presence
            .send_to(&[id], s2c::CLAN_CHAT, &ops::history_body(book, id));
        if id != actor {
            shared
                .presence
                .send_to(&[id], s2c::CLAN, &mine_of(book, id, now));
        }
    }
    shared.presence.raid_over(&plan.tags);
}

fn mine_of(book: &Book, id: i64, now: u64) -> Vec<u8> {
    match book.clan_of(id) {
        Some(c) => mine_body(book.core(), c, id),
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
    Detail(u32),
    Tactics,
    Research(u8),
    Supplies,
    Buy(u32, u8),
    /// Lệnh 25 của game gốc (vào ải): chỉ vào qua NPC.
    RaidEnter,
    // ---- 12 châu (giao thức 13) ----
    /// Lệnh 30: khởi binh châu (0 = huỷ).
    SiegeDeclare(u8),
    /// Lệnh 31: bảng 12 châu.
    SiegeBoard,
    /// Lệnh của phần chưa làm (24).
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
        2 => Cmd::Detail(rd.u32()?),
        26 => Cmd::Tactics,
        27 => Cmd::Research(rd.u8()?),
        28 => Cmd::Supplies,
        29 => Cmd::Buy(rd.u32()?, rd.u8()?),
        25 => {
            rd.rest();
            Cmd::RaidEnter
        }
        30 => Cmd::SiegeDeclare(rd.u8()?),
        31 => Cmd::SiegeBoard,
        // Phỉ tướng: trường của game gốc, bỏ qua.
        24 => {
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
    /// Mine và thẻ Binh pháp (Nghiên cứu: loại 27).
    Tactics,
    /// Mine và bảng 12 châu (Khởi binh).
    Board,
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
            let body = mine_of(&*clans.lock().await, me, now);
            send(w, s2c::CLAN, &body).await
        }
        Cmd::List(q, page) => {
            let body = list_body(&clans.lock().await.list(&q, page, me, now));
            send(w, s2c::CLAN, &body).await
        }
        Cmd::Applications => {
            let body = {
                let book = clans.lock().await;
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
                let book = clans.lock().await;
                book.clan_of(me)
                    .map(|c| members_body(c, |id| shared.presence.is_online(id)))
            };
            match body {
                Some(b) => send(w, s2c::CLAN, &b).await,
                None => notice_with(w, &ClanError::NotInClan).await,
            }
        }
        Cmd::Logs => {
            let body = clans.lock().await.clan_of(me).map(logs_body);
            match body {
                Some(b) => send(w, s2c::CLAN, &b).await,
                None => notice_with(w, &ClanError::NotInClan).await,
            }
        }
        Cmd::Activity => {
            let body = raid::activity_of(&*clans.lock().await, &shared.cat(), me, now);
            send(w, s2c::CLAN, &body).await
        }
        // [Đo gói DP1: lệnh 25 khi chưa có lượt; khi đang có lượt CÒN MỞ, bản làm lại trả cùng câu].
        Cmd::RaidEnter => notice_with(w, &ClanError::RaidEnterViaCamp).await,
        Cmd::Detail(id) => ops::detail(w, shared, me, id, now).await,
        Cmd::Tactics => {
            let cat = shared.cat();
            let rows = clans.lock().await.tactics(&cat.clan_camp, me);
            match rows {
                Ok(r) => {
                    let body = tactics_body(kind::TACTICS, &r, &cat.clan_camp);
                    send(w, s2c::CLAN, &body).await
                }
                Err(e) => notice_with(w, &e).await,
            }
        }
        Cmd::Supplies => {
            let cat = shared.cat();
            let s = clans.lock().await.supplies(&cat.clan_camp, me, now);
            match s {
                Ok(s) => {
                    let body = supplies_body(kind::SUPPLIES, &s, &cat.clan_camp);
                    send(w, s2c::CLAN, &body).await
                }
                Err(e) => notice_with(w, &e).await,
            }
        }
        Cmd::Research(id) => {
            let cat = shared.cat();
            command(w, shared, conn, peer, Then::Tactics, |b| {
                b.research(&cat.clan_camp, me, id, now)
            })
            .await
        }
        Cmd::Buy(row, qty) => buy(w, shared, conn, peer, row, qty).await,
        Cmd::NotYet => notice_with(w, &ClanError::NotYet).await,
        Cmd::SiegeBoard => {
            let cat = shared.cat();
            let body = board_body(&clans.lock().await.siege_board(&cat, me, now), &cat);
            send(w, s2c::CLAN, &body).await
        }
        Cmd::SiegeDeclare(chau) => {
            let cat = shared.cat();
            command(w, shared, conn, peer, Then::Board, |b| {
                b.siege_declare(&cat, me, chau, now)
            })
            .await
        }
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
                // Tạo thân gói xong mới gửi: không giữ khoá sổ qua lúc ghi mạng.
                let body = mine_of(&*clans.lock().await, me, now);
                return send(w, s2c::CLAN, &body).await;
            }
            let inviter = inv.inviter.clone();
            command(w, shared, conn, peer, Then::Mine, |b| {
                b.accept_invite(&actor, clan, &inviter, now)
            })
            .await
        }
        Cmd::Create(name, flag) => {
            // Từ cấm (docs/rules/clan.md#lọc-từ-cấm): trước khi lấy mã, để mã không bỏ trống vô ích.
            if let Err(e) = shared.cat().clan_rules.check_name(&name) {
                return notice_with(w, &e).await;
            }
            let Some(id) = ops::new_id(w, shared, peer, &actor, &name, flag, now).await? else {
                return Ok(());
            };
            command(w, shared, conn, peer, Then::Mine, |b| {
                b.create(&actor, &name, flag, id, now)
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
            if let Err(e) = shared.cat().clan_rules.check_notice(&text) {
                return notice_with(w, &e).await;
            }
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
        let mut book = shared.clans.lock().await;
        let plan = match f(&book) {
            Ok(p) => p,
            Err(e) => {
                drop(book);
                return notice_with(w, &e).await;
            }
        };
        let cw = ClanWrite {
            charge: plan.charge.map(|c| (me, c)),
            save: plan.save.clone(),
            delete: plan.delete.clone(),
            waits: plan.waits.clone(),
            now,
        };
        match write::commit(shared, &mut book, &plan, "lệnh", now, || {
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
                tracing::error!("[{peer}] lỗi database (sứ quân)");
                return fail_with(w, &CommonError::ServerError).await;
            }
        }
        fan_out(shared, &mut book, &plan, me, now);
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
        if then == Then::Tactics {
            let cat = shared.cat();
            if let Ok(rows) = book.tactics(&cat.clan_camp, me) {
                extra.push(tactics_body(kind::RESEARCH, &rows, &cat.clan_camp));
            }
        }
        if then == Then::Board {
            let cat = shared.cat();
            extra.push(board_body(&book.siege_board(&cat, me, now), &cat));
        }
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

/// Mua ở Quân nhu: trừ quân công trong tài liệu sứ quân và cho món vào túi trong cùng một bước (`clan_commit_grant`),
/// rồi gửi thẻ Quân nhu (loại 29), túi và Notice.
async fn buy<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    row: u32,
    qty: u8,
) -> SessionResult {
    let me = conn.character_id.unwrap_or(0);
    let now = (shared.clock)();
    let cat = shared.cat();
    let (plan, bags, body) = {
        let mut book = shared.clans.lock().await;
        let (plan, grant) = match book.buy(&cat, me, row, qty, now) {
            Ok(x) => x,
            Err(e) => {
                drop(book);
                return notice_with(w, &e).await;
            }
        };
        // Phải đứng cạnh Hậu Cần Trại (như mở bảng Quân nhu): gói 29 gửi từ nơi khác không mua được. Kiểm sau luật của sổ
        // để lời báo của các lỗi kia như cũ.
        let near = conn.pos.ok_or(CommonError::NotInGame).and_then(|p| {
            npc_menu::reach(&cat, p.map, p.x, p.y, cat.clan_camp.logistics_npc).map(|_| ())
        });
        if let Err(e) = near {
            drop(book);
            return notice_with(w, &e).await;
        }
        let cw = ClanWrite {
            charge: None,
            save: plan.save.clone(),
            delete: plan.delete.clone(),
            waits: plan.waits.clone(),
            now,
        };
        let bags = match write::commit(shared, &mut book, &plan, "quân nhu", now, || {
            shared.store.clan_commit_grant(&cat, cw, me, vec![grant])
        })
        .await
        {
            Wrote::Done(bags) => bags,
            Wrote::Refused(e) => {
                drop(book);
                return notice_with(w, &e).await;
            }
            Wrote::Failed { .. } => {
                drop(book);
                tracing::error!("[{peer}] lỗi database (quân nhu)");
                return fail_with(w, &CommonError::ServerError).await;
            }
        };
        fan_out(shared, &mut book, &plan, me, now);
        let body = book
            .supplies(&cat.clan_camp, me, now)
            .ok()
            .map(|s| supplies_body(kind::BUY, &s, &cat.clan_camp));
        (plan, bags, body)
    };
    if let Some(b) = body {
        send(w, s2c::CLAN, &b).await?;
    }
    let note = plan.notice.clone().map(Notice::from);
    match bags {
        Some((before, after)) => {
            super::mail::refresh(w, shared, conn, peer, &before, &after, note).await
        }
        // Biết đã ghi nhờ đọc lại database: không có túi trước, gửi lại cả túi.
        None => super::mail::refresh_all(w, shared, conn, peer, note).await,
    }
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
        let book = shared.clans.lock().await;
        match book.check_invite(actor.id, &t, now) {
            Ok(c) => {
                let seconds = book.core().invite_seconds;
                shared.clans.invites.lock().unwrap().insert(
                    t.id,
                    Invite {
                        clan: c.id,
                        inviter: actor.name.clone(),
                        until: now + seconds as u64 * 1000,
                    },
                );
                invite_body(book.core(), c, &actor.name, seconds)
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
