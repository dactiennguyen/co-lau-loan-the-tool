//! PostgreSQL qua sqlx. Bảng ở `migrations/`, tự chạy khi server khởi động (`PgStore::connect`).

use sqlx::postgres::{PgPool, PgPoolOptions};
use sqlx::Row;

use crate::store::{Account, BoxFuture, Character, Store, StoreError};

pub struct PgStore {
    pool: PgPool,
}

impl PgStore {
    /// Kết nối và chạy migration còn thiếu.
    pub async fn connect(url: &str) -> Result<Self, String> {
        let pool = PgPoolOptions::new()
            .max_connections(10)
            .connect(url)
            .await
            .map_err(|e| format!("Không kết nối được PostgreSQL: {e}"))?;
        sqlx::migrate!("./migrations")
            .run(&pool)
            .await
            .map_err(|e| format!("Migration lỗi: {e}"))?;
        Ok(Self { pool })
    }

    pub fn pool(&self) -> &PgPool {
        &self.pool
    }
}

fn backend(e: sqlx::Error) -> StoreError {
    StoreError::Backend(e.to_string())
}

/// Tên ràng buộc UNIQUE bị vi phạm (mã lỗi 23505), nếu có.
fn unique_violation(e: &sqlx::Error) -> Option<String> {
    let db = e.as_database_error()?;
    (db.code().as_deref() == Some("23505")).then(|| db.constraint().unwrap_or("").to_string())
}

fn fixed<const N: usize>(v: Vec<u8>) -> Result<[u8; N], StoreError> {
    v.try_into()
        .map_err(|_| StoreError::Backend(format!("cột băm/muối không đủ {N} byte")))
}

impl Store for PgStore {
    fn find_account<'a>(
        &'a self,
        username: &'a str,
    ) -> BoxFuture<'a, Result<Option<Account>, StoreError>> {
        Box::pin(async move {
            let row = sqlx::query(
                "SELECT username, full_name, birth_date, phone, salt, hash, iterations FROM accounts WHERE username = $1",
            )
            .bind(username)
            .fetch_optional(&self.pool)
            .await
            .map_err(backend)?;
            let Some(r) = row else { return Ok(None) };
            Ok(Some(Account {
                username: r.get("username"),
                full_name: r.get("full_name"),
                birth_date: r.get("birth_date"),
                phone: r.get("phone"),
                salt: fixed(r.get("salt"))?,
                hash: fixed(r.get("hash"))?,
                iterations: r.get::<i32, _>("iterations") as u32,
            }))
        })
    }

    fn insert_account(&self, a: Account) -> BoxFuture<'_, Result<(), StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "INSERT INTO accounts (username, full_name, birth_date, phone, salt, hash, iterations)
                 VALUES ($1, $2, $3, $4, $5, $6, $7)",
            )
            .bind(&a.username)
            .bind(&a.full_name)
            .bind(&a.birth_date)
            .bind(&a.phone)
            .bind(&a.salt[..])
            .bind(&a.hash[..])
            .bind(a.iterations as i32)
            .execute(&self.pool)
            .await;
            match r {
                Ok(_) => Ok(()),
                Err(e) if unique_violation(&e).is_some() => Err(StoreError::UsernameTaken),
                Err(e) => Err(backend(e)),
            }
        })
    }

    fn characters<'a>(
        &'a self,
        username: &'a str,
    ) -> BoxFuture<'a, Result<Vec<Character>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT username, server_id, name, element, level, appearance FROM characters
                 WHERE username = $1 ORDER BY created_at",
            )
            .bind(username)
            .fetch_all(&self.pool)
            .await
            .map_err(backend)?;
            rows.into_iter()
                .map(|r| {
                    Ok(Character {
                        username: r.get("username"),
                        server_id: r.get("server_id"),
                        name: r.get("name"),
                        element: r.get::<i16, _>("element") as u8,
                        level: r.get::<i32, _>("level") as u16,
                        appearance: fixed(r.get("appearance"))?,
                    })
                })
                .collect()
        })
    }

    fn insert_character(&self, c: Character) -> BoxFuture<'_, Result<(), StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "INSERT INTO characters (username, server_id, name, element, level, appearance)
                 VALUES ($1, $2, $3, $4, $5, $6)",
            )
            .bind(&c.username)
            .bind(&c.server_id)
            .bind(&c.name)
            .bind(c.element as i16)
            .bind(c.level as i32)
            .bind(&c.appearance[..])
            .execute(&self.pool)
            .await;
            match r {
                Ok(_) => Ok(()),
                Err(e) => match unique_violation(&e).as_deref() {
                    Some("characters_one_per_server") => Err(StoreError::ServerTaken),
                    Some("characters_name_per_server") => Err(StoreError::NameTaken),
                    _ => Err(backend(e)),
                },
            }
        })
    }
}
