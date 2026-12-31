//! Quyền của tài khoản quản trị (docs/rules/admin.md#vai-trò-và-quyền): hai loại tài khoản, Super admin (mọi quyền) và
//! Admin thường (đúng các quyền được tích). Quyền là (nhóm, mức) theo nhóm của menu quản trị, mức Xem hay Sửa (Sửa kéo
//! theo Xem), cộng quyền riêng Tặng đồ/tiền. Quản lý tài khoản admin chỉ Super admin có. Bảng đường dẫn → quyền nằm ở
//! `crates/admin/src/perms.rs`.

use strum::{EnumIter, IntoEnumIterator};

use crate::action::Msg;
use crate::tuning;

/// Nhóm quyền, theo nhóm của menu (thứ tự như menu). "Hệ thống" không phải nhóm: là quyền riêng `Perm::Accounts`.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, EnumIter)]
pub enum PermGroup {
    /// Theo dõi: tổng quan, người chơi, cảnh báo, bảng xếp hạng.
    Watch,
    /// Lệnh: thao tác với người chơi và tài khoản game, thư, thông báo, Chợ trời.
    Commands,
    /// Cấu hình game: tổng quan cấu hình, mô phỏng trận, kiểm và xuất world.toml (chỉ có mức Xem).
    Config,
    World,
    Economy,
    Rewards,
    Events,
    /// Nhật ký: thống kê, lịch sử (chỉ có mức Xem).
    Logs,
}

impl PermGroup {
    pub fn code(self) -> &'static str {
        match self {
            Self::Watch => "watch",
            Self::Commands => "commands",
            Self::Config => "config",
            Self::World => "world",
            Self::Economy => "economy",
            Self::Rewards => "rewards",
            Self::Events => "events",
            Self::Logs => "logs",
        }
    }

    pub fn view(self) -> Perm {
        match self {
            Self::Watch => Perm::WatchView,
            Self::Commands => Perm::CommandsView,
            Self::Config => Perm::ConfigView,
            Self::World => Perm::WorldView,
            Self::Economy => Perm::EconomyView,
            Self::Rewards => Perm::RewardsView,
            Self::Events => Perm::EventsView,
            Self::Logs => Perm::LogsView,
        }
    }

    /// `None` khi nhóm không có gì để sửa (Cấu hình game, Nhật ký).
    pub fn edit(self) -> Option<Perm> {
        match self {
            Self::Watch => Some(Perm::WatchEdit),
            Self::Commands => Some(Perm::CommandsEdit),
            Self::World => Some(Perm::WorldEdit),
            Self::Economy => Some(Perm::EconomyEdit),
            Self::Rewards => Some(Perm::RewardsEdit),
            Self::Events => Some(Perm::EventsEdit),
            Self::Config | Self::Logs => None,
        }
    }
}

impl Msg for PermGroup {
    fn key(&self) -> &'static str {
        match self {
            Self::Watch => "admin.text.perm_group.watch",
            Self::Commands => "admin.text.perm_group.commands",
            Self::Config => "admin.text.perm_group.config",
            Self::World => "admin.text.perm_group.world",
            Self::Economy => "admin.text.perm_group.economy",
            Self::Rewards => "admin.text.perm_group.rewards",
            Self::Events => "admin.text.perm_group.events",
            Self::Logs => "admin.text.perm_group.logs",
        }
    }
}

/// Một quyền. Mã (`code`) lưu trong database (`admin_accounts.perms` của Admin thường, migration 0049) và trả ra API.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, Default, EnumIter)]
pub enum Perm {
    #[default]
    WatchView,
    WatchEdit,
    CommandsView,
    CommandsEdit,
    ConfigView,
    WorldView,
    WorldEdit,
    EconomyView,
    EconomyEdit,
    RewardsView,
    RewardsEdit,
    EventsView,
    EventsEdit,
    LogsView,
    /// Tặng đồ/tiền: mọi lệnh làm người chơi có thêm món hay tiền (thư có quà, thêm đồ, sửa tiền, hoàn đồ, lô mã quà,
    /// mã quà trong cấu hình).
    Gift,
    /// Quản lý tài khoản admin: tạo, khoá, đặt lại mật khẩu, đổi quyền (menu Hệ thống). Chỉ Super admin có, không tích
    /// cho Admin thường được.
    Accounts,
}

impl Perm {
    pub fn code(self) -> &'static str {
        match self {
            Self::WatchView => "watch.view",
            Self::WatchEdit => "watch.edit",
            Self::CommandsView => "commands.view",
            Self::CommandsEdit => "commands.edit",
            Self::ConfigView => "config.view",
            Self::WorldView => "world.view",
            Self::WorldEdit => "world.edit",
            Self::EconomyView => "economy.view",
            Self::EconomyEdit => "economy.edit",
            Self::RewardsView => "rewards.view",
            Self::RewardsEdit => "rewards.edit",
            Self::EventsView => "events.view",
            Self::EventsEdit => "events.edit",
            Self::LogsView => "logs.view",
            Self::Gift => "gift",
            Self::Accounts => "accounts",
        }
    }

    pub fn from_code(s: &str) -> Option<Perm> {
        Self::iter().find(|p| p.code() == s)
    }

    fn bit(self) -> u32 {
        1 << (self as u32)
    }

    /// Nhóm của quyền theo mức; `None` cho quyền riêng (Tặng đồ/tiền, Quản lý tài khoản admin).
    pub fn group(self) -> Option<PermGroup> {
        PermGroup::iter().find(|g| g.view() == self || g.edit() == Some(self))
    }

    /// Quyền Xem đi kèm khi đây là quyền Sửa.
    fn view_of_edit(self) -> Option<Perm> {
        self.group()
            .filter(|g| g.edit() == Some(self))
            .map(PermGroup::view)
    }
}

impl Msg for Perm {
    fn key(&self) -> &'static str {
        match self {
            Self::WatchView => "admin.text.perm.watch_view",
            Self::WatchEdit => "admin.text.perm.watch_edit",
            Self::CommandsView => "admin.text.perm.commands_view",
            Self::CommandsEdit => "admin.text.perm.commands_edit",
            Self::ConfigView => "admin.text.perm.config_view",
            Self::WorldView => "admin.text.perm.world_view",
            Self::WorldEdit => "admin.text.perm.world_edit",
            Self::EconomyView => "admin.text.perm.economy_view",
            Self::EconomyEdit => "admin.text.perm.economy_edit",
            Self::RewardsView => "admin.text.perm.rewards_view",
            Self::RewardsEdit => "admin.text.perm.rewards_edit",
            Self::EventsView => "admin.text.perm.events_view",
            Self::EventsEdit => "admin.text.perm.events_edit",
            Self::LogsView => "admin.text.perm.logs_view",
            Self::Gift => "admin.text.perm.gift",
            Self::Accounts => "admin.text.perm.accounts",
        }
    }
}

/// Tập quyền (một bit mỗi quyền).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Default)]
pub struct PermSet(u32);

impl PermSet {
    pub fn all() -> Self {
        Perm::iter().collect()
    }
    pub fn contains(self, p: Perm) -> bool {
        self.0 & p.bit() != 0
    }
    pub fn insert(&mut self, p: Perm) {
        self.0 |= p.bit();
    }
    pub fn remove(&mut self, p: Perm) {
        self.0 &= !p.bit();
    }
    /// Theo thứ tự của `Perm`.
    pub fn iter(self) -> impl Iterator<Item = Perm> {
        Perm::iter().filter(move |p| self.contains(*p))
    }
    pub fn codes(self) -> Vec<&'static str> {
        self.iter().map(Perm::code).collect()
    }
    /// Sửa kéo theo Xem: thêm quyền Xem của mọi quyền Sửa đang có.
    pub fn with_views(mut self) -> Self {
        for p in self.iter() {
            if let Some(v) = p.view_of_edit() {
                self.insert(v);
            }
        }
        self
    }
}

impl FromIterator<Perm> for PermSet {
    fn from_iter<I: IntoIterator<Item = Perm>>(it: I) -> Self {
        let mut s = PermSet::default();
        for p in it {
            s.insert(p);
        }
        s
    }
}

/// Loại tài khoản. Mã lưu ở `admin_accounts.role` (migration 0049).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, Default, EnumIter)]
pub enum Role {
    /// Super admin: mọi quyền, kể cả Quản lý tài khoản admin; không bỏ được quyền nào.
    Super,
    /// Admin thường: đúng các quyền được tích, không bao giờ có Quản lý tài khoản admin. Mặc định của tài khoản mới.
    #[default]
    Admin,
}

impl Role {
    pub fn code(self) -> &'static str {
        match self {
            Self::Super => "super",
            Self::Admin => "admin",
        }
    }

    pub fn from_code(s: &str) -> Option<Role> {
        Self::iter().find(|r| r.code() == s)
    }

    /// Quyền lúc mới tạo (hay lúc hạ từ Super admin xuống): Super admin mọi quyền, Admin thường Xem mọi nhóm.
    pub fn defaults(self) -> PermSet {
        match self {
            Self::Super => PermSet::all(),
            Self::Admin => PermGroup::iter().map(PermGroup::view).collect(),
        }
    }

    /// Lời mô tả vai trò (màn Tài khoản quản trị).
    pub fn info(self) -> RoleInfo {
        RoleInfo(self)
    }
}

impl Msg for Role {
    fn key(&self) -> &'static str {
        match self {
            Self::Super => "admin.text.role.super",
            Self::Admin => "admin.text.role.admin",
        }
    }
}

/// Mô tả một vai trò.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Default)]
pub struct RoleInfo(pub Role);

impl Msg for RoleInfo {
    fn key(&self) -> &'static str {
        match self.0 {
            Role::Super => "admin.text.role_info.super",
            Role::Admin => "admin.text.role_info.admin",
        }
    }
}

impl IntoEnumIterator for RoleInfo {
    type Iterator = std::vec::IntoIter<RoleInfo>;
    fn iter() -> Self::Iterator {
        Role::iter().map(RoleInfo).collect::<Vec<_>>().into_iter()
    }
}

/// Mô tả một quyền riêng (không thuộc nhóm).
#[derive(Debug, Clone, Copy, PartialEq, Eq, EnumIter)]
pub enum PermInfo {
    Gift,
}

impl PermInfo {
    pub fn of(p: Perm) -> Option<PermInfo> {
        match p {
            Perm::Gift => Some(Self::Gift),
            _ => None,
        }
    }
}

impl Msg for PermInfo {
    fn key(&self) -> &'static str {
        match self {
            Self::Gift => "admin.text.perm_info.gift",
        }
    }
}

/// Quyền Admin thường tích được: mọi quyền trừ Quản lý tài khoản admin.
pub fn grantable() -> impl Iterator<Item = Perm> {
    Perm::iter().filter(|p| *p != Perm::Accounts)
}

/// Quyền thật của một tài khoản. Super admin: mọi quyền. Admin thường: các quyền đã tích, Sửa kéo theo Xem, bỏ
/// Quản lý tài khoản admin nếu có.
pub fn effective(role: Role, perms: &[Perm]) -> PermSet {
    match role {
        Role::Super => PermSet::all(),
        Role::Admin => {
            let mut s: PermSet = perms.iter().copied().collect::<PermSet>().with_views();
            s.remove(Perm::Accounts);
            s
        }
    }
}

/// Nhóm quyền của một mục cấu hình (`tuning::KEYS`): đọc cần Xem, sửa cần Sửa của nhóm này. `None` khi khoá lạ.
pub fn config_group(key: &str) -> Option<PermGroup> {
    use PermGroup::*;
    Some(match key {
        tuning::MAPS
        | tuning::NPCS
        | tuning::NPC_MENU
        | tuning::PORTALS
        | tuning::MOBS
        | tuning::SPAWNS
        | tuning::QUESTS
        | tuning::DROP_BANDS
        | tuning::MOB_DROPS
        | tuning::DROP_QUALITY
        | tuning::BATTLE
        | tuning::MOB_AI
        | tuning::CHARACTER
        | tuning::ELEMENTS
        | tuning::ITEM_GROUPS
        | tuning::GROUND
        | tuning::PIN_LOCK
        | tuning::LUYEN_NGUC => World,
        tuning::SHOPS
        | tuning::KIM_EXCHANGE
        | tuning::SMITH
        | tuning::CRAFTS
        | tuning::OPEN
        | tuning::GEAR
        | tuning::PETS
        | tuning::MARKET
        | tuning::DONATE
        | tuning::REFERRAL
        | tuning::PROFILE => Economy,
        tuning::WELFARE
        | tuning::DAILY
        | tuning::LUCKY_FLIP
        | tuning::SPEND_EVENT
        | tuning::TOPUP_EVENT
        | tuning::SNOW_EVENT
        | tuning::LEVEL_EXP
        | tuning::EXP_POTIONS
        | tuning::LEVEL_MAIL
        | tuning::GIFT_CODES
        | tuning::AUTO
        | tuning::ACTIVITY
        | tuning::GOLD_BAR => Rewards,
        tuning::WORLD_BOSSES
        | tuning::MAP_BOSSES
        | tuning::ARENA
        | tuning::CLAN_CAMP
        | tuning::CLAN_RAID
        | tuning::CLAN_SIEGE
        | tuning::CLAN_WAR
        | tuning::TRIALS
        | tuning::CLAN_RULES
        | tuning::CLAN_CORE => Events,
        tuning::ALERTS | tuning::PACKAGE_GUARD => Watch,
        tuning::SITE | tuning::LOGIN_NOTICE => Commands,
        _ => return None,
    })
}

/// Mục cấu hình có mã quà dùng được (đọc hay sửa đều cần thêm Tặng đồ/tiền).
pub fn config_grants(key: &str) -> bool {
    key == tuning::GIFT_CODES
}

#[cfg(test)]
mod tests {
    use super::*;

    #[test]
    fn codes_round_trip() {
        for p in Perm::iter() {
            assert_eq!(Perm::from_code(p.code()), Some(p));
        }
        for r in Role::iter() {
            assert_eq!(Role::from_code(r.code()), Some(r));
        }
        assert_eq!(Perm::from_code("world"), None);
        assert_eq!(Role::from_code("owner"), None);
        assert_eq!(Perm::iter().count(), 16);
    }

    #[test]
    fn every_group_perm_belongs_to_its_group() {
        for g in PermGroup::iter() {
            assert_eq!(g.view().group(), Some(g));
            if let Some(e) = g.edit() {
                assert_eq!(e.group(), Some(g));
            }
            assert!(g.view().code().starts_with(g.code()));
        }
        assert_eq!(Perm::Gift.group(), None);
        assert_eq!(Perm::Accounts.group(), None);
    }

    #[test]
    fn role_defaults() {
        assert_eq!(Role::Super.defaults(), PermSet::all());
        let view = Role::Admin.defaults();
        assert_eq!(view.iter().count(), 8);
        assert!(view
            .iter()
            .all(|p| p.group().is_some_and(|g| g.view() == p)));
        assert_eq!(Role::default(), Role::Admin);
    }

    #[test]
    fn super_has_everything_admin_has_what_is_ticked() {
        use Perm::*;
        assert_eq!(effective(Role::Super, &[]), PermSet::all());
        assert_eq!(effective(Role::Admin, &[]), PermSet::default());
        // Sửa kéo theo Xem.
        let s = effective(Role::Admin, &[CommandsEdit, Gift]);
        assert_eq!(
            s.iter().collect::<Vec<_>>(),
            vec![CommandsView, CommandsEdit, Gift]
        );
        // Admin thường không bao giờ có Quản lý tài khoản admin.
        assert!(!effective(Role::Admin, &[Accounts, WorldEdit]).contains(Accounts));
        assert!(
            !effective(Role::Admin, &PermSet::all().iter().collect::<Vec<_>>()).contains(Accounts)
        );
        assert_eq!(grantable().count(), Perm::iter().count() - 1);
        assert!(grantable().all(|p| p != Accounts));
    }

    #[test]
    fn every_config_key_has_a_group() {
        for k in tuning::KEYS {
            assert!(config_group(k).is_some(), "{k}");
        }
        assert_eq!(config_group("khong-co"), None);
        assert_eq!(config_group(tuning::MARKET), Some(PermGroup::Economy));
        assert_eq!(config_group(tuning::BATTLE), Some(PermGroup::World));
        assert_eq!(config_group(tuning::GROUND), Some(PermGroup::World));
        assert_eq!(config_group(tuning::AUTO), Some(PermGroup::Rewards));
        assert_eq!(config_group(tuning::CLAN_RAID), Some(PermGroup::Events));
        assert_eq!(config_group(tuning::CLAN_RULES), Some(PermGroup::Events));
        assert_eq!(config_group(tuning::CLAN_SIEGE), Some(PermGroup::Events));
        assert_eq!(config_group(tuning::CLAN_CORE), Some(PermGroup::Events));
        assert_eq!(config_group(tuning::PETS), Some(PermGroup::Economy));
        assert_eq!(config_group(tuning::EXP_POTIONS), Some(PermGroup::Rewards));
        assert!(config_grants(tuning::GIFT_CODES));
        assert!(!config_grants(tuning::LEVEL_MAIL));
    }
}
