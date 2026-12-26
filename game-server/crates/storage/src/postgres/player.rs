//! Đọc và ghi một người chơi (nhân vật, túi, kho, đồ đang mặc, kỹ năng, nhiệm vụ, nhiệm vụ ngày, Phúc lợi, Sổ danh hiệu) trong
//! transaction của `update_player` (`docs/rules/storage.md#một-thao-tác-một-transaction`).
//!
//! Túi, đồ đang mặc, kỹ năng, Sổ danh hiệu chỉ ghi phần đổi: xoá các ô không còn, thêm hay sửa các ô mới hoặc khác, mỗi
//! bảng tối đa hai câu lệnh dù đổi bao nhiêu ô. Sổ danh hiệu đọc bằng câu lệnh riêng sau khi khoá dòng nhân vật (`title_rows`).

use std::collections::{HashMap, HashSet};
use std::hash::Hash;

use sqlx::{PgConnection, Row};

use game_core::common::Date;
use game_core::model::{
    BagItem, Character, Daily, DailyQuest, Equipped, Gems, OwnedTitle, Player, QuestProgress,
    SkillLevel, Term,
};

use super::{backend, big, character_row, int, small, welfare, CHARACTER_COLUMNS};
use crate::StoreError;

/// Hai bảng cùng cột, mỗi dòng một ô có đồ: túi và Kho đồ.
#[derive(Clone, Copy)]
enum Slots {
    Bag,
    Stash,
}

impl Slots {
    fn table(self) -> &'static str {
        match self {
            Self::Bag => "bag_items",
            Self::Stash => "stash_items",
        }
    }
}

pub(crate) async fn bag_rows(
    db: &mut PgConnection,
    character_id: i64,
) -> Result<Vec<BagItem>, StoreError> {
    slot_rows(db, Slots::Bag, character_id).await
}

async fn slot_rows(
    db: &mut PgConnection,
    slots: Slots,
    character_id: i64,
) -> Result<Vec<BagItem>, StoreError> {
    let table = slots.table();
    let rows = sqlx::query(&format!(
        "SELECT slot, item_id, qty, durability, locked, plus, element, quality, roll, term, holes, stars, gems
         FROM {table} WHERE character_id = $1 ORDER BY slot"
    ))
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
            roll: r.get::<i64, _>("roll").max(0) as u64,
            term: Term::from_code(r.get("term")),
            gems: gems_of(&r),
        })
        .collect())
}

/// Cột `holes`, `stars`, `gems` của một dòng món (migration 0004_gems).
pub(crate) fn gems_of(r: &sqlx::postgres::PgRow) -> Gems {
    Gems::from_columns(r.get("holes"), r.get("stars"), r.get("gems"))
}

async fn equipment_rows(
    db: &mut PgConnection,
    character_id: i64,
) -> Result<Vec<Equipped>, StoreError> {
    let rows = sqlx::query(
        "SELECT slot, item_id, durability, locked, plus, element, quality, roll, term, holes, stars, gems
         FROM equipment WHERE character_id = $1 ORDER BY slot",
    )
    .bind(character_id)
    .fetch_all(db)
    .await
    .map_err(backend)?;
    Ok(rows
        .into_iter()
        .map(|r| Equipped {
            slot: r.get::<i16, _>("slot") as u8,
            item_id: r.get::<i32, _>("item_id") as u32,
            durability: r.get::<i32, _>("durability").max(0) as u32,
            locked: r.get("locked"),
            plus: r.get::<i16, _>("plus") as u8,
            element: r.get::<i16, _>("element") as u8,
            quality: r.get::<i16, _>("quality") as u8,
            roll: r.get::<i64, _>("roll").max(0) as u64,
            term: Term::from_code(r.get("term")),
            gems: gems_of(&r),
        })
        .collect())
}

async fn skill_rows(
    db: &mut PgConnection,
    character_id: i64,
) -> Result<Vec<SkillLevel>, StoreError> {
    let rows = sqlx::query(
        "SELECT skill_id, level FROM character_skills WHERE character_id = $1 ORDER BY skill_id",
    )
    .bind(character_id)
    .fetch_all(db)
    .await
    .map_err(backend)?;
    Ok(rows
        .into_iter()
        .map(|r| SkillLevel {
            skill_id: r.get::<i32, _>("skill_id") as u32,
            level: r.get::<i16, _>("level") as u8,
        })
        .collect())
}

async fn quest_rows(
    db: &mut PgConnection,
    character_id: i64,
) -> Result<Vec<QuestProgress>, StoreError> {
    let rows = sqlx::query(
        "SELECT quest_id, step, progress, done FROM character_quests
         WHERE character_id = $1 ORDER BY quest_id",
    )
    .bind(character_id)
    .fetch_all(db)
    .await
    .map_err(backend)?;
    Ok(rows
        .into_iter()
        .map(|r| QuestProgress {
            quest_id: r.get::<i32, _>("quest_id") as u32,
            step: r.get::<i16, _>("step") as u8,
            progress: r.get::<i32, _>("progress") as u32,
            done: r.get("done"),
        })
        .collect())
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

/// Sổ danh hiệu (`character_titles`) của nhân vật, theo mã danh hiệu. Đọc bằng câu lệnh riêng **sau** câu khoá dòng nhân vật,
/// như túi và kỹ năng: đọc bằng truy vấn con ngay trong câu `SELECT … FOR UPDATE` thì khi câu đó phải chờ khoá, dòng nhân vật
/// được đọc lại bản mới nhưng truy vấn con vẫn thấy sổ của lúc bắt đầu chờ (READ COMMITTED), và `save_titles` ghi theo sổ cũ.
async fn title_rows(
    db: &mut PgConnection,
    character_id: i64,
) -> Result<Vec<OwnedTitle>, StoreError> {
    let rows = sqlx::query(
        "SELECT title, until_ms FROM character_titles WHERE character_id = $1 ORDER BY title",
    )
    .bind(character_id)
    .fetch_all(db)
    .await
    .map_err(backend)?;
    Ok(rows
        .into_iter()
        .map(|r| OwnedTitle {
            title: r.get::<i32, _>("title").max(0) as u32,
            until: r.get::<i64, _>("until_ms").max(0) as u64,
        })
        .collect())
}

/// Nhân vật với túi, trang bị, kỹ năng, nhiệm vụ, hằng ngày, Phúc lợi, Sổ danh hiệu; `for_update` thì khoá dòng nhân vật.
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
    Ok(Some(Player {
        character: character_row(&row)?,
        bag: bag_rows(&mut *db, character_id).await?,
        quests: quest_rows(&mut *db, character_id).await?,
        equipment: equipment_rows(&mut *db, character_id).await?,
        skills: skill_rows(&mut *db, character_id).await?,
        daily: daily_row(&mut *db, character_id).await?,
        welfare: welfare::load(&mut *db, character_id).await?,
        titles: title_rows(&mut *db, character_id).await?,
        stash: slot_rows(&mut *db, Slots::Stash, character_id).await?,
        outbox: Vec::new(),
    }))
}

/// Ghi phần `after` khác `before`. `before` phải là bản vừa đọc trong transaction đang mở, sau khi khoá dòng nhân vật:
/// chỉ ghi phần đổi nên `before` lệch với database thì database lệch theo.
pub(crate) async fn save_player(
    db: &mut PgConnection,
    id: i64,
    before: &Player,
    after: &Player,
) -> Result<(), StoreError> {
    if after.character != before.character {
        save_character(&mut *db, id, &after.character).await?;
        save_profile(&mut *db, id, &before.character, &after.character).await?;
    }
    save_bag(&mut *db, id, &before.bag, &after.bag).await?;
    save_equipment(&mut *db, id, &before.equipment, &after.equipment).await?;
    save_skills(&mut *db, id, &before.skills, &after.skills).await?;
    save_quests(&mut *db, id, &before.quests, &after.quests).await?;
    if after.daily != before.daily {
        save_daily(&mut *db, id, &after.daily).await?;
    }
    super::ranking::stamp(&mut *db, id, before, after).await?;
    if after.welfare != before.welfare {
        welfare::save(&mut *db, id, &after.welfare).await?;
    }
    save_titles(&mut *db, id, &before.titles, &after.titles).await?;
    save_slots(&mut *db, Slots::Stash, id, &before.stash, &after.stash).await?;
    // Thư gửi cùng transaction (thưởng mốc Lật hình): cùng commit với phần nhân vật vừa ghi.
    for q in &after.outbox {
        super::mail::insert_mail(&mut *db, id, q.mail.clone(), q.at).await?;
    }
    Ok(())
}

async fn save_character(db: &mut PgConnection, id: i64, c: &Character) -> Result<(), StoreError> {
    let lock = c.pin_lock.as_ref();
    sqlx::query(
        "UPDATE characters SET level = $2, exp = $3, hp = $4, xu = $5,
         map_id = $6, x = $7, y = $8, points = $9, skill_points = $10,
         p_power = $11, p_agility = $12, p_inner = $13, p_vitality = $14,
         exp_x2_until = $15, kim = $16, bag_extra = $17, hide_hat = $18,
         keep_spot = $19, duel_wins = $20, duel_losses = $21, fame = $22, title = $23,
         title_until = $24, gold_bar = $25, hide_costume = $26,
         exp_lock_until = $27, hide_stats = $28, pin_salt = $29, pin_hash = $30,
         pin_open_until = $31, pin_device = $32, pin_fails = $33, pin_blocked_until = $34,
         pin_set_at = $35, pin_auto_minutes = $36
         WHERE id = $1",
    )
    .bind(id)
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
    .bind(big(c.kim))
    .bind(c.bag_extra as i16)
    .bind(c.hide_hat)
    .bind(c.keep_spot)
    .bind(int(c.duel_wins))
    .bind(int(c.duel_losses))
    .bind(c.fame as i64)
    .bind(int(c.title))
    .bind(big(c.title_until))
    .bind(big(c.gold_bar))
    .bind(c.hide_costume)
    .bind(big(c.exp_lock_until))
    .bind(c.hide_stats)
    .bind(lock.map(|l| &l.salt[..]))
    .bind(lock.map(|l| &l.hash[..]))
    .bind(lock.map_or(0, |l| big(l.open_until)))
    .bind(lock.map_or("", |l| l.device.as_str()))
    .bind(lock.map_or(0, |l| int(l.fails)))
    .bind(lock.map_or(0, |l| big(l.blocked_until)))
    .bind(lock.map_or(0, |l| big(l.set_at)))
    .bind(lock.and_then(|l| l.auto_minutes).map(int))
    .execute(db)
    .await
    .map_err(backend)?;
    Ok(())
}

/// SQLSTATE `deadlock_detected`.
const DEADLOCK: &str = "40P01";

/// Tên và khối lựa chọn chỉ đổi ở Đổi tên, Ngoại hình (docs/rules/profile.md), nên chỉ ghi khi khác. Tên trùng người khác
/// (chỉ mục `characters_name`, không phân biệt hoa thường) là `NameTaken`: transaction bị bỏ, cả phần Kim đã trừ.
async fn save_profile(
    db: &mut PgConnection,
    id: i64,
    before: &Character,
    after: &Character,
) -> Result<(), StoreError> {
    if after.name != before.name {
        let r = sqlx::query("UPDATE characters SET name = $2 WHERE id = $1")
            .bind(id)
            .bind(&after.name)
            .execute(&mut *db)
            .await;
        if let Err(e) = r {
            // Hai người đổi sang tên của nhau cùng lúc: PostgreSQL bỏ một bên (deadlock), bên đó cũng là "tên đã có người dùng".
            let deadlock = e
                .as_database_error()
                .is_some_and(|d| d.code().as_deref() == Some(DEADLOCK));
            return match super::unique_violation(&e).as_deref() {
                Some("characters_name") => Err(StoreError::NameTaken),
                _ if deadlock => Err(StoreError::NameTaken),
                _ => Err(backend(e)),
            };
        }
    }
    if after.appearance != before.appearance {
        sqlx::query("UPDATE characters SET appearance = $2 WHERE id = $1")
            .bind(id)
            .bind(&after.appearance[..])
            .execute(&mut *db)
            .await
            .map_err(backend)?;
    }
    Ok(())
}

/// Khoá (ô, mã kỹ năng) có ở `before` mà không còn ở `after`, và các dòng của `after` mới hay khác `before`.
fn changes<'a, T: PartialEq, K: Eq + Hash>(
    before: &[T],
    after: &'a [T],
    key: impl Fn(&T) -> K,
) -> (Vec<K>, Vec<&'a T>) {
    let old: HashMap<K, &T> = before.iter().map(|t| (key(t), t)).collect();
    let new: HashSet<K> = after.iter().map(&key).collect();
    let removed = before
        .iter()
        .map(&key)
        .filter(|k| !new.contains(k))
        .collect();
    let put = after
        .iter()
        .filter(|t| old.get(&key(t)).is_none_or(|o| *o != *t))
        .collect();
    (removed, put)
}

/// Túi của nhân vật đổi từ `before` thành `after`: chỉ xoá, thêm, sửa các ô khác nhau. `before` phải là túi vừa đọc
/// (`bag_rows`) trong transaction đang mở, sau khi khoá dòng nhân vật.
pub(crate) async fn save_bag(
    db: &mut PgConnection,
    character_id: i64,
    before: &[BagItem],
    after: &[BagItem],
) -> Result<(), StoreError> {
    save_slots(db, Slots::Bag, character_id, before, after).await
}

async fn save_slots(
    db: &mut PgConnection,
    slots: Slots,
    character_id: i64,
    before: &[BagItem],
    after: &[BagItem],
) -> Result<(), StoreError> {
    let table = slots.table();
    let (gone, put) = changes(before, after, |it| it.slot);
    delete_keys(&mut *db, table, "slot", character_id, gone, |s| s as i32).await?;
    if put.is_empty() {
        return Ok(());
    }
    sqlx::query(&format!(
        "INSERT INTO {table}
             (character_id, slot, item_id, qty, durability, locked, plus, element, quality, roll, term,
              holes, stars, gems)
         SELECT $1, * FROM UNNEST($2::int2[], $3::int4[], $4::int4[], $5::int4[], $6::bool[],
                                  $7::int2[], $8::int2[], $9::int2[], $10::int8[], $11::int8[],
                                  $12::int2[], $13::int2[], $14::int8[])
         ON CONFLICT (character_id, slot) DO UPDATE SET
             item_id = EXCLUDED.item_id, qty = EXCLUDED.qty, durability = EXCLUDED.durability,
             locked = EXCLUDED.locked, plus = EXCLUDED.plus, element = EXCLUDED.element,
             quality = EXCLUDED.quality, roll = EXCLUDED.roll, term = EXCLUDED.term,
             holes = EXCLUDED.holes, stars = EXCLUDED.stars, gems = EXCLUDED.gems"
    ))
    .bind(character_id)
    .bind(put.iter().map(|i| i.slot as i16).collect::<Vec<_>>())
    .bind(put.iter().map(|i| i.item_id as i32).collect::<Vec<_>>())
    .bind(put.iter().map(|i| i.qty as i32).collect::<Vec<_>>())
    .bind(put.iter().map(|i| int(i.durability)).collect::<Vec<_>>())
    .bind(put.iter().map(|i| i.locked).collect::<Vec<_>>())
    .bind(put.iter().map(|i| i.plus as i16).collect::<Vec<_>>())
    .bind(put.iter().map(|i| i.element as i16).collect::<Vec<_>>())
    .bind(put.iter().map(|i| i.quality as i16).collect::<Vec<_>>())
    .bind(put.iter().map(|i| i.roll as i64).collect::<Vec<_>>())
    .bind(put.iter().map(|i| i.term.code()).collect::<Vec<_>>())
    .bind(put.iter().map(|i| i.gems.holes as i16).collect::<Vec<_>>())
    .bind(put.iter().map(|i| i.gems.stars as i16).collect::<Vec<_>>())
    .bind(put.iter().map(|i| i.gems.sockets_i64()).collect::<Vec<_>>())
    .execute(db)
    .await
    .map_err(backend)?;
    Ok(())
}

async fn save_equipment(
    db: &mut PgConnection,
    character_id: i64,
    before: &[Equipped],
    after: &[Equipped],
) -> Result<(), StoreError> {
    let (gone, put) = changes(before, after, |e| e.slot);
    delete_keys(&mut *db, "equipment", "slot", character_id, gone, |s| {
        s as i32
    })
    .await?;
    if put.is_empty() {
        return Ok(());
    }
    sqlx::query(
        "INSERT INTO equipment
             (character_id, slot, item_id, durability, locked, plus, element, quality, roll, term,
              holes, stars, gems)
         SELECT $1, * FROM UNNEST($2::int2[], $3::int4[], $4::int4[], $5::bool[],
                                  $6::int2[], $7::int2[], $8::int2[], $9::int8[], $10::int8[],
                                  $11::int2[], $12::int2[], $13::int8[])
         ON CONFLICT (character_id, slot) DO UPDATE SET
             item_id = EXCLUDED.item_id, durability = EXCLUDED.durability, locked = EXCLUDED.locked,
             plus = EXCLUDED.plus, element = EXCLUDED.element, quality = EXCLUDED.quality,
             roll = EXCLUDED.roll, term = EXCLUDED.term,
             holes = EXCLUDED.holes, stars = EXCLUDED.stars, gems = EXCLUDED.gems",
    )
    .bind(character_id)
    .bind(put.iter().map(|e| e.slot as i16).collect::<Vec<_>>())
    .bind(put.iter().map(|e| e.item_id as i32).collect::<Vec<_>>())
    .bind(put.iter().map(|e| int(e.durability)).collect::<Vec<_>>())
    .bind(put.iter().map(|e| e.locked).collect::<Vec<_>>())
    .bind(put.iter().map(|e| e.plus as i16).collect::<Vec<_>>())
    .bind(put.iter().map(|e| e.element as i16).collect::<Vec<_>>())
    .bind(put.iter().map(|e| e.quality as i16).collect::<Vec<_>>())
    .bind(put.iter().map(|e| e.roll as i64).collect::<Vec<_>>())
    .bind(put.iter().map(|e| e.term.code()).collect::<Vec<_>>())
    .bind(put.iter().map(|e| e.gems.holes as i16).collect::<Vec<_>>())
    .bind(put.iter().map(|e| e.gems.stars as i16).collect::<Vec<_>>())
    .bind(put.iter().map(|e| e.gems.sockets_i64()).collect::<Vec<_>>())
    .execute(db)
    .await
    .map_err(backend)?;
    Ok(())
}

async fn save_skills(
    db: &mut PgConnection,
    character_id: i64,
    before: &[SkillLevel],
    after: &[SkillLevel],
) -> Result<(), StoreError> {
    let (gone, put) = changes(before, after, |k| k.skill_id);
    delete_keys(
        &mut *db,
        "character_skills",
        "skill_id",
        character_id,
        gone,
        int,
    )
    .await?;
    if put.is_empty() {
        return Ok(());
    }
    sqlx::query(
        "INSERT INTO character_skills (character_id, skill_id, level)
         SELECT $1, * FROM UNNEST($2::int4[], $3::int2[])
         ON CONFLICT (character_id, skill_id) DO UPDATE SET level = EXCLUDED.level",
    )
    .bind(character_id)
    .bind(put.iter().map(|k| int(k.skill_id)).collect::<Vec<_>>())
    .bind(put.iter().map(|k| k.level as i16).collect::<Vec<_>>())
    .execute(db)
    .await
    .map_err(backend)?;
    Ok(())
}

/// Sổ danh hiệu đổi từ `before` thành `after`: xoá dòng không còn (hết hạn, quản trị bỏ), thêm hay sửa hạn dòng mới hoặc khác.
async fn save_titles(
    db: &mut PgConnection,
    character_id: i64,
    before: &[OwnedTitle],
    after: &[OwnedTitle],
) -> Result<(), StoreError> {
    let (gone, put) = changes(before, after, |t| t.title);
    delete_keys(
        &mut *db,
        "character_titles",
        "title",
        character_id,
        gone,
        int,
    )
    .await?;
    if put.is_empty() {
        return Ok(());
    }
    sqlx::query(
        "INSERT INTO character_titles (character_id, title, until_ms)
         SELECT $1, * FROM UNNEST($2::int4[], $3::int8[])
         ON CONFLICT (character_id, title) DO UPDATE SET until_ms = EXCLUDED.until_ms",
    )
    .bind(character_id)
    .bind(put.iter().map(|t| int(t.title)).collect::<Vec<_>>())
    .bind(put.iter().map(|t| big(t.until)).collect::<Vec<_>>())
    .execute(db)
    .await
    .map_err(backend)?;
    Ok(())
}

/// Xoá các dòng của nhân vật có cột khoá `column` thuộc `keys` (không có khoá nào thì không chạy câu lệnh).
async fn delete_keys<K>(
    db: &mut PgConnection,
    table: &str,
    column: &str,
    character_id: i64,
    keys: Vec<K>,
    to_sql: impl Fn(K) -> i32,
) -> Result<(), StoreError> {
    if keys.is_empty() {
        return Ok(());
    }
    let keys: Vec<i32> = keys.into_iter().map(to_sql).collect();
    sqlx::query(&format!(
        "DELETE FROM {table} WHERE character_id = $1 AND {column} = ANY($2)"
    ))
    .bind(character_id)
    .bind(keys)
    .execute(db)
    .await
    .map_err(backend)?;
    Ok(())
}

/// Nhiệm vụ không bao giờ bị xoá: chỉ thêm hay sửa các dòng mới hoặc khác.
async fn save_quests(
    db: &mut PgConnection,
    character_id: i64,
    before: &[QuestProgress],
    after: &[QuestProgress],
) -> Result<(), StoreError> {
    let put: Vec<&QuestProgress> = after.iter().filter(|q| !before.contains(q)).collect();
    if put.is_empty() {
        return Ok(());
    }
    sqlx::query(
        "INSERT INTO character_quests (character_id, quest_id, step, progress, done)
         SELECT $1, * FROM UNNEST($2::int4[], $3::int2[], $4::int4[], $5::bool[])
         ON CONFLICT (character_id, quest_id) DO UPDATE
         SET step = EXCLUDED.step, progress = EXCLUDED.progress, done = EXCLUDED.done,
             updated_at = now()",
    )
    .bind(character_id)
    .bind(put.iter().map(|q| int(q.quest_id)).collect::<Vec<_>>())
    .bind(put.iter().map(|q| q.step as i16).collect::<Vec<_>>())
    .bind(put.iter().map(|q| int(q.progress)).collect::<Vec<_>>())
    .bind(put.iter().map(|q| q.done).collect::<Vec<_>>())
    .execute(db)
    .await
    .map_err(backend)?;
    Ok(())
}

pub(crate) fn date_text(d: Date) -> String {
    format!("{:04}-{:02}-{:02}", d.year, d.month, d.day)
}

async fn save_daily(db: &mut PgConnection, character_id: i64, d: &Daily) -> Result<(), StoreError> {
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
    .execute(db)
    .await
    .map_err(backend)?;
    Ok(())
}

#[cfg(test)]
mod tests {
    use super::changes;

    #[test]
    fn changes_keep_only_what_differs() {
        // (khoá, giá trị)
        let before = [(0u8, 1), (1, 1), (2, 1)];
        let after = [(0u8, 1), (2, 5), (3, 1)];
        let (gone, put) = changes(&before, &after, |t| t.0);
        assert_eq!(gone, vec![1]);
        assert_eq!(put, vec![&(2, 5), &(3, 1)]);
    }

    #[test]
    fn no_change_writes_nothing() {
        let same = [(0u8, 1), (1, 2)];
        let (gone, put) = changes(&same, &same, |t| t.0);
        assert!(gone.is_empty() && put.is_empty());
    }
}
