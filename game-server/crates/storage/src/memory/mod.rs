//! `Store` trong bộ nhớ (mất khi tắt), cho test và chạy thử.

mod activity;
mod admin;
mod alerts;
mod announce;
mod arena;
mod boss;
mod clan;
mod clan_war;
mod config;
mod device;
mod donate;
mod email;
mod friends;
mod gift;
mod gold_bar;
mod history;
mod login_tokens;
mod mail;
mod market;
mod metrics;
mod package_guard;
mod ranking;
mod referral;
mod register_guard;
mod restore;
mod snow;
mod social;
mod spend;
mod stats;
mod topup;

use std::collections::{BTreeMap, HashMap};
use std::sync::Mutex;

use game_core::model::{
    name_key, Account, BagItem, Character, Daily, Equipped, OwnedTitle, Player, QuestProgress,
    SkillLevel, Welfare,
};

use crate::{BoxFuture, Store, StoreError, Update};

#[derive(Default)]
pub struct MemoryStore {
    inner: Mutex<Memory>,
    /// Hòm thư, Chợ trời (`mail.rs`, `market.rs`). Thứ tự khoá: `inner` (trong `update_player`) → `market` → `mail`.
    pub(crate) mail: Mutex<mail::MemoryMail>,
    pub(crate) market: Mutex<market::MemoryMarket>,
    /// Lịch sử trận và đồ (`history.rs`); khoá riêng, không giữ cùng khoá khác.
    pub(crate) history: Mutex<history::MemoryHistory>,
    /// Lô mã quà tặng (`gift.rs`). Thứ tự khoá: `inner` → `gift` → `mail`.
    pub(crate) gift: Mutex<gift::MemoryGift>,
    /// Số liệu vận hành (`metrics.rs`); khoá riêng, không giữ cùng khoá khác.
    pub(crate) metrics: Mutex<metrics::MemoryMetrics>,
    /// Thông báo hẹn giờ (`announce.rs`); khoá riêng, không giữ cùng khoá khác.
    pub(crate) announce: Mutex<announce::MemoryAnnounce>,
    /// Lịch sử phiên boss thế giới (`boss.rs`), theo mã; khoá riêng, không giữ cùng khoá khác.
    pub(crate) boss: Mutex<Vec<game_core::boss::Record>>,
    /// Hoàn đồ (`restore.rs`). Thứ tự khoá: `restores` → `mail`.
    pub(crate) restores: Mutex<Vec<crate::RestoreRecord>>,
    /// Cảnh báo bất thường (`alerts.rs`); khoá riêng, không giữ cùng khoá khác.
    pub(crate) alerts: Mutex<Vec<game_core::alerts::Alert>>,
    /// Thanh vàng (`gold_bar.rs`): ngày nhận thưởng lần đầu của tài khoản, lịch sử đổi. Thứ tự khoá: `inner` → `gold_bar`.
    pub(crate) gold_bar: Mutex<gold_bar::MemoryGoldBar>,
    /// Giao dịch ủng hộ (`donate.rs`); khoá riêng, không giữ cùng khoá khác.
    pub(crate) donations: Mutex<Vec<game_core::donate::Donation>>,
    /// Quà mốc tích luỹ đã gửi (tính năng cũ, chỉ đọc; `donate.rs`); khoá riêng, không giữ cùng khoá khác.
    pub(crate) donate_milestones: Mutex<Vec<crate::MilestoneGrant>>,
    /// Khoá webhook đặt trên trang quản trị (`donate.rs`); khoá riêng, không giữ cùng khoá khác.
    pub(crate) donate_key: Mutex<Option<crate::WebhookKeyRow>>,
    /// Mã giới thiệu (`referral.rs`). Thứ tự khoá: `inner` → `referral`.
    pub(crate) referral: Mutex<referral::MemoryReferral>,
    /// Tranh Bá Sứ Quân (`clan_war.rs`); khoá riêng, không giữ cùng khoá khác.
    pub(crate) clan_war: Mutex<clan_war::MemoryClanWar>,
    /// Báo cáo thiết bị mới nhất theo nhân vật (`device.rs`); khoá riêng, không giữ cùng khoá khác.
    pub(crate) devices: Mutex<HashMap<i64, game_core::device::DeviceRecord>>,
    /// Máy có gói của nhóm App nguy hiểm theo `device_key` (`package_guard.rs`); khoá riêng, không giữ cùng khoá khác.
    pub(crate) package_hits: Mutex<HashMap<String, game_core::package_guard::PackageHit>>,
    /// Cấu hình gửi email (`email.rs`); khoá riêng, không giữ cùng khoá khác.
    pub(crate) email: Mutex<Option<crate::EmailSettingsRow>>,
    /// Số thư đã gửi theo (dịch vụ, ngày UTC) (`email.rs`); khoá riêng.
    pub(crate) email_sends: Mutex<BTreeMap<(usize, i64), u32>>,
    /// Luật xác minh Gmail (`email.rs`); khoá riêng, không giữ cùng khoá khác.
    pub(crate) verify: Mutex<Option<crate::VerifySettingsRow>>,
    /// Chống lập nick (`register_guard.rs`); khoá riêng, không giữ cùng khoá khác.
    pub(crate) guard: Mutex<register_guard::MemoryGuard>,
    /// Mã ghi nhớ máy (`login_tokens.rs`). Thứ tự khoá: `inner` → `login_tokens`.
    pub(crate) login_tokens: Mutex<Vec<login_tokens::MemoryLoginToken>>,
    /// Thử lỗi database (test): bật thì `arena_entries` trả `StoreError::Backend`.
    #[cfg(feature = "fail-points")]
    pub fail_arena_entries: std::sync::atomic::AtomicBool,
    /// Thử ghi sứ quân mất kết nối (test, docs/rules/clan.md#ghi-và-mất-kết-nối): lần `clan_commit` /
    /// `clan_commit_grant` tới trả `StoreError::Backend` — 1 trước khi ghi, 2 sau khi đã ghi (mất trả lời của `COMMIT`); dùng
    /// xong về 0.
    #[cfg(feature = "fail-points")]
    pub fail_clan_commit: std::sync::atomic::AtomicU8,
    /// Thử lỗi database (test): bật thì `clan_load` trả `StoreError::Backend`.
    #[cfg(feature = "fail-points")]
    pub fail_clan_load: std::sync::atomic::AtomicBool,
    /// Thử lần ghi sứ quân chậm (test): lần `clan_commit` tới chờ xong tương lai này rồi mới ghi (dùng một lần). Test giữ
    /// đầu kia để thả, và kiểm trong lúc đó việc khác không phải chờ (docs/rules/clan.md#ghi-và-mất-kết-nối).
    #[cfg(feature = "fail-points")]
    pub clan_commit_gate: Mutex<Option<crate::BoxFuture<'static, ()>>>,
    /// Thử lần gửi thư chậm (test): lần `send_mail` tới chờ xong tương lai này rồi mới gửi (dùng một lần). Test giữ đầu
    /// kia để thả, và kiểm trong lúc đó lệnh sứ quân không phải chờ thư thưởng (docs/rules/clan.md#ghi-và-mất-kết-nối).
    #[cfg(feature = "fail-points")]
    pub send_mail_gate: Mutex<Option<crate::BoxFuture<'static, ()>>>,
    /// Thử cột JSON hỏng của Tranh Bá (test): `clan_war_result` của tuần này trả `StoreError::Backend` như bản PostgreSQL
    /// khi cột `pending` không đọc được; 0 là tắt.
    #[cfg(feature = "fail-points")]
    pub fail_clan_war_result: std::sync::atomic::AtomicI64,
}

#[derive(Default)]
struct Memory {
    accounts: HashMap<String, Account>,
    characters: Vec<Character>,
    bags: HashMap<i64, Vec<BagItem>>,
    quests: HashMap<i64, Vec<QuestProgress>>,
    equipment: HashMap<i64, Vec<Equipped>>,
    skills: HashMap<i64, Vec<SkillLevel>>,
    daily: HashMap<i64, Daily>,
    /// Mốc của Bảng xếp hạng (`ranking.rs`).
    stamps: HashMap<i64, ranking::Stamps>,
    welfare: HashMap<i64, Welfare>,
    /// Sổ danh hiệu (bảng `character_titles`), theo mã danh hiệu.
    titles: HashMap<i64, Vec<OwnedTitle>>,
    /// Kho đồ (bảng `stash_items`).
    stash: HashMap<i64, Vec<BagItem>>,
    /// Điểm tuần Đấu Trường xếp hạng (`arena.rs`).
    arena: HashMap<i64, game_core::arena::ranked::Standing>,
    /// Tuần đã trả xong thư thưởng tuần Đấu Trường.
    arena_weeks_paid: std::collections::HashSet<i64>,
    /// Phần thưởng khiêu chiến (bảng `duel_prizes`); mã dòng là vị trí + 1.
    duel_prizes: Vec<arena::DuelPrize>,
    /// Bạn bè (`friends.rs`): mã người trong danh sách của từng nhân vật, theo thứ tự thêm.
    friends: HashMap<i64, Vec<i64>>,
    /// Chặn chat (`social.rs`): mã người bị chặn của từng nhân vật, theo thứ tự chặn.
    blocks: HashMap<i64, Vec<i64>>,
    /// Báo cáo (`social.rs`): một dòng cho mỗi cặp người báo, người bị báo.
    reports: Vec<social::Reported>,
    /// Lịch sử thao tác quản trị (`admin.rs`).
    audit: Vec<crate::AuditEntry>,
    config: Vec<crate::ConfigVersion>,
    /// Tài khoản quản trị (`admin.rs`), theo mã.
    admin_accounts: Vec<crate::AdminAccount>,
    /// Refresh token của trang quản trị (`admin.rs`).
    admin_refresh: Vec<crate::AdminRefresh>,
    /// Sứ quân (`clan.rs`) theo mã, thời gian chờ sau khi rời.
    clans: std::collections::BTreeMap<u32, game_core::clan::Clan>,
    clan_waits: HashMap<i64, u64>,
    /// Mã sứ quân cấp gần nhất (như sequence `clan_id_seq`, migration 0053).
    clan_seq: u32,
}

impl Store for MemoryStore {
    fn find_account<'a>(
        &'a self,
        username: &'a str,
    ) -> BoxFuture<'a, Result<Option<Account>, StoreError>> {
        let found = self.inner.lock().unwrap().accounts.get(username).cloned();
        Box::pin(async move { Ok(found) })
    }

    fn insert_account(&self, account: Account) -> BoxFuture<'_, Result<(), StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let r = if m.accounts.contains_key(&account.username) {
            Err(StoreError::UsernameTaken)
        } else {
            m.accounts.insert(account.username.clone(), account);
            Ok(())
        };
        Box::pin(async move { r })
    }

    fn character<'a>(
        &'a self,
        username: &'a str,
    ) -> BoxFuture<'a, Result<Option<Character>, StoreError>> {
        let found = self
            .inner
            .lock()
            .unwrap()
            .characters
            .iter()
            .find(|c| c.username == username)
            .cloned();
        Box::pin(async move { Ok(found) })
    }

    fn insert_character(
        &self,
        mut character: Character,
        bag: Vec<BagItem>,
    ) -> BoxFuture<'_, Result<Character, StoreError>> {
        let mut m = self.inner.lock().unwrap();
        let key = name_key(&character.name);
        let r = if m
            .characters
            .iter()
            .any(|c| c.username == character.username)
        {
            Err(StoreError::HasCharacter)
        } else if m.characters.iter().any(|c| name_key(&c.name) == key) {
            Err(StoreError::NameTaken)
        } else {
            character.id = m.characters.len() as i64 + 1;
            m.bags.insert(character.id, bag);
            ranking::created(&mut m.stamps, character.id);
            m.characters.push(character.clone());
            Ok(character)
        };
        Box::pin(async move { r })
    }

    fn bag(&self, character_id: i64) -> BoxFuture<'_, Result<Vec<BagItem>, StoreError>> {
        let mut items = self
            .inner
            .lock()
            .unwrap()
            .bags
            .get(&character_id)
            .cloned()
            .unwrap_or_default();
        items.sort_by_key(|i| i.slot);
        Box::pin(async move { Ok(items) })
    }

    fn update_player<'a>(
        &'a self,
        character_id: i64,
        f: Update<'a>,
    ) -> BoxFuture<'a, Result<(), StoreError>> {
        let r = self.with_player(character_id, f);
        Box::pin(async move { r })
    }
}

impl MemoryStore {
    /// Đọc người chơi, chạy `f`, ghi lại; giữ khoá `inner` suốt lúc chạy `f`, như transaction của PgStore.
    pub(crate) fn with_player(
        &self,
        character_id: i64,
        f: impl FnOnce(&mut Player),
    ) -> Result<(), StoreError> {
        let mut m = self.inner.lock().unwrap();
        let Some(i) = m.characters.iter().position(|c| c.id == character_id) else {
            return Err(StoreError::Backend(format!(
                "không có nhân vật {character_id}"
            )));
        };
        let mut p = Player {
            character: m.characters[i].clone(),
            bag: m.bags.get(&character_id).cloned().unwrap_or_default(),
            quests: m.quests.get(&character_id).cloned().unwrap_or_default(),
            equipment: m.equipment.get(&character_id).cloned().unwrap_or_default(),
            skills: m.skills.get(&character_id).cloned().unwrap_or_default(),
            daily: m.daily.get(&character_id).copied().unwrap_or_default(),
            welfare: m.welfare.get(&character_id).cloned().unwrap_or_default(),
            titles: m.titles.get(&character_id).cloned().unwrap_or_default(),
            stash: m.stash.get(&character_id).cloned().unwrap_or_default(),
            outbox: Vec::new(),
        };
        let before = (p.character.level, p.character.fame);
        let old_name = p.character.name.clone();
        f(&mut p);
        // Đổi tên: như chỉ mục `characters_name` của PostgreSQL (không phân biệt hoa thường), trùng người khác thì không ghi gì.
        if p.character.name != old_name {
            let key = name_key(&p.character.name);
            if m.characters
                .iter()
                .any(|c| c.id != character_id && name_key(&c.name) == key)
            {
                return Err(StoreError::NameTaken);
            }
        }
        ranking::stamp(&mut m.stamps, before, &p);
        m.characters[i] = p.character;
        m.bags.insert(character_id, p.bag);
        m.quests.insert(character_id, p.quests);
        m.equipment.insert(character_id, p.equipment);
        m.skills.insert(character_id, p.skills);
        m.daily.insert(character_id, p.daily);
        m.welfare.insert(character_id, p.welfare);
        // Như PostgreSQL: đọc lại theo thứ tự mã danh hiệu.
        p.titles.sort_by_key(|t| t.title);
        m.titles.insert(character_id, p.titles);
        p.stash.sort_by_key(|b| b.slot);
        m.stash.insert(character_id, p.stash);
        // Thư gửi cùng "transaction" (thưởng mốc Lật hình), khoá thư sau khoá nhân vật như `send_mail`.
        if !p.outbox.is_empty() {
            let mut book = self.mail.lock().unwrap();
            for q in p.outbox {
                book.insert(character_id, q.mail, q.at);
            }
        }
        Ok(())
    }
}
