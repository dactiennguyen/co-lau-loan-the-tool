//! Sứ quân cho trang quản trị (`game-admin`, docs/rules/admin.md#sứ-quân): đọc sổ trong bộ nhớ, sửa cáo thị, đổi tên, giải
//! tán ngay, mời thành viên ra, trao chức Chủ soái, chỉnh Thanh thế / quân lương / cấp, xoá lịch sử kênh sứ quân, trả lại
//! lượt Tiễu phỉ / Phỉ tướng tuần này, huỷ giải tán đang chờ, đặt cấp Binh pháp. Ghi như lệnh của người chơi
//! (`write::commit` rồi đổi sổ, báo thành viên đang online). Dùng qua `admin_support`.

use game_core::action::GameError;
use game_core::clan::{Adjust, Clan, Plan, RaidKind};
use game_storage::{ClanWrite, StoreError};

use super::write::Wrote;
use crate::packets::clan_info::chat_history_body;
use crate::prelude::s2c;
use crate::Shared;

/// Việc quản trị với một sứ quân.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum ClanAdminAct {
    /// Cáo thị mới (rỗng là xoá).
    Notice(String),
    /// Tên mới (tên vi phạm).
    Rename(String),
    /// Giải tán ngay.
    Disband,
    /// Mời nhân vật này ra.
    Kick(i64),
    /// Trao chức Chủ soái cho nhân vật này.
    Leader(i64),
    /// Cộng Thanh thế, quân lương; đặt cấp.
    Adjust(Adjust),
    /// Xoá lịch sử kênh sứ quân.
    ClearChat,
    /// Trả lại một lượt Tiễu phỉ / Phỉ tướng đã khởi binh tuần này.
    Refund(RaidKind),
    /// Huỷ giải tán đang chờ.
    CancelDisband,
    /// Đặt cấp Binh pháp `tactic` thành `level` (0 là bỏ).
    Tactic { tactic: u8, level: u8 },
}

/// Nạp lại sổ sứ quân từ database (như lúc server khởi động): dữ liệu đã sửa thẳng trong database, test. Ghi các đổi trong
/// bộ nhớ chưa ghi (trận thắng, Tiễu phỉ…) trước (`sweep`); không ghi được thì không nạp (không làm mất các đổi đó).
pub async fn clan_reload(shared: &Shared) -> Result<(), StoreError> {
    if !super::sweep(shared).await {
        return Err(StoreError::Backend(
            "sứ quân: không ghi được các đổi chưa ghi, không nạp lại".into(),
        ));
    }
    super::load(shared).await
}

/// Bản sao mọi sứ quân (cả đang giải tán), theo mã.
pub async fn clan_list(shared: &Shared) -> Vec<Clan> {
    shared.clans.lock().await.clans().cloned().collect()
}

/// Bản sao một sứ quân.
pub async fn clan_get(shared: &Shared, id: u32) -> Option<Clan> {
    shared.clans.lock().await.clan(id).cloned()
}

/// Tab Sứ quân của BXH (top 100) như người chơi thấy.
pub async fn clan_ranking(shared: &Shared) -> Vec<game_core::ranking::Row> {
    super::ranking(shared, 0).await.0
}

/// Làm `act` với sứ quân `id`: `Ok(Err(_))` khi luật từ chối (không có sứ quân, tên trùng…), không ghi gì. Được thì trả
/// sứ quân sau khi đổi (`None` khi đã giải tán).
pub async fn clan_admin(
    shared: &Shared,
    id: u32,
    act: ClanAdminAct,
) -> Result<Result<Option<Clan>, GameError>, StoreError> {
    let now = (shared.clock)();
    let cat = shared.cat();
    let mut book = shared.clans.lock().await;
    let plan: Result<Plan, GameError> = match &act {
        ClanAdminAct::Notice(t) => cat
            .clan_rules
            .check_notice(t)
            .map_err(GameError::from)
            .and_then(|_| book.admin_notice(id, t, now)),
        ClanAdminAct::Rename(n) => cat
            .clan_rules
            .check_name(n)
            .map_err(GameError::from)
            .and_then(|_| book.admin_rename(id, n, now)),
        ClanAdminAct::Disband => book.admin_disband(id),
        ClanAdminAct::Kick(who) => book.admin_kick(id, *who, now),
        ClanAdminAct::Leader(who) => book.admin_leader(id, *who, now),
        ClanAdminAct::Adjust(a) => book.admin_adjust(id, *a, now),
        ClanAdminAct::ClearChat => book.admin_clear_chat(id, now),
        ClanAdminAct::Refund(kind) => book.admin_refund(id, *kind, now),
        ClanAdminAct::CancelDisband => book.admin_cancel_disband(id, now),
        ClanAdminAct::Tactic { tactic, level } => {
            book.admin_tactic(&cat.clan_camp, id, *tactic, *level, now)
        }
    };
    let plan = match plan {
        Ok(p) => p,
        Err(e) => return Ok(Err(e)),
    };
    let cw = ClanWrite {
        charge: None,
        save: plan.save.clone(),
        delete: plan.delete.clone(),
        waits: plan.waits.clone(),
        now,
    };
    match super::write::commit(shared, &mut book, &plan, "quản trị", now, || {
        shared.store.clan_commit(cw)
    })
    .await
    {
        Wrote::Done(_) => {}
        Wrote::Refused(e) => return Ok(Err(e)),
        Wrote::Failed { unsure } => {
            return Err(StoreError::Backend(Wrote::<()>::failed_text(unsure).into()))
        }
    }
    super::fan_out(shared, &mut book, &plan, 0, now);
    if let ClanAdminAct::Refund(_) = act {
        // Tab Hoạt động của thành viên đang online: lượt tuần còn lại.
        for m in book.clan(id).map(|c| c.members.clone()).unwrap_or_default() {
            let body = super::raid::activity_of(&book, &cat, m.id, now);
            shared.presence.send_to(&[m.id], s2c::CLAN, &body);
        }
    }
    if act == ClanAdminAct::ClearChat {
        // Lịch sử rỗng cờ thay (`s2c/1266` cờ 1): máy đang mở xoá kênh sứ quân ngay.
        if let Some(c) = book.clan(id) {
            let ids: Vec<i64> = c.members.iter().map(|m| m.id).collect();
            let body = chat_history_body(true, &c.chat);
            shared.presence.send_to(&ids, s2c::CLAN_CHAT, &body);
        }
    }
    Ok(Ok(book.clan(id).cloned()))
}

#[cfg(test)]
mod tests {
    use std::sync::Arc;

    use game_core::clan::{Actor, Book};
    use game_core::common::Date;
    use game_core::data::Catalog;
    use game_core::model::{Account, Character};
    use game_storage::{ClanStore, MemoryStore, Store};

    use super::*;
    use crate::presence::{self, Event, Pick, Session};
    use crate::PlayerInfo;

    #[tokio::test]
    async fn reload_writes_changes_not_yet_saved_first() {
        let store = Arc::new(MemoryStore::default());
        let shared = Shared::with_today(store.clone(), || Date {
            year: 2026,
            month: 12,
            day: 7,
        })
        .with_catalog(Catalog::builtin());
        store
            .insert_account(Account {
                username: "u1".into(),
                full_name: "Thử".into(),
                birth_date: "2000-01-01".into(),
                email: "u1@example.com".into(),
                salt: [1; 16],
                hash: [2; 32],
                iterations: 1,
                locked_until: None,
                lock_reason: None,
                clone: false,
                email_verified_at: None,
            })
            .await
            .unwrap();
        let c = Character {
            username: "u1".into(),
            name: "NguoiChoiA".into(),
            level: 60,
            ..Character::default()
        };
        let id = store.insert_character(c, vec![]).await.unwrap().id;
        let now = (shared.clock)();
        let book = Book::default();
        let actor = Actor {
            id,
            name: "NguoiChoiA".into(),
            level: 60,
        };
        let plan = book.create(&actor, "Long Ho", 1, 1, now).unwrap();
        store
            .clan_commit(ClanWrite {
                save: plan.save.clone(),
                now,
                ..ClanWrite::default()
            })
            .await
            .unwrap()
            .unwrap();
        clan_reload(&shared).await.unwrap();
        let before = clan_get(&shared, 1).await.unwrap().prestige;
        // Trận thắng chỉ đổi sổ trong bộ nhớ (việc nền ghi sau); nạp lại không được làm mất nó.
        super::super::battle_won(&shared, id).await;
        clan_reload(&shared).await.unwrap();
        assert_eq!(clan_get(&shared, 1).await.unwrap().prestige, before + 1);
    }

    async fn account(store: &MemoryStore, user: &str) -> i64 {
        store
            .insert_account(Account {
                username: user.into(),
                full_name: "Thử".into(),
                birth_date: "2000-01-01".into(),
                email: format!("{user}@example.com"),
                salt: [1; 16],
                hash: [2; 32],
                iterations: 1,
                locked_until: None,
                lock_reason: None,
                clone: false,
                email_verified_at: None,
            })
            .await
            .unwrap();
        let c = Character {
            username: user.into(),
            name: format!("Nguoi{user}"),
            level: 60,
            map: 26,
            ..Character::default()
        };
        store.insert_character(c, vec![]).await.unwrap().id
    }

    /// Người đang hiện trên bản đồ (Doanh Trại của sứ quân `clan`).
    async fn online(shared: &Shared, id: i64, clan: u32) -> Session {
        let mut s = shared.presence.claim(id).await.unwrap();
        let c = Character {
            id,
            name: format!("N{id}"),
            map: 26,
            ..Character::default()
        };
        shared
            .presence
            .show(
                &mut s,
                PlayerInfo::of(&c, false),
                Pick::Camp(clan),
                std::time::Instant::now(),
            )
            .unwrap();
        s
    }

    /// Có `Event::RaidOver` (xét lại chỗ đứng theo sứ quân) trong các gói đang chờ.
    async fn told_to_move(s: Session) -> bool {
        let mut s = Some(s);
        loop {
            let ev =
                tokio::time::timeout(std::time::Duration::from_millis(50), presence::next(&mut s))
                    .await;
            match ev {
                Ok(Event::RaidOver) => return true,
                Ok(_) => {}
                Err(_) => return false,
            }
        }
    }

    /// Sứ quân giải tán (quản trị giải tán ngay, hay tới giờ giải tán ở việc nền): thành viên đang online được báo xét lại
    /// chỗ đứng (Doanh Trại, ải Tiễu phỉ thì về chỗ vào), người ngoài thì không.
    #[tokio::test]
    async fn disbanded_members_are_told_to_leave_the_camp() {
        let store = Arc::new(MemoryStore::default());
        let clock: fn() -> u64 = || 1_800_000_000_000;
        let shared = Shared::with_today(store.clone(), || Date {
            year: 2026,
            month: 12,
            day: 7,
        })
        .with_catalog(Catalog::builtin())
        .with_clock(clock);
        let now = clock();
        let (a, b, outsider) = (
            account(&store, "u1").await,
            account(&store, "u2").await,
            account(&store, "u3").await,
        );
        let book = Book::default();
        for (who, name) in [(a, "Long Ho"), (b, "Phuong Hoang")] {
            let actor = Actor {
                id: who,
                name: format!("N{who}"),
                level: 60,
            };
            let mut plan = book.create(&actor, name, 1, 1, now).unwrap();
            plan.save[0].id = who as u32;
            if who == b {
                // Sứ quân thứ hai đã tới giờ giải tán.
                plan.save[0].disband_at = now - 1;
            }
            store
                .clan_commit(ClanWrite {
                    save: plan.save.clone(),
                    now,
                    ..ClanWrite::default()
                })
                .await
                .unwrap()
                .unwrap();
        }
        super::super::load(&shared).await.unwrap();

        let (sa, so) = (
            online(&shared, a, a as u32).await,
            online(&shared, outsider, 0).await,
        );
        clan_admin(&shared, a as u32, ClanAdminAct::Disband)
            .await
            .unwrap()
            .unwrap();
        assert!(told_to_move(sa).await);
        assert!(!told_to_move(so).await);

        let sb = online(&shared, b, b as u32).await;
        assert!(super::super::sweep(&shared).await);
        assert!(clan_get(&shared, b as u32).await.is_none());
        assert!(told_to_move(sb).await);
    }

    /// Quản trị mời ra: người đó (đang ở Doanh Trại) được báo xét lại chỗ đứng, Chủ soái ở lại thì không.
    #[tokio::test]
    async fn a_kicked_member_is_told_to_leave_the_camp() {
        let store = Arc::new(MemoryStore::default());
        let clock: fn() -> u64 = || 1_800_000_000_000;
        let shared = Shared::with_today(store.clone(), || Date {
            year: 2026,
            month: 12,
            day: 7,
        })
        .with_catalog(Catalog::builtin())
        .with_clock(clock);
        let now = clock();
        let (a, b) = (account(&store, "u1").await, account(&store, "u2").await);
        let mut book = Book::default();
        let who = |id: i64| Actor {
            id,
            name: format!("N{id}"),
            level: 60,
        };
        let p = book.create(&who(a), "Long Ho", 1, 1, now).unwrap();
        book.apply(&p);
        let p = book.apply_to(&who(b), 1, now).unwrap();
        book.apply(&p);
        let p = book.approve(a, b, now).unwrap();
        book.apply(&p);
        store
            .clan_commit(ClanWrite {
                save: vec![book.clan(1).unwrap().clone()],
                now,
                ..ClanWrite::default()
            })
            .await
            .unwrap()
            .unwrap();
        super::super::load(&shared).await.unwrap();

        let (sa, sb) = (online(&shared, a, 1).await, online(&shared, b, 1).await);
        let c = clan_admin(&shared, 1, ClanAdminAct::Kick(b))
            .await
            .unwrap()
            .unwrap()
            .unwrap();
        assert_eq!(c.members.len(), 1);
        assert!(told_to_move(sb).await);
        assert!(!told_to_move(sa).await);
        let (saved, _) = store.clan_load(0).await.unwrap();
        assert_eq!(saved[0].members.len(), 1);
    }

    /// Xoá kênh sứ quân: thành viên đang online nhận lịch sử rỗng cờ thay (máy xoá kênh ngay), người ngoài không.
    #[tokio::test]
    async fn clearing_the_chat_clears_it_on_open_clients() {
        let store = Arc::new(MemoryStore::default());
        let clock: fn() -> u64 = || 1_800_000_000_000;
        let shared = Shared::with_today(store.clone(), || Date {
            year: 2026,
            month: 12,
            day: 7,
        })
        .with_catalog(Catalog::builtin())
        .with_clock(clock);
        let now = clock();
        let (a, outsider) = (account(&store, "u1").await, account(&store, "u2").await);
        let mut book = Book::default();
        let actor = Actor {
            id: a,
            name: format!("N{a}"),
            level: 60,
        };
        let p = book.create(&actor, "Long Ho", 1, 1, now).unwrap();
        book.apply(&p);
        book.heard(&[(1, game_core::clan::ClanSay::NewNotice)], now);
        store
            .clan_commit(ClanWrite {
                save: vec![book.clan(1).unwrap().clone()],
                now,
                ..ClanWrite::default()
            })
            .await
            .unwrap()
            .unwrap();
        super::super::load(&shared).await.unwrap();

        let (sa, so) = (
            online(&shared, a, 1).await,
            online(&shared, outsider, 0).await,
        );
        let c = clan_admin(&shared, 1, ClanAdminAct::ClearChat)
            .await
            .unwrap()
            .unwrap()
            .unwrap();
        assert!(c.chat.is_empty());
        let want = chat_history_body(true, &[]);
        assert!(got(sa, s2c::CLAN_CHAT, &want).await);
        assert!(!got(so, s2c::CLAN_CHAT, &want).await);
    }

    /// Có gói `op` thân `body` trong các gói đang chờ.
    async fn got(s: Session, op: u16, body: &[u8]) -> bool {
        let mut s = Some(s);
        loop {
            let ev =
                tokio::time::timeout(std::time::Duration::from_millis(50), presence::next(&mut s))
                    .await;
            match ev {
                Ok(Event::Push(p)) if p.parts() == (op, body) => return true,
                Ok(_) => {}
                Err(_) => return false,
            }
        }
    }
}
