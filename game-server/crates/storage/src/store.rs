//! Trait `Store`: tài khoản, nhân vật, mọi thao tác đổi người chơi trong một transaction (`docs/rules/storage.md`).

use std::future::Future;
use std::pin::Pin;

use game_core::model::{Account, BagItem, Character, Player};

use crate::{
    ActivityStore, AdminStore, AlertStore, AnnounceStore, ArenaStore, BossStore, ClanStore,
    ClanWarStore, ConfigStore, DeviceStore, DonateStore, EmailStore, FriendStore, GiftStore,
    GoldBarStore, GuardStore, HistoryStore, LoginTokenStore, MailStore, MarketStore, MetricsStore,
    PackageHitStore, RankingStore, ReferralStore, RestoreStore, SnowStore, SocialStore, SpendStore,
    StatsStore, TopupStore,
};

pub type BoxFuture<'a, T> = Pin<Box<dyn Future<Output = T> + Send + 'a>>;

pub type Update<'a> = Box<dyn FnOnce(&mut Player) + Send + 'a>;

#[derive(Debug, Clone, PartialEq, Eq)]
pub enum StoreError {
    UsernameTaken,
    HasCharacter,
    NameTaken,
    /// Lỗi của database; nội dung chỉ ghi log, không gửi cho người chơi.
    Backend(String),
}

/// Hòm thư, Chợ trời, Bảng xếp hạng, quản trị, cấu hình, bạn bè, chặn chat và lịch sử nằm trong `Store` để `Arc<dyn Store>` có đủ.
pub trait Store:
    Send
    + Sync
    + MailStore
    + MarketStore
    + RankingStore
    + AdminStore
    + ConfigStore
    + FriendStore
    + GiftStore
    + HistoryStore
    + ActivityStore
    + MetricsStore
    + SocialStore
    + StatsStore
    + AnnounceStore
    + RestoreStore
    + AlertStore
    + ArenaStore
    + ClanStore
    + DonateStore
    + BossStore
    + GoldBarStore
    + DeviceStore
    + PackageHitStore
    + EmailStore
    + SpendStore
    + TopupStore
    + SnowStore
    + ReferralStore
    + ClanWarStore
    + GuardStore
    + LoginTokenStore
{
    fn find_account<'a>(
        &'a self,
        username: &'a str,
    ) -> BoxFuture<'a, Result<Option<Account>, StoreError>>;
    /// Một bước (kiểm trùng tên cùng lúc).
    fn insert_account(&self, account: Account) -> BoxFuture<'_, Result<(), StoreError>>;
    fn character<'a>(
        &'a self,
        username: &'a str,
    ) -> BoxFuture<'a, Result<Option<Character>, StoreError>>;
    /// Một bước: mỗi tài khoản một nhân vật, tên không trùng. Trả nhân vật đã có `id`.
    fn insert_character(
        &self,
        character: Character,
        bag: Vec<BagItem>,
    ) -> BoxFuture<'_, Result<Character, StoreError>>;
    fn bag(&self, character_id: i64) -> BoxFuture<'_, Result<Vec<BagItem>, StoreError>>;
    /// Một transaction giữ khoá dòng nhân vật: không nhận thưởng hai lần, không ghi đè lên nhau.
    fn update_player<'a>(
        &'a self,
        character_id: i64,
        f: Update<'a>,
    ) -> BoxFuture<'a, Result<(), StoreError>>;
}
