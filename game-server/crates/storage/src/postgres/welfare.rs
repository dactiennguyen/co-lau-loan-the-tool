//! Phúc lợi của `PgStore` (migration 0015; số lượt Lật hình may mắn trong ngày: 0030): đọc và ghi trong transaction
//! của `update_player`.

use sqlx::{PgConnection, Row};

use game_core::model::Welfare;
use game_core::rules::Date;

use crate::StoreError;

fn db(e: sqlx::Error) -> StoreError {
    StoreError::Backend(e.to_string())
}

fn ids(v: &[u32]) -> Vec<i32> {
    v.iter().map(|&i| i.min(i32::MAX as u32) as i32).collect()
}

fn from_ids(v: Vec<i32>) -> Vec<u32> {
    v.into_iter().map(|i| i.max(0) as u32).collect()
}

/// Chưa có dòng thì chưa dùng Phúc lợi lần nào.
pub(crate) async fn load(db_: &mut PgConnection, character_id: i64) -> Result<Welfare, StoreError> {
    let row = sqlx::query(
        "SELECT checkin_month, checkin_days, month_claimed, level_claimed,
                to_char(online_day, 'YYYY-MM-DD') AS online_day, online_secs, online_claimed,
                to_char(lucky_day, 'YYYY-MM-DD') AS lucky_day, lucky_flips
         FROM character_welfare WHERE character_id = $1",
    )
    .bind(character_id)
    .fetch_optional(db_)
    .await
    .map_err(db)?;
    let Some(r) = row else {
        return Ok(Welfare::default());
    };
    Ok(Welfare {
        month: r.get::<i32, _>("checkin_month").max(0) as u32,
        days: r.get::<i32, _>("checkin_days").max(0) as u32,
        month_claimed: from_ids(r.get("month_claimed")),
        level_claimed: from_ids(r.get("level_claimed")),
        online_day: r
            .get::<Option<String>, _>("online_day")
            .and_then(|d| Date::parse(&d)),
        online_secs: r.get::<i32, _>("online_secs").max(0) as u32,
        online_claimed: from_ids(r.get("online_claimed")),
        lucky_day: r
            .get::<Option<String>, _>("lucky_day")
            .and_then(|d| Date::parse(&d)),
        lucky_flips: r.get::<i32, _>("lucky_flips").max(0) as u32,
    })
}

pub(crate) async fn save(
    db_: &mut PgConnection,
    character_id: i64,
    w: &Welfare,
) -> Result<(), StoreError> {
    let text = |d: Date| format!("{:04}-{:02}-{:02}", d.year, d.month, d.day);
    let day = w.online_day.map(text);
    let lucky_day = w.lucky_day.map(text);
    sqlx::query(
        "INSERT INTO character_welfare
             (character_id, checkin_month, checkin_days, month_claimed, level_claimed,
              online_day, online_secs, online_claimed, lucky_day, lucky_flips)
         VALUES ($1, $2, $3, $4, $5, $6::date, $7, $8, $9::date, $10)
         ON CONFLICT (character_id) DO UPDATE
         SET checkin_month = $2, checkin_days = $3, month_claimed = $4, level_claimed = $5,
             online_day = $6::date, online_secs = $7, online_claimed = $8, lucky_day = $9::date,
             lucky_flips = $10, updated_at = now()",
    )
    .bind(character_id)
    .bind(w.month.min(i32::MAX as u32) as i32)
    // Tối đa bit 30 (ngày 31), vừa INTEGER dương.
    .bind((w.days & 0x7FFF_FFFF) as i32)
    .bind(ids(&w.month_claimed))
    .bind(ids(&w.level_claimed))
    .bind(day)
    .bind(w.online_secs.min(i32::MAX as u32) as i32)
    .bind(ids(&w.online_claimed))
    .bind(lucky_day)
    .bind(w.lucky_flips.min(i32::MAX as u32) as i32)
    .execute(db_)
    .await
    .map_err(db)?;
    Ok(())
}
