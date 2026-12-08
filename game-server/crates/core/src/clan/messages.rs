//! Lời của sứ quân. Câu: `crates/i18n/locales/clan/vi.toml`.

use serde::{Deserialize, Serialize};
use strum::EnumIter;

use super::Role;
use crate::action::Msg;

/// Lệnh sứ quân bị từ chối.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ClanError {
    NotInClan,
    AlreadyInClan,
    /// Vừa rời: chờ tới lúc `until` (ms). `hours`, `minutes`: thời gian còn lại.
    MustWait {
        hours: u64,
        minutes: u64,
    },
    LevelTooLow {
        need: u16,
    },
    BadName {
        min: usize,
        max: usize,
    },
    NameTaken,
    BadFlag,
    NoSuchClan,
    Closed,
    Full,
    Disbanding,
    AlreadyApplied,
    TooManyApplications {
        max: usize,
    },
    ClanApplicationsFull,
    NotApplied,
    NoSuchApplication,
    TargetInClan,
    NoRight,
    NoSuchMember,
    NotSelf,
    LeaderCannotLeave,
    BadRole,
    RoleFull {
        max: usize,
    },
    TransferTooNew {
        days: u64,
    },
    WrongName {
        name: String,
    },
    NotDisbanding,
    NoticeTooLong {
        max: usize,
    },
    BadMinLevel {
        min: u16,
        max: u16,
    },
    DonateTooSmall {
        min: u64,
    },
    MaxLevel,
    NeedPrestige {
        need: u64,
    },
    NeedFund {
        need: u64,
    },
    NotOnline,
    NoInvite,
    NoSuchTactic,
    TacticMax,
    TacticLocked {
        level: u8,
    },
    NoSuchSupply,
    SupplyLocked {
        level: u8,
    },
    WeekLimit,
    StayTooShort {
        days: u64,
    },
    NeedMerit {
        need: u64,
    },
    /// Lệnh của phần chưa làm (Phỉ tướng, 12 châu).
    NotYet,
    /// Tiễu phỉ (docs/rules/clan.md#tiễu-phỉ).
    RaidNeedRole,
    RaidRunning,
    RaidNoTurns,
    RaidNone,
    RaidBattlesFull {
        max: u8,
    },
    RaidWrongMob,
    RaidEnterViaCamp,
    /// Phỉ tướng (docs/rules/clan.md#phỉ-tướng): sứ quân chưa đủ cấp, hết lượt tuần.
    WarlordClanLevel {
        level: u8,
    },
    WarlordNoTurns,
    /// Trang quản trị (docs/rules/admin.md#sứ-quân).
    AdminKickLeader,
    AlreadyLeader,
    AdminBelowZero,
    AdminBadLevel {
        max: u8,
    },
    AdminLevelTooSmall {
        members: usize,
    },
    AdminNothing,
}

impl Msg for ClanError {
    fn key(&self) -> &'static str {
        match self {
            Self::NotInClan => "clan.not_in_clan",
            Self::AlreadyInClan => "clan.already_in_clan",
            Self::MustWait { .. } => "clan.must_wait",
            Self::LevelTooLow { .. } => "clan.level_too_low",
            Self::BadName { .. } => "clan.bad_name",
            Self::NameTaken => "clan.name_taken",
            Self::BadFlag => "clan.bad_flag",
            Self::NoSuchClan => "clan.no_such_clan",
            Self::Closed => "clan.closed",
            Self::Full => "clan.full",
            Self::Disbanding => "clan.disbanding",
            Self::AlreadyApplied => "clan.already_applied",
            Self::TooManyApplications { .. } => "clan.too_many_applications",
            Self::ClanApplicationsFull => "clan.clan_applications_full",
            Self::NotApplied => "clan.not_applied",
            Self::NoSuchApplication => "clan.no_such_application",
            Self::TargetInClan => "clan.target_in_clan",
            Self::NoRight => "clan.no_right",
            Self::NoSuchMember => "clan.no_such_member",
            Self::NotSelf => "clan.not_self",
            Self::LeaderCannotLeave => "clan.leader_cannot_leave",
            Self::BadRole => "clan.bad_role",
            Self::RoleFull { .. } => "clan.role_full",
            Self::TransferTooNew { .. } => "clan.transfer_too_new",
            Self::WrongName { .. } => "clan.wrong_name",
            Self::NotDisbanding => "clan.not_disbanding",
            Self::NoticeTooLong { .. } => "clan.notice_too_long",
            Self::BadMinLevel { .. } => "clan.bad_min_level",
            Self::DonateTooSmall { .. } => "clan.donate_too_small",
            Self::MaxLevel => "clan.max_level",
            Self::NeedPrestige { .. } => "clan.need_prestige",
            Self::NeedFund { .. } => "clan.need_fund",
            Self::NotOnline => "clan.not_online",
            Self::NoInvite => "clan.no_invite",
            Self::NoSuchTactic => "clan.no_such_tactic",
            Self::TacticMax => "clan.tactic_max",
            Self::TacticLocked { .. } => "clan.tactic_locked",
            Self::NoSuchSupply => "clan.no_such_supply",
            Self::SupplyLocked { .. } => "clan.supply_locked",
            Self::WeekLimit => "clan.week_limit",
            Self::StayTooShort { .. } => "clan.stay_too_short",
            Self::NeedMerit { .. } => "clan.need_merit",
            Self::NotYet => "clan.not_yet",
            Self::RaidNeedRole => "clan.raid_need_role",
            Self::RaidRunning => "clan.raid_running",
            Self::RaidNoTurns => "clan.raid_no_turns",
            Self::RaidNone => "clan.raid_none",
            Self::RaidBattlesFull { .. } => "clan.raid_battles_full",
            Self::RaidWrongMob => "clan.raid_wrong_mob",
            Self::RaidEnterViaCamp => "clan.raid_enter_via_camp",
            Self::WarlordClanLevel { .. } => "clan.warlord_clan_level",
            Self::WarlordNoTurns => "clan.warlord_no_turns",
            Self::AdminKickLeader => "clan.admin_kick_leader",
            Self::AlreadyLeader => "clan.already_leader",
            Self::AdminBelowZero => "clan.admin_below_zero",
            Self::AdminBadLevel { .. } => "clan.admin_bad_level",
            Self::AdminLevelTooSmall { .. } => "clan.admin_level_too_small",
            Self::AdminNothing => "clan.admin_nothing",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::MustWait { hours, minutes } => {
                vec![
                    ("hours", hours.to_string()),
                    ("minutes", minutes.to_string()),
                ]
            }
            Self::LevelTooLow { need } => vec![("need", need.to_string())],
            Self::BadName { min, max } => vec![("min", min.to_string()), ("max", max.to_string())],
            Self::TooManyApplications { max } | Self::RoleFull { max } => {
                vec![("max", max.to_string())]
            }
            Self::NoticeTooLong { max } => vec![("max", max.to_string())],
            Self::TransferTooNew { days } => vec![("days", days.to_string())],
            Self::WrongName { name } => vec![("name", name.clone())],
            Self::BadMinLevel { min, max } => {
                vec![("min", min.to_string()), ("max", max.to_string())]
            }
            Self::DonateTooSmall { min } => vec![("min", thousands(*min))],
            Self::NeedPrestige { need } | Self::NeedFund { need } | Self::NeedMerit { need } => {
                vec![("need", thousands(*need))]
            }
            Self::TacticLocked { level }
            | Self::SupplyLocked { level }
            | Self::WarlordClanLevel { level } => {
                vec![("level", level.to_string())]
            }
            Self::StayTooShort { days } => vec![("days", days.to_string())],
            Self::RaidBattlesFull { max } => vec![("max", max.to_string())],
            Self::AdminBadLevel { max } => vec![("max", max.to_string())],
            Self::AdminLevelTooSmall { members } => vec![("members", members.to_string())],
            _ => Vec::new(),
        }
    }
}

/// Báo sau một lệnh làm được.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ClanNotice {
    Created { name: String },
    Applied { name: String },
    Joined { name: String },
    Cancelled { name: String },
    Approved { name: String },
    Rejected { name: String },
    Invited { name: String },
    InviteDeclined { name: String },
    Kicked { name: String },
    RoleSet { name: String, role: Role },
    Transferred { name: String },
    Left { name: String },
    DisbandSet,
    DisbandCancelled,
    NoticeSaved,
    AdmissionSaved,
    Donated { xu: u64, merit: u32 },
    Upgraded { level: u8 },
    Researched { tactic: String, level: u8 },
    Bought { qty: u8, item: String, merit: u64 },
    RaidStarted,
    RaidCalled { name: String },
    RaidOver { secs: u32 },
    WarlordStarted,
    WarlordCalled { name: String },
}

impl Msg for ClanNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Created { .. } => "clan.created",
            Self::Applied { .. } => "clan.applied",
            Self::Joined { .. } => "clan.joined",
            Self::Cancelled { .. } => "clan.cancelled",
            Self::Approved { .. } => "clan.approved",
            Self::Rejected { .. } => "clan.rejected",
            Self::Invited { .. } => "clan.invited",
            Self::InviteDeclined { .. } => "clan.invite_declined",
            Self::Kicked { .. } => "clan.kicked",
            Self::RoleSet { .. } => "clan.role_set",
            Self::Transferred { .. } => "clan.transferred",
            Self::Left { .. } => "clan.left",
            Self::DisbandSet => "clan.disband_set",
            Self::DisbandCancelled => "clan.disband_cancelled",
            Self::NoticeSaved => "clan.notice_saved",
            Self::AdmissionSaved => "clan.admission_saved",
            Self::Donated { .. } => "clan.donated",
            Self::Upgraded { .. } => "clan.upgraded",
            Self::Researched { .. } => "clan.researched",
            Self::Bought { .. } => "clan.bought",
            Self::RaidStarted => "clan.raid_started",
            Self::RaidCalled { .. } => "clan.raid_called",
            Self::RaidOver { .. } => "clan.raid_over",
            Self::WarlordStarted => "clan.warlord_started",
            Self::WarlordCalled { .. } => "clan.warlord_called",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Created { name }
            | Self::Applied { name }
            | Self::Joined { name }
            | Self::Cancelled { name }
            | Self::Approved { name }
            | Self::Rejected { name }
            | Self::Invited { name }
            | Self::InviteDeclined { name }
            | Self::Kicked { name }
            | Self::RoleSet { name, .. }
            | Self::Transferred { name }
            | Self::Left { name }
            | Self::RaidCalled { name }
            | Self::WarlordCalled { name } => vec![("name", name.clone())],
            Self::RaidOver { secs } => vec![("secs", secs.to_string())],
            Self::Donated { xu, merit } => {
                vec![("xu", thousands(*xu)), ("merit", merit.to_string())]
            }
            Self::Upgraded { level } => vec![("level", level.to_string())],
            Self::Researched { tactic, level } => {
                vec![("tactic", tactic.clone()), ("level", level.to_string())]
            }
            Self::Bought { qty, item, merit } => vec![
                ("qty", qty.to_string()),
                ("item", item.clone()),
                ("merit", thousands(*merit)),
            ],
            Self::DisbandSet
            | Self::DisbandCancelled
            | Self::NoticeSaved
            | Self::AdmissionSaved
            | Self::RaidStarted
            | Self::WarlordStarted => Vec::new(),
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::RoleSet { role, .. } => vec![("role", Box::new(*role))],
            _ => Vec::new(),
        }
    }
}

/// Một dòng nhật ký sứ quân. Lưu enum (không lưu câu) trong tài liệu JSON của sứ quân, dịch lúc gửi; câu theo nhật ký của
/// game gốc (`docs/app/events/22-su-quan.md#sqr-nhật-ký-lệnh-22`); `AdminNotice`, `AdminRename` là việc của trang quản trị
/// (`docs/rules/admin.md#sứ-quân`).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter, Serialize, Deserialize)]
pub enum ClanLog {
    Created {
        name: String,
    },
    Joined {
        name: String,
    },
    Approved {
        name: String,
        by: String,
    },
    JoinedInvite {
        name: String,
        by: String,
    },
    Left {
        name: String,
    },
    Kicked {
        name: String,
        by: String,
    },
    RoleSet {
        name: String,
        role: Role,
    },
    Elite {
        name: String,
    },
    Soldier {
        name: String,
    },
    Transferred {
        from: String,
        to: String,
    },
    Notice {
        name: String,
    },
    Donated {
        name: String,
        xu: u64,
    },
    Upgraded {
        name: String,
        level: u8,
        cost: u64,
    },
    DisbandSet {
        name: String,
    },
    DisbandCancelled {
        name: String,
    },
    UpkeepPaid {
        xu: u64,
    },
    UpkeepMissed {
        xu: u64,
    },
    Goal {
        prestige: u64,
    },
    AdminNotice,
    AdminRename {
        from: String,
        to: String,
    },
    AdminKicked {
        name: String,
    },
    AdminLeader {
        from: String,
        to: String,
    },
    /// Quản trị cộng (trừ khi âm) Thanh thế, quân lương.
    AdminFunds {
        prestige: i64,
        fund: i64,
    },
    AdminLevel {
        from: u8,
        to: u8,
    },
    AdminChatCleared,
    Research {
        name: String,
        tactic: String,
        level: u8,
        cost: u64,
    },
    /// Lượt Tiễu phỉ kết thúc không hạ Thủ lĩnh / hạ Thủ lĩnh.
    Raid {
        stages: u8,
        prestige: u64,
    },
    RaidCleared {
        stages: u8,
        prestige: u64,
        fund: u64,
    },
    /// Lượt Phỉ tướng kết thúc: đã hạ / không hạ được.
    WarlordDown {
        prestige: u64,
        fund: u64,
    },
    WarlordFailed,
}

impl Msg for ClanLog {
    fn key(&self) -> &'static str {
        match self {
            Self::Created { .. } => "clan.log.created",
            Self::Joined { .. } => "clan.log.joined",
            Self::Approved { .. } => "clan.log.approved",
            Self::JoinedInvite { .. } => "clan.log.joined_invite",
            Self::Left { .. } => "clan.log.left",
            Self::Kicked { .. } => "clan.log.kicked",
            Self::RoleSet { .. } => "clan.log.role_set",
            Self::Elite { .. } => "clan.log.elite",
            Self::Soldier { .. } => "clan.log.soldier",
            Self::Transferred { .. } => "clan.log.transferred",
            Self::Notice { .. } => "clan.log.notice",
            Self::Donated { .. } => "clan.log.donated",
            Self::Upgraded { .. } => "clan.log.upgraded",
            Self::DisbandSet { .. } => "clan.log.disband_set",
            Self::DisbandCancelled { .. } => "clan.log.disband_cancelled",
            Self::UpkeepPaid { .. } => "clan.log.upkeep_paid",
            Self::UpkeepMissed { .. } => "clan.log.upkeep_missed",
            Self::Goal { .. } => "clan.log.goal",
            Self::AdminNotice => "clan.log.admin_notice",
            Self::AdminRename { .. } => "clan.log.admin_rename",
            Self::AdminKicked { .. } => "clan.log.admin_kicked",
            Self::AdminLeader { .. } => "clan.log.admin_leader",
            Self::AdminFunds { .. } => "clan.log.admin_funds",
            Self::AdminLevel { .. } => "clan.log.admin_level",
            Self::AdminChatCleared => "clan.log.admin_chat_cleared",
            Self::Research { .. } => "clan.log.research",
            Self::Raid { .. } => "clan.log.raid",
            Self::RaidCleared { .. } => "clan.log.raid_cleared",
            Self::WarlordDown { .. } => "clan.log.warlord_down",
            Self::WarlordFailed => "clan.log.warlord_failed",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Created { name }
            | Self::Joined { name }
            | Self::Left { name }
            | Self::Elite { name }
            | Self::Soldier { name }
            | Self::Notice { name }
            | Self::RoleSet { name, .. }
            | Self::DisbandSet { name }
            | Self::DisbandCancelled { name }
            | Self::AdminKicked { name } => vec![("name", name.clone())],
            Self::Approved { name, by }
            | Self::JoinedInvite { name, by }
            | Self::Kicked { name, by } => vec![("name", name.clone()), ("by", by.clone())],
            Self::Transferred { from, to }
            | Self::AdminRename { from, to }
            | Self::AdminLeader { from, to } => {
                vec![("from", from.clone()), ("to", to.clone())]
            }
            Self::Donated { name, xu } => vec![("name", name.clone()), ("xu", thousands(*xu))],
            Self::Upgraded { name, level, cost } => vec![
                ("name", name.clone()),
                ("level", level.to_string()),
                ("cost", thousands(*cost)),
            ],
            Self::UpkeepPaid { xu } | Self::UpkeepMissed { xu } => vec![("xu", thousands(*xu))],
            Self::Goal { prestige } => vec![("prestige", thousands(*prestige))],
            Self::AdminNotice | Self::AdminChatCleared | Self::WarlordFailed => Vec::new(),
            Self::WarlordDown { prestige, fund } => vec![
                ("prestige", thousands(*prestige)),
                ("fund", thousands(*fund)),
            ],
            Self::AdminFunds { prestige, fund } => {
                vec![("prestige", signed(*prestige)), ("fund", signed(*fund))]
            }
            Self::AdminLevel { from, to } => {
                vec![("from", from.to_string()), ("to", to.to_string())]
            }
            Self::Research {
                name,
                tactic,
                level,
                cost,
            } => vec![
                ("name", name.clone()),
                ("tactic", tactic.clone()),
                ("level", level.to_string()),
                ("cost", thousands(*cost)),
            ],
            Self::Raid { stages, prestige } => vec![
                ("stages", stages.to_string()),
                ("prestige", thousands(*prestige)),
            ],
            Self::RaidCleared {
                stages,
                prestige,
                fund,
            } => vec![
                ("stages", stages.to_string()),
                ("prestige", thousands(*prestige)),
                ("fund", thousands(*fund)),
            ],
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::RoleSet { role, .. } => vec![("role", Box::new(*role))],
            _ => Vec::new(),
        }
    }
}

/// Dòng hệ thống trên kênh chat sứ quân (mã người gửi 0), câu theo `s2c/1266` của game gốc. Lưu enum trong lịch sử chat
/// (`Clan::chat`), dịch lúc gửi. `GoalActivity`: đạt mục tiêu tuần 2.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter, Serialize, Deserialize)]
pub enum ClanSay {
    Joined {
        name: String,
    },
    Left {
        name: String,
    },
    NewNotice,
    Donated {
        name: String,
        xu: u64,
    },
    LevelUp {
        level: u8,
    },
    Goal,
    GoalActivity,
    /// Tiễu phỉ: khởi binh, phá ải, phá ải cuối (vào sào huyệt), hạ Thủ lĩnh, kết thúc, đạt mục tiêu tuần 3.
    RaidStarted {
        name: String,
        stages: u8,
    },
    StageBroken {
        stage: u8,
    },
    LairReached {
        stage: u8,
    },
    ChiefDown,
    RaidEnded {
        stages: u8,
    },
    RaidCleared {
        stages: u8,
    },
    GoalRaid,
    /// Phỉ tướng: khởi binh, hạ Phỉ tướng, kết thúc (đã hạ / không hạ được).
    WarlordStarted {
        name: String,
    },
    WarlordDown,
    WarlordEnded,
    WarlordFailed,
}

impl Msg for ClanSay {
    fn key(&self) -> &'static str {
        match self {
            Self::Joined { .. } => "clan.say.joined",
            Self::Left { .. } => "clan.say.left",
            Self::NewNotice => "clan.say.new_notice",
            Self::Donated { .. } => "clan.say.donated",
            Self::LevelUp { .. } => "clan.say.level_up",
            Self::Goal => "clan.say.goal",
            Self::GoalActivity => "clan.say.goal_activity",
            Self::RaidStarted { .. } => "clan.say.raid_started",
            Self::StageBroken { .. } => "clan.say.stage_broken",
            Self::LairReached { .. } => "clan.say.lair_reached",
            Self::ChiefDown => "clan.say.chief_down",
            Self::RaidEnded { .. } => "clan.say.raid_ended",
            Self::RaidCleared { .. } => "clan.say.raid_cleared",
            Self::GoalRaid => "clan.say.goal_raid",
            Self::WarlordStarted { .. } => "clan.say.warlord_started",
            Self::WarlordDown => "clan.say.warlord_down",
            Self::WarlordEnded => "clan.say.warlord_ended",
            Self::WarlordFailed => "clan.say.warlord_failed",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Joined { name } | Self::Left { name } | Self::WarlordStarted { name } => {
                vec![("name", name.clone())]
            }
            Self::Donated { name, xu } => vec![("name", name.clone()), ("xu", thousands(*xu))],
            Self::LevelUp { level } => vec![("level", level.to_string())],
            Self::RaidStarted { name, stages } => {
                vec![("name", name.clone()), ("stages", stages.to_string())]
            }
            Self::StageBroken { stage } | Self::LairReached { stage } => {
                vec![("stage", stage.to_string())]
            }
            Self::RaidEnded { stages } | Self::RaidCleared { stages } => {
                vec![("stages", stages.to_string())]
            }
            Self::NewNotice
            | Self::Goal
            | Self::GoalActivity
            | Self::ChiefDown
            | Self::GoalRaid
            | Self::WarlordDown
            | Self::WarlordEnded
            | Self::WarlordFailed => Vec::new(),
        }
    }
}

/// Thư thưởng Tiễu phỉ của Hệ Thống [Đo gói DP2]; thư thưởng Phỉ tướng theo cùng mẫu [project đặt].
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ClanMail {
    RaidTitle,
    RaidBody {
        clan: String,
        stages: u8,
        merit: u32,
    },
    WarlordTitle,
    WarlordBody {
        clan: String,
        merit: u32,
    },
}

impl Msg for ClanMail {
    fn key(&self) -> &'static str {
        match self {
            Self::RaidTitle => "clan.mail.raid_title",
            Self::RaidBody { .. } => "clan.mail.raid_body",
            Self::WarlordTitle => "clan.mail.warlord_title",
            Self::WarlordBody { .. } => "clan.mail.warlord_body",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::RaidTitle | Self::WarlordTitle => Vec::new(),
            Self::WarlordBody { clan, merit } => {
                vec![("clan", clan.clone()), ("merit", merit.to_string())]
            }
            Self::RaidBody {
                clan,
                stages,
                merit,
            } => vec![
                ("clan", clan.clone()),
                ("stages", stages.to_string()),
                ("merit", merit.to_string()),
            ],
        }
    }
}

impl Msg for Role {
    fn key(&self) -> &'static str {
        match self {
            Role::Soldier => "clan.role.soldier",
            Role::Elite => "clan.role.elite",
            Role::Commander => "clan.role.commander",
            Role::Strategist => "clan.role.strategist",
            Role::Leader => "clan.role.leader",
        }
    }
}

/// Số có dấu chấm ngăn nghìn như chữ của game gốc ("10.000 Xu").
pub fn thousands(n: u64) -> String {
    let s = n.to_string();
    let mut out = String::with_capacity(s.len() + s.len() / 3);
    for (i, c) in s.chars().enumerate() {
        if i > 0 && (s.len() - i).is_multiple_of(3) {
            out.push('.');
        }
        out.push(c);
    }
    out
}

/// Số có dấu và chấm ngăn nghìn: `+1.000`, `−500`, `0`.
pub fn signed(n: i64) -> String {
    match n.signum() {
        1 => format!("+{}", thousands(n.unsigned_abs())),
        -1 => format!("−{}", thousands(n.unsigned_abs())),
        _ => "0".into(),
    }
}
