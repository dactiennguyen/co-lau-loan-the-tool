//! Thư quà Tranh Bá (`war::send_mails`, docs/rules/clan.md#tranh-bá-sứ-quân) trên `MemoryStore`: mọi tuần còn nợ thư đều
//! được gửi, mỗi thư đúng một lần kể cả sau khi khởi động lại; kết quả có cột không đọc được thì không bị ghi "đã gửi".

use std::sync::atomic::Ordering::SeqCst;
use std::sync::Arc;

use game_core::clan::war::{Board, BoardRow, RankPrize, WarMail, WarResult};
use game_core::common::Date;
use game_core::data::Catalog;
use game_core::model::{Account, Character};
use game_storage::{ClanWarStore, MailStore, MemoryStore, Store};

use super::war;
use crate::Shared;

const NOW: u64 = 1_800_000_000_000;
/// Hai tuần đã chốt (số tuần như `arena::ranked::week_of`), tuần sau mới hơn.
const WEEK_OLD: i64 = 2970;
const WEEK_NEW: i64 = 2971;

async fn character(store: &MemoryStore, user: &str) -> i64 {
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
        ..Character::default()
    };
    store.insert_character(c, vec![]).await.unwrap().id
}

/// Server mới trên `store` (như vừa khởi động): hạng 1 bảng boss có quà.
fn server(store: &Arc<MemoryStore>) -> Shared {
    let mut cat = Catalog::builtin();
    cat.clan_war.boss_prizes = vec![RankPrize {
        from: 1,
        to: 1,
        xu: 500,
        items: Vec::new(),
    }];
    Shared::with_today(store.clone(), || Date {
        year: 2026,
        month: 12,
        day: 8,
    })
    .with_catalog(cat)
    .with_clock(|| NOW)
}

/// Kết quả đã chốt của `week`, chưa gửi thư: hạng 1 bảng boss, thư quà cho `to`.
fn result(week: i64, to: &[i64]) -> WarResult {
    let pending = to
        .iter()
        .map(|&character| WarMail {
            week,
            board: Board::Boss,
            rank: 1,
            clan: 1,
            clan_name: "Long Ho".into(),
            character,
            name: format!("N{character}"),
        })
        .collect();
    WarResult {
        week,
        settled_at: NOW - 1_000,
        boss: vec![BoardRow {
            rank: 1,
            clan: 1,
            name: "Long Ho".into(),
            flag: 1,
            value: 10,
            at: NOW - 2_000,
        }],
        pk: Vec::new(),
        mailed: false,
        pending,
    }
}

async fn mailed(store: &MemoryStore, week: i64) -> bool {
    store
        .clan_war_result(Some(week))
        .await
        .unwrap()
        .unwrap()
        .mailed
}

async fn inbox(store: &MemoryStore, id: i64) -> usize {
    store.mails(id, 100).await.unwrap().len()
}

/// Tuần cũ còn thư chưa gửi lúc tuần mới đã chốt: cả hai tuần được gửi, mỗi thư một lần; khởi động lại không gửi thêm.
#[tokio::test]
async fn every_unmailed_week_is_delivered_exactly_once() {
    let store = Arc::new(MemoryStore::default());
    let (a, b) = (character(&store, "w1").await, character(&store, "w2").await);
    store
        .clan_war_settle(&result(WEEK_OLD, &[a, b]))
        .await
        .unwrap();
    store
        .clan_war_settle(&result(WEEK_NEW, &[a]))
        .await
        .unwrap();
    assert_eq!(
        store.clan_war_unmailed_weeks(10).await.unwrap(),
        [WEEK_OLD, WEEK_NEW],
        "cũ trước"
    );

    let shared = server(&store);
    war::tick(&shared).await;
    assert!(mailed(&store, WEEK_OLD).await && mailed(&store, WEEK_NEW).await);
    assert_eq!((inbox(&store, a).await, inbox(&store, b).await), (2, 1));
    assert_eq!(store.clan_war_mails(WEEK_OLD).await.unwrap().len(), 2);
    assert_eq!(store.clan_war_mails(WEEK_NEW).await.unwrap().len(), 1);
    assert!(store.clan_war_unmailed_weeks(10).await.unwrap().is_empty());
    // Lần kiểm sau và server khởi động lại: không thư nào gửi lại.
    war::tick(&shared).await;
    let again = server(&store);
    war::tick(&again).await;
    war::tick(&again).await;
    assert_eq!((inbox(&store, a).await, inbox(&store, b).await), (2, 1));
}

/// Server tắt khi tuần cũ mới gửi được một phần (dấu `mailed` chưa ghi): lần khởi động sau gửi nốt, thư đã gửi không thành
/// hai (khoá thư).
#[tokio::test]
async fn a_half_delivered_week_is_finished_after_a_restart() {
    let store = Arc::new(MemoryStore::default());
    let (a, b) = (character(&store, "h1").await, character(&store, "h2").await);
    let old = result(WEEK_OLD, &[a, b]);
    store.clan_war_settle(&old).await.unwrap();
    store
        .clan_war_settle(&result(WEEK_NEW, &[b]))
        .await
        .unwrap();
    // Thư của `a` tuần cũ đã gửi trước khi server tắt.
    let cat = server(&store).cat();
    let first = game_core::clan::war::reward_mail(&cat, &old.pending[0], crate::text::translate());
    store
        .send_mail(a, first.unwrap(), NOW)
        .await
        .unwrap()
        .unwrap();

    war::tick(&server(&store)).await;
    assert!(mailed(&store, WEEK_OLD).await && mailed(&store, WEEK_NEW).await);
    assert_eq!((inbox(&store, a).await, inbox(&store, b).await), (1, 2));
}

/// Cột `pending` của một tuần không đọc được: tuần đó không bị ghi "đã gửi", không thư nào của nó được coi là xong; tuần
/// khác vẫn gửi. Sửa xong thì lần kiểm sau gửi, không cần khởi động lại.
#[tokio::test]
async fn an_unreadable_result_is_not_marked_mailed() {
    let store = Arc::new(MemoryStore::default());
    let (a, b) = (character(&store, "b1").await, character(&store, "b2").await);
    store
        .clan_war_settle(&result(WEEK_OLD, &[a]))
        .await
        .unwrap();
    store
        .clan_war_settle(&result(WEEK_NEW, &[b]))
        .await
        .unwrap();
    store.fail_clan_war_result.store(WEEK_OLD, SeqCst);
    assert!(store.clan_war_result(Some(WEEK_OLD)).await.is_err());

    let shared = server(&store);
    for _ in 0..3 {
        war::tick(&shared).await;
    }
    assert_eq!(
        store.clan_war_unmailed_weeks(10).await.unwrap(),
        [WEEK_OLD],
        "tuần hỏng còn nguyên dấu chưa gửi, tuần kia đã gửi"
    );
    assert_eq!((inbox(&store, a).await, inbox(&store, b).await), (0, 1));
    assert_eq!(
        war::complaints(&shared, &format!("owed:{WEEK_OLD}")),
        1,
        "lỗi chỉ ghi log một lần dù kiểm ba lần"
    );

    store.fail_clan_war_result.store(0, SeqCst);
    war::tick(&shared).await;
    assert!(mailed(&store, WEEK_OLD).await);
    assert_eq!(inbox(&store, a).await, 1);
    assert_eq!(war::complaints(&shared, &format!("owed:{WEEK_OLD}")), 0);
}

/// Kết quả mới nhất không đọc được: BXH chưa có kết quả, lỗi ghi một lần, không tuần nào bị ghi "đã gửi".
#[tokio::test]
async fn an_unreadable_latest_result_blocks_nothing_else() {
    let store = Arc::new(MemoryStore::default());
    let a = character(&store, "l1").await;
    store
        .clan_war_settle(&result(WEEK_OLD, &[a]))
        .await
        .unwrap();
    store
        .clan_war_settle(&result(WEEK_NEW, &[a]))
        .await
        .unwrap();
    store.fail_clan_war_result.store(WEEK_NEW, SeqCst);

    let shared = server(&store);
    war::tick(&shared).await;
    war::tick(&shared).await;
    assert_eq!(store.clan_war_unmailed_weeks(10).await.unwrap(), [WEEK_NEW]);
    assert_eq!(inbox(&store, a).await, 1, "tuần cũ đọc được vẫn gửi");
    assert_eq!(war::complaints(&shared, "last"), 1);
    assert_eq!(war::complaints(&shared, &format!("owed:{WEEK_NEW}")), 1);
}
