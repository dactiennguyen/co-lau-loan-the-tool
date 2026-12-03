//! Điểm năng động (Hương Lão Trần Bá → Điểm năng động): điểm tính theo tuần từ 00:00 thứ Hai giờ Việt Nam; đủ điểm thì
//! đổi Xu khóa lấy Xu một lần mỗi tuần, hạn mức theo cấp, mỗi tuần chỉ `slots` người đầu tiên của cả server. Luật:
//! docs/rules/activity.md
//!
//! Hàm chỉ đổi `Player` (`Player::welfare.activity`, ví); server chạy trong `Store::update_player` nên cộng điểm và đổi
//! Xu nằm trong transaction khoá dòng nhân vật. Số suất đã dùng là số nhân vật có `exchanged` của tuần đó (cùng dòng
//! ghi lúc đổi), server đếm và đổi dưới một khoá chung nên không quá `slots`.

mod config;

pub use config::*;

use crate::data::Catalog;
use crate::model::{Activity, Player};
use crate::quests::Outcome;
use crate::rules::Date;
use crate::wallet::{self, amount_text, Currency};

/// Các dòng của menu Điểm năng động, như `s2c/57` của game gốc.
pub const EXCHANGE: u8 = 0;
pub const HELP: u8 = 1;
pub const CLOSE: u8 = 2;
pub const ROWS: [&str; 3] = ["Đổi Xu", "Cách tính điểm", "Đóng"];

pub const WEEK_END: &str = "Hết tuần lúc 00:00 thứ Hai.";
/// [project đặt] game gốc chưa đo.
pub const ALREADY: &str = "Tuần này con đã đổi rồi.";
/// [project đặt]
pub const SOLD_OUT: &str = "Tuần này đã hết suất đổi.";
pub const CLOSED: &str = "Điểm năng động chưa mở";

/// Thứ Hai (giờ Việt Nam) của tuần chứa ngày `d`. Ngày 0 (1970-01-01) là thứ Năm.
pub fn week_of(d: Date) -> Date {
    let days = d.days();
    Date::from_days(days - (days + 3).rem_euclid(7))
}

/// Sang tuần mới thì điểm và lần đổi về 0; sang ngày mới thì các bộ đếm trong ngày về 0.
fn roll(a: &mut Activity, today: Date) {
    let week = week_of(today);
    if a.week != Some(week) {
        a.week = Some(week);
        a.points = 0;
        a.exchanged = false;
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
    let mut a = *a;
    roll(&mut a, today);
    a
}

/// Điểm cộng thêm không quá `need` [project đặt: game gốc chưa đo có quá 100 không].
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

/// Hạn mức đổi của cấp `level`: `(Xu nhận, Xu khóa cần)`.
pub fn limit(r: &ActivityRules, level: u16) -> (u64, u64) {
    let xu = (level as u64 / 10).saturating_mul(r.xu_per_10_levels);
    let cost = (xu as u128 * r.cost_percent as u128 / 100).min(u64::MAX as u128) as u64;
    (xu, cost)
}

/// Lời của menu Điểm năng động; `used` là số suất đã dùng tuần này.
pub fn text(cat: &Catalog, p: &Player, today: Date, used: u32) -> String {
    let r = &cat.activity;
    let a = current(&p.welfare.activity, today);
    let level = p.character.level;
    let (xu, cost) = limit(r, level);
    format!(
        "Điểm năng động tuần này: {}/{}\nHạn mức đổi (cấp {level}): {} Xu, cần {} Xu khóa\nTuần này còn {}/{} suất. {WEEK_END}",
        a.points,
        r.need,
        amount_text(xu),
        amount_text(cost),
        r.slots.saturating_sub(used),
        r.slots,
    )
}

/// Chữ của Cách tính điểm theo cấu hình (mặc định trùng từng chữ với `s2c/0` đo ở G1). Câu Bảo Điển giữ như game gốc:
/// bản này chưa có Bảo Điển nên không có mùa.
pub fn help(r: &ActivityRules) -> String {
    let steps = r
        .win_steps
        .iter()
        .map(u32::to_string)
        .collect::<Vec<_>>()
        .join(" / ");
    format!(
        "Điểm năng động tính theo tuần (bắt đầu 00:00 thứ Hai): Nhận thưởng nhiệm vụ ngày: {} điểm (tối đa {} nhiệm vụ / \
         ngày); Thắng {steps} trận đánh quái trong ngày: +{} điểm mỗi mốc (quái không quá thấp so với con); Tham gia Bạch \
         Hổ (cấp {}+): {} điểm / ngày; Nhiệm vụ Bảo Điển ngày (khi có mùa): 1 điểm (tối đa 4 / ngày). Đủ {} điểm: đổi Xu \
         khóa lấy Xu một lần mỗi tuần, hạn mức theo cấp. Mỗi tuần chỉ {} người đổi đầu tiên có suất.",
        r.quest_points, r.quest_max, r.win_points, r.boss_level, r.boss_points, r.need, r.slots
    )
}

/// Đổi Xu: đủ `need` điểm, chưa đổi tuần này, còn suất (`used` < `slots`), đủ Xu khóa. Điểm không bị trừ.
pub fn exchange(
    cat: &Catalog,
    p: &mut Player,
    today: Date,
    used: u32,
    out: &mut Outcome,
) -> Result<(), String> {
    let r = &cat.activity;
    if !r.enabled() {
        return Err(CLOSED.into());
    }
    let mut a = current(&p.welfare.activity, today);
    if a.points < r.need {
        return Err(format!(
            "Chưa đủ {} điểm năng động (đang có {}).",
            r.need, a.points
        ));
    }
    if a.exchanged {
        return Err(ALREADY.into());
    }
    let (xu, cost) = limit(r, p.character.level);
    if xu == 0 {
        // [project đặt] cấp dưới 10 có hạn mức 0.
        return Err("Cần đạt cấp 10 để đổi.".into());
    }
    if used >= r.slots {
        return Err(SOLD_OUT.into());
    }
    let c = &mut p.character;
    if !wallet::fits(c, Currency::Xu, xu) {
        return Err(wallet::over_cap(Currency::Xu));
    }
    wallet::pay(c, Currency::XuKhoa, cost)?;
    wallet::gain(c, Currency::Xu, xu);
    a.exchanged = true;
    p.welfare.activity = a;
    // [project đặt] cùng câu với Đổi lượng (`s2c/1256` "Bạn vừa nhận được 50.000 Xu").
    out.notices
        .push(format!("Bạn vừa nhận được {} Xu", amount_text(xu)));
    out.character_changed = true;
    Ok(())
}

#[cfg(test)]
mod tests;
