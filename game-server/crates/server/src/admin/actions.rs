//! Lệnh ghi (`docs/rules/admin.md#lệnh`): đẩy ra, khoá, gửi thư, thông báo, sửa nhân vật, gỡ tin Chợ trời.
//! Mọi lệnh ghi vào lịch sử thao tác, kể cả khi bị từ chối.

use axum::extract::State;
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use serde_json::{json, Value};

use game_core::items::Grant;
use game_core::mail::{MailItem, NewMail, BODY_MAX, ITEMS_MAX, TITLE_MAX};
use game_core::model::Player;
use game_storage::AuditEntry;

use super::auth::Actor;
use super::error::{ApiError, ApiResult, Body, PathArg};
use super::view::{account_out, listing_out};
use super::Admin;
use crate::presence::{BUSY, KICK_ADMIN};

/// Số người nhận tối đa khi chọn từng người.
pub const RECIPIENTS_MAX: usize = 200;
/// Mỗi loại tiền tối đa trong một thư.
pub const MONEY_MAX: u64 = 1_000_000_000;
pub const QTY_MAX: u16 = 999;
pub const REASON_MAX: usize = 200;
pub const KEY_MAX: usize = 64;

pub(crate) async fn record(
    a: &Admin,
    actor: &str,
    action: &str,
    target: Option<String>,
    request: &Value,
    result: &Result<Value, ApiError>,
) {
    let (ok, result) = match result {
        Ok(v) => (true, v.clone()),
        Err(e) => (
            false,
            json!({ "status": e.status.as_u16(), "error": e.message }),
        ),
    };
    let entry = AuditEntry {
        id: 0,
        at: a.now(),
        actor: actor.to_string(),
        action: action.to_string(),
        target,
        request: request.to_string(),
        result: Some(result.to_string()),
        ok,
    };
    if let Err(e) = a.shared.store.audit(entry).await {
        eprintln!("[admin] không ghi được lịch sử {action}: {e:?}");
    }
}

async fn done(
    a: &Admin,
    actor: &Actor,
    action: &str,
    target: Option<String>,
    request: Value,
    r: Result<Value, ApiError>,
) -> ApiResult<Value> {
    record(a, &actor.0, action, target, &request, &r).await;
    r.map(Json)
}

async fn exists(a: &Admin, id: i64) -> Result<(game_core::model::Account, Player), ApiError> {
    a.shared
        .store
        .player(id)
        .await?
        .ok_or_else(|| ApiError::not_found(format!("Không có nhân vật {id}")))
}

pub(crate) async fn kick(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<i64>,
) -> ApiResult<Value> {
    let r = async {
        exists(&a, id).await?;
        match a.shared.presence.kick(id, KICK_ADMIN).await {
            None => Err(ApiError::conflict("Người chơi không online")),
            Some(false) => Err(ApiError::conflict(
                "Đã đẩy ra nhưng kết nối chưa rời game kịp, thử lại sau",
            )),
            Some(true) => Ok(json!({ "kicked": true })),
        }
    }
    .await;
    done(
        &a,
        &actor,
        "player.kick",
        Some(format!("character:{id}")),
        json!({}),
        r,
    )
    .await
}

#[derive(Debug, Deserialize, Serialize)]
pub(crate) struct LockReq {
    /// ms Unix; `null` là vĩnh viễn.
    until_ms: Option<u64>,
    #[serde(default)]
    reason: String,
}

pub(crate) async fn lock(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(username): PathArg<String>,
    Body(req): Body<LockReq>,
) -> ApiResult<Value> {
    let user = game_core::rules::normalize_username(&username);
    let r = async {
        let until = req.until_ms.unwrap_or(u64::MAX);
        if until <= a.now() {
            return Err(ApiError::invalid("Thời hạn khoá phải sau bây giờ"));
        }
        let reason = req.reason.trim();
        if reason.is_empty() {
            return Err(ApiError::invalid("Cần lý do khoá"));
        }
        if reason.chars().count() > REASON_MAX {
            return Err(ApiError::invalid(format!(
                "Lý do dài quá (tối đa {REASON_MAX} ký tự)"
            )));
        }
        if !a.shared.store.lock(&user, until, reason).await? {
            return Err(ApiError::not_found(format!("Không có tài khoản {user}")));
        }
        let acc = a.shared.store.find_account(&user).await?;
        let mut kicked = false;
        if let (Some(acc), Some(c)) = (&acc, a.shared.store.character(&user).await?) {
            let msg = crate::accounts::locked_message(acc);
            kicked = a.shared.presence.kick(c.id, &msg).await.is_some();
        }
        Ok(json!({
            "account": acc.map(|x| account_out(&x, a.now())),
            "kicked": kicked,
        }))
    }
    .await;
    let request = serde_json::to_value(&req).unwrap_or_default();
    done(
        &a,
        &actor,
        "account.lock",
        Some(format!("account:{user}")),
        request,
        r,
    )
    .await
}

pub(crate) async fn unlock(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(username): PathArg<String>,
) -> ApiResult<Value> {
    let user = game_core::rules::normalize_username(&username);
    let r = async {
        if !a.shared.store.unlock(&user).await? {
            return Err(ApiError::not_found(format!("Không có tài khoản {user}")));
        }
        Ok(json!({ "unlocked": true }))
    }
    .await;
    done(
        &a,
        &actor,
        "account.unlock",
        Some(format!("account:{user}")),
        json!({}),
        r,
    )
    .await
}

#[derive(Debug, Deserialize, Serialize)]
#[serde(untagged)]
pub(crate) enum Recipients {
    Ids(Vec<i64>),
    /// Chỉ nhận chuỗi `"all"`.
    All(String),
}

#[derive(Debug, Deserialize, Serialize)]
pub(crate) struct MailItemReq {
    item: u32,
    qty: u16,
    #[serde(default = "yes")]
    locked: bool,
}

fn yes() -> bool {
    true
}

#[derive(Debug, Deserialize, Serialize)]
pub(crate) struct MailReq {
    to: Recipients,
    title: String,
    #[serde(default)]
    body: String,
    #[serde(default)]
    xu: u64,
    #[serde(default)]
    xu_khoa: u64,
    #[serde(default)]
    luong: u64,
    #[serde(default)]
    items: Vec<MailItemReq>,
    dedup_key: String,
}

/// Kiểm thư; trả thư mẫu (chưa có khoá chống trùng).
pub(crate) fn check_mail(
    cat: &game_core::data::Catalog,
    r: &MailReq,
    rng: &mut game_core::rng::Rng,
) -> Result<NewMail, ApiError> {
    let title = r.title.trim();
    if title.is_empty() {
        return Err(ApiError::invalid("Cần tiêu đề"));
    }
    if title.chars().count() > TITLE_MAX {
        return Err(ApiError::invalid(format!(
            "Tiêu đề dài quá (tối đa {TITLE_MAX} ký tự)"
        )));
    }
    if r.body.chars().count() > BODY_MAX {
        return Err(ApiError::invalid(format!(
            "Nội dung dài quá (tối đa {BODY_MAX} ký tự)"
        )));
    }
    let key = r.dedup_key.trim();
    if key.is_empty()
        || key.len() > KEY_MAX
        || !key
            .chars()
            .all(|c| c.is_ascii_alphanumeric() || "-_:.".contains(c))
    {
        return Err(ApiError::invalid(format!(
            "dedup_key cần 1–{KEY_MAX} ký tự chữ, số, - _ : ."
        )));
    }
    for (v, name) in [(r.xu, "Xu"), (r.xu_khoa, "Xu khóa"), (r.luong, "Lượng")] {
        if v > MONEY_MAX {
            return Err(ApiError::invalid(format!(
                "{name} tối đa {MONEY_MAX} mỗi thư"
            )));
        }
    }
    if r.items.len() > ITEMS_MAX {
        return Err(ApiError::invalid(format!("Tối đa {ITEMS_MAX} món mỗi thư")));
    }
    let mut items = Vec::new();
    for it in &r.items {
        let Some(def) = cat.item(it.item) else {
            return Err(ApiError::invalid(format!("Không có vật phẩm {}", it.item)));
        };
        let stack = def.stack.clamp(1, QTY_MAX);
        if it.qty == 0 || it.qty > stack {
            return Err(ApiError::invalid(format!(
                "{}: số lượng cần 1–{stack}",
                def.name
            )));
        }
        let mut g = if it.locked {
            Grant::locked(it.item, it.qty)
        } else {
            Grant::new(it.item, it.qty)
        };
        if game_core::gear::rollable(cat, it.item) {
            g.roll = game_core::gear::new_roll(rng);
        }
        items.push(MailItem::grant(cat, g));
    }
    Ok(NewMail {
        xu: r.xu,
        xu_khoa: r.xu_khoa,
        luong: r.luong,
        items,
        ..NewMail::system(title, r.body.trim())
    })
}

fn seed() -> u64 {
    let mut b = [0u8; 8];
    let _ = getrandom::fill(&mut b);
    u64::from_le_bytes(b)
}

async fn all_ids(a: &Admin) -> Result<Vec<i64>, ApiError> {
    let mut ids = Vec::new();
    for page in 1.. {
        let r = a.shared.store.search("", page).await?;
        let n = r.rows.len();
        ids.extend(r.rows.into_iter().map(|s| s.character_id));
        if n < game_storage::SEARCH_PAGE {
            break;
        }
    }
    Ok(ids)
}

pub(crate) async fn mail(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Body(req): Body<MailReq>,
) -> ApiResult<Value> {
    let r = async {
        let mut rng = game_core::rng::Rng::new(seed());
        let template = check_mail(&a.shared.catalog, &req, &mut rng)?;
        let (ids, all) = match &req.to {
            Recipients::All(s) if s == "all" => (all_ids(&a).await?, true),
            Recipients::All(s) => {
                return Err(ApiError::invalid(format!(
                    "to là danh sách mã nhân vật hay \"all\", không phải {s:?}"
                )))
            }
            Recipients::Ids(ids) => {
                let mut v = ids.clone();
                v.sort_unstable();
                v.dedup();
                if v.is_empty() {
                    return Err(ApiError::invalid("Chưa chọn người nhận"));
                }
                if v.len() > RECIPIENTS_MAX {
                    return Err(ApiError::invalid(format!(
                        "Tối đa {RECIPIENTS_MAX} người nhận; gửi cho mọi người thì dùng \"all\""
                    )));
                }
                (v, false)
            }
        };
        let mut missing = Vec::new();
        if !all {
            for &id in &ids {
                if a.shared.store.player(id).await?.is_none() {
                    missing.push(id);
                }
            }
            if !missing.is_empty() {
                return Err(ApiError::invalid(format!("Không có nhân vật: {missing:?}")));
            }
        }
        let key = format!("admin:{}", req.dedup_key.trim());
        let (mut sent, mut duplicate, mut online) = (0u32, 0u32, 0u32);
        let now = a.now();
        for &id in &ids {
            let mut m = template.clone().with_key(key.clone());
            // Mỗi món trang bị một mã chỉ số riêng cho mỗi người nhận.
            for it in &mut m.items {
                if it.roll != 0 {
                    it.roll = game_core::gear::new_roll(&mut rng);
                }
            }
            match a.shared.store.send_mail(id, m, now).await? {
                Some(mail) => {
                    sent += 1;
                    if a.shared.presence.is_online(id) {
                        online += 1;
                    }
                    crate::handlers::mail::push(&a.shared, id, &mail);
                }
                None => duplicate += 1,
            }
        }
        Ok(json!({
            "recipients": ids.len(),
            "sent": sent,
            "duplicate": duplicate,
            "online": online,
            "dedup_key": req.dedup_key.trim(),
        }))
    }
    .await;
    let target = match &req.to {
        Recipients::All(_) => Some("all".to_string()),
        Recipients::Ids(ids) if ids.len() == 1 => Some(format!("character:{}", ids[0])),
        Recipients::Ids(ids) => Some(format!("characters:{}", ids.len())),
    };
    let request = serde_json::to_value(&req).unwrap_or_default();
    done(&a, &actor, "mail.send", target, request, r).await
}

#[derive(Debug, Deserialize, Serialize)]
pub(crate) struct AnnounceReq {
    text: String,
}

pub(crate) async fn announce(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Body(req): Body<AnnounceReq>,
) -> ApiResult<Value> {
    let r = async {
        if game_core::chat::clean_lossy(&req.text).is_empty() {
            return Err(ApiError::invalid("Cần nội dung thông báo"));
        }
        let n = a.shared.presence.announce(&req.text);
        Ok(json!({ "recipients": n, "max_chars": game_core::chat::MAX_CHARS }))
    }
    .await;
    let request = serde_json::to_value(&req).unwrap_or_default();
    done(&a, &actor, "server.announce", None, request, r).await
}

#[derive(Debug, Clone, Copy, Deserialize, Serialize)]
pub(crate) struct QuestEdit {
    id: u32,
    step: u8,
    #[serde(default)]
    progress: u32,
}

#[derive(Debug, Default, Deserialize, Serialize)]
pub(crate) struct EditReq {
    level: Option<u16>,
    map: Option<u16>,
    x: Option<u16>,
    y: Option<u16>,
    quest: Option<QuestEdit>,
    xu: Option<u64>,
    xu_khoa: Option<u64>,
    luong: Option<u64>,
    #[serde(default)]
    kick: bool,
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize)]
pub(crate) struct Summary {
    level: u16,
    exp: u64,
    map: u16,
    x: u16,
    y: u16,
    xu: u64,
    xu_khoa: u64,
    luong: u64,
    quest: Option<(u32, u8, u32, bool)>,
}

fn summary(p: &Player, quest: Option<u32>) -> Summary {
    let c = &p.character;
    Summary {
        level: c.level,
        exp: c.exp,
        map: c.map,
        x: c.x,
        y: c.y,
        xu: c.xu,
        xu_khoa: c.xu_khoa,
        luong: c.luong,
        quest: quest.and_then(|id| {
            p.quests
                .iter()
                .find(|q| q.quest_id == id)
                .map(|q| (q.quest_id, q.step, q.progress, q.done))
        }),
    }
}

/// Kiểm phần không cần đọc nhân vật.
pub(crate) fn check_edit(cat: &game_core::data::Catalog, r: &EditReq) -> Result<(), ApiError> {
    let any = r.level.is_some()
        || r.map.is_some()
        || r.x.is_some()
        || r.y.is_some()
        || r.quest.is_some()
        || r.xu.is_some()
        || r.xu_khoa.is_some()
        || r.luong.is_some();
    if !any {
        return Err(ApiError::invalid("Không có gì để sửa"));
    }
    if let Some(l) = r.level {
        if l == 0 || l > cat.max_level() {
            return Err(ApiError::invalid(format!("Cấp cần 1–{}", cat.max_level())));
        }
    }
    if let Some(m) = r.map {
        let Some(def) = cat.map(m) else {
            return Err(ApiError::invalid(format!("Không có bản đồ {m}")));
        };
        let (Some(x), Some(y)) = (r.x, r.y) else {
            return Err(ApiError::invalid("Đổi bản đồ thì cần cả x và y"));
        };
        if x >= def.width || y >= def.height {
            return Err(ApiError::invalid(format!(
                "Toạ độ ngoài {} ({}×{})",
                def.name, def.width, def.height
            )));
        }
    }
    if let Some(q) = r.quest {
        let Some(def) = cat.quest(q.id) else {
            return Err(ApiError::invalid(format!("Không có nhiệm vụ {}", q.id)));
        };
        if q.step as usize > def.steps.len() {
            return Err(ApiError::invalid(format!(
                "{} chỉ có {} bước (bước tính từ 0; bằng số bước là chờ nhận thưởng)",
                def.name,
                def.steps.len()
            )));
        }
        if let Some(s) = def.steps.get(q.step as usize) {
            if s.need() > 0 && q.progress > s.need() {
                return Err(ApiError::invalid(format!(
                    "Tiến độ bước này tối đa {}",
                    s.need()
                )));
            }
        }
    }
    for (v, name) in [(r.xu, "Xu"), (r.xu_khoa, "Xu khóa"), (r.luong, "Lượng")] {
        if v.is_some_and(|v| v > i64::MAX as u64) {
            return Err(ApiError::invalid(format!("{name} lớn quá")));
        }
    }
    Ok(())
}

/// Sửa trên nhân vật đã đọc trong transaction (`update_player`); toạ độ thả xuống chỗ đứng được.
pub(crate) fn apply_edit(
    cat: &game_core::data::Catalog,
    layouts: &game_core::layout::Layouts,
    p: &mut Player,
    r: &EditReq,
) -> Result<(), ApiError> {
    let c = &mut p.character;
    if let Some(l) = r.level {
        if l > c.level {
            let up = (l - c.level) as u32;
            c.points = c
                .points
                .saturating_add(up.saturating_mul(cat.character.points_per_level));
            c.skill_points = c
                .skill_points
                .saturating_add(up.saturating_mul(cat.character.skill_points_per_level));
        }
        c.level = l;
        c.exp = 0;
    }
    if r.map.is_some() || r.x.is_some() || r.y.is_some() {
        let map = r.map.unwrap_or(c.map);
        let (x, y) = (r.x.unwrap_or(c.x), r.y.unwrap_or(c.y));
        if !cat.inside(map, x, y) {
            return Err(ApiError::invalid("Toạ độ ngoài bản đồ"));
        }
        (c.map, c.x, c.y) = (map, x, y);
        crate::session::land(cat, layouts, c);
    }
    if let Some(v) = r.xu {
        c.xu = v;
    }
    if let Some(v) = r.xu_khoa {
        c.xu_khoa = v;
    }
    if let Some(v) = r.luong {
        c.luong = v;
    }
    if let Some(q) = r.quest {
        let row = game_core::model::QuestProgress {
            quest_id: q.id,
            step: q.step,
            progress: q.progress,
            done: false,
        };
        match p.quests.iter_mut().find(|x| x.quest_id == q.id) {
            Some(x) => *x = row,
            None => p.quests.push(row),
        }
    }
    if r.level.is_some() {
        game_core::stats::refill(cat, p);
    }
    game_core::stats::clamp(cat, p);
    Ok(())
}

pub(crate) async fn edit(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<i64>,
    Body(req): Body<EditReq>,
) -> ApiResult<Value> {
    let r = async {
        let cat = a.shared.catalog.clone();
        check_edit(&cat, &req)?;
        exists(&a, id).await?;
        let pr = a.shared.presence.clone();
        let mut kicked = false;
        if pr.is_online(id) {
            if !req.kick {
                return Err(ApiError::conflict("Người chơi đang online"));
            }
            match pr.kick(id, KICK_ADMIN).await {
                Some(false) => {
                    return Err(ApiError::conflict(
                        "Đã đẩy ra nhưng kết nối chưa rời game kịp, thử lại sau",
                    ))
                }
                Some(true) => kicked = true,
                None => {}
            }
        }
        // Giữ chỗ trong presence lúc sửa: người chơi vào game lúc này phải chờ sửa xong.
        let Some(_hold) = pr.claim(id).await else {
            return Err(ApiError::conflict(BUSY));
        };
        let layouts = a.shared.layouts.clone();
        let quest = req.quest.map(|q| q.id);
        let mut outcome: Option<Result<(Summary, Summary), ApiError>> = None;
        a.shared
            .store
            .update_player(
                id,
                Box::new(|p| {
                    let before = p.clone();
                    let r = apply_edit(&cat, &layouts, p, &req);
                    if r.is_err() {
                        *p = before.clone();
                    }
                    outcome = Some(r.map(|()| (summary(&before, quest), summary(p, quest))));
                }),
            )
            .await?;
        let (before, after) = outcome.expect("đã chạy")?;
        Ok(json!({ "before": before, "after": after, "kicked": kicked }))
    }
    .await;
    let request = serde_json::to_value(&req).unwrap_or_default();
    done(
        &a,
        &actor,
        "player.edit",
        Some(format!("character:{id}")),
        request,
        r,
    )
    .await
}

pub(crate) async fn market_remove(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u64>,
) -> ApiResult<Value> {
    let r = async {
        let now = a.now();
        let Some((l, mail)) = a
            .shared
            .store
            .market_remove(&a.shared.catalog, id, now)
            .await?
        else {
            return Err(ApiError::not_found("Tin không còn trên Chợ trời"));
        };
        if let Some(m) = &mail {
            crate::handlers::mail::push(&a.shared, l.seller_id, m);
        }
        Ok(json!({
            "listing": listing_out(&a.shared.catalog, &l, now),
            "mailed": mail.is_some(),
        }))
    }
    .await;
    done(
        &a,
        &actor,
        "market.remove",
        Some(format!("listing:{id}")),
        json!({}),
        r,
    )
    .await
}
