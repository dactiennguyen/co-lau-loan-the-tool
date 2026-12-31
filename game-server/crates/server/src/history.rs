//! Ghi lịch sử trận và nhận, mất đồ (docs/rules/admin.md#lịch-sử-trận-và-đồ), Lịch sử đập, mở, đăng nhập, Nhật ký
//! nhân vật. Việc xử lý gói chỉ đẩy dòng vào một hàng đợi có hạn (`try_send`, không chờ); `tasks/history.rs` gom lô rồi
//! ghi database. Hàng đợi đầy thì bỏ dòng và đếm (`dropped`), không chặn game.

use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Mutex;

use tokio::sync::mpsc;

use game_core::history::{Action, Delta, JournalEntry, LoginChannel, LoginResult, SessionEnd};
use game_protocol::c2s;
use game_storage::{ActionRow, BattleRow, ItemRow, JournalRow, LoginRow, LoginUpdate};

/// Số dòng tối đa đang chờ ghi.
pub const QUEUE: usize = 20_000;

#[derive(Debug)]
pub enum Entry {
    Battle(BattleRow),
    Items(Vec<ItemRow>),
    Action(ActionRow),
    Login(LoginRow),
    LoginUpdate(LoginUpdate),
    Journal(Vec<JournalRow>),
    /// Server đang dừng (`Recorder::close`): task ghi đóng hàng đợi, ghi nốt các dòng đã vào rồi dừng.
    Stop,
}

impl Entry {
    pub fn rows(&self) -> usize {
        match self {
            Entry::Stop => 0,
            Entry::Battle(_) | Entry::Action(_) | Entry::Login(_) | Entry::LoginUpdate(_) => 1,
            Entry::Items(v) => v.len(),
            Entry::Journal(v) => v.len(),
        }
    }
}

#[derive(Debug)]
pub struct Recorder {
    tx: mpsc::Sender<Entry>,
    rx: Mutex<Option<mpsc::Receiver<Entry>>>,
    dropped: AtomicU64,
    written: AtomicU64,
    /// Mã lần đăng nhập kế tiếp: giờ khởi động × 2^20 + số thứ tự, không trùng giữa các lần chạy server.
    sessions: AtomicU64,
}

impl Default for Recorder {
    fn default() -> Self {
        let (tx, rx) = mpsc::channel(QUEUE);
        Self {
            tx,
            rx: Mutex::new(Some(rx)),
            dropped: AtomicU64::new(0),
            written: AtomicU64::new(0),
            sessions: AtomicU64::new(game_core::common::time::now_ms() << 20),
        }
    }
}

impl Recorder {
    fn push(&self, e: Entry) {
        let n = e.rows() as u64;
        if self.tx.try_send(e).is_err() {
            self.dropped.fetch_add(n, Ordering::Relaxed);
        }
    }

    pub fn battle(&self, row: BattleRow) {
        self.push(Entry::Battle(row));
    }

    /// Các dòng được, mất của một thao tác; rỗng thì không ghi gì.
    pub fn items(&self, character_id: i64, source: &str, at: u64, deltas: Vec<Delta>) {
        if deltas.is_empty() {
            return;
        }
        let rows = deltas
            .into_iter()
            .map(|d| ItemRow {
                id: 0,
                at,
                character_id,
                item_id: d.item_id,
                qty: d.qty,
                source: source.to_string(),
                roll: d.roll,
                quality: d.quality,
                plus: d.plus,
                element: Some(d.element),
                locked: Some(d.locked),
                term: d.term,
                balance_after: d.balance_after,
                gems: d.gems,
            })
            .collect();
        self.push(Entry::Items(rows));
    }

    /// Một dòng Lịch sử đập, mở (việc đã làm xong).
    pub fn action(&self, character_id: i64, at: u64, action: Action) {
        self.push(Entry::Action(ActionRow {
            id: 0,
            at,
            character_id,
            name: String::new(),
            action,
        }));
    }

    /// Mã cho một lần đăng nhập thành công (`LoginRow::session`).
    pub fn new_session(&self) -> i64 {
        (self.sessions.fetch_add(1, Ordering::Relaxed) & i64::MAX as u64) as i64
    }

    pub fn login(&self, row: LoginRow) {
        self.push(Entry::Login(row));
    }

    pub fn login_update(&self, u: LoginUpdate) {
        self.push(Entry::LoginUpdate(u));
    }

    /// Lần đăng nhập `session` kết thúc lúc `at`.
    pub fn login_end(&self, session: i64, at: u64, (reason, note): (SessionEnd, Option<String>)) {
        self.login_update(LoginUpdate::End {
            session,
            at,
            reason,
            note,
        });
    }

    /// Các việc của Nhật ký nhân vật từ một thao tác; rỗng thì không ghi gì.
    pub fn journal(&self, character_id: i64, source: &str, at: u64, entries: Vec<JournalEntry>) {
        if entries.is_empty() {
            return;
        }
        let rows = entries
            .into_iter()
            .map(|e| JournalRow {
                id: 0,
                at,
                character_id,
                kind: e.kind,
                source: source.to_string(),
                detail: e.detail,
            })
            .collect();
        self.push(Entry::Journal(rows));
    }

    /// Lấy đầu đọc của hàng đợi (một lần, cho task ghi).
    pub(crate) fn take_receiver(&self) -> Option<mpsc::Receiver<Entry>> {
        self.rx.lock().unwrap_or_else(|e| e.into_inner()).take()
    }

    /// Lúc dừng server (`net::serve`, sau khi mọi kết nối đã rời game): báo task ghi ghi nốt mọi dòng đã vào hàng đợi
    /// rồi dừng. Dòng tới sau dấu này bị bỏ và đếm vào `dropped`. Hàng đợi đang đầy thì chờ task ghi lấy bớt.
    pub(crate) async fn close(&self) {
        let _ = self.tx.send(Entry::Stop).await;
    }

    pub(crate) fn wrote(&self, n: u64) {
        self.written.fetch_add(n, Ordering::Relaxed);
    }

    pub(crate) fn lost(&self, n: u64) {
        self.dropped.fetch_add(n, Ordering::Relaxed);
    }

    /// Số dòng đã bỏ (hàng đợi đầy hay database lỗi) từ lúc chạy.
    pub fn dropped(&self) -> u64 {
        self.dropped.load(Ordering::Relaxed)
    }

    pub fn written(&self) -> u64 {
        self.written.load(Ordering::Relaxed)
    }

    pub fn queued(&self) -> usize {
        QUEUE - self.tx.capacity()
    }
}

/// Tên tài khoản trong một dòng lịch sử đăng nhập giữ tối đa chừng này ký tự: tên thật dài nhất `USERNAME_MAX`, dư một
/// ít để còn thấy người gọi đã gõ gì.
pub const LOGIN_NAME_MAX: usize = game_core::rules::USERNAME_MAX + 14;

/// Tên ghi vào lịch sử đăng nhập. Lần đăng nhập không được ghi nguyên chuỗi client gửi (mới chỉ cắt khoảng trắng, đổi
/// chữ thường; gói Login, LoginToken và JSON của web đều cho gửi ký tự bất kỳ, dài tới cả gói): bỏ ký tự điều khiển và
/// cắt còn `LOGIN_NAME_MAX` ký tự. PostgreSQL không nhận byte 0 trong TEXT và không lập chỉ mục được một tên quá dài;
/// một dòng như thế làm hỏng cả lô lịch sử đang ghi (các dòng của người khác trong cùng lô mất theo).
fn login_name(username: String) -> String {
    let clean = |c: &char| !c.is_control();
    if username.chars().count() <= LOGIN_NAME_MAX && username.chars().all(|c| clean(&c)) {
        return username;
    }
    username
        .chars()
        .filter(clean)
        .take(LOGIN_NAME_MAX)
        .collect()
}

/// Một dòng lịch sử đăng nhập mới (chưa vào game, chưa ra). `username` có thể là chuỗi client gửi: ghi qua `login_name`.
pub fn login_row(
    at: u64,
    username: String,
    channel: LoginChannel,
    result: LoginResult,
    ip: std::net::IpAddr,
    protocol: Option<u16>,
    session: Option<i64>,
) -> LoginRow {
    LoginRow {
        id: 0,
        at,
        username: login_name(username),
        channel,
        result,
        ip: ip.to_canonical().to_string(),
        protocol,
        session,
        character_id: None,
        character_name: None,
        entered_at: None,
        ended_at: None,
        end_reason: None,
        end_note: None,
        device: None,
    }
}

/// Phiên dừng vì đâu, theo kết quả của vòng xử lý gói (`net::handle`), kèm câu đã gửi client nếu có.
pub fn session_end(r: &crate::error::SessionResult) -> (SessionEnd, Option<String>) {
    use crate::error::SessionError as E;
    match r {
        Ok(()) => (SessionEnd::Quit, None),
        Err(E::Io(_)) => (SessionEnd::Disconnected, None),
        Err(E::WriteTimeout) => (SessionEnd::Timeout, None),
        Err(E::Idle) => (SessionEnd::Idle, None),
        Err(E::Refused(m)) => (SessionEnd::Refused, Some(m.clone())),
        Err(E::Kicked(m)) => (SessionEnd::Kicked, Some(m.clone())),
    }
}

/// Nguồn của các thao tác trong trận (Nhật ký nhân vật không ghi EXP của chúng: đã ở lịch sử trận).
pub const BATTLE: &str = "battle";
/// Nguồn của việc quản trị viên làm.
pub const ADMIN: &str = "admin";
/// Nguồn của thưởng đổi khi thanh vàng đầy (`handlers/gold_bar.rs`); không gói nào của client có nguồn này.
pub const GOLD_BAR: &str = "gold_bar";
/// Nguồn của Đổi Xu và Đổi vật phẩm ở menu Điểm năng động (`handlers/elder.rs`, NpcChoose).
pub const ACTIVITY: &str = "activity";
/// Nguồn của Kim ủng hộ cộng thẳng vào nhân vật (`donate.rs`, `[donate] via_mail = false`).
pub const DONATE: &str = "donate";
/// Nguồn của thưởng mã giới thiệu cộng thẳng vào nhân vật (`referral.rs`, `[referral] via_mail = false`).
pub const REFERRAL: &str = "referral";

/// Nguồn của phần thưởng Khiêu chiến: góp lúc vào trận, nhận lúc thắng, hoàn (`handlers/arena/prize.rs`).
pub const DUEL: &str = "duel";

/// Nguồn của Đổi tên, Ngoại hình (gói Profile, docs/rules/profile.md): tiền đã trả, dòng Nhật ký `rename`, `look`.
pub const PROFILE: &str = "profile";

/// Nguồn của Đổi Kim ở menu Hương Lão (NpcChoose), như gói KimExchange.
pub const EXCHANGE: &str = "exchange";

/// Nguồn của một thao tác theo gói đang xử lý.
pub fn source(op: u16) -> &'static str {
    match op {
        c2s::CHALLENGE | c2s::BATTLE_MOVE | c2s::FLEE | c2s::BATTLE_SKILL => BATTLE,
        c2s::USE_ITEM | c2s::USE_MANY => "use",
        c2s::EQUIP | c2s::UNEQUIP => "equip",
        c2s::SELL => "sell",
        c2s::DROP_ITEM => "discard",
        c2s::REPAIR => "repair",
        c2s::ADD_POINTS | c2s::LEARN_SKILL => "skill",
        c2s::TALK_NPC
        | c2s::MOVE
        | c2s::USE_PORTAL
        | c2s::OPEN_PANEL
        | c2s::WORLD_MAP
        | c2s::ENTER_REGION => "quest",
        c2s::DAILY_MENU | c2s::DAILY_ACTION => "daily",
        c2s::PICK_UP => "pickup",
        c2s::OPEN_SHOP | c2s::BUY => "shop",
        c2s::SMITH_UPGRADE..=c2s::SMITH_TRANSMUTE
        | c2s::SMITH_REELEMENT
        | c2s::SMITH_RING_MERGE
        | c2s::SMITH_SPIRIT
        | c2s::SMITH_CHARM
        | c2s::SMITH_GEAR_WASH
        | c2s::SMITH_GEM => "smith",
        c2s::KIM_MENU | c2s::KIM_EXCHANGE => EXCHANGE,
        c2s::MAIL_SEND | c2s::MAIL_SENT_LIST => "mail_send",
        c2s::MAIL_LIST..=c2s::MAIL_DELETE_SPENT => "mail",
        c2s::MARKET_OPEN..=c2s::MARKET_SEARCH => "market",
        c2s::WELFARE_OPEN..=c2s::WELFARE_CLAIM => "welfare",
        c2s::GIFT_CODE => "giftcode",
        c2s::CRAFT_LIST | c2s::CRAFT => "craft",
        c2s::OPEN_ITEM..=c2s::OPEN_PICK => "open",
        c2s::LUCKY_FLIP => "lucky",
        c2s::SPEND_CLAIM => "spend",
        c2s::TOPUP_CLAIM => "topup",
        c2s::STASH => "stash",
        c2s::SNOW => "snow",
        c2s::ZONE_LIST | c2s::ZONE_SWITCH => "zone",
        c2s::ENTER_GAME | c2s::CREATE_CHARACTER => "login",
        c2s::CLAN => "clan",
        c2s::PROFILE => PROFILE,
        c2s::TRIALS => "trials",
        _ => "other",
    }
}

/// Mọi nguồn có thể có (lọc trên trang quản trị), cộng `admin` (quản trị viên sửa).
pub const SOURCES: &[&str] = &[
    "battle",
    "pickup",
    "shop",
    "sell",
    "smith",
    "exchange",
    "craft",
    "open",
    "lucky",
    "spend",
    "topup",
    "stash",
    "snow",
    "use",
    "repair",
    "discard",
    "mail",
    "mail_send",
    "market",
    "quest",
    "daily",
    "welfare",
    "giftcode",
    "skill",
    "equip",
    "zone",
    "login",
    "clan",
    "gold_bar",
    "activity",
    "donate",
    "referral",
    "duel",
    "clan_war",
    "profile",
    "trials",
    "admin",
    "other",
];

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn full_queue_counts_dropped() {
        let r = Recorder::default();
        let row = |i: u32| Delta {
            item_id: i,
            qty: 1,
            plus: 0,
            quality: 0,
            roll: 0,
            element: 0,
            locked: false,
            balance_after: 1,
            term: Default::default(),
            gems: Default::default(),
        };
        for i in 0..QUEUE as u32 + 3 {
            r.items(1, "shop", 0, vec![row(i)]);
        }
        assert_eq!((r.queued(), r.dropped()), (QUEUE, 3));
        r.items(1, "shop", 0, Vec::new());
        assert_eq!(r.dropped(), 3);
    }

    #[test]
    fn a_login_row_never_keeps_control_characters_or_an_endless_name() {
        let row = |name: &str| {
            let ip = std::net::IpAddr::from([203, 0, 113, 7]);
            login_row(
                1,
                name.to_string(),
                LoginChannel::Game,
                LoginResult::Wrong,
                ip,
                Some(19),
                None,
            )
            .username
        };
        // Tên thường (kể cả dài đúng mức của tên tài khoản, có dấu): giữ nguyên.
        let longest = "a".repeat(game_core::rules::USERNAME_MAX);
        for name in ["", "tester_01", "nguyễn văn an", longest.as_str()] {
            assert_eq!(row(name), name);
        }
        // Byte 0 và ký tự điều khiển khác: bỏ.
        assert_eq!(row("an\0_01"), "an_01");
        assert_eq!(row("\0"), "");
        assert_eq!(row("a\u{1}b\tc\r\nd\u{7f}e\u{85}f"), "abcdef");
        // Quá dài: cắt theo ký tự (không cắt giữa một chữ có dấu), ký tự điều khiển không tính vào phần giữ lại.
        assert_eq!(row(&"x".repeat(60_000)), "x".repeat(LOGIN_NAME_MAX));
        assert_eq!(row(&"ế".repeat(500)), "ế".repeat(LOGIN_NAME_MAX));
        let mixed = format!("{}{}", "\0".repeat(100), "y".repeat(100));
        assert_eq!(row(&mixed), "y".repeat(LOGIN_NAME_MAX));
    }

    #[test]
    fn every_source_is_listed() {
        for op in 0..=300u16 {
            assert!(SOURCES.contains(&source(op)), "{op}");
        }
    }
}
