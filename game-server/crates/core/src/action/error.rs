use std::fmt;

use strum::EnumIter;

use super::message::{Msg, TEXT_KEY};
use crate::activity::ActivityError;
use crate::arena::ranked::RankedError;
use crate::arena::ArenaError;
use crate::auto::AutoError;
use crate::battle::BattleError;
use crate::boss::BossError;
use crate::characters::CharactersError;
use crate::chat::ChatError;
use crate::clan::{ClanError, ClanWarError};
use crate::craft::CraftError;
use crate::daily::DailyError;
use crate::friends::FriendsError;
use crate::giftcode::GiftCodeError;
use crate::ground::GroundError;
use crate::inventory::InventoryError;
use crate::lucky::LuckyError;
use crate::luyen_nguc::LuyenNgucError;
use crate::mail::MailError;
use crate::market::MarketError;
use crate::open::OpenError;
use crate::pin_lock::PinLockError;
use crate::profile::ProfileError;
use crate::ranking::RankingError;
use crate::rules::AccountError;
use crate::shops::ShopsError;
use crate::smith::SmithError;
use crate::snow::SnowError;
use crate::social::SocialError;
use crate::spend::SpendError;
use crate::stash::StashError;
use crate::titles::TitlesError;
use crate::topup::TopupError;
use crate::travel::TravelError;
use crate::trials::TrialError;
use crate::wallet::Currency;
use crate::welfare::WelfareError;
use crate::zones::ZonesError;

/// Lỗi dùng ở nhiều nghiệp vụ (i18n `common.*`).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum CommonError {
    /// Gói cần đã vào game (có nhân vật) mà chưa vào.
    NotInGame,
    /// Thao tác không làm được trong trận.
    InBattle,
    /// Ô túi trống.
    SlotEmpty,
    /// Mã vật phẩm của món không còn trong world.toml.
    ItemGone,
    NoSuchNpc {
        npc: u32,
    },
    /// Lỗi database hay việc nền của server; chi tiết chỉ ghi log.
    ServerError,
    /// Túi không đủ ô cho đồ nhận về (hòm thư, phúc lợi, lật thẻ, cửa hàng, chợ trời).
    FullBag,
    /// Không đủ tiền (`wallet::pay`).
    NoMoney {
        currency: Currency,
    },
    /// Tiền đã ở mức tối đa, không nhận thêm (`wallet::over_cap`).
    MoneyFull {
        currency: Currency,
    },
    /// NPC ở bản đồ khác (`npc_menu::reach`). `map`, `npc`: tên trong world.toml.
    GoToNpc {
        map: String,
        npc: String,
    },
    /// Đứng xa NPC quá (`npc_menu::reach`).
    TalkCloser {
        npc: String,
    },
    /// Việc có nút đang tắt ở menu NPC (`npc_menu::check`). `label`: chữ trên nút.
    MenuOff {
        label: String,
    },
}

impl Msg for CommonError {
    fn key(&self) -> &'static str {
        match self {
            Self::NotInGame => "common.not_in_game",
            Self::InBattle => "common.in_battle",
            Self::SlotEmpty => "common.slot_empty",
            Self::ItemGone => "common.item_gone",
            Self::NoSuchNpc { .. } => "common.no_such_npc",
            Self::ServerError => "common.server_error",
            Self::FullBag => "common.full_bag",
            Self::NoMoney { .. } => "common.no_money",
            Self::MoneyFull { .. } => "common.money_full",
            Self::GoToNpc { .. } => "common.go_to_npc",
            Self::TalkCloser { .. } => "common.talk_closer",
            Self::MenuOff { .. } => "common.unavailable",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::NoSuchNpc { npc } => vec![("npc", npc.to_string())],
            Self::GoToNpc { map, npc } => vec![("map", map.clone()), ("npc", npc.clone())],
            Self::TalkCloser { npc } => vec![("npc", npc.clone())],
            Self::MenuOff { label } => vec![("label", label.clone())],
            Self::NotInGame
            | Self::InBattle
            | Self::SlotEmpty
            | Self::ItemGone
            | Self::ServerError
            | Self::FullBag
            | Self::NoMoney { .. }
            | Self::MoneyFull { .. } => Vec::new(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::NoMoney { currency } | Self::MoneyFull { currency } => {
                vec![("currency", Box::new(*currency))]
            }
            _ => Vec::new(),
        }
    }
}

/// Thông báo dùng ở nhiều nghiệp vụ (i18n `common.*`).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum CommonNotice {
    /// Lên cấp sau khi nhận kinh nghiệm (trận, nhiệm vụ, nhiệm vụ ngày).
    LevelUp { level: u16 },
    /// Dòng phần thưởng kinh nghiệm (gói QuestDone, nhiệm vụ ngày).
    RewardExp { exp: u64 },
    /// Bấm một việc của NPC mà bản này chưa có; `label`: chữ trên nút (world.toml).
    Unavailable { label: String },
}

impl Msg for CommonNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::LevelUp { .. } => "common.level_up",
            Self::RewardExp { .. } => "common.reward_exp",
            Self::Unavailable { .. } => "common.unavailable",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::LevelUp { level } => vec![("level", level.to_string())],
            Self::RewardExp { exp } => vec![("exp", exp.to_string())],
            Self::Unavailable { label } => vec![("label", label.clone())],
        }
    }
}

/// Gói của client sai (i18n `protocol.*`): server gửi Error rồi đóng kết nối.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ProtocolError {
    /// `packet`: tên gói như trong `protocol/src/opcodes.rs` viết hoa chữ đầu (Challenge, BattleMove…).
    BadLayout { packet: String },
    /// Opcode không có trong nhóm gói đang xử lý.
    UnknownOpcode { opcode: u16 },
    /// Một IP mở quá `GAME_MAX_CONN_PER_IP` kết nối.
    TooManyConnections,
    /// Độ dài khung gói ngoài giới hạn (`len`: số client gửi).
    BadLength { len: u32 },
    /// Gửi gói nhanh hơn giới hạn của kết nối.
    TooFast,
    /// Gói đầu tiên không phải Hello.
    HelloFirst,
    /// Gói trong game khi chưa đăng nhập.
    NotLoggedIn,
    /// Server đang dừng để bảo trì (không phải lỗi của client): câu ghi vào lịch sử đăng nhập của mọi kết nối; không gửi
    /// cho client (đóng không kèm câu để client tự nối lại, `game_server::shutdown`).
    Maintenance,
}

impl Msg for ProtocolError {
    fn key(&self) -> &'static str {
        match self {
            Self::BadLayout { .. } => "protocol.bad_layout",
            Self::UnknownOpcode { .. } => "protocol.unknown_opcode",
            Self::TooManyConnections => "protocol.too_many_connections",
            Self::BadLength { .. } => "protocol.bad_length",
            Self::TooFast => "protocol.too_fast",
            Self::HelloFirst => "protocol.hello_first",
            Self::NotLoggedIn => "protocol.not_logged_in",
            Self::Maintenance => "protocol.maintenance",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::BadLayout { packet } => vec![("packet", packet.clone())],
            Self::UnknownOpcode { opcode } => vec![("opcode", opcode.to_string())],
            Self::BadLength { len } => vec![("len", len.to_string())],
            Self::TooManyConnections
            | Self::TooFast
            | Self::HelloFirst
            | Self::NotLoggedIn
            | Self::Maintenance => Vec::new(),
        }
    }
}

/// Lỗi của một thao tác: server bỏ mọi thay đổi và gửi Notice với câu đã dịch.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum GameError {
    Common(CommonError),
    Protocol(ProtocolError),
    Inventory(InventoryError),
    Shops(ShopsError),
    Market(MarketError),
    Craft(CraftError),
    Ground(GroundError),
    Open(OpenError),
    Ranking(RankingError),
    Mail(MailError),
    GiftCode(GiftCodeError),
    Friends(FriendsError),
    Chat(ChatError),
    Zones(ZonesError),
    Smith(SmithError),
    /// Câu ghép sẵn của nghiệp vụ chưa chuyển sang enum.
    Text(String),
    Battle(BattleError),
    Boss(BossError),
    LuyenNguc(LuyenNgucError),
    Arena(ArenaError),
    Ranked(RankedError),
    Auto(AutoError),
    Daily(DailyError),
    Welfare(WelfareError),
    Activity(ActivityError),
    Lucky(LuckyError),
    Spend(SpendError),
    Topup(TopupError),
    Snow(SnowError),
    Stash(StashError),
    PinLock(PinLockError),
    Travel(TravelError),
    Trials(TrialError),
    Accounts(AccountError),
    Characters(CharactersError),
    Social(SocialError),
    Clan(ClanError),
    ClanWar(ClanWarError),
    Titles(TitlesError),
    Profile(ProfileError),
}

/// Chỉ để `EnumIter` liệt kê được biến thể mang lỗi con (`Box<GameError>`); code nghiệp vụ không dùng.
impl Default for GameError {
    fn default() -> Self {
        Self::Text(String::new())
    }
}

impl GameError {
    /// Câu ghép sẵn, `None` với lỗi đã là enum.
    pub fn as_text(&self) -> Option<&str> {
        match self {
            Self::Text(s) => Some(s),
            _ => None,
        }
    }
}

impl Msg for GameError {
    fn key(&self) -> &'static str {
        match self {
            Self::Common(e) => e.key(),
            Self::Protocol(e) => e.key(),
            Self::Inventory(e) => e.key(),
            Self::Shops(e) => e.key(),
            Self::Market(e) => e.key(),
            Self::Craft(e) => e.key(),
            Self::Ground(e) => e.key(),
            Self::Open(e) => e.key(),
            Self::Ranking(e) => e.key(),
            Self::Mail(e) => e.key(),
            Self::GiftCode(e) => e.key(),
            Self::Friends(e) => e.key(),
            Self::Chat(e) => e.key(),
            Self::Zones(e) => e.key(),
            Self::Smith(e) => e.key(),
            Self::Text(_) => TEXT_KEY,
            Self::Battle(e) => e.key(),
            Self::Boss(e) => e.key(),
            Self::LuyenNguc(e) => e.key(),
            Self::Arena(e) => e.key(),
            Self::Ranked(e) => e.key(),
            Self::Auto(e) => e.key(),
            Self::Daily(e) => e.key(),
            Self::Welfare(e) => e.key(),
            Self::Activity(e) => e.key(),
            Self::Lucky(e) => e.key(),
            Self::Spend(e) => e.key(),
            Self::Topup(e) => e.key(),
            Self::Snow(e) => e.key(),
            Self::Stash(e) => e.key(),
            Self::PinLock(e) => e.key(),
            Self::Travel(e) => e.key(),
            Self::Trials(e) => e.key(),
            Self::Accounts(e) => e.key(),
            Self::Characters(e) => e.key(),
            Self::Social(e) => e.key(),
            Self::Clan(e) => e.key(),
            Self::ClanWar(e) => e.key(),
            Self::Titles(e) => e.key(),
            Self::Profile(e) => e.key(),
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Common(e) => e.args(),
            Self::Protocol(e) => e.args(),
            Self::Inventory(e) => e.args(),
            Self::Shops(e) => e.args(),
            Self::Market(e) => e.args(),
            Self::Craft(e) => e.args(),
            Self::Ground(e) => e.args(),
            Self::Open(e) => e.args(),
            Self::Ranking(e) => e.args(),
            Self::Mail(e) => e.args(),
            Self::GiftCode(e) => e.args(),
            Self::Friends(e) => e.args(),
            Self::Chat(e) => e.args(),
            Self::Zones(e) => e.args(),
            Self::Smith(e) => e.args(),
            Self::Text(s) => vec![("text", s.clone())],
            Self::Battle(e) => e.args(),
            Self::Boss(e) => e.args(),
            Self::LuyenNguc(e) => e.args(),
            Self::Arena(e) => e.args(),
            Self::Ranked(e) => e.args(),
            Self::Auto(e) => e.args(),
            Self::Daily(e) => e.args(),
            Self::Welfare(e) => e.args(),
            Self::Activity(e) => e.args(),
            Self::Lucky(e) => e.args(),
            Self::Spend(e) => e.args(),
            Self::Topup(e) => e.args(),
            Self::Snow(e) => e.args(),
            Self::Stash(e) => e.args(),
            Self::PinLock(e) => e.args(),
            Self::Travel(e) => e.args(),
            Self::Trials(e) => e.args(),
            Self::Accounts(e) => e.args(),
            Self::Characters(e) => e.args(),
            Self::Social(e) => e.args(),
            Self::Clan(e) => e.args(),
            Self::ClanWar(e) => e.args(),
            Self::Titles(e) => e.args(),
            Self::Profile(e) => e.args(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::Welfare(e) => e.nested(),
            Self::Characters(e) => e.nested(),
            Self::Common(e) => e.nested(),
            Self::Shops(e) => e.nested(),
            Self::Open(e) => e.nested(),
            Self::Smith(e) => e.nested(),
            Self::Inventory(e) => e.nested(),
            Self::Ground(e) => e.nested(),
            Self::Market(e) => e.nested(),
            Self::Arena(e) => e.nested(),
            _ => Vec::new(),
        }
    }
}

/// Cho log: khoá i18n và tham số, không phải câu cho người chơi.
impl fmt::Display for GameError {
    fn fmt(&self, f: &mut fmt::Formatter<'_>) -> fmt::Result {
        match self {
            Self::Text(s) => f.write_str(s),
            e => write!(f, "{} {:?}", e.key(), e.args()),
        }
    }
}

impl std::error::Error for GameError {}

impl From<String> for GameError {
    fn from(s: String) -> Self {
        Self::Text(s)
    }
}

impl From<&str> for GameError {
    fn from(s: &str) -> Self {
        Self::Text(s.to_string())
    }
}

impl From<CommonError> for GameError {
    fn from(e: CommonError) -> Self {
        Self::Common(e)
    }
}

impl From<ProtocolError> for GameError {
    fn from(e: ProtocolError) -> Self {
        Self::Protocol(e)
    }
}

impl From<InventoryError> for GameError {
    fn from(e: InventoryError) -> Self {
        Self::Inventory(e)
    }
}

impl From<ShopsError> for GameError {
    fn from(e: ShopsError) -> Self {
        Self::Shops(e)
    }
}

impl From<MarketError> for GameError {
    fn from(e: MarketError) -> Self {
        Self::Market(e)
    }
}

impl From<CraftError> for GameError {
    fn from(e: CraftError) -> Self {
        Self::Craft(e)
    }
}

impl From<GroundError> for GameError {
    fn from(e: GroundError) -> Self {
        Self::Ground(e)
    }
}

impl From<OpenError> for GameError {
    fn from(e: OpenError) -> Self {
        Self::Open(e)
    }
}

impl From<RankingError> for GameError {
    fn from(e: RankingError) -> Self {
        Self::Ranking(e)
    }
}

impl From<MailError> for GameError {
    fn from(e: MailError) -> Self {
        Self::Mail(e)
    }
}

impl From<GiftCodeError> for GameError {
    fn from(e: GiftCodeError) -> Self {
        Self::GiftCode(e)
    }
}

impl From<FriendsError> for GameError {
    fn from(e: FriendsError) -> Self {
        Self::Friends(e)
    }
}

impl From<SocialError> for GameError {
    fn from(e: SocialError) -> Self {
        Self::Social(e)
    }
}

impl From<ChatError> for GameError {
    fn from(e: ChatError) -> Self {
        Self::Chat(e)
    }
}

impl From<ZonesError> for GameError {
    fn from(e: ZonesError) -> Self {
        Self::Zones(e)
    }
}

impl From<SmithError> for GameError {
    fn from(e: SmithError) -> Self {
        Self::Smith(e)
    }
}

impl From<DailyError> for GameError {
    fn from(e: DailyError) -> Self {
        Self::Daily(e)
    }
}

impl From<WelfareError> for GameError {
    fn from(e: WelfareError) -> Self {
        Self::Welfare(e)
    }
}

impl From<ActivityError> for GameError {
    fn from(e: ActivityError) -> Self {
        Self::Activity(e)
    }
}

impl From<RankedError> for GameError {
    fn from(e: RankedError) -> Self {
        Self::Ranked(e)
    }
}

impl From<PinLockError> for GameError {
    fn from(e: PinLockError) -> Self {
        Self::PinLock(e)
    }
}

impl From<StashError> for GameError {
    fn from(e: StashError) -> Self {
        Self::Stash(e)
    }
}

impl From<TrialError> for GameError {
    fn from(e: TrialError) -> Self {
        Self::Trials(e)
    }
}

impl From<SnowError> for GameError {
    fn from(e: SnowError) -> Self {
        Self::Snow(e)
    }
}

impl From<SpendError> for GameError {
    fn from(e: SpendError) -> Self {
        Self::Spend(e)
    }
}

impl From<TopupError> for GameError {
    fn from(e: TopupError) -> Self {
        Self::Topup(e)
    }
}

impl From<LuckyError> for GameError {
    fn from(e: LuckyError) -> Self {
        Self::Lucky(e)
    }
}

impl From<TravelError> for GameError {
    fn from(e: TravelError) -> Self {
        Self::Travel(e)
    }
}

/// Test của nghiệp vụ chưa chuyển vẫn so lỗi với chuỗi: `assert_eq!(r, Err("…".into()))` chạy như cũ.
impl PartialEq<&str> for GameError {
    fn eq(&self, other: &&str) -> bool {
        matches!(self, Self::Text(s) if s == other)
    }
}

impl From<BattleError> for GameError {
    fn from(e: BattleError) -> Self {
        Self::Battle(e)
    }
}

impl From<BossError> for GameError {
    fn from(e: BossError) -> Self {
        Self::Boss(e)
    }
}

impl From<ArenaError> for GameError {
    fn from(e: ArenaError) -> Self {
        Self::Arena(e)
    }
}

impl From<LuyenNgucError> for GameError {
    fn from(e: LuyenNgucError) -> Self {
        Self::LuyenNguc(e)
    }
}

impl From<AutoError> for GameError {
    fn from(e: AutoError) -> Self {
        Self::Auto(e)
    }
}

impl From<AccountError> for GameError {
    fn from(e: AccountError) -> Self {
        Self::Accounts(e)
    }
}

impl From<CharactersError> for GameError {
    fn from(e: CharactersError) -> Self {
        Self::Characters(e)
    }
}

impl From<ClanError> for GameError {
    fn from(e: ClanError) -> Self {
        Self::Clan(e)
    }
}

impl From<ClanWarError> for GameError {
    fn from(e: ClanWarError) -> Self {
        Self::ClanWar(e)
    }
}

impl From<TitlesError> for GameError {
    fn from(e: TitlesError) -> Self {
        Self::Titles(e)
    }
}

impl From<ProfileError> for GameError {
    fn from(e: ProfileError) -> Self {
        Self::Profile(e)
    }
}
