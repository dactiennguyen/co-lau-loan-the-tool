//! Ghi lịch sử trận và nhận, mất đồ (docs/rules/admin.md#lịch-sử-trận-và-đồ). Việc xử lý gói chỉ đẩy dòng vào một
//! hàng đợi có hạn (`try_send`, không chờ); `tasks/history.rs` gom lô rồi ghi database. Hàng đợi đầy thì bỏ dòng và
//! đếm (`dropped`), không chặn game.

use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Mutex;

use tokio::sync::mpsc;

use game_core::history::Delta;
use game_protocol::c2s;
use game_storage::{BattleRow, ItemRow};

/// Số dòng tối đa đang chờ ghi.
pub const QUEUE: usize = 20_000;

#[derive(Debug)]
pub enum Entry {
    Battle(BattleRow),
    Items(Vec<ItemRow>),
}

impl Entry {
    pub fn rows(&self) -> usize {
        match self {
            Entry::Battle(_) => 1,
            Entry::Items(v) => v.len(),
        }
    }
}

#[derive(Debug)]
pub struct Recorder {
    tx: mpsc::Sender<Entry>,
    rx: Mutex<Option<mpsc::Receiver<Entry>>>,
    dropped: AtomicU64,
    written: AtomicU64,
}

impl Default for Recorder {
    fn default() -> Self {
        let (tx, rx) = mpsc::channel(QUEUE);
        Self {
            tx,
            rx: Mutex::new(Some(rx)),
            dropped: AtomicU64::new(0),
            written: AtomicU64::new(0),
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
                balance_after: d.balance_after,
            })
            .collect();
        self.push(Entry::Items(rows));
    }

    /// Lấy đầu đọc của hàng đợi (một lần, cho task ghi).
    pub(crate) fn take_receiver(&self) -> Option<mpsc::Receiver<Entry>> {
        self.rx.lock().unwrap_or_else(|e| e.into_inner()).take()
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

/// Nguồn của một thao tác theo gói đang xử lý.
pub fn source(op: u16) -> &'static str {
    match op {
        c2s::CHALLENGE | c2s::BATTLE_MOVE | c2s::FLEE | c2s::BATTLE_SKILL => "battle",
        c2s::USE_ITEM => "use",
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
        | c2s::SMITH_SPIRIT => "smith",
        c2s::LUONG_MENU | c2s::LUONG_EXCHANGE => "exchange",
        c2s::MAIL_SEND | c2s::MAIL_SENT_LIST => "mail_send",
        c2s::MAIL_LIST..=c2s::MAIL_DELETE_SPENT => "mail",
        c2s::MARKET_OPEN..=c2s::MARKET_SEARCH => "market",
        c2s::WELFARE_OPEN..=c2s::WELFARE_CLAIM => "welfare",
        c2s::GIFT_CODE => "giftcode",
        c2s::CRAFT_LIST | c2s::CRAFT => "craft",
        c2s::OPEN_ITEM | c2s::OPEN_FEES => "open",
        c2s::LUCKY_FLIP => "lucky",
        c2s::ZONE_LIST | c2s::ZONE_SWITCH => "zone",
        c2s::ENTER_GAME | c2s::CREATE_CHARACTER => "login",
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
            balance_after: 1,
        };
        for i in 0..QUEUE as u32 + 3 {
            r.items(1, "shop", 0, vec![row(i)]);
        }
        assert_eq!((r.queued(), r.dropped()), (QUEUE, 3));
        r.items(1, "shop", 0, Vec::new());
        assert_eq!(r.dropped(), 3);
    }

    #[test]
    fn every_source_is_listed() {
        for op in 0..=300u16 {
            assert!(SOURCES.contains(&source(op)), "{op}");
        }
    }
}
