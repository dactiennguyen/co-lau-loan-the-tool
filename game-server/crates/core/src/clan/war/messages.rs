//! Lời của Tranh Bá Sứ Quân. Câu: `crates/i18n/locales/clan_war/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;

/// Từ chối vào, rời, khiêu chiến.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ClanWarError {
    /// `[clan_war] enabled = false`.
    Off,
    /// Ngoài giờ vào (trước giờ mở cửa, sau `entry_end_minute`).
    NotTime,
    NoClan,
    /// Sứ quân đang chờ giải tán.
    Disbanding,
    Level {
        level: u16,
    },
    /// Bản game chưa biết gói Tranh Bá.
    OldClient,
    /// Đang ở khu Công thành.
    InSiege,
    /// Lệnh chỉ dùng được ở chiến trường.
    NotInside,
    /// Khiêu chiến trong giai đoạn 1.
    NotSlaughter,
    /// Khiêu chiến sau giờ hết.
    Over,
    /// Thách đấu Đại Thú Vương trong giờ Tàn Sát (boss đã rời đi).
    BossGone {
        boss: String,
    },
    SameClan,
    /// Người kia đang trong trận.
    Busy {
        name: String,
    },
    /// Người kia đang miễn PK còn `secs` giây.
    Protected {
        name: String,
        secs: u32,
    },
    /// Người kia không còn ở cùng khu chiến trường.
    TargetGone,
}

impl Msg for ClanWarError {
    fn key(&self) -> &'static str {
        match self {
            Self::Off => "clan_war.off",
            Self::NotTime => "clan_war.not_time",
            Self::NoClan => "clan_war.no_clan",
            Self::Disbanding => "clan_war.disbanding",
            Self::Level { .. } => "clan_war.level",
            Self::OldClient => "clan_war.old_client",
            Self::InSiege => "clan_war.in_siege",
            Self::NotInside => "clan_war.not_inside",
            Self::NotSlaughter => "clan_war.not_slaughter",
            Self::Over => "clan_war.over",
            Self::BossGone { .. } => "clan_war.boss_gone",
            Self::SameClan => "clan_war.same_clan",
            Self::Busy { .. } => "clan_war.busy",
            Self::Protected { .. } => "clan_war.protected",
            Self::TargetGone => "clan_war.target_gone",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Level { level } => vec![("level", level.to_string())],
            Self::Busy { name } => vec![("name", name.clone())],
            Self::BossGone { boss } => vec![("boss", boss.clone())],
            Self::Protected { name, secs } => {
                vec![("name", name.clone()), ("secs", secs.to_string())]
            }
            Self::Off
            | Self::NotTime
            | Self::NoClan
            | Self::Disbanding
            | Self::OldClient
            | Self::InSiege
            | Self::NotInside
            | Self::NotSlaughter
            | Self::Over
            | Self::SameClan
            | Self::TargetGone => Vec::new(),
        }
    }
}

/// Notice cho một người.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ClanWarNotice {
    Entered {
        zone: u8,
    },
    Left,
    /// Thắng có điểm; `streak` là chuỗi sau trận.
    Points {
        points: u32,
        streak: u16,
    },
    /// Thắng cùng đối thủ quá `max` trận: không điểm.
    NoPointsFoe {
        max: u32,
    },
    /// Hai người cùng máy: không điểm.
    NoPointsDevice,
    /// Đối thủ bỏ chạy, rớt mạng hay treo máy trước `min` lượt: không điểm.
    NoPointsEarly {
        min: u16,
    },
    /// Thua: về chỗ xuất phát, miễn PK `secs` giây.
    Lost {
        secs: u32,
    },
    /// Thua vì bỏ trận trước `min` lượt (bỏ chạy, treo máy): về chỗ xuất phát, không được miễn PK.
    LostEarly {
        min: u16,
    },
    /// Hết giờ, về Làng Thanh Khê.
    Ended,
    /// Quân công tham gia buổi (`join_merit`), mỗi tuần một lần.
    JoinMerit {
        merit: u32,
    },
}

impl Msg for ClanWarNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Entered { .. } => "clan_war.entered",
            Self::Left => "clan_war.left",
            Self::Points { .. } => "clan_war.points",
            Self::NoPointsFoe { .. } => "clan_war.no_points_foe",
            Self::NoPointsDevice => "clan_war.no_points_device",
            Self::NoPointsEarly { .. } => "clan_war.no_points_early",
            Self::Lost { .. } => "clan_war.lost",
            Self::LostEarly { .. } => "clan_war.lost_early",
            Self::Ended => "clan_war.ended",
            Self::JoinMerit { .. } => "clan_war.join_merit",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Entered { zone } => vec![("zone", zone.to_string())],
            Self::Points { points, streak } => vec![
                ("points", points.to_string()),
                ("streak", streak.to_string()),
            ],
            Self::NoPointsFoe { max } => vec![("max", max.to_string())],
            Self::NoPointsEarly { min } | Self::LostEarly { min } => vec![("min", min.to_string())],
            Self::Lost { secs } => vec![("secs", secs.to_string())],
            Self::JoinMerit { merit } => vec![("merit", merit.to_string())],
            Self::Left | Self::NoPointsDevice | Self::Ended => Vec::new(),
        }
    }
}

/// Dòng kênh hệ thống (cả server) và kênh chiến trường (người ở chiến trường).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ClanWarSay {
    /// Mở cửa; `npc` là NPC vào, `map` bản đồ của NPC.
    Open {
        npc: String,
        map: String,
    },
    BossUp {
        boss: String,
    },
    Slaughter {
        boss: String,
    },
    /// Còn `minutes` phút (lúc thôi nhận người vào).
    Soon {
        minutes: u32,
    },
    /// Kết quả một bảng: `board` là tên bảng, `top` các dòng [`ClanWarLabel::Top`] đã nối.
    Result {
        board: String,
        top: String,
    },
    /// Bảng không có sứ quân nào có hạng.
    NoResult {
        board: String,
    },
    /// Kênh chiến trường.
    Streak {
        name: String,
        streak: u16,
    },
}

impl Msg for ClanWarSay {
    fn key(&self) -> &'static str {
        match self {
            Self::Open { .. } => "clan_war.say.open",
            Self::BossUp { .. } => "clan_war.say.boss_up",
            Self::Slaughter { .. } => "clan_war.say.slaughter",
            Self::Soon { .. } => "clan_war.say.soon",
            Self::Result { .. } => "clan_war.say.result",
            Self::NoResult { .. } => "clan_war.say.no_result",
            Self::Streak { .. } => "clan_war.say.streak",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Open { npc, map } => vec![("npc", npc.clone()), ("map", map.clone())],
            Self::BossUp { boss } | Self::Slaughter { boss } => vec![("boss", boss.clone())],
            Self::Soon { minutes } => vec![("minutes", minutes.to_string())],
            Self::Result { board, top } => vec![("board", board.clone()), ("top", top.clone())],
            Self::NoResult { board } => vec![("board", board.clone())],
            Self::Streak { name, streak } => {
                vec![("name", name.clone()), ("streak", streak.to_string())]
            }
        }
    }
}

/// Thư quà.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ClanWarMail {
    Title,
    Body {
        clan: String,
        board: String,
        rank: u16,
    },
}

impl Msg for ClanWarMail {
    fn key(&self) -> &'static str {
        match self {
            Self::Title => "clan_war.mail.title",
            Self::Body { .. } => "clan_war.mail.body",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Title => Vec::new(),
            Self::Body { clan, board, rank } => vec![
                ("clan", clan.clone()),
                ("board", board.clone()),
                ("rank", rank.to_string()),
            ],
        }
    }
}

/// Tên bảng, dòng top của thông báo kết quả.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum ClanWarLabel {
    BoardBoss,
    BoardPk,
    Top {
        rank: u16,
        clan: String,
        value: String,
    },
}

impl Msg for ClanWarLabel {
    fn key(&self) -> &'static str {
        match self {
            Self::BoardBoss => "clan_war.label.board_boss",
            Self::BoardPk => "clan_war.label.board_pk",
            Self::Top { .. } => "clan_war.label.top",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::BoardBoss | Self::BoardPk => Vec::new(),
            Self::Top { rank, clan, value } => vec![
                ("rank", rank.to_string()),
                ("clan", clan.clone()),
                ("value", value.clone()),
            ],
        }
    }
}
