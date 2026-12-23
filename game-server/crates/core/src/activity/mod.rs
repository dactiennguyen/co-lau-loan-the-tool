//! Điểm năng động (Hương Lão Trần Bá → Điểm năng động): điểm tính theo tuần từ 00:00 thứ Hai giờ Việt Nam, đổi được
//! vật phẩm của `[[activity.items]]` (trừ điểm). Luật: docs/rules/activity.md
//!
//! Hàm chỉ đổi `Player` (`Player::welfare.activity`, ví, túi); server chạy trong `Store::update_player` nên cộng điểm
//! và đổi vật phẩm nằm trong transaction khoá dòng nhân vật. Số suất đã dùng của một dòng là tổng số lần đổi món đó
//! (`items`) của tuần đó, cùng dòng ghi lúc đổi; server đếm và đổi dưới một khoá chung nên không quá `slots`.

mod config;
mod messages;

pub use config::*;
pub use messages::{ActivityError, ActivityLine, ActivityNotice, ActivityPrice};

use crate::action::{CommonError, GameError, Outcome};
use crate::common::Date;
use crate::data::Catalog;
use crate::items;
use crate::model::{Activity, Player};
use crate::wallet::{self, amount_text, Currency};

/// Một nút của menu Điểm năng động: một nút mỗi dòng `[[activity.items]]` [project đặt], rồi Cách tính điểm, Đóng
/// (như `s2c/57` của game gốc).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Row {
    /// Dòng thứ `i` của `items` (theo menu lúc gửi).
    Item(usize),
    Help,
    Close,
}

/// Mã dòng `index` của menu có `items` dòng Đổi vật phẩm: 0…`items` − 1 các dòng vật phẩm, rồi Cách tính điểm, Đóng.
/// Ngoài dải: `None`.
pub fn row(items: usize, index: u8) -> Option<Row> {
    let i = index as usize;
    match i {
        i if i < items => Some(Row::Item(i)),
        i if i == items => Some(Row::Help),
        i if i == items + 1 => Some(Row::Close),
        _ => None,
    }
}

/// Mã dòng của nút `r` (ngược với [`row`]).
pub fn index(items: usize, r: Row) -> u8 {
    let i = match r {
        Row::Item(i) => i,
        Row::Help => items,
        Row::Close => items + 1,
    };
    i.min(u8::MAX as usize) as u8
}

/// Chữ các nút theo thứ tự mã dòng.
pub fn rows(cat: &Catalog) -> Vec<ActivityNotice> {
    let items = cat.activity.items.iter();
    let mut out: Vec<ActivityNotice> = items
        .map(|r| ActivityNotice::RowItem {
            qty: r.qty,
            item: cat.item_name(r.item),
            price: r.price(),
        })
        .collect();
    out.push(ActivityNotice::RowHelp);
    out.push(ActivityNotice::RowClose);
    out
}

/// Thứ Hai (giờ Việt Nam) của tuần chứa ngày `d`. Ngày 0 (1970-01-01) là thứ Năm.
pub fn week_of(d: Date) -> Date {
    let days = d.days();
    Date::from_days(days - (days + 3).rem_euclid(7))
}

/// Sang tuần mới thì điểm và lần đổi vật phẩm về 0; sang ngày mới thì các bộ đếm trong ngày về 0.
fn roll(a: &mut Activity, today: Date) {
    let week = week_of(today);
    if a.week != Some(week) {
        a.week = Some(week);
        a.points = 0;
        a.spent = 0;
        a.items.clear();
    }
    if a.day != Some(today) {
        a.day = Some(today);
        a.quests = 0;
        a.wins = 0;
        a.boss = false;
    }
}

/// Bản đã sang tuần, ngày `today` (không đổi `a`).
pub fn current(a: &Activity, today: Date) -> Activity {
    let mut a = a.clone();
    roll(&mut a, today);
    a
}

/// Điểm còn để đổi vật phẩm: điểm đã kiếm trừ điểm đã tiêu trong tuần.
pub fn balance(a: &Activity) -> u32 {
    a.points.saturating_sub(a.spent)
}

/// Số lần đã đổi dòng món `item` trong tuần của `a`.
pub fn item_count(a: &Activity, item: u32) -> u32 {
    a.items
        .iter()
        .find(|&&(i, _)| i == item)
        .map_or(0, |&(_, n)| n)
}

/// Điểm cộng thêm không quá `need` [project đặt: game gốc chưa đo có quá 100 không]. Đây là điểm đã kiếm, không phải
/// điểm còn: điểm đã tiêu vào Đổi vật phẩm không kiếm lại được trong tuần.
fn add(r: &ActivityRules, a: &mut Activity, n: u32) -> u32 {
    let before = a.points;
    a.points = a.points.saturating_add(n).min(r.need);
    a.points - before
}

/// Nhận thưởng nhiệm vụ ngày: `quest_points`, tối đa `quest_max` lần mỗi ngày. Trả điểm vừa cộng.
pub fn quest_rewarded(r: &ActivityRules, a: &mut Activity, today: Date) -> u32 {
    if !r.enabled() {
        return 0;
    }
    roll(a, today);
    if a.quests >= r.quest_max {
        return 0;
    }
    a.quests += 1;
    add(r, a, r.quest_points)
}

/// Thắng một trận đánh quái. `counted`: quái không quá thấp so với nhân vật (server: trận còn cho thưởng, tức không cao
/// hơn quái quá `reward_max_gap` cấp; [Đoán] game gốc chưa đo). Mỗi mốc của `win_steps` cộng `win_points`.
pub fn battle_won(r: &ActivityRules, a: &mut Activity, today: Date, counted: bool) -> u32 {
    if !r.enabled() || !counted {
        return 0;
    }
    roll(a, today);
    // Quá mốc cuối thì thôi đếm: không đổi gì nên không phải ghi lại phúc lợi sau mỗi trận.
    let last = r.win_steps.iter().copied().max().unwrap_or(0);
    if a.wins >= last {
        return 0;
    }
    a.wins = a.wins.saturating_add(1);
    if r.win_steps.contains(&a.wins) {
        add(r, a, r.win_points)
    } else {
        0
    }
}

/// Hôm nay vào trận Bạch Hổ còn được tính điểm không (để server khỏi ghi khi đã tính).
pub fn boss_due(r: &ActivityRules, a: &Activity, today: Date, level: u16) -> bool {
    r.enabled() && level >= r.boss_level && !current(a, today).boss
}

/// Vào trận Bạch Hổ (boss thế giới) từ cấp `boss_level`: `boss_points` một lần mỗi ngày.
pub fn boss_joined(r: &ActivityRules, a: &mut Activity, today: Date, level: u16) -> u32 {
    if !boss_due(r, a, today, level) {
        return 0;
    }
    roll(a, today);
    a.boss = true;
    add(r, a, r.boss_points)
}

/// Lời của menu Điểm năng động. Có `[[activity.items]]` thì thêm dòng điểm còn để đổi vật phẩm.
pub fn text(cat: &Catalog, p: &Player, today: Date) -> ActivityNotice {
    let r = &cat.activity;
    let a = current(&p.welfare.activity, today);
    if r.items.is_empty() {
        return ActivityNotice::Menu {
            points: a.points,
            need: r.need,
        };
    }
    ActivityNotice::MenuItems {
        points: a.points,
        need: r.need,
        spend: balance(&a),
    }
}

/// Chữ của Cách tính điểm theo cấu hình (phần cách kiếm điểm trùng với `s2c/0` đo ở G1). Câu Bảo Điển giữ như game
/// gốc: bản này chưa có Bảo Điển nên không có mùa. Có `[[activity.items]]` thì thêm câu Đổi vật phẩm [project đặt].
pub fn help(cat: &Catalog) -> ActivityNotice {
    let r = &cat.activity;
    let steps = r
        .win_steps
        .iter()
        .map(u32::to_string)
        .collect::<Vec<_>>()
        .join(" / ");
    if r.items.is_empty() {
        return ActivityNotice::Help {
            quest_points: r.quest_points,
            quest_max: r.quest_max,
            steps,
            win_points: r.win_points,
            boss_level: r.boss_level,
            boss_points: r.boss_points,
            need: r.need,
        };
    }
    let items: Vec<ActivityLine> = r
        .items
        .iter()
        .map(|x| ActivityLine {
            qty: x.qty,
            item: cat.item_name(x.item),
            price: x.price(),
            weekly: x.weekly,
            slots: amount_text(x.slots as u64),
        })
        .collect();
    ActivityNotice::HelpItems {
        quest_points: r.quest_points,
        quest_max: r.quest_max,
        steps,
        win_points: r.win_points,
        boss_level: r.boss_level,
        boss_points: r.boss_points,
        need: r.need,
        items: items.into(),
    }
}

/// Đổi vật phẩm theo dòng `row` của menu đã gửi: dòng còn y như vậy trong cấu hình, đủ điểm còn để đổi, chưa đổi dòng
/// này đủ `weekly` lần tuần này, cả server còn suất (`used` < `slots`, `used` là tổng số lần đổi món này tuần này), đủ
/// `xu` Xu, túi đủ chỗ. Được thì trừ `points` điểm (điểm đã kiếm giữ nguyên) và `xu` Xu, cộng một
/// lần đổi dòng này, thêm món vào túi (khoá theo `locked`) [project đặt].
pub fn exchange_item(
    cat: &Catalog,
    p: &mut Player,
    today: Date,
    row: &ActivityItem,
    used: u32,
    out: &mut Outcome,
) -> Result<(), GameError> {
    let r = &cat.activity;
    if !r.enabled() {
        return Err(ActivityError::Closed.into());
    }
    if r.item(row.item) != Some(row) {
        return Err(ActivityError::Stale.into());
    }
    let mut a = current(&p.welfare.activity, today);
    let left = balance(&a);
    if left < row.points {
        return Err(ActivityError::NoPoints {
            cost: row.points,
            left,
        }
        .into());
    }
    let done = item_count(&a, row.item);
    if done >= row.weekly {
        return Err(ActivityError::ItemWeekly { max: row.weekly }.into());
    }
    if used >= row.slots {
        return Err(ActivityError::ItemSoldOut {
            item: cat.item_name(row.item),
        }
        .into());
    }
    if wallet::balance(&p.character, Currency::Xu) < row.xu {
        return Err(CommonError::NoMoney {
            currency: Currency::Xu,
        }
        .into());
    }
    if !items::give(cat, p, &[row.grant()]) {
        return Err(CommonError::FullBag.into());
    }
    // Đã xét đủ Xu ở trên nên không lỗi.
    wallet::pay(&mut p.character, Currency::Xu, row.xu)?;
    a.spent += row.points;
    match a.items.iter_mut().find(|(i, _)| *i == row.item) {
        Some((_, n)) => *n += 1,
        None => a.items.push((row.item, 1)),
    }
    let left = balance(&a);
    p.welfare.activity = a;
    out.notices.push(ActivityNotice::ItemExchanged {
        qty: row.qty,
        item: cat.item_name(row.item),
        price: row.price(),
        left,
    });
    out.bag_changed = true;
    out.character_changed |= row.xu > 0;
    Ok(())
}

#[cfg(test)]
mod tests;
