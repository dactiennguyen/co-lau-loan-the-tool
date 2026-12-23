//! Tranh Bá Sứ Quân (docs/rules/clan.md#tranh-bá-sứ-quân): vào / rời chiến trường ở NPC, chia khu, Đại Thú Vương cộng sát
//! thương theo sứ quân, Tàn Sát (Khiêu chiến mở trận ngay), việc nền (câu báo theo giờ, ghi sổ, chốt hai bảng, đưa người về,
//! thư quà). Luật ở `game_core::clan::war`.
//!
//! Sổ của buổi đang chạy (`WarBook`) nằm trong `State` (khoá thường, không `.await` dưới khoá); ghi database ở việc nền mỗi
//! `flush_secs` giây và ngay sau mỗi trận Tàn Sát, nên khởi động lại giữa buổi chỉ mất phần sát thương boss chưa ghi.

use std::collections::{BTreeMap, HashMap, HashSet};
use std::sync::atomic::AtomicUsize;
use std::sync::{Mutex, MutexGuard};

use game_core::arena::ranked::week_of;
use game_core::clan::war::{
    self as rules, Board, BoardRow, ClanTag, ClanWarError, ClanWarLabel, ClanWarNotice, ClanWarSay,
    NoPoints, WarBook, WarEnd, WarPhase, WarResult, WarRules,
};
use game_core::events::{self as game_events, GameEvent};
use game_core::rng::Rng;
use game_core::zones;
use game_storage::ClanWrite;

use super::write::{self, Wrote};
use crate::packets::clan_war::{board_body, clock_body, state_body, BoardView, StateView};
use crate::packets::players::chat_body;
use crate::packets::quests::notice_body;
use crate::prelude::*;
use crate::presence::{WarPick, WAR_ZONES};
use crate::text::tr;

/// Giao thức đầu tiên biết gói Tranh Bá; client cũ hơn không vào chiến trường được.
pub(crate) const PROTOCOL: u16 = 18;

/// Câu báo theo giờ chỉ nói trong chừng này sau mốc (server khởi động lại muộn thì không nói câu đã qua).
const SAY_WINDOW_MS: u64 = 60_000;

/// Số sứ quân đầu bảng đọc trong câu báo kết quả.
const SAY_TOP: usize = 3;

/// Số tuần còn thư quà chưa gửi xong đọc mỗi đợt (cũ trước); gửi hết đợt này thì đọc đợt kế.
const OWED_WEEKS: usize = 16;

/// Trạng thái Tranh Bá của server (`Shared::clan_war`).
#[derive(Default)]
pub(crate) struct War {
    state: Mutex<State>,
    /// Một việc đọc / ghi sổ với database mỗi lúc (nạp sổ, ghi phần đổi, chốt).
    io: tokio::sync::Mutex<()>,
    /// Số trận Tàn Sát đang đánh (`handlers::arena`): chốt chờ các trận này xong (tối đa `settle_grace_secs`).
    pub(crate) duels: AtomicUsize,
}

#[derive(Default)]
struct State {
    /// Sổ của buổi đang chạy (hay vừa hết, chưa chốt).
    book: Option<WarBook>,
    /// Kết quả đã chốt mới nhất (BXH tab Tranh Bá, ClanWarBoard sau buổi).
    last: Option<WarResult>,
    last_loaded: bool,
    /// Tuần đã xong (đã chốt, hay không ai tham gia): không nạp sổ tuần đó nữa.
    done_week: Option<i64>,
    /// Sứ quân của người đã vào chiến trường (lúc vào): sát thương, điểm cộng cho sứ quân này.
    tags: HashMap<i64, ClanTag>,
    /// Miễn PK tới lúc (ms).
    protect: HashMap<i64, u64>,
    /// Người vừa thua chờ về chỗ xuất phát (`over`).
    respawn: HashSet<i64>,
    /// Người ở chiến trường lần kiểm trước: khu, sứ quân.
    inside: HashMap<i64, (u8, u32)>,
    /// Chỗ đang giữ cho người vừa rời: khu, sứ quân, lúc rời (ms).
    held: HashMap<i64, (u8, u32, u64)>,
    /// Câu báo theo giờ đã nói: (tuần, bước).
    said: HashSet<(i64, u8)>,
    flushed_at: u64,
    /// Tài khoản (tên đăng nhập) đã vào game từ cùng máy với người này trong `same_device_days` ngày, đọc lúc vào chiến trường.
    mates: HashMap<i64, HashSet<String>>,
    /// Người phải về chỗ rời ở lần `over` tới (vào chiến trường lúc mọi khu đã đầy).
    evict: HashSet<i64>,
    /// Các tuần có sổ mà chưa chốt (đọc một lần sau khi khởi động), cũ trước.
    open_weeks: Option<Vec<i64>>,
    /// Người của sổ đang giữ đã xét quân công tham gia (`grant_merit`): không xét lại mỗi lần kiểm.
    merited: HashSet<i64>,
    /// Kết quả đã chốt còn thư quà chưa gửi xong, cũ trước: mọi tuần chưa có dấu `mailed` lúc khởi động và tuần vừa chốt
    /// (`send_mails`). Thư lỗi ở lại `pending` của tuần đó cho lần kiểm sau.
    owed: Vec<WarResult>,
    /// Các tuần chưa có dấu `mailed` mà chưa đọc được kết quả (`None`: chưa hỏi database từ lúc khởi động; tuần có cột
    /// không đọc được nằm lại đây, lần kiểm sau đọc lại).
    owed_weeks: Option<Vec<i64>>,
    /// Đợt `owed_weeks` vừa đọc đầy `OWED_WEEKS`: gửi hết thì hỏi database đợt kế.
    owed_more: bool,
    /// Lỗi đã ghi log theo việc ([`complain`]): câu gần nhất và số lần đã ghi; cùng một lỗi không ghi lại mỗi lần kiểm.
    complained: HashMap<String, (String, u32)>,
}

/// Sổ của một tuần có dùng được không ([`ensure_book`]).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
enum BookState {
    Ready,
    /// Đang giữ sổ của tuần khác chưa chốt.
    Other,
    /// Tuần này đã chốt: không mở lại.
    Settled,
}

/// Giữ số trận Tàn Sát đang đánh tới khi điểm của trận đã ghi vào sổ (`arena::finish`): chốt không chen vào giữa.
pub(crate) struct DuelHold(Arc<War>);

impl Drop for DuelHold {
    fn drop(&mut self) {
        self.0.duels.fetch_sub(1, Ordering::Relaxed);
    }
}

/// Bắt đầu giữ (`DuelHold`).
pub(crate) fn hold(shared: &Shared) -> DuelHold {
    shared.clan_war.duels.fetch_add(1, Ordering::Relaxed);
    DuelHold(shared.clan_war.clone())
}

/// Nhân vật vừa đổi tên (docs/rules/profile.md): sổ buổi đang giữ mang tên mới.
pub(crate) fn renamed(shared: &Shared, id: i64, name: &str) {
    if let Some(b) = shared.clan_war.state().book.as_mut() {
        b.rename(id, name);
    }
}

impl War {
    fn state(&self) -> MutexGuard<'_, State> {
        self.state.lock().unwrap_or_else(|e| e.into_inner())
    }

    fn running_duels(&self) -> usize {
        self.duels.load(Ordering::Relaxed)
    }
}

fn roll(shared: &Shared, salt: u64) -> u64 {
    match shared.seed {
        Some(s) => Rng::new(s ^ salt).next_u64(),
        None => Rng::from_os().next_u64(),
    }
}

/// Chỗ xuất phát bốc ngẫu nhiên.
fn spot(shared: &Shared, r: &WarRules, salt: u64) -> (u16, u16) {
    if r.spots.is_empty() {
        return (r.leave_x, r.leave_y);
    }
    let [x, y] = r.spots[(roll(shared, salt) % r.spots.len() as u64) as usize];
    (x, y)
}

/// Ghi lỗi `message` của việc `key` một lần: lần kiểm sau gặp đúng lỗi đó thì không ghi lại (cột JSON hỏng lỗi mãi tới
/// khi sửa tay, việc nền chạy mỗi `check_secs` giây). Lỗi khác đi thì ghi lại.
fn complain(shared: &Shared, key: &str, message: String) {
    let mut st = shared.clan_war.state();
    let logged = st.complained.get(key).map_or(0, |c| c.1);
    if st.complained.get(key).is_none_or(|c| c.0 != message) {
        tracing::error!("{message}");
        st.complained
            .insert(key.to_string(), (message, logged.saturating_add(1)));
    }
}

/// Số lần lỗi của việc `key` đã ghi log từ lần chạy được gần nhất (test).
#[cfg(test)]
pub(super) fn complaints(shared: &Shared, key: &str) -> u32 {
    let st = shared.clan_war.state();
    st.complained.get(key).map_or(0, |c| c.1)
}

/// Việc `key` đã chạy được: lỗi sau này ghi lại từ đầu.
fn calm(shared: &Shared, key: &str) {
    shared.clan_war.state().complained.remove(key);
}

fn send_notice<M: Msg>(shared: &Shared, id: i64, m: &M) {
    shared
        .presence
        .send_to(&[id], s2c::NOTICE, &notice_body(&tr(m)));
}

// ---- Việc nền ----

/// Việc nền mỗi `[clan_war] check_secs` giây (đọc lại sau mỗi lần: admin sửa khoá `clan_war` có hiệu lực lần chờ sau).
pub(crate) async fn run(shared: Shared) {
    loop {
        tick(&shared).await;
        let secs = shared.cat().clan_war.check_secs.max(1);
        tokio::time::sleep(Duration::from_secs(secs as u64)).await;
    }
}

/// Một lần kiểm: chốt buổi đã hết, nạp sổ buổi đang chạy, câu báo theo giờ, chỗ giữ cho người vừa rời, đưa người về khi hết
/// giờ, ghi phần đổi, gửi trạng thái cho người ở chiến trường, thư quà còn chờ.
pub(crate) async fn tick(shared: &Shared) {
    let cat = shared.cat();
    let r = &cat.clan_war;
    let now = (shared.clock)();
    let week = week_of(now);
    let phase = r.phase(now);
    load_last(shared).await;
    load_open_week(shared, r, now).await;
    // Buổi đã hết giờ (hay tuần đã qua: server tắt lúc hết giờ) mà chưa chốt; không cần đang bật.
    let due = {
        let st = shared.clan_war.state();
        st.book
            .as_ref()
            .map(|b| (b.week, b.week < week || now >= r.end_at(b.week)))
    };
    if let Some((w, true)) = due {
        let grace = r
            .end_at(w)
            .saturating_add(r.settle_grace_secs as u64 * 1000);
        if shared.clan_war.running_duels() == 0 || now >= grace {
            settle(shared, &cat, now).await;
        }
    }
    let load = {
        let st = shared.clan_war.state();
        r.enabled && phase != WarPhase::Closed && st.book.is_none() && !settled(&st, week)
    };
    if load {
        match ensure_book(shared, week).await {
            Ok(_) => calm(shared, "book"),
            Err(e) => complain(
                shared,
                "book",
                format!("Tranh Bá: không đọc được sổ tuần {week}: {e:?}; lần kiểm sau đọc lại"),
            ),
        }
    }
    if r.enabled {
        say_schedule(shared, &cat, week, now);
    }
    let here = shared.presence.on_map(r.map);
    track_seats(shared, r, &here, now);
    if !here.is_empty() && !r.running(now) {
        // Hết giờ (hay quản trị tắt): người còn ở chiến trường về Làng (`over`, đang trong trận thì sau trận).
        let ids: Vec<i64> = here.iter().map(|p| p.id).collect();
        shared.presence.raid_over(&ids);
    }
    let flush_due = {
        let st = shared.clan_war.state();
        now.saturating_sub(st.flushed_at) >= r.flush_secs as u64 * 1000
    };
    if flush_due {
        grant_merit(shared, &cat, now).await;
        flush(shared, now).await;
    }
    for p in &here {
        let v = view(shared, r, p.id, p.camp, Some(p.zone), now);
        push_state(shared, p.id, &v);
    }
    send_mails(shared, &cat).await;
}

/// Tuần `week` đã xong (đã chốt, hay không ai tham gia).
fn settled(st: &State, week: i64) -> bool {
    st.done_week == Some(week) || st.last.as_ref().is_some_and(|l| l.week == week)
}

/// Sau khi khởi động: tuần có sổ mà chưa chốt (server tắt qua giờ kết thúc, quản trị tắt Tranh Bá trước lúc chốt) và đã
/// hết giờ thì nạp sổ để lần kiểm này chốt, bất kể đang bật hay đang giờ nào.
async fn load_open_week(shared: &Shared, r: &WarRules, now: u64) {
    let need = {
        let st = shared.clan_war.state();
        st.book.is_none() && st.open_weeks.as_ref().is_none_or(|w| !w.is_empty())
    };
    if !need {
        return;
    }
    if shared.clan_war.state().open_weeks.is_none() {
        match shared.store.clan_war_open_weeks().await {
            Ok(weeks) => shared.clan_war.state().open_weeks = Some(weeks),
            Err(e) => {
                tracing::error!(
                    "Tranh Bá: không đọc được các tuần chưa chốt: {e:?}; lần kiểm sau đọc lại"
                );
                return;
            }
        }
    }
    let due = {
        let st = shared.clan_war.state();
        st.open_weeks
            .as_ref()
            .and_then(|w| w.first().copied())
            .filter(|&w| w < week_of(now) || now >= r.end_at(w))
    };
    let Some(w) = due else {
        return;
    };
    match ensure_book(shared, w).await {
        Ok(BookState::Ready) => tracing::info!("Tranh Bá: tuần {w} chưa chốt, chốt bây giờ"),
        Ok(_) => {}
        Err(e) => {
            complain(
                shared,
                "open-week",
                format!("Tranh Bá: không đọc được sổ tuần {w}: {e:?}; lần kiểm sau đọc lại"),
            );
            return;
        }
    }
    calm(shared, "open-week");
    if let Some(weeks) = shared.clan_war.state().open_weeks.as_mut() {
        weeks.retain(|&x| x != w);
    }
}

/// Đọc kết quả mới nhất một lần sau khi khởi động.
async fn load_last(shared: &Shared) {
    if shared.clan_war.state().last_loaded {
        return;
    }
    match shared.store.clan_war_result(None).await {
        Ok(last) => {
            let mut st = shared.clan_war.state();
            st.last = last;
            st.last_loaded = true;
            st.complained.remove("last");
        }
        Err(e) => complain(
            shared,
            "last",
            format!("Tranh Bá: không đọc được kết quả đã chốt: {e:?}; lần kiểm sau đọc lại"),
        ),
    }
}

/// Các tuần đã chốt còn thư quà chưa gửi xong vào `State::owed`: hỏi database một lần sau khi khởi động (và mỗi khi gửi
/// hết một đợt đầy), rồi đọc kết quả từng tuần. Tuần có cột không đọc được (`StoreError`) thì ghi log một lần, **không**
/// coi như không có thư và không ghi dấu đã gửi; tuần đó ở lại `owed_weeks`, lần kiểm sau đọc lại (sửa tay xong là gửi).
async fn load_owed(shared: &Shared) {
    let asked = shared.clan_war.state().owed_weeks.clone();
    let weeks = match asked {
        Some(w) => w,
        None => match shared.store.clan_war_unmailed_weeks(OWED_WEEKS).await {
            Ok(w) => {
                let mut st = shared.clan_war.state();
                st.owed_more = w.len() >= OWED_WEEKS;
                st.owed_weeks = Some(w.clone());
                st.complained.remove("owed");
                w
            }
            Err(e) => {
                let text = format!(
                    "Tranh Bá: không đọc được các tuần còn thư quà chưa gửi: {e:?}; lần kiểm sau đọc lại"
                );
                return complain(shared, "owed", text);
            }
        },
    };
    for week in weeks {
        let key = format!("owed:{week}");
        match shared.store.clan_war_result(Some(week)).await {
            Ok(res) => {
                let mut st = shared.clan_war.state();
                st.complained.remove(&key);
                if let Some(w) = st.owed_weeks.as_mut() {
                    w.retain(|&x| x != week);
                }
                if let Some(res) = res.filter(|r| !r.mailed) {
                    if st.owed.iter().all(|o| o.week != week) {
                        st.owed.push(res);
                        st.owed.sort_by_key(|o| o.week);
                    }
                }
            }
            Err(e) => complain(
                shared,
                &key,
                format!(
                    "Tranh Bá: không đọc được kết quả tuần {week}: {e:?}; thư quà tuần đó chưa gửi, chưa ghi dấu đã gửi, \
                     lần kiểm sau đọc lại"
                ),
            ),
        }
    }
}

/// Sổ của tuần `week` đã nạp (đọc database nếu chưa). Tuần đã chốt (cả kết quả trong database) thì không mở lại, kể cả khi
/// quản trị dời giờ cùng ngày.
async fn ensure_book(shared: &Shared, week: i64) -> Result<BookState, game_storage::StoreError> {
    let ready = |st: &State| {
        if let Some(b) = &st.book {
            Some(if b.week == week {
                BookState::Ready
            } else {
                BookState::Other
            })
        } else if settled(st, week) {
            Some(BookState::Settled)
        } else {
            None
        }
    };
    if let Some(v) = ready(&shared.clan_war.state()) {
        return Ok(v);
    }
    let _io = shared.clan_war.io.lock().await;
    if let Some(v) = ready(&shared.clan_war.state()) {
        return Ok(v);
    }
    if shared.store.clan_war_result(Some(week)).await?.is_some() {
        shared.clan_war.state().done_week = Some(week);
        return Ok(BookState::Settled);
    }
    let (people, clans) = shared.store.clan_war_load(week).await?;
    let mut st = shared.clan_war.state();
    if st.book.is_none() {
        // Khu đã vào, sứ quân của người đã ghi: người còn giữ sứ quân đó đánh tiếp sau khi server khởi động lại.
        st.book = Some(WarBook::load(week, people, clans));
    }
    Ok(match &st.book {
        Some(b) if b.week == week => BookState::Ready,
        _ => BookState::Other,
    })
}

/// Ghi phần sổ đã đổi; lỗi thì đánh dấu lại để lần sau ghi.
async fn flush(shared: &Shared, now: u64) {
    let _io = shared.clan_war.io.lock().await;
    {
        // Chụp lại người đủ điều kiện quà trong lúc sổ sứ quân còn giữ quân công của tuần buổi. Khoá qua `Clans::lock`:
        // quân công của trận Tiễu phỉ vừa thắng còn trong hàng việc phải vào sổ trước khi chụp.
        let cat = shared.cat();
        let clans = shared.clans.lock().await;
        if let Some(b) = shared.clan_war.state().book.as_mut() {
            b.refresh_eligible(&cat.clan_war, &clans);
        }
    }
    let taken = {
        let mut st = shared.clan_war.state();
        st.flushed_at = now;
        st.book.as_mut().map(|b| {
            let (people, clans) = b.take_dirty();
            (b.week, people, clans)
        })
    };
    let Some((week, people, clans)) = taken else {
        return;
    };
    if people.is_empty() && clans.is_empty() {
        return;
    }
    if let Err(e) = shared.store.clan_war_save(week, &people, &clans).await {
        tracing::error!("Tranh Bá: không ghi được sổ tuần {week}: {e:?}; lần sau ghi lại");
        let mut st = shared.clan_war.state();
        if let Some(b) = st.book.as_mut().filter(|b| b.week == week) {
            b.mark_dirty(&people, &clans);
        }
    }
}

/// Quân công tham gia (`[clan_war] join_merit`): người đã đánh boss hay đánh xong một trận Tàn Sát trong buổi tuần này,
/// còn ở sứ quân lúc tham gia, được cộng một lần mỗi tuần (`Member::war_week`, nên khởi động lại không cộng hai lần). Ghi
/// như mọi lệnh sứ quân; lỗi database thì lần kiểm sau xét lại.
async fn grant_merit(shared: &Shared, cat: &Catalog, now: u64) {
    let merit = cat.clan_war.join_merit;
    if merit == 0 {
        return;
    }
    let (week, by_clan) = {
        let st = shared.clan_war.state();
        let Some(b) = st.book.as_ref().filter(|b| b.week == week_of(now)) else {
            return;
        };
        let mut by_clan: BTreeMap<u32, Vec<i64>> = BTreeMap::new();
        for (id, clan) in b.participants() {
            if clan != 0 && !st.merited.contains(&id) {
                by_clan.entry(clan).or_default().push(id);
            }
        }
        (b.week, by_clan)
    };
    if by_clan.is_empty() {
        return;
    }
    let mut book = shared.clans.lock().await;
    let (plan, granted) = book.war_merit(week, merit, &by_clan, now);
    if !plan.save.is_empty() {
        let cw = ClanWrite {
            charge: None,
            save: plan.save.clone(),
            delete: Vec::new(),
            waits: Vec::new(),
            now,
        };
        let wrote = write::commit(
            shared,
            &mut book,
            &plan,
            "quân công Tranh Bá",
            now,
            || shared.store.clan_commit(cw),
        )
        .await;
        match wrote {
            Wrote::Done(_) => {}
            Wrote::Refused(e) => {
                tracing::warn!(
                    "Tranh Bá: quân công tham gia bị từ chối: {e:?}; lần kiểm sau xét lại"
                );
                return;
            }
            Wrote::Failed { .. } => return,
        }
        super::fan_out(shared, &mut book, &plan, 0, now);
    }
    drop(book);
    {
        let mut st = shared.clan_war.state();
        if st.book.as_ref().is_some_and(|b| b.week == week) {
            st.merited.extend(by_clan.values().flatten().copied());
        }
    }
    for id in &granted {
        send_notice(shared, *id, &ClanWarNotice::JoinMerit { merit });
    }
    if !granted.is_empty() {
        tracing::info!(
            "Tranh Bá: +{merit} quân công tham gia cho {} người",
            granted.len()
        );
    }
}

/// Câu báo theo giờ, mỗi câu một lần mỗi tuần, chỉ trong `SAY_WINDOW_MS` sau mốc.
fn say_schedule(shared: &Shared, cat: &Catalog, week: i64, now: u64) {
    let r = &cat.clan_war;
    let boss = cat
        .spawn(r.boss_spawn)
        .and_then(|s| cat.mob(s.mob))
        .map_or_else(String::new, |m| m.name.clone());
    let npc = cat.npc(r.enter_npc);
    let steps = [
        (r.open_at(week), 0u8),
        (r.start_at(week), 1),
        (r.switch_at(week), 2),
        (r.entry_end_at(week), 3),
    ];
    for (at, step) in steps {
        if now < at || now >= at.saturating_add(SAY_WINDOW_MS) {
            continue;
        }
        // Thôi nhận người trùng giờ hết: không có câu "còn N phút".
        if step == 3 && r.entry_end_minute >= r.end_minute {
            continue;
        }
        if !shared.clan_war.state().said.insert((week, step)) {
            continue;
        }
        let say = match step {
            0 => ClanWarSay::Open {
                npc: npc.map_or_else(String::new, |n| n.name.clone()),
                map: npc
                    .and_then(|n| cat.map(n.map))
                    .map_or_else(String::new, |m| m.name.clone()),
            },
            1 => ClanWarSay::BossUp { boss: boss.clone() },
            2 => ClanWarSay::Slaughter { boss: boss.clone() },
            _ => ClanWarSay::Soon {
                minutes: (r.end_minute - r.entry_end_minute) as u32,
            },
        };
        shared.presence.announce(&tr(&say));
    }
}

/// Người vừa rời chiến trường (rời, rớt mạng, thua về chỗ khác) giữ chỗ ở khu cũ `hold_secs` giây.
fn track_seats(shared: &Shared, r: &WarRules, here: &[presence::PlayerInfo], now: u64) {
    let mut st = shared.clan_war.state();
    let now_in: HashMap<i64, (u8, u32)> = here.iter().map(|p| (p.id, (p.zone, p.camp))).collect();
    let gone: Vec<(i64, (u8, u32))> = st
        .inside
        .iter()
        .filter(|(id, _)| !now_in.contains_key(id))
        .map(|(&id, &v)| (id, v))
        .collect();
    for (id, (zone, clan)) in gone {
        st.held.entry(id).or_insert((zone, clan, now));
    }
    for id in now_in.keys() {
        st.held.remove(id);
    }
    let hold = r.hold_secs as u64 * 1000;
    st.held
        .retain(|_, (_, _, at)| now.saturating_sub(*at) < hold);
    st.protect.retain(|_, until| *until > now);
    st.inside = now_in;
}

/// Chốt buổi của sổ đang giữ: ghi kết quả, báo top 3 hai bảng, đưa người về, gửi thư quà.
async fn settle(shared: &Shared, cat: &Catalog, now: u64) {
    // Quân công tham gia trước khi chụp người đủ điều kiện quà (`flush`): người chỉ đánh Tranh Bá cũng đủ `min_merit`.
    grant_merit(shared, cat, now).await;
    flush(shared, now).await;
    let res = {
        let st = shared.clan_war.state();
        let Some(b) = st.book.as_ref() else {
            return;
        };
        if b.is_dirty() {
            // Chưa ghi được phần đổi: lần kiểm sau chốt.
            return;
        }
        if b.people.is_empty() {
            None
        } else {
            let (boss, pk) = (b.board(Board::Boss), b.board(Board::Pk));
            // Người nhận chụp lúc chốt (bản chụp trong tuần của buổi): gửi sau nửa đêm vẫn đúng người.
            let pending = b.mails(&cat.clan_war, &boss, &pk);
            Some(WarResult {
                week: b.week,
                settled_at: now,
                boss,
                pk,
                mailed: false,
                pending,
            })
        }
    };
    let Some(res) = res else {
        // Không ai tham gia: không có kết quả, BXH giữ tuần trước.
        let mut st = shared.clan_war.state();
        let week = st.book.take().map(|b| b.week);
        st.done_week = week;
        st.merited.clear();
        return;
    };
    if let Err(e) = shared.store.clan_war_settle(&res).await {
        tracing::error!(
            "Tranh Bá: không ghi được kết quả tuần {}: {e:?}; lần kiểm sau chốt lại",
            res.week
        );
        return;
    }
    {
        let mut st = shared.clan_war.state();
        st.book = None;
        st.done_week = Some(res.week);
        st.last = Some(res.clone());
        // Thư quà của tuần vừa chốt xếp sau các tuần cũ còn nợ (`send_mails`).
        st.owed.retain(|o| o.week != res.week);
        st.owed.push(res.clone());
        st.owed.sort_by_key(|o| o.week);
        st.tags.clear();
        st.protect.clear();
        st.respawn.clear();
        st.held.clear();
        st.mates.clear();
        st.evict.clear();
        st.merited.clear();
    }
    tracing::info!(
        "Tranh Bá: chốt tuần {} ({} sứ quân bảng boss, {} sứ quân bảng PK)",
        res.week,
        res.boss.len(),
        res.pk.len()
    );
    // Chốt muộn (server tắt qua đêm) thì không báo cả server kết quả cũ.
    let fresh = now.saturating_sub(cat.clan_war.end_at(res.week)) < game_core::common::time::DAY_MS;
    if cat.clan_war.enabled && fresh {
        for board in Board::ALL {
            shared
                .presence
                .announce(&tr(&result_say(board, res.board(board))));
        }
    }
    let ids: Vec<i64> = shared
        .presence
        .on_map(cat.clan_war.map)
        .iter()
        .map(|p| p.id)
        .collect();
    shared.presence.raid_over(&ids);
}

/// Câu kết quả một bảng: top 3.
fn result_say(board: Board, rows: &[BoardRow]) -> ClanWarSay {
    let name = tr(&board.label());
    if rows.is_empty() {
        return ClanWarSay::NoResult { board: name };
    }
    let top: Vec<String> = rows
        .iter()
        .take(SAY_TOP)
        .map(|r| {
            tr(&ClanWarLabel::Top {
                rank: r.rank,
                clan: r.name.clone(),
                value: game_core::clan::thousands(r.value),
            })
        })
        .collect();
    ClanWarSay::Result {
        board: name,
        top: top.join(", "),
    }
}

/// Thư quà của mọi kết quả đã chốt chưa gửi xong (`State::owed`: các tuần còn nợ lúc khởi động và tuần vừa chốt), tuần cũ
/// trước: tuần N còn thư lỗi lúc tuần N+1 chốt vẫn được gửi tiếp, không bị kết quả mới che mất.
async fn send_mails(shared: &Shared, cat: &Catalog) {
    load_owed(shared).await;
    let owed = shared.clan_war.state().owed.clone();
    for res in owed {
        send_week(shared, cat, res).await;
    }
    // Gửi hết một đợt đầy: còn tuần nợ ngoài đợt, lần kiểm sau hỏi database tiếp.
    let mut st = shared.clan_war.state();
    if st.owed.is_empty() && st.owed_more && st.owed_weeks.as_ref().is_some_and(Vec::is_empty) {
        st.owed_weeks = None;
    }
}

/// Thư quà của một kết quả: mỗi thư một khoá (`WarMail::key`), gửi lại không thành hai thư; gửi hết thì ghi dấu `mailed`
/// và bỏ tuần khỏi `State::owed`. Thư lỗi ở lại `pending` (trong bộ nhớ) cho lần kiểm sau; nhân vật không còn thì bỏ thư đó.
async fn send_week(shared: &Shared, cat: &Catalog, mut res: WarResult) {
    let now = (shared.clock)();
    let mut failed = Vec::new();
    for m in res.pending.clone() {
        let Some(mail) = rules::reward_mail(cat, &m, crate::text::translate()) else {
            continue;
        };
        // Lỗi của từng thư ghi một lần ([`complain`]): thư còn nợ được thử lại mỗi lần kiểm, cho mọi tuần còn nợ.
        let key = format!("mail:{}", m.key());
        match shared.store.send_mail(m.character, mail, now).await {
            Ok(sent) => {
                calm(shared, &key);
                if let Some(sent) = &sent {
                    crate::handlers::mail::push(shared, m.character, sent);
                    let entry = game_core::history::clan_war_prize(&m);
                    shared
                        .history
                        .journal(m.character, "clan_war", now, vec![entry]);
                }
                if let Err(e) = shared.store.clan_war_mailed(&m, now).await {
                    tracing::warn!("Tranh Bá: không ghi được dòng thư quà {}: {e:?}", m.key());
                }
            }
            Err(e) => {
                if matches!(shared.store.character_name(m.character).await, Ok(None)) {
                    calm(shared, &key);
                    tracing::warn!(
                        "Tranh Bá: nhân vật {} không còn, bỏ thư quà {}",
                        m.character,
                        m.key()
                    );
                    continue;
                }
                let text = format!(
                    "Tranh Bá: không gửi được thư quà {} cho {}: {e:?}; lần kiểm sau gửi lại",
                    m.key(),
                    m.character
                );
                complain(shared, &key, text);
                failed.push(m);
            }
        }
    }
    if !failed.is_empty() {
        let mut st = shared.clan_war.state();
        if let Some(o) = st.owed.iter_mut().find(|o| o.week == res.week) {
            o.pending = failed.clone();
        }
        if let Some(l) = st.last.as_mut().filter(|l| l.week == res.week) {
            l.pending = failed;
        }
        return;
    }
    res.mailed = true;
    let key = format!("mailed:{}", res.week);
    match shared.store.clan_war_settle(&res).await {
        Ok(()) => {
            let mut st = shared.clan_war.state();
            st.complained.remove(&key);
            st.owed.retain(|o| o.week != res.week);
            if st.last.as_ref().is_some_and(|l| l.week == res.week) {
                st.last = Some(res);
            }
        }
        Err(e) => complain(
            shared,
            &key,
            format!(
                "Tranh Bá: không ghi được dấu đã gửi thư tuần {}: {e:?}; lần kiểm sau ghi lại",
                res.week
            ),
        ),
    }
}

// ---- Trạng thái, bảng ----

/// Trạng thái Tranh Bá của `id` (sứ quân `clan`, khu `zone` khi đang ở chiến trường).
fn view(
    shared: &Shared,
    r: &WarRules,
    id: i64,
    clan: u32,
    zone: Option<u8>,
    now: u64,
) -> StateView {
    if !r.enabled {
        return StateView {
            now,
            ..StateView::closed()
        };
    }
    let week = week_of(now);
    let st = shared.clan_war.state();
    let mut v = StateView {
        phase: r.phase(now).id(),
        phase_end: r.phase_end(now),
        open_at: r.open_at(week),
        start_at: r.start_at(week),
        switch_at: r.switch_at(week),
        end_at: r.end_at(week),
        inside: zone.is_some(),
        zone,
        clan,
        now,
        protect_until: st
            .protect
            .get(&id)
            .copied()
            .filter(|&u| u > now)
            .unwrap_or(0),
        ..StateView::default()
    };
    let Some(b) = st.book.as_ref().filter(|b| b.week == week) else {
        return v;
    };
    if let Some(p) = b.person(id) {
        v.points = p.points;
        v.streak = p.streak;
        v.damage = p.damage;
        v.wins = p.wins;
        v.losses = p.losses;
    }
    if let Some(c) = b.clans.get(&clan) {
        v.clan_points = c.points;
        v.clan_damage = c.damage;
    }
    let rank_of = |board| {
        b.board(board)
            .iter()
            .find(|row| row.clan == clan)
            .map_or(0, |row| row.rank)
    };
    if clan != 0 {
        v.boss_rank = rank_of(Board::Boss);
        v.pk_rank = rank_of(Board::Pk);
    }
    v
}

/// ClanWar (c2s 310): 0 trạng thái, 1 bảng xếp hạng.
pub(crate) async fn packet<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    payload: &[u8],
) -> SessionResult {
    let mut rd = Reader::new(payload);
    let Some(what) = rd.u8().filter(|_| rd.done()) else {
        return bad_layout(w, "ClanWar").await;
    };
    let Some(me) = conn.character_id else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    let clan = super::clan_id(shared, me).await;
    match what {
        0 => send_state(w, shared, conn, me, clan).await,
        1 => {
            let body = board_of(shared, clan);
            send(w, s2c::CLAN_WAR_BOARD, &body).await
        }
        _ => bad_layout(w, "ClanWar").await,
    }
}

async fn send_state<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &Conn,
    me: i64,
    clan: u32,
) -> SessionResult {
    let cat = shared.cat();
    let r = &cat.clan_war;
    let zone = conn
        .pos
        .filter(|p| r.is_map(p.map))
        .map(|_| presence::zone(conn));
    let v = view(shared, r, me, clan, zone, (shared.clock)());
    // Giờ server đi trước trong gói riêng: bản game cũ bỏ qua gói lạ, ClanWarState giữ đúng 93 byte.
    send(w, s2c::CLAN_WAR_CLOCK, &clock_body(v.now)).await?;
    send(w, s2c::CLAN_WAR_STATE, &state_body(&v)).await
}

/// Đẩy ClanWarClock rồi ClanWarState cho một người đang online.
fn push_state(shared: &Shared, id: i64, v: &StateView) {
    shared
        .presence
        .send_to(&[id], s2c::CLAN_WAR_CLOCK, &clock_body(v.now));
    shared
        .presence
        .send_to(&[id], s2c::CLAN_WAR_STATE, &state_body(v));
}

/// ClanWarBoard: buổi đang chạy thì bảng trực tiếp, không thì kết quả đã chốt mới nhất.
fn board_of(shared: &Shared, clan: u32) -> Vec<u8> {
    let st = shared.clan_war.state();
    let week = week_of((shared.clock)());
    if let Some(b) = st.book.as_ref().filter(|b| b.week == week) {
        let (boss, pk) = (b.board(Board::Boss), b.board(Board::Pk));
        return board_body(
            true,
            0,
            &BoardView {
                rows: &boss,
                mine: clan,
            },
            &BoardView {
                rows: &pk,
                mine: clan,
            },
        );
    }
    let empty = WarResult {
        week: 0,
        settled_at: 0,
        boss: Vec::new(),
        pk: Vec::new(),
        mailed: true,
        pending: Vec::new(),
    };
    let res = st.last.as_ref().unwrap_or(&empty);
    board_body(
        false,
        res.settled_at,
        &BoardView {
            rows: &res.boss,
            mine: clan,
        },
        &BoardView {
            rows: &res.pk,
            mine: clan,
        },
    )
}

/// Kết quả đã chốt mới nhất (BXH tab Tranh Bá, trang quản trị).
pub(crate) async fn last_result(shared: &Shared) -> Option<WarResult> {
    load_last(shared).await;
    shared.clan_war.state().last.clone()
}

/// Tab Tranh Bá của BXH (`pk`: Chiến PK, không thì Sát Thương Boss): kết quả đã chốt của tuần gần nhất, mã dòng là mã sứ
/// quân, mốc là lúc sứ quân đạt số đó; dòng của mình là sứ quân của `me`. Số lớn hơn u32 thì giữ ở u32 tối đa.
pub(crate) async fn ranking(
    shared: &Shared,
    me: i64,
    pk: bool,
) -> (Vec<game_core::ranking::Row>, game_core::ranking::Mine) {
    let clan = super::clan_id(shared, me).await;
    let Some(res) = last_result(shared).await else {
        return (Vec::new(), game_core::ranking::Mine::default());
    };
    let rows = res.board(if pk { Board::Pk } else { Board::Boss });
    let value = |r: &BoardRow| r.value.min(u32::MAX as u64) as u32;
    let mine = rows
        .iter()
        .find(|r| clan != 0 && r.clan == clan)
        .map(|r| game_core::ranking::Mine {
            rank: r.rank as u32,
            value: value(r),
            at: r.at,
        })
        .unwrap_or_default();
    let list = rows
        .iter()
        .take(game_core::ranking::TOP)
        .map(|r| game_core::ranking::Row {
            rank: r.rank as u32,
            id: r.clan as i64,
            name: r.name.clone(),
            value: value(r),
            at: r.at,
        })
        .collect();
    (list, mine)
}

/// Lúc vào game (client 18, Tranh Bá đang bật): trạng thái để client hiện giờ, nút.
pub(crate) async fn enter_game<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &Conn,
) -> SessionResult {
    if conn.protocol.unwrap_or(0) < PROTOCOL || !shared.cat().clan_war.enabled {
        return Ok(());
    }
    let Some(me) = conn.character_id else {
        return Ok(());
    };
    let clan = super::clan_id(shared, me).await;
    send_state(w, shared, conn, me, clan).await
}

// ---- Vào, ra, chia khu ----

/// Chọn khu cho `id` (sứ quân `clan`) ở chiến trường: khu cũ của buổi, chỗ đang giữ cho người khác.
pub(crate) fn pick(shared: &Shared, id: i64, clan: u32, force: bool) -> WarPick {
    let cat = shared.cat();
    let r = &cat.clan_war;
    let now = (shared.clock)();
    let hold = r.hold_secs as u64 * 1000;
    let st = shared.clan_war.state();
    let mut held = [0u16; WAR_ZONES];
    let mut held_clan = [0u16; WAR_ZONES];
    for (&other, &(zone, c, at)) in &st.held {
        if other == id || now.saturating_sub(at) >= hold {
            continue;
        }
        if let Some(n) = held.get_mut(zone as usize) {
            *n += 1;
            if clan != 0 && c == clan {
                held_clan[zone as usize] += 1;
            }
        }
    }
    WarPick {
        clan,
        prev: st
            .book
            .as_ref()
            .and_then(|b| b.person(id))
            .and_then(|p| p.zone),
        roll: roll(shared, id as u64 ^ now),
        zones: r.zones,
        zone_max: r.zone_max,
        clan_max: r.clan_zone_max,
        held,
        held_clan,
        force,
    }
}

/// Tài khoản khác đã vào game từ cùng máy với người này trong `same_device_days` ngày (luật cùng máy của Tàn Sát). Đọc một
/// lần lúc vào chiến trường; lỗi database thì coi như không có ai (không chặn vào).
async fn device_mates(
    shared: &Shared,
    conn: &Conn,
    r: &WarRules,
    now: u64,
    peer: SocketAddr,
) -> HashSet<String> {
    let Some(user) = conn.user.as_deref().filter(|_| !r.same_device_points) else {
        return HashSet::new();
    };
    let since = now.saturating_sub(r.same_device_days as u64 * game_core::common::time::DAY_MS);
    match shared.store.login_devices(user, since).await {
        Ok(rows) => rows
            .into_iter()
            .map(|d| d.username)
            .filter(|u| u != user)
            .collect(),
        Err(e) => {
            tracing::error!("[{peer}] Tranh Bá: không đọc được lịch sử máy của {user}: {e:?}");
            HashSet::new()
        }
    }
}

/// Dòng "Vào Tranh Bá" của NPC vào: kiểm giờ, bản game, cấp, sứ quân, chỗ; đưa tới một chỗ xuất phát của khu được chia.
pub(crate) async fn enter<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    send(w, s2c::NPC_CLOSE, &[]).await?;
    let Some(me) = conn.character_id else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    let cat = shared.cat();
    let r = &cat.clan_war;
    let now = (shared.clock)();
    if !r.enabled {
        return notice_with(w, &ClanWarError::Off).await;
    }
    if conn.protocol.unwrap_or(0) < PROTOCOL {
        return notice_with(w, &ClanWarError::OldClient).await;
    }
    if !r.entry_open(now) {
        return notice_with(w, &ClanWarError::NotTime).await;
    }
    if conn.in_battle() {
        return notice_with(w, &CommonError::InBattle).await;
    }
    if zones::is_siege_zone(presence::zone(conn)) {
        return notice_with(w, &ClanWarError::InSiege).await;
    }
    let Some((p, _)) = act(w, shared, conn, peer, |_, _, _| Ok(())).await? else {
        return Ok(());
    };
    if p.character.level < r.min_level {
        let e = ClanWarError::Level { level: r.min_level };
        return notice_with(w, &e).await;
    }
    let tag = {
        let book = shared.clans.lock().await;
        match book.clan_of(me) {
            None => None,
            Some(c) if c.disbanding() => {
                drop(book);
                return notice_with(w, &ClanWarError::Disbanding).await;
            }
            Some(c) => Some(ClanTag {
                id: c.id,
                name: c.name.clone(),
                flag: c.flag,
            }),
        }
    };
    let Some(tag) = tag else {
        return notice_with(w, &ClanWarError::NoClan).await;
    };
    match ensure_book(shared, week_of(now)).await {
        Ok(BookState::Ready) => {}
        Ok(BookState::Settled) => return notice_with(w, &ClanWarError::Over).await,
        Ok(BookState::Other) => return notice_with(w, &ClanWarError::NotTime).await,
        Err(e) => {
            tracing::error!("[{peer}] Tranh Bá: lỗi database: {e:?}");
            return fail_with(w, &CommonError::ServerError).await;
        }
    }
    let wp = pick(shared, me, tag.id, false);
    if let Err(e) = shared.presence.war_room(me, r.map, &wp) {
        return notice_with(w, &e).await;
    }
    let mates = device_mates(shared, conn, r, now, peer).await;
    let (x, y) = spot(shared, r, me as u64 ^ now);
    let map = r.map;
    let entered = GameEvent::MapEntered { map, x, y };
    let Some((p, out)) = act(w, shared, conn, peer, |cat, p, out| {
        game_events::apply(cat, p, &entered, out);
        Ok(())
    })
    .await?
    else {
        return Ok(());
    };
    {
        // Đặt sứ quân trước khi hiện ở khu: sát thương, điểm từ lúc này cộng cho sứ quân này.
        let mut st = shared.clan_war.state();
        st.tags.insert(me, tag.clone());
        st.respawn.remove(&me);
        st.evict.remove(&me);
        st.mates.insert(me, mates);
    }
    super::super::world::arrive(w, shared, conn, &p, &out).await?;
    let zone = presence::zone(conn);
    {
        let mut st = shared.clan_war.state();
        st.held.remove(&me);
        st.inside.insert(me, (zone, tag.id));
        if let Some(b) = st.book.as_mut() {
            b.entered(me, &p.character.name, &tag, zone);
        }
    }
    tracing::info!(
        "[{peer}] {} vào Tranh Bá khu {zone} (sứ quân {})",
        p.character.name,
        tag.name
    );
    notice_with(w, &ClanWarNotice::Entered { zone }).await?;
    send_state(w, shared, conn, me, tag.id).await
}

/// Về chỗ rời (Làng Thanh Khê), giữ chỗ ở khu cũ `hold_secs` giây; trả `false` khi không đi được (lỗi đã gửi).
async fn go_home<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    me: i64,
) -> SessionResult<bool> {
    let cat = shared.cat();
    let r = &cat.clan_war;
    let zone = presence::zone(conn);
    let left = GameEvent::MapEntered {
        map: r.leave_map,
        x: r.leave_x,
        y: r.leave_y,
    };
    let Some((p, out)) = act(w, shared, conn, peer, |cat, p, out| {
        game_events::apply(cat, p, &left, out);
        Ok(())
    })
    .await?
    else {
        return Ok(false);
    };
    {
        let now = (shared.clock)();
        let mut st = shared.clan_war.state();
        if let Some((_, clan)) = st.inside.remove(&me) {
            st.held.insert(me, (zone, clan, now));
        }
        st.respawn.remove(&me);
    }
    super::super::world::arrive(w, shared, conn, &p, &out).await?;
    Ok(true)
}

/// Dòng "Rời Tranh Bá" của NPC ở chiến trường.
pub(crate) async fn leave<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
) -> SessionResult {
    send(w, s2c::NPC_CLOSE, &[]).await?;
    let Some(me) = conn.character_id else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    let on_map = conn
        .pos
        .is_some_and(|p| shared.cat().clan_war.is_map(p.map));
    if !on_map {
        return notice_with(w, &ClanWarError::NotInside).await;
    }
    if go_home(w, shared, conn, peer, me).await? {
        notice_with(w, &ClanWarNotice::Left).await?;
        let clan = super::clan_id(shared, me).await;
        send_state(w, shared, conn, me, clan).await?;
    }
    Ok(())
}

/// Chỗ đứng ở chiến trường (`raid::over`): hết buổi hay không còn ở sứ quân đã vào thì về Làng; vừa thua thì về một chỗ
/// xuất phát, máu đầy. `true` khi đang ở chiến trường (đã xử lý).
pub(crate) async fn over<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    me: i64,
    here: u16,
) -> SessionResult<bool> {
    let cat = shared.cat();
    let r = &cat.clan_war;
    if !r.is_map(here) {
        shared.clan_war.state().respawn.remove(&me);
        return Ok(false);
    }
    let now = (shared.clock)();
    let clan = super::clan_id(shared, me).await;
    let (tagged, respawn, evicted) = {
        let mut st = shared.clan_war.state();
        let tagged = st.tags.get(&me).is_some_and(|t| t.id == clan);
        (tagged, st.respawn.remove(&me), st.evict.remove(&me))
    };
    if evicted && r.running(now) {
        // Vào lúc mọi khu đã đầy (người khác vào trước sau lần kiểm chỗ): về chỗ rời.
        if go_home(w, shared, conn, peer, me).await? {
            // Khu tạm không phải chỗ của mình: không giữ chỗ ở đó.
            {
                let mut st = shared.clan_war.state();
                st.tags.remove(&me);
                st.held.remove(&me);
            }
            notice_with(w, &zones::ZonesError::WarFull).await?;
            send_state(w, shared, conn, me, clan).await?;
        }
        return Ok(true);
    }
    if !r.running(now) || clan == 0 || !tagged {
        if go_home(w, shared, conn, peer, me).await? {
            if r.running(now) {
                notice_with(w, &ClanWarError::NoClan).await?;
            } else {
                notice_with(w, &ClanWarNotice::Ended).await?;
            }
            send_state(w, shared, conn, me, clan).await?;
        }
        return Ok(true);
    }
    if respawn {
        let (x, y) = spot(shared, r, me as u64 ^ now ^ 0x5eed);
        let map = r.map;
        let back = GameEvent::MapEntered { map, x, y };
        let done = act(w, shared, conn, peer, |cat, p, out| {
            game_events::apply(cat, p, &back, out);
            p.character.hp = stats::of(cat, p).max_hp;
            Ok(())
        })
        .await?;
        if let Some((p, out)) = done {
            super::super::world::arrive(w, shared, conn, &p, &out).await?;
            // Khu sau khi về chỗ xuất phát (thường là khu cũ): vào lại trong buổi về đúng khu này.
            set_zone(shared, me, presence::zone(conn));
            send_state(w, shared, conn, me, clan).await?;
        }
    }
    Ok(true)
}

/// Vào chiến trường lúc mọi khu đã đầy (`clan::join` phải vào tạm khu ít người nhất): về chỗ rời ngay (`over`).
pub(crate) fn evict(shared: &Shared, id: i64) {
    shared.clan_war.state().evict.insert(id);
    shared.presence.raid_over(&[id]);
}

/// Ghi khu `id` đang đứng vào sổ buổi (vào lại trong buổi về đúng khu này).
pub(crate) fn set_zone(shared: &Shared, id: i64, zone: u8) {
    if let Some(b) = shared.clan_war.state().book.as_mut() {
        b.set_zone(id, zone);
    }
}

// ---- Đại Thú Vương ----

/// Thách đấu Đại Thú Vương: chỉ trong giai đoạn săn boss, người đã vào chiến trường.
pub(crate) fn boss_check(shared: &Shared, p: &Player) -> Result<(), GameError> {
    let cat = shared.cat();
    let r = &cat.clan_war;
    let now = (shared.clock)();
    if !r.is_map(p.character.map) || !shared.clan_war.state().tags.contains_key(&p.character.id) {
        return Err(ClanWarError::NotInside.into());
    }
    match r.phase(now) {
        WarPhase::Boss => Ok(()),
        WarPhase::Slaughter => {
            let boss = cat
                .spawn(r.boss_spawn)
                .and_then(|s| cat.mob(s.mob))
                .map_or_else(String::new, |m| m.name.clone());
            Err(ClanWarError::BossGone { boss }.into())
        }
        WarPhase::Over => Err(ClanWarError::Over.into()),
        _ => Err(ClanWarError::NotTime.into()),
    }
}

/// Sát thương `amount` của `id` vào Đại Thú Vương (`fight::boss`): cộng cho người và sứ quân đã vào.
pub(crate) fn boss_damage(shared: &Shared, id: i64, amount: u64) {
    if amount == 0 {
        return;
    }
    let now = (shared.clock)();
    let mut st = shared.clan_war.state();
    let Some(tag) = st.tags.get(&id).cloned() else {
        return;
    };
    let Some(b) = st.book.as_mut() else {
        return;
    };
    let name = b.person(id).map(|p| p.name.clone()).unwrap_or_default();
    b.add_damage(id, &name, &tag, amount, now);
}

// ---- Tàn Sát ----

/// DuelInvite ở chiến trường (`arena::invite`): giai đoạn Tàn Sát mở trận ngay, người bấm đi trước. Không qua hộp mời.
/// Không mở được trận thì từ chối như mọi DuelInvite (`refuse_with`: Notice rồi Refused,
/// docs/rules/protocol.md#từ-chối-một-yêu-cầu).
pub(crate) async fn challenge<W: AsyncWrite + Unpin>(
    w: &mut W,
    shared: &Shared,
    conn: &mut Conn,
    peer: SocketAddr,
    p: &Player,
    name: &str,
) -> SessionResult {
    let cat = shared.cat();
    let r = &cat.clan_war;
    let now = (shared.clock)();
    match r.phase(now) {
        WarPhase::Slaughter => {}
        WarPhase::Over | WarPhase::Closed => {
            return refuse_with(w, conn, &ClanWarError::Over).await
        }
        _ => return refuse_with(w, conn, &ClanWarError::NotSlaughter).await,
    }
    let me = p.character.id;
    if conn.in_battle() || super::super::arena::busy(shared, me) {
        return refuse_with(w, conn, &CommonError::InBattle).await;
    }
    let zone = presence::zone(conn);
    let Some(target) = shared
        .presence
        .find_by_name(name)
        .filter(|t| t.id != me && t.map == r.map && t.zone == zone)
    else {
        return refuse_with(w, conn, &ClanWarError::TargetGone).await;
    };
    let (mine, theirs) = (
        super::clan_id(shared, me).await,
        super::clan_id(shared, target.id).await,
    );
    let (my_tag, their_tag) = {
        let st = shared.clan_war.state();
        (st.tags.get(&me).cloned(), st.tags.get(&target.id).cloned())
    };
    if my_tag.is_none_or(|t| t.id != mine) {
        return refuse_with(w, conn, &ClanWarError::NotInside).await;
    }
    if their_tag.is_none_or(|t| t.id != theirs) {
        return refuse_with(w, conn, &ClanWarError::TargetGone).await;
    }
    if mine == theirs {
        return refuse_with(w, conn, &ClanWarError::SameClan).await;
    }
    if target.battle || super::super::arena::busy(shared, target.id) {
        let e = ClanWarError::Busy { name: target.name };
        return refuse_with(w, conn, &e).await;
    }
    let protected = {
        let st = shared.clan_war.state();
        st.protect.get(&target.id).copied().filter(|&u| u > now)
    };
    if let Some(until) = protected {
        let e = ClanWarError::Protected {
            name: target.name,
            secs: until.saturating_sub(now).div_ceil(1000) as u32,
        };
        return refuse_with(w, conn, &e).await;
    }
    let (account, foe) = match shared.store.player(target.id).await {
        Ok(Some(v)) => v,
        Ok(None) => return refuse_with(w, conn, &ClanWarError::TargetGone).await,
        Err(e) => {
            tracing::error!("[{peer}] lỗi database: {e:?}");
            return fail_with(w, &CommonError::ServerError).await;
        }
    };
    // Cùng máy: theo lịch sử máy đọc lúc mỗi người vào chiến trường (`device_mates`).
    let same_device = !r.same_device_points && {
        let st = shared.clan_war.state();
        let mine = st
            .mates
            .get(&me)
            .is_some_and(|m| m.contains(&account.username));
        let theirs = conn
            .user
            .as_ref()
            .is_some_and(|u| st.mates.get(&target.id).is_some_and(|m| m.contains(u)));
        mine || theirs
    };
    let Some(my_info) = shared.presence.info(me) else {
        return fail_with(w, &CommonError::NotInGame).await;
    };
    let opened =
        super::super::arena::open_war(shared, &cat, (p, &my_info), (&foe, &target), same_device);
    match opened {
        Ok(()) => {
            // Đi đánh người khác: mất miễn PK của mình (chỉ khi trận đã mở).
            shared.clan_war.state().protect.remove(&me);
            tracing::info!(
                "[{peer}] Tranh Bá: {} khiêu chiến {}{}",
                p.character.name,
                target.name,
                if same_device { " (cùng máy)" } else { "" }
            );
            Ok(())
        }
        Err(super::super::arena::WarClash::MeBusy) => {
            refuse_with(w, conn, &CommonError::InBattle).await
        }
        Err(super::super::arena::WarClash::FoeBusy) => {
            refuse_with(w, conn, &ClanWarError::Busy { name: target.name }).await
        }
        Err(super::super::arena::WarClash::Gone) => {
            refuse_with(w, conn, &ClanWarError::TargetGone).await
        }
    }
}

/// Một trận Tàn Sát xong (`arena::finish`): tính điểm, chuỗi (`end`: người thua bỏ trận sớm thì người thắng không điểm);
/// người thua về chỗ xuất phát và được miễn PK (bỏ trận sớm thì không được miễn); báo hai người, kênh chiến trường khi
/// Liên Trảm; ghi sổ ngay.
pub(crate) async fn duel_over(
    shared: &Shared,
    (winner, winner_name): (i64, &str),
    (loser, loser_name): (i64, &str),
    same_device: bool,
    end: WarEnd,
) {
    let cat = shared.cat();
    let r = &cat.clan_war;
    let now = (shared.clock)();
    let early = end.early(r);
    let record = {
        let mut st = shared.clan_war.state();
        let (Some(wt), Some(lt)) = (st.tags.get(&winner).cloned(), st.tags.get(&loser).cloned())
        else {
            tracing::warn!(
                "Tranh Bá: trận {winner_name} thắng {loser_name} không có sứ quân, bỏ qua"
            );
            return;
        };
        // Bỏ trận sớm (bỏ chạy, treo máy để đối thủ không có điểm) thì không được miễn PK: bị khiêu chiến lại ngay được.
        if early {
            st.protect.remove(&loser);
        } else {
            st.protect
                .insert(loser, now.saturating_add(r.protect_secs as u64 * 1000));
        }
        st.respawn.insert(loser);
        let Some(b) = st.book.as_mut() else {
            tracing::warn!(
                "Tranh Bá: trận {winner_name} thắng {loser_name} sau khi đã chốt, bỏ qua"
            );
            return;
        };
        let week = b.week;
        let rec = b.record_win(
            r,
            (winner, winner_name, &wt),
            (loser, loser_name, &lt),
            same_device,
            end,
            now,
        );
        (week, rec)
    };
    let (week, rec) = record;
    flush(shared, now).await;
    let s = &rec.score;
    match s.void {
        None => send_notice(
            shared,
            winner,
            &ClanWarNotice::Points {
                points: s.points,
                streak: s.streak,
            },
        ),
        Some(NoPoints::SameFoe) => send_notice(
            shared,
            winner,
            &ClanWarNotice::NoPointsFoe {
                max: r.same_foe_max,
            },
        ),
        Some(NoPoints::SameDevice) => send_notice(shared, winner, &ClanWarNotice::NoPointsDevice),
        Some(NoPoints::EarlyExit) => send_notice(
            shared,
            winner,
            &ClanWarNotice::NoPointsEarly {
                min: r.min_turns_for_points,
            },
        ),
    }
    if early {
        let min = r.min_turns_for_points;
        send_notice(shared, loser, &ClanWarNotice::LostEarly { min });
    } else {
        let secs = r.protect_secs;
        send_notice(shared, loser, &ClanWarNotice::Lost { secs });
    }
    if s.void.is_none() && rules::announces(r, s.streak) {
        let say = ClanWarSay::Streak {
            name: winner_name.to_string(),
            streak: s.streak,
        };
        let ids: Vec<i64> = shared.presence.on_map(r.map).iter().map(|p| p.id).collect();
        let body = chat_body(
            game_core::chat::Channel::Server,
            0,
            presence::CHAT_ONLY,
            &tr(&say),
        );
        shared.presence.send_to(&ids, s2c::CHAT, &body);
    }
    let void = s.void.map(NoPoints::key);
    shared.history.journal(
        winner,
        "clan_war",
        now,
        vec![game_core::history::clan_war_fight(
            week,
            (loser, loser_name),
            true,
            s.points,
            s.streak,
            void,
        )],
    );
    shared.history.journal(
        loser,
        "clan_war",
        now,
        vec![game_core::history::clan_war_fight(
            week,
            (winner, winner_name),
            false,
            s.points,
            s.loser_streak,
            void,
        )],
    );
    tracing::info!(
        "Tranh Bá: {winner_name} thắng {loser_name}: +{} điểm (chuỗi {}){}",
        s.points,
        s.streak,
        void.map_or(String::new(), |v| format!(", không điểm: {v}"))
    );
    // Người thua về chỗ xuất phát sau trận (`over`); người thắng nhận trạng thái mới ở lần kiểm sau, gửi luôn cho nhanh.
    shared.presence.raid_over(&[loser]);
    for id in [winner, loser] {
        let clan = shared.clan_war.state().tags.get(&id).map_or(0, |t| t.id);
        let z = shared
            .presence
            .info(id)
            .filter(|p| r.is_map(p.map))
            .map(|p| p.zone);
        let v = view(shared, r, id, clan, z, now);
        push_state(shared, id, &v);
    }
}

// ---- Trang quản trị ----

/// Một khu chiến trường lúc này (trang quản trị).
#[derive(Debug, Clone)]
pub struct LiveZone {
    pub zone: u8,
    pub people: u32,
    /// Sứ quân ở khu: mã, tên, số người.
    pub clans: Vec<LiveClan>,
    /// Máu chung của Đại Thú Vương ở khu (`None`: không có con nào).
    pub boss_hp: Option<u64>,
    pub boss_max_hp: u64,
}

#[derive(Debug, Clone)]
pub struct LiveClan {
    pub clan: u32,
    pub name: String,
    pub people: u32,
}

/// Buổi đang chạy (trang quản trị): giai đoạn, giờ, từng khu, hai bảng trực tiếp.
#[derive(Debug, Clone)]
pub struct Live {
    pub enabled: bool,
    pub phase: u8,
    pub phase_end: u64,
    pub week: i64,
    pub open_at: u64,
    pub start_at: u64,
    pub switch_at: u64,
    pub end_at: u64,
    /// Sổ của tuần nào đang giữ (`None`: không có buổi đang chạy).
    pub book_week: Option<i64>,
    pub people: u32,
    pub duels: u32,
    pub zones: Vec<LiveZone>,
    pub boss: Vec<BoardRow>,
    pub pk: Vec<BoardRow>,
}

/// Ảnh chụp buổi đang chạy cho trang quản trị.
pub fn live(shared: &Shared) -> Live {
    let cat = shared.cat();
    let r = &cat.clan_war;
    let now = (shared.clock)();
    let week = week_of(now);
    let here = shared.presence.on_map(r.map);
    let names: HashMap<u32, String> = {
        let st = shared.clan_war.state();
        st.tags.values().map(|t| (t.id, t.name.clone())).collect()
    };
    let n = r.zones.min(rules::ZONES_MAX);
    let zones_live = (0..n)
        .map(|z| {
            let mut clans: Vec<LiveClan> = Vec::new();
            for p in here.iter().filter(|p| p.zone == z) {
                match clans.iter_mut().find(|c| c.clan == p.camp) {
                    Some(c) => c.people += 1,
                    None => clans.push(LiveClan {
                        clan: p.camp,
                        name: names.get(&p.camp).cloned().unwrap_or_default(),
                        people: 1,
                    }),
                }
            }
            clans.sort_by(|a, b| b.people.cmp(&a.people).then(a.clan.cmp(&b.clan)));
            let hp = shared
                .map_bosses
                .lock()
                .unwrap_or_else(|e| e.into_inner())
                .live_hp(r.boss_spawn, z);
            LiveZone {
                zone: z,
                people: clans.iter().map(|c| c.people).sum(),
                clans,
                boss_hp: hp,
                boss_max_hp: r.boss_hp as u64,
            }
        })
        .collect();
    let st = shared.clan_war.state();
    let (boss, pk) = st.book.as_ref().map_or((Vec::new(), Vec::new()), |b| {
        (b.board(Board::Boss), b.board(Board::Pk))
    });
    Live {
        enabled: r.enabled,
        phase: r.phase(now).id(),
        phase_end: r.phase_end(now),
        week,
        open_at: r.open_at(week),
        start_at: r.start_at(week),
        switch_at: r.switch_at(week),
        end_at: r.end_at(week),
        book_week: st.book.as_ref().map(|b| b.week),
        people: here.len() as u32,
        duels: shared.clan_war.running_duels() as u32,
        zones: zones_live,
        boss,
        pk,
    }
}
