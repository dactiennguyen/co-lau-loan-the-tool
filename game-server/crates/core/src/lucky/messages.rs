//! Lời của Lật hình may mắn. Câu: `crates/i18n/locales/lucky/vi.toml`.

use strum::EnumIter;

use crate::action::{GameError, List, Msg, Name};
use crate::wallet::amount_text;

/// `ticket`: tên của vé trong world.toml.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum LuckyError {
    NoTicket {
        ticket: String,
    },
    NeedTickets {
        need: u32,
        ticket: String,
    },
    DailyFull {
        max: u32,
    },
    /// Câu client hiện khi chưa chọn ô (`sqcp.h`/`sqcp.i`); server dùng cho ô ngoài lưới.
    Pick,
    Closed,
    BadMode,
    /// Lần bấm bị từ chối trước khi tới luật (server: `act` đã báo lời khác).
    Failed,
}

impl Msg for LuckyError {
    fn key(&self) -> &'static str {
        match self {
            Self::NoTicket { .. } => "lucky.no_ticket",
            Self::NeedTickets { .. } => "lucky.need_tickets",
            Self::DailyFull { .. } => "lucky.daily_full",
            Self::Pick => "lucky.pick",
            Self::Closed => "lucky.closed",
            Self::BadMode => "lucky.bad_mode",
            Self::Failed => "lucky.failed",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::NoTicket { ticket } => vec![("ticket", ticket.clone())],
            Self::NeedTickets { need, ticket } => {
                vec![("need", need.to_string()), ("ticket", ticket.clone())]
            }
            Self::DailyFull { max } => vec![("max", max.to_string())],
            Self::Pick | Self::Closed | Self::BadMode | Self::Failed => Vec::new(),
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum LuckyNotice {
    /// Chữ kết quả trong gói LuckyResult (`com.mh.s.sqs.a`); `list`: các món đã gộp (`received_list`).
    Received { list: List<LuckyRow> },
    /// Lật x10 dừng giữa chừng: `reason` là lỗi của lượt không nhận được, `after` số lượt đã lật.
    Stopped { reason: Box<GameError>, after: u32 },
    /// Dòng thêm vào chữ kết quả khi lần lật vượt một mốc của đợt: quà đã gửi vào Hòm thư (project đặt).
    Milestone { need: u32 },
}

impl Msg for LuckyNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Received { .. } => "lucky.received",
            Self::Stopped { .. } => "lucky.stopped",
            Self::Milestone { .. } => "lucky.milestone",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Received { .. } => Vec::new(),
            Self::Stopped { after, .. } => vec![("after", after.to_string())],
            Self::Milestone { need } => vec![("need", amount_text(*need as u64))],
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::Stopped { reason, .. } => vec![("reason", Box::new(reason.as_ref()))],
            Self::Received { list } => vec![("list", Box::new(list))],
            Self::Milestone { .. } => Vec::new(),
        }
    }
}

/// Một dòng của chữ kết quả: "Đá cấp 5 x2", "Xu khóa x1.500". `qty`: số đã viết thành chữ (`wallet::amount_text`).
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub struct LuckyRow {
    pub name: Name,
    pub qty: String,
}

impl Msg for LuckyRow {
    fn key(&self) -> &'static str {
        "lucky.row"
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        vec![("qty", self.qty.clone())]
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        vec![("name", Box::new(&self.name))]
    }
}

/// Chữ của thư thưởng mốc (ghi vào database lúc gửi, dịch qua `Translate`; người gửi là `MailText::Sender`).
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum LuckyText {
    MilestoneTitle { need: u32 },
    MilestoneBody { need: u32 },
}

impl Msg for LuckyText {
    fn key(&self) -> &'static str {
        match self {
            Self::MilestoneTitle { .. } => "lucky.milestone_title",
            Self::MilestoneBody { .. } => "lucky.milestone_body",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::MilestoneTitle { need } | Self::MilestoneBody { need } => {
                vec![("need", amount_text(*need as u64))]
            }
        }
    }
}
