//! Toàn bộ `data/world.toml` đã kiểm, tra theo mã. Định dạng: docs/rules/world-data.md

use serde::Deserialize;

use super::*;
use crate::match3::AiWeights;

#[derive(Debug, Clone, Deserialize)]
#[serde(deny_unknown_fields)]
pub struct Catalog {
    pub start: Start,
    /// `[mã vật phẩm, số lượng]`.
    #[serde(default)]
    pub start_items: Vec<(u32, u16)>,
    #[serde(default)]
    pub character: CharacterRules,
    #[serde(default = "default_elements", rename = "element")]
    pub elements: Vec<ElementDef>,
    /// Mốc EXP tích luỹ bắt đầu mỗi cấp, thêm mốc chặn trên. Không khai thì `100 × cấp²` mỗi cấp, tối đa cấp 150.
    #[serde(default)]
    pub level_exp: Vec<u64>,
    #[serde(default, rename = "item")]
    pub items: Vec<ItemDef>,
    #[serde(default, rename = "skill")]
    pub skills: Vec<SkillDef>,
    #[serde(default, rename = "map")]
    pub maps: Vec<MapDef>,
    #[serde(default, rename = "npc")]
    pub npcs: Vec<NpcDef>,
    #[serde(default, rename = "portal")]
    pub portals: Vec<PortalDef>,
    /// Bản đồ thế giới: cấp, khoá theo nhiệm vụ, map chưa mở (docs/rules/movement.md#khoá-bản-đồ).
    #[serde(default)]
    pub world_map: WorldMapDef,
    #[serde(default, rename = "mob")]
    pub mobs: Vec<MobDef>,
    #[serde(default, rename = "spawn")]
    pub spawns: Vec<SpawnDef>,
    #[serde(default)]
    pub battle: BattleRules,
    #[serde(default = "default_ai_tiers", rename = "ai_tier")]
    pub ai_tiers: Vec<AiTier>,
    #[serde(default = "default_ai_boss")]
    pub ai_boss: AiWeights,
    #[serde(default, rename = "quest")]
    pub quests: Vec<QuestDef>,
    #[serde(default)]
    pub daily: crate::daily::DailyRules,
    #[serde(default, rename = "world_boss")]
    pub world_bosses: Vec<crate::boss::WorldBossDef>,
    /// Boss bản đồ máu chung (docs/rules/boss.md#boss-bản-đồ).
    #[serde(default, rename = "map_boss")]
    pub map_bosses: Vec<crate::boss::MapBossDef>,
    #[serde(default)]
    pub ground: crate::ground::GroundRules,
    #[serde(default, rename = "drop_band")]
    pub drop_bands: Vec<crate::ground::DropBand>,
    /// Nhóm vật phẩm đặt tên cho rương rơi (docs/rules/drops.md#nhóm-vật-phẩm).
    #[serde(default, rename = "item_group")]
    pub item_groups: Vec<crate::ground::ItemGroup>,
    /// Trang bị thường theo cấp (`ground::gear_of_level`) cho dòng rơi `gear_level`, tính sẵn khi nạp (`parse`) và sau mỗi
    /// bản sửa (`tuning::Patch::apply`), không tính lại mỗi lần bốc. Đổi `items` hay `gear` bằng tay thì gọi
    /// `refresh_gear_pools`. Không có trong world.toml.
    #[serde(skip)]
    pub gear_pools: std::collections::BTreeMap<u16, Vec<u32>>,
    #[serde(default, rename = "shop")]
    pub shops: Vec<crate::shops::ShopDef>,
    #[serde(default)]
    pub kim_exchange: crate::shops::ExchangeRules,
    #[serde(default)]
    pub smith: crate::smith::SmithRules,
    #[serde(default)]
    pub welfare: crate::welfare::WelfareRules,
    #[serde(default)]
    pub gear: crate::gear::GearRules,
    #[serde(default, rename = "craft")]
    pub crafts: Vec<crate::craft::CraftDef>,
    #[serde(default, rename = "open")]
    pub opens: Vec<crate::open::OpenDef>,
    #[serde(default, rename = "gift_code")]
    pub gift_codes: Vec<crate::giftcode::GiftCode>,
    /// Lật hình may mắn (docs/rules/lucky.md).
    #[serde(default)]
    pub lucky_flip: crate::lucky::LuckyRules,
    /// Mốc tiêu Kim (docs/rules/spend.md).
    #[serde(default)]
    pub spend_event: crate::spend::SpendRules,
    /// Mốc nạp (docs/rules/topup.md).
    #[serde(default)]
    pub topup_event: crate::topup::TopupRules,
    /// Sự kiện Noel (docs/rules/snow.md).
    #[serde(default)]
    pub snow_event: crate::snow::SnowRules,
    /// Điểm năng động của Hương Lão (docs/rules/activity.md).
    #[serde(default)]
    pub activity: crate::activity::ActivityRules,
    /// Giờ tự động đánh quái (docs/rules/auto.md).
    #[serde(default)]
    pub auto: crate::auto::AutoRules,
    /// Thư quà đạt cấp (docs/rules/mail.md#thư-quà-đạt-cấp).
    #[serde(default, rename = "level_mail")]
    pub level_mails: Vec<crate::mail::level::LevelMail>,
    /// Luyện Ngục 1–4: nhẫn theo tầng, EXP (docs/rules/luyen-nguc.md).
    #[serde(default)]
    pub luyen_nguc: crate::luyen_nguc::LuyenNgucRules,
    /// Thanh vàng: điểm mỗi thỏi vàng, mức đầy, kỳ, thưởng (docs/rules/gold-bar.md).
    #[serde(default)]
    pub gold_bar: crate::gold_bar::GoldBarRules,
    /// Khoá đồ: số giờ mở sau khi nhập đúng mã (docs/rules/pin-lock.md).
    #[serde(default)]
    pub pin_lock: crate::pin_lock::PinLockRules,
    /// Mã giới thiệu: % thưởng khi người nhập mã ủng hộ (docs/rules/referral.md).
    #[serde(default)]
    pub referral: crate::referral::ReferralRules,
    /// Giá Đổi tên và Ngoại hình (docs/rules/profile.md).
    #[serde(default)]
    pub profile: crate::profile::ProfileRules,
    /// Cài đặt trang web: bật tắt đăng nhập, đăng ký, tải game, link, thông báo (docs/rules/site.md).
    #[serde(default)]
    pub site: crate::site::SiteRules,
    /// Hộp thông báo ở màn Đăng nhập của game (docs/rules/login-notice.md).
    #[serde(default)]
    pub login_notice: crate::login_notice::LoginNoticeRules,
    /// App nguy hiểm trong máy: nhóm gói của Android, iOS (docs/rules/package-guard.md).
    #[serde(default)]
    pub package_guard: crate::package_guard::PackageGuardRules,
    /// Nút hộp thoại NPC đang tắt (docs/rules/npc-menu.md#tắt-một-nút).
    #[serde(default)]
    pub npc_menu: crate::npc_menu::NpcMenuRules,
    /// Đấu Trường và Khiêu chiến tự do (docs/rules/arena.md).
    #[serde(default)]
    pub arena: crate::arena::ArenaRules,
    /// Luật chung của sứ quân: phí và cấp lập, bảng theo cấp, góp, số chức, mục tiêu tuần (docs/rules/clan.md#số-và-luật).
    #[serde(default)]
    pub clan_core: crate::clan::ClanCore,
    /// Doanh Trại M26, Binh pháp, Quân nhu của sứ quân (docs/rules/clan.md#doanh-trại).
    #[serde(default)]
    pub clan_camp: crate::clan::CampRules,
    /// Tiễu phỉ: lượt đánh phỉ của sứ quân ở Sơn Trại M27 (docs/rules/clan.md#tiễu-phỉ).
    #[serde(default)]
    pub clan_raid: crate::clan::RaidRules,
    /// Từ cấm (tên, cáo thị, chat sứ quân) và thưởng sứ quân sau boss thế giới (docs/rules/clan.md#lọc-từ-cấm).
    #[serde(default)]
    pub clan_rules: crate::clan::ClanRules,
    /// Tranh hùng 12 châu: khởi binh, Công thành đánh quái thủ thành, quyền lợi giữ châu (docs/rules/clan.md#12-châu).
    #[serde(default)]
    pub clan_siege: crate::clan::SiegeRules,
    /// Tranh Bá Sứ Quân: lịch, chiến trường, Đại Thú Vương, điểm PK, quà theo hạng (docs/rules/clan.md#tranh-bá-sứ-quân).
    #[serde(default)]
    pub clan_war: crate::clan::WarRules,
    /// Chợ trời: phí, thời gian bán, phí chợ, khoảng giá (docs/rules/market.md#cấu-hình).
    #[serde(default)]
    pub market: crate::market::MarketRules,
    /// Ngưỡng cảnh báo bất thường của trang quản trị (docs/rules/admin.md#cảnh-báo-bất-thường).
    #[serde(default)]
    pub alerts: crate::alerts::AlertRules,
    /// Ủng hộ trên trang web: ngân hàng, mẫu nội dung, tỉ lệ Kim (docs/rules/donate.md#cấu-hình).
    #[serde(default)]
    pub donate: crate::donate::DonateRules,
    /// Thập Nhị Ải: ải, tuyệt chiêu, thẻ Quân Lệnh (docs/remake/thap-nhi-ai-plan.md).
    #[serde(default)]
    pub trials: crate::trials::TrialRules,
}

pub const BUILTIN: &str = include_str!("../../../../data/world.toml");

pub const SAMPLE: &str = include_str!("../../../../tests/sample-world.toml");

/// `world.toml` trước ngày 24/12/2026: số đo game gốc và mặc định cũ của project. Từ ngày đó `data/world.toml` mang số
/// chủ game đã chỉnh trên production (docs/rules/world-data.md), còn test đo đạc vẫn chạy trên bản này.
#[cfg(any(test, feature = "test-data"))]
pub const MEASURED: &str = include_str!("../../../../tests/measured-world.toml");

impl Catalog {
    pub fn parse(text: &str) -> Result<Self, String> {
        let mut cat: Catalog = toml::from_str(text).map_err(|e| format!("Sai cú pháp: {e}"))?;
        // Không khai `[[open]]` nào: dùng bảng đập trứng, mở rương trong code (docs/rules/open.md#cấu-hình).
        if !Self::declares(text, "open") {
            cat.opens = crate::open::usable_defaults(&cat);
        }
        cat.refresh_gear_pools();
        let problems = cat.problems();
        if problems.is_empty() {
            Ok(cat)
        } else {
            Err(problems.join("\n"))
        }
    }

    /// File có khai bảng `[[key]]` hay `key = …` ở gốc không (phân biệt "không khai" với "khai rỗng").
    fn declares(text: &str, key: &str) -> bool {
        #[derive(serde::Deserialize)]
        struct Keys {
            #[serde(flatten)]
            keys: std::collections::HashMap<String, serde::de::IgnoredAny>,
        }
        toml::from_str::<Keys>(text).is_ok_and(|k| k.keys.contains_key(key))
    }

    pub fn builtin() -> Self {
        Self::parse(BUILTIN).expect("data/world.toml đi kèm phải hợp lệ (có test kiểm tra)")
    }

    /// Tính lại `gear_pools` theo bảng vật phẩm và `[gear]` đang có.
    pub fn refresh_gear_pools(&mut self) {
        self.gear_pools = crate::ground::gear_pools(self);
    }

    /// Test dựa vào các số đã đo (bảng rơi, phí, quà, chỉ số gốc) dùng bản này: `data/world.toml` đổi theo số chủ game chỉnh,
    /// bản này đứng yên (`tests/measured-world.toml`).
    #[cfg(any(test, feature = "test-data"))]
    pub fn measured() -> Self {
        Self::parse(MEASURED).expect("tests/measured-world.toml phải hợp lệ")
    }

    /// Test dựa vào nội dung cụ thể dùng file này để không đổi theo dữ liệu thật.
    pub fn sample() -> Self {
        Self::parse(SAMPLE).expect("tests/sample-world.toml phải hợp lệ")
    }

    pub fn quest(&self, id: u32) -> Option<&QuestDef> {
        self.quests.iter().find(|q| q.id == id)
    }

    pub fn npc(&self, id: u32) -> Option<&NpcDef> {
        self.npcs.iter().find(|n| n.id == id)
    }

    pub fn map(&self, id: u16) -> Option<&MapDef> {
        self.maps.iter().find(|m| m.id == id)
    }

    pub fn item(&self, id: u32) -> Option<&ItemDef> {
        self.items.iter().find(|i| i.id == id)
    }

    pub fn item_name(&self, id: u32) -> String {
        self.item(id)
            .map_or_else(|| format!("Vật phẩm #{id}"), |i| i.name.clone())
    }

    pub fn max_durability(&self, id: u32) -> u32 {
        self.item(id).map_or(0, ItemDef::max_durability)
    }

    pub fn hammers(&self, id: u32) -> u32 {
        self.item(id).map_or(0, ItemDef::hammers)
    }

    pub fn stack(&self, id: u32) -> u16 {
        self.item(id).map_or(1, |i| i.stack.max(1))
    }

    pub fn max_level(&self) -> u16 {
        if self.level_exp.len() >= 2 {
            (self.level_exp.len() - 1) as u16
        } else {
            150
        }
    }

    /// `level` từ 1.
    pub fn exp_to_next(&self, level: u16) -> u64 {
        let l = level.clamp(1, self.max_level()) as usize;
        match self.level_exp.get(l) {
            Some(&to) => to - self.level_exp[l - 1],
            None => 100 * (l as u64) * (l as u64),
        }
    }

    pub fn element(&self, id: u8) -> Option<&ElementDef> {
        self.elements.iter().find(|e| e.id == id)
    }

    /// Tên hệ trong world.toml (`[[element]] name`); món không hệ (mã 0) hay mã lạ là `None`.
    pub fn element_name(&self, id: u8) -> Option<&str> {
        self.element(id).map(|e| e.name.as_str())
    }

    pub fn skill(&self, id: u32) -> Option<&SkillDef> {
        self.skills.iter().find(|k| k.id == id)
    }

    pub fn mob_ai<'a>(&'a self, m: &'a MobDef) -> &'a AiWeights {
        if let Some(a) = &m.ai {
            return a;
        }
        if m.boss {
            return &self.ai_boss;
        }
        self.ai_tiers
            .iter()
            .find(|t| m.level <= t.max_level)
            .or(self.ai_tiers.last())
            .map_or(&self.ai_boss, |t| &t.ai)
    }

    pub fn mob_skills(&self, m: &MobDef) -> Vec<&SkillDef> {
        match &m.skills {
            Some(ids) => ids.iter().filter_map(|&id| self.skill(id)).collect(),
            None => self
                .skills
                .iter()
                .filter(|k| k.element == m.element)
                .collect(),
        }
    }

    pub fn mob_exp(&self, m: &MobDef) -> u64 {
        m.exp.unwrap_or_else(|| {
            let b = &self.battle;
            (b.mob_exp_mul * (m.level as f64).powf(b.mob_exp_pow)).round() as u64
        })
    }

    pub fn mob(&self, id: u32) -> Option<&MobDef> {
        self.mobs.iter().find(|m| m.id == id)
    }

    pub fn world_boss(&self, spawn: u32) -> Option<&crate::boss::WorldBossDef> {
        self.world_bosses.iter().find(|b| b.spawn == spawn)
    }

    pub fn map_boss(&self, spawn: u32) -> Option<&crate::boss::MapBossDef> {
        self.map_bosses.iter().find(|b| b.spawn == spawn)
    }

    pub fn spawn(&self, id: u32) -> Option<&SpawnDef> {
        self.spawns.iter().find(|s| s.id == id)
    }

    pub fn portal(&self, id: u32) -> Option<&PortalDef> {
        self.portals.iter().find(|p| p.id == id)
    }

    pub fn map_name(&self, id: u16) -> String {
        self.map(id)
            .map_or_else(|| format!("bản đồ {id}"), |m| m.name.clone())
    }

    pub fn inside(&self, map: u16, x: u16, y: u16) -> bool {
        self.map(map).is_some_and(|m| x < m.width && y < m.height)
    }

    /// Mọi lỗi của dữ liệu (rỗng là hợp lệ); cũng dùng để kiểm bản sửa của quản trị viên (`tuning`).
    pub fn problems(&self) -> Vec<String> {
        let mut out = Vec::new();
        check_levels(self, &mut out);
        duplicates(&mut out, "bản đồ", self.maps.iter().map(|m| m.id as u32));
        duplicates(&mut out, "NPC", self.npcs.iter().map(|n| n.id));
        duplicates(&mut out, "cổng", self.portals.iter().map(|p| p.id));
        duplicates(&mut out, "quái", self.mobs.iter().map(|m| m.id));
        duplicates(&mut out, "spawn", self.spawns.iter().map(|s| s.id));
        duplicates(&mut out, "nhiệm vụ", self.quests.iter().map(|q| q.id));
        check_items(self, &mut out);
        check_elements(self, &mut out);
        check_skills(self, &mut out);
        check_map_names(self, &mut out);
        check_mobs(self, &mut out);
        self.number_problems(&mut out);
        check_battle(self, &mut out);
        check_places(self, &mut out);
        check_quests(self, &mut out);
        crate::daily::problems(self, &mut out);
        crate::boss::problems(self, &mut out);
        crate::boss::map_problems(self, &mut out);
        crate::ground::problems(self, &mut out);
        crate::shops::problems(self, &mut out);
        crate::smith::problems(self, &mut out);
        crate::welfare::problems(self, &mut out);
        crate::open::problems(self, &mut out);
        crate::gear::problems(self, &mut out);
        crate::craft::problems(self, &mut out);
        crate::giftcode::problems(self, &mut out);
        crate::lucky::problems(self, &mut out);
        crate::spend::problems(self, &mut out);
        crate::topup::problems(self, &mut out);
        crate::snow::problems(self, &mut out);
        crate::activity::problems(self, &mut out);
        crate::auto::problems(self, &mut out);
        crate::luyen_nguc::problems(self, &mut out);
        crate::gold_bar::problems(self, &mut out);
        crate::pin_lock::problems(self, &mut out);
        crate::referral::problems(self, &mut out);
        crate::profile::problems(self, &mut out);
        crate::site::problems(self, &mut out);
        crate::login_notice::problems(self, &mut out);
        crate::package_guard::problems(self, &mut out);
        crate::npc_menu::problems(self, &mut out);
        crate::arena::problems(self, &mut out);
        crate::titles::problems(self, &mut out);
        crate::clan::base::problems(self, &mut out);
        crate::clan::camp::problems(self, &mut out);
        crate::clan::raid::problems(self, &mut out);
        crate::clan::rules::problems(self, &mut out);
        crate::clan::siege::problems(self, &mut out);
        crate::clan::war::problems(self, &mut out);
        crate::mail::level::problems(self, &mut out);
        crate::market::problems(self, &mut out);
        crate::alerts::problems(self, &mut out);
        crate::donate::problems(self, &mut out);
        crate::trials::problems(self, &mut out);
        out
    }
}
