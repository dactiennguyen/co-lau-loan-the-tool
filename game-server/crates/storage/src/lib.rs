//! `Store`, `MemoryStore` (test), `PgStore`; bảng, transaction, thứ tự khoá: `docs/rules/storage.md`.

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
pub mod memory;
mod metrics;
mod package_guard;
pub mod postgres;
mod ranking;
mod referral;
mod register_guard;
mod restore;
mod snow;
mod social;
mod spend;
mod stats;
mod store;
mod topup;

pub use activity::ActivityStore;
pub use admin::{
    like_folded, like_prefix, AdminAccount, AdminRefresh, AdminStore, AmountRange, AuditEntry,
    AuditFilter, AuditPage, CharacterScope, ListingFilter, ListingPage, ListingSort, PlayerFilter,
    PlayerSort, QuestStep, Removed, SearchPage, SearchRow, AUDIT_MAX, LIST_MAX,
};
pub use alerts::{AlertCounts, AlertFilter, AlertStore, Recorded};
pub use announce::AnnounceStore;
pub use arena::{ArenaStore, PrizeHeld, PrizePaid};
pub use boss::{BossStore, BOSS_PAGE_MAX};
pub use clan::{ClanStore, ClanWrite};
pub use clan_war::{ClanWarStore, WarMailRow};
pub use config::{ConfigPage, ConfigStore, ConfigVersion, CONFIG_HISTORY_MAX};
pub use device::DeviceStore;
pub use donate::{
    vn_day_of, AccountMatch, DonateStore, DonationDay, DonationFilter, DonationSet, DonationTotals,
    Donor, MilestoneGrant, NewDonation, WalletCredit, WebhookKeyRow, GIFTED,
};
pub use email::{
    DaySends, EmailSettingsRow, EmailStore, ProviderRow, VerifiedGmail, VerifyCounts, VerifySaved,
    VerifySettingsRow,
};
pub use friends::FriendStore;
pub use game_core::model::name_key;
pub use gift::{
    stat_key, vn_day, BatchCode, Claimed, GiftBatch, GiftClaim, GiftKeyStat, GiftStats, GiftStore,
    BATCH_KEY, GIFT_KEY,
};
pub use gold_bar::{GoldBarFilter, GoldBarRow, GoldBarStore, GoldBarUpdate};
pub use history::{
    device_mates, ActionFilter, ActionRow, ActionStat, BattleRow, DeviceAccount, DropRow, DropStat,
    HistoryBatch, HistoryPage, HistoryStore, IpAccount, ItemRow, ItemStat, JournalRow, LoginDevice,
    LoginFilter, LoginRow, LoginUpdate, Pruned, TrialGroup, TrialStats, HISTORY_PAGE_MAX,
    RESULT_FLED, RESULT_LOST, RESULT_WON,
};
pub use login_tokens::{LoginTokenStore, LoginTokenUse, NewLoginToken};
pub use mail::MailStore;
pub use market::MarketStore;
pub use memory::MemoryStore;
pub use metrics::{Cohort, DayCount, MetricsStore, ONLINE_KEEP_MS};
pub use package_guard::{PackageHitFilter, PackageHitStore, PACKAGE_HITS_PAGE_MAX};
pub use postgres::PgStore;
pub use ranking::RankingStore;
pub use referral::{
    Invited, InvitedList, ReferralAdd, ReferralCredit, ReferralGrant, ReferralLink, ReferralPerson,
    ReferralRow, ReferralStats, ReferralStore, ReferralTop,
};
pub use register_guard::{GuardSettingsRow, GuardStore, Signup, SIGNUP_KEEP_MS};
pub use restore::{RestoreRecord, RestoreStore};
pub use snow::{SnowNeeds, SnowStats, SnowStore};
pub use social::SocialStore;
pub use spend::{SpendNeed, SpendStats, SpendStore};
pub use stats::{
    vn_bucket, Economy, ListedDay, MoneyFlow, MoneyHolder, PlayerBattles, PlayerFlow, PlayerFlows,
    Sale, StatsStore, SALES_MAX, VN_OFFSET_MS,
};
pub use store::{BoxFuture, Store, StoreError, Update};
pub use topup::TopupStore;
