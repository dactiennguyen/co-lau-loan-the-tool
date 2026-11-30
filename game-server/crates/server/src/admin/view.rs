//! API xem (`docs/rules/admin.md#api-xem`): trạng thái, bản đồ, người chơi, nhiệm vụ kẹt, lịch sử, vật phẩm, Chợ trời.

use axum::extract::State;
use axum::Json;
use serde::{Deserialize, Serialize};

use game_core::data::Catalog;
use game_core::gear;
use game_core::market::Listing;
use game_core::model::{Account, BagItem, Equipped, Player};
use game_protocol::PROTOCOL_VERSION;

use super::error::{ApiError, ApiResult, PathArg, QueryArg};
use super::Admin;

pub fn element_name(e: u8) -> &'static str {
    match e {
        1 => "Hỏa",
        2 => "Lôi",
        4 => "Thủy",
        _ => "",
    }
}

pub fn quality_name(q: u8) -> &'static str {
    match q {
        0 => "Thường",
        1 => "Hiếm",
        2 => "Quý",
        3 => "Sử Thi",
        _ => "?",
    }
}

/// Giữ 3 số cuối.
pub fn mask_phone(phone: &str) -> String {
    let digits: Vec<char> = phone.chars().collect();
    let keep = digits.len().min(3);
    let hidden = digits.len() - keep;
    "*".repeat(hidden) + &digits[hidden..].iter().collect::<String>()
}

#[derive(Serialize)]
pub struct Status {
    pub protocol: u16,
    pub uptime_secs: u64,
    pub online: usize,
    pub store: &'static str,
    pub maps: usize,
    pub npcs: usize,
    pub quests: usize,
    pub items: usize,
    pub mobs: usize,
    pub sessions: usize,
    pub now: u64,
}

pub(crate) async fn status(State(a): State<Admin>) -> Json<Status> {
    let cat = &a.shared.catalog;
    Json(Status {
        protocol: PROTOCOL_VERSION,
        uptime_secs: a.started.elapsed().as_secs(),
        online: a.shared.presence.online(),
        store: a.store_kind,
        maps: cat.maps.len(),
        npcs: cat.npcs.len(),
        quests: cat.quests.len(),
        items: cat.items.len(),
        mobs: cat.mobs.len(),
        sessions: a.sessions.len(),
        now: a.now(),
    })
}

#[derive(Serialize)]
pub struct MapPlayer {
    pub id: i64,
    pub name: String,
    pub level: u16,
    pub x: u16,
    pub y: u16,
    pub battle: bool,
}

#[derive(Serialize)]
pub struct MapRow {
    pub id: u16,
    pub name: String,
    pub width: u16,
    pub height: u16,
    pub players: Vec<MapPlayer>,
}

pub(crate) async fn maps(State(a): State<Admin>) -> Json<Vec<MapRow>> {
    let everyone = a.shared.presence.everyone();
    let rows = a
        .shared
        .catalog
        .maps
        .iter()
        .map(|m| MapRow {
            id: m.id,
            name: m.name.clone(),
            width: m.width,
            height: m.height,
            players: everyone
                .iter()
                .filter(|p| p.map == m.id)
                .map(|p| MapPlayer {
                    id: p.id,
                    name: p.name.clone(),
                    level: p.level,
                    x: p.x,
                    y: p.y,
                    battle: p.battle,
                })
                .collect(),
        })
        .collect();
    Json(rows)
}

#[derive(Deserialize)]
pub(crate) struct SearchQ {
    #[serde(default)]
    q: String,
    #[serde(default)]
    page: Option<u32>,
}

#[derive(Serialize)]
pub struct PlayerRow {
    pub id: i64,
    pub name: String,
    pub level: u16,
    pub map: u16,
    pub map_name: String,
    pub username: String,
    pub online: bool,
}

#[derive(Serialize)]
pub struct Paged<T> {
    pub rows: Vec<T>,
    pub total: u64,
    pub page: u32,
    pub page_size: usize,
}

pub(crate) async fn players(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<SearchQ>,
) -> ApiResult<Paged<PlayerRow>> {
    if q.q.chars().count() > 50 {
        return Err(ApiError::invalid("Chuỗi tìm dài quá (tối đa 50 ký tự)"));
    }
    let page = q.page.unwrap_or(1).max(1);
    let r = a.shared.store.search(&q.q, page).await?;
    let cat = &a.shared.catalog;
    Ok(Json(Paged {
        rows: r
            .rows
            .into_iter()
            .map(|s| PlayerRow {
                online: a.shared.presence.is_online(s.character_id),
                id: s.character_id,
                map_name: cat.map_name(s.map),
                name: s.name,
                level: s.level,
                map: s.map,
                username: s.username,
            })
            .collect(),
        total: r.total,
        page,
        page_size: game_storage::SEARCH_PAGE,
    }))
}

#[derive(Serialize)]
pub struct LineOut {
    pub stat: &'static str,
    pub base: u32,
    pub plus: u32,
}

#[derive(Serialize)]
pub struct ItemOut {
    pub slot: u8,
    pub item_id: u32,
    pub name: String,
    pub qty: u16,
    pub durability: u32,
    pub max_durability: u32,
    pub locked: bool,
    pub plus: u8,
    pub element: u8,
    pub element_name: &'static str,
    pub quality: u8,
    pub quality_name: &'static str,
    pub roll: u32,
    pub lines: Vec<LineOut>,
}

fn item_out(
    cat: &Catalog,
    slot: u8,
    item_id: u32,
    qty: u16,
    durability: u32,
    locked: bool,
    (plus, element, quality, roll): (u8, u8, u8, u32),
) -> ItemOut {
    ItemOut {
        slot,
        item_id,
        name: cat.item_name(item_id),
        qty,
        durability,
        max_durability: cat.max_durability(item_id),
        locked,
        plus,
        element,
        element_name: element_name(element),
        quality,
        quality_name: quality_name(quality),
        roll,
        lines: gear::lines(cat, item_id, roll, quality, plus)
            .into_iter()
            .map(|l| LineOut {
                stat: l.stat.name(),
                base: l.base,
                plus: l.plus,
            })
            .collect(),
    }
}

pub fn bag_out(cat: &Catalog, b: &BagItem) -> ItemOut {
    item_out(
        cat,
        b.slot,
        b.item_id,
        b.qty,
        b.durability,
        b.locked,
        (b.plus, b.element, b.quality, b.roll),
    )
}

pub fn worn_out(cat: &Catalog, e: &Equipped) -> ItemOut {
    item_out(
        cat,
        e.slot,
        e.item_id,
        1,
        e.durability,
        e.locked,
        (e.plus, e.element, e.quality, e.roll),
    )
}

#[derive(Serialize)]
pub struct StatsOut {
    pub potentials: [u32; 4],
    pub potential_names: [&'static str; 4],
    pub alloc: [u16; 4],
    pub attack: u32,
    pub defense: u32,
    pub accuracy: u32,
    pub evasion: u32,
    pub crit: u32,
    pub max_hp: u32,
}

#[derive(Serialize)]
pub struct SkillOut {
    pub id: u32,
    pub name: String,
    pub level: u8,
}

#[derive(Serialize)]
pub struct QuestOut {
    pub id: u32,
    pub name: String,
    pub step: u8,
    pub steps: usize,
    pub step_text: String,
    pub progress: u32,
    pub need: u32,
    pub done: bool,
}

#[derive(Serialize)]
pub struct DailyOut {
    pub day: Option<String>,
    pub taken: u8,
    pub quest: Option<serde_json::Value>,
}

#[derive(Serialize)]
pub struct WelfareOut {
    pub month: u32,
    pub days_checked: u32,
    pub month_claimed: Vec<u32>,
    pub level_claimed: Vec<u32>,
    pub online_day: Option<String>,
    pub online_secs: u32,
    pub online_claimed: Vec<u32>,
}

#[derive(Serialize)]
pub struct AccountOut {
    pub username: String,
    pub full_name: String,
    pub birth_date: String,
    pub phone: String,
    pub locked_until: Option<u64>,
    pub lock_reason: Option<String>,
    pub locked: bool,
}

pub fn account_out(a: &Account, now: u64) -> AccountOut {
    AccountOut {
        username: a.username.clone(),
        full_name: a.full_name.clone(),
        birth_date: a.birth_date.clone(),
        phone: mask_phone(&a.phone),
        locked_until: a.locked_until,
        lock_reason: a.lock_reason.clone(),
        locked: a.locked_at(now),
    }
}

#[derive(Serialize)]
pub struct CharacterOut {
    pub id: i64,
    pub name: String,
    pub element: u8,
    pub element_name: &'static str,
    pub level: u16,
    pub exp: u64,
    pub exp_to_next: u64,
    pub hp: u32,
    pub xu: u64,
    pub xu_khoa: u64,
    pub luong: u64,
    pub map: u16,
    pub map_name: String,
    pub x: u16,
    pub y: u16,
    pub points: u32,
    pub skill_points: u32,
    pub exp_x2_until: u64,
}

#[derive(Serialize)]
pub struct PlayerOut {
    pub character: CharacterOut,
    pub online: bool,
    /// Vị trí đang đứng khi online (chưa lưu database).
    pub live: Option<super::view::MapPlayer>,
    pub stats: StatsOut,
    pub bag: Vec<ItemOut>,
    pub equipment: Vec<ItemOut>,
    pub skills: Vec<SkillOut>,
    pub quests: Vec<QuestOut>,
    pub daily: DailyOut,
    pub welfare: WelfareOut,
    pub unread_mail: usize,
    pub account: AccountOut,
}

fn date(d: Option<game_core::rules::Date>) -> Option<String> {
    d.map(|d| format!("{:04}-{:02}-{:02}", d.year, d.month, d.day))
}

pub fn player_out(cat: &Catalog, a: &Account, p: &Player, now: u64) -> PlayerOut {
    let c = &p.character;
    let s = game_core::stats::of(cat, p);
    PlayerOut {
        character: CharacterOut {
            id: c.id,
            name: c.name.clone(),
            element: c.element,
            element_name: element_name(c.element),
            level: c.level,
            exp: c.exp,
            exp_to_next: cat.exp_to_next(c.level),
            hp: c.hp,
            xu: c.xu,
            xu_khoa: c.xu_khoa,
            luong: c.luong,
            map: c.map,
            map_name: cat.map_name(c.map),
            x: c.x,
            y: c.y,
            points: c.points,
            skill_points: c.skill_points,
            exp_x2_until: c.exp_x2_until,
        },
        online: false,
        live: None,
        stats: StatsOut {
            potentials: s.potentials,
            potential_names: game_core::model::STATS,
            alloc: c.alloc,
            attack: s.attack,
            defense: s.defense,
            accuracy: s.accuracy,
            evasion: s.evasion,
            crit: s.crit,
            max_hp: s.max_hp,
        },
        bag: p.bag.iter().map(|b| bag_out(cat, b)).collect(),
        equipment: p.equipment.iter().map(|e| worn_out(cat, e)).collect(),
        skills: p
            .skills
            .iter()
            .map(|k| SkillOut {
                id: k.skill_id,
                name: cat
                    .skill(k.skill_id)
                    .map_or_else(|| format!("Kỹ năng #{}", k.skill_id), |d| d.name.clone()),
                level: k.level,
            })
            .collect(),
        quests: p
            .quests
            .iter()
            .map(|q| {
                let def = cat.quest(q.quest_id);
                let step = def.and_then(|d| d.steps.get(q.step as usize));
                QuestOut {
                    id: q.quest_id,
                    name: def.map_or_else(|| format!("Nhiệm vụ #{}", q.quest_id), |d| d.name.clone()),
                    step: q.step,
                    steps: def.map_or(0, |d| d.steps.len()),
                    step_text: step.map_or_else(String::new, |s| s.text().to_string()),
                    progress: q.progress,
                    need: step.map_or(0, |s| s.need()),
                    done: q.done,
                }
            })
            .collect(),
        daily: DailyOut {
            day: date(p.daily.day),
            taken: p.daily.taken,
            quest: p.daily.quest.map(|q| {
                serde_json::json!({
                    "quest_id": q.quest_id, "level": q.level, "progress": q.progress, "target": q.target,
                })
            }),
        },
        welfare: WelfareOut {
            month: p.welfare.month,
            days_checked: p.welfare.days.count_ones(),
            month_claimed: p.welfare.month_claimed.clone(),
            level_claimed: p.welfare.level_claimed.clone(),
            online_day: date(p.welfare.online_day),
            online_secs: p.welfare.online_secs,
            online_claimed: p.welfare.online_claimed.clone(),
        },
        unread_mail: 0,
        account: account_out(a, now),
    }
}

pub(crate) async fn player(
    State(a): State<Admin>,
    PathArg(id): PathArg<i64>,
) -> ApiResult<PlayerOut> {
    let Some((acc, p)) = a.shared.store.player(id).await? else {
        return Err(ApiError::not_found(format!("Không có nhân vật {id}")));
    };
    let mut out = player_out(&a.shared.catalog, &acc, &p, a.now());
    out.online = a.shared.presence.is_online(id);
    out.live = a
        .shared
        .presence
        .everyone()
        .into_iter()
        .find(|x| x.id == id)
        .map(|x| MapPlayer {
            id: x.id,
            name: x.name,
            level: x.level,
            x: x.x,
            y: x.y,
            battle: x.battle,
        });
    let mails = a.shared.store.mails(id, game_core::mail::LIST_MAX).await?;
    out.unread_mail = mails.iter().filter(|m| !m.read).count();
    Ok(Json(out))
}

#[derive(Serialize)]
pub struct StuckRow {
    pub quest_id: u32,
    pub name: String,
    pub step: u8,
    pub step_text: String,
    pub players: u32,
}

pub(crate) async fn stuck(State(a): State<Admin>) -> ApiResult<Vec<StuckRow>> {
    let cat = &a.shared.catalog;
    let rows = a.shared.store.quest_steps().await?;
    Ok(Json(
        rows.into_iter()
            .map(|r| {
                let def = cat.quest(r.quest_id);
                let text = def.and_then(|d| d.steps.get(r.step as usize)).map_or_else(
                    || {
                        if def.is_some_and(|d| d.steps.len() == r.step as usize) {
                            "Xong các bước, chờ nhận thưởng".to_string()
                        } else {
                            String::new()
                        }
                    },
                    |s| s.text().to_string(),
                );
                StuckRow {
                    quest_id: r.quest_id,
                    name: def
                        .map_or_else(|| format!("Nhiệm vụ #{}", r.quest_id), |d| d.name.clone()),
                    step: r.step,
                    step_text: text,
                    players: r.players,
                }
            })
            .collect(),
    ))
}

#[derive(Deserialize)]
pub(crate) struct AuditQ {
    before: Option<u64>,
    limit: Option<usize>,
}

#[derive(Serialize)]
pub struct AuditOut {
    pub id: u64,
    pub at: u64,
    pub actor: String,
    pub action: String,
    pub target: Option<String>,
    pub request: serde_json::Value,
    pub result: Option<serde_json::Value>,
    pub ok: bool,
}

pub(crate) async fn audit(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<AuditQ>,
) -> ApiResult<Vec<AuditOut>> {
    let limit = q.limit.unwrap_or(50).clamp(1, game_storage::AUDIT_MAX);
    let rows = a.shared.store.audit_list(q.before, limit).await?;
    let parse = |s: &str| serde_json::from_str(s).unwrap_or(serde_json::Value::String(s.into()));
    Ok(Json(
        rows.into_iter()
            .map(|e| AuditOut {
                id: e.id,
                at: e.at,
                actor: e.actor,
                action: e.action,
                target: e.target,
                request: parse(&e.request),
                result: e.result.as_deref().map(parse),
                ok: e.ok,
            })
            .collect(),
    ))
}

#[derive(Deserialize)]
pub(crate) struct ItemsQ {
    #[serde(default)]
    q: String,
}

#[derive(Serialize)]
pub struct ItemDefOut {
    pub id: u32,
    pub name: String,
    pub kind: &'static str,
    pub stack: u16,
    pub level: u16,
    pub rollable: bool,
}

pub fn item_kind(cat: &Catalog, id: u32) -> &'static str {
    let Some(d) = cat.item(id) else { return "" };
    if d.equip.is_some() {
        "Trang bị"
    } else if d.stone > 0 {
        "Đá"
    } else if d.charm > 0 {
        "Bùa"
    } else if d.use_effect.is_some() {
        "Dùng được"
    } else {
        "Khác"
    }
}

/// Tối đa 50 món theo mã hay tên (không phân biệt hoa thường, có chứa).
pub(crate) async fn items(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<ItemsQ>,
) -> Json<Vec<ItemDefOut>> {
    let cat = &a.shared.catalog;
    let needle = q.q.trim().to_lowercase();
    let id: Option<u32> = needle.parse().ok();
    Json(
        cat.items
            .iter()
            .filter(|i| {
                needle.is_empty() || Some(i.id) == id || i.name.to_lowercase().contains(&needle)
            })
            .take(50)
            .map(|i| ItemDefOut {
                id: i.id,
                name: i.name.clone(),
                kind: item_kind(cat, i.id),
                stack: i.stack.max(1),
                level: i.equip.as_ref().map_or(0, |e| e.level),
                rollable: gear::rollable(cat, i.id),
            })
            .collect(),
    )
}

#[derive(Serialize)]
pub struct MobOut {
    pub id: u32,
    pub name: String,
    pub level: u16,
    pub element: u8,
    pub hp: u32,
    pub boss: bool,
}

pub(crate) async fn mobs(State(a): State<Admin>) -> Json<Vec<MobOut>> {
    Json(
        a.shared
            .catalog
            .mobs
            .iter()
            .map(|m| MobOut {
                id: m.id,
                name: m.name.clone(),
                level: m.level,
                element: m.element,
                hp: m.hp,
                boss: m.boss,
            })
            .collect(),
    )
}

#[derive(Deserialize)]
pub(crate) struct PageQ {
    page: Option<u32>,
}

#[derive(Serialize)]
pub struct ListingOut {
    pub id: u64,
    pub item: ItemOut,
    pub price: u64,
    pub seller_id: i64,
    pub seller: String,
    pub listed_at: u64,
    pub expires_at: u64,
    pub expired: bool,
}

pub fn listing_out(cat: &Catalog, l: &Listing, now: u64) -> ListingOut {
    let i = &l.item;
    ListingOut {
        id: l.id,
        item: item_out(
            cat,
            0,
            i.item_id,
            i.qty,
            i.durability,
            i.locked,
            (i.plus, i.element, i.quality, i.roll),
        ),
        price: l.price,
        seller_id: l.seller_id,
        seller: l.seller.clone(),
        listed_at: l.listed_at,
        expires_at: l.expires_at,
        expired: l.expired(now),
    }
}

pub(crate) async fn market(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<PageQ>,
) -> ApiResult<Paged<ListingOut>> {
    let page = q.page.unwrap_or(1).max(1);
    let r = a.shared.store.market_all(page).await?;
    let now = a.now();
    Ok(Json(Paged {
        rows: r
            .rows
            .iter()
            .map(|l| listing_out(&a.shared.catalog, l, now))
            .collect(),
        total: r.total,
        page,
        page_size: game_storage::MARKET_PAGE,
    }))
}
