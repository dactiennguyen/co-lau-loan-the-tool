//! Lời của Đấu Trường xếp hạng. Câu: `crates/i18n/locales/arena/vi.toml` (khoá `arena.ranked_*`).

use strum::EnumIter;

use crate::action::Msg;

/// Từ chối của Đấu Trường xếp hạng (báo danh, Điểm của tôi).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum RankedError {
    /// Báo danh ngoài phiên: giờ, ngày của phiên kế [Đo DT5: "Đấu trường mở lúc 20:00 ngày 05/12"].
    OpensAt { time: String, date: String },
    /// [Suy luận] ArenaSignup (gói riêng của tab "Đấu") khi không đứng ở Đấu Trường: dòng 0 của Lôi Đài Quan chỉ bấm được trong
    /// M29, gói riêng giữ cùng điều kiện.
    NotHere,
    /// [project đặt] báo danh hay xem điểm khi dưới cấp của bậc 1 (Luật: "Từ cấp 30").
    TooLow { level: u16 },
}

impl Msg for RankedError {
    fn key(&self) -> &'static str {
        match self {
            Self::OpensAt { .. } => "arena.ranked_opens_at",
            Self::NotHere => "arena.ranked_not_here",
            Self::TooLow { .. } => "arena.ranked_too_low",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::OpensAt { time, date } => vec![("time", time.clone()), ("date", date.clone())],
            Self::TooLow { level } => vec![("level", level.to_string())],
            Self::NotHere => Vec::new(),
        }
    }
}

/// Lời gửi một người chơi sau khi làm được (Notice, lời của Lôi Đài Quan) và chữ server ghi vào thư, tin chạy.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum RankedNotice {
    /// Báo danh trong phiên [Đo DT5].
    SignedUp,
    /// Rời hàng chờ, kể cả khi không đứng trong hàng [Đo DT5].
    LeftQueue,
    /// "Điểm của tôi" khi đã có hạng [Đo DT5: "Bậc 101-150: 983 điểm, hạng 16. Hôm nay 6/3 trận, tuần này 13 trận (cần 15
    /// trận để xếp hạng)."].
    Points {
        range: String,
        points: u32,
        rank: u32,
        today: u16,
        daily: u16,
        week: u16,
        weekly: u16,
    },
    /// "Điểm của tôi" khi chưa có hạng [Đo DT1, DT5: "Bậc 101-150: 1000 điểm, chưa có hạng. …"].
    PointsUnranked {
        range: String,
        points: u32,
        today: u16,
        daily: u16,
        week: u16,
        weekly: u16,
    },
    /// Lỡ lượt sắp bị xử thua [Đo DT5: "Bạn đã bỏ lỡ 2 lượt, bỏ lỡ lượt thứ 3 sẽ bị xử thua"].
    MissedWarn {
        missed: u8,
        limit: u8,
    },
    /// Tin chạy lúc đóng phiên [Đo DT5, `s2c/45`].
    Closed,
    /// Trận xếp hạng huỷ vì đối thủ đang đánh quái lúc nhận trận: không tính điểm [Suy luận, câu chữ project
    /// đặt].
    Cancelled,
    /// Thư thưởng ngày: tiêu đề, nội dung [Đo DT5: "Quà Đấu trường", "Bạn đã hoàn thành 3 trận Đấu trường hôm nay"].
    MailTitle,
    MailBody {
        matches: u16,
    },
    /// Thư thưởng tuần: tiêu đề, nội dung; bậc chưa đủ `need` người được xếp hạng thì Xu đổi thành Xu khóa [project đặt câu chữ].
    WeeklyTitle,
    WeeklyBody {
        rank: u32,
        range: String,
    },
    WeeklyBodyLocked {
        rank: u32,
        range: String,
        need: u32,
    },
    /// Dòng thêm vào thư thưởng ngày, tuần: danh vọng đã cộng thẳng vào nhân vật lúc gửi thư [project đặt câu chữ;
    /// docs/rules/arena.md#danh-vọng].
    FameAdded {
        fame: u32,
    },
}

impl Msg for RankedNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::SignedUp => "arena.ranked_signed_up",
            Self::LeftQueue => "arena.ranked_left_queue",
            Self::Points { .. } => "arena.ranked_points",
            Self::PointsUnranked { .. } => "arena.ranked_points_unranked",
            Self::MissedWarn { .. } => "arena.ranked_missed_warn",
            Self::Closed => "arena.ranked_closed",
            Self::Cancelled => "arena.ranked_cancelled",
            Self::MailTitle => "arena.ranked_mail_title",
            Self::MailBody { .. } => "arena.ranked_mail_body",
            Self::WeeklyTitle => "arena.ranked_weekly_title",
            Self::WeeklyBody { .. } => "arena.ranked_weekly_body",
            Self::WeeklyBodyLocked { .. } => "arena.ranked_weekly_body_locked",
            Self::FameAdded { .. } => "arena.ranked_fame_added",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        let counts = |today: &u16, daily: &u16, week: &u16, weekly: &u16| {
            vec![
                ("today", today.to_string()),
                ("daily", daily.to_string()),
                ("week", week.to_string()),
                ("weekly", weekly.to_string()),
            ]
        };
        match self {
            Self::Points {
                range,
                points,
                rank,
                today,
                daily,
                week,
                weekly,
            } => {
                let mut v = vec![
                    ("range", range.clone()),
                    ("points", points.to_string()),
                    ("rank", rank.to_string()),
                ];
                v.extend(counts(today, daily, week, weekly));
                v
            }
            Self::PointsUnranked {
                range,
                points,
                today,
                daily,
                week,
                weekly,
            } => {
                let mut v = vec![("range", range.clone()), ("points", points.to_string())];
                v.extend(counts(today, daily, week, weekly));
                v
            }
            Self::MissedWarn { missed, limit } => {
                vec![("missed", missed.to_string()), ("limit", limit.to_string())]
            }
            Self::MailBody { matches } => vec![("matches", matches.to_string())],
            Self::FameAdded { fame } => vec![("fame", fame.to_string())],
            Self::WeeklyBody { rank, range } => {
                vec![("rank", rank.to_string()), ("range", range.clone())]
            }
            Self::WeeklyBodyLocked { rank, range, need } => vec![
                ("rank", rank.to_string()),
                ("range", range.clone()),
                ("need", need.to_string()),
            ],
            Self::SignedUp
            | Self::LeftQueue
            | Self::Closed
            | Self::Cancelled
            | Self::MailTitle
            | Self::WeeklyTitle => Vec::new(),
        }
    }
}
