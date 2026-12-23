//! Sự kiện Noel: nhặt nguyên liệu, chế hộp quà ở NPC của sự kiện, mở hộp ra quà và Khối Tuyết, đắp Người Tuyết; hai bảng mốc
//! (số hộp đã mở, số khối đã đắp). Mọi số nằm ở `[snow_event]`, quà trong hộp ở `[[open]]`. Luật: docs/rules/snow.md
//! Hàm chỉ đổi `Player` (`Player::welfare.snow`, túi, ví, `Player::outbox`); server chạy trong `Store::update_player`, gặp
//! lỗi thì bỏ mọi thay đổi.

mod config;
mod messages;

pub use config::*;
pub use messages::{SnowError, SnowNotice, SnowText};

use strum::IntoEnumIterator;

use crate::action::{CommonError, GameError, Outcome, Translate};
use crate::common::time::vn_day;
use crate::data::{Catalog, MobDef};
use crate::ground;
use crate::items::{self, Grant};
use crate::lucky::{attach, by_need, Milestone, MilestoneItem};
use crate::mail::{MailText, NewMail, Queued};
use crate::model::{Player, Snow};
use crate::npc_menu::{self, Row as MenuRow};
use crate::rng::Rng;
use crate::spend::{self, status, Row};
use crate::wallet;
use crate::welfare::{day_of, READY};

/// Mã mốc 0 trong gói Snow: mọi mốc đang nhận được của bảng.
pub const ALL: u32 = spend::ALL;

/// Sự kiện của nhân vật nhìn từ lúc `now`: đang đếm đợt khác thì chưa có gì, sang ngày mới thì các số ngày về 0.
pub fn current(r: &SnowRules, s: &Snow, now: u64) -> Snow {
    let key = r.event_key();
    let mut s = if s.event == key {
        s.clone()
    } else {
        Snow {
            event: key,
            ..Snow::default()
        }
    };
    let today = day_of(now);
    if s.day != Some(today) {
        s = Snow {
            day: Some(today),
            map_drops: 0,
            ln_drops: 0,
            free_taken: false,
            quests: 0,
            bought: 0,
            ..s
        };
    }
    s
}

/// Bắt đầu một việc của đợt đang mở: trả quà đợt cũ qua thư nếu còn (`settle`) rồi chuyển sang đợt này, ngày này.
fn begin(cat: &Catalog, p: &mut Player, now: u64, text: Translate) {
    settle(cat, p, now, text);
    p.welfare.snow = current(&cat.snow_event, &p.welfare.snow, now);
}

/// Đứng cạnh NPC của sự kiện đang mở; `running`: việc chỉ làm được khi đợt còn diễn ra (không tính ngày thu dọn).
pub fn near(cat: &Catalog, p: &Player, now: u64, running: bool) -> Result<(), GameError> {
    let r = &cat.snow_event;
    let npc = r.npc_at(now).ok_or(SnowError::Closed)?;
    if running && r.phase(now) != Phase::Running {
        return Err(SnowError::Closed.into());
    }
    let c = &p.character;
    npc_menu::stands_by(cat, npc, c.map, c.x, c.y)?;
    Ok(())
}

/// Việc của một nút trong hộp thoại NPC sự kiện.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum MenuAction {
    /// Mở cửa sổ ở thẻ này (`TAB_*`).
    Tab(u8),
    Guide,
    Close,
}

/// Thẻ cửa sổ của client trong gói SnowInfo; 0 là chỉ cập nhật, không mở.
pub const TAB_NONE: u8 = 0;
pub const TAB_CRAFT: u8 = 1;
pub const TAB_BOXES: u8 = 2;
pub const TAB_BUILD: u8 = 3;

/// Nút của NPC sự kiện theo thứ tự; không có lời hướng dẫn thì không có nút Hướng dẫn.
fn menu_items(r: &SnowRules) -> Vec<(&str, MenuAction)> {
    let l = &r.labels;
    let mut out = vec![
        (l.craft.as_str(), MenuAction::Tab(TAB_CRAFT)),
        (&l.boxes, MenuAction::Tab(TAB_BOXES)),
        (&l.build, MenuAction::Tab(TAB_BUILD)),
    ];
    if !l.guide_text.trim().is_empty() {
        out.push((&l.guide, MenuAction::Guide));
    }
    out.push((npc_menu::CLOSE_LABEL, MenuAction::Close));
    out
}

/// Lời và nút của NPC sự kiện.
pub fn menu(r: &SnowRules) -> (String, Vec<MenuRow>) {
    let rows = menu_items(r)
        .iter()
        .enumerate()
        .map(|(i, (label, _))| (i as u8, label.to_string()))
        .collect();
    (npc_menu::wrap(&r.npc.text, npc_menu::LINE_MAX), rows)
}

pub fn pick(r: &SnowRules, row: u8) -> Option<MenuAction> {
    menu_items(r).get(row as usize).map(|&(_, a)| a)
}

/// Món sự kiện rơi thêm sau trận thắng quái `mob` (nơi gọi đã xét `ground::drops_allowed`): nhiều nhất một món, trừ vào số
/// cái của ngày ngay khi rơi (lần cuối chỉ ra phần còn lại). Không nhân hệ số của Sự kiện rơi đồ.
pub fn roll_drop(
    cat: &Catalog,
    p: &mut Player,
    mob: &MobDef,
    now: u64,
    rng: &mut Rng,
    text: Translate,
) -> Option<ground::Drop> {
    let r = &cat.snow_event;
    if r.phase(now) != Phase::Running {
        return None;
    }
    let ln = crate::luyen_nguc::floor_mob(cat, mob.id);
    let rule = if ln { &r.ln_drops } else { &r.map_drops };
    let s = current(r, &p.welfare.snow, now);
    let used = if ln { s.ln_drops } else { s.map_drops };
    if used >= rule.per_day || rng.next_f64() * 100.0 >= rule.percent {
        return None;
    }
    let total: u64 = rule.items.iter().map(|i| i.weight as u64).sum();
    if total == 0 {
        return None;
    }
    let mut left = rng.next_u64() % total;
    let item = rule.items.iter().find(|i| {
        let hit = left < i.weight as u64;
        left = left.saturating_sub(i.weight as u64);
        hit
    })?;
    let span = item.max.saturating_sub(item.min) as usize + 1;
    let qty = (item.min + rng.below(span) as u32).min(rule.per_day - used);
    let unlocked = item.unlocked > 0.0 && rng.next_f64() < item.unlocked;
    begin(cat, p, now, text);
    let s = &mut p.welfare.snow;
    if ln {
        s.ln_drops += qty;
    } else {
        s.map_drops += qty;
    }
    Some(ground::Drop {
        item_id: item.item,
        qty,
        element: 0,
        quality: 0,
        roll: 0,
        unlocked,
    })
}

/// Trao `qty` món khoá; túi đầy thì gửi vào Hòm thư, `tag` phân biệt các lần của một nhân vật trong đợt (khoá thư).
#[allow(clippy::too_many_arguments)]
fn give_or_mail(
    cat: &Catalog,
    p: &mut Player,
    item: u32,
    qty: u32,
    tag: String,
    now: u64,
    text: Translate,
    out: &mut Outcome,
) {
    let name = cat.item_name(item);
    if items::give(
        cat,
        p,
        &[Grant::locked(item, qty.min(u16::MAX as u32) as u16)],
    ) {
        out.bag_changed = true;
        out.notices.push(SnowNotice::Received { qty, item: name });
        return;
    }
    let event = cat.snow_event.name.clone();
    let mut mail = NewMail::system(
        text(&MailText::Sender),
        text(&SnowText::FullBagTitle {
            event: event.clone(),
        }),
        text(&SnowText::FullBagBody { event }),
    )
    .with_key(format!("{MAIL_PREFIX}{}:{tag}", p.welfare.snow.event));
    let locked = true;
    attach(cat, &mut mail, &[MilestoneItem { item, qty, locked }]);
    p.outbox.push(Queued {
        at: now,
        mail: mail.clamped(),
    });
    out.notices.push(SnowNotice::Mailed { qty, item: name });
}

/// Vừa nhận thưởng một nhiệm vụ ngày lúc `now`: thêm Hoa Tuyết cho số nhiệm vụ đầu tiên của ngày.
pub fn quest_rewarded(cat: &Catalog, p: &mut Player, now: u64, text: Translate, out: &mut Outcome) {
    let r = &cat.snow_event;
    let t = &r.token;
    let n = current(r, &p.welfare.snow, now).quests;
    let off = t.item == 0 || t.per_quest == 0 || n >= t.quests_per_day;
    if off || r.phase(now) != Phase::Running {
        return;
    }
    begin(cat, p, now, text);
    p.welfare.snow.quests += 1;
    let tag = format!("q{}-{}", vn_day(now), p.welfare.snow.quests);
    give_or_mail(cat, p, t.item, t.per_quest, tag, now, text, out);
}

/// Vừa mở `n` món `item` lúc `now`: hộp của sự kiện thì cộng vào mốc, mỗi hộp bốc riêng Khối Tuyết. Đợt đã đóng thì hộp còn
/// lại vẫn mở được mà không tính gì.
#[allow(clippy::too_many_arguments)]
pub fn opened(
    cat: &Catalog,
    p: &mut Player,
    item: u32,
    n: u32,
    seed: u64,
    now: u64,
    text: Translate,
    out: &mut Outcome,
) {
    let r = &cat.snow_event;
    let Some(recipe) = r.recipe(item).filter(|_| n > 0 && r.phase(now).visible()) else {
        return;
    };
    begin(cat, p, now, text);
    let s = &mut p.welfare.snow;
    s.boxes = s.boxes.saturating_add(n);
    add(&mut s.opened, item, n);
    let mut rng = Rng::new(seed);
    let got = (0..n)
        .filter(|_| rng.next_f64() * 100.0 < recipe.snow_percent)
        .count() as u32;
    if got > 0 {
        let tag = format!("o{}", p.welfare.snow.boxes);
        give_or_mail(cat, p, r.snow_item, got, tag, now, text, out);
    }
}

/// Số của hộp `item` trong một danh sách `(mã hộp, số)` của `Snow`.
fn count(list: &[(u32, u32)], item: u32) -> u32 {
    list.iter()
        .find(|(box_, _)| *box_ == item)
        .map_or(0, |&(_, n)| n)
}

fn add(list: &mut Vec<(u32, u32)>, item: u32, n: u32) {
    match list.iter_mut().find(|(box_, _)| *box_ == item) {
        Some((_, k)) => *k = k.saturating_add(n),
        None => list.push((item, n)),
    }
}

/// Chế `qty` hộp `item`: còn trong giới hạn của cả đợt, đủ nguyên liệu (món khoá dùng trước) và phí cho cả `qty` mới chế. Hộp ra
/// luôn khoá.
pub fn craft(
    cat: &Catalog,
    p: &mut Player,
    item: u32,
    qty: u16,
    now: u64,
    text: Translate,
    out: &mut Outcome,
) -> Result<(), GameError> {
    near(cat, p, now, false)?;
    let r = cat.snow_event.recipe(item).ok_or(SnowError::NoRecipe)?;
    let qty = qty.clamp(1, CRAFT_MAX);
    begin(cat, p, now, text);
    let have = count(&p.welfare.snow.crafted, item);
    if r.limit > 0 && have.saturating_add(qty as u32) > r.limit {
        return Err(SnowError::CraftLimit {
            item: cat.item_name(item),
            have,
            max: r.limit,
        }
        .into());
    }
    for m in &r.materials {
        let need = m.qty.saturating_mul(qty as u32);
        let have = items::count(&p.bag, m.item);
        if have < need {
            return Err(SnowError::Lack {
                item: cat.item_name(m.item),
                need,
                have,
            }
            .into());
        }
        items::remove(&mut p.bag, m.item, need);
    }
    wallet::pay(
        &mut p.character,
        r.currency(),
        r.fee.saturating_mul(qty as u64),
    )?;
    if !items::give(cat, p, &[Grant::locked(item, qty)]) {
        return Err(CommonError::FullBag.into());
    }
    add(&mut p.welfare.snow.crafted, item, qty as u32);
    out.bag_changed = true;
    out.character_changed |= r.fee > 0;
    out.notices.push(SnowNotice::Crafted {
        qty: qty as u32,
        item: cat.item_name(item),
    });
    Ok(())
}

/// Nhận Hoa Tuyết phát của ngày.
pub fn take_free(
    cat: &Catalog,
    p: &mut Player,
    now: u64,
    text: Translate,
    out: &mut Outcome,
) -> Result<(), GameError> {
    near(cat, p, now, true)?;
    let t = &cat.snow_event.token;
    if t.item == 0 || t.free == 0 {
        return Err(SnowError::NoFree.into());
    }
    begin(cat, p, now, text);
    if p.welfare.snow.free_taken {
        return Err(SnowError::FreeTaken.into());
    }
    give_token(cat, p, t.free, out)?;
    p.welfare.snow.free_taken = true;
    Ok(())
}

/// Mua `qty` Hoa Tuyết, trong giới hạn của ngày.
pub fn buy(
    cat: &Catalog,
    p: &mut Player,
    qty: u16,
    now: u64,
    text: Translate,
    out: &mut Outcome,
) -> Result<(), GameError> {
    near(cat, p, now, true)?;
    let t = &cat.snow_event.token;
    if t.item == 0 || t.buy_per_day == 0 {
        return Err(SnowError::NotSold.into());
    }
    begin(cat, p, now, text);
    let qty = qty.max(1) as u32;
    let left = t.buy_per_day.saturating_sub(p.welfare.snow.bought);
    if qty > left {
        return Err(SnowError::BuyLimit { left }.into());
    }
    wallet::pay(&mut p.character, t.currency(), t.price * qty as u64)?;
    out.character_changed = true;
    give_token(cat, p, qty, out)?;
    p.welfare.snow.bought += qty;
    Ok(())
}

fn give_token(cat: &Catalog, p: &mut Player, qty: u32, out: &mut Outcome) -> Result<(), GameError> {
    let item = cat.snow_event.token.item;
    if !items::give(
        cat,
        p,
        &[Grant::locked(item, qty.min(u16::MAX as u32) as u16)],
    ) {
        return Err(CommonError::FullBag.into());
    }
    out.bag_changed = true;
    out.notices.push(SnowNotice::Received {
        qty,
        item: cat.item_name(item),
    });
    Ok(())
}

/// Đắp `qty` Khối Tuyết, không quá mốc cuối (khối dư giữ trong túi).
pub fn build(
    cat: &Catalog,
    p: &mut Player,
    qty: u16,
    now: u64,
    text: Translate,
    out: &mut Outcome,
) -> Result<(), GameError> {
    near(cat, p, now, false)?;
    let r = &cat.snow_event;
    begin(cat, p, now, text);
    let left = r.build_top().saturating_sub(p.welfare.snow.built);
    if left == 0 {
        return Err(SnowError::BuildDone.into());
    }
    let qty = (qty.max(1) as u32).min(left);
    let have = items::count(&p.bag, r.snow_item);
    if have < qty {
        return Err(SnowError::Lack {
            item: cat.item_name(r.snow_item),
            need: qty,
            have,
        }
        .into());
    }
    items::remove(&mut p.bag, r.snow_item, qty);
    out.bag_changed = true;
    let s = &mut p.welfare.snow;
    s.built += qty;
    s.built_at = now;
    out.notices.push(SnowNotice::Built {
        qty,
        total: s.built,
    });
    Ok(())
}

/// Số đã làm mà mốc `m` của bảng `t` đếm: số khối đã đắp; số hộp đã mở, mọi hộp hay riêng hộp `m.item`.
pub fn done(s: &Snow, t: Track, m: &Milestone) -> u64 {
    match t {
        Track::Build => s.built as u64,
        Track::Boxes if m.item == 0 => s.boxes as u64,
        Track::Boxes => count(&s.opened, m.item) as u64,
    }
}

fn claimed(s: &Snow, t: Track) -> &[u32] {
    match t {
        Track::Boxes => &s.box_claimed,
        Track::Build => &s.build_claimed,
    }
}

fn claimed_mut(s: &mut Snow, t: Track) -> &mut Vec<u32> {
    match t {
        Track::Boxes => &mut s.box_claimed,
        Track::Build => &mut s.build_claimed,
    }
}

/// Nhận mốc `id` (`ALL`: mọi mốc nhận được) của bảng `t`. Mốc không trao được (túi đầy, ví đầy) giữ nguyên, lần sau nhận tiếp.
pub fn claim(
    cat: &Catalog,
    p: &mut Player,
    t: Track,
    id: u32,
    now: u64,
    text: Translate,
    out: &mut Outcome,
) -> Result<(), GameError> {
    near(cat, p, now, false)?;
    begin(cat, p, now, text);
    let s = p.welfare.snow.clone();
    let rows = cat.snow_event.milestones_by_need(t);
    let got = spend::take(cat, p, rows, &|m| done(&s, t, m), claimed(&s, t), id, out)
        .ok_or(SnowError::NoMilestone { id })?;
    claimed_mut(&mut p.welfare.snow, t).extend(got);
    Ok(())
}

/// Đầu khoá của mọi thư sự kiện gửi: server báo ngay cho người đang online.
pub const MAIL_PREFIX: &str = "snow:";

/// Khoá chống trùng của thư trả mốc `id` trong đợt mã `event`, thêm một lớp sau danh sách đã nhận.
pub fn mail_key(event: u64, t: Track, id: u32) -> String {
    let track = match t {
        Track::Boxes => "b",
        Track::Build => "s",
    };
    format!("{MAIL_PREFIX}{event}:{track}:{id}")
}

/// Trả quà đã đạt mà chưa nhận của đợt đã đóng (`SnowRules::over`) mà nhân vật đang đếm: mỗi mốc một thư Hệ Thống vào
/// `p.outbox`, đánh dấu đã nhận trong cùng transaction. Trả số thư.
pub fn settle(cat: &Catalog, p: &mut Player, now: u64, text: Translate) -> usize {
    let over = cat.snow_event.over(now);
    let Some(&(event, name, tables)) = over
        .iter()
        .find(|(event, ..)| *event > 0 && *event == p.welfare.snow.event)
    else {
        return 0;
    };
    let mut sent = 0;
    for t in Track::iter() {
        for m in by_need(tables[t.id() as usize]) {
            let s = &p.welfare.snow;
            if status(m, done(s, t, m), claimed(s, t)) != READY {
                continue;
            }
            claimed_mut(&mut p.welfare.snow, t).push(m.id);
            let (event_name, need) = (name.to_string(), m.need);
            let title = SnowText::MailTitle {
                event: event_name.clone(),
                need,
            };
            let body = match t {
                Track::Boxes => SnowText::BoxMail {
                    event: event_name,
                    need,
                },
                Track::Build => SnowText::BuildMail {
                    event: event_name,
                    need,
                },
            };
            let mut mail = NewMail::system(text(&MailText::Sender), text(&title), text(&body))
                .with_key(mail_key(event, t, m.id));
            attach(cat, &mut mail, &m.items);
            p.outbox.push(Queued {
                at: now,
                mail: mail.clamped(),
            });
            sent += 1;
        }
    }
    sent
}

/// Sự kiện của một nhân vật lúc `now` (gói SnowInfo); chỉ có khi NPC đang có mặt.
#[derive(Debug, Clone, PartialEq)]
pub struct View<'a> {
    pub running: bool,
    pub rules: &'a SnowRules,
    pub own: Snow,
    /// Theo `need` tăng dần, cùng thứ tự `Track`.
    pub rows: [Vec<Row<'a>>; 2],
}

/// Một bảng mốc hộp: các mốc cùng `item` (0 = mọi hộp), số hộp đó đã mở, các dòng theo `need` tăng dần.
#[derive(Debug, Clone, PartialEq)]
pub struct BoxTable<'a> {
    pub item: u32,
    pub opened: u64,
    pub rows: Vec<Row<'a>>,
}

/// Giới hạn chế cả đợt của một loại hộp, và số nhân vật đã chế (gói SnowLimits).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct CraftLimit {
    pub item: u32,
    pub crafted: u32,
    pub max: u32,
}

/// Các loại hộp có giới hạn lúc `now`, theo thứ tự công thức; trống khi sự kiện không hiện.
pub fn limits(r: &SnowRules, s: &Snow, now: u64) -> Vec<CraftLimit> {
    if !r.phase(now).visible() {
        return Vec::new();
    }
    let own = current(r, s, now);
    r.recipes
        .iter()
        .filter(|x| x.limit > 0)
        .map(|x| CraftLimit {
            item: x.item,
            crafted: count(&own.crafted, x.item),
            max: x.limit,
        })
        .collect()
}

impl View<'_> {
    /// Mốc hộp chia theo hộp: bảng mọi hộp trước, rồi theo thứ tự công thức, hộp lạ cuối cùng.
    pub fn box_tables(&self) -> Vec<BoxTable<'_>> {
        let mut items: Vec<u32> = Vec::new();
        let order = std::iter::once(0)
            .chain(self.rules.recipes.iter().map(|x| x.item))
            .chain(self.rows[0].iter().map(|r| r.milestone.item));
        for item in order {
            if !items.contains(&item) && self.rows[0].iter().any(|r| r.milestone.item == item) {
                items.push(item);
            }
        }
        items
            .into_iter()
            .map(|item| {
                let rows: Vec<Row> = self.rows[0]
                    .iter()
                    .filter(|r| r.milestone.item == item)
                    .cloned()
                    .collect();
                let opened = rows
                    .first()
                    .map_or(0, |r| done(&self.own, Track::Boxes, r.milestone));
                BoxTable { item, opened, rows }
            })
            .collect()
    }
}

pub fn view<'a>(r: &'a SnowRules, s: &Snow, now: u64) -> Option<View<'a>> {
    let phase = r.phase(now);
    if !phase.visible() {
        return None;
    }
    let own = current(r, s, now);
    let rows = [Track::Boxes, Track::Build].map(|t| {
        r.milestones_by_need(t)
            .into_iter()
            .map(|m| Row {
                milestone: m,
                status: status(m, done(&own, t, m), claimed(&own, t)),
            })
            .collect()
    });
    Some(View {
        running: phase == Phase::Running,
        rules: r,
        own,
        rows,
    })
}

#[cfg(test)]
mod tests;
