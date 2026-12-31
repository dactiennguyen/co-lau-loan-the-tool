//! Phúc lợi của `PgStore` (migration 0015; số lượt Lật hình may mắn trong ngày: 0030; Điểm năng động: 0031; giờ tự động: 0039;
//! lượt mua tuần của cửa hàng: 0054; thưởng mốc Lật hình: 0062; mốc tiêu Kim: 0071; Sự kiện Noel: 0078; đổi điểm năng động lấy vật phẩm: 0067;
//! sau khi gộp migration: mốc nạp 0002; lượt leo Thập Nhị Ải 0007): đọc và
//! ghi trong transaction của `update_player`.

use sqlx::{PgConnection, Row};

use game_core::common::Date;
use game_core::model::{Activity, AutoTime, ShopWeek, Snow, Spend, Topup, Welfare};

use crate::StoreError;

fn db(e: sqlx::Error) -> StoreError {
    StoreError::Backend(e.to_string())
}

fn small(v: u32) -> i32 {
    v.min(i32::MAX as u32) as i32
}

fn ids(v: &[u32]) -> Vec<i32> {
    v.iter().map(|&i| i.min(i32::MAX as u32) as i32).collect()
}

fn from_ids(v: Vec<i32>) -> Vec<u32> {
    v.into_iter().map(|i| i.max(0) as u32).collect()
}

/// `shop_bought`: các bộ ba (mã cửa hàng, ô, số đã mua) nối liền.
fn bought_cells(v: &[(u16, u32, u16)]) -> Vec<i64> {
    v.iter()
        .flat_map(|&(s, o, n)| [s as i64, o as i64, n as i64])
        .collect()
}

fn from_bought(v: Vec<i64>) -> Vec<(u16, u32, u16)> {
    v.chunks_exact(3)
        .map(|c| {
            (
                c[0].clamp(0, u16::MAX as i64) as u16,
                c[1].clamp(0, u32::MAX as i64) as u32,
                c[2].clamp(0, u16::MAX as i64) as u16,
            )
        })
        .collect()
}

/// Chưa có dòng thì chưa dùng Phúc lợi lần nào.
pub(crate) async fn load(db_: &mut PgConnection, character_id: i64) -> Result<Welfare, StoreError> {
    let row = sqlx::query(
        "SELECT checkin_month, checkin_days, month_claimed, level_claimed,
                to_char(online_day, 'YYYY-MM-DD') AS online_day, online_secs, online_claimed,
                to_char(lucky_day, 'YYYY-MM-DD') AS lucky_day, lucky_flips,
                to_char(activity_week, 'YYYY-MM-DD') AS activity_week, activity_points,
                to_char(activity_day, 'YYYY-MM-DD') AS activity_day,
                activity_quests, activity_wins, activity_boss,
                activity_spent, activity_items, activity_item_counts,
                auto_bought_ms, to_char(auto_day, 'YYYY-MM-DD') AS auto_day, auto_free_used_ms,
                to_char(shop_week, 'YYYY-MM-DD') AS shop_week, shop_bought,
                lucky_event, lucky_event_flips, lucky_sent,
                spend_event, spend_total, spend_claimed, topup_events, topup_ids,
                snow_event, snow_boxes, snow_built, snow_built_at, snow_box_claimed, snow_build_claimed,
                snow_opened_items, snow_opened_counts, snow_crafted_items, snow_crafted_counts,
                to_char(snow_day, 'YYYY-MM-DD') AS snow_day, snow_map_drops, snow_ln_drops,
                snow_free_taken, snow_quests, snow_bought, trial::text AS trial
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
        lucky_event: r.get::<i64, _>("lucky_event").max(0) as u64,
        lucky_event_flips: r.get::<i32, _>("lucky_event_flips").max(0) as u32,
        lucky_sent: from_ids(r.get("lucky_sent")),
        spend: Spend {
            event: r.get::<i64, _>("spend_event").max(0) as u64,
            total: r.get::<i64, _>("spend_total").max(0) as u64,
            claimed: from_ids(r.get("spend_claimed")),
        },
        topup: Topup {
            claimed: r
                .get::<Vec<i64>, _>("topup_events")
                .into_iter()
                .map(|e| e.max(0) as u64)
                .zip(from_ids(r.get("topup_ids")))
                .collect(),
        },
        snow: Snow {
            event: r.get::<i64, _>("snow_event").max(0) as u64,
            boxes: r.get::<i32, _>("snow_boxes").max(0) as u32,
            built: r.get::<i32, _>("snow_built").max(0) as u32,
            built_at: r.get::<i64, _>("snow_built_at").max(0) as u64,
            opened: from_ids(r.get("snow_opened_items"))
                .into_iter()
                .zip(from_ids(r.get("snow_opened_counts")))
                .collect(),
            crafted: from_ids(r.get("snow_crafted_items"))
                .into_iter()
                .zip(from_ids(r.get("snow_crafted_counts")))
                .collect(),
            box_claimed: from_ids(r.get("snow_box_claimed")),
            build_claimed: from_ids(r.get("snow_build_claimed")),
            day: r
                .get::<Option<String>, _>("snow_day")
                .and_then(|d| Date::parse(&d)),
            map_drops: r.get::<i32, _>("snow_map_drops").max(0) as u32,
            ln_drops: r.get::<i32, _>("snow_ln_drops").max(0) as u32,
            free_taken: r.get("snow_free_taken"),
            quests: r.get::<i32, _>("snow_quests").max(0) as u32,
            bought: r.get::<i32, _>("snow_bought").max(0) as u32,
        },
        activity: Activity {
            week: r
                .get::<Option<String>, _>("activity_week")
                .and_then(|d| Date::parse(&d)),
            points: r.get::<i32, _>("activity_points").max(0) as u32,
            spent: r.get::<i32, _>("activity_spent").max(0) as u32,
            items: from_ids(r.get("activity_items"))
                .into_iter()
                .zip(from_ids(r.get("activity_item_counts")))
                .collect(),
            day: r
                .get::<Option<String>, _>("activity_day")
                .and_then(|d| Date::parse(&d)),
            quests: r.get::<i16, _>("activity_quests").clamp(0, u8::MAX as i16) as u8,
            wins: r.get::<i32, _>("activity_wins").max(0) as u32,
            boss: r.get("activity_boss"),
        },
        auto: AutoTime {
            bought_ms: r.get::<i64, _>("auto_bought_ms").max(0) as u64,
            day: r
                .get::<Option<String>, _>("auto_day")
                .and_then(|d| Date::parse(&d)),
            free_used_ms: r.get::<i64, _>("auto_free_used_ms").max(0) as u64,
        },
        shop_week: ShopWeek {
            week: r
                .get::<Option<String>, _>("shop_week")
                .and_then(|d| Date::parse(&d)),
            bought: from_bought(r.get("shop_bought")),
        },
        // Không đọc được (khuôn đã đổi) thì coi như chưa leo, không chặn người chơi vào game. Ghi log kèm JSON cũ: lần lưu sau
        // ghi đè, quà đang giữ và Kim đã trả của lượt đó chỉ còn trong log để quản trị đền.
        trial: r
            .get::<Option<String>, _>("trial")
            .and_then(|t| match serde_json::from_str(&t) {
                Ok(run) => Some(run),
                Err(e) => {
                    tracing::warn!(
                        "nhân vật {character_id}: lượt Thập Nhị Ải lưu trong database không đọc được ({e}), coi như chưa leo: {t}"
                    );
                    None
                }
            }),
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
    let a = &w.activity;
    sqlx::query(
        "INSERT INTO character_welfare
             (character_id, checkin_month, checkin_days, month_claimed, level_claimed,
              online_day, online_secs, online_claimed, lucky_day, lucky_flips,
              activity_week, activity_points, activity_day, activity_quests,
              activity_wins, activity_boss, auto_bought_ms, auto_day, auto_free_used_ms,
              shop_week, shop_bought, lucky_event, lucky_event_flips, lucky_sent,
              activity_spent, activity_items, activity_item_counts,
              spend_event, spend_total, spend_claimed,
              snow_event, snow_boxes, snow_built, snow_box_claimed, snow_build_claimed, snow_day,
              snow_map_drops, snow_ln_drops, snow_free_taken, snow_quests, snow_bought, snow_built_at,
              snow_opened_items, snow_opened_counts, snow_crafted_items, snow_crafted_counts,
              topup_events, topup_ids, trial)
         VALUES ($1, $2, $3, $4, $5, $6::date, $7, $8, $9::date, $10,
                 $11::date, $12, $13::date, $14, $15, $16, $17, $18::date, $19,
                 $20::date, $21, $22, $23, $24, $25, $26, $27,
                 $28, $29, $30,
                 $31, $32, $33, $34, $35, $36::date, $37, $38, $39, $40, $41, $42, $43, $44, $45, $46,
                 $47, $48, $49::jsonb)
         ON CONFLICT (character_id) DO UPDATE
         SET checkin_month = $2, checkin_days = $3, month_claimed = $4, level_claimed = $5,
             online_day = $6::date, online_secs = $7, online_claimed = $8, lucky_day = $9::date,
             lucky_flips = $10, activity_week = $11::date, activity_points = $12,
             activity_day = $13::date, activity_quests = $14,
             activity_wins = $15, activity_boss = $16, auto_bought_ms = $17, auto_day = $18::date,
             auto_free_used_ms = $19, shop_week = $20::date, shop_bought = $21,
             lucky_event = $22, lucky_event_flips = $23, lucky_sent = $24,
             activity_spent = $25, activity_items = $26, activity_item_counts = $27,
             spend_event = $28, spend_total = $29, spend_claimed = $30,
             snow_event = $31, snow_boxes = $32, snow_built = $33, snow_box_claimed = $34,
             snow_build_claimed = $35, snow_day = $36::date, snow_map_drops = $37,
             snow_ln_drops = $38, snow_free_taken = $39, snow_quests = $40, snow_bought = $41, snow_built_at = $42,
             snow_opened_items = $43, snow_opened_counts = $44,
             snow_crafted_items = $45, snow_crafted_counts = $46,
             topup_events = $47, topup_ids = $48, trial = $49::jsonb,
             updated_at = now()",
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
    .bind(a.week.map(text))
    .bind(a.points.min(i32::MAX as u32) as i32)
    .bind(a.day.map(text))
    .bind(a.quests as i16)
    .bind(a.wins.min(i32::MAX as u32) as i32)
    .bind(a.boss)
    .bind(w.auto.bought_ms.min(i64::MAX as u64) as i64)
    .bind(w.auto.day.map(text))
    .bind(w.auto.free_used_ms.min(i64::MAX as u64) as i64)
    .bind(w.shop_week.week.map(text))
    .bind(bought_cells(&w.shop_week.bought))
    .bind(w.lucky_event.min(i64::MAX as u64) as i64)
    .bind(w.lucky_event_flips.min(i32::MAX as u32) as i32)
    .bind(ids(&w.lucky_sent))
    .bind(a.spent.min(i32::MAX as u32) as i32)
    .bind(ids(&a.items.iter().map(|&(i, _)| i).collect::<Vec<_>>()))
    .bind(ids(&a.items.iter().map(|&(_, n)| n).collect::<Vec<_>>()))
    .bind(w.spend.event.min(i64::MAX as u64) as i64)
    .bind(w.spend.total.min(i64::MAX as u64) as i64)
    .bind(ids(&w.spend.claimed))
    .bind(w.snow.event.min(i64::MAX as u64) as i64)
    .bind(small(w.snow.boxes))
    .bind(small(w.snow.built))
    .bind(ids(&w.snow.box_claimed))
    .bind(ids(&w.snow.build_claimed))
    .bind(w.snow.day.map(text))
    .bind(small(w.snow.map_drops))
    .bind(small(w.snow.ln_drops))
    .bind(w.snow.free_taken)
    .bind(small(w.snow.quests))
    .bind(small(w.snow.bought))
    .bind(w.snow.built_at.min(i64::MAX as u64) as i64)
    .bind(ids(&w.snow.opened.iter().map(|&(i, _)| i).collect::<Vec<_>>()))
    .bind(ids(&w.snow.opened.iter().map(|&(_, n)| n).collect::<Vec<_>>()))
    .bind(ids(&w.snow.crafted.iter().map(|&(i, _)| i).collect::<Vec<_>>()))
    .bind(ids(&w.snow.crafted.iter().map(|&(_, n)| n).collect::<Vec<_>>()))
    .bind(
        w.topup
            .claimed
            .iter()
            .map(|&(e, _)| e.min(i64::MAX as u64) as i64)
            .collect::<Vec<_>>(),
    )
    .bind(ids(&w.topup.claimed.iter().map(|&(_, i)| i).collect::<Vec<_>>()))
    .bind(w.trial.as_ref().and_then(|t| serde_json::to_string(t).ok()))
    .execute(db_)
    .await
    .map_err(db)?;
    Ok(())
}
