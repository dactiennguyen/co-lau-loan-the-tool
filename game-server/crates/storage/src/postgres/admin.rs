//! Phần quản trị của `PgStore` (`crate::admin`, migration 0018).

use sqlx::Row;

use game_core::action::Translate;
use game_core::admin::perms::{Perm, Role};
use game_core::data::Catalog;
use game_core::friends::Friend;
use game_core::market::removed_mail;
use game_core::model::{Account, Player};

use super::market::{close, listing_row, LISTING_COLUMNS};
use super::{account_row, backend, big, load_player, mail, PgStore, ACCOUNT_COLUMNS};
use crate::admin::*;
use crate::{BoxFuture, StoreError};

/// Trạng thái tin Chợ trời khi quản trị viên gỡ (migration 0018).
const REMOVED: i16 = 4;

fn until_db(t: u64) -> i64 {
    t.min(i64::MAX as u64) as i64
}

const ADMIN_ACCOUNT_COLUMNS: &str =
    "id, username, password_hash, locked, created_at, last_login_at, password_changed_at, \
     token_epoch, role, perms";

/// Mã quyền đọc từ database: mã lạ (quyền đã bỏ) thì bỏ qua.
fn perms_of(codes: Vec<String>) -> Vec<Perm> {
    codes.iter().filter_map(|c| Perm::from_code(c)).collect()
}

fn perm_codes(perms: &[Perm]) -> Vec<&'static str> {
    perms.iter().map(|p| p.code()).collect()
}

fn admin_account_row(r: &sqlx::postgres::PgRow) -> AdminAccount {
    AdminAccount {
        id: r.get::<i64, _>("id") as u64,
        username: r.get("username"),
        password_hash: r.get("password_hash"),
        locked: r.get("locked"),
        created_at: r.get::<i64, _>("created_at") as u64,
        last_login_at: r.get::<Option<i64>, _>("last_login_at").map(|t| t as u64),
        password_changed_at: r.get::<i64, _>("password_changed_at") as u64,
        token_epoch: r.get::<i64, _>("token_epoch") as u64,
        role: Role::from_code(r.get::<&str, _>("role")).unwrap_or(Role::Admin),
        perms: perms_of(r.get("perms")),
    }
}

const REFRESH_COLUMNS: &str = "id, account_id, family, token_hash, created_at, expires_at, used_at";

fn refresh_row(r: &sqlx::postgres::PgRow) -> AdminRefresh {
    AdminRefresh {
        id: r.get::<i64, _>("id") as u64,
        account_id: r.get::<i64, _>("account_id") as u64,
        family: r.get("family"),
        token_hash: r.get("token_hash"),
        created_at: r.get::<i64, _>("created_at") as u64,
        expires_at: r.get::<i64, _>("expires_at") as u64,
        used_at: r.get::<Option<i64>, _>("used_at").map(|t| t as u64),
    }
}

impl AdminStore for PgStore {
    fn audit(&self, e: AuditEntry) -> BoxFuture<'_, Result<u64, StoreError>> {
        Box::pin(async move {
            let id = sqlx::query_scalar::<_, i64>(
                "INSERT INTO admin_audit (at, actor, action, target, request, result, ok)
                 VALUES ($1, $2, $3, $4, $5::jsonb, $6::jsonb, $7) RETURNING id",
            )
            .bind(big(e.at))
            .bind(&e.actor)
            .bind(&e.action)
            .bind(&e.target)
            .bind(&e.request)
            .bind(&e.result)
            .bind(e.ok)
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            Ok(id as u64)
        })
    }

    fn audit_list<'a>(
        &'a self,
        f: &'a AuditFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<AuditPage, StoreError>> {
        Box::pin(async move {
            // Tên lệnh và người làm luôn chữ thường (`like_prefix` hạ chữ thường và thoát `%`, `_`).
            const WHERE: &str = "action LIKE $1 AND actor LIKE $2 AND ($3 = '' OR target = $3)
                 AND ($4::bool IS NULL OR ok = $4) AND ($5::bigint IS NULL OR at >= $5)
                 AND ($6::bigint IS NULL OR at < $6)";
            let (action, actor) = (like_prefix(&f.action), like_prefix(&f.actor));
            let (from, to) = (f.from.map(big), f.to.map(big));
            let total = sqlx::query_scalar::<_, i64>(&format!(
                "SELECT count(*) FROM admin_audit WHERE {WHERE}"
            ))
            .bind(&action)
            .bind(&actor)
            .bind(&f.target)
            .bind(f.ok)
            .bind(from)
            .bind(to)
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            let rows = sqlx::query(&format!(
                "SELECT id, at, actor, action, target, request::text AS request, result::text AS result, ok
                 FROM admin_audit WHERE {WHERE} ORDER BY id DESC LIMIT $7 OFFSET $8"
            ))
            .bind(&action)
            .bind(&actor)
            .bind(&f.target)
            .bind(f.ok)
            .bind(from)
            .bind(to)
            .bind(limit.min(AUDIT_MAX) as i64)
            .bind(offset.min(i64::MAX as usize) as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            let rows = rows
                .iter()
                .map(|r| AuditEntry {
                    id: r.get::<i64, _>("id") as u64,
                    at: r.get::<i64, _>("at").max(0) as u64,
                    actor: r.get("actor"),
                    action: r.get("action"),
                    target: r.get("target"),
                    request: r.get("request"),
                    result: r.get("result"),
                    ok: r.get("ok"),
                })
                .collect();
            Ok(AuditPage {
                rows,
                total: total.max(0) as u64,
            })
        })
    }

    fn search<'a>(
        &'a self,
        f: &'a PlayerFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<SearchPage, StoreError>> {
        Box::pin(async move {
            let like = like_folded(f.query.trim());
            // Tài khoản chưa tạo nhân vật có c.* NULL: ô lọc theo nhân vật (cấp, bản đồ, hệ, tiền, tập mã) thành NULL
            // nên không khớp, trừ khi ô đó bỏ trống. $19: 0 chỉ có nhân vật, 1 chỉ chưa tạo, 2 cả hai. Tập mã ($5) phải đòi
            // c.id có: `NULL = ANY('{}')` ra false chứ không NULL, nên online=false lúc không ai online từng khớp cả tài khoản.
            const WHERE: &str = "($19::smallint = 2 OR (c.id IS NULL) = ($19::smallint = 1))
                 AND (admin_fold(COALESCE(c.username, a.username)) LIKE $1 OR admin_fold(c.name) LIKE $1)
                 AND ($2::int IS NULL OR c.level >= $2) AND ($3::int IS NULL OR c.level <= $3)
                 AND ($4::int IS NULL OR c.map_id = $4)
                 AND ($5::bigint[] IS NULL OR (c.id IS NOT NULL AND (c.id = ANY($5)) <> $6))
                 AND ($7::smallint IS NULL OR c.element = $7)
                 AND ($8::bigint IS NULL OR c.xu >= $8) AND ($9::bigint IS NULL OR c.xu <= $9)
                 AND ($10::bigint IS NULL OR c.kim >= $10) AND ($11::bigint IS NULL OR c.kim <= $11)
                 AND ($12::bigint IS NULL OR c.gold_bar >= $12) AND ($13::bigint IS NULL OR c.gold_bar <= $13)
                 AND ($14::smallint IS NULL OR COALESCE(d.platform, 0::smallint) = $14)
                 AND ($15::text IS NULL OR COALESCE(c.username, a.username) IN
                      (SELECT l.username FROM login_log l WHERE l.ip = $15 AND l.result IN ('ok', 'token')))
                 AND ($16::bool IS NULL OR (COALESCE(a.locked_until, 0) > $17) = $16)
                 AND ($18::bool IS NULL OR COALESCE(a.clone, false) = $18)";
            const FROM: &str = "characters c
                 FULL JOIN accounts a ON a.username = c.username
                 LEFT JOIN device_reports d ON d.character_id = c.id";
            // Tài khoản chưa có nhân vật xếp sau cùng, theo tên đăng nhập.
            let order = match f.sort {
                PlayerSort::Id => "",
                PlayerSort::LevelDesc => "c.level DESC NULLS LAST,",
                PlayerSort::LevelAsc => "c.level NULLS LAST,",
                PlayerSort::XuDesc => "c.xu DESC NULLS LAST,",
                PlayerSort::XuAsc => "c.xu NULLS LAST,",
                PlayerSort::KimDesc => "c.kim DESC NULLS LAST,",
                PlayerSort::KimAsc => "c.kim NULLS LAST,",
                PlayerSort::GoldBarDesc => "c.gold_bar DESC NULLS LAST,",
                PlayerSort::GoldBarAsc => "c.gold_bar NULLS LAST,",
            };
            let scope: i16 = match f.characters {
                CharacterScope::With => 0,
                CharacterScope::Without => 1,
                CharacterScope::Any => 2,
            };
            let lv = |v: Option<u16>| v.map(i32::from);
            let n = |v: Option<u64>| v.map(big);
            macro_rules! binds {
                ($q:expr) => {
                    $q.bind(&like)
                        .bind(lv(f.min_level))
                        .bind(lv(f.max_level))
                        .bind(lv(f.map))
                        .bind(&f.ids)
                        .bind(f.exclude)
                        .bind(f.element.map(i16::from))
                        .bind(n(f.xu.min))
                        .bind(n(f.xu.max))
                        .bind(n(f.kim.min))
                        .bind(n(f.kim.max))
                        .bind(n(f.gold_bar.min))
                        .bind(n(f.gold_bar.max))
                        .bind(f.platform.map(i16::from))
                        .bind(&f.ip)
                        .bind(f.locked)
                        .bind(big(f.now))
                        .bind(f.clone)
                        .bind(scope)
                };
            }
            let total = binds!(sqlx::query_scalar::<_, i64>(&format!(
                "SELECT count(*) FROM {FROM} WHERE {WHERE}"
            )))
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            let rows = binds!(sqlx::query(&format!(
                "SELECT c.id, c.name, c.level, c.map_id, COALESCE(c.username, a.username) AS username,
                        c.element, c.xu, c.kim, c.gold_bar, a.locked_until,
                        COALESCE(a.clone, false) AS clone, COALESCE(d.platform, 0::smallint) AS platform
                 FROM {FROM} WHERE {WHERE}
                 ORDER BY {order} c.id NULLS LAST, COALESCE(c.username, a.username) LIMIT $20 OFFSET $21"
            )))
            .bind(limit.min(LIST_MAX) as i64)
            .bind(offset.min(i64::MAX as usize) as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            // Tài khoản chưa tạo nhân vật: mọi cột c.* là NULL.
            let u = |r: &sqlx::postgres::PgRow, c: &str| {
                r.get::<Option<i64>, _>(c).unwrap_or(0).max(0) as u64
            };
            let int = |r: &sqlx::postgres::PgRow, c: &str| r.get::<Option<i32>, _>(c).unwrap_or(0);
            Ok(SearchPage {
                rows: rows
                    .iter()
                    .map(|r| SearchRow {
                        character_id: r.get("id"),
                        name: r.get::<Option<String>, _>("name").unwrap_or_default(),
                        level: int(r, "level") as u16,
                        map: int(r, "map_id") as u16,
                        username: r.get("username"),
                        element: r.get::<Option<i16>, _>("element").unwrap_or(0) as u8,
                        xu: u(r, "xu"),
                        kim: u(r, "kim"),
                        gold_bar: u(r, "gold_bar"),
                        locked_until: r
                            .get::<Option<i64>, _>("locked_until")
                            .map(|t| t.max(0) as u64),
                        clone: r.get("clone"),
                        platform: r.get::<i16, _>("platform") as u8,
                    })
                    .collect(),
                total: total.max(0) as u64,
            })
        })
    }

    fn player(&self, id: i64) -> BoxFuture<'_, Result<Option<(Account, Player)>, StoreError>> {
        Box::pin(async move {
            let mut db = self.pool().acquire().await.map_err(backend)?;
            let Some(p) = load_player(&mut db, id, false).await? else {
                return Ok(None);
            };
            let row = sqlx::query(&format!(
                "SELECT {ACCOUNT_COLUMNS} FROM accounts WHERE username = $1"
            ))
            .bind(&p.character.username)
            .fetch_optional(&mut *db)
            .await
            .map_err(backend)?;
            match row {
                Some(r) => Ok(Some((account_row(&r)?, p))),
                None => Ok(None),
            }
        })
    }

    fn lock<'a>(
        &'a self,
        username: &'a str,
        until: u64,
        reason: &'a str,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(backend)?;
            let r = sqlx::query(
                "UPDATE accounts SET locked_until = $2, lock_reason = $3 WHERE username = $1",
            )
            .bind(username)
            .bind(until_db(until))
            .bind(reason)
            .execute(&mut *tx)
            .await
            .map_err(backend)?;
            super::login_tokens::forget_devices(&mut tx, username).await?;
            tx.commit().await.map_err(backend)?;
            Ok(r.rows_affected() > 0)
        })
    }

    fn set_clone<'a>(
        &'a self,
        username: &'a str,
        clone: bool,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query("UPDATE accounts SET clone = $2 WHERE username = $1")
                .bind(username)
                .bind(clone)
                .execute(self.pool())
                .await
                .map_err(backend)?;
            Ok(r.rows_affected() > 0)
        })
    }

    fn unlock<'a>(&'a self, username: &'a str) -> BoxFuture<'a, Result<bool, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "UPDATE accounts SET locked_until = NULL, lock_reason = NULL WHERE username = $1",
            )
            .bind(username)
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.rows_affected() > 0)
        })
    }

    fn set_password<'a>(
        &'a self,
        username: &'a str,
        salt: [u8; 16],
        hash: [u8; 32],
        iterations: u32,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(backend)?;
            let r = sqlx::query(
                "UPDATE accounts SET salt = $2, hash = $3, iterations = $4 WHERE username = $1",
            )
            .bind(username)
            .bind(&salt[..])
            .bind(&hash[..])
            .bind(iterations as i32)
            .execute(&mut *tx)
            .await
            .map_err(backend)?;
            super::login_tokens::forget_devices(&mut tx, username).await?;
            tx.commit().await.map_err(backend)?;
            Ok(r.rows_affected() > 0)
        })
    }

    fn quest_steps(&self) -> BoxFuture<'_, Result<Vec<QuestStep>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT quest_id, step, count(*) AS n FROM character_quests WHERE NOT done
                 GROUP BY quest_id, step ORDER BY n DESC, quest_id, step",
            )
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| QuestStep {
                    quest_id: r.get::<i32, _>("quest_id") as u32,
                    step: r.get::<i16, _>("step") as u8,
                    players: r.get::<i64, _>("n") as u32,
                })
                .collect())
        })
    }

    fn market_all<'a>(
        &'a self,
        f: &'a ListingFilter,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<ListingPage, StoreError>> {
        Box::pin(async move {
            const WHERE: &str = "status = 0 AND ($1::int IS NULL OR item_id = $1)
                 AND admin_fold(seller_name) LIKE $2
                 AND ($3::bigint IS NULL OR price >= $3) AND ($4::bigint IS NULL OR price <= $4)
                 AND ($5::bool IS NULL OR (expires_at <= $6) = $5)
                 AND ($7::smallint IS NULL OR currency = $7)";
            // Tin Xu trước rồi tin Kim (như Chợ trời trong game, `market::sort_listings`).
            let order = match f.sort {
                ListingSort::Newest => "id DESC",
                ListingSort::PriceAsc => "currency, price, id DESC",
                ListingSort::PriceDesc => "currency, price DESC, id DESC",
            };
            let currency = f.currency.map(|c| c as i16);
            let item = f.item.map(|i| i.min(i32::MAX as u32) as i32);
            let seller = like_folded(f.seller.trim());
            let (lo, hi) = (f.min_price.map(big), f.max_price.map(big));
            let total = sqlx::query_scalar::<_, i64>(&format!(
                "SELECT count(*) FROM market_listings WHERE {WHERE}"
            ))
            .bind(item)
            .bind(&seller)
            .bind(lo)
            .bind(hi)
            .bind(f.expired)
            .bind(big(f.now))
            .bind(currency)
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            let rows = sqlx::query(&format!(
                "SELECT {LISTING_COLUMNS} FROM market_listings WHERE {WHERE}
                 ORDER BY {order} LIMIT $8 OFFSET $9"
            ))
            .bind(item)
            .bind(&seller)
            .bind(lo)
            .bind(hi)
            .bind(f.expired)
            .bind(big(f.now))
            .bind(currency)
            .bind(limit.min(LIST_MAX) as i64)
            .bind(offset.min(i64::MAX as usize) as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(ListingPage {
                rows: rows.iter().map(listing_row).collect(),
                total: total.max(0) as u64,
            })
        })
    }

    fn market_remove<'a>(
        &'a self,
        cat: &'a Catalog,
        id: u64,
        now: u64,
        text: Translate<'a>,
    ) -> BoxFuture<'a, Result<Option<Removed>, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(backend)?;
            let row = sqlx::query(&format!(
                "SELECT {LISTING_COLUMNS} FROM market_listings WHERE id = $1 AND status = 0 FOR UPDATE"
            ))
            .bind(big(id))
            .fetch_optional(&mut *tx)
            .await
            .map_err(backend)?;
            let Some(l) = row.as_ref().map(listing_row) else {
                return Ok(None);
            };
            close(&mut tx, l.id, REMOVED, None, now).await?;
            let m =
                mail::insert_mail(&mut tx, l.seller_id, removed_mail(cat, &l, text), now).await?;
            tx.commit().await.map_err(backend)?;
            Ok(Some((l, m)))
        })
    }

    fn admin_accounts(&self) -> BoxFuture<'_, Result<Vec<AdminAccount>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(&format!(
                "SELECT {ADMIN_ACCOUNT_COLUMNS} FROM admin_accounts ORDER BY id"
            ))
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows.iter().map(admin_account_row).collect())
        })
    }

    fn admin_account<'a>(
        &'a self,
        username: &'a str,
    ) -> BoxFuture<'a, Result<Option<AdminAccount>, StoreError>> {
        Box::pin(async move {
            let row = sqlx::query(&format!(
                "SELECT {ADMIN_ACCOUNT_COLUMNS} FROM admin_accounts WHERE username = $1"
            ))
            .bind(username)
            .fetch_optional(self.pool())
            .await
            .map_err(backend)?;
            Ok(row.as_ref().map(admin_account_row))
        })
    }

    fn admin_account_create(
        &self,
        a: AdminAccount,
    ) -> BoxFuture<'_, Result<Option<u64>, StoreError>> {
        Box::pin(async move {
            let id = sqlx::query_scalar::<_, i64>(
                "INSERT INTO admin_accounts (username, password_hash, locked, created_at, last_login_at,
                     password_changed_at, token_epoch, role, perms)
                 VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9) ON CONFLICT (username) DO NOTHING RETURNING id",
            )
            .bind(&a.username)
            .bind(&a.password_hash)
            .bind(a.locked)
            .bind(big(a.created_at))
            .bind(a.last_login_at.map(big))
            .bind(big(a.password_changed_at))
            .bind(big(a.token_epoch))
            .bind(a.role.code())
            .bind(perm_codes(&a.perms))
            .fetch_optional(self.pool())
            .await
            .map_err(backend)?;
            Ok(id.map(|i| i as u64))
        })
    }

    fn admin_account_password<'a>(
        &'a self,
        id: u64,
        hash: &'a str,
        at: u64,
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "UPDATE admin_accounts SET password_hash = $2, password_changed_at = $3 WHERE id = $1",
            )
            .bind(big(id))
            .bind(hash)
            .bind(big(at))
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.rows_affected() == 1)
        })
    }

    fn admin_account_lock(&self, id: u64, locked: bool) -> BoxFuture<'_, Result<bool, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "UPDATE admin_accounts SET locked = $2,
                 token_epoch = token_epoch + CASE WHEN $2 THEN 1 ELSE 0 END WHERE id = $1",
            )
            .bind(big(id))
            .bind(locked)
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.rows_affected() == 1)
        })
    }

    fn admin_account_access<'a>(
        &'a self,
        id: u64,
        role: Role,
        perms: &'a [Perm],
    ) -> BoxFuture<'a, Result<bool, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query("UPDATE admin_accounts SET role = $2, perms = $3 WHERE id = $1")
                .bind(big(id))
                .bind(role.code())
                .bind(perm_codes(perms))
                .execute(self.pool())
                .await
                .map_err(backend)?;
            Ok(r.rows_affected() == 1)
        })
    }

    fn admin_account_login(&self, id: u64, at: u64) -> BoxFuture<'_, Result<(), StoreError>> {
        Box::pin(async move {
            sqlx::query("UPDATE admin_accounts SET last_login_at = $2 WHERE id = $1")
                .bind(big(id))
                .bind(big(at))
                .execute(self.pool())
                .await
                .map_err(backend)?;
            Ok(())
        })
    }

    fn admin_account_delete(&self, id: u64) -> BoxFuture<'_, Result<bool, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query("DELETE FROM admin_accounts WHERE id = $1")
                .bind(big(id))
                .execute(self.pool())
                .await
                .map_err(backend)?;
            Ok(r.rows_affected() == 1)
        })
    }

    fn admin_refresh_create(
        &self,
        t: AdminRefresh,
        keep: usize,
    ) -> BoxFuture<'_, Result<u64, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool().begin().await.map_err(backend)?;
            sqlx::query("DELETE FROM admin_refresh_tokens WHERE expires_at <= $1")
                .bind(big(t.created_at))
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            sqlx::query(
                "DELETE FROM admin_refresh_tokens WHERE account_id = $1 AND family IN (
                     SELECT family FROM admin_refresh_tokens
                     WHERE account_id = $1 AND family <> $2 AND used_at IS NULL
                     GROUP BY family ORDER BY max(created_at) DESC OFFSET $3)",
            )
            .bind(big(t.account_id))
            .bind(&t.family)
            .bind(keep.saturating_sub(1) as i64)
            .execute(&mut *tx)
            .await
            .map_err(backend)?;
            let id = sqlx::query_scalar::<_, i64>(
                "INSERT INTO admin_refresh_tokens (account_id, family, token_hash, created_at, expires_at, used_at)
                 VALUES ($1, $2, $3, $4, $5, $6) RETURNING id",
            )
            .bind(big(t.account_id))
            .bind(&t.family)
            .bind(&t.token_hash)
            .bind(big(t.created_at))
            .bind(big(t.expires_at))
            .bind(t.used_at.map(big))
            .fetch_one(&mut *tx)
            .await
            .map_err(backend)?;
            tx.commit().await.map_err(backend)?;
            Ok(id as u64)
        })
    }

    fn admin_refresh_get<'a>(
        &'a self,
        hash: &'a str,
    ) -> BoxFuture<'a, Result<Option<AdminRefresh>, StoreError>> {
        Box::pin(async move {
            let row = sqlx::query(&format!(
                "SELECT {REFRESH_COLUMNS} FROM admin_refresh_tokens WHERE token_hash = $1"
            ))
            .bind(hash)
            .fetch_optional(self.pool())
            .await
            .map_err(backend)?;
            Ok(row.as_ref().map(refresh_row))
        })
    }

    fn admin_refresh_use(&self, id: u64, at: u64) -> BoxFuture<'_, Result<bool, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "UPDATE admin_refresh_tokens SET used_at = $2 WHERE id = $1 AND used_at IS NULL",
            )
            .bind(big(id))
            .bind(big(at))
            .execute(self.pool())
            .await
            .map_err(backend)?;
            Ok(r.rows_affected() == 1)
        })
    }

    fn admin_refresh_revoke<'a>(
        &'a self,
        family: &'a str,
    ) -> BoxFuture<'a, Result<u64, StoreError>> {
        Box::pin(async move {
            let r = sqlx::query("DELETE FROM admin_refresh_tokens WHERE family = $1")
                .bind(family)
                .execute(self.pool())
                .await
                .map_err(backend)?;
            Ok(r.rows_affected())
        })
    }

    fn admin_refresh_revoke_account<'a>(
        &'a self,
        account: u64,
        keep: Option<&'a str>,
    ) -> BoxFuture<'a, Result<u64, StoreError>> {
        Box::pin(async move {
            let n = sqlx::query_scalar::<_, i64>(
                "WITH gone AS (
                     DELETE FROM admin_refresh_tokens
                     WHERE account_id = $1 AND ($2::TEXT IS NULL OR family <> $2)
                     RETURNING family, used_at)
                 SELECT count(DISTINCT family) FROM gone WHERE used_at IS NULL",
            )
            .bind(big(account))
            .bind(keep)
            .fetch_one(self.pool())
            .await
            .map_err(backend)?;
            Ok(n as u64)
        })
    }

    fn admin_refresh_sessions(
        &self,
        now: u64,
    ) -> BoxFuture<'_, Result<Vec<(u64, u64)>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT account_id, count(DISTINCT family) AS n FROM admin_refresh_tokens
                 WHERE used_at IS NULL AND expires_at > $1 GROUP BY account_id",
            )
            .bind(big(now))
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| {
                    (
                        r.get::<i64, _>("account_id") as u64,
                        r.get::<i64, _>("n") as u64,
                    )
                })
                .collect())
        })
    }

    fn mail_key_counts<'a>(
        &'a self,
        prefix: &'a str,
    ) -> BoxFuture<'a, Result<Vec<(String, u64)>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT dedup_key, count(*) AS n FROM mail_keys WHERE starts_with(dedup_key, $1)
                 GROUP BY dedup_key ORDER BY dedup_key",
            )
            .bind(prefix)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok(rows
                .iter()
                .map(|r| (r.get("dedup_key"), r.get::<i64, _>("n").max(0) as u64))
                .collect())
        })
    }

    fn mail_key_holders<'a>(
        &'a self,
        key: &'a str,
        limit: usize,
        offset: usize,
    ) -> BoxFuture<'a, Result<(Vec<Friend>, u64), StoreError>> {
        Box::pin(async move {
            let total: i64 =
                sqlx::query_scalar("SELECT count(*) FROM mail_keys WHERE dedup_key = $1")
                    .bind(key)
                    .fetch_one(self.pool())
                    .await
                    .map_err(backend)?;
            let rows = sqlx::query(
                "SELECT c.id, c.name, c.level FROM mail_keys k JOIN characters c ON c.id = k.character_id
                 WHERE k.dedup_key = $1 ORDER BY c.id LIMIT $2 OFFSET $3",
            )
            .bind(key)
            .bind(limit as i64)
            .bind(offset as i64)
            .fetch_all(self.pool())
            .await
            .map_err(backend)?;
            Ok((
                rows.iter()
                    .map(|r| Friend {
                        id: r.get("id"),
                        name: r.get("name"),
                        level: r.get::<i32, _>("level").clamp(0, u16::MAX as i32) as u16,
                    })
                    .collect(),
                total.max(0) as u64,
            ))
        })
    }
}
