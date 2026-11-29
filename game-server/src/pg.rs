//! PostgreSQL qua sqlx. Bảng ở `migrations/`, tự chạy khi server khởi động (`PgStore::connect`).

use sqlx::postgres::{PgPool, PgPoolOptions};
use sqlx::Row;

use crate::store::{Account, BagItem, BoxFuture, Character, Store, StoreError};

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

    fn character<'a>(
        &'a self,
        username: &'a str,
    ) -> BoxFuture<'a, Result<Option<Character>, StoreError>> {
        Box::pin(async move {
            let row = sqlx::query(
                "SELECT id, username, name, element, level, exp, hp, mp, xu, map_id, x, y, appearance
                 FROM characters WHERE username = $1",
            )
            .bind(username)
            .fetch_optional(&self.pool)
            .await
            .map_err(backend)?;
            let Some(r) = row else { return Ok(None) };
            Ok(Some(Character {
                id: r.get("id"),
                username: r.get("username"),
                name: r.get("name"),
                element: r.get::<i16, _>("element") as u8,
                level: r.get::<i32, _>("level") as u16,
                exp: r.get::<i64, _>("exp") as u64,
                hp: r.get::<i32, _>("hp") as u32,
                mp: r.get::<i32, _>("mp") as u32,
                xu: r.get::<i64, _>("xu") as u64,
                map: r.get::<i32, _>("map_id") as u16,
                x: r.get::<i32, _>("x") as u16,
                y: r.get::<i32, _>("y") as u16,
                appearance: fixed(r.get("appearance"))?,
            }))
        })
    }

    fn insert_character(
        &self,
        mut c: Character,
        bag: Vec<BagItem>,
    ) -> BoxFuture<'_, Result<Character, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool.begin().await.map_err(backend)?;
            let r = sqlx::query_scalar::<_, i64>(
                "INSERT INTO characters (username, name, element, level, exp, hp, mp, xu, map_id, x, y, appearance)
                 VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12) RETURNING id",
            )
            .bind(&c.username)
            .bind(&c.name)
            .bind(c.element as i16)
            .bind(c.level as i32)
            .bind(c.exp as i64)
            .bind(c.hp as i32)
            .bind(c.mp as i32)
            .bind(c.xu as i64)
            .bind(c.map as i32)
            .bind(c.x as i32)
            .bind(c.y as i32)
            .bind(&c.appearance[..])
            .fetch_one(&mut *tx)
            .await;
            c.id = match r {
                Ok(id) => id,
                Err(e) => {
                    return match unique_violation(&e).as_deref() {
                        Some("characters_one_per_account") => Err(StoreError::HasCharacter),
                        Some("characters_name") => Err(StoreError::NameTaken),
                        _ => Err(backend(e)),
                    }
                }
            };
            for it in &bag {
                sqlx::query(
                    "INSERT INTO bag_items (character_id, slot, item_id, qty) VALUES ($1, $2, $3, $4)",
                )
                .bind(c.id)
                .bind(it.slot as i16)
                .bind(it.item_id as i32)
                .bind(it.qty as i32)
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            }
            tx.commit().await.map_err(backend)?;
            Ok(c)
        })
    }

    fn bag(&self, character_id: i64) -> BoxFuture<'_, Result<Vec<BagItem>, StoreError>> {
        Box::pin(async move {
            let rows = sqlx::query(
                "SELECT slot, item_id, qty FROM bag_items WHERE character_id = $1 ORDER BY slot",
            )
            .bind(character_id)
            .fetch_all(&self.pool)
            .await
            .map_err(backend)?;
            Ok(rows
                .into_iter()
                .map(|r| BagItem {
                    slot: r.get::<i16, _>("slot") as u8,
                    item_id: r.get::<i32, _>("item_id") as u32,
                    qty: r.get::<i32, _>("qty") as u16,
                })
                .collect())
        })
    }
}
