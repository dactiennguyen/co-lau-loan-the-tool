//! Tài khoản quản trị (`docs/rules/admin.md#tài-khoản-quản-trị`): tên đăng nhập + mật khẩu băm PBKDF2-SHA256, loại tài
//! khoản (Super admin, Admin thường) và các quyền đã tích (`docs/rules/admin.md#vai-trò-và-quyền`,
//! `game_core::admin::perms`). Tài khoản đầu tiên tạo từ `GAME_ADMIN_USER` / `GAME_ADMIN_PASSWORD` lúc khởi động khi bảng
//! còn trống, là Super admin. Không xoá tài khoản (giữ tên trong lịch sử thao tác), chỉ khoá. Luôn còn ít nhất một Super
//! admin đang mở.

use axum::extract::State;
use axum::{Extension, Json};
use serde::{Deserialize, Serialize};
use serde_json::json;
use sha2::Sha256;
use subtle::ConstantTimeEq;
use utoipa::ToSchema;

use game_core::admin::perms::{self, Perm, PermGroup, PermInfo, PermSet, Role};
use game_core::admin::AdminError;
use game_storage::AdminAccount;
use strum::IntoEnumIterator;

use super::actions::{done, record};
use super::api::{ApiErrorBody, ApiResponse};
use super::auth::{Actor, Caller};
use super::error::{ApiError, ApiResult, Body, PathArg};
use super::Admin;

/// Số vòng PBKDF2 cho mật khẩu mới (mật khẩu cũ giữ số vòng đã lưu trong chuỗi băm).
pub const ITERATIONS: u32 = 210_000;
pub const USERNAME_MIN: usize = 3;
pub const USERNAME_MAX: usize = 32;
pub const PASSWORD_MIN: usize = 12;
pub const PASSWORD_MAX: usize = 128;
const SCHEME: &str = "pbkdf2_sha256";

pub fn normalize(username: &str) -> String {
    username.trim().to_lowercase()
}

/// Tên đã chữ thường: 3–32 ký tự `a–z 0–9 _ . -`.
pub fn check_username(u: &str) -> Result<(), AdminError> {
    let n = u.chars().count();
    if !(USERNAME_MIN..=USERNAME_MAX).contains(&n)
        || !u
            .chars()
            .all(|c| c.is_ascii_lowercase() || c.is_ascii_digit() || matches!(c, '_' | '.' | '-'))
    {
        return Err(AdminError::BadUsername {
            min: USERNAME_MIN as u64,
            max: USERNAME_MAX as u64,
        });
    }
    Ok(())
}

pub fn check_password(p: &str) -> Result<(), AdminError> {
    let n = p.chars().count();
    if !(PASSWORD_MIN..=PASSWORD_MAX).contains(&n) {
        return Err(AdminError::BadPassword {
            min: PASSWORD_MIN as u64,
            max: PASSWORD_MAX as u64,
        });
    }
    Ok(())
}

fn derive(password: &str, salt: &[u8], iterations: u32) -> [u8; 32] {
    let mut out = [0u8; 32];
    pbkdf2::pbkdf2_hmac::<Sha256>(password.as_bytes(), salt, iterations, &mut out);
    out
}

fn hex(b: &[u8]) -> String {
    b.iter().map(|x| format!("{x:02x}")).collect()
}

fn unhex(s: &str) -> Option<Vec<u8>> {
    if !s.len().is_multiple_of(2) {
        return None;
    }
    (0..s.len())
        .step_by(2)
        .map(|i| u8::from_str_radix(s.get(i..i + 2)?, 16).ok())
        .collect()
}

/// `pbkdf2_sha256$<vòng>$<muối hex>$<băm hex>`, muối 16 byte ngẫu nhiên.
pub fn hash_password(password: &str, iterations: u32) -> String {
    let mut salt = [0u8; 16];
    getrandom::fill(&mut salt).expect("hệ điều hành cấp số ngẫu nhiên");
    let h = derive(password, &salt, iterations);
    format!("{SCHEME}${iterations}${}${}", hex(&salt), hex(&h))
}

/// So trong thời gian hằng; chuỗi băm hỏng thì `false`.
pub fn verify_password(stored: &str, password: &str) -> bool {
    let mut parts = stored.split('$');
    let (Some(SCHEME), Some(iter), Some(salt), Some(hash), None) = (
        parts.next(),
        parts.next(),
        parts.next(),
        parts.next(),
        parts.next(),
    ) else {
        return false;
    };
    let (Ok(iter), Some(salt), Some(hash)) = (iter.parse::<u32>(), unhex(salt), unhex(hash)) else {
        return false;
    };
    if iter == 0 || hash.len() != 32 {
        return false;
    }
    derive(password, &salt, iter).ct_eq(&hash).into()
}

/// Chuỗi băm giả cùng số vòng: kiểm cả khi không có tài khoản, để thời gian trả lời không lộ tên nào có thật.
pub(crate) fn dummy_hash(iterations: u32) -> String {
    format!(
        "{SCHEME}${iterations}${}${}",
        "00".repeat(16),
        "00".repeat(32)
    )
}

/// Băm trong `spawn_blocking`, dùng chung semaphore băm với server game.
pub(crate) async fn hashed<T: Send + 'static>(
    a: &Admin,
    f: impl FnOnce() -> T + Send + 'static,
) -> Result<T, ApiError> {
    let _permit = a
        .shared
        .hashing
        .acquire()
        .await
        .map_err(|e| ApiError::server(format!("semaphore băm: {e:?}")))?;
    tokio::task::spawn_blocking(f)
        .await
        .map_err(|e| ApiError::server(format!("băm mật khẩu: {e:?}")))
}

impl Admin {
    /// Lúc khởi động: bảng trống thì tạo tài khoản đầu tiên từ `first` (`GAME_ADMIN_USER`, `GAME_ADMIN_PASSWORD`);
    /// bảng trống mà không có `first` là lỗi (server không chạy). Trả các dòng cần in.
    pub async fn bootstrap(&self, first: Option<(&str, &str)>) -> Result<Vec<String>, String> {
        let list = self
            .shared
            .store
            .admin_accounts()
            .await
            .map_err(|e| format!("Không đọc được tài khoản quản trị: {e:?}"))?;
        if !list.is_empty() {
            return Ok(match first {
                Some(_) => vec![format!(
                    "Đã có {} tài khoản quản trị: bỏ qua GAME_ADMIN_USER / GAME_ADMIN_PASSWORD (nên xoá mật khẩu khỏi .env)",
                    list.len()
                )],
                None => Vec::new(),
            });
        }
        let Some((user, password)) = first else {
            return Err(
                "Chưa có tài khoản quản trị: đặt GAME_ADMIN_USER và GAME_ADMIN_PASSWORD (mật khẩu ≥ 12 ký tự) rồi chạy lại; \
                 tạo xong thì xoá mật khẩu khỏi .env"
                    .into(),
            );
        };
        let user = normalize(user);
        check_username(&user).map_err(|e| format!("GAME_ADMIN_USER: {}", game_i18n::vi(&e)))?;
        check_password(password)
            .map_err(|e| format!("GAME_ADMIN_PASSWORD: {}", game_i18n::vi(&e)))?;
        let (pw, iterations) = (password.to_string(), self.iterations);
        let hash = hashed(self, move || hash_password(&pw, iterations))
            .await
            .map_err(|e| e.message)?;
        let now = self.now();
        let created = self
            .shared
            .store
            .admin_account_create(AdminAccount {
                id: 0,
                username: user.clone(),
                password_hash: hash,
                locked: false,
                created_at: now,
                last_login_at: None,
                password_changed_at: now,
                token_epoch: 0,
                role: Role::Super,
                perms: Vec::new(),
            })
            .await
            .map_err(|e| format!("Không tạo được tài khoản quản trị: {e:?}"))?;
        let r = Ok(json!({ "id": created, "username": user }));
        record(
            self,
            "system",
            "admin.bootstrap",
            Some(format!("admin:{user}")),
            &json!({ "username": user }),
            &r,
        )
        .await;
        Ok(vec![format!(
            "Đã tạo tài khoản quản trị đầu tiên \"{user}\" từ GAME_ADMIN_USER; nên xoá GAME_ADMIN_PASSWORD khỏi .env"
        )])
    }
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct AccountOut {
    pub id: u64,
    pub username: String,
    pub locked: bool,
    pub created_at: u64,
    pub last_login_at: Option<u64>,
    pub password_changed_at: u64,
    /// Số lần đăng nhập còn sống (refresh token chưa hết hạn).
    pub sessions: u64,
    /// Tài khoản của người đang gọi.
    pub me: bool,
    /// Loại tài khoản: `super` Super admin, `admin` Admin thường.
    #[schema(example = "admin")]
    pub role: &'static str,
    #[schema(example = "Admin thường")]
    pub role_name: String,
    /// Quyền thật (Super admin: mọi quyền; Admin thường: các quyền đã tích, Sửa kéo theo Xem).
    pub perms: Vec<&'static str>,
}

fn perms_of(acc: &AdminAccount) -> PermSet {
    perms::effective(acc.role, &acc.perms)
}

/// Đang mở và có quyền Quản lý tài khoản admin (chỉ Super admin).
fn manages(acc: &AdminAccount) -> bool {
    !acc.locked && perms_of(acc).contains(Perm::Accounts)
}

/// Có tài khoản nào khác `id` đang mở và quản lý được tài khoản không.
async fn other_manager(a: &Admin, id: u64) -> Result<bool, ApiError> {
    Ok(a.shared
        .store
        .admin_accounts()
        .await?
        .iter()
        .any(|x| x.id != id && manages(x)))
}

/// Số lần đăng nhập còn sống của từng tài khoản.
async fn live_sessions(a: &Admin) -> Result<std::collections::HashMap<u64, u64>, ApiError> {
    Ok(a.shared
        .store
        .admin_refresh_sessions(a.now())
        .await?
        .into_iter()
        .collect())
}

fn out(sessions: u64, acc: &AdminAccount, me: u64) -> AccountOut {
    AccountOut {
        id: acc.id,
        username: acc.username.clone(),
        locked: acc.locked,
        created_at: acc.created_at,
        last_login_at: acc.last_login_at,
        password_changed_at: acc.password_changed_at,
        sessions,
        me: acc.id == me,
        role: acc.role.code(),
        role_name: game_i18n::vi(&acc.role),
        perms: perms_of(acc).codes(),
    }
}

fn role_of(code: &str) -> Result<Role, ApiError> {
    Role::from_code(code).ok_or_else(|| {
        ApiError::invalid(AdminError::UnknownRole {
            role: code.chars().take(40).collect(),
        })
    })
}

async fn by_id(a: &Admin, id: u64) -> Result<AdminAccount, ApiError> {
    a.shared
        .store
        .admin_accounts()
        .await?
        .into_iter()
        .find(|x| x.id == id)
        .ok_or_else(|| ApiError::not_found(AdminError::NoAdminAccount { id }))
}

/// Mọi tài khoản quản trị (không bao giờ có mật khẩu hay chuỗi băm).
#[utoipa::path(get, path = "/admin-accounts", tag = "Tài khoản quản trị", operation_id = "admin_accounts_list",
    responses((status = 200, body = ApiResponse<Vec<AccountOut>>)))]
pub(crate) async fn list(
    State(a): State<Admin>,
    Extension(caller): Extension<Caller>,
) -> ApiResult<Vec<AccountOut>> {
    let rows = a.shared.store.admin_accounts().await?;
    let live = live_sessions(&a).await?;
    Ok(Json(
        rows.iter()
            .map(|x| out(live.get(&x.id).copied().unwrap_or(0), x, caller.account))
            .collect(),
    ))
}

#[derive(Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct CreateReq {
    /// 3–32 ký tự `a–z 0–9 _ . -` (chữ hoa đổi thành chữ thường).
    username: String,
    /// 12–128 ký tự.
    password: String,
    /// Loại tài khoản (`super`, `admin`); mặc định `admin` (Admin thường, Xem mọi nhóm). Tích quyền sau ở
    /// `PUT /admin-accounts/{id}/permissions`.
    #[serde(default)]
    role: Option<String>,
}

/// Tạo tài khoản quản trị (mặc định Admin thường, Xem mọi nhóm).
#[utoipa::path(post, path = "/admin-accounts", tag = "Tài khoản quản trị", operation_id = "admin_account_create", request_body = CreateReq,
    responses(
        (status = 200, body = ApiResponse<AccountOut>),
        (status = 409, description = "Tên đã có", body = ApiErrorBody),
    ))]
pub(crate) async fn create(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Extension(caller): Extension<Caller>,
    Body(req): Body<CreateReq>,
) -> ApiResult<AccountOut> {
    let username = normalize(&req.username);
    let r = async {
        check_username(&username).map_err(ApiError::invalid)?;
        let role = match &req.role {
            Some(r) => role_of(r)?,
            None => Role::Admin,
        };
        check_password(&req.password).map_err(ApiError::invalid)?;
        let (pw, iterations) = (req.password.clone(), a.iterations);
        let hash = hashed(&a, move || hash_password(&pw, iterations)).await?;
        let now = a.now();
        let acc = AdminAccount {
            id: 0,
            username: username.clone(),
            password_hash: hash,
            locked: false,
            created_at: now,
            last_login_at: None,
            password_changed_at: now,
            token_epoch: 0,
            role,
            perms: stored(role, role.defaults()),
        };
        let Some(id) = a.shared.store.admin_account_create(acc.clone()).await? else {
            return Err(ApiError::conflict(AdminError::UsernameTaken {
                username: username.clone(),
            }));
        };
        Ok(out(0, &AdminAccount { id, ..acc }, caller.account))
    }
    .await;
    done(
        &a,
        &actor,
        "admin.account.create",
        Some(format!("admin:{username}")),
        json!({ "username": username, "role": req.role.as_deref().unwrap_or(Role::Admin.code()) }),
        r,
    )
    .await
}

#[derive(Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct PatchReq {
    /// Khoá: không đăng nhập được, mọi phiên đang mở bị huỷ ngay.
    locked: bool,
}

/// Khoá hay mở một tài khoản. Không khoá được chính mình; luôn còn ít nhất một tài khoản đang mở, và một tài khoản đang
/// mở có quyền Quản lý tài khoản admin.
#[utoipa::path(patch, path = "/admin-accounts/{id}", tag = "Tài khoản quản trị", operation_id = "admin_account_lock",
    params(("id" = u64, Path, description = "Mã tài khoản")), request_body = PatchReq,
    responses(
        (status = 200, body = ApiResponse<AccountOut>),
        (status = 400, description = "Khoá chính mình", body = ApiErrorBody),
        (status = 404, description = "Không có tài khoản", body = ApiErrorBody),
        (status = 409, description = "Là tài khoản đang mở cuối cùng, hay tài khoản đang mở cuối cùng quản lý được tài khoản", body = ApiErrorBody),
    ))]
pub(crate) async fn patch(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Extension(caller): Extension<Caller>,
    PathArg(id): PathArg<u64>,
    Body(req): Body<PatchReq>,
) -> ApiResult<AccountOut> {
    // Lần lượt: hai người khoá nhau cùng lúc không làm khoá hết.
    let _guard = a.account_lock.lock().await;
    let mut target = None;
    let r = async {
        let acc = by_id(&a, id).await?;
        target = Some(acc.username.clone());
        if req.locked && acc.id == caller.account {
            return Err(ApiError::invalid(AdminError::CannotLockSelf));
        }
        if req.locked && !acc.locked {
            let open = a
                .shared
                .store
                .admin_accounts()
                .await?
                .iter()
                .filter(|x| !x.locked && x.id != acc.id)
                .count();
            if open == 0 {
                return Err(ApiError::conflict(AdminError::LastOpenAdmin));
            }
            if manages(&acc) && !other_manager(&a, acc.id).await? {
                return Err(ApiError::conflict(AdminError::LastAccountManager));
            }
        }
        a.shared.store.admin_account_lock(id, req.locked).await?;
        if req.locked {
            a.shared
                .store
                .admin_refresh_revoke_account(id, None)
                .await?;
        }
        let live = live_sessions(&a).await?.get(&id).copied().unwrap_or(0);
        Ok(out(
            live,
            &AdminAccount {
                locked: req.locked,
                ..acc
            },
            caller.account,
        ))
    }
    .await;
    let action = if req.locked {
        "admin.account.lock"
    } else {
        "admin.account.unlock"
    };
    let target = Some(format!(
        "admin:{}",
        target.unwrap_or_else(|| id.to_string())
    ));
    done(&a, &actor, action, target, json!({ "id": id }), r).await
}

#[derive(Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct ResetReq {
    /// Mật khẩu mới, 12–128 ký tự.
    password: String,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub(crate) struct ResetOut {
    id: u64,
    /// Số phiên của tài khoản đó vừa bị huỷ.
    closed_sessions: u64,
}

/// Đặt lại mật khẩu cho tài khoản khác (mọi phiên của tài khoản đó bị huỷ). Mật khẩu của mình đổi ở `POST /auth/password`.
#[utoipa::path(post, path = "/admin-accounts/{id}/password", tag = "Tài khoản quản trị", operation_id = "admin_account_reset_password",
    params(("id" = u64, Path, description = "Mã tài khoản")), request_body = ResetReq,
    responses(
        (status = 200, body = ApiResponse<ResetOut>),
        (status = 400, description = "Mật khẩu sai dạng, hay là tài khoản của mình", body = ApiErrorBody),
        (status = 404, description = "Không có tài khoản", body = ApiErrorBody),
    ))]
pub(crate) async fn reset_password(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Extension(caller): Extension<Caller>,
    PathArg(id): PathArg<u64>,
    Body(req): Body<ResetReq>,
) -> ApiResult<ResetOut> {
    let mut target = None;
    let r = async {
        let acc = by_id(&a, id).await?;
        target = Some(acc.username.clone());
        if acc.id == caller.account {
            return Err(ApiError::invalid(AdminError::OwnPasswordElsewhere));
        }
        check_password(&req.password).map_err(ApiError::invalid)?;
        let (pw, iterations) = (req.password.clone(), a.iterations);
        let hash = hashed(&a, move || hash_password(&pw, iterations)).await?;
        a.shared
            .store
            .admin_account_password(id, &hash, a.now())
            .await?;
        let closed = a
            .shared
            .store
            .admin_refresh_revoke_account(id, None)
            .await?;
        Ok(ResetOut {
            id,
            closed_sessions: closed,
        })
    }
    .await;
    let target = Some(format!(
        "admin:{}",
        target.unwrap_or_else(|| id.to_string())
    ));
    // Không bao giờ ghi mật khẩu vào lịch sử.
    done(
        &a,
        &actor,
        "admin.account.password",
        target,
        json!({ "id": id }),
        r,
    )
    .await
}

#[derive(Deserialize, ToSchema)]
#[serde(deny_unknown_fields)]
pub(crate) struct AccessReq {
    /// Loại tài khoản: `super` Super admin, `admin` Admin thường.
    #[schema(example = "admin")]
    role: String,
    /// Quyền tích cho Admin thường (mã như `commands.edit`, `gift`); Sửa kéo theo Xem, `accounts` bị bỏ (chỉ Super
    /// admin có). Không gửi hay `null`: Xem mọi nhóm. Super admin bỏ qua ô này.
    #[serde(default)]
    perms: Option<Vec<String>>,
}

/// Quyền lưu vào database: Super admin không lưu gì (luôn mọi quyền), Admin thường lưu quyền thật (đã thêm Xem, bỏ
/// Quản lý tài khoản admin).
fn stored(role: Role, want: PermSet) -> Vec<Perm> {
    match role {
        Role::Super => Vec::new(),
        Role::Admin => perms::effective(role, &want.iter().collect::<Vec<_>>())
            .iter()
            .collect(),
    }
}

/// Loại tài khoản và quyền thật (ghi vào lịch sử thao tác: trước → sau).
fn access_json(role: Role, perms: &[Perm]) -> serde_json::Value {
    json!({
        "role": role.code(),
        "perms": perms::effective(role, perms).codes(),
    })
}

/// Đổi loại tài khoản và quyền tích của một tài khoản (cả của mình). Từ chối khi làm không còn Super admin nào đang mở.
/// Có hiệu lực ngay với request sau của tài khoản đó.
#[utoipa::path(put, path = "/admin-accounts/{id}/permissions", tag = "Tài khoản quản trị", operation_id = "admin_account_permissions",
    params(("id" = u64, Path, description = "Mã tài khoản")), request_body = AccessReq,
    responses(
        (status = 200, body = ApiResponse<AccountOut>),
        (status = 400, description = "Loại tài khoản hay mã quyền lạ", body = ApiErrorBody),
        (status = 404, description = "Không có tài khoản", body = ApiErrorBody),
        (status = 409, description = "Không còn Super admin nào đang mở", body = ApiErrorBody),
    ))]
pub(crate) async fn permissions(
    State(a): State<Admin>,
    Extension(actor): Extension<Actor>,
    Extension(caller): Extension<Caller>,
    PathArg(id): PathArg<u64>,
    Body(req): Body<AccessReq>,
) -> ApiResult<AccountOut> {
    // Lần lượt với khoá, mở: hai người cùng bỏ quyền của nhau không làm mất hết người quản lý.
    let _guard = a.account_lock.lock().await;
    let mut target = None;
    let mut change = None;
    let r = async {
        let acc = by_id(&a, id).await?;
        target = Some(acc.username.clone());
        let role = role_of(&req.role)?;
        let want = match &req.perms {
            None => role.defaults(),
            Some(codes) => codes
                .iter()
                .map(|c| {
                    Perm::from_code(c).ok_or_else(|| {
                        ApiError::invalid(AdminError::UnknownPerm {
                            perm: c.chars().take(40).collect(),
                        })
                    })
                })
                .collect::<Result<PermSet, _>>()?,
        };
        let kept = stored(role, want);
        let after = AdminAccount {
            role,
            perms: kept.clone(),
            ..acc.clone()
        };
        if manages(&acc) && !manages(&after) && !other_manager(&a, acc.id).await? {
            return Err(ApiError::conflict(AdminError::LastAccountManager));
        }
        a.shared.store.admin_account_access(id, role, &kept).await?;
        change = Some(json!({
            "before": access_json(acc.role, &acc.perms),
            "after": access_json(role, &kept),
        }));
        let live = live_sessions(&a).await?.get(&id).copied().unwrap_or(0);
        Ok(out(live, &after, caller.account))
    }
    .await;
    let target = Some(format!(
        "admin:{}",
        target.unwrap_or_else(|| id.to_string())
    ));
    // Lịch sử: trước → sau (không phải dòng tài khoản trả về).
    let logged = match (&r, change) {
        (Ok(_), Some(c)) => Ok(c),
        (Err(e), _) => Err(e.clone()),
        (Ok(_), None) => Ok(json!({})),
    };
    record(
        &a,
        &actor.0,
        "admin.account.permissions",
        target,
        &json!({ "id": id, "role": req.role, "perms": req.perms }),
        &logged,
    )
    .await;
    r.map(Json)
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct RoleOut {
    #[schema(example = "admin")]
    pub id: &'static str,
    #[schema(example = "Admin thường")]
    pub name: String,
    pub description: String,
    /// Quyền lúc mới tạo (Admin thường: Xem mọi nhóm).
    pub perms: Vec<&'static str>,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct GroupOut {
    #[schema(example = "world")]
    pub id: &'static str,
    #[schema(example = "Thế giới")]
    pub name: String,
    /// Mã quyền Xem.
    #[schema(example = "world.view")]
    pub view: &'static str,
    /// Mã quyền Sửa; `null` khi nhóm chỉ có Xem.
    #[schema(example = "world.edit")]
    pub edit: Option<&'static str>,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct SpecialOut {
    #[schema(example = "gift")]
    pub id: &'static str,
    #[schema(example = "Tặng đồ/tiền")]
    pub name: String,
    pub description: String,
}

#[derive(Serialize, ToSchema)]
#[serde(rename_all = "camelCase")]
pub struct RolesOut {
    pub roles: Vec<RoleOut>,
    /// Nhóm theo thứ tự menu.
    pub groups: Vec<GroupOut>,
    /// Quyền riêng tích được: `gift` (Quản lý tài khoản admin chỉ Super admin có, không nằm ở đây).
    pub special: Vec<SpecialOut>,
}

/// Loại tài khoản, nhóm quyền và quyền riêng tích được (cho màn Tài khoản quản trị).
#[utoipa::path(get, path = "/admin-accounts/roles", tag = "Tài khoản quản trị", operation_id = "admin_account_roles",
    responses((status = 200, body = ApiResponse<RolesOut>)))]
pub(crate) async fn roles() -> Json<RolesOut> {
    Json(RolesOut {
        roles: Role::iter()
            .map(|r| RoleOut {
                id: r.code(),
                name: game_i18n::vi(&r),
                description: game_i18n::vi(&r.info()),
                perms: r.defaults().codes(),
            })
            .collect(),
        groups: PermGroup::iter()
            .map(|g| GroupOut {
                id: g.code(),
                name: game_i18n::vi(&g),
                view: g.view().code(),
                edit: g.edit().map(Perm::code),
            })
            .collect(),
        special: perms::grantable()
            .filter(|p| p.group().is_none())
            .map(|p| SpecialOut {
                id: p.code(),
                name: game_i18n::vi(&p),
                description: PermInfo::of(p)
                    .map(|i| game_i18n::vi(&i))
                    .unwrap_or_default(),
            })
            .collect(),
    })
}
