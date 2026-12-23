//! Lời là một danh sách (quà đã nhận…): mỗi phần là một lời, nối bằng ", " (i18n `common.list_*`). Nơi dịch dịch từng
//! phần cùng ngôn ngữ qua `Msg::nested`, nên tên tiền trong danh sách cũng theo ngôn ngữ.

use super::message::{Msg, TEXT_KEY};
use crate::wallet::Currency;

/// Danh sách lời theo thứ tự: rỗng, một phần, hay phần đầu rồi phần còn lại. Dựng bằng `List::from(vec)`.
#[derive(Debug, Clone, Default, PartialEq, Eq)]
pub enum List<T> {
    #[default]
    Empty,
    One(T),
    More(T, Box<List<T>>),
}

impl<T> From<Vec<T>> for List<T> {
    fn from(v: Vec<T>) -> Self {
        v.into_iter().rev().fold(List::Empty, |rest, x| match rest {
            List::Empty => List::One(x),
            rest => List::More(x, Box::new(rest)),
        })
    }
}

impl<T> List<T> {
    /// Các phần theo thứ tự.
    pub fn items(&self) -> Vec<&T> {
        let mut out = Vec::new();
        let mut at = self;
        loop {
            match at {
                List::Empty => return out,
                List::One(x) => {
                    out.push(x);
                    return out;
                }
                List::More(x, rest) => {
                    out.push(x);
                    at = rest;
                }
            }
        }
    }
}

impl<T: Msg> Msg for List<T> {
    fn key(&self) -> &'static str {
        match self {
            Self::Empty => "common.list_empty",
            Self::One(_) => "common.list_one",
            Self::More(..) => "common.list_more",
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::Empty => Vec::new(),
            Self::One(x) => vec![("first", Box::new(x))],
            Self::More(x, rest) => vec![("first", Box::new(x)), ("rest", Box::new(rest.as_ref()))],
        }
    }
}

/// Tên trong một lời: tên lấy từ world.toml (món), hay tên tiền (`names.currency.*`).
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum Name {
    Text(String),
    Money(Currency),
}

impl Default for Name {
    fn default() -> Self {
        Self::Text(String::new())
    }
}

impl Msg for Name {
    fn key(&self) -> &'static str {
        match self {
            Self::Text(_) => TEXT_KEY,
            Self::Money(c) => c.key(),
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::Text(s) => vec![("text", s.clone())],
            Self::Money(_) => Vec::new(),
        }
    }
}
