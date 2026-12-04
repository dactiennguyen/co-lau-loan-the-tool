//! Lời của Lật hình may mắn. Câu: `crates/i18n/locales/lucky/vi.toml`.

use strum::EnumIter;

use crate::action::{GameError, Msg};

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
    /// Túi không đủ chỗ cho quà (cùng câu với thư, `mail::FULL_BAG`).
    FullBag,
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
            Self::FullBag => "lucky.full_bag",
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
            Self::Pick | Self::Closed | Self::BadMode | Self::FullBag | Self::Failed => Vec::new(),
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum LuckyNotice {
    /// Chữ kết quả trong gói LuckyResult (`com.mh.s.sqs.a`); `list`: các món đã gộp (`received_list`).
    Received { list: String },
    /// Lật x10 dừng giữa chừng: `reason` là lỗi của lượt không nhận được, `after` số lượt đã lật.
    Stopped { reason: Box<GameError>, after: u32 },
}

impl Msg for LuckyNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::Received { .. } => "lucky.received",
            Self::Stopped { .. } => "lucky.stopped",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Received { list } => vec![("list", list.clone())],
            Self::Stopped { after, .. } => vec![("after", after.to_string())],
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::Stopped { reason, .. } => vec![("reason", Box::new(reason.as_ref()))],
            Self::Received { .. } => Vec::new(),
        }
    }
}
