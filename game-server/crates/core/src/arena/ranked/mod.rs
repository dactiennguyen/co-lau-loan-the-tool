//! Đấu Trường xếp hạng: bậc theo cấp, điểm Elo, điểm tuần, lịch phiên theo thứ, hàng chờ và ghép, lỡ lượt, thưởng ngày.
//! Luật: docs/rules/arena.md#đấu-trường-xếp-hạng. Số đo: docs/app/events/20-dau-truong.md (DT1 Luật, DT5 phiên xếp hạng).
//! Hàm thuần: giờ là tham số (ms Unix), giờ trong ngày và tuần tính theo giờ Việt Nam.

mod config;
mod messages;

pub(crate) use config::problems;
pub use config::{RankedRules, WeeklyTier};
pub use messages::{RankedError, RankedNotice};

pub use crate::common::time::vn_day;
use crate::common::time::{vn_minute_of_day, DAY_MS, MINUTE_MS, SECOND_MS, VN_OFFSET_MS};
use crate::common::Date;
use crate::data::Catalog;
use crate::items::Grant;
use crate::mail::{MailItem, MailText, NewMail};
use crate::ranking::{self, Mine, Row};

/// Bậc Đấu Trường theo cấp (Luật: "30-50, 51-100, 101-150, 151+"). Gói tin, database và world.toml (`daily_rewards` theo thứ
/// tự bậc) dùng mã 1–4 (`s2c/1269 0x69` đếm bậc từ 1) [Đo DT1, DT5]: chỉ đổi `from_id` / `id` ở chỗ đọc vào, ghi ra.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash, PartialOrd, Ord)]
pub enum Bracket {
    /// 30-50.
    From30 = 1,
    /// 51-100.
    From51 = 2,
    /// 101-150.
    From101 = 3,
    /// 151+.
    From151 = 4,
}

impl Bracket {
    pub const ALL: [Bracket; 4] = [
        Bracket::From30,
        Bracket::From51,
        Bracket::From101,
        Bracket::From151,
    ];

    pub fn from_id(id: u8) -> Option<Self> {
        match id {
            1 => Some(Self::From30),
            2 => Some(Self::From51),
            3 => Some(Self::From101),
            4 => Some(Self::From151),
            _ => None,
        }
    }

    pub fn id(self) -> u8 {
        self as u8
    }

    /// Chỗ của bậc trong `ALL` (và trong `daily_rewards`).
    pub fn index(self) -> usize {
        self as usize - 1
    }

    /// Cấp thấp nhất của bậc.
    pub fn min_level(self) -> u16 {
        match self {
            Self::From30 => 30,
            Self::From51 => 51,
            Self::From101 => 101,
            Self::From151 => 151,
        }
    }

    /// Bậc kế trên (`None` ở bậc cao nhất).
    pub fn next(self) -> Option<Self> {
        Self::from_id(self.id() + 1)
    }
}

/// Mã tab BXH của bậc 1 ("Đấu 30+"); bậc b là tab `BOARD_TAB0 + b − 1` (DT5: tab 7–10).
pub const BOARD_TAB0: u8 = 7;

/// Bậc theo cấp hiện tại; `None` dưới cấp 30 (không báo danh được).
pub fn bracket(level: u16) -> Option<Bracket> {
    Bracket::ALL
        .iter()
        .rev()
        .find(|b| level >= b.min_level())
        .copied()
}

/// Chữ của bậc như game gốc: "30-50", "151+".
pub fn range_text(bracket: Bracket) -> String {
    match bracket.next() {
        Some(next) => format!("{}-{}", bracket.min_level(), next.min_level() - 1),
        None => format!("{}+", bracket.min_level()),
    }
}

/// Tab BXH của bậc và ngược lại.
pub fn board_tab(bracket: Bracket) -> u8 {
    BOARD_TAB0 + bracket.index() as u8
}

pub fn tab_bracket(tab: u8) -> Option<Bracket> {
    Bracket::from_id(tab.checked_sub(BOARD_TAB0)?.checked_add(1)?)
}

/// Thứ trong tuần. `arena.ranked.days` (world.toml) lưu mã 1 thứ Hai … 7 Chủ nhật; kiểm cấu hình bằng `Weekday::is_valid_id`.
#[derive(Debug, Clone, Copy, PartialEq, Eq, Hash)]
pub enum Weekday {
    Monday = 1,
    Tuesday = 2,
    Wednesday = 3,
    Thursday = 4,
    Friday = 5,
    Saturday = 6,
    Sunday = 7,
}

impl Weekday {
    pub fn from_id(id: u8) -> Option<Self> {
        match id {
            1 => Some(Self::Monday),
            2 => Some(Self::Tuesday),
            3 => Some(Self::Wednesday),
            4 => Some(Self::Thursday),
            5 => Some(Self::Friday),
            6 => Some(Self::Saturday),
            7 => Some(Self::Sunday),
            _ => None,
        }
    }

    pub fn id(self) -> u8 {
        self as u8
    }

    pub fn is_valid_id(id: u8) -> bool {
        Self::from_id(id).is_some()
    }
}

/// Thứ của ngày `day` (số ngày từ 1970-01-01, là thứ Năm).
pub fn weekday(day: i64) -> Weekday {
    match (day + 3).rem_euclid(7) {
        0 => Weekday::Monday,
        1 => Weekday::Tuesday,
        2 => Weekday::Wednesday,
        3 => Weekday::Thursday,
        4 => Weekday::Friday,
        5 => Weekday::Saturday,
        _ => Weekday::Sunday,
    }
}

/// Tuần (đếm từ tuần có 1970-01-01), bắt đầu thứ Hai 00:00 giờ Việt Nam [project đặt; game gốc: cửa hàng Lôi Đài làm
/// mới sáng thứ Hai, thưởng tuần chốt sau phiên thứ Bảy].
pub fn week_of(now: u64) -> i64 {
    (vn_day(now) + 3).div_euclid(7)
}

/// 00:00 thứ Hai giờ Việt Nam của tuần sau tuần `week` (ms): tuần `week` hết lúc này.
pub fn week_end(week: i64) -> u64 {
    let monday = (week + 1) * 7 - 3;
    (monday.max(0) as u64 * DAY_MS).saturating_sub(VN_OFFSET_MS)
}

/// Thưởng tuần của tuần `week` còn trả được lúc `now` (trả bù, thử lại): tuần hết chưa quá `CATCH_UP_DAYS` ngày.
pub fn week_still_owed(week: i64, now: u64) -> bool {
    week_end(week) > now.saturating_sub(CATCH_UP_DAYS * DAY_MS)
}

/// Một phiên: lúc mở, lúc đóng (ms).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Window {
    pub open: u64,
    pub close: u64,
}

impl Window {
    /// Ngày của phiên (ngày lúc mở): trận và thưởng ngày tính theo ngày này, kể cả trận hết sau lúc đóng.
    pub fn day(&self) -> i64 {
        vn_day(self.open)
    }
}

fn window_of(r: &RankedRules, day: i64) -> Option<Window> {
    if !r.has_day(weekday(day)) {
        return None;
    }
    let open =
        (day as u64 * DAY_MS + r.start_minute()? as u64 * MINUTE_MS).checked_sub(VN_OFFSET_MS)?;
    Some(Window {
        open,
        close: open + r.minutes as u64 * MINUTE_MS,
    })
}

/// Phiên đang mở lúc `now` (phiên có thể vắt qua nửa đêm).
pub fn window_at(r: &RankedRules, now: u64) -> Option<Window> {
    let today = vn_day(now);
    [today - 1, today]
        .into_iter()
        .filter_map(|d| window_of(r, d))
        .find(|w| w.open <= now && now < w.close)
}

/// Mốc tính tuần và ngày lúc `now` (một mốc cho cả hai, nên tuần và "hôm nay" luôn của cùng một phiên): trong phiên là lúc mở
/// phiên (phiên vắt qua nửa đêm Chủ nhật → thứ Hai vẫn là tuần, ngày của lúc mở, như `settle` và thư thưởng ngày); ngoài phiên,
/// sau một phiên đóng hôm nay là lúc mở của phiên đó (00:20 thứ Hai sau phiên Chủ nhật vẫn hiện số của phiên Chủ nhật, khớp
/// thư) [Suy luận]; không thì `now`.
pub fn key_time(r: &RankedRules, now: u64) -> u64 {
    if let Some(w) = window_at(r, now) {
        return w.open;
    }
    let today = vn_day(now);
    recent_closed(r, now)
        .last()
        .filter(|w| vn_day(w.close) == today)
        .map_or(now, |w| w.open)
}

/// Tuần của điểm lúc `now` (`key_time`).
pub fn week_at(r: &RankedRules, now: u64) -> i64 {
    week_of(key_time(r, now))
}

/// Phiên kế tiếp mở sau `now`.
pub fn next_window(r: &RankedRules, now: u64) -> Option<Window> {
    let today = vn_day(now);
    (today..today + 9)
        .filter_map(|d| window_of(r, d))
        .find(|w| w.open > now)
}

/// Server không chạy lúc đóng phiên thì thư thưởng ngày của phiên đó được trả lúc server lên lại, nếu phiên đóng trong
/// bấy nhiêu ngày [project đặt].
pub const CATCH_UP_DAYS: u64 = 7;

/// Các phiên đã đóng trong `CATCH_UP_DAYS` ngày tới `now`, cũ trước.
pub fn recent_closed(r: &RankedRules, now: u64) -> Vec<Window> {
    let today = vn_day(now);
    (today - CATCH_UP_DAYS as i64 - 1..=today)
        .filter_map(|d| window_of(r, d))
        .filter(|w| w.close <= now && still_owed(*w, now))
        .collect()
}

/// Thư thưởng ngày của phiên `w` còn trả được lúc `now` (trả bù, thử lại sau lỗi): phiên đóng chưa quá `CATCH_UP_DAYS` ngày.
pub fn still_owed(w: Window, now: u64) -> bool {
    w.close > now.saturating_sub(CATCH_UP_DAYS * DAY_MS)
}

/// Ngày của "Hôm nay" (số trận trong ngày, thư thưởng ngày) lúc `now`: ngày của `key_time` (cùng mốc với `week_at`).
pub fn day_at(r: &RankedRules, now: u64) -> i64 {
    vn_day(key_time(r, now))
}

/// Giờ mở, đóng gửi trong trạng thái: phiên đang mở, không thì phiên kế [Đo DT5: lúc đóng, gói trạng thái mang giờ phiên kế].
pub fn status_window(r: &RankedRules, now: u64) -> Option<Window> {
    window_at(r, now).or_else(|| next_window(r, now))
}

/// "20:00" và "07/12" của lúc `at` (giờ Việt Nam), cho lời "Đấu trường mở lúc … ngày …".
pub fn clock_date(at: u64) -> (String, String) {
    let d = Date::from_days(vn_day(at));
    let mins = vn_minute_of_day(at);
    (
        format!("{:02}:{:02}", mins / 60, mins % 60),
        format!("{:02}/{:02}", d.day, d.month),
    )
}

/// Điểm cộng (dương) hay trừ (âm) của một bên: Elo, kỳ vọng `1 / (1 + 10^((điểm đối thủ − điểm mình) / 400))`, nhân `k`,
/// làm tròn [project đặt; DT5 cộng/trừ 5–13 mỗi trận].
pub fn elo(me: u32, foe: u32, won: bool, k: u32) -> i32 {
    let expected = 1.0 / (1.0 + 10f64.powf((foe as f64 - me as f64) / 400.0));
    let score = if won { 1.0 } else { 0.0 };
    (k as f64 * (score - expected)).round() as i32
}

/// Một trận xếp hạng hết thế nào (bên a, bên b).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Ending {
    /// Hết máu: người thua bị trừ, người thắng được cộng.
    Normal { a_won: bool },
    /// Đầu hàng, rớt mạng, lỡ `miss_limit` lượt: bên ở lại thắng không được điểm (Luật: "Kết thúc sớm: bên thắng không được
    /// điểm"), bên bỏ vẫn bị trừ như thua [project đặt]. Lỡ đủ lượt cũng là kết thúc sớm, để treo máy không cày được trận
    /// thưởng ngày [project đặt].
    Quit { a_quit: bool },
}

/// Ghi một trận vào điểm tuần của hai bên (`a` mã `ids[0]`, `b` mã `ids[1]`); trả điểm đổi. Kết thúc sớm: bên bỏ (đầu hàng,
/// rớt mạng) vẫn bị trừ điểm như thua nhưng trận **không** tính vào số trận ngày, tuần và đối thủ của bên đó, nên không bỏ trận
/// để lấy đủ trận thưởng ngày được; bên ở lại tính trận như thường (0 điểm) [Suy luận, project đặt].
pub fn apply(
    k: u32,
    a: &mut Standing,
    b: &mut Standing,
    ids: [i64; 2],
    end: Ending,
    day: i64,
    now: u64,
) -> (i32, i32) {
    let (da, db) = deltas(k, a.points, b.points, end);
    match end {
        Ending::Quit { a_quit: true } => {
            a.forfeit(da);
            b.record(db, ids[0], day, now);
        }
        Ending::Quit { a_quit: false } => {
            a.record(da, ids[1], day, now);
            b.forfeit(db);
        }
        Ending::Normal { .. } => {
            a.record(da, ids[1], day, now);
            b.record(db, ids[0], day, now);
        }
    }
    (da, db)
}

/// Điểm đổi của hai bên.
pub fn deltas(k: u32, a: u32, b: u32, end: Ending) -> (i32, i32) {
    match end {
        Ending::Normal { a_won } => (elo(a, b, a_won, k), elo(b, a, !a_won, k)),
        Ending::Quit { a_quit: true } => (elo(a, b, false, k), 0),
        Ending::Quit { a_quit: false } => (0, elo(b, a, false, k)),
    }
}

/// Điểm tuần của một nhân vật (một dòng mỗi nhân vật, tuần đang tính).
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Standing {
    pub week: i64,
    pub bracket: Bracket,
    pub points: u32,
    /// Điểm cao nhất tuần và lúc đạt (BXH xếp theo đây; DT5).
    pub best: u32,
    pub best_at: u64,
    /// Ngày phiên của `matches_day` (`Window::day`).
    pub day: i64,
    pub matches_day: u16,
    pub matches_week: u16,
    /// Các đối thủ khác nhau trong tuần (Luật: "Cần gặp ít nhất 5 đối thủ khác nhau trong tuần"; đợt 1 chỉ lưu).
    pub opponents: Vec<i64>,
}

impl Standing {
    pub fn fresh(r: &RankedRules, week: i64, bracket: Bracket) -> Standing {
        Standing {
            week,
            bracket,
            points: r.start_points,
            best: r.start_points,
            best_at: 0,
            day: 0,
            matches_day: 0,
            matches_week: 0,
            opponents: Vec::new(),
        }
    }

    /// Điểm của tuần `week` ở bậc `bracket`: dòng đã lưu của tuần khác thì bắt đầu lại; bậc khác (lên cấp giữa tuần) thì điểm,
    /// điểm cao nhất, số trận tuần và đối thủ bắt đầu lại ở bậc mới (Luật: "lên bậc giữa tuần thì điểm và số trận tuần tính lại từ
    /// đầu ở bậc mới") [Đo DT1], còn số trận trong ngày (`day`, `matches_day`) đi theo nhân vật sang bậc mới: thưởng ngày tính
    /// theo người mỗi phiên, không theo bậc, lên cấp giữa phiên không mất trận đã đánh [Suy luận, project đặt].
    pub fn current(
        saved: Option<Standing>,
        r: &RankedRules,
        week: i64,
        bracket: Bracket,
    ) -> Standing {
        match saved {
            Some(s) if s.week == week && s.bracket == bracket => s,
            Some(s) if s.week == week => Standing {
                day: s.day,
                matches_day: s.matches_day,
                ..Standing::fresh(r, week, bracket)
            },
            _ => Standing::fresh(r, week, bracket),
        }
    }

    /// Số trận của ngày `day` (0 khi trận gần nhất ở ngày khác).
    pub fn today(&self, day: i64) -> u16 {
        if self.day == day {
            self.matches_day
        } else {
            0
        }
    }

    /// Có tên trên BXH tuần (đã đánh ít nhất một trận tuần này) [Đo DT1: 0 trận thì "chưa có hạng"; DT5: 7 trận đã có hạng].
    pub fn ranked(&self) -> bool {
        self.matches_week > 0
    }

    /// Bên bỏ trận (`apply`): chỉ đổi điểm (không dưới 0), không tính trận, không ghi đối thủ.
    pub fn forfeit(&mut self, delta: i32) {
        self.points = (self.points as i64 + delta as i64).clamp(0, u32::MAX as i64) as u32;
    }

    /// Ghi một trận: điểm (không dưới 0), điểm cao nhất, số trận ngày `day` và tuần, đối thủ.
    pub fn record(&mut self, delta: i32, foe: i64, day: i64, now: u64) {
        if self.matches_week == 0 {
            // Điểm đầu tuần "đạt" lúc đánh trận đầu: người chỉ thua vẫn có mốc trên BXH.
            self.best_at = now;
        }
        self.points = (self.points as i64 + delta as i64).clamp(0, u32::MAX as i64) as u32;
        if self.points > self.best {
            self.best = self.points;
            self.best_at = now;
        }
        if self.day != day {
            self.day = day;
            self.matches_day = 0;
        }
        self.matches_day = self.matches_day.saturating_add(1);
        self.matches_week = self.matches_week.saturating_add(1);
        if !self.opponents.contains(&foe) {
            self.opponents.push(foe);
        }
    }
}

/// Một dòng của BXH Đấu Trường: nhân vật và điểm tuần đã lưu.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Entry {
    pub id: i64,
    pub name: String,
    pub standing: Standing,
}

fn board_keys(entries: &[Entry], week: i64, bracket: Bracket) -> Vec<&Entry> {
    let mut v: Vec<&Entry> = entries
        .iter()
        .filter(|e| e.standing.week == week && e.standing.bracket == bracket && e.standing.ranked())
        .collect();
    v.sort_by(|a, b| {
        ranking::order(
            (a.standing.best, a.standing.best_at, a.id),
            (b.standing.best, b.standing.best_at, b.id),
        )
    });
    v
}

/// BXH tuần `week` của bậc: điểm cao nhất tuần, "đạt lúc", như các tab BXH khác (cao trước, đạt trước xếp trên) [Đo DT5].
pub fn board(entries: &[Entry], week: i64, bracket: Bracket, limit: usize) -> Vec<Row> {
    board_keys(entries, week, bracket)
        .into_iter()
        .take(limit)
        .enumerate()
        .map(|(i, e)| Row {
            rank: i as u32 + 1,
            id: e.id,
            name: e.name.clone(),
            value: e.standing.best,
            at: e.standing.best_at,
        })
        .collect()
}

/// Hạng của `me` trên BXH (0: chưa có tên).
pub fn rank_of(entries: &[Entry], week: i64, bracket: Bracket, me: i64) -> u32 {
    board_keys(entries, week, bracket)
        .iter()
        .position(|e| e.id == me)
        .map_or(0, |i| i as u32 + 1)
}

/// Dòng của người hỏi trên BXH: hạng, điểm **hiện tại** và lúc đạt điểm cao nhất (DT5: `điểmCủaMình` 983 trong khi dòng
/// trên bảng ghi 990). Chưa có tên: hạng 0, 0, 0 như các tab BXH khác.
pub fn mine(entries: &[Entry], week: i64, bracket: Bracket, me: i64) -> Mine {
    let rank = rank_of(entries, week, bracket, me);
    match entries.iter().find(|e| e.id == me).filter(|_| rank > 0) {
        Some(e) => Mine {
            rank,
            value: e.standing.points,
            at: e.standing.best_at,
        },
        None => Mine::default(),
    }
}

/// Một người đang đứng trong hàng chờ.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Waiting {
    pub id: i64,
    pub bracket: Bracket,
    pub points: u32,
    /// ms lúc vào hàng.
    pub since: u64,
}

/// Chênh điểm `w` chấp nhận lúc `now`: `gap` cộng `gap_per_sec` mỗi giây đã chờ, tối đa `gap_max` [project đặt].
pub fn allowed_gap(r: &RankedRules, w: &Waiting, now: u64) -> u32 {
    let secs = now.saturating_sub(w.since) / SECOND_MS;
    let wide = r.gap as u64 + r.gap_per_sec as u64 * secs;
    wide.min(r.gap_max as u64) as u32
}

/// Hàng chờ của cả server, mỗi bậc một hàng (khác khu vẫn ghép: DT5).
#[derive(Debug, Default, Clone)]
pub struct Queue {
    waiting: Vec<Waiting>,
}

impl Queue {
    /// Vào hàng (đã đứng trong hàng thì giữ lúc vào, cập nhật bậc và điểm).
    pub fn join(&mut self, w: Waiting) {
        match self.waiting.iter_mut().find(|x| x.id == w.id) {
            Some(x) => {
                x.bracket = w.bracket;
                x.points = w.points;
            }
            None => self.waiting.push(w),
        }
    }

    /// Ra khỏi hàng; `false` khi không đứng trong hàng.
    pub fn leave(&mut self, id: i64) -> bool {
        let before = self.waiting.len();
        self.waiting.retain(|w| w.id != id);
        self.waiting.len() != before
    }

    pub fn contains(&self, id: i64) -> bool {
        self.waiting.iter().any(|w| w.id == id)
    }

    /// Lúc `id` vào hàng; `None` khi không đứng trong hàng.
    pub fn since(&self, id: i64) -> Option<u64> {
        self.waiting.iter().find(|w| w.id == id).map(|w| w.since)
    }

    pub fn waiting(&self) -> &[Waiting] {
        &self.waiting
    }

    /// Bỏ hết (đóng phiên): trả người đã đứng trong hàng.
    pub fn clear(&mut self) -> Vec<i64> {
        self.waiting.drain(..).map(|w| w.id).collect()
    }

    /// Ghép lúc `now` và lấy các cặp ra khỏi hàng; `ready` lọc người ghép được lúc này (đang rảnh, còn ở Đấu Trường).
    /// Cùng bậc; cặp được khi chênh điểm không quá khoảng của người chờ lâu hơn (`allowed_gap`). Cặp chênh ít nhất ghép
    /// trước; bằng nhau thì cặp có người chờ lâu nhất, rồi người kia chờ lâu hơn trước [project đặt].
    pub fn pairs(
        &mut self,
        r: &RankedRules,
        now: u64,
        ready: impl Fn(&Waiting) -> bool,
    ) -> Vec<(Waiting, Waiting)> {
        let ok: Vec<Waiting> = self.waiting.iter().copied().filter(|w| ready(w)).collect();
        let mut cand = Vec::new();
        for (i, a) in ok.iter().enumerate() {
            for b in &ok[i + 1..] {
                if a.bracket != b.bracket {
                    continue;
                }
                let gap = a.points.abs_diff(b.points);
                if gap <= allowed_gap(r, a, now).max(allowed_gap(r, b, now)) {
                    // Người chờ lâu hơn đứng trước trong cặp.
                    let (x, y) = if (b.since, b.id) < (a.since, a.id) {
                        (*b, *a)
                    } else {
                        (*a, *b)
                    };
                    cand.push((gap, x.since, y.since, x.id, y.id, x, y));
                }
            }
        }
        cand.sort_by_key(|c| (c.0, c.1, c.2, c.3, c.4));
        let mut taken = Vec::new();
        let mut out = Vec::new();
        for (_, _, _, _, _, x, y) in cand {
            if taken.contains(&x.id) || taken.contains(&y.id) {
                continue;
            }
            taken.extend([x.id, y.id]);
            out.push((x, y));
        }
        self.waiting.retain(|w| !taken.contains(&w.id));
        out
    }
}

/// Lỡ thêm một lượt thì sao.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Miss {
    Nothing,
    /// Còn một lượt nữa là thua: báo [Đo DT5].
    Warn,
    /// Đủ `miss_limit`: thua [Đo DT5: "bỏ lỡ lượt thứ 3 sẽ bị xử thua"].
    Forfeit,
}

/// `missed` là số lượt đã lỡ trong trận (tính cả lượt vừa lỡ), đếm cả trận, không cần liền nhau [Suy luận: câu DT5 không nói
/// "liên tiếp"].
pub fn miss(r: &RankedRules, missed: u8) -> Miss {
    if missed >= r.miss_limit {
        Miss::Forfeit
    } else if r.miss_limit >= 2 && missed == r.miss_limit - 1 {
        Miss::Warn
    } else {
        Miss::Nothing
    }
}

/// Đủ thưởng ngày của phiên ngày `day` (Luật: "Đánh đủ 3 trận một phiên"; đánh 6 trận vẫn một thư: DT5).
pub fn daily_due(r: &RankedRules, s: &Standing, day: i64) -> bool {
    s.today(day) >= r.daily_matches
}

/// Khoá chống trùng của thư thưởng ngày (một thư mỗi người mỗi phiên).
pub fn daily_key(day: i64) -> String {
    format!("arena:daily:{day}")
}

/// Thư thưởng ngày của bậc (Hệ Thống, "Quà Đấu trường"; Xu khóa và vật phẩm đều khoá: DT5). `text` dịch người gửi, tiêu
/// đề, nội dung. `None` khi bậc không có quà.
pub fn daily_mail(
    cat: &Catalog,
    bracket: Bracket,
    day: i64,
    text: crate::action::Translate,
) -> Option<NewMail> {
    let r = &cat.arena.ranked;
    let g = r.daily_rewards.get(bracket.index())?;
    if g.is_empty() {
        return None;
    }
    let body = RankedNotice::MailBody {
        matches: r.daily_matches,
    };
    let mut m = NewMail::system(
        text(&MailText::Sender),
        text(&RankedNotice::MailTitle),
        with_fame(text(&body), r.daily_fame, text),
    )
    .with_key(daily_key(day));
    m.xu_khoa = g.xu_khoa;
    m.items = g
        .items
        .iter()
        .map(|&(id, qty)| MailItem::grant(cat, Grant::locked(id, qty)))
        .collect();
    Some(m.clamped())
}

/// Phiên `w` là phiên cuối của tuần (`week_of(w.open)`) theo lịch: không phiên nào mở sau nó trong cùng tuần. Thưởng tuần chốt
/// khi phiên này đóng [Thưởng: "chốt sau phiên thứ Bảy"; lấy theo lịch, không cố định thứ Bảy].
pub fn last_of_week(r: &RankedRules, w: Window) -> bool {
    let week = week_of(w.open);
    !(w.day() + 1..=w.day() + 7)
        .filter_map(|d| window_of(r, d))
        .any(|x| x.open > w.open && week_of(x.open) == week)
}

/// Được xếp hạng tuần: đủ `week_matches` trận và `week_opponents` đối thủ khác nhau (Luật: "Đủ 15 trận một tuần được xếp
/// hạng", "Cần gặp ít nhất 5 đối thủ khác nhau trong tuần").
pub fn weekly_eligible(r: &RankedRules, s: &Standing) -> bool {
    s.matches_week >= r.week_matches && s.opponents.len() >= r.week_opponents as usize
}

/// Một người nhận thưởng tuần.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Winner {
    pub id: i64,
    /// Hạng trong số người được xếp hạng của bậc (từ 1).
    pub rank: u32,
    /// Số người được xếp hạng của bậc.
    pub ranked: u32,
    /// Bậc có ít hơn `2 × rank` người được xếp hạng: Xu đổi thành Xu khóa (Luật).
    pub xu_locked: bool,
}

/// Người nhận thưởng tuần `week` của bậc: chỉ người được xếp hạng (`weekly_eligible`), xếp như BXH (điểm cao nhất tuần, đạt
/// trước, rồi mã) [Thưởng; thứ tự hạng trong số người được xếp hạng: Suy luận], lấy tới `weekly_top`.
pub fn weekly_winners(
    r: &RankedRules,
    entries: &[Entry],
    week: i64,
    bracket: Bracket,
) -> Vec<Winner> {
    let ranked: Vec<&Entry> = board_keys(entries, week, bracket)
        .into_iter()
        .filter(|e| weekly_eligible(r, &e.standing))
        .collect();
    let n = ranked.len() as u32;
    ranked
        .iter()
        .take(r.weekly_top() as usize)
        .enumerate()
        .map(|(i, e)| {
            let rank = i as u32 + 1;
            Winner {
                id: e.id,
                rank,
                ranked: n,
                xu_locked: n < 2 * rank,
            }
        })
        .collect()
}

/// Khoá chống trùng của thư thưởng tuần: một thư mỗi người mỗi tuần (một nhân vật chỉ có một dòng điểm, ở một bậc).
/// Nội dung thư cộng dòng danh vọng (`FameAdded`) khi `fame` > 0.
fn with_fame(body: String, fame: u32, text: crate::action::Translate) -> String {
    if fame == 0 {
        return body;
    }
    format!("{body}\n{}", text(&RankedNotice::FameAdded { fame }))
}

/// Danh vọng của thưởng ngày (`daily_fame`): server cộng thẳng vào nhân vật khi vừa gửi được thư (docs/rules/arena.md#danh-vọng).
pub fn daily_fame(r: &RankedRules) -> u32 {
    r.daily_fame
}

/// Danh vọng của thưởng tuần cho hạng `rank` (`fame` của mốc), cộng như `daily_fame`.
pub fn weekly_fame(r: &RankedRules, rank: u32) -> u32 {
    r.weekly_tier(rank).map_or(0, |t| t.fame)
}

pub fn weekly_key(week: i64) -> String {
    format!("arena:weekly:{week}")
}

/// Thư thưởng tuần (Hệ Thống, như thư thưởng ngày; câu chữ project đặt): Xu hay Xu khóa theo luật 2k, vật phẩm đã khoá.
/// `None` khi hạng không có mốc hay mốc rỗng.
pub fn weekly_mail(
    cat: &Catalog,
    bracket: Bracket,
    week: i64,
    w: &Winner,
    text: crate::action::Translate,
) -> Option<NewMail> {
    let t = cat.arena.ranked.weekly_tier(w.rank)?;
    let xu = t.xu.get(bracket.index()).copied().unwrap_or(0);
    let items = t.items.get(bracket.index()).cloned().unwrap_or_default();
    if xu == 0 && items.is_empty() {
        return None;
    }
    let range = range_text(bracket);
    let body = if w.xu_locked && xu > 0 {
        text(&RankedNotice::WeeklyBodyLocked {
            rank: w.rank,
            range,
            need: 2 * w.rank,
        })
    } else {
        text(&RankedNotice::WeeklyBody {
            rank: w.rank,
            range,
        })
    };
    let mut m = NewMail::system(
        text(&MailText::Sender),
        text(&RankedNotice::WeeklyTitle),
        with_fame(body, t.fame, text),
    )
    .with_key(weekly_key(week));
    if w.xu_locked {
        m.xu_khoa = xu;
    } else {
        m.xu = xu;
    }
    m.items = items
        .iter()
        .map(|&(id, qty)| MailItem::grant(cat, Grant::locked(id, qty)))
        .collect();
    Some(m.clamped())
}

/// Trạng thái Đấu Trường của một người (tab "Đấu" của bảng nhiệm vụ; như `s2c/1269 0x69` / `0x07`).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Default)]
pub struct Status {
    pub in_queue: bool,
    /// Đã chờ trong hàng bấy nhiêu giây (0 khi không trong hàng; tự vào lại hàng thì đếm lại từ 0). Client hiện "Tìm đối thủ...
    /// m:ss" = số này + giây tự đếm [Code 1.2.0: `i32` thứ hai của `0x69` / `0x07`].
    pub queued_secs: u32,
    /// `None`: dưới cấp 30 (gói tin: 0).
    pub bracket: Option<Bracket>,
    pub points: u32,
    /// 0: chưa có hạng.
    pub rank: u32,
    pub today: u16,
    pub daily: u16,
    pub week: u16,
    pub weekly: u16,
    /// Phiên đang mở, không thì phiên kế (0 khi không có lịch).
    pub open: u64,
    pub close: u64,
    pub open_now: bool,
}

/// Lời "Điểm của tôi".
pub fn points_text(r: &RankedRules, s: &Status) -> RankedNotice {
    let range = range_text(s.bracket.unwrap_or(Bracket::From30));
    if s.rank > 0 {
        RankedNotice::Points {
            range,
            points: s.points,
            rank: s.rank,
            today: s.today,
            daily: r.daily_matches,
            week: s.week,
            weekly: r.week_matches,
        }
    } else {
        RankedNotice::PointsUnranked {
            range,
            points: s.points,
            today: s.today,
            daily: r.daily_matches,
            week: s.week,
            weekly: r.week_matches,
        }
    }
}

#[cfg(test)]
mod tests;
