//! Bản sửa của quản trị viên cho một mục của `world.toml` (docs/rules/admin.md#cấu-hình): tên bản đồ, NPC, cổng, chỉ số
//! quái, chỗ quái đứng, nhiệm vụ, đồ rơi theo nhóm cấp quái, đồ rơi riêng từng quái, tỉ lệ phẩm chất đồ rơi, cửa hàng,
//! Đổi Kim, boss bản đồ, mã quà tặng, Lật hình may mắn, Pháp sư, Chế tạo, Phúc lợi, nhiệm vụ hằng ngày, boss thế giới,
//! Mở hộp, `[gear]` (trừ `drop_quality`, gồm `[gear.wing]`), quà lên cấp, bảng EXP lên cấp (`level_exp`), Chợ trời
//! (`[market]`), luật trận (`[battle]`), chỉ số nhân vật (`[character]`), giờ tự động (`[auto]`), Điểm năng động
//! (`[activity]`), Đấu Trường (`[arena]`), Doanh Trại và Tiễu phỉ của sứ quân (`[clan_camp]`, `[clan_raid]`), đồ rơi trên
//! đất (`[ground]`), thanh vàng (`[gold_bar]`), độ khôn quái (`[[ai_tier]]` + `[ai_boss]`), hệ số theo hệ (`[[element]]`),
//! nhóm vật phẩm đặt tên (`[[item_group]]`), dòng chỉ số gốc của thú cưng (`pets`, trong `[[item]]` ô `pet`), số EXP của
//! Bình Kinh Nghiệm (`exp_potions`, trong `[[item]]` ô `use.exp`).
//! `world.toml` là mặc định; một bản sửa thay **cả mục**, không trộn từng ô. Kiểm
//! bằng `Catalog::problems` như lúc khởi động. Ô chỉ sửa trong world.toml (mã NPC, bản đồ, chỗ đứng, chữ dòng menu, số
//! client Unity cũng giữ) luôn lấy theo world.toml: `pinned.rs`.

use std::collections::BTreeMap;

mod exp_potions;
mod export;
pub mod levels;
mod pets;
mod pinned;
pub use exp_potions::{ExpPotion, EXP_POTION_MAX};
pub use export::{export, section, toml_of};
pub use levels::LevelExpRow;
pub use pets::{PetLine, PetStats, PET_LINES_MAX, PET_PERCENT_MAX, PET_VALUE_MAX};
pub use pinned::locked;

use serde::{Deserialize, Serialize};
use serde_json::Value;

use crate::activity::ActivityRules;
use crate::alerts::AlertRules;
use crate::arena::ArenaRules;
use crate::auto::AutoRules;
use crate::boss::{MapBossDef, WorldBossDef};
use crate::clan::{CampRules, RaidRules};
use crate::craft::CraftDef;
use crate::daily::DailyRules;
use crate::data::ElementDef;
use crate::data::{
    BattleRules, Catalog, CharacterRules, Drop, MapDef, MobAiRules, MobDef, NpcDef, PortalDef,
    QuestDef, SpawnDef,
};
use crate::donate::DonateRules;
use crate::gear::{GearTuning, QualityBand};
use crate::giftcode::GiftCode;
use crate::ground::{DropBand, GroundRules, ItemGroup};
use crate::lucky::LuckyRules;
use crate::mail::level::LevelMail;
use crate::market::MarketRules;
use crate::match3::AiWeights;
use crate::open::OpenDef;
use crate::shops::{ExchangeRules, ShopDef};
use crate::smith::SmithRules;
use crate::snow::SnowRules;
use crate::spend::SpendRules;
use crate::topup::TopupRules;
use crate::welfare::WelfareRules;

pub const DROP_BANDS: &str = "drop_bands";
pub const MOB_DROPS: &str = "mob_drops";
pub const DROP_QUALITY: &str = "drop_quality";
pub const SHOPS: &str = "shops";
pub const KIM_EXCHANGE: &str = "kim_exchange";
pub const MAP_BOSSES: &str = "map_bosses";
pub const MAPS: &str = "maps";
pub const NPCS: &str = "npcs";
pub const PORTALS: &str = "portals";
pub const MOBS: &str = "mobs";
pub const SPAWNS: &str = "spawns";
pub const QUESTS: &str = "quests";
pub const GIFT_CODES: &str = "gift_codes";
pub const LUCKY_FLIP: &str = "lucky_flip";
pub const SPEND_EVENT: &str = "spend_event";
pub const TOPUP_EVENT: &str = "topup_event";
pub const SNOW_EVENT: &str = "snow_event";
pub const SMITH: &str = "smith";
pub const CRAFTS: &str = "crafts";
pub const WELFARE: &str = "welfare";
pub const DAILY: &str = "daily";
pub const WORLD_BOSSES: &str = "world_bosses";
pub const OPEN: &str = "open";
pub const GEAR: &str = "gear";
pub const LEVEL_MAIL: &str = "level_mail";
pub const LEVEL_EXP: &str = "level_exp";
pub const MARKET: &str = "market";
pub const ALERTS: &str = "alerts";
pub const DONATE: &str = "donate";
pub const BATTLE: &str = "battle";
pub const CHARACTER: &str = "character";
pub const AUTO: &str = "auto";
pub const ACTIVITY: &str = "activity";
pub const ARENA: &str = "arena";
pub const CLAN_CAMP: &str = "clan_camp";
pub const CLAN_RAID: &str = "clan_raid";
pub const CLAN_SIEGE: &str = "clan_siege";
pub const GROUND: &str = "ground";
pub const LUYEN_NGUC: &str = "luyen_nguc";
pub const CLAN_RULES: &str = "clan_rules";
pub const GOLD_BAR: &str = "gold_bar";
pub const MOB_AI: &str = "mob_ai";
pub const ELEMENTS: &str = "elements";
pub const ITEM_GROUPS: &str = "item_groups";
pub const CLAN_CORE: &str = "clan_core";
pub const PETS: &str = "pets";
pub const EXP_POTIONS: &str = "exp_potions";
pub const PIN_LOCK: &str = "pin_lock";
pub const REFERRAL: &str = "referral";
pub const CLAN_WAR: &str = "clan_war";
pub const PROFILE: &str = "profile";
pub const SITE: &str = "site";
pub const LOGIN_NOTICE: &str = "login_notice";
pub const PACKAGE_GUARD: &str = "package_guard";
pub const NPC_MENU: &str = "npc_menu";
pub const TRIALS: &str = "trials";

/// Các mục sửa được, theo thứ tự áp dụng lúc khởi động: mục được nhắc tới đi trước mục nhắc tới nó (bảng EXP, tức cấp
/// tối đa, trước mọi mục có cấp; NPC trước nhiệm vụ và cửa hàng, chỗ quái đứng trước boss bản đồ), để bản sửa nâng cấp
/// tối đa, thêm NPC hay chỗ đứng mới vẫn áp dụng được. Bảy mục thêm 08/12 (`battle` … `clan_raid`) đi cuối: nhắc tới NPC,
/// bản đồ, quái, chỗ đứng, vật phẩm, cấp tối đa; `clan_raid` sau `clan_camp` (ải vào từ Doanh Trại). `ground` (thêm 08/12
/// tối), `luyen_nguc` (08/12 tối, tầng giữ theo world.toml) và `clan_rules` (từ cấm, thưởng Bạch Hổ của sứ quân)
/// không nhắc tới mục nào. `clan_siege` (12 châu, thêm 08/12) sau `clan_raid` (thêm lượt Tiễu phỉ). `gold_bar` (thanh vàng)
/// không nhắc tới mục nào. `mob_ai` (độ khôn quái, thêm 09/12) không nhắc tới mục nào. `item_groups` (nhóm vật phẩm) đi
/// trước `drop_bands` và `luyen_nguc`: rương của hai bảng đó trỏ tới nhóm theo mã. `elements` (hệ số theo hệ) không nhắc
/// tới mục nào, đi cạnh `character`. `clan_core` (luật chung của sứ quân) chỉ nhắc tới cấp tối đa (cấp lập), nên đi sau
/// `level_exp`. `pets` (dòng gốc của thú cưng, thêm 11/12) không nhắc tới mục nào, đi sau `gear`; `exp_potions` (số EXP
/// của Bình Kinh Nghiệm) cũng vậy, đi sau `pets`.
/// `spend_event` (mốc tiêu Kim, thêm 16/12) và `topup_event` (mốc nạp) chỉ nhắc tới vật phẩm, đi cạnh `lucky_flip`.
/// `snow_event` (Sự kiện Noel, thêm 17/12) nhắc tới bản đồ, NPC (mã không trùng) và vật phẩm, đi sau `open` (bảng quà của hộp).
/// `pin_lock` (Khoá đồ) và `referral` (Mã giới thiệu) không nhắc tới mục nào. `clan_war` (Tranh Bá Sứ Quân) nhắc tới bản đồ,
/// NPC, chỗ quái đứng, vật phẩm và đọc `clan_siege` (cảnh báo trùng giờ). `profile` (giá Đổi tên, Ngoại hình) không nhắc tới
/// mục nào. `site` (cài đặt trang web, thêm 24/12) và `login_notice` (thông báo ở màn Đăng nhập của game, thêm 26/12) không
/// nhắc tới mục nào. `package_guard` (app nguy hiểm trong máy, thêm 27/12) không nhắc tới mục nào.
/// `npc_menu` (nút hộp thoại NPC đang tắt, thêm 29/12) nhắc tới NPC theo mã và chữ, mã hay chữ không có thì bỏ qua.
/// `trials` (Thập Nhị Ải, thêm 30/12) nhắc tới NPC, kỹ năng và vật phẩm.
pub const KEYS: [&str; 56] = [
    LEVEL_EXP,
    MAPS,
    NPCS,
    PORTALS,
    MOBS,
    SPAWNS,
    QUESTS,
    ITEM_GROUPS,
    DROP_BANDS,
    MOB_DROPS,
    DROP_QUALITY,
    SHOPS,
    KIM_EXCHANGE,
    MAP_BOSSES,
    GIFT_CODES,
    LUCKY_FLIP,
    SPEND_EVENT,
    TOPUP_EVENT,
    SMITH,
    CRAFTS,
    WELFARE,
    DAILY,
    WORLD_BOSSES,
    OPEN,
    SNOW_EVENT,
    GEAR,
    PETS,
    EXP_POTIONS,
    LEVEL_MAIL,
    MARKET,
    ALERTS,
    DONATE,
    BATTLE,
    CHARACTER,
    ELEMENTS,
    AUTO,
    ACTIVITY,
    ARENA,
    CLAN_CAMP,
    CLAN_RAID,
    CLAN_SIEGE,
    GROUND,
    LUYEN_NGUC,
    CLAN_RULES,
    GOLD_BAR,
    MOB_AI,
    CLAN_CORE,
    PIN_LOCK,
    REFERRAL,
    CLAN_WAR,
    PROFILE,
    SITE,
    LOGIN_NOTICE,
    PACKAGE_GUARD,
    NPC_MENU,
    TRIALS,
];

/// Chỉ số sửa được của một quái (`[[mob]]` trừ `drops`, sửa ở `mob_drops`). Không thêm, bớt quái: client vẽ quái theo mã.
#[derive(Debug, Clone, PartialEq, Deserialize, Serialize)]
#[serde(deny_unknown_fields)]
pub struct MobStats {
    pub id: u32,
    pub name: String,
    pub level: u16,
    pub element: u8,
    pub hp: u32,
    pub attack: u32,
    pub defense: u32,
    pub accuracy: i32,
    pub evasion: i32,
    pub crit: u32,
    pub heart: f64,
    pub yin: f64,
    pub peach: f64,
    pub boss: bool,
    /// `null`: theo công thức của `[battle]`.
    pub exp: Option<u64>,
    pub xu: u64,
    /// `null`: mọi kỹ năng cùng hệ; `[]`: không dùng kỹ năng.
    pub skills: Option<Vec<u32>>,
    /// Độ khôn riêng của quái này; không có thì theo bậc cấp hay boss (mục `mob_ai`). Không ghi khi không có, để JSON
    /// của bản sửa cũ và dấu mặc định (`default_canonical`) không đổi.
    #[serde(default, skip_serializing_if = "Option::is_none")]
    pub ai: Option<AiWeights>,
}

impl MobStats {
    pub fn of(m: &MobDef) -> Self {
        MobStats {
            id: m.id,
            name: m.name.clone(),
            level: m.level,
            element: m.element,
            hp: m.hp,
            attack: m.attack,
            defense: m.defense,
            accuracy: m.accuracy,
            evasion: m.evasion,
            crit: m.crit,
            heart: m.heart,
            yin: m.yin,
            peach: m.peach,
            boss: m.boss,
            exp: m.exp,
            xu: m.xu,
            skills: m.skills.clone(),
            ai: m.ai.clone(),
        }
    }

    fn put(&self, m: &mut MobDef) {
        m.name = self.name.clone();
        m.level = self.level;
        m.element = self.element;
        m.hp = self.hp;
        m.attack = self.attack;
        m.defense = self.defense;
        m.accuracy = self.accuracy;
        m.evasion = self.evasion;
        m.crit = self.crit;
        m.heart = self.heart;
        m.yin = self.yin;
        m.peach = self.peach;
        m.boss = self.boss;
        m.exp = self.exp;
        m.xu = self.xu;
        m.skills = self.skills.clone();
        m.ai = self.ai.clone();
    }
}

/// Đồ rơi thêm theo mã quái; quái không có trong bảng giữ `drops` và `drop_none` của `world.toml`.
pub type MobDrops = BTreeMap<u32, MobDropSet>;

/// Đồ rơi riêng của một quái trong `mob_drops`: `drops` và `drop_none` của `[[mob]]`. JSON là danh sách `drops` (dạng
/// cũ) khi `none` = 0, `{"drops": [...], "none": 0.2}` khi khác 0; đọc được cả hai. Ghi dạng danh sách khi `none` = 0 để
/// bản sửa đã lưu và dấu mặc định (`default_canonical`) không đổi.
#[derive(Debug, Clone, Default, PartialEq)]
pub struct MobDropSet {
    pub drops: Vec<Drop>,
    /// Trọng số "không rơi gì" của quái `drop_one` (docs/rules/drops.md#không-rơi-gì).
    pub none: f64,
}

impl MobDropSet {
    pub fn of(m: &MobDef) -> Self {
        Self {
            drops: m.drops.clone(),
            none: m.drop_none,
        }
    }

    fn from_json(v: &Value) -> Result<Self, String> {
        #[derive(Deserialize)]
        #[serde(deny_unknown_fields)]
        struct Full {
            drops: Vec<Drop>,
            #[serde(default)]
            none: f64,
        }
        let bad = |e: serde_json::Error| format!("Sai dạng: {e}");
        if v.is_array() {
            return Ok(Self {
                drops: serde_json::from_value(v.clone()).map_err(bad)?,
                none: 0.0,
            });
        }
        let f: Full = serde_json::from_value(v.clone()).map_err(bad)?;
        Ok(Self {
            drops: f.drops,
            none: f.none,
        })
    }
}

impl From<Vec<Drop>> for MobDropSet {
    fn from(drops: Vec<Drop>) -> Self {
        Self { drops, none: 0.0 }
    }
}

impl Serialize for MobDropSet {
    fn serialize<S: serde::Serializer>(&self, s: S) -> Result<S::Ok, S::Error> {
        use serde::ser::SerializeStruct;
        if self.none == 0.0 {
            return self.drops.serialize(s);
        }
        let mut st = s.serialize_struct("MobDropSet", 2)?;
        st.serialize_field("drops", &self.drops)?;
        st.serialize_field("none", &self.none)?;
        st.end()
    }
}

/// Một bản sửa đã đọc.
#[derive(Debug, Clone, PartialEq)]
pub enum Patch {
    DropBands(Vec<DropBand>),
    MobDrops(MobDrops),
    DropQuality(Vec<QualityBand>),
    Shops(Vec<ShopDef>),
    KimExchange(ExchangeRules),
    MapBosses(Vec<MapBossDef>),
    /// Chỉ đổi được tên: kích thước đi theo bản đồ vẽ sẵn của client.
    Maps(Vec<MapDef>),
    Npcs(Vec<NpcDef>),
    Portals(Vec<PortalDef>),
    Mobs(Vec<MobStats>),
    Spawns(Vec<SpawnDef>),
    Quests(Vec<QuestDef>),
    GiftCodes(Vec<GiftCode>),
    LuckyFlip(LuckyRules),
    SpendEvent(SpendRules),
    TopupEvent(TopupRules),
    /// Sự kiện Noel (`[snow_event]`): giờ, NPC, lời, đồ rơi, Hoa Tuyết, công thức, hai bảng mốc; sửa hết được.
    SnowEvent(Box<SnowRules>),
    Smith(Box<SmithRules>),
    Crafts(Vec<CraftDef>),
    Welfare(WelfareRules),
    Daily(DailyRules),
    /// Chỉ sửa được boss đã có: đồng hồ boss thế giới dựng các phiên lúc khởi động theo danh sách spawn.
    WorldBosses(Vec<WorldBossDef>),
    Open(Vec<OpenDef>),
    /// `[gear]` trừ `drop_quality` (khoá riêng).
    Gear(Box<GearTuning>),
    LevelMail(Vec<LevelMail>),
    /// EXP cần mỗi cấp, mỗi cấp một dòng; số dòng là cấp tối đa (`levels.rs`).
    LevelExp(Vec<LevelExpRow>),
    Market(MarketRules),
    /// Ngưỡng cảnh báo bất thường (`[alerts]`).
    Alerts(AlertRules),
    /// Ủng hộ trên trang web (`[donate]`).
    Donate(DonateRules),
    /// Luật trận (`[battle]`); `rage_full`, `mob_skill_level` theo world.toml (`pinned.rs`).
    Battle(Box<BattleRules>),
    /// Chỉ số nhân vật theo tiềm năng (`[character]`).
    Character(CharacterRules),
    /// Giờ tự động đánh quái (`[auto]`).
    Auto(AutoRules),
    /// Điểm năng động (`[activity]`); NPC và chữ dòng menu theo world.toml.
    Activity(ActivityRules),
    /// Đấu Trường cả `[arena.ranked]`; bản đồ, NPC, chỗ đứng, chữ dòng menu, cấp và giây client giữ theo world.toml.
    Arena(Box<ArenaRules>),
    /// Doanh Trại, Binh pháp, Quân nhu (`[clan_camp]`); bản đồ, NPC, chữ dòng menu, mã, hiệu ứng, số cấp theo world.toml.
    ClanCamp(Box<CampRules>),
    /// Tiễu phỉ (`[clan_raid]`); bản đồ, NPC, quái, số ải theo world.toml.
    ClanRaid(Box<RaidRules>),
    /// 12 châu (`[clan_siege]`); chữ dòng NPC châu, quái thủ thành, mã / tên / bản đồ / NPC từng châu theo world.toml.
    ClanSiege(Box<crate::clan::SiegeRules>),
    /// Đồ rơi trên đất (`[ground]`); `xu_percent` theo world.toml (sửa ở trang Sự kiện, `pinned.rs`).
    Ground(GroundRules),
    /// Luyện Ngục (`[luyen_nguc]`): % EXP, % Xu, % bảng rơi theo cấp; tầng (`floors`) theo world.toml.
    LuyenNguc(crate::luyen_nguc::LuyenNgucRules),
    /// Từ cấm và thưởng Bạch Hổ của sứ quân (`[clan_rules]`); sửa hết được.
    ClanRules(Box<crate::clan::ClanRules>),
    /// Thanh vàng (`[gold_bar]`): điểm mỗi thỏi vàng, mức đầy, kỳ, thưởng lần đầu và các lần sau.
    GoldBar(crate::gold_bar::GoldBarRules),
    /// Khoá đồ (`[pin_lock]`): số giờ mở sau khi nhập đúng mã.
    PinLock(crate::pin_lock::PinLockRules),
    /// Mã giới thiệu (`[referral]`): % thưởng của hai bên, ai được nhập mã.
    Referral(crate::referral::ReferralRules),
    /// Tranh Bá Sứ Quân (`[clan_war]`); bản đồ, NPC, chữ dòng NPC, spawn của Đại Thú Vương theo world.toml.
    ClanWar(Box<crate::clan::WarRules>),
    /// Đổi tên, Ngoại hình (`[profile]`): bật tắt, loại tiền, giá.
    Profile(crate::profile::ProfileRules),
    /// Trang web (`[site]`): bật tắt đăng nhập, đăng ký, tải game; link tải, Zalo, Facebook, Telegram; hộp thông báo.
    Site(crate::site::SiteRules),
    /// Thông báo ở màn Đăng nhập của game (`[login_notice]`): bật tắt, tiêu đề, lời.
    LoginNotice(crate::login_notice::LoginNoticeRules),
    /// App nguy hiểm trong máy (`[package_guard]`): công tắc, nhóm gói của Android và iOS.
    PackageGuard(crate::package_guard::PackageGuardRules),
    /// Nút hộp thoại NPC đang tắt (`[npc_menu]`).
    NpcMenu(crate::npc_menu::NpcMenuRules),
    /// Thập Nhị Ải (`[trials]`); NPC và chữ dòng NPC theo world.toml.
    Trials(Box<crate::trials::TrialRules>),
    /// Độ khôn quái: bậc cấp (`[[ai_tier]]`) và boss (`[ai_boss]`).
    MobAi(MobAiRules),
    /// Hệ số theo hệ (`[[element]]`): chỉ sửa hệ đã có (không thêm, bớt, đổi `id`); `name` theo world.toml (`pinned.rs`).
    Elements(Vec<ElementDef>),
    /// Nhóm vật phẩm đặt tên (`[[item_group]]`); thêm, sửa, bỏ được. Bỏ hay đổi mã nhóm bảng rơi đang trỏ tới thì
    /// `Catalog::problems` báo (trang quản trị chặn trước bằng câu riêng, `ground::item_group_uses`).
    ItemGroups(Vec<ItemGroup>),
    /// Luật chung của sứ quân (`[clan_core]`): phí, cấp lập, bảng theo cấp, góp, chức, mục tiêu tuần; sửa hết được.
    ClanCore(Box<crate::clan::ClanCore>),
    /// Dòng chỉ số gốc của từng loài thú cưng (`[[item]]` ô `pet`); thú không có trong bản sửa giữ dòng của `world.toml`.
    Pets(Vec<PetStats>),
    /// Số EXP của từng Bình Kinh Nghiệm (`[[item]]` ô `use.exp`); bình không có trong bản sửa giữ số của `world.toml`.
    ExpPotions(Vec<ExpPotion>),
}

pub fn is_key(key: &str) -> bool {
    KEYS.contains(&key)
}

impl Patch {
    /// Đọc JSON của mục `key` (cùng dạng `GET` trả); sai kiểu thì câu báo có tên trường.
    pub fn from_json(key: &str, value: &Value) -> Result<Self, String> {
        fn read<T: serde::de::DeserializeOwned>(v: &Value) -> Result<T, String> {
            serde_json::from_value(v.clone()).map_err(|e| format!("Sai dạng: {e}"))
        }
        Ok(match key {
            DROP_BANDS => Self::DropBands(read(value)?),
            MOB_DROPS => {
                // JSON chỉ có khoá chữ: `{"7": [...]}` hay `{"7": {"drops": [...], "none": 0.2}}`.
                let raw: BTreeMap<String, Value> = read(value)?;
                let mut out = MobDrops::new();
                for (k, v) in raw {
                    let id = k
                        .trim()
                        .parse::<u32>()
                        .map_err(|_| format!("Mã quái sai: {k}"))?;
                    out.insert(id, MobDropSet::from_json(&v)?);
                }
                Self::MobDrops(out)
            }
            DROP_QUALITY => Self::DropQuality(read(value)?),
            SHOPS => Self::Shops(read(value)?),
            KIM_EXCHANGE => Self::KimExchange(read(value)?),
            MAP_BOSSES => Self::MapBosses(read(value)?),
            MAPS => Self::Maps(read(value)?),
            NPCS => Self::Npcs(read(value)?),
            PORTALS => Self::Portals(read(value)?),
            MOBS => Self::Mobs(read(value)?),
            SPAWNS => Self::Spawns(read(value)?),
            QUESTS => Self::Quests(read(value)?),
            GIFT_CODES => Self::GiftCodes(read(value)?),
            LUCKY_FLIP => Self::LuckyFlip(read(value)?),
            SPEND_EVENT => Self::SpendEvent(read(value)?),
            TOPUP_EVENT => Self::TopupEvent(read(value)?),
            SNOW_EVENT => Self::SnowEvent(read(value)?),
            SMITH => Self::Smith(Box::new(read(value)?)),
            CRAFTS => Self::Crafts(read(value)?),
            WELFARE => Self::Welfare(read(value)?),
            DAILY => Self::Daily(read(value)?),
            WORLD_BOSSES => Self::WorldBosses(read(value)?),
            OPEN => Self::Open(read(value)?),
            GEAR => Self::Gear(Box::new(read(value)?)),
            LEVEL_MAIL => Self::LevelMail(read(value)?),
            LEVEL_EXP => Self::LevelExp(read(value)?),
            MARKET => Self::Market(read(value)?),
            ALERTS => Self::Alerts(read(value)?),
            DONATE => Self::Donate(read(value)?),
            BATTLE => Self::Battle(Box::new(read(value)?)),
            CHARACTER => Self::Character(read(value)?),
            AUTO => Self::Auto(read(value)?),
            ACTIVITY => Self::Activity(
                ActivityRules::from_patch_json(value).map_err(|e| format!("Sai dạng: {e}"))?,
            ),
            ARENA => Self::Arena(Box::new(
                ArenaRules::from_patch_json(value).map_err(|e| format!("Sai dạng: {e}"))?,
            )),
            CLAN_CAMP => Self::ClanCamp(Box::new(read(value)?)),
            CLAN_RAID => Self::ClanRaid(Box::new(read(value)?)),
            CLAN_SIEGE => Self::ClanSiege(Box::new(read(value)?)),
            GROUND => Self::Ground(read(value)?),
            LUYEN_NGUC => Self::LuyenNguc(read(value)?),
            CLAN_RULES => Self::ClanRules(Box::new(read(value)?)),
            GOLD_BAR => Self::GoldBar(read(value)?),
            PIN_LOCK => Self::PinLock(read(value)?),
            REFERRAL => Self::Referral(read(value)?),
            CLAN_WAR => Self::ClanWar(Box::new(read(value)?)),
            PROFILE => Self::Profile(read(value)?),
            SITE => Self::Site(read(value)?),
            LOGIN_NOTICE => Self::LoginNotice(read(value)?),
            PACKAGE_GUARD => Self::PackageGuard(read(value)?),
            NPC_MENU => Self::NpcMenu(read(value)?),
            TRIALS => Self::Trials(Box::new(read(value)?)),
            MOB_AI => Self::MobAi(read(value)?),
            ELEMENTS => Self::Elements(read(value)?),
            ITEM_GROUPS => Self::ItemGroups(read(value)?),
            CLAN_CORE => Self::ClanCore(Box::new(read(value)?)),
            PETS => Self::Pets(read(value)?),
            EXP_POTIONS => Self::ExpPotions(read(value)?),
            _ => return Err(format!("Không có mục cấu hình {key}")),
        })
    }

    pub fn key(&self) -> &'static str {
        match self {
            Self::DropBands(_) => DROP_BANDS,
            Self::MobDrops(_) => MOB_DROPS,
            Self::DropQuality(_) => DROP_QUALITY,
            Self::Shops(_) => SHOPS,
            Self::KimExchange(_) => KIM_EXCHANGE,
            Self::MapBosses(_) => MAP_BOSSES,
            Self::Maps(_) => MAPS,
            Self::Npcs(_) => NPCS,
            Self::Portals(_) => PORTALS,
            Self::Mobs(_) => MOBS,
            Self::Spawns(_) => SPAWNS,
            Self::Quests(_) => QUESTS,
            Self::GiftCodes(_) => GIFT_CODES,
            Self::LuckyFlip(_) => LUCKY_FLIP,
            Self::SpendEvent(_) => SPEND_EVENT,
            Self::TopupEvent(_) => TOPUP_EVENT,
            Self::SnowEvent(_) => SNOW_EVENT,
            Self::Smith(_) => SMITH,
            Self::Crafts(_) => CRAFTS,
            Self::Welfare(_) => WELFARE,
            Self::Daily(_) => DAILY,
            Self::WorldBosses(_) => WORLD_BOSSES,
            Self::Open(_) => OPEN,
            Self::Gear(_) => GEAR,
            Self::LevelMail(_) => LEVEL_MAIL,
            Self::LevelExp(_) => LEVEL_EXP,
            Self::Market(_) => MARKET,
            Self::Alerts(_) => ALERTS,
            Self::Donate(_) => DONATE,
            Self::Battle(_) => BATTLE,
            Self::Character(_) => CHARACTER,
            Self::Auto(_) => AUTO,
            Self::Activity(_) => ACTIVITY,
            Self::Arena(_) => ARENA,
            Self::ClanCamp(_) => CLAN_CAMP,
            Self::ClanRaid(_) => CLAN_RAID,
            Self::ClanSiege(_) => CLAN_SIEGE,
            Self::Ground(_) => GROUND,
            Self::LuyenNguc(_) => LUYEN_NGUC,
            Self::ClanRules(_) => CLAN_RULES,
            Self::GoldBar(_) => GOLD_BAR,
            Self::PinLock(_) => PIN_LOCK,
            Self::Referral(_) => REFERRAL,
            Self::ClanWar(_) => CLAN_WAR,
            Self::Profile(_) => PROFILE,
            Self::Site(_) => SITE,
            Self::LoginNotice(_) => LOGIN_NOTICE,
            Self::PackageGuard(_) => PACKAGE_GUARD,
            Self::NpcMenu(_) => NPC_MENU,
            Self::Trials(_) => TRIALS,
            Self::MobAi(_) => MOB_AI,
            Self::Elements(_) => ELEMENTS,
            Self::ItemGroups(_) => ITEM_GROUPS,
            Self::ClanCore(_) => CLAN_CORE,
            Self::Pets(_) => PETS,
            Self::ExpPotions(_) => EXP_POTIONS,
        }
    }

    pub fn to_json(&self) -> Value {
        let v = match self {
            Self::DropBands(b) => serde_json::to_value(b),
            Self::MobDrops(m) => serde_json::to_value(m),
            Self::DropQuality(q) => serde_json::to_value(q),
            Self::Shops(s) => serde_json::to_value(s),
            Self::KimExchange(e) => serde_json::to_value(e),
            Self::MapBosses(b) => serde_json::to_value(b),
            Self::Maps(m) => serde_json::to_value(m),
            Self::Npcs(n) => serde_json::to_value(n),
            Self::Portals(p) => serde_json::to_value(p),
            Self::Mobs(m) => serde_json::to_value(m),
            Self::Spawns(s) => serde_json::to_value(s),
            Self::Quests(q) => serde_json::to_value(q),
            Self::GiftCodes(g) => serde_json::to_value(g),
            Self::LuckyFlip(l) => serde_json::to_value(l),
            Self::SpendEvent(x) => serde_json::to_value(x),
            Self::TopupEvent(x) => serde_json::to_value(x),
            Self::SnowEvent(x) => serde_json::to_value(x),
            Self::Smith(x) => serde_json::to_value(x),
            Self::Crafts(x) => serde_json::to_value(x),
            Self::Welfare(x) => serde_json::to_value(x),
            Self::Daily(x) => serde_json::to_value(x),
            Self::WorldBosses(x) => serde_json::to_value(x),
            Self::Open(x) => serde_json::to_value(x),
            Self::Gear(x) => serde_json::to_value(x),
            Self::LevelMail(x) => serde_json::to_value(x),
            Self::LevelExp(x) => serde_json::to_value(x),
            Self::Market(x) => serde_json::to_value(x),
            Self::Alerts(x) => serde_json::to_value(x),
            Self::Donate(x) => serde_json::to_value(x),
            Self::Battle(x) => serde_json::to_value(x),
            Self::Character(x) => serde_json::to_value(x),
            Self::Auto(x) => serde_json::to_value(x),
            Self::Activity(x) => x.to_patch_json(),
            Self::Arena(x) => x.to_patch_json(),
            Self::ClanCamp(x) => serde_json::to_value(x),
            Self::ClanRaid(x) => serde_json::to_value(x),
            Self::ClanSiege(x) => serde_json::to_value(x),
            Self::Ground(x) => serde_json::to_value(x),
            Self::LuyenNguc(x) => serde_json::to_value(x),
            Self::ClanRules(x) => serde_json::to_value(x),
            Self::GoldBar(x) => serde_json::to_value(x),
            Self::PinLock(x) => serde_json::to_value(x),
            Self::Referral(x) => serde_json::to_value(x),
            Self::ClanWar(x) => serde_json::to_value(x),
            Self::Profile(x) => serde_json::to_value(x),
            Self::Site(x) => serde_json::to_value(x),
            Self::LoginNotice(x) => serde_json::to_value(x),
            Self::PackageGuard(x) => serde_json::to_value(x),
            Self::NpcMenu(x) => serde_json::to_value(x),
            Self::Trials(x) => serde_json::to_value(x),
            Self::MobAi(x) => serde_json::to_value(x),
            Self::Elements(x) => serde_json::to_value(x),
            Self::ItemGroups(x) => serde_json::to_value(x),
            Self::ClanCore(x) => serde_json::to_value(x),
            Self::Pets(x) => serde_json::to_value(x),
            Self::ExpPotions(x) => serde_json::to_value(x),
        };
        v.unwrap_or(Value::Null)
    }

    /// Thay mục này của `cat`. `default` là `world.toml` (quái không có trong `mob_drops` lấy lại `drops` gốc).
    /// Lỗi khi bản sửa nhắc tới quái không có; phần còn lại kiểm bằng `Catalog::problems` sau khi thay. Xong thì tính lại
    /// trang bị theo cấp của dòng rơi `gear_level` (`Catalog::refresh_gear_pools`): `gear` đổi loại, bậc là đổi món bốc được.
    pub fn apply(&self, cat: &mut Catalog, default: &Catalog) -> Result<(), Vec<String>> {
        self.put(cat, default)?;
        cat.refresh_gear_pools();
        Ok(())
    }

    fn put(&self, cat: &mut Catalog, default: &Catalog) -> Result<(), Vec<String>> {
        match self {
            Self::DropBands(b) => cat.drop_bands = b.clone(),
            Self::MobDrops(m) => {
                let unknown: Vec<String> = m
                    .keys()
                    .filter(|id| cat.mob(**id).is_none())
                    .map(|id| format!("mob_drops: quái {id} không có"))
                    .collect();
                if !unknown.is_empty() {
                    return Err(unknown);
                }
                for mob in &mut cat.mobs {
                    let set = match m.get(&mob.id) {
                        Some(d) => d.clone(),
                        None => default.mob(mob.id).map(MobDropSet::of).unwrap_or_default(),
                    };
                    mob.drops = set.drops;
                    mob.drop_none = set.none;
                }
            }
            Self::DropQuality(q) => cat.gear.drop_quality = q.clone(),
            Self::Shops(s) => cat.shops = s.clone(),
            Self::KimExchange(e) => cat.kim_exchange = e.clone(),
            Self::MapBosses(b) => cat.map_bosses = b.clone(),
            Self::Maps(maps) => {
                let mut bad = repeated("maps: bản đồ", maps.iter().map(|m| m.id as u32));
                for m in maps {
                    match default.map(m.id) {
                        None => bad.push(format!("maps: bản đồ {} không có (không thêm được bản đồ)", m.id)),
                        Some(d) if (d.width, d.height) != (m.width, m.height) => bad.push(format!(
                            "maps: bản đồ {} chỉ đổi được tên (kích thước {} × {} theo bản đồ vẽ sẵn)",
                            m.id, d.width, d.height
                        )),
                        Some(_) => {}
                    }
                }
                if !bad.is_empty() {
                    return Err(bad);
                }
                for m in &mut cat.maps {
                    m.name = maps
                        .iter()
                        .find(|x| x.id == m.id)
                        .or_else(|| default.map(m.id))
                        .map_or_else(|| m.name.clone(), |x| x.name.clone());
                }
            }
            Self::Npcs(n) => cat.npcs = n.clone(),
            Self::Portals(p) => cat.portals = p.clone(),
            Self::Mobs(list) => {
                let mut unknown = repeated("mobs: quái", list.iter().map(|s| s.id));
                unknown.extend(
                    list.iter()
                        .filter(|s| default.mob(s.id).is_none())
                        .map(|s| format!("mobs: quái {} không có (không thêm được quái)", s.id)),
                );
                if !unknown.is_empty() {
                    return Err(unknown);
                }
                for mob in &mut cat.mobs {
                    match list.iter().find(|s| s.id == mob.id) {
                        Some(s) => s.put(mob),
                        None => {
                            if let Some(d) = default.mob(mob.id) {
                                MobStats::of(d).put(mob);
                            }
                        }
                    }
                }
            }
            Self::Spawns(s) => cat.spawns = s.clone(),
            Self::Quests(q) => cat.quests = q.clone(),
            Self::GiftCodes(g) => cat.gift_codes = g.clone(),
            Self::LuckyFlip(l) => cat.lucky_flip = l.clone(),
            Self::SpendEvent(x) => cat.spend_event = x.clone(),
            Self::TopupEvent(x) => cat.topup_event = x.clone(),
            Self::SnowEvent(x) => cat.snow_event = (**x).clone(),
            Self::Smith(x) => {
                cat.smith = (**x).clone();
                // Bản sửa lưu trước khi có Bảo thạch: giữ `[smith.gem]` của world.toml.
                if cat.smith.gem.is_none() {
                    cat.smith.gem = default.smith.gem.clone();
                }
            }
            Self::Crafts(x) => cat.crafts = x.clone(),
            Self::Welfare(x) => cat.welfare = x.clone(),
            Self::Daily(x) => cat.daily = x.clone(),
            Self::WorldBosses(list) => {
                let spawns = |v: &[WorldBossDef]| {
                    let mut s: Vec<u32> = v.iter().map(|b| b.spawn).collect();
                    s.sort_unstable();
                    s
                };
                if spawns(list) != spawns(&default.world_bosses) {
                    return Err(vec![format!(
                        "world_bosses: không thêm, bớt hay đổi spawn được (đang có spawn {:?}); chỉ sửa số của từng boss",
                        spawns(&default.world_bosses)
                    )]);
                }
                cat.world_bosses = list.clone();
            }
            Self::Open(x) => cat.opens = x.clone(),
            Self::Gear(x) => x.put(&mut cat.gear, &default.gear),
            Self::LevelMail(x) => cat.level_mails = x.clone(),
            Self::LevelExp(rows) => cat.level_exp = levels::table_of(rows)?,
            Self::Market(x) => cat.market = x.clone(),
            Self::Alerts(x) => cat.alerts = x.clone(),
            Self::Donate(x) => cat.donate = x.clone(),
            Self::Battle(x) => cat.battle = pinned::battle(x, &default.battle),
            Self::Character(x) => cat.character = x.clone(),
            Self::Auto(x) => cat.auto = x.clone(),
            Self::Activity(x) => cat.activity = pinned::activity_applied(x, &default.activity),
            Self::Arena(x) => cat.arena = pinned::arena_applied(x, &default.arena),
            Self::ClanCamp(x) => cat.clan_camp = pinned::camp(x, &default.clan_camp),
            Self::ClanRaid(x) => cat.clan_raid = pinned::raid(x, &default.clan_raid),
            Self::ClanSiege(x) => cat.clan_siege = pinned::siege(x, &default.clan_siege),
            Self::Ground(x) => cat.ground = pinned::ground(x, &default.ground),
            Self::LuyenNguc(x) => {
                cat.luyen_nguc = pinned::luyen_nguc_applied(x, &default.luyen_nguc)
            }
            Self::ClanRules(x) => cat.clan_rules = (**x).clone(),
            Self::ClanCore(x) => cat.clan_core = (**x).clone(),
            Self::GoldBar(x) => cat.gold_bar = x.clone(),
            Self::PinLock(x) => cat.pin_lock = *x,
            Self::Referral(x) => cat.referral = *x,
            Self::ClanWar(x) => cat.clan_war = pinned::war(x, &default.clan_war),
            Self::Profile(x) => cat.profile = *x,
            Self::Site(x) => cat.site = x.clone(),
            Self::LoginNotice(x) => cat.login_notice = x.clone(),
            Self::PackageGuard(x) => cat.package_guard = x.clone(),
            Self::NpcMenu(x) => cat.npc_menu = x.clone(),
            Self::Trials(x) => cat.trials = pinned::trials(x, &default.trials),
            Self::MobAi(x) => {
                cat.ai_tiers = x.tiers.clone();
                cat.ai_boss = x.boss.clone();
            }
            Self::Elements(list) => {
                let mut bad = repeated("elements: hệ", list.iter().map(|e| e.id as u32));
                for e in list {
                    if default.element(e.id).is_none() {
                        bad.push(format!(
                            "elements: hệ {} không có (không thêm được hệ)",
                            e.id
                        ));
                    }
                }
                for d in &default.elements {
                    if !list.iter().any(|e| e.id == d.id) {
                        bad.push(format!(
                            "elements: thiếu hệ {} {} (không bỏ được hệ)",
                            d.id, d.name
                        ));
                    }
                }
                if !bad.is_empty() {
                    return Err(bad);
                }
                cat.elements = pinned::elements(list, &default.elements);
            }
            Self::ItemGroups(x) => cat.item_groups = x.clone(),
            Self::Pets(list) => pets::put(list, cat, default)?,
            Self::ExpPotions(list) => exp_potions::put(list, cat, default)?,
        }
        Ok(())
    }

    /// Mục `key` như đang có trong `cat`. `mob_drops` chỉ gồm các quái có đồ rơi khác `default`.
    pub fn current(key: &str, cat: &Catalog, default: &Catalog) -> Option<Self> {
        Some(match key {
            DROP_BANDS => Self::DropBands(cat.drop_bands.clone()),
            MOB_DROPS => Self::MobDrops(
                cat.mobs
                    .iter()
                    .filter(|m| {
                        default
                            .mob(m.id)
                            .is_none_or(|d| MobDropSet::of(d) != MobDropSet::of(m))
                    })
                    .map(|m| (m.id, MobDropSet::of(m)))
                    .collect(),
            ),
            DROP_QUALITY => Self::DropQuality(cat.gear.drop_quality.clone()),
            SHOPS => Self::Shops(cat.shops.clone()),
            KIM_EXCHANGE => Self::KimExchange(cat.kim_exchange.clone()),
            MAP_BOSSES => Self::MapBosses(cat.map_bosses.clone()),
            MAPS => Self::Maps(cat.maps.clone()),
            NPCS => Self::Npcs(cat.npcs.clone()),
            PORTALS => Self::Portals(cat.portals.clone()),
            MOBS => Self::Mobs(cat.mobs.iter().map(MobStats::of).collect()),
            SPAWNS => Self::Spawns(cat.spawns.clone()),
            QUESTS => Self::Quests(cat.quests.clone()),
            GIFT_CODES => Self::GiftCodes(cat.gift_codes.clone()),
            LUCKY_FLIP => Self::LuckyFlip(cat.lucky_flip.clone()),
            SPEND_EVENT => Self::SpendEvent(cat.spend_event.clone()),
            TOPUP_EVENT => Self::TopupEvent(cat.topup_event.clone()),
            SNOW_EVENT => Self::SnowEvent(Box::new(cat.snow_event.clone())),
            SMITH => Self::Smith(Box::new(cat.smith.clone())),
            CRAFTS => Self::Crafts(cat.crafts.clone()),
            WELFARE => Self::Welfare(cat.welfare.clone()),
            DAILY => Self::Daily(cat.daily.clone()),
            WORLD_BOSSES => Self::WorldBosses(cat.world_bosses.clone()),
            OPEN => Self::Open(cat.opens.clone()),
            GEAR => Self::Gear(Box::new(GearTuning::of(&cat.gear))),
            LEVEL_MAIL => Self::LevelMail(cat.level_mails.clone()),
            LEVEL_EXP => Self::LevelExp(levels::rows_of(cat)),
            MARKET => Self::Market(cat.market.clone()),
            ALERTS => Self::Alerts(cat.alerts.clone()),
            DONATE => Self::Donate(cat.donate.clone()),
            BATTLE => Self::Battle(Box::new(cat.battle.clone())),
            CHARACTER => Self::Character(cat.character.clone()),
            AUTO => Self::Auto(cat.auto.clone()),
            ACTIVITY => Self::Activity(cat.activity.clone()),
            ARENA => Self::Arena(Box::new(cat.arena.clone())),
            CLAN_CAMP => Self::ClanCamp(Box::new(cat.clan_camp.clone())),
            CLAN_RAID => Self::ClanRaid(Box::new(cat.clan_raid.clone())),
            CLAN_SIEGE => Self::ClanSiege(Box::new(cat.clan_siege.clone())),
            GROUND => Self::Ground(cat.ground),
            LUYEN_NGUC => Self::LuyenNguc(cat.luyen_nguc.clone()),
            CLAN_RULES => Self::ClanRules(Box::new(cat.clan_rules.clone())),
            GOLD_BAR => Self::GoldBar(cat.gold_bar.clone()),
            PIN_LOCK => Self::PinLock(cat.pin_lock),
            REFERRAL => Self::Referral(cat.referral),
            CLAN_WAR => Self::ClanWar(Box::new(cat.clan_war.clone())),
            PROFILE => Self::Profile(cat.profile),
            SITE => Self::Site(cat.site.clone()),
            LOGIN_NOTICE => Self::LoginNotice(cat.login_notice.clone()),
            PACKAGE_GUARD => Self::PackageGuard(cat.package_guard.clone()),
            NPC_MENU => Self::NpcMenu(cat.npc_menu.clone()),
            TRIALS => Self::Trials(Box::new(cat.trials.clone())),
            MOB_AI => Self::MobAi(MobAiRules {
                tiers: cat.ai_tiers.clone(),
                boss: cat.ai_boss.clone(),
            }),
            ELEMENTS => Self::Elements(cat.elements.clone()),
            ITEM_GROUPS => Self::ItemGroups(cat.item_groups.clone()),
            CLAN_CORE => Self::ClanCore(Box::new(cat.clan_core.clone())),
            PETS => Self::Pets(pets::current(cat)),
            EXP_POTIONS => Self::ExpPotions(exp_potions::current(cat)),
            _ => return None,
        })
    }
}

/// JSON chuẩn của mục `key` trong `default` (`world.toml`), để băm làm dấu gốc của bản sửa (báo lệch world.toml,
/// docs/rules/admin.md#báo-lệch-worldtoml). Khác `Patch::current` ở `mob_drops`: gồm đồ rơi của **mọi** quái (bản sửa
/// chỉ lưu quái khác mặc định, nên dấu phải phủ cả bảng mặc định). Khoá object xếp theo thứ tự chữ, không khoảng trắng:
/// cùng dữ liệu luôn ra cùng chuỗi. `None` khi `key` không phải mục sửa được.
pub fn default_canonical(key: &str, default: &Catalog) -> Option<String> {
    let value = if key == MOB_DROPS {
        let all: MobDrops = default
            .mobs
            .iter()
            .map(|m| (m.id, MobDropSet::of(m)))
            .collect();
        serde_json::to_value(all).unwrap_or(Value::Null)
    } else {
        Patch::current(key, default, default)?.to_json()
    };
    let mut out = String::new();
    canonical(&value, &mut out);
    Some(out)
}

/// `v` thành chuỗi JSON với khoá object xếp theo thứ tự chữ (không phụ thuộc cách `serde_json` giữ thứ tự khoá).
fn canonical(v: &Value, out: &mut String) {
    match v {
        Value::Object(m) => {
            let mut keys: Vec<&String> = m.keys().collect();
            keys.sort();
            out.push('{');
            for (i, k) in keys.into_iter().enumerate() {
                if i > 0 {
                    out.push(',');
                }
                out.push_str(&Value::String(k.clone()).to_string());
                out.push(':');
                canonical(&m[k], out);
            }
            out.push('}');
        }
        Value::Array(items) => {
            out.push('[');
            for (i, x) in items.iter().enumerate() {
                if i > 0 {
                    out.push(',');
                }
                canonical(x, out);
            }
            out.push(']');
        }
        x => out.push_str(&x.to_string()),
    }
}

/// Mã có hơn một dòng trong bản sửa (chỉ dòng đầu được dùng nên phải báo).
fn repeated(what: &str, ids: impl Iterator<Item = u32>) -> Vec<String> {
    let mut seen = std::collections::BTreeSet::new();
    let mut dup = std::collections::BTreeSet::new();
    for id in ids {
        if !seen.insert(id) {
            dup.insert(id);
        }
    }
    dup.into_iter()
        .map(|id| format!("{what} {id} có hơn một dòng"))
        .collect()
}

/// `cat` thay mục của `patch`, đã kiểm. Lỗi là danh sách câu báo (không đổi gì).
pub fn patched(cat: &Catalog, default: &Catalog, patch: &Patch) -> Result<Catalog, Vec<String>> {
    let mut next = cat.clone();
    patch.apply(&mut next, default)?;
    let problems = next.problems();
    if problems.is_empty() {
        Ok(next)
    } else {
        Err(problems)
    }
}

/// `cat` với mục `key` về như `default`, đã kiểm như `patched`: mục khác đã sửa có thể trỏ tới thứ chỉ bản sửa của mục này
/// có (bảng rơi trỏ tới nhóm vật phẩm mới thêm, nhiệm vụ trỏ tới NPC mới…). Lỗi rỗng là `key` không phải mục sửa được.
pub fn reset(cat: &Catalog, default: &Catalog, key: &str) -> Result<Catalog, Vec<String>> {
    let Some(patch) = Patch::current(key, default, default) else {
        return Err(Vec::new());
    };
    patched(cat, default, &patch)
}

/// Cảnh báo (không chặn) cho bản sửa mục `key`: nhiệm vụ bị bỏ hay bớt bước, Pháp sư tách đá lãi hơn đập
/// (`smith::split_warnings`), Mở hộp (`open::warnings`: quà hiếm ra nhiều hơn, kỳ vọng vượt phí), `[gear]`
/// (`gear::tuning_warnings`: chỉ số món đã có đổi theo), thú cưng (`pets::warnings`: thú đã có đổi dòng gốc), bảng EXP (`levels::warnings`: cấp tối đa đổi, cấp đổi quá
/// 50%, mốc thấp hơn làm người chơi lên cấp ngay), Chợ trời (`market::warnings`: món đang bán giữ hạn, giá cũ), Luyện Ngục
/// (`luyen_nguc::warnings`: quái không rơi được gì từ bảng riêng), Lật hình may mắn (`lucky::warnings`: mốc không đạt
/// được trong đợt vì giới hạn ngày), và với
/// cửa hàng chỉ xét các dòng khác `world.toml`: giá dưới 50% hay trên 200% giá mặc định của cùng ô.
pub fn warnings(key: &str, next: &Catalog, default: &Catalog) -> Vec<String> {
    match key {
        SHOPS => shop_warnings(next, default),
        QUESTS => quest_warnings(next, default),
        SMITH => crate::smith::split_warnings(&next.smith, &default.smith),
        OPEN => crate::open::warnings(next, default),
        SNOW_EVENT => crate::snow::warnings(next, default),
        GEAR => crate::gear::tuning_warnings(&next.gear, &default.gear),
        PETS => pets::warnings(next, default),
        LEVEL_EXP => levels::warnings(next, default, "mặc định"),
        MARKET => crate::market::warnings(&next.market, &default.market),
        CHARACTER => pinned::character_warnings(next, default),
        ELEMENTS => pinned::element_warnings(next, default),
        ARENA => pinned::arena_warnings(next, default),
        GROUND => pinned::ground_warnings(next, default),
        LUYEN_NGUC => crate::luyen_nguc::warnings(next),
        LUCKY_FLIP => crate::lucky::warnings(&next.lucky_flip),
        CLAN_WAR => crate::clan::war::warnings(next),
        CLAN_SIEGE => crate::clan::war::siege_warnings(next),
        TRIALS => crate::trials::warnings(&next.trials, next.max_level()),
        _ => Vec::new(),
    }
    .into_iter()
    .chain(unlocked_gift_warnings(key, next))
    .collect()
}

/// Quà ai cũng nhận được, nhận lại được bằng nick phụ (Phúc lợi, thư mốc cấp, quà tham gia Boss thế giới, thưởng ngày Đấu
/// Trường, quà Thập Nhị Ải) mà có món không khoá ([`crate::items::RewardItem`]): người chơi lập nick phụ nhận rồi bán ở Chợ trời hay gửi thư
/// sang nick chính. Quà top, kết liễu, Sứ quân thì cần thắng thật, không cảnh báo.
fn unlocked_gift_warnings(key: &str, next: &Catalog) -> Vec<String> {
    use crate::items::RewardItem;
    let mut out = Vec::new();
    let mut check = |at: String, items: &[RewardItem]| {
        let free: Vec<String> = items
            .iter()
            .filter(|r| !r.locked)
            .map(|r| next.item_name(r.item))
            .collect();
        if !free.is_empty() {
            out.push(format!(
                "{at}: {} không khoá: nick phụ nhận được rồi bán ở Chợ trời hay gửi thư sang nick chính",
                free.join(", ")
            ));
        }
    };
    match key {
        WELFARE => {
            let w = &next.welfare;
            for (i, g) in w.day.iter().enumerate() {
                check(format!("Điểm danh quà ngày {}", i + 1), &g.items);
            }
            for (part, rows) in [
                ("Mốc tháng", &w.month),
                ("Quà thăng cấp", &w.level),
                ("Quà online", &w.online),
            ] {
                for m in rows {
                    check(format!("{part} {}", m.need), &m.gift.items);
                }
            }
        }
        LEVEL_MAIL => {
            for m in &next.level_mails {
                check(format!("Thư mốc cấp {}", m.level), &m.gift.items);
            }
        }
        WORLD_BOSSES => {
            for b in &next.world_bosses {
                let name = next
                    .spawn(b.spawn)
                    .and_then(|s| next.mob(s.mob))
                    .map_or_else(|| format!("spawn {}", b.spawn), |m| m.name.clone());
                for t in &b.tiers {
                    // Món của ô ngẫu nhiên có thể ra không khoá (không khoá hẳn hay khoá theo %) cũng tính như món không khoá.
                    let draws = t.reward.random.iter().flat_map(|d| &d.picks);
                    let loose = draws
                        .filter(|k| {
                            crate::wallet::Currency::of_item(k.item).is_none()
                                && k.lock() < crate::items::LOCK_SCALE
                        })
                        .map(|k| RewardItem {
                            item: k.item,
                            qty: 1,
                            locked: false,
                        });
                    let items: Vec<RewardItem> =
                        t.reward.items.iter().copied().chain(loose).collect();
                    check(
                        format!("Boss {name} quà tham gia cấp {}+", t.min_level),
                        &items,
                    );
                }
            }
        }
        ARENA => {
            for (i, g) in next.arena.ranked.daily_rewards.iter().enumerate() {
                check(format!("Đấu Trường thưởng ngày bậc {}", i + 1), &g.items);
            }
        }
        TRIALS => {
            for b in &next.trials.gifts {
                for g in &b.rows {
                    let items: Vec<RewardItem> = g
                        .picks
                        .iter()
                        .map(|k| RewardItem {
                            item: k.item,
                            qty: 1,
                            locked: k.lock() >= crate::items::LOCK_SCALE,
                        })
                        .collect();
                    check(
                        format!("Vượt Tháp cấp {}–{} tầng {}", b.from, b.to, g.gate),
                        &items,
                    );
                }
            }
        }
        _ => {}
    }
    out
}

/// Nhiệm vụ bị bỏ hay bớt bước so với `world.toml`: người đang làm giữ tiến độ, nhưng người đang ở bước bị bỏ được tính
/// là xong các bước và nhận thưởng ngay (`quests::settle`).
fn quest_warnings(next: &Catalog, default: &Catalog) -> Vec<String> {
    let mut out = Vec::new();
    for d in &default.quests {
        match next.quest(d.id) {
            None => out.push(format!(
                "Nhiệm vụ {} {} bị bỏ: người đang làm giữ nguyên tiến độ nhưng không làm tiếp được; nhiệm vụ cần nó \
                 không ai nhận được nữa",
                d.id, d.name
            )),
            Some(q) if q.steps.len() < d.steps.len() => out.push(format!(
                "Nhiệm vụ {} {} còn {} bước (mặc định {}): người đang ở bước sau bước {} được tính xong và nhận thưởng ngay",
                q.id,
                q.name,
                q.steps.len(),
                d.steps.len(),
                q.steps.len()
            )),
            Some(_) => {}
        }
    }
    out
}

fn shop_warnings(next: &Catalog, default: &Catalog) -> Vec<String> {
    use crate::shops::ShopRowDef;
    // Cửa hàng trả bằng vật phẩm (Lôi Đài): không phải giá Xu, Kim; so riêng theo mã vật phẩm trả.
    let currency = |s: &ShopDef, r: &ShopRowDef| -> u32 {
        match crate::shops::pay_of(s, r) {
            Some(crate::shops::Pay::Item(id)) => 0x100 + id,
            Some(crate::shops::Pay::Wallet(c)) => c as u32,
            None => u32::MAX,
        }
    };
    let mut out = Vec::new();
    for s in &next.shops {
        let old_shop = default.shops.iter().find(|d| d.id == s.id);
        for r in &s.rows {
            let old =
                old_shop.and_then(|d| d.rows.iter().find(|x| x.slot == r.slot).map(|x| (d, x)));
            if old.is_some_and(|(d, x)| x == r && currency(d, x) == currency(s, r)) {
                continue;
            }
            let at = format!(
                "{} (cửa hàng {}), ô {} {}",
                s.name,
                s.id,
                r.slot,
                next.item_name(r.item)
            );
            if let Some((_, x)) =
                old.filter(|(d, x)| x.item == r.item && currency(d, x) == currency(s, r))
            {
                if r.price * 2 < x.price || r.price > x.price * 2 {
                    let pct = (r.price as f64 / x.price as f64 * 100.0).round();
                    out.push(format!(
                        "{at}: giá {} bằng {pct}% giá mặc định {}",
                        r.price, x.price
                    ));
                }
            }
        }
    }
    out
}

/// Một chỗ khác giữa hai bản: `path` như `shops[id=3].rows[slot=2].price`.
#[derive(Debug, Clone, PartialEq, serde::Serialize)]
pub struct Change {
    pub path: String,
    /// `None` là dòng mới thêm.
    pub before: Option<Value>,
    /// `None` là dòng bị bỏ.
    pub after: Option<Value>,
}

/// Các ô khác nhau giữa hai JSON cùng dạng. Mảng các object có `id`, `slot`, `spawn`, `code`, `level`, `min_level`, `row` hay `item` thì so theo
/// trường đó (thêm, bớt một dòng không làm các dòng sau thành "đổi"); mảng khác so theo vị trí.
pub fn diff(before: &Value, after: &Value) -> Vec<Change> {
    let (mut a, mut b) = (BTreeMap::new(), BTreeMap::new());
    flatten("", before, &mut a);
    flatten("", after, &mut b);
    let mut out = Vec::new();
    for (path, va) in &a {
        match b.get(path) {
            Some(vb) if vb == va => {}
            vb => out.push(Change {
                path: path.clone(),
                before: Some(va.clone()),
                after: vb.cloned(),
            }),
        }
    }
    for (path, vb) in &b {
        if !a.contains_key(path) {
            out.push(Change {
                path: path.clone(),
                before: None,
                after: Some(vb.clone()),
            });
        }
    }
    out.sort_by(|x, y| x.path.cmp(&y.path));
    out
}

const ID_FIELDS: [&str; 8] = [
    "id",
    "slot",
    "spawn",
    "code",
    "level",
    "min_level",
    "row",
    "item",
];

fn flatten(prefix: &str, v: &Value, out: &mut BTreeMap<String, Value>) {
    let join = |k: &str| {
        if prefix.is_empty() {
            k.to_string()
        } else {
            format!("{prefix}.{k}")
        }
    };
    match v {
        Value::Object(m) => {
            for (k, x) in m {
                flatten(&join(k), x, out);
            }
        }
        Value::Array(items) if items.iter().all(|x| !x.is_object() && !x.is_array()) => {
            // Mảng số (danh sách món, trọng số): một ô.
            out.insert(prefix.to_string(), v.clone());
        }
        Value::Array(items) => {
            let field = ID_FIELDS.into_iter().find(|f| {
                let keys: Vec<&Value> = items.iter().filter_map(|x| x.get(*f)).collect();
                keys.len() == items.len() && {
                    let mut seen: Vec<String> = keys.iter().map(|k| k.to_string()).collect();
                    seen.sort();
                    seen.dedup();
                    seen.len() == items.len()
                }
            });
            for (i, x) in items.iter().enumerate() {
                let tag = match field.and_then(|f| x.get(f).map(|k| (f, k))) {
                    Some((f, k)) => format!("{prefix}[{f}={k}]"),
                    None => format!("{prefix}[{i}]"),
                };
                flatten(&tag, x, out);
            }
        }
        _ => {
            out.insert(prefix.to_string(), v.clone());
        }
    }
}

#[cfg(test)]
mod tests;
#[cfg(test)]
mod tests_exp_potions;
#[cfg(test)]
mod tests_groups;
#[cfg(test)]
mod tests_pets;
#[cfg(test)]
mod tests_world;
