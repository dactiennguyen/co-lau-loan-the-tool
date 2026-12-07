//! Sứ quân của `PgStore` (migration 0051, 0053): bảng `clans` (tài liệu JSONB), `clan_members`, `clan_waits`.

use std::collections::HashSet;

use sqlx::Row as _;

use game_core::action::GameError;
use game_core::clan::Clan;
use game_core::data::Catalog;
use game_core::ground::GroundError;
use game_core::items::{self, Grant};
use game_core::model::BagItem;
use game_core::wallet;
use sqlx::PgConnection;

use super::mail::{lock_purse, save_purse};
use super::{backend, big, player, PgStore};
use crate::{BoxFuture, ClanStore, ClanWrite, StoreError};

impl ClanStore for PgStore {
    fn clan_load(
        &self,
        now: u64,
    ) -> BoxFuture<'_, Result<(Vec<Clan>, Vec<(i64, u64)>), StoreError>> {
        Box::pin(async move {
            let members: HashSet<(i32, i64)> =
                sqlx::query("SELECT clan_id, character_id FROM clan_members")
                    .fetch_all(&self.pool)
                    .await
                    .map_err(backend)?
                    .iter()
                    .map(|r| (r.get("clan_id"), r.get("character_id")))
                    .collect();
            let rows = sqlx::query("SELECT id, data::text AS data FROM clans ORDER BY id")
                .fetch_all(&self.pool)
                .await
                .map_err(backend)?;
            let mut clans = Vec::with_capacity(rows.len());
            for r in &rows {
                let id: i32 = r.get("id");
                let text: String = r.get("data");
                let mut c: Clan = serde_json::from_str(&text)
                    .map_err(|e| StoreError::Backend(format!("sứ quân {id}: {e}")))?;
                c.id = id as u32;
                // Nhân vật bị xoá: `clan_members` đã mất dòng (ON DELETE CASCADE), bỏ khỏi tài liệu.
                c.members.retain(|m| members.contains(&(id, m.id)));
                clans.push(c);
            }
            let waits =
                sqlx::query("SELECT character_id, until_ms FROM clan_waits WHERE until_ms > $1")
                    .bind(big(now))
                    .fetch_all(&self.pool)
                    .await
                    .map_err(backend)?
                    .iter()
                    .map(|r| {
                        (
                            r.get("character_id"),
                            r.get::<i64, _>("until_ms").max(0) as u64,
                        )
                    })
                    .collect();
            Ok((clans, waits))
        })
    }

    fn clan_commit(
        &self,
        w: ClanWrite,
    ) -> BoxFuture<'_, Result<Result<(), GameError>, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool.begin().await.map_err(backend)?;
            // Thứ tự khoá như mọi thao tác khác: dòng nhân vật trước.
            if let Some((id, charge)) = w.charge {
                let mut c = lock_purse(&mut tx, id).await?;
                if let Err(e) = wallet::pay(&mut c, charge.currency, charge.amount) {
                    return Ok(Err(e.into()));
                }
                sqlx::query(
                    "UPDATE characters SET xu = $2, xu_khoa = $3, luong = $4 WHERE id = $1",
                )
                .bind(id)
                .bind(big(c.xu))
                .bind(big(c.xu_khoa))
                .bind(big(c.luong))
                .execute(&mut *tx)
                .await
                .map_err(backend)?;
            }
            write(&mut tx, &w).await?;
            tx.commit().await.map_err(backend)?;
            Ok(Ok(()))
        })
    }

    fn clan_next_id(&self) -> BoxFuture<'_, Result<u32, StoreError>> {
        Box::pin(async move {
            let id: i32 = sqlx::query_scalar("SELECT nextval('clan_id_seq')::int")
                .fetch_one(&self.pool)
                .await
                .map_err(backend)?;
            Ok(id.max(1) as u32)
        })
    }

    fn clan_commit_grant<'a>(
        &'a self,
        cat: &'a Catalog,
        w: ClanWrite,
        character: i64,
        grant: Vec<Grant>,
    ) -> BoxFuture<'a, Result<Result<(Vec<BagItem>, Vec<BagItem>), GameError>, StoreError>> {
        Box::pin(async move {
            let mut tx = self.pool.begin().await.map_err(backend)?;
            // Dòng nhân vật trước, như mọi thao tác khác.
            let mut c = lock_purse(&mut tx, character).await?;
            if let Some((id, charge)) = w.charge {
                if id != character {
                    return Err(StoreError::Backend(format!(
                        "clan_commit_grant: trừ tiền của {id} khác người nhận {character}"
                    )));
                }
                if let Err(e) = wallet::pay(&mut c, charge.currency, charge.amount) {
                    return Ok(Err(e.into()));
                }
            }
            let before = player::bag_rows(&mut tx, character).await?;
            let mut bag = before.clone();
            if !items::add_grants(cat, &mut bag, items::capacity(&c), &grant) {
                return Ok(Err(GroundError::BagFull.into()));
            }
            save_purse(&mut tx, &c, &before, &bag).await?;
            write(&mut tx, &w).await?;
            tx.commit().await.map_err(backend)?;
            Ok(Ok((before, bag)))
        })
    }
}

/// Phần sứ quân của một `ClanWrite` (trừ tiền): xoá, ghi đè tài liệu và thành viên, thời gian chờ.
async fn write(db: &mut PgConnection, w: &ClanWrite) -> Result<(), StoreError> {
    for id in &w.delete {
        sqlx::query("DELETE FROM clans WHERE id = $1")
            .bind(*id as i32)
            .execute(&mut *db)
            .await
            .map_err(backend)?;
    }
    for c in &w.save {
        let data = serde_json::to_string(c).map_err(|e| StoreError::Backend(e.to_string()))?;
        sqlx::query(
            "INSERT INTO clans (id, name_key, data, updated_at) VALUES ($1, $2, $3::jsonb, $4)
             ON CONFLICT (id) DO UPDATE SET
               name_key = EXCLUDED.name_key, data = EXCLUDED.data, updated_at = EXCLUDED.updated_at",
        )
        .bind(c.id as i32)
        .bind(c.name.to_lowercase())
        .bind(&data)
        .bind(big(w.now))
        .execute(&mut *db)
        .await
        .map_err(backend)?;
        sqlx::query("DELETE FROM clan_members WHERE clan_id = $1")
            .bind(c.id as i32)
            .execute(&mut *db)
            .await
            .map_err(backend)?;
        let ids: Vec<i64> = c.members.iter().map(|m| m.id).collect();
        // Nhân vật đã xoá thì bỏ qua (SELECT từ characters).
        sqlx::query(
            "INSERT INTO clan_members (character_id, clan_id)
             SELECT id, $2 FROM characters WHERE id = ANY($1)",
        )
        .bind(&ids)
        .bind(c.id as i32)
        .execute(&mut *db)
        .await
        .map_err(backend)?;
    }
    for (id, until) in &w.waits {
        if *until == 0 {
            sqlx::query("DELETE FROM clan_waits WHERE character_id = $1")
                .bind(id)
                .execute(&mut *db)
                .await
                .map_err(backend)?;
        } else {
            sqlx::query(
                "INSERT INTO clan_waits (character_id, until_ms)
                 SELECT id, $2 FROM characters WHERE id = $1
                 ON CONFLICT (character_id) DO UPDATE SET until_ms = EXCLUDED.until_ms",
            )
            .bind(id)
            .bind(big(*until))
            .execute(&mut *db)
            .await
            .map_err(backend)?;
        }
    }
    Ok(())
}
