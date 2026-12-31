//! Lệnh ghi (`docs/rules/admin.md#lệnh`): đẩy ra, khoá, đặt lại mật khẩu, gửi thư, thông báo, sửa nhân vật, gỡ tin Chợ trời.
//! Mọi lệnh ghi vào lịch sử thao tác, kể cả khi bị từ chối.

use axum::extract::State;
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use serde_json::{json, Value};
use utoipa::ToSchema;

use game_core::admin::perms::Perm;
use game_core::admin::AdminError;
use game_core::items::Grant;
use game_core::mail::{MailItem, NewMail, BODY_MAX, ITEMS_MAX, TITLE_MAX};
use game_core::model::Player;
use game_core::wallet::Currency;
use game_storage::AuditEntry;

use super::api::{ApiErrorBody, ApiResponse};
use super::auth::{Actor, Caller};
use super::error::{ApiError, ApiResult, Body, ErrorCode, PathArg};
use super::view::{account_out, listing_out, AccountOut, ListingOut};
use super::Admin;
use game_server::admin_support::{BUSY, KICK_ADMIN};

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
            json!({ "status": e.status().as_u16(), "code": e.code.as_str(), "error": e.message }),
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
        tracing::error!("[admin] không ghi được lịch sử {action}: {e:?}");
    }
}

/// Ghi lịch sử rồi trả kết quả.
pub(crate) async fn done<T: Serialize>(
    a: &Admin,
    actor: &Actor,
    action: &str,
    target: Option<String>,
    request: Value,
    r: Result<T, ApiError>,
) -> ApiResult<T> {
    let logged = r
        .as_ref()
        .map(|v| serde_json::to_value(v).unwrap_or_default())
        .map_err(Clone::clone);
    record(a, &actor.0, action, target, &request, &logged).await;
    r.map(Json)
}

#[derive(Debug, Serialize, ToSchema)]
pub(crate) struct Kicked {
    /// Đã đẩy ra và kết nối đã rời game.
    kicked: bool,
}

pub(crate) async fn exists(
    a: &Admin,
    id: i64,
) -> Result<(game_core::model::Account, Player), ApiError> {
    a.shared
        .store
        .player(id)
        .await?
        .ok_or_else(|| ApiError::not_found(AdminError::NoCharacter { id }))
}

/// Đẩy người chơi ra khỏi game (client nhận Kicked "Bị quản trị viên đẩy ra khỏi game").
#[utoipa::path(post, path = "/players/{id}/kick", tag = "Người chơi",
    params(("id" = i64, Path, description = "Mã nhân vật")),
    responses(
        (status = 200, body = ApiResponse<Kicked>),
        (status = 404, description = "Không có nhân vật", body = ApiErrorBody),
        (status = 409, description = "Không online, hay kết nối chưa rời game kịp", body = ApiErrorBody),
    ))]
pub(crate) async fn kick(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<i64>,
) -> ApiResult<Kicked> {
    let r = async {
        exists(&a, id).await?;
        match a.shared.presence.kick(id, KICK_ADMIN).await {
            None => Err(ApiError::new(
                ErrorCode::PlayerOffline,
                &AdminError::PlayerOffline,
            )),
            Some(false) => Err(ApiError::new(
                ErrorCode::KickPending,
                &AdminError::KickPending,
            )),
            Some(true) => Ok(Kicked { kicked: true }),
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

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
#[serde(deny_unknown_fields)]
pub(crate) struct LockReq {
    /// Khoá tới lúc này (ms Unix, phải sau bây giờ); `null` là vĩnh viễn.
    until_ms: Option<u64>,
    /// 1–200 ký tự, hiện cho người chơi khi đăng nhập.
    #[serde(default)]
    #[schema(example = "Dùng phần mềm thứ ba")]
    reason: String,
}

#[derive(Serialize, ToSchema)]
pub(crate) struct Locked {
    account: Option<AccountOut>,
    /// Đang online thì đã bị đẩy ra với câu khoá.
    kicked: bool,
}

#[derive(Debug, Serialize, ToSchema)]
pub(crate) struct Unlocked {
    unlocked: bool,
}

/// Khoá tài khoản có thời hạn (hay vĩnh viễn) kèm lý do; đang online thì đẩy ra.
#[utoipa::path(post, path = "/accounts/{username}/lock", tag = "Tài khoản",
    params(("username" = String, Path, description = "Tên đăng nhập (không phân biệt hoa thường)")),
    request_body = LockReq,
    responses(
        (status = 200, body = ApiResponse<Locked>),
        (status = 404, description = "Không có tài khoản", body = ApiErrorBody),
    ))]
pub(crate) async fn lock(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(username): PathArg<String>,
    Body(req): Body<LockReq>,
) -> ApiResult<Locked> {
    let user = game_core::rules::normalize_username(&username);
    let r = async {
        let until = req.until_ms.unwrap_or(u64::MAX);
        if until <= a.now() {
            return Err(ApiError::invalid(AdminError::LockUntilPast));
        }
        let reason = req.reason.trim();
        if reason.is_empty() {
            return Err(ApiError::invalid(AdminError::NeedLockReason));
        }
        if reason.chars().count() > REASON_MAX {
            return Err(ApiError::invalid(AdminError::ReasonTooLong {
                max: REASON_MAX as u64,
            }));
        }
        if !a.shared.store.lock(&user, until, reason).await? {
            return Err(ApiError::not_found(AdminError::NoAccount {
                username: user.clone(),
            }));
        }
        let acc = a.shared.store.find_account(&user).await?;
        let mut kicked = false;
        if let (Some(acc), Some(c)) = (&acc, a.shared.store.character(&user).await?) {
            let msg = game_i18n::vi(&game_server::accounts::locked(acc));
            kicked = a.shared.presence.kick(c.id, &msg).await.is_some();
        }
        Ok(Locked {
            account: acc.map(|x| account_out(&x, a.now())),
            kicked,
        })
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

/// Mở khoá tài khoản.
#[utoipa::path(post, path = "/accounts/{username}/unlock", tag = "Tài khoản",
    params(("username" = String, Path, description = "Tên đăng nhập")),
    responses(
        (status = 200, body = ApiResponse<Unlocked>),
        (status = 404, description = "Không có tài khoản", body = ApiErrorBody),
    ))]
pub(crate) async fn unlock(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(username): PathArg<String>,
) -> ApiResult<Unlocked> {
    let user = game_core::rules::normalize_username(&username);
    let r = async {
        if !a.shared.store.unlock(&user).await? {
            return Err(ApiError::not_found(AdminError::NoAccount {
                username: user.clone(),
            }));
        }
        Ok(Unlocked { unlocked: true })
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

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct CloneReq {
    /// `true`: đánh dấu là nick clone; `false`: bỏ đánh dấu.
    clone: bool,
}

#[derive(Debug, Serialize, ToSchema)]
pub(crate) struct CloneOut {
    clone: bool,
}

/// Đánh dấu tài khoản là nick clone (hay bỏ đánh dấu), docs/rules/admin.md#tài-khoản-clone. Có hiệu lực ngay, kể cả khi
/// người chơi đang online: mã quà đọc lại dấu này mỗi lần nhập.
#[utoipa::path(put, path = "/accounts/{username}/clone", tag = "Tài khoản",
    params(("username" = String, Path, description = "Tên đăng nhập (không phân biệt hoa thường)")),
    request_body = CloneReq,
    responses(
        (status = 200, body = ApiResponse<CloneOut>),
        (status = 404, description = "Không có tài khoản", body = ApiErrorBody),
    ))]
pub(crate) async fn set_clone(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(username): PathArg<String>,
    Body(req): Body<CloneReq>,
) -> ApiResult<CloneOut> {
    let user = game_core::rules::normalize_username(&username);
    let r = async {
        if !a.shared.store.set_clone(&user, req.clone).await? {
            return Err(ApiError::not_found(AdminError::NoAccount {
                username: user.clone(),
            }));
        }
        Ok(CloneOut { clone: req.clone })
    }
    .await;
    let request = serde_json::to_value(&req).unwrap_or_default();
    done(
        &a,
        &actor,
        "account.clone",
        Some(format!("account:{user}")),
        request,
        r,
    )
    .await
}

#[derive(Debug, Serialize, ToSchema)]
pub(crate) struct PinLockRemoved {
    /// Đã bỏ mã: đồ dùng tự do tới khi người chơi đặt mã mới.
    removed: bool,
}

/// Gỡ khoá đồ cho người quên mã mà không lấy được mã qua Gmail (docs/rules/pin-lock.md#quên-mã). Làm được cả khi đang
/// online, không đẩy ra: mã nằm trong database, kết nối đọc lại ở mỗi lệnh.
#[utoipa::path(delete, path = "/players/{id}/pin-lock", tag = "Người chơi",
    params(("id" = i64, Path, description = "Mã nhân vật")),
    responses(
        (status = 200, body = ApiResponse<PinLockRemoved>),
        (status = 404, description = "Không có nhân vật, hay chưa đặt mã khoá đồ", body = ApiErrorBody),
    ))]
pub(crate) async fn remove_pin_lock(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<i64>,
) -> ApiResult<PinLockRemoved> {
    let r = async {
        exists(&a, id).await?;
        let mut removed = false;
        a.shared
            .store
            .update_player(
                id,
                Box::new(|p| removed = p.character.pin_lock.take().is_some()),
            )
            .await?;
        if !removed {
            return Err(ApiError::not_found(AdminError::NoPinLock));
        }
        game_server::admin_support::pin_lock_removed(&a.shared, id);
        Ok(PinLockRemoved { removed })
    }
    .await;
    done(
        &a,
        &actor,
        "player.pin_unlock",
        Some(format!("character:{id}")),
        json!({}),
        r,
    )
    .await
}

#[derive(Debug, Default, Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct PasswordReq {
    /// Mật khẩu mới (6–50 ký tự). Bỏ trống hay `null` thì server tạo mật khẩu ngẫu nhiên 10 ký tự.
    #[serde(default)]
    password: Option<String>,
}

#[derive(Debug, Serialize, ToSchema)]
pub(crate) struct PasswordSet {
    username: String,
    /// Mật khẩu server vừa tạo (chỉ trả lần này, không lưu ở đâu); `null` khi quản trị viên tự nhập.
    password: Option<String>,
    /// Đang online thì đã bị đẩy ra.
    kicked: bool,
}

/// Độ dài mật khẩu server tạo.
pub const GENERATED_LEN: usize = 10;
/// Chữ của mật khẩu server tạo: bỏ i, l, o, 0, 1 cho dễ đọc khi gửi cho người chơi.
const GENERATED_CHARS: &[u8] = b"abcdefghjkmnpqrstuvwxyz23456789";

fn generated_password() -> Result<String, ApiError> {
    let n = GENERATED_CHARS.len();
    let limit = 256 / n * n; // bỏ byte từ `limit` trở lên để mọi chữ cùng xác suất
    let mut out = String::with_capacity(GENERATED_LEN);
    while out.len() < GENERATED_LEN {
        let mut buf = [0u8; 32];
        getrandom::fill(&mut buf).map_err(|_| ApiError::server("getrandom"))?;
        for b in buf {
            if (b as usize) < limit && out.len() < GENERATED_LEN {
                out.push(GENERATED_CHARS[b as usize % n] as char);
            }
        }
    }
    Ok(out)
}

/// Đặt lại mật khẩu của người chơi (quên mật khẩu): mật khẩu cũ hết dùng, đang online thì bị đẩy ra. Lịch sử thao tác
/// không ghi mật khẩu.
#[utoipa::path(post, path = "/accounts/{username}/password", tag = "Tài khoản",
    params(("username" = String, Path, description = "Tên đăng nhập (không phân biệt hoa thường)")),
    request_body = PasswordReq,
    responses(
        (status = 200, body = ApiResponse<PasswordSet>),
        (status = 400, description = "Mật khẩu sai độ dài", body = ApiErrorBody),
        (status = 404, description = "Không có tài khoản", body = ApiErrorBody),
    ))]
pub(crate) async fn reset_password(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(username): PathArg<String>,
    Body(req): Body<PasswordReq>,
) -> ApiResult<PasswordSet> {
    let user = game_core::rules::normalize_username(&username);
    let typed = req.password.filter(|p| !p.is_empty());
    let generated = typed.is_none();
    let r = async {
        let password = match typed {
            Some(p) => {
                if p.trim() != p {
                    return Err(ApiError::invalid(AdminError::PasswordSpaces));
                }
                if let Some(e) = game_core::rules::check_password(&p) {
                    return Err(ApiError::new(ErrorCode::Invalid, &e));
                }
                p
            }
            None => generated_password()?,
        };
        if a.shared.store.find_account(&user).await?.is_none() {
            return Err(ApiError::not_found(AdminError::NoAccount {
                username: user.clone(),
            }));
        }
        let (salt, hash, iterations) =
            game_server::accounts::new_password(&a.shared.hashing, &password)
                .await
                .map_err(ApiError::server)?;
        if !a
            .shared
            .store
            .set_password(&user, salt, hash, iterations)
            .await?
        {
            return Err(ApiError::not_found(AdminError::NoAccount {
                username: user.clone(),
            }));
        }
        a.shared.email.forget_codes(&user);
        game_server::register_guard::password_changed(&a.shared, &user);
        let mut kicked = false;
        if let Some(c) = a.shared.store.character(&user).await? {
            // `Some(false)`: kết nối chưa rời kịp, không báo là đã đẩy ra (EnterGame sau đó vẫn bị chặn).
            let msg = game_i18n::vi(&game_core::rules::AccountError::PasswordChanged);
            kicked = a.shared.presence.kick(c.id, &msg).await == Some(true);
        }
        Ok(PasswordSet {
            username: user.clone(),
            password: generated.then_some(password),
            kicked,
        })
    }
    .await;
    // Không dùng `done`: kết quả có mật khẩu vừa tạo, lịch sử chỉ ghi phần còn lại.
    let logged = r
        .as_ref()
        .map(|v| json!({"username": v.username, "generated": generated, "kicked": v.kicked}))
        .map_err(Clone::clone);
    record(
        &a,
        &actor.0,
        "account.password",
        Some(format!("account:{user}")),
        &json!({ "generated": generated }),
        &logged,
    )
    .await;
    r.map(Json)
}

/// Danh sách mã nhân vật (1–200), hay chuỗi `"all"`.
#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(untagged)]
pub(crate) enum Recipients {
    Ids(Vec<i64>),
    /// Chỉ nhận chuỗi `"all"`.
    All(String),
}

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct MailItemReq {
    /// Mã vật phẩm (`GET /items`).
    item: u32,
    /// 1 tới số chồng tối đa của món (≤ 999).
    qty: u16,
    /// Khoá (không bán, không giao dịch được); mặc định có.
    #[serde(default = "yes")]
    locked: bool,
    /// Cải trang: dùng được bấy nhiêu ngày từ lần mặc đầu; 0 là vĩnh viễn.
    #[serde(default)]
    days: u16,
}

fn yes() -> bool {
    true
}

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
#[serde(deny_unknown_fields)]
pub(crate) struct MailReq {
    to: Recipients,
    #[schema(example = "Quà bảo trì")]
    title: String,
    #[serde(default)]
    body: String,
    #[serde(default)]
    xu: u64,
    #[serde(default)]
    kim: u64,
    #[serde(default)]
    items: Vec<MailItemReq>,
    /// Khoá chống trùng (1–64 ký tự chữ, số, - _ : .): gửi lại cùng khoá không thành hai thư cho một người.
    #[schema(example = "bao-tri-2026-11-30")]
    dedup_key: String,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct MailSent {
    recipients: usize,
    sent: u32,
    /// Người đã có thư cùng khoá, không gửi thêm.
    duplicate: u32,
    /// Số người online nhận MailNew ngay.
    online: u32,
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
        return Err(ApiError::invalid(AdminError::NeedTitle));
    }
    if title.chars().count() > TITLE_MAX {
        return Err(ApiError::invalid(AdminError::TitleTooLong {
            max: TITLE_MAX as u64,
        }));
    }
    if r.body.chars().count() > BODY_MAX {
        return Err(ApiError::invalid(AdminError::BodyTooLong {
            max: BODY_MAX as u64,
        }));
    }
    let key = r.dedup_key.trim();
    if key.is_empty()
        || key.len() > KEY_MAX
        || !key
            .chars()
            .all(|c| c.is_ascii_alphanumeric() || "-_:.".contains(c))
    {
        return Err(ApiError::invalid(AdminError::BadDedupKey {
            max: KEY_MAX as u64,
        }));
    }
    for (v, c) in [(r.xu, Currency::Xu), (r.kim, Currency::Kim)] {
        if v > MONEY_MAX {
            return Err(ApiError::invalid(AdminError::MoneyPerMail {
                currency: game_i18n::vi(&c),
                max: MONEY_MAX,
            }));
        }
    }
    if r.items.len() > ITEMS_MAX {
        return Err(ApiError::invalid(AdminError::TooManyItems {
            max: ITEMS_MAX as u64,
        }));
    }
    let mut items = Vec::new();
    for it in &r.items {
        let Some(def) = cat.item(it.item) else {
            return Err(ApiError::invalid(AdminError::NoItem { id: it.item.into() }));
        };
        let stack = def.stack.clamp(1, QTY_MAX);
        if it.qty == 0 || it.qty > stack {
            return Err(ApiError::invalid(AdminError::ItemQty {
                item: def.name.clone(),
                max: stack.into(),
            }));
        }
        let mut g = if it.locked {
            Grant::locked(it.item, it.qty)
        } else {
            Grant::new(it.item, it.qty)
        };
        super::bag::check_days(cat, it.item, it.days)?;
        g.term = game_core::model::Term::days(it.days);
        if game_core::gear::rollable(cat, it.item) {
            g.roll = game_core::gear::roll_for(cat, it.item, g.element, rng);
        }
        items.push(MailItem::grant(cat, g));
    }
    Ok(NewMail {
        xu: r.xu,
        kim: r.kim,
        items,
        ..NewMail::system(
            game_i18n::vi(&game_core::mail::MailText::Sender),
            title,
            r.body.trim(),
        )
    })
}

pub(crate) fn seed() -> u64 {
    let mut b = [0u8; 8];
    let _ = getrandom::fill(&mut b);
    u64::from_le_bytes(b)
}

async fn all_ids(a: &Admin) -> Result<Vec<i64>, ApiError> {
    let mut ids = Vec::new();
    loop {
        let r = a
            .shared
            .store
            .search(
                &game_storage::PlayerFilter::default(),
                game_storage::LIST_MAX,
                ids.len(),
            )
            .await?;
        let n = r.rows.len();
        // Bộ lọc mặc định chỉ có nhân vật, nên dòng nào cũng có mã (và số mã bằng số dòng đã đọc).
        ids.extend(r.rows.into_iter().filter_map(|s| s.character_id));
        if n < game_storage::LIST_MAX {
            break;
        }
    }
    Ok(ids)
}

/// Gửi thư (tiền, vật phẩm) cho một, nhiều hay mọi người; người online nhận ngay.
#[utoipa::path(post, path = "/mails", tag = "Thư và thông báo", request_body = MailReq,
    responses((status = 200, body = ApiResponse<MailSent>)))]
pub(crate) async fn mail(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Extension(caller): Extension<Caller>,
    Body(req): Body<MailReq>,
) -> ApiResult<MailSent> {
    let r = async {
        // Thư có tiền hay món: Tặng đồ/tiền (docs/rules/admin.md#vai-trò-và-quyền). Kiểm trong `r` để lần bị từ chối
        // cũng vào lịch sử thao tác.
        if req.xu > 0 || req.kim > 0 || !req.items.is_empty() {
            caller.require(Perm::Gift)?;
        }
        let mut rng = game_core::rng::Rng::new(seed());
        let cat = a.shared.cat();
        let template = check_mail(&cat, &req, &mut rng)?;
        let (ids, all) = match &req.to {
            Recipients::All(s) if s == "all" => (all_ids(&a).await?, true),
            Recipients::All(s) => {
                return Err(ApiError::invalid(AdminError::BadRecipients {
                    value: format!("{s:?}"),
                }))
            }
            Recipients::Ids(ids) => {
                let mut v = ids.clone();
                v.sort_unstable();
                v.dedup();
                if v.is_empty() {
                    return Err(ApiError::invalid(AdminError::NoRecipients));
                }
                if v.len() > RECIPIENTS_MAX {
                    return Err(ApiError::invalid(AdminError::TooManyRecipients {
                        max: RECIPIENTS_MAX as u64,
                    }));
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
                return Err(ApiError::invalid(AdminError::MissingCharacters {
                    ids: format!("{missing:?}"),
                }));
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
                    it.roll = game_core::gear::roll_for(&cat, it.item_id, it.element, &mut rng);
                }
            }
            match a.shared.store.send_mail(id, m, now).await? {
                Some(mail) => {
                    sent += 1;
                    if a.shared.presence.is_online(id) {
                        online += 1;
                    }
                    game_server::admin_support::push_mail(&a.shared, id, &mail);
                }
                None => duplicate += 1,
            }
        }
        Ok(MailSent {
            recipients: ids.len(),
            sent,
            duplicate,
            online,
            dedup_key: req.dedup_key.trim().to_string(),
        })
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

#[derive(Debug, Deserialize, Serialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct AnnounceReq {
    /// Cắt theo luật chat (tối đa `maxChars` ký tự).
    #[schema(example = "Bảo trì lúc 22:00")]
    text: String,
}

#[derive(Debug, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct Announced {
    /// Số người đang online nhận được.
    recipients: usize,
    max_chars: usize,
}

/// Thông báo cho mọi người đang online.
#[utoipa::path(post, path = "/announcements", tag = "Thư và thông báo", request_body = AnnounceReq,
    responses((status = 200, body = ApiResponse<Announced>)))]
pub(crate) async fn announce(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Body(req): Body<AnnounceReq>,
) -> ApiResult<Announced> {
    let r = async {
        if game_core::chat::clean_lossy(&req.text).is_empty() {
            return Err(ApiError::invalid(AdminError::NeedAnnouncement));
        }
        let n = a.shared.presence.announce(&req.text);
        Ok(Announced {
            recipients: n,
            max_chars: game_core::chat::MAX_CHARS,
        })
    }
    .await;
    let request = serde_json::to_value(&req).unwrap_or_default();
    done(&a, &actor, "server.announce", None, request, r).await
}

#[derive(Debug, Clone, Copy, Deserialize, Serialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct QuestEdit {
    /// Mã nhiệm vụ.
    id: u32,
    /// Bước, tính từ 0; bằng số bước là chờ nhận thưởng.
    step: u8,
    #[serde(default)]
    progress: u32,
}

/// Một dòng Sổ danh hiệu trong lệnh sửa và trong tóm tắt trước / sau (docs/rules/arena.md#danh-hiệu).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Deserialize, Serialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct TitleEdit {
    /// Mã danh hiệu: `title` của một thẻ `[[arena.titles]]`.
    title: u32,
    /// Hạn, ms Unix.
    until: u64,
}

/// Chỉ gửi trường cần đổi. Đổi bản đồ thì cần cả `x`, `y`.
#[derive(Debug, Default, Deserialize, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
#[serde(deny_unknown_fields)]
pub(crate) struct EditReq {
    level: Option<u16>,
    /// Cộng EXP (sau khi đặt `level` nếu có): lên cấp và cộng điểm như EXP của trận; không gửi thư quà mốc cấp.
    add_exp: Option<u64>,
    map: Option<u16>,
    x: Option<u16>,
    y: Option<u16>,
    quest: Option<QuestEdit>,
    xu: Option<u64>,
    kim: Option<u64>,
    /// Danh vọng (docs/rules/arena.md#danh-vọng), 0…2.000.000.000.
    fame: Option<u32>,
    /// Danh hiệu đang đeo (docs/rules/arena.md#danh-hiệu): mã danh hiệu của một thẻ `[[arena.titles]]`; 0 là tháo (danh
    /// hiệu ở lại trong Sổ danh hiệu). Khác 0: có `titleUntil` thì danh hiệu vào sổ với hạn đó (cấp mới hay đổi hạn) rồi
    /// được đeo; không có `titleUntil` thì sổ phải đang có danh hiệu đó.
    title: Option<u32>,
    /// Hạn, ms Unix, của danh hiệu `title`; không gửi `title` thì là hạn của danh hiệu đang đeo.
    title_until: Option<u64>,
    /// Cấp hay đổi hạn các danh hiệu trong Sổ danh hiệu, không đổi danh hiệu đang đeo (đang đeo đúng danh hiệu đó thì hạn
    /// đang đeo đổi theo). Làm sau `removeTitles`, trước `title`.
    grant_titles: Option<Vec<TitleEdit>>,
    /// Bỏ các danh hiệu khỏi Sổ danh hiệu; đang đeo thì tháo. Làm trước `grantTitles`, `title`.
    remove_titles: Option<Vec<u32>>,
    /// Đang online thì đẩy ra rồi sửa (không có thì trả 409).
    #[serde(default)]
    kick: bool,
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct QuestSummary {
    id: u32,
    step: u8,
    progress: u32,
    done: bool,
}

#[derive(Debug, Clone, PartialEq, Eq, Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct Summary {
    level: u16,
    exp: u64,
    map: u16,
    x: u16,
    y: u16,
    xu: u64,
    kim: u64,
    fame: u32,
    /// Danh hiệu đang đeo và hạn của nó.
    title: u32,
    title_until: u64,
    /// Sổ danh hiệu (mọi dòng đang lưu, kể cả đã hết hạn chưa bị bỏ).
    titles: Vec<TitleEdit>,
    quest: Option<QuestSummary>,
}

#[derive(Debug, Serialize, ToSchema)]
pub(crate) struct Edited {
    before: Summary,
    after: Summary,
    kicked: bool,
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
        kim: c.kim,
        fame: c.fame,
        title: c.title,
        title_until: c.title_until,
        titles: game_core::titles::book(p, 0)
            .into_iter()
            .map(|t| TitleEdit {
                title: t.title,
                until: t.until,
            })
            .collect(),
        quest: quest.and_then(|id| {
            p.quests
                .iter()
                .find(|q| q.quest_id == id)
                .map(|q| QuestSummary {
                    id: q.quest_id,
                    step: q.step,
                    progress: q.progress,
                    done: q.done,
                })
        }),
    }
}

/// Kiểm phần không cần đọc nhân vật.
pub(crate) fn check_edit(cat: &game_core::data::Catalog, r: &EditReq) -> Result<(), ApiError> {
    let any = r.level.is_some()
        || r.add_exp.is_some()
        || r.map.is_some()
        || r.x.is_some()
        || r.y.is_some()
        || r.quest.is_some()
        || r.xu.is_some()
        || r.kim.is_some()
        || r.fame.is_some()
        || r.title.is_some()
        || r.title_until.is_some()
        || r.grant_titles.as_ref().is_some_and(|v| !v.is_empty())
        || r.remove_titles.as_ref().is_some_and(|v| !v.is_empty());
    if !any {
        return Err(ApiError::invalid(AdminError::NothingToEdit));
    }
    if let Some(l) = r.level {
        if l == 0 || l > cat.max_level() {
            return Err(ApiError::invalid(AdminError::LevelRange {
                max: cat.max_level().into(),
            }));
        }
    }
    if let Some(e) = r.add_exp {
        // Tổng EXP từ cấp 1 lên cấp tối đa, theo cùng bảng `gain_exp` dùng (kể cả đường dự phòng khi thiếu bảng).
        let max = (1..cat.max_level())
            .map(|l| cat.exp_to_next(l))
            .sum::<u64>()
            .max(1);
        if e == 0 || e > max {
            return Err(ApiError::invalid(AdminError::ExpRange { max }));
        }
    }
    if let Some(m) = r.map {
        let Some(def) = cat.map(m) else {
            return Err(ApiError::invalid(AdminError::NoMap { id: m.into() }));
        };
        let (Some(x), Some(y)) = (r.x, r.y) else {
            return Err(ApiError::invalid(AdminError::NeedXY));
        };
        if x >= def.width || y >= def.height {
            return Err(ApiError::invalid(AdminError::OutsideMapSize {
                map: def.name.clone(),
                width: def.width.into(),
                height: def.height.into(),
            }));
        }
    }
    if let Some(q) = r.quest {
        let Some(def) = cat.quest(q.id) else {
            return Err(ApiError::invalid(AdminError::NoQuest { id: q.id.into() }));
        };
        if q.step as usize > def.steps.len() {
            return Err(ApiError::invalid(AdminError::QuestSteps {
                quest: def.name.clone(),
                steps: def.steps.len() as u64,
            }));
        }
        if let Some(s) = def.steps.get(q.step as usize) {
            if s.need() > 0 && q.progress > s.need() {
                return Err(ApiError::invalid(AdminError::ProgressMax {
                    max: s.need().into(),
                }));
            }
        }
    }
    if r.fame.is_some_and(|f| f > game_core::titles::FAME_MAX) {
        return Err(ApiError::invalid(AdminError::FameRange {
            max: game_core::titles::FAME_MAX.into(),
        }));
    }
    // Mã danh hiệu kiểm ở `apply_titles`: cần sổ của nhân vật (danh hiệu đang có mà thẻ đã bị bỏ khỏi cấu hình vẫn sửa được).
    let grants = r.grant_titles.as_deref().unwrap_or_default();
    for u in r
        .title_until
        .into_iter()
        .chain(grants.iter().map(|g| g.until))
    {
        if u == 0 {
            return Err(ApiError::invalid(AdminError::NeedTitleUntil));
        }
        if u > i64::MAX as u64 {
            return Err(ApiError::invalid(AdminError::TitleUntilTooLarge));
        }
    }
    for (v, c) in [(r.xu, Currency::Xu), (r.kim, Currency::Kim)] {
        if v.is_some_and(|v| v > i64::MAX as u64) {
            return Err(ApiError::invalid(AdminError::MoneyTooLarge {
                currency: game_i18n::vi(&c),
            }));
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
    apply_titles(cat, p, r)?;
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
    if let Some(e) = r.add_exp {
        game_core::characters::gain_exp(c, e, cat);
    }
    if r.map.is_some() || r.x.is_some() || r.y.is_some() {
        let map = r.map.unwrap_or(c.map);
        let (x, y) = (r.x.unwrap_or(c.x), r.y.unwrap_or(c.y));
        if !cat.inside(map, x, y) {
            return Err(ApiError::invalid(AdminError::OutsideMap));
        }
        (c.map, c.x, c.y) = (map, x, y);
        game_server::admin_support::land(cat, layouts, c);
        // Lần vào game sau đứng đúng chỗ này, không rơi từ mép trên bản đồ.
        c.keep_spot = true;
    }
    if let Some(v) = r.xu {
        c.xu = v;
    }
    if let Some(v) = r.kim {
        c.kim = v;
    }
    if let Some(v) = r.fame {
        c.fame = v;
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
    // Cộng EXP như trận: lên cấp chỉ nâng HP tối đa, không hồi đầy.
    if r.level.is_some() {
        game_core::stats::refill(cat, p);
    }
    game_core::stats::clamp(cat, p);
    Ok(())
}

/// Phần Sổ danh hiệu của lệnh sửa, theo thứ tự: bỏ (`removeTitles`), cấp hay đổi hạn (`grantTitles`), rồi danh hiệu đang
/// đeo (`title`, `titleUntil`). Sổ và danh hiệu đang đeo luôn khớp nhau (`game_core::titles`).
///
/// Mã cấp hay đeo phải là `title` của một thẻ `[[arena.titles]]`, hoặc đang có trong sổ của nhân vật (thẻ đã bị bỏ khỏi cấu
/// hình thì danh hiệu đang có vẫn đổi hạn, đeo được).
fn apply_titles(
    cat: &game_core::data::Catalog,
    p: &mut Player,
    r: &EditReq,
) -> Result<(), ApiError> {
    use game_core::titles;
    for &t in r.remove_titles.as_deref().unwrap_or_default() {
        if !titles::remove(p, t) {
            return Err(ApiError::invalid(AdminError::TitleNotInBook {
                id: t.into(),
            }));
        }
    }
    let known = |p: &Player, t: u32| {
        titles::is_title(cat, t) || titles::book(p, 0).iter().any(|row| row.title == t)
    };
    for g in r.grant_titles.as_deref().unwrap_or_default() {
        if !known(p, g.title) {
            return Err(ApiError::invalid(AdminError::NoTitle {
                id: g.title.into(),
            }));
        }
        titles::set_until(p, g.title, g.until);
    }
    match (r.title, r.title_until) {
        (Some(0), _) => {
            titles::set_worn(p, 0);
        }
        (Some(t), until) => {
            if !known(p, t) {
                return Err(ApiError::invalid(AdminError::NoTitle { id: t.into() }));
            }
            if let Some(u) = until {
                titles::set_until(p, t, u);
            }
            if !titles::set_worn(p, t) {
                return Err(ApiError::invalid(AdminError::NeedTitleUntil));
            }
        }
        (None, Some(u)) => {
            let worn = p.character.title;
            if worn == 0 {
                return Err(ApiError::invalid(AdminError::NoWornTitle));
            }
            titles::set_until(p, worn, u);
        }
        (None, None) => {}
    }
    Ok(())
}

/// Sửa cấp, vị trí, tiền, bước nhiệm vụ (khi offline, hay `kick: true` để đẩy ra rồi sửa).
#[utoipa::path(patch, path = "/players/{id}", tag = "Người chơi",
    params(("id" = i64, Path, description = "Mã nhân vật")),
    request_body = EditReq,
    responses(
        (status = 200, body = ApiResponse<Edited>),
        (status = 404, description = "Không có nhân vật", body = ApiErrorBody),
        (status = 409, description = "Đang online mà không có kick", body = ApiErrorBody),
    ))]
pub(crate) async fn edit(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Extension(caller): Extension<Caller>,
    PathArg(id): PathArg<i64>,
    Body(req): Body<EditReq>,
) -> ApiResult<Edited> {
    let r = async {
        // Đặt tiền (kể cả giảm): Tặng đồ/tiền; bị từ chối cũng vào lịch sử thao tác.
        if req.xu.is_some() || req.kim.is_some() {
            caller.require(Perm::Gift)?;
        }
        let cat = a.shared.cat();
        check_edit(&cat, &req)?;
        let layouts = a.shared.layouts.clone();
        let quest = req.quest.map(|q| q.id);
        let ((before, after), kicked) = update_offline(&a, id, req.kick, |p| {
            let before = summary(p, quest);
            apply_edit(&cat, &layouts, p, &req)?;
            Ok((before, summary(p, quest)))
        })
        .await?;
        Ok(Edited {
            before,
            after,
            kicked,
        })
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

/// Sửa thẳng một nhân vật (docs/rules/admin.md#sửa-người-đang-online): đang online thì cần `kick` (đẩy ra, chờ
/// rời game); giữ chỗ trong presence suốt lúc sửa. `f` lỗi thì nhân vật giữ nguyên. Đồ, tiền đổi ghi lịch sử nguồn
/// `admin`. Trả kết quả của `f` và có phải đẩy ra không.
///
/// Trước khi đẩy ra, `f` chạy thử trên bản đã lưu của nhân vật: lệnh không qua kiểm (toạ độ ngoài bản đồ, túi không đủ
/// ô, ô đã đổi…) thì trả lỗi mà không đẩy ai. Còn một khe nhỏ: người chơi đổi túi trong lúc bị đẩy ra (nhặt đồ, xếp lại
/// túi giữa lúc thử và lúc kết nối rời game) thì lần chạy thật vẫn có thể lỗi sau khi đã đẩy ra; khi đó nhân vật giữ
/// nguyên.
pub(crate) async fn update_offline<T: Send>(
    a: &Admin,
    id: i64,
    kick: bool,
    f: impl Fn(&mut Player) -> Result<T, ApiError> + Send + Sync,
) -> Result<(T, bool), ApiError> {
    update_player(a, id, kick, true, f).await
}

/// Như `update_offline`, nhưng không ghi lịch sử đồ: cho việc không thêm, không mất món nào (đổi cờ khoá). Ghi thì ra
/// một dòng mất và một dòng nhận, mà dòng mất lại [hoàn](../../../docs/rules/admin.md#hoàn-đồ) được thành món thứ hai.
pub(crate) async fn update_offline_unlogged<T: Send>(
    a: &Admin,
    id: i64,
    kick: bool,
    f: impl Fn(&mut Player) -> Result<T, ApiError> + Send + Sync,
) -> Result<(T, bool), ApiError> {
    update_player(a, id, kick, false, f).await
}

async fn update_player<T: Send>(
    a: &Admin,
    id: i64,
    kick: bool,
    log_items: bool,
    f: impl Fn(&mut Player) -> Result<T, ApiError> + Send + Sync,
) -> Result<(T, bool), ApiError> {
    let (_, stored) = exists(a, id).await?;
    let pr = a.shared.presence.clone();
    let mut kicked = false;
    if pr.is_online(id) {
        if !kick {
            return Err(ApiError::new(
                ErrorCode::PlayerOnline,
                &AdminError::PlayerOnline,
            ));
        }
        f(&mut stored.clone())?;
        match pr.kick(id, KICK_ADMIN).await {
            Some(false) => {
                return Err(ApiError::new(
                    ErrorCode::KickPending,
                    &AdminError::KickPending,
                ))
            }
            Some(true) => kicked = true,
            None => {}
        }
    }
    // Người chơi vào game lúc này phải chờ sửa xong.
    let Some(_hold) = pr.claim(id).await else {
        return Err(ApiError::text(ErrorCode::PlayerBusy, BUSY));
    };
    let mut outcome: Option<Result<T, ApiError>> = None;
    let mut deltas = Vec::new();
    let mut journal = Vec::new();
    let cat = a.shared.cat();
    a.shared
        .store
        .update_player(
            id,
            Box::new(|p| {
                let before = p.clone();
                match f(p) {
                    Ok(v) => {
                        use game_core::history::{diff, Holdings};
                        if log_items {
                            deltas = diff(&Holdings::of_player(&before), &Holdings::of_player(p));
                        }
                        journal = game_core::history::journal(&cat, &before, p, true, None);
                        outcome = Some(Ok(v));
                    }
                    Err(e) => {
                        *p = before;
                        outcome = Some(Err(e));
                    }
                }
            }),
        )
        .await?;
    a.shared
        .history
        .items(id, game_server::history::ADMIN, (a.shared.clock)(), deltas);
    a.shared
        .history
        .journal(id, game_server::history::ADMIN, (a.shared.clock)(), journal);
    let v = outcome.ok_or_else(|| ApiError::not_found(AdminError::NoCharacter { id }))??;
    Ok((v, kicked))
}

#[derive(Serialize, ToSchema)]
pub(crate) struct ListingRemoved {
    listing: ListingOut,
    /// Món đã về hòm thư người bán.
    mailed: bool,
}

/// Gỡ tin Chợ trời; món về hòm thư người bán.
#[utoipa::path(post, path = "/market/listings/{id}/remove", tag = "Chợ trời",
    params(("id" = u64, Path, description = "Mã tin")),
    responses(
        (status = 200, body = ApiResponse<ListingRemoved>),
        (status = 404, description = "Tin không còn trên Chợ trời", body = ApiErrorBody),
    ))]
pub(crate) async fn market_remove(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    PathArg(id): PathArg<u64>,
) -> ApiResult<ListingRemoved> {
    let r = async {
        let now = a.now();
        let Some((l, mail)) = a
            .shared
            .store
            .market_remove(&a.shared.cat(), id, now, game_i18n::translate_vi())
            .await?
        else {
            return Err(ApiError::not_found(AdminError::ListingGone));
        };
        if let Some(m) = &mail {
            game_server::admin_support::push_mail(&a.shared, l.seller_id, m);
        }
        Ok(ListingRemoved {
            listing: listing_out(&a.shared.cat(), &l, now),
            mailed: mail.is_some(),
        })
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
