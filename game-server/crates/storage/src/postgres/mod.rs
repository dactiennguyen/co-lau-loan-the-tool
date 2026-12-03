//! `Store` trên PostgreSQL (sqlx); migration tự chạy trong `PgStore::connect` (`docs/rules/storage.md`).

use sqlx::postgres::{PgPool, PgPoolOptions, PgRow};
use sqlx::{PgConnection, Row};

mod activity;
mod admin;
mod config;
mod friends;
mod gift;
mod history;
mod mail;
mod market;
mod metrics;
mod ranking;
mod welfare;

use game_core::model::{
    Account, BagItem, Character, Daily, DailyQuest, Equipped, Player, QuestProgress, SkillLevel,
};
use game_core::rules::Date;

use crate::{BoxFuture, Store, StoreError, Update};

const CHARACTER_COLUMNS: &str =
    "id, username, name, element, level, exp, hp, xu, xu_khoa, luong, map_id, x, y, appearance, \
     points, skill_points, p_power, p_agility, p_inner, p_vitality, exp_x2_until, bag_extra, hide_hat, keep_spot";

pub(crate) const ACCOUNT_COLUMNS: &str =
    "username, full_name, birth_date, email, salt, hash, iterations, locked_until, lock_reason";

pub(crate) fn account_row(r: &PgRow) -> Result<Account, StoreError> {
    Ok(Account {
        username: r.get("username"),
        full_name: r.get("full_name"),
        birth_date: r.get("birth_date"),
        email: r.get("email"),
        salt: fixed(r.get("salt"))?,
        hash: fixed(r.get("hash"))?,
        iterations: r.get::<i32, _>("iterations") as u32,
        locked_until: r.get::<Option<i64>, _>("locked_until").map(|t| {
            if t == i64::MAX {
                u64::MAX
            } else {
                t.max(0) as u64
            }
        }),
        lock_reason: r.get("lock_reason"),
    })
}

pub struct PgStore {
    pool: PgPool,
}

impl PgStore {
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

/// Số ghi vào cột INTEGER, SMALLINT, BIGINT: lớn quá thì chặn ở mức tối đa thay vì quấn thành số âm.
fn int(v: u32) -> i32 {
    v.min(i32::MAX as u32) as i32
}

fn small(v: u16) -> i16 {
    v.min(i16::MAX as u16) as i16
}

pub(crate) fn big(v: u64) -> i64 {
    v.min(i64::MAX as u64) as i64
}

pub(crate) fn backend(e: sqlx::Error) -> StoreError {
    StoreError::Backend(e.to_string())
}

fn unique_violation(e: &sqlx::Error) -> Option<String> {
    let db = e.as_database_error()?;
    (db.code().as_deref() == Some("23505")).then(|| db.constraint().unwrap_or("").to_string())
}

pub(crate) fn character_row(r: &PgRow) -> Result<Character, StoreError> {
    Ok(Character {
        id: r.get("id"),
        username: r.get("username"),
        name: r.get("name"),
        element: r.get::<i16, _>("element") as u8,
        level: r.get::<i32, _>("level") as u16,
        exp: r.get::<i64, _>("exp") as u64,
        hp: r.get::<i32, _>("hp") as u32,
        xu: r.get::<i64, _>("xu") as u64,
        xu_khoa: r.get::<i64, _>("xu_khoa") as u64,
        luong: r.get::<i64, _>("luong") as u64,
        map: r.get::<i32, _>("map_id") as u16,
        x: r.get::<i32, _>("x") as u16,
        y: r.get::<i32, _>("y") as u16,
        appearance: fixed(r.get("appearance"))?,
        points: r.get::<i32, _>("points") as u32,
        skill_points: r.get::<i32, _>("skill_points") as u32,
        alloc: ["p_power", "p_agility", "p_inner", "p_vitality"]
            .map(|col| r.get::<i16, _>(col) as u16),
        exp_x2_until: r.get::<i64, _>("exp_x2_until").max(0) as u64,
        bag_extra: r.get::<i16, _>("bag_extra").clamp(0, u8::MAX as i16) as u8,
        hide_hat: r.get("hide_hat"),
        keep_spot: r.get("keep_spot"),
    })
}

pub(crate) async fn bag_rows(
    db: &mut PgConnection,
    character_id: i64,
) -> Result<Vec<BagItem>, StoreError> {
    let rows = sqlx::query(
        "SELECT slot, item_id, qty, durability, locked, plus, element, quality, roll
         FROM bag_items WHERE character_id = $1 ORDER BY slot",
    )
    .bind(character_id)
    .fetch_all(db)
    .await
    .map_err(backend)?;
    Ok(rows
        .into_iter()
        .map(|r| BagItem {
            slot: r.get::<i16, _>("slot") as u8,
            item_id: r.get::<i32, _>("item_id") as u32,
            qty: r.get::<i32, _>("qty") as u16,
            durability: r.get::<i32, _>("durability").max(0) as u32,
            locked: r.get("locked"),
            plus: r.get::<i16, _>("plus") as u8,
            element: r.get::<i16, _>("element") as u8,
            quality: r.get::<i16, _>("quality") as u8,
            roll: r.get::<i64, _>("roll").clamp(0, u32::MAX as i64) as u32,
        })
        .collect())
}

/// Sau khi đã xoá các ô cũ của nhân vật.
pub(crate) async fn put_bag_item(
    db: &mut PgConnection,
    character_id: i64,
    it: &BagItem,
) -> Result<(), StoreError> {
    sqlx::query(
        "INSERT INTO bag_items (character_id, slot, item_id, qty, durability, locked, plus, element, quality, roll)
         VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10)",
    )
    .bind(character_id)
    .bind(it.slot as i16)
    .bind(it.item_id as i32)
    .bind(it.qty as i32)
    .bind(int(it.durability))
    .bind(it.locked)
    .bind(it.plus as i16)
    .bind(it.element as i16)
    .bind(it.quality as i16)
    .bind(it.roll as i64)
    .execute(db)
    .await
    .map_err(backend)?;
    Ok(())
}

/// Sau khi đã xoá các món cũ của nhân vật.
async fn put_equipped(
    db: &mut PgConnection,
    character_id: i64,
    e: &Equipped,
) -> Result<(), StoreError> {
    sqlx::query(
        "INSERT INTO equipment (character_id, slot, item_id, durability, locked, plus, element, quality, roll)
         VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9)",
    )
    .bind(character_id)
    .bind(e.slot as i16)
    .bind(e.item_id as i32)
    .bind(int(e.durability))
    .bind(e.locked)
    .bind(e.plus as i16)
    .bind(e.element as i16)
    .bind(e.quality as i16)
    .bind(e.roll as i64)
    .execute(db)
    .await
    .map_err(backend)?;
    Ok(())
}

/// Chưa có dòng thì chưa nhận lượt nào.
async fn daily_row(db: &mut PgConnection, character_id: i64) -> Result<Daily, StoreError> {
    let row = sqlx::query(
        "SELECT to_char(day, 'YYYY-MM-DD') AS day, taken, quest_id, quest_level, progress, target
         FROM character_daily WHERE character_id = $1",
    )
    .bind(character_id)
    .fetch_optional(db)
    .await
    .map_err(backend)?;
    let Some(r) = row else {
        return Ok(Daily::default());
    };
    Ok(Daily {
        day: r
            .get::<Option<String>, _>("day")
            .and_then(|d| Date::parse(&d)),
        taken: r.get::<i16, _>("taken").clamp(0, u8::MAX as i16) as u8,
        quest: r.get::<Option<i32>, _>("quest_id").map(|id| DailyQuest {
            quest_id: id as u32,
            level: r.get::<i32, _>("quest_level").clamp(0, u16::MAX as i32) as u16,
            progress: r.get::<i32, _>("progress") as u32,
            target: r.get::<i32, _>("target") as u32,
        }),
    })
}

/// Nhân vật với túi, trang bị, kỹ năng, nhiệm vụ, hằng ngày, Phúc lợi; `for_update` thì khoá dòng nhân vật.
pub(crate) async fn load_player(
    db: &mut PgConnection,
    character_id: i64,
    for_update: bool,
) -> Result<Option<Player>, StoreError> {
    let lock = if for_update { " FOR UPDATE" } else { "" };
    let row = sqlx::query(&format!(
        "SELECT {CHARACTER_COLUMNS} FROM characters WHERE id = $1{lock}"
    ))
    .bind(character_id)
    .fetch_optional(&mut *db)
    .await
    .map_err(backend)?;
    let Some(row) = row else { return Ok(None) };
    let character = character_row(&row)?;
    let bag = bag_rows(&mut *db, character_id).await?;
    let quests = sqlx::query(
        "SELECT quest_id, step, progress, done FROM character_quests
         WHERE character_id = $1 ORDER BY quest_id",
    )
    .bind(character_id)
    .fetch_all(&mut *db)
    .await
    .map_err(backend)?
    .into_iter()
    .map(|r| QuestProgress {
        quest_id: r.get::<i32, _>("quest_id") as u32,
        step: r.get::<i16, _>("step") as u8,
        progress: r.get::<i32, _>("progress") as u32,
        done: r.get("done"),
    })
    .collect();
    let equipment = sqlx::query(
        "SELECT slot, item_id, durability, locked, plus, element, quality, roll
         FROM equipment WHERE character_id = $1 ORDER BY slot",
    )
    .bind(character_id)
    .fetch_all(&mut *db)
    .await
    .map_err(backend)?
    .into_iter()
    .map(|r| Equipped {
        slot: r.get::<i16, _>("slot") as u8,
        item_id: r.get::<i32, _>("item_id") as u32,
        durability: r.get::<i32, _>("durability").max(0) as u32,
        locked: r.get("locked"),
        plus: r.get::<i16, _>("plus") as u8,
        element: r.get::<i16, _>("element") as u8,
        quality: r.get::<i16, _>("quality") as u8,
        roll: r.get::<i64, _>("roll").clamp(0, u32::MAX as i64) as u32,
    })
    .collect();
    let skills = sqlx::query(
        "SELECT skill_id, level FROM character_skills WHERE character_id = $1 ORDER BY skill_id",
    )
    .bind(character_id)
    .fetch_all(&mut *db)
    .await
    .map_err(backend)?
    .into_iter()
    .map(|r| SkillLevel {
        skill_id: r.get::<i32, _>("skill_id") as u32,
        level: r.get::<i16, _>("level") as u8,
    })
    .collect();
    let daily = daily_row(&mut *db, character_id).await?;
    let welfare = welfare::load(&mut *db, character_id).await?;
    Ok(Some(Player {
        character,
        bag,
        quests,
        equipment,
        skills,
        daily,
        welfare,
    }))
}

fn date_text(d: Date) -> String {
    format!("{:04}-{:02}-{:02}", d.year, d.month, d.day)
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
            let row = sqlx::query(&format!(
                "SELECT {ACCOUNT_COLUMNS} FROM accounts WHERE username = $1"
            ))
            .bind(username)
            .fetch_optional(&self.pool)
            .await
            .map_err(backend)?;
            row.as_ref().map(account_row).transpose()
        })
    }

    fn insert_account(&self, a: Account) -> BoxFuture<'_, Result<(), StoreError>> {
        Box::pin(async move {
            let r = sqlx::query(
                "INSERT INTO accounts (username, full_name, birth_date, email, salt, hash, iterations)
                 VALUES ($1, $2, $3, $4, $5, $6, $7)",
            )
            .bind(&a.username)
            .bind(&a.full_name)
            .bind(&a.birth_date)
            .bind(&a.email)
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
            let row = sqlx::query(&format!(
                "SELECT {CHARACTER_COLUMNS} FROM characters WHERE username = $1"
            ))
            .bind(username)
            .fetch_optional(&self.pool)
            .await
            .map_err(backend)?;
            row.as_ref().map(character_row).transpose()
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
                "INSERT INTO characters
                     (username, name, element, level, exp, hp, xu, map_id, x, y, appearance, xu_khoa, luong)
                 VALUES ($1, $2, $3, $4, $5, $6, $7, $8, $9, $10, $11, $12, $13) RETURNING id",
            )
            .bind(&c.username)
            .bind(&c.name)
            .bind(c.element as i16)
            .bind(c.level as i32)
            .bind(big(c.exp))
            .bind(int(c.hp))
            .bind(big(c.xu))
            .bind(c.map as i32)
            .bind(c.x as i32)
            .bind(c.y as i32)
            .bind(&c.appearance[..])
            .bind(big(c.xu_khoa))
            .bind(big(c.luong))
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
                put_bag_item(&mut tx, c.id, it).await?;
            }
            tx.commit().await.map_err(backend)?;
            Ok(c)
        })
    }

    fn bag(&self, character_id: i64) -> BoxFuture<'_, Result<Vec<BagItem>, StoreError>> {
        Box::pin(async move {
            let mut db = self.pool.acquire().await.map_err(backend)?;
            bag_rows(&mut db, character_id).await
        })
    }

    fn update_player<'a>(
        &'a self,
        character_id: i64,
        f: Update<'a>,
    ) -> BoxFuture<'a, Result<(), StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool.begin().await.map_err(backend)?;
            // FOR UPDATE: kết nối khác cùng nhân vật phải chờ transaction này xong.
            let before = load_player(&mut tx, character_id, true)
                .await?
                .ok_or_else(|| StoreError::Backend(format!("không có nhân vật {character_id}")))?;
            let mut p = before.clone();
            f(&mut p);

            if p.character != before.character {
                let c = &p.character;
                sqlx::query(
                    "UPDATE characters SET level = $2, exp = $3, hp = $4, xu = $5,
                     map_id = $6, x = $7, y = $8, points = $9, skill_points = $10,
                     p_power = $11, p_agility = $12, p_inner = $13, p_vitality = $14,
                     exp_x2_until = $15, xu_khoa = $16, luong = $17, bag_extra = $18, hide_hat = $19,
                     keep_spot = $20 WHERE id = $1",
                )
                .bind(character_id)
                .bind(c.level as i32)
                .bind(big(c.exp))
                .bind(int(c.hp))
                .bind(big(c.xu))
                .bind(c.map as i32)
                .bind(c.x as i32)
                .bind(c.y as i32)
                .bind(int(c.points))
                .bind(int(c.skill_points))
                .bind(small(c.alloc[0]))
                .bind(small(c.alloc[1]))
                .bind(small(c.alloc[2]))
                .bind(small(c.alloc[3]))
                .bind(big(c.exp_x2_until))
                .bind(big(c.xu_khoa))
                .bind(big(c.luong))
                .bind(c.bag_extra as i16)
                .bind(c.hide_hat)
                .bind(c.keep_spot)
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            }
            if p.bag != before.bag {
                sqlx::query("DELETE FROM bag_items WHERE character_id = $1")
                    .bind(character_id)
                    .execute(&mut *tx)
                    .await
                    .map_err(backend)?;
                for it in &p.bag {
                    put_bag_item(&mut tx, character_id, it).await?;
                }
            }
            if p.equipment != before.equipment {
                sqlx::query("DELETE FROM equipment WHERE character_id = $1")
                    .bind(character_id)
                    .execute(&mut *tx)
                    .await
                    .map_err(backend)?;
                for e in &p.equipment {
                    put_equipped(&mut tx, character_id, e).await?;
                }
            }
            if p.skills != before.skills {
                sqlx::query("DELETE FROM character_skills WHERE character_id = $1")
                    .bind(character_id)
                    .execute(&mut *tx)
                    .await
                    .map_err(backend)?;
                for k in &p.skills {
                    sqlx::query(
                        "INSERT INTO character_skills (character_id, skill_id, level) VALUES ($1, $2, $3)",
                    )
                    .bind(character_id)
                    .bind(k.skill_id as i32)
                    .bind(k.level as i16)
                    .execute(&mut *tx)
                    .await
                    .map_err(backend)?;
                }
            }
            for q in p.quests.iter().filter(|q| !before.quests.contains(q)) {
                sqlx::query(
                    "INSERT INTO character_quests (character_id, quest_id, step, progress, done)
                     VALUES ($1, $2, $3, $4, $5)
                     ON CONFLICT (character_id, quest_id) DO UPDATE
                     SET step = $3, progress = $4, done = $5, updated_at = now()",
                )
                .bind(character_id)
                .bind(q.quest_id as i32)
                .bind(q.step as i16)
                .bind(int(q.progress))
                .bind(q.done)
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            }
            if p.daily != before.daily {
                let d = &p.daily;
                let q = d.quest;
                sqlx::query(
                    "INSERT INTO character_daily
                         (character_id, day, taken, quest_id, quest_level, progress, target)
                     VALUES ($1, $2::date, $3, $4, $5, $6, $7)
                     ON CONFLICT (character_id) DO UPDATE
                     SET day = $2::date, taken = $3, quest_id = $4, quest_level = $5,
                         progress = $6, target = $7, updated_at = now()",
                )
                .bind(character_id)
                .bind(d.day.map(date_text))
                .bind(d.taken as i16)
                .bind(q.map(|q| int(q.quest_id)))
                .bind(q.map_or(0, |q| q.level as i32))
                .bind(q.map_or(0, |q| int(q.progress)))
                .bind(q.map_or(0, |q| int(q.target)))
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            }
            ranking::stamp(&mut tx, character_id, &before, &p).await?;
            if p.welfare != before.welfare {
                welfare::save(&mut tx, character_id, &p.welfare).await?;
            }
            tx.commit().await.map_err(backend)
        })
    }
}
