//! API xem (`docs/rules/admin.md#api-xem`): tổng quan, bản đồ, người chơi, nhiệm vụ kẹt, lịch sử, vật phẩm, Chợ trời.

use axum::extract::State;
use axum::Json;
use game_core::common::text::fold;
use serde::{Deserialize, Serialize};
use utoipa::{IntoParams, ToSchema};

use game_core::admin::{AdminError, AdminText};
use game_core::data::Catalog;
use game_core::device::Platform;
use game_core::gear;
use game_core::market::Listing;
use game_core::model::{Account, BagItem, Equipped, Gems, Player, Term};
use game_core::wallet::Currency;
use game_protocol::PROTOCOL_VERSION;
use game_storage::{
    AmountRange, AuditFilter, CharacterScope, ListingFilter, ListingSort, PlayerFilter, PlayerSort,
};

use super::api::{ApiErrorBody, ApiResponse, Page, PageQ};
use super::error::{ApiError, ApiResult, PathArg, QueryArg};
use super::Admin;

/// Email: giữ 2 ký tự đầu và đuôi `@…` ("ng*********@gmail.com"). Tài khoản tạo trước khi đăng ký bằng email
/// (cột còn số điện thoại): giữ 3 ký tự cuối như trước.
pub fn mask_email(email: &str) -> String {
    let chars: Vec<char> = email.chars().collect();
    match email.find('@') {
        Some(at) => {
            let local = email[..at].chars().count();
            let keep = local.min(2);
            chars[..keep].iter().collect::<String>() + &"*".repeat(local - keep) + &email[at..]
        }
        None => {
            let keep = chars.len().min(3);
            let hidden = chars.len() - keep;
            "*".repeat(hidden) + &chars[hidden..].iter().collect::<String>()
        }
    }
}

/// Tên hệ trong world.toml; món không hệ là chuỗi rỗng.
fn element_name(cat: &Catalog, e: u8) -> String {
    cat.element_name(e).unwrap_or_default().to_string()
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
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
    /// Lần đăng nhập quản trị còn sống (mọi tài khoản).
    pub sessions: u64,
    pub now: u64,
}

/// Số người online, thời gian chạy, kiểu lưu, số dữ liệu đã nạp.
#[utoipa::path(get, path = "/dashboard/overview", tag = "Tổng quan",
    responses((status = 200, body = ApiResponse<Status>)))]
pub(crate) async fn overview(State(a): State<Admin>) -> Json<Status> {
    let cat = &a.shared.cat();
    let sessions = match a.shared.store.admin_refresh_sessions(a.now()).await {
        Ok(v) => v.iter().map(|(_, n)| n).sum(),
        Err(_) => 0,
    };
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
        sessions,
        now: a.now(),
    })
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct MapPlayer {
    pub id: i64,
    pub name: String,
    pub level: u16,
    pub x: u16,
    pub y: u16,
    pub battle: bool,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct MapRow {
    pub id: u16,
    pub name: String,
    pub width: u16,
    pub height: u16,
    pub players: Vec<MapPlayer>,
}

/// Mọi bản đồ và người đang ở đó (vị trí sống, chưa lưu database).
#[utoipa::path(get, path = "/maps", tag = "Tổng quan",
    responses((status = 200, body = ApiResponse<Vec<MapRow>>)))]
pub(crate) async fn maps(State(a): State<Admin>) -> Json<Vec<MapRow>> {
    let everyone = a.shared.presence.everyone();
    let rows = a
        .shared
        .cat()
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

#[derive(Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
#[serde(rename_all = "camelCase")]
pub(crate) struct SearchQ {
    /// Tiền tố tên đăng nhập hay tên nhân vật, không phân biệt hoa thường (tối đa 50 ký tự); bỏ trống là mọi người. Một
    /// ID trong game (100000000 + mã, docs/rules/characters.md#id-nhân-vật) thì tìm đúng nhân vật đó.
    #[serde(default)]
    q: String,
    /// Cấp từ.
    min_level: Option<u16>,
    /// Cấp tới.
    max_level: Option<u16>,
    /// Mã bản đồ đang lưu.
    map: Option<u16>,
    /// `true` chỉ người đang online, `false` chỉ người offline.
    online: Option<bool>,
    /// Hệ: 1 Hỏa, 2 Lôi, 4 Thủy.
    element: Option<u8>,
    /// Xu (không khoá) từ, tới.
    min_xu: Option<u64>,
    max_xu: Option<u64>,
    /// Kim từ, tới.
    min_kim: Option<u64>,
    max_kim: Option<u64>,
    /// Thanh vàng từ, tới.
    min_gold_bar: Option<u64>,
    max_gold_bar: Option<u64>,
    /// `true` chỉ tài khoản đang bị khoá, `false` chỉ tài khoản không khoá.
    locked: Option<bool>,
    /// `true` chỉ tài khoản đánh dấu clone, `false` chỉ tài khoản không clone.
    clone: Option<bool>,
    /// `any` có sứ quân, `none` không ở sứ quân nào, hay mã một sứ quân.
    clan: Option<String>,
    /// Nền tảng trong báo cáo thiết bị mới nhất: `unknown` (chưa có báo cáo), `android`, `ios`, `windows`, `macos`, `linux`.
    platform: Option<String>,
    /// Tài khoản từng đăng nhập thành công từ IP này (đúng cả chuỗi).
    ip: Option<String>,
    /// `with` (mặc định) chỉ tài khoản đã tạo nhân vật, `without` chỉ tài khoản chưa tạo nhân vật, `any` cả hai. Lọc
    /// theo cấp, bản đồ, hệ, tiền, online, sứ quân thì tài khoản chưa có nhân vật không khớp.
    character: Option<String>,
    /// `id` (mặc định), `level`/`xu`/`kim`/`goldBar` (lớn trước), thêm `-` phía trước là nhỏ trước.
    sort: Option<String>,
    /// Số dòng tối đa (mặc định 20, tối đa 100).
    limit: Option<usize>,
    /// Bỏ chừng này dòng đầu (mặc định 0).
    offset: Option<usize>,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct PlayerRow {
    /// Mã nhân vật; `null`: tài khoản chưa tạo nhân vật (chỉ có khi `character` là `without` hay `any`), lúc đó tên
    /// trống, cấp, bản đồ, hệ, tiền là 0.
    pub id: Option<i64>,
    /// ID người chơi thấy trong game (Bản thân, Cài đặt) = 100000000 + mã (docs/rules/characters.md#id-nhân-vật).
    #[schema(example = 100005131)]
    pub game_id: Option<u64>,
    pub name: String,
    pub level: u16,
    pub map: u16,
    pub map_name: String,
    pub username: String,
    pub online: bool,
    pub element: u8,
    pub xu: u64,
    pub kim: u64,
    pub gold_bar: u64,
    /// Tài khoản đang bị khoá.
    pub locked: bool,
    /// Tài khoản đánh dấu clone.
    pub clone: bool,
    /// Sứ quân đang ở (mã, tên).
    pub clan_id: Option<u32>,
    pub clan_name: Option<String>,
    /// Nền tảng trong báo cáo thiết bị mới nhất (`unknown` khi chưa có), như `GET /players/{id}/device`.
    pub platform: &'static str,
}

/// Lọc theo tập nhân vật: `(ids, exclude)` là chỉ các nhân vật này hay trừ các nhân vật này; gộp hai tập thành một.
pub(crate) fn narrow(cur: Option<(Vec<i64>, bool)>, next: (Vec<i64>, bool)) -> (Vec<i64>, bool) {
    use std::collections::HashSet;
    let Some((a, a_out)) = cur else { return next };
    let (b, b_out) = next;
    let (sa, sb): (HashSet<i64>, HashSet<i64>) =
        (a.iter().copied().collect(), b.iter().copied().collect());
    match (a_out, b_out) {
        (false, false) => (a.into_iter().filter(|x| sb.contains(x)).collect(), false),
        (false, true) => (a.into_iter().filter(|x| !sb.contains(x)).collect(), false),
        (true, false) => (b.into_iter().filter(|x| !sa.contains(x)).collect(), false),
        (true, true) => (sa.union(&sb).copied().collect(), true),
    }
}

fn amount(min: Option<u64>, max: Option<u64>, field: &str) -> Result<AmountRange, ApiError> {
    if let (Some(lo), Some(hi)) = (min, max) {
        if lo > hi {
            return Err(ApiError::invalid(AdminError::AmountOrder {
                field: field.to_string(),
            }));
        }
    }
    Ok(AmountRange { min, max })
}

fn bad_filter(field: &str, value: impl ToString, options: &str) -> ApiError {
    ApiError::invalid(AdminError::BadFilter {
        field: field.to_string(),
        value: value.to_string(),
        options: options.to_string(),
    })
}

/// Tìm người chơi, theo mã nhân vật.
#[utoipa::path(get, path = "/players", tag = "Người chơi", params(SearchQ),
    responses((status = 200, body = ApiResponse<Page<PlayerRow>>)))]
pub(crate) async fn players(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<SearchQ>,
) -> ApiResult<Page<PlayerRow>> {
    if q.q.chars().count() > 50 {
        return Err(ApiError::invalid(AdminError::SearchTooLong { max: 50 }));
    }
    let pq = PageQ {
        limit: q.limit,
        offset: q.offset,
    };
    let (limit, offset) = (pq.limit(game_storage::LIST_MAX), pq.offset());
    if let (Some(lo), Some(hi)) = (q.min_level, q.max_level) {
        if lo > hi {
            return Err(ApiError::invalid(AdminError::LevelOrder));
        }
    }
    let sort = match q.sort.as_deref().unwrap_or("id") {
        "id" => PlayerSort::Id,
        "level" => PlayerSort::LevelDesc,
        "-level" => PlayerSort::LevelAsc,
        "xu" => PlayerSort::XuDesc,
        "-xu" => PlayerSort::XuAsc,
        "kim" => PlayerSort::KimDesc,
        "-kim" => PlayerSort::KimAsc,
        "goldBar" => PlayerSort::GoldBarDesc,
        "-goldBar" => PlayerSort::GoldBarAsc,
        s => {
            return Err(ApiError::invalid(AdminError::BadSort {
                sort: s.to_string(),
                options: "id, level, -level, xu, -xu, kim, -kim, goldBar, -goldBar".into(),
            }))
        }
    };
    let characters = match q.character.as_deref().map(str::trim).unwrap_or("with") {
        "" | "with" => CharacterScope::With,
        "without" => CharacterScope::Without,
        "any" => CharacterScope::Any,
        v => return Err(bad_filter("character", v, "with, without, any")),
    };
    if let Some(e) = q.element.filter(|e| ![1, 2, 4].contains(e)) {
        return Err(bad_filter("element", e, "1, 2, 4"));
    }
    let platform = match q
        .platform
        .as_deref()
        .map(str::trim)
        .filter(|s| !s.is_empty())
    {
        None => None,
        Some(v) => Some(Platform::all().find(|p| p.code() == v).ok_or_else(|| {
            let options: Vec<_> = Platform::all().map(Platform::code).collect();
            bad_filter("platform", v, &options.join(", "))
        })?),
    };
    let ip = q.ip.as_deref().map(str::trim).filter(|s| !s.is_empty());
    if ip.is_some_and(|s| s.chars().count() > super::logs::SEARCH_MAX) {
        return Err(ApiError::invalid(AdminError::FieldTooLong {
            field: "ip".into(),
            max: super::logs::SEARCH_MAX as u64,
        }));
    }
    let clans = game_server::admin_support::clan_list(&a.shared).await;
    let clan_of: std::collections::HashMap<i64, (u32, &str)> = clans
        .iter()
        .flat_map(|c| {
            c.members
                .iter()
                .map(move |m| (m.id, (c.id, c.name.as_str())))
        })
        .collect();
    let mut ids = q.online.map(|on| (a.shared.presence.online_ids(), !on));
    // Ô tìm là một ID trong game (người chơi đọc ở Bản thân hay Cài đặt): tìm đúng nhân vật đó thay vì tiền tố tên.
    let by_code =
        q.q.trim()
            .parse::<u64>()
            .ok()
            .and_then(game_core::characters::id_from_code);
    if let Some(id) = by_code {
        ids = Some(narrow(ids, (vec![id], false)));
    }
    if let Some(c) = q.clan.as_deref().map(str::trim).filter(|s| !s.is_empty()) {
        let set = match c {
            "any" => (clan_of.keys().copied().collect(), false),
            "none" => (clan_of.keys().copied().collect(), true),
            id => {
                let id: u32 = id
                    .parse()
                    .map_err(|_| bad_filter("clan", id, "any, none, mã sứ quân"))?;
                let members = clans
                    .iter()
                    .find(|c| c.id == id)
                    .map(|c| c.members.iter().map(|m| m.id).collect())
                    .unwrap_or_default();
                (members, false)
            }
        };
        ids = Some(narrow(ids, set));
    }
    let now = game_core::common::time::now_ms();
    let filter = PlayerFilter {
        characters,
        query: if by_code.is_some() {
            String::new()
        } else {
            q.q.clone()
        },
        min_level: q.min_level,
        max_level: q.max_level,
        map: q.map,
        element: q.element,
        xu: amount(q.min_xu, q.max_xu, "xu")?,
        kim: amount(q.min_kim, q.max_kim, "kim")?,
        gold_bar: amount(q.min_gold_bar, q.max_gold_bar, "goldBar")?,
        platform: platform.map(Platform::id),
        ip: ip.map(str::to_string),
        locked: q.locked,
        clone: q.clone,
        now,
        exclude: ids.as_ref().is_some_and(|(_, out)| *out),
        ids: ids.map(|(v, _)| v),
        sort,
    };
    let r = a.shared.store.search(&filter, limit, offset).await?;
    let cat = &a.shared.cat();
    Ok(Json(Page {
        items: r
            .rows
            .into_iter()
            .map(|s| PlayerRow {
                online: s
                    .character_id
                    .is_some_and(|id| a.shared.presence.is_online(id)),
                id: s.character_id,
                game_id: s.character_id.map(game_core::characters::code),
                map_name: if s.character_id.is_some() {
                    cat.map_name(s.map)
                } else {
                    String::new()
                },
                name: s.name,
                level: s.level,
                map: s.map,
                username: s.username,
                element: s.element,
                xu: s.xu,
                kim: s.kim,
                gold_bar: s.gold_bar,
                locked: s.locked_until.is_some_and(|t| now < t),
                clone: s.clone,
                clan_id: s.character_id.and_then(|id| clan_of.get(&id)).map(|c| c.0),
                clan_name: s
                    .character_id
                    .and_then(|id| clan_of.get(&id))
                    .map(|c| c.1.to_string()),
                platform: Platform::from_id(s.platform).code(),
            })
            .collect(),
        total: r.total,
        limit,
        offset,
    }))
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct LineOut {
    pub stat: String,
    pub base: u32,
    pub plus: u32,
    /// Dòng tính bằng % (`Stat::percent`): admin hiện "Sinh lực 3%" cho khỏi lẫn với Sinh lực cộng thẳng.
    pub pct: bool,
    /// Dòng thêm của Khai Linh (thú cưng, `smith::spirit_lines`), không phải dòng mặc định của loài.
    pub spirit: bool,
    /// Phần bảo thạch khảm và % sao thêm vào dòng (`gear::item_lines`); tổng = base + plus + gem.
    pub gem: u32,
}

/// Một lỗ đã khảm của món (docs/rules/smith.md#bảo-thạch).
#[derive(Debug, Clone, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct GemOut {
    /// Lỗ, từ 0.
    pub hole: u8,
    /// Loại đá 1–10 (mã vật phẩm = 900 + loại − 1).
    pub kind: u8,
    /// Tên viên đá (tên vật phẩm).
    pub kind_name: String,
    pub level: u8,
    /// Tên chỉ số viên đá cộng.
    pub stat: String,
    /// Số cộng thẳng của viên đá (chưa nhân % sao).
    pub value: u32,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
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
    pub element_name: String,
    pub quality: u8,
    pub quality_name: String,
    pub roll: u64,
    pub lines: Vec<LineOut>,
    /// Loại món như `GET /items` (`kind`): trang bị, đá, bùa, dùng được, khác.
    pub kind: String,
    /// Ô mặc của trang bị (`EquipSlot::index`: 0 vũ khí … 6 thú cưng, 7 cánh, 8 cải trang); `None` với món không phải trang bị.
    pub equip_slot: Option<u8>,
    /// Cấp cần để mặc; 0 với món không phải trang bị.
    pub level: u16,
    /// Trang bị chỉ cho nam (0) hay nữ (1); `None` là cả hai.
    pub gender: Option<u8>,
    /// Số lần Khai Linh của thú cưng (theo mã bốc, docs/rules/smith.md#linh-thú); `None` với món khác.
    pub spirit_level: Option<u8>,
    /// Hạn dùng (cải trang): 0 vĩnh viễn, −1 đã hết hạn, 1–65535 số ngày chưa bắt đầu đếm, lớn hơn là ms Unix hết hạn.
    pub term: i64,
    /// Trang bị cùng hệ với nhân vật (thưởng đúng hệ khi mặc, `gear::bonus`). Chỉ có ở túi và đồ đang mặc của một
    /// nhân vật; thư, Chợ trời luôn `false`.
    pub element_match: bool,
    /// % thưởng đúng hệ theo phẩm chất (`gear::element_match_percent`); 0 khi `element_match` là `false`.
    pub match_percent: u32,
    /// Món đang mặc thuộc bộ cùng hệ đang chạy (`gear::active_set`); món trong túi luôn `false`.
    pub set_active: bool,
    /// Số lỗ đã đục (0–6).
    pub holes: u8,
    /// Số sao (0–10); mỗi sao cộng % chỉ số theo `[smith.gem]`.
    pub stars: u8,
    /// Các lỗ đã khảm (lỗ trống không có trong danh sách).
    pub gems: Vec<GemOut>,
}

pub(crate) fn item_out(
    cat: &Catalog,
    slot: u8,
    item_id: u32,
    qty: u16,
    durability: u32,
    (locked, term): (bool, Term),
    (plus, element, quality, roll, gems): (u8, u8, u8, u64, Gems),
) -> ItemOut {
    let equip = cat.item(item_id).and_then(|d| d.equip.as_ref());
    let pet = game_core::smith::is_pet(cat, item_id);
    let lines = gear::item_lines(cat, item_id, roll, quality, plus, &gems);
    // Dòng Khai Linh nằm cuối danh sách của thú (`gear::lines`); thú không khảm được nên không có dòng đá nào chen sau.
    let spirit_from = if pet {
        lines.len() - game_core::smith::spirit_lines(cat, item_id, gear::roll_seed(roll)).len()
    } else {
        lines.len()
    };
    ItemOut {
        slot,
        item_id,
        name: item_name(cat, item_id),
        qty,
        durability,
        max_durability: cat.max_durability(item_id),
        locked,
        plus,
        element,
        element_name: element_name(cat, element),
        quality,
        quality_name: game_i18n::quality_name(game_i18n::DEFAULT_LOCALE, quality),
        roll,
        lines: lines
            .into_iter()
            .enumerate()
            .map(|(i, l)| LineOut {
                stat: game_i18n::vi(&l.stat),
                base: l.base,
                plus: l.plus,
                pct: l.stat.percent(),
                spirit: i >= spirit_from,
                gem: l.gem,
            })
            .collect(),
        kind: item_kind(cat, item_id),
        equip_slot: equip.map(|e| e.slot.index()),
        level: equip.map_or(0, |e| e.level),
        gender: equip.and_then(|e| e.gender),
        spirit_level: pet.then(|| game_core::smith::spirit_level(gear::roll_seed(roll))),
        term: term.code(),
        element_match: false,
        match_percent: 0,
        set_active: false,
        holes: gems.holes,
        stars: gems.stars,
        gems: gems_out(cat, &gems),
    }
}

pub(crate) fn gems_out(cat: &Catalog, gems: &Gems) -> Vec<GemOut> {
    let rules = cat.smith.gem();
    gems.filled()
        .filter_map(|(h, kind, level)| {
            let k = game_core::smith::GemKind::from_id(kind)?;
            Some(GemOut {
                hole: h as u8,
                kind,
                kind_name: item_name(cat, rules.item_of(k)),
                level,
                stat: game_i18n::vi(&k.stat()),
                value: rules.stat_of(k, level),
            })
        })
        .collect()
}

/// Thưởng hệ của một món so với nhân vật `p` (như gói GearBonus): đúng hệ nhân vật, và với món đang mặc, có trong bộ
/// cùng hệ đang chạy.
pub(crate) fn with_bonus(cat: &Catalog, p: &Player, worn: bool, mut it: ItemOut) -> ItemOut {
    if it.equip_slot.is_none() || it.element == 0 {
        return it;
    }
    it.element_match = it.element == p.character.element;
    // Thưởng đúng hệ theo `element_match_percent` (Quý, Sử Thi), như `gear::bonus` của game; bộ cùng hệ mới cần `active_quality`.
    if it.element_match {
        it.match_percent = gear::element_match_percent(cat, it.quality);
    }
    it.set_active = worn
        && gear::activates(cat, it.quality)
        && gear::active_set(cat, p)
            .is_some_and(|(el, t)| el == it.element && it.quality >= t.min_quality);
    it
}

pub fn bag_out(cat: &Catalog, b: &BagItem) -> ItemOut {
    item_out(
        cat,
        b.slot,
        b.item_id,
        b.qty,
        b.durability,
        (b.locked, b.term),
        (b.plus, b.element, b.quality, b.roll, b.gems),
    )
}

pub fn worn_out(cat: &Catalog, e: &Equipped) -> ItemOut {
    item_out(
        cat,
        e.slot,
        e.item_id,
        1,
        e.durability,
        (e.locked, e.term),
        (e.plus, e.element, e.quality, e.roll, e.gems),
    )
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct StatsOut {
    pub potentials: [u32; 4],
    pub potential_names: [String; 4],
    pub alloc: [u16; 4],
    pub attack: u32,
    pub defense: u32,
    pub accuracy: u32,
    pub evasion: u32,
    pub crit: u32,
    pub max_hp: u32,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct SkillOut {
    pub id: u32,
    pub name: String,
    pub level: u8,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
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

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct DailyQuestOut {
    pub quest_id: u32,
    pub level: u16,
    pub progress: u32,
    pub target: u32,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct DailyOut {
    /// `yyyy-mm-dd`.
    pub day: Option<String>,
    pub taken: u8,
    pub quest: Option<DailyQuestOut>,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct WelfareOut {
    pub month: u32,
    pub days_checked: u32,
    pub month_claimed: Vec<u32>,
    pub level_claimed: Vec<u32>,
    pub online_day: Option<String>,
    pub online_secs: u32,
    pub online_claimed: Vec<u32>,
}

#[derive(Serialize, ToSchema)]
// Trùng tên với `accounts::AccountOut` (tài khoản quản trị): tài liệu API cần hai tên khác nhau.
#[schema(as = PlayerAccountOut)]
#[serde(rename_all = "camelCase")]
pub struct AccountOut {
    pub username: String,
    pub full_name: String,
    pub birth_date: String,
    /// Che (`mask_email`); email đầy đủ ở `GET /accounts/{username}/email-verify` (quyền Lệnh).
    pub email: String,
    /// Lúc xác minh Gmail (ms Unix); `null`: chưa.
    pub email_verified_at: Option<u64>,
    pub locked_until: Option<u64>,
    pub lock_reason: Option<String>,
    pub locked: bool,
    /// Quản trị đánh dấu là nick clone (`PUT /accounts/{username}/clone`).
    pub clone: bool,
}

pub fn account_out(a: &Account, now: u64) -> AccountOut {
    AccountOut {
        username: a.username.clone(),
        full_name: a.full_name.clone(),
        birth_date: a.birth_date.clone(),
        email: mask_email(&a.email),
        email_verified_at: a.email_verified_at,
        locked_until: a.locked_until,
        lock_reason: a.lock_reason.clone(),
        locked: a.locked_at(now),
        clone: a.clone,
    }
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct CharacterOut {
    pub id: i64,
    /// ID người chơi thấy trong game = 100000000 + mã (docs/rules/characters.md#id-nhân-vật).
    #[schema(example = 100005131)]
    pub game_id: u64,
    pub name: String,
    pub element: u8,
    pub element_name: String,
    pub level: u16,
    pub exp: u64,
    pub exp_to_next: u64,
    pub hp: u32,
    pub xu: u64,
    pub kim: u64,
    pub map: u16,
    pub map_name: String,
    pub x: u16,
    pub y: u16,
    pub points: u32,
    pub skill_points: u32,
    pub exp_x2_until: u64,
    /// Ẩn Binh Phù: không nhận EXP khi đánh tới lúc này (ms Unix), 0 là không khoá.
    pub exp_lock_until: u64,
    /// Danh vọng (docs/rules/arena.md#danh-vọng).
    pub fame: u32,
    /// Danh hiệu đang đeo (mã vật phẩm, 0 = không đeo) và tên; còn tác dụng khi `titleUntil` > giờ máy chủ.
    pub title: u32,
    pub title_name: String,
    /// ms Unix.
    pub title_until: u64,
    /// Điểm thanh vàng đang có (docs/rules/gold-bar.md); chỉ đọc.
    pub gold_bar: u64,
    /// Sổ danh hiệu (docs/rules/arena.md#danh-hiệu): mọi dòng đang lưu theo mã, kể cả dòng đã hết hạn mà server chưa bỏ.
    pub titles: Vec<TitleOut>,
    /// Giờ máy chủ lúc trả lời, ms Unix: trang quản trị tính hạn còn lại theo giờ này.
    pub now: u64,
}

/// Một danh hiệu trong Sổ danh hiệu của nhân vật.
#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct TitleOut {
    /// Mã vật phẩm danh hiệu.
    pub title: u32,
    pub name: String,
    /// Hạn, ms Unix.
    pub until: u64,
    /// Đang đeo.
    pub worn: bool,
    /// Đã hết hạn lúc `now` (người chơi không còn thấy; server bỏ dòng ở lần đổi sổ kế tiếp).
    pub expired: bool,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct PlayerOut {
    pub character: CharacterOut,
    pub online: bool,
    /// Vị trí đang đứng khi online (chưa lưu database).
    pub live: Option<super::view::MapPlayer>,
    pub stats: StatsOut,
    pub bag: Vec<ItemOut>,
    /// Kho đồ (docs/rules/stash.md); chỉ đọc.
    pub stash: Vec<ItemOut>,
    /// Khoá đồ (docs/rules/pin-lock.md); null khi chưa đặt mã.
    pub pin_lock: Option<PinLockOut>,
    /// Lượt leo Thập Nhị Ải của hôm nay (docs/rules/trials.md); null khi hôm nay chưa leo.
    pub trial: Option<TrialOut>,
    pub equipment: Vec<ItemOut>,
    pub skills: Vec<SkillOut>,
    pub quests: Vec<QuestOut>,
    pub daily: DailyOut,
    pub welfare: WelfareOut,
    pub unread_mail: usize,
    pub account: AccountOut,
    pub leveling: LevelingOut,
    /// Báo cáo thiết bị mới nhất (docs/rules/device.md); null khi client chưa gửi (bản cũ).
    pub device: Option<DeviceOut>,
    /// Mọi máy tài khoản đã đăng nhập trong `devices_days` ngày lịch sử còn giữ, lần cuối mới trước.
    pub devices: Vec<AccountDeviceOut>,
    /// Số ngày lịch sử đăng nhập còn giữ (`GAME_LOG_DAYS`).
    pub devices_days: u64,
}

/// Một máy tài khoản đã đăng nhập (lịch sử đăng nhập; mã máy client gửi trong Hello và DeviceReport, docs/rules/device.md#mã-máy).
#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct AccountDeviceOut {
    /// Mã máy đã băm (32 hex).
    pub id: String,
    #[schema(example = "android")]
    pub platform: &'static str,
    pub platform_name: String,
    /// Tên máy, hệ điều hành của lần mới nhất có tên máy; rỗng: chỉ có dòng cũ không ghi tên máy.
    pub model: String,
    pub os: String,
    /// Số lần vào được (mật khẩu, mã ghi nhớ, đăng ký) và không vào được (sai mật khẩu, mã xác nhận, khoá…) từ máy này.
    pub count: u64,
    pub fails: u64,
    /// Lần đầu, lần cuối thấy máy này đăng nhập tài khoản (ms Unix).
    pub first_at: u64,
    pub last_at: u64,
    /// Số tài khoản khác đã đăng nhập từ máy này trong cùng khoảng.
    pub others: usize,
}

/// Gom kết quả `login_devices` của `user` thành một dòng mỗi máy, lần cuối mới trước.
pub fn account_devices(
    user: &str,
    rows: Vec<game_storage::DeviceAccount>,
) -> Vec<AccountDeviceOut> {
    let mut out: Vec<AccountDeviceOut> = Vec::new();
    let mut others: std::collections::HashMap<String, usize> = std::collections::HashMap::new();
    for r in rows {
        if r.username != user {
            *others.entry(r.device_id).or_default() += 1;
            continue;
        }
        out.push(AccountDeviceOut {
            platform: r.platform.code(),
            platform_name: game_i18n::vi(&r.platform),
            id: r.device_id,
            model: r.model,
            os: r.os,
            count: r.count,
            fails: r.fails,
            first_at: r.first_at,
            last_at: r.last_at,
            others: 0,
        });
    }
    for d in &mut out {
        d.others = others.get(&d.id).copied().unwrap_or(0);
    }
    out.sort_by_key(|d| std::cmp::Reverse(d.last_at));
    out
}

/// Khoá đồ của một nhân vật; không có mã hay băm của mã.
#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct PinLockOut {
    /// Số phút tự khoá sau khi nhập đúng mã (người chơi chọn, hay theo cấu hình); 0: không tự khoá.
    pub auto_minutes: u32,
    /// Đang mở tới lúc này (ms Unix), chỉ trên máy đã nhập mã; từ bây giờ trở về trước là đang khoá. Vô nghĩa khi đang mở mà
    /// không tự khoá (số rất lớn).
    pub open_until: u64,
    /// Số lần nhập sai liền nhau.
    pub fails: u32,
    /// Chưa được nhập mã tới lúc này (ms Unix); từ bây giờ trở về trước là nhập được.
    pub blocked_until: u64,
}

/// Lượt leo Thập Nhị Ải của hôm nay.
#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct TrialOut {
    /// Lúc xuất trận, ms Unix.
    pub started: u64,
    /// Cấp lúc xuất trận.
    pub level: u16,
    pub cleared: usize,
    pub gates: usize,
    /// Vì sao hết lượt: `won`, `lost`, `quit`, `day`, `dropped`; null khi còn đang leo.
    pub end: Option<&'static str>,
}

/// Mã và tên hiển thị của một cờ thiết bị.
#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct DeviceFlagOut {
    #[schema(example = "frida")]
    pub code: &'static str,
    pub name: String,
}

/// Ô "Thiết bị" của trang người chơi: bản DeviceReport mới nhất client gửi (dữ liệu client tự báo, không tin tuyệt đối).
#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct DeviceOut {
    #[schema(example = "android")]
    pub platform: &'static str,
    pub platform_name: String,
    pub app_version: String,
    pub model: String,
    /// Hệ điều hành client báo.
    pub os: String,
    /// Mã máy đã băm (32 hex); rỗng: client không đọc được.
    pub device_id: String,
    /// Cờ thấy; rỗng là không thấy gì trong các cờ đã kiểm.
    pub flags: Vec<DeviceFlagOut>,
    /// Cờ client kiểm được (cờ không có ở đây là chưa biết).
    pub checked: Vec<DeviceFlagOut>,
    pub evidence: Vec<String>,
    /// Lần đầu, lần mới nhất nhận báo cáo (ms Unix), số báo cáo.
    pub first_at: u64,
    pub at: u64,
    pub reports: u32,
}

fn device_flags(bits: u32) -> Vec<DeviceFlagOut> {
    game_core::device::DeviceFlag::of(bits)
        .into_iter()
        .map(|f| DeviceFlagOut {
            code: f.code(),
            name: game_i18n::vi(&f),
        })
        .collect()
}

pub fn device_out(d: game_core::device::DeviceRecord) -> DeviceOut {
    let r = d.report;
    DeviceOut {
        platform: r.platform.code(),
        platform_name: game_i18n::vi(&r.platform),
        app_version: r.app_version,
        model: r.model,
        os: r.os,
        device_id: r.device_id,
        flags: device_flags(r.flags),
        checked: device_flags(r.checked),
        evidence: r.evidence,
        first_at: d.first_at,
        at: d.at,
        reports: d.reports,
    }
}

/// Luật lên cấp để form Sửa xem trước ô "Cộng EXP" (cùng phép tính `characters::gain_exp`).
#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct LevelingOut {
    /// `expToNext[i]` = EXP cần để từ cấp `i + 1` lên cấp sau; dòng cuối là thanh EXP của cấp tối đa.
    pub exp_to_next: Vec<u64>,
    pub points_per_level: u32,
    pub skill_points_per_level: u32,
}

fn leveling_out(cat: &Catalog) -> LevelingOut {
    LevelingOut {
        exp_to_next: (1..=cat.max_level()).map(|l| cat.exp_to_next(l)).collect(),
        points_per_level: cat.character.points_per_level,
        skill_points_per_level: cat.character.skill_points_per_level,
    }
}

fn date(d: Option<game_core::common::Date>) -> Option<String> {
    d.map(|d| format!("{:04}-{:02}-{:02}", d.year, d.month, d.day))
}

pub fn player_out(cat: &Catalog, a: &Account, p: &Player, now: u64) -> PlayerOut {
    let c = &p.character;
    let s = game_core::stats::of(cat, p);
    PlayerOut {
        character: CharacterOut {
            id: c.id,
            game_id: game_core::characters::code(c.id),
            name: c.name.clone(),
            element: c.element,
            element_name: element_name(cat, c.element),
            level: c.level,
            exp: c.exp,
            exp_to_next: cat.exp_to_next(c.level),
            hp: c.hp,
            xu: c.xu,
            kim: c.kim,
            map: c.map,
            map_name: cat.map_name(c.map),
            x: c.x,
            y: c.y,
            points: c.points,
            skill_points: c.skill_points,
            exp_x2_until: c.exp_x2_until,
            exp_lock_until: c.exp_lock_until,
            fame: c.fame,
            title: c.title,
            title_name: if c.title != 0 {
                cat.item_name(c.title)
            } else {
                String::new()
            },
            title_until: c.title_until,
            gold_bar: c.gold_bar,
            titles: game_core::titles::book(p, 0)
                .into_iter()
                .map(|t| TitleOut {
                    title: t.title,
                    name: cat.item_name(t.title),
                    until: t.until,
                    worn: t.title == c.title,
                    expired: t.until <= now,
                })
                .collect(),
            now,
        },
        online: false,
        live: None,
        stats: StatsOut {
            potentials: s.potentials,
            potential_names: game_core::model::STATS.map(|s| game_i18n::vi(&s)),
            alloc: c.alloc,
            attack: s.attack,
            defense: s.defense,
            accuracy: s.accuracy,
            evasion: s.evasion,
            crit: s.crit,
            max_hp: s.max_hp,
        },
        bag: p
            .bag
            .iter()
            .map(|b| with_bonus(cat, p, false, bag_out(cat, b)))
            .collect(),
        pin_lock: c.pin_lock.as_ref().map(|l| PinLockOut {
            auto_minutes: game_core::pin_lock::auto_minutes(cat, Some(l)),
            open_until: l.open_until,
            fails: l.fails,
            blocked_until: l.blocked_until,
        }),
        trial: game_core::trials::today(p, now).map(|r| TrialOut {
            started: r.started,
            level: r.level,
            cleared: r.cleared,
            gates: cat.trials.gates.len(),
            end: r.end.map(|e| e.code()),
        }),
        stash: p
            .stash
            .iter()
            .map(|b| with_bonus(cat, p, false, bag_out(cat, b)))
            .collect(),
        equipment: p
            .equipment
            .iter()
            .map(|e| with_bonus(cat, p, true, worn_out(cat, e)))
            .collect(),
        skills: p
            .skills
            .iter()
            .map(|k| SkillOut {
                id: k.skill_id,
                name: cat.skill(k.skill_id).map_or_else(
                    || {
                        game_i18n::vi(&AdminText::SkillNumber {
                            id: k.skill_id.into(),
                        })
                    },
                    |d| d.name.clone(),
                ),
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
                    name: def.map_or_else(
                        || {
                            game_i18n::vi(&AdminText::QuestNumber {
                                id: q.quest_id.into(),
                            })
                        },
                        |d| d.name.clone(),
                    ),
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
            quest: p.daily.quest.map(|q| DailyQuestOut {
                quest_id: q.quest_id,
                level: q.level,
                progress: q.progress,
                target: q.target,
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
        leveling: leveling_out(cat),
        device: None,
        devices: Vec::new(),
        devices_days: 0,
    }
}

/// Đủ một nhân vật: chỉ số, túi, trang bị, kỹ năng, nhiệm vụ, tài khoản (email che), thư chưa đọc, thiết bị.
#[utoipa::path(get, path = "/players/{id}", tag = "Người chơi",
    params(("id" = i64, Path, description = "Mã nhân vật")),
    responses(
        (status = 200, body = ApiResponse<PlayerOut>),
        (status = 404, description = "Không có nhân vật", body = ApiErrorBody),
    ))]
pub(crate) async fn player(
    State(a): State<Admin>,
    PathArg(id): PathArg<i64>,
) -> ApiResult<PlayerOut> {
    let Some((acc, p)) = a.shared.store.player(id).await? else {
        return Err(ApiError::not_found(AdminError::NoCharacter { id }));
    };
    let mut out = player_out(&a.shared.cat(), &acc, &p, a.now());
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
    out.device = a.shared.store.device_report(id).await?.map(device_out);
    let days = game_server::history_days();
    let since = a.now().saturating_sub(days.saturating_mul(86_400_000));
    let user = out.account.username.clone();
    out.devices = account_devices(&user, a.shared.store.login_devices(&user, since).await?);
    out.devices_days = days;
    Ok(Json(out))
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct StuckRow {
    pub quest_id: u32,
    pub name: String,
    pub step: u8,
    pub step_text: String,
    pub players: u32,
}

/// Số người đang dừng ở từng bước nhiệm vụ chưa xong, nhiều người trước.
#[utoipa::path(get, path = "/quests/stuck", tag = "Người chơi",
    responses((status = 200, body = ApiResponse<Vec<StuckRow>>)))]
pub(crate) async fn stuck(State(a): State<Admin>) -> ApiResult<Vec<StuckRow>> {
    let cat = &a.shared.cat();
    let rows = a.shared.store.quest_steps().await?;
    Ok(Json(
        rows.into_iter()
            .map(|r| {
                let def = cat.quest(r.quest_id);
                let text = def.and_then(|d| d.steps.get(r.step as usize)).map_or_else(
                    || {
                        if def.is_some_and(|d| d.steps.len() == r.step as usize) {
                            game_i18n::vi(&AdminText::QuestAwaitingReward)
                        } else {
                            String::new()
                        }
                    },
                    |s| s.text().to_string(),
                );
                StuckRow {
                    quest_id: r.quest_id,
                    name: def.map_or_else(
                        || {
                            game_i18n::vi(&AdminText::QuestNumber {
                                id: r.quest_id.into(),
                            })
                        },
                        |d| d.name.clone(),
                    ),
                    step: r.step,
                    step_text: text,
                    players: r.players,
                }
            })
            .collect(),
    ))
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct AuditOut {
    pub id: u64,
    pub at: u64,
    pub actor: String,
    pub action: String,
    pub target: Option<String>,
    #[schema(value_type = Object)]
    pub request: serde_json::Value,
    #[schema(value_type = Option<Object>)]
    pub result: Option<serde_json::Value>,
    pub ok: bool,
}

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
#[serde(rename_all = "camelCase")]
pub(crate) struct LogsQ {
    /// Số dòng tối đa (mặc định 20, tối đa 200).
    limit: Option<usize>,
    offset: Option<usize>,
    /// Tiền tố tên lệnh (`player.`, `config.`, `mail.send`…), không phân biệt hoa thường.
    #[serde(default)]
    action: String,
    /// Tiền tố người làm (`token`, `session:`), không phân biệt hoa thường.
    #[serde(default)]
    actor: String,
    /// Đúng đối tượng (`character:12`, `account:abc`).
    #[serde(default)]
    target: String,
    /// `true` chỉ lệnh thành công, `false` chỉ lệnh bị từ chối.
    ok: Option<bool>,
    /// ms Unix, từ lúc này.
    from: Option<u64>,
    /// ms Unix, trước lúc này.
    to: Option<u64>,
}

/// Lịch sử mọi lệnh ghi (cả lệnh bị từ chối và đăng nhập), mới nhất trước; lọc theo lệnh, người làm, đối tượng, kết
/// quả, khoảng thời gian.
#[utoipa::path(get, path = "/logs", tag = "Lịch sử", params(LogsQ),
    responses((status = 200, body = ApiResponse<Page<AuditOut>>), (status = 400, body = ApiErrorBody)))]
pub(crate) async fn logs(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<LogsQ>,
) -> ApiResult<Page<AuditOut>> {
    let pq = PageQ {
        limit: q.limit,
        offset: q.offset,
    };
    let (limit, offset) = (pq.limit(game_storage::AUDIT_MAX), pq.offset());
    for (name, v) in [
        ("action", &q.action),
        ("actor", &q.actor),
        ("target", &q.target),
    ] {
        if v.chars().count() > 100 {
            return Err(ApiError::invalid(AdminError::FieldTooLong {
                field: name.to_string(),
                max: 100,
            }));
        }
    }
    if let (Some(f), Some(t)) = (q.from, q.to) {
        if f >= t {
            return Err(ApiError::invalid(AdminError::FromBeforeTo));
        }
    }
    let filter = AuditFilter {
        action: q.action.trim().to_lowercase(),
        actor: q.actor.trim().to_lowercase(),
        target: q.target.trim().to_string(),
        ok: q.ok,
        from: q.from,
        to: q.to,
    };
    let page = a.shared.store.audit_list(&filter, limit, offset).await?;
    let parse = |s: &str| serde_json::from_str(s).unwrap_or(serde_json::Value::String(s.into()));
    Ok(Json(Page {
        items: page
            .rows
            .into_iter()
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
        total: page.total,
        limit,
        offset,
    }))
}

#[derive(Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
pub(crate) struct ItemsQ {
    /// Mã hay một phần tên; bỏ trống là 50 món đầu.
    #[serde(default)]
    q: String,
    /// Mã món cách nhau dấu phẩy (tối đa 200): trả đúng các món này, bỏ qua `q`.
    ids: Option<String>,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ItemDefOut {
    pub id: u32,
    pub name: String,
    pub kind: String,
    pub stack: u16,
    pub level: u16,
    pub rollable: bool,
    /// Giá cửa hàng mua lại (Xu).
    pub sell: u64,
    /// Trang bị chỉ cho nam (0) hay nữ (1).
    pub gender: Option<u8>,
    /// Ô mặc của trang bị: `weapon`, `armor`, `hat`, `shoes`, `ring`, `necklace`, `pet`, `wing`; `null` khi không phải
    /// trang bị (ô chọn món lọc theo ô).
    #[schema(example = "weapon")]
    pub slot: Option<&'static str>,
    /// Trang bị cố định (không ra ở rơi theo cấp, chế đồ ngẫu nhiên; cánh 51, đồ nhiệm vụ…).
    pub fixed: bool,
}

/// Tên món như người chơi thấy, kể cả hai loại tiền: lịch sử, đồ rơi, thư ghi tiền là món 40 Xu, 42 Kim
/// (`wallet::MONEY_*`), không có trong bảng vật phẩm.
pub(crate) fn item_name(cat: &Catalog, id: u32) -> String {
    match (cat.item(id), Currency::of_item(id)) {
        (None, Some(c)) => game_i18n::vi(&c),
        _ => cat.item_name(id),
    }
}

/// `GET /items?ids=` của tiền (món 40, 42): để bảng đồ rơi, lịch sử hiện đúng tên.
fn money_def(c: Currency) -> ItemDefOut {
    ItemDefOut {
        id: c.item_id(),
        name: game_i18n::vi(&c),
        kind: game_i18n::vi(&AdminText::KindMoney),
        stack: 1,
        level: 0,
        rollable: false,
        sell: 0,
        gender: None,
        slot: None,
        fixed: false,
    }
}

pub fn item_kind(cat: &Catalog, id: u32) -> String {
    let Some(d) = cat.item(id) else {
        return String::new();
    };
    let kind = if d.equip.is_some() {
        AdminText::KindGear
    } else if d.stone > 0 {
        AdminText::KindStone
    } else if d.charm > 0 {
        AdminText::KindCharm
    } else if d.use_effect.is_some() {
        AdminText::KindUsable
    } else {
        AdminText::KindOther
    };
    game_i18n::vi(&kind)
}

/// Tối đa 50 món theo mã hay tên (không phân biệt hoa thường, có chứa).
#[utoipa::path(get, path = "/items", tag = "Dữ liệu", params(ItemsQ),
    responses((status = 200, body = ApiResponse<Vec<ItemDefOut>>)))]
pub(crate) async fn items(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<ItemsQ>,
) -> Json<Vec<ItemDefOut>> {
    let cat = &a.shared.cat();
    // Không phân biệt hoa thường, dấu (docs/rules/admin.md#tìm-không-dấu).
    let needle = fold(q.q.trim());
    let id: Option<u32> = needle.parse().ok();
    let wanted: Option<Vec<u32>> = q.ids.as_ref().map(|s| {
        s.split(',')
            .filter_map(|x| x.trim().parse().ok())
            .take(200)
            .collect()
    });
    let mut out: Vec<ItemDefOut> = cat
        .items
        .iter()
        .filter(|i| match &wanted {
            Some(w) => w.contains(&i.id),
            None => needle.is_empty() || Some(i.id) == id || fold(&i.name).contains(&needle),
        })
        .take(if wanted.is_some() { 200 } else { 50 })
        .map(|i| item_def(cat, i))
        .collect();
    if let Some(w) = &wanted {
        let money = Currency::ALL
            .into_iter()
            .filter(|c| w.contains(&c.item_id()) && cat.item(c.item_id()).is_none());
        out.extend(money.map(money_def));
    }
    Json(out)
}

fn item_def(cat: &Catalog, i: &game_core::data::ItemDef) -> ItemDefOut {
    ItemDefOut {
        id: i.id,
        name: i.name.clone(),
        kind: item_kind(cat, i.id),
        stack: i.stack.max(1),
        level: i.equip.as_ref().map_or(0, |e| e.level),
        rollable: gear::rollable(cat, i.id),
        sell: i.sell,
        gender: i.equip.as_ref().and_then(|e| e.gender),
        slot: i.equip.as_ref().map(|e| e.slot.code()),
        fixed: i.equip.as_ref().is_some_and(|e| e.fixed),
    }
}

/// Cả bảng vật phẩm, hai loại tiền (40 Xu, 42 Kim) đứng đầu: ô chọn món của admin tải một lần rồi lọc,
/// tìm trong trình duyệt (không giới hạn 50 món như `GET /items?q=`).
#[utoipa::path(get, path = "/items/all", tag = "Dữ liệu",
    responses((status = 200, body = ApiResponse<Vec<ItemDefOut>>)))]
pub(crate) async fn items_all(State(a): State<Admin>) -> Json<Vec<ItemDefOut>> {
    let cat = &a.shared.cat();
    let money = Currency::ALL
        .into_iter()
        .filter(|c| cat.item(c.item_id()).is_none())
        .map(money_def);
    Json(
        money
            .chain(cat.items.iter().map(|i| item_def(cat, i)))
            .collect(),
    )
}

/// Một nhóm vật phẩm đặt tên (`[[item_group]]`).
#[derive(Serialize, ToSchema)]
pub struct ItemGroupOut {
    /// Mã nhóm, ghi vào `item_group` của nhóm trong rương.
    pub key: String,
    pub name: String,
    /// Món của nhóm; mã lặp lại là món đó nhiều phần hơn.
    pub items: Vec<u32>,
}

/// Nhóm vật phẩm đặt tên cho rương rơi (Nguyên liệu Bậc 1, Trứng thú…), sửa trong world.toml
/// (docs/rules/drops.md#nhóm-vật-phẩm).
#[utoipa::path(get, path = "/items/groups", tag = "Dữ liệu",
    responses((status = 200, body = ApiResponse<Vec<ItemGroupOut>>)))]
pub(crate) async fn item_groups(State(a): State<Admin>) -> Json<Vec<ItemGroupOut>> {
    Json(
        a.shared
            .cat()
            .item_groups
            .iter()
            .map(|g| ItemGroupOut {
                key: g.key.clone(),
                name: g.name.clone(),
                items: g.items.clone(),
            })
            .collect(),
    )
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct MobOut {
    pub id: u32,
    pub name: String,
    pub level: u16,
    pub element: u8,
    pub hp: u32,
    pub boss: bool,
}

/// Mọi loại quái (để chọn khi mô phỏng).
#[utoipa::path(get, path = "/mobs", tag = "Dữ liệu",
    responses((status = 200, body = ApiResponse<Vec<MobOut>>)))]
pub(crate) async fn mobs(State(a): State<Admin>) -> Json<Vec<MobOut>> {
    Json(
        a.shared
            .cat()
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

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct ListingOut {
    pub id: u64,
    pub item: ItemOut,
    pub price: u64,
    /// Tiền của giá: `xu` hay `kim` (Kim).
    pub currency: String,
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
            (i.locked, i.term),
            (i.plus, i.element, i.quality, i.roll, i.gems),
        ),
        price: l.price,
        currency: super::economy::currency_key(l.currency).into(),
        seller_id: l.seller_id,
        seller: l.seller.clone(),
        listed_at: l.listed_at,
        expires_at: l.expires_at,
        expired: l.expired(now),
    }
}

#[derive(Debug, Default, Deserialize, IntoParams)]
#[into_params(parameter_in = Query)]
#[serde(rename_all = "camelCase")]
pub(crate) struct MarketQ {
    /// Số dòng tối đa (mặc định 20, tối đa 100).
    limit: Option<usize>,
    offset: Option<usize>,
    /// Mã món.
    item: Option<u32>,
    /// Tiền tố tên người bán, không phân biệt hoa thường.
    #[serde(default)]
    seller: String,
    min_price: Option<u64>,
    max_price: Option<u64>,
    /// `true` chỉ tin đã hết hạn (chưa trả về), `false` chỉ tin còn hạn.
    expired: Option<bool>,
    /// `new` (mặc định, mới nhất trước), `price` (rẻ trước), `-price` (đắt trước); theo giá thì tin Xu trước rồi tin Kim.
    sort: Option<String>,
    /// `xu` hay `kim` (Kim): chỉ tin bán bằng tiền đó; bỏ trống là mọi tin.
    currency: Option<String>,
}

/// Tin đang bán (cả tin hết hạn chưa trả về); lọc theo món, người bán, khoảng giá, hết hạn.
#[utoipa::path(get, path = "/market/listings", tag = "Chợ trời", params(MarketQ),
    responses((status = 200, body = ApiResponse<Page<ListingOut>>), (status = 400, body = ApiErrorBody)))]
pub(crate) async fn market(
    State(a): State<Admin>,
    QueryArg(q): QueryArg<MarketQ>,
) -> ApiResult<Page<ListingOut>> {
    let pq = PageQ {
        limit: q.limit,
        offset: q.offset,
    };
    let (limit, offset) = (pq.limit(game_storage::LIST_MAX), pq.offset());
    if q.seller.chars().count() > 50 {
        return Err(ApiError::invalid(AdminError::SellerTooLong { max: 50 }));
    }
    if let (Some(lo), Some(hi)) = (q.min_price, q.max_price) {
        if lo > hi {
            return Err(ApiError::invalid(AdminError::PriceOrder));
        }
    }
    let sort = match q.sort.as_deref().unwrap_or("new") {
        "new" => ListingSort::Newest,
        "price" => ListingSort::PriceAsc,
        "-price" => ListingSort::PriceDesc,
        s => {
            return Err(ApiError::invalid(AdminError::BadSort {
                sort: s.to_string(),
                options: "new, price, -price".into(),
            }))
        }
    };
    let currency = match q.currency.as_deref().map(str::trim) {
        None | Some("") => None,
        c => Some(super::economy::currency(c)?),
    };
    let now = a.now();
    let filter = ListingFilter {
        item: q.item,
        seller: q.seller.clone(),
        min_price: q.min_price,
        max_price: q.max_price,
        expired: q.expired,
        currency,
        now,
        sort,
    };
    let r = a.shared.store.market_all(&filter, limit, offset).await?;
    Ok(Json(Page {
        items: r
            .rows
            .iter()
            .map(|l| listing_out(&a.shared.cat(), l, now))
            .collect(),
        total: r.total,
        limit,
        offset,
    }))
}
