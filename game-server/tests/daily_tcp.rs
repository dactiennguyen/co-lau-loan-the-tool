//! Nhiệm vụ hằng ngày qua TCP (`docs/rules/daily.md`).

mod common;

use std::sync::atomic::{AtomicI64, Ordering};
use std::sync::Arc;

use common::*;
use game_core::common::Date;
use game_core::daily::{DailyKind, ACCEPT, CANCEL, COMPLETE};
use game_core::data::{Catalog, Start};
use game_core::ground::{DropBand, DropRoll};
use game_protocol::{c2s, s2c};
use game_server::client::daily::{self, QuestInfo};
use game_server::client::{self, read_frame};
use game_storage::PgStore;
use game_storage::{MemoryStore, Store};

fn arena(kind: DailyKind) -> Catalog {
    let mut cat = Catalog::sample();
    cat.start = Start {
        map: 2,
        x: 780,
        y: 400,
    };
    let m = cat.mobs.iter_mut().find(|m| m.id == 1).unwrap();
    m.hp = 20;
    m.attack = 0;
    m.xu = 5;
    let n = cat.npcs.iter_mut().find(|n| n.id == 102).unwrap();
    (n.map, n.x, n.y) = (2, 760, 400);
    for q in &mut cat.daily.quests {
        q.enabled = q.kind == kind;
    }
    cat
}

static DAY_MEMORY: AtomicI64 = AtomicI64::new(20_786);
static DAY_PG: AtomicI64 = AtomicI64::new(20_786);

fn today_memory() -> Date {
    Date::from_days(DAY_MEMORY.load(Ordering::SeqCst))
}

fn today_pg() -> Date {
    Date::from_days(DAY_PG.load(Ordering::SeqCst))
}

async fn menu(
    r: &mut tokio::net::tcp::OwnedReadHalf,
    w: &mut tokio::net::tcp::OwnedWriteHalf,
) -> daily::MenuInfo {
    let got = exchange(r, w, c2s::DAILY_MENU, &daily::menu(102)).await;
    daily::read_menu(find(&got, s2c::DAILY_MENU)).unwrap()
}

fn quest_news(got: &[game_protocol::Frame]) -> Vec<QuestInfo> {
    all(got, s2c::DAILY_QUEST)
        .into_iter()
        .map(|p| daily::read_quest(p).unwrap())
        .collect()
}

fn notice(got: &[game_protocol::Frame]) -> String {
    client::notice(find(got, s2c::NOTICE)).unwrap()
}

async fn daily_flow(
    store: Arc<dyn Store>,
    today: fn() -> Date,
    day: &AtomicI64,
    user: &str,
    name: &str,
) {
    let addr = start(store, arena(DailyKind::UseItem), today, |s| s).await;
    let (mut r, mut w) = new_player(addr, user, name).await;

    let got = exchange(&mut r, &mut w, c2s::DAILY_MENU, &daily::menu(3)).await;
    assert_eq!(notice(&got), "NPC này không giao nhiệm vụ hàng ngày");

    let m = menu(&mut r, &mut w).await;
    assert_eq!(
        (m.name.as_str(), m.text.as_str(), m.taken, m.per_day),
        (
            "Hương Lão Trần Bá",
            "Hôm nay con đã nhận 0/3 nhiệm vụ hàng ngày.",
            0,
            3
        )
    );
    assert_eq!(m.actions, [(ACCEPT, "Nhận nhiệm vụ".to_string())]);

    let got = exchange(
        &mut r,
        &mut w,
        c2s::DAILY_ACTION,
        &daily::action(102, ACCEPT),
    )
    .await;
    assert_eq!(notice(&got), "Nhận nhiệm vụ hàng ngày thành công.");
    assert_eq!(
        quest_news(&got),
        [QuestInfo::Quest {
            id: 116,
            name: "Sử dụng vật phẩm".into(),
            text: "Sử dụng %d vật phẩm trong trận đấu".into(),
            progress: 0,
            target: 3
        }]
    );
    let m = menu(&mut r, &mut w).await;
    assert_eq!(
        (m.taken, m.actions),
        (1, vec![(CANCEL, "Hủy nhiệm vụ hiện tại".to_string())])
    );
    let got = exchange(
        &mut r,
        &mut w,
        c2s::DAILY_ACTION,
        &daily::action(102, COMPLETE),
    )
    .await;
    assert_eq!(
        notice(&got),
        "Nhiệm vụ chưa xong: Sử dụng 0/3 vật phẩm trong trận đấu"
    );

    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(1)).await;
    let mut board = client::battle_start(find(&got, s2c::BATTLE_START))
        .unwrap()
        .board;
    let got = exchange(&mut r, &mut w, c2s::DAILY_MENU, &daily::menu(102)).await;
    assert_eq!(notice(&got), "Đang trong trận");
    let mut seq = 0;
    for n in 1..=3 {
        let got = exchange(
            &mut r,
            &mut w,
            c2s::USE_ITEM,
            &client::battle_use_item(1, seq),
        )
        .await;
        seq = seq_after(&got, seq);
        assert!(
            got.iter().any(|f| f.opcode == s2c::BATTLE_ITEM),
            "{:?}",
            opcodes(&got)
        );
        assert_eq!(
            quest_news(&got),
            [QuestInfo::Progress {
                progress: n,
                target: 3
            }]
        );
        replay_all(&mut board, &got);
    }
    let got = fight_on(&mut r, &mut w, board, seq).await;
    assert_eq!(
        client::battle_end(find(&got, s2c::BATTLE_END)).unwrap().0,
        1
    );
    let xu_before = client::character_info(find(&got, s2c::CHARACTER_INFO))
        .unwrap()
        .character
        .xu_khoa;

    // Thưởng theo cấp lúc nhận (cấp 1: bậc 10 của bảng thưởng).
    let m = menu(&mut r, &mut w).await;
    assert_eq!(
        m.actions,
        [
            (COMPLETE, "Hoàn thành nhiệm vụ".to_string()),
            (CANCEL, "Hủy nhiệm vụ hiện tại".to_string())
        ]
    );
    let game_core::daily::DailyPay {
        exp, xu_khoa: xu, ..
    } = Catalog::sample().daily.reward(1);
    let got = exchange(
        &mut r,
        &mut w,
        c2s::DAILY_ACTION,
        &daily::action(102, COMPLETE),
    )
    .await;
    assert_eq!(
        quest_news(&got),
        [QuestInfo::Done {
            name: "Sử dụng vật phẩm".into(),
            rewards: vec![format!("{exp} kinh nghiệm"), format!("{xu} xu khóa")]
        }]
    );
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(info.character.xu_khoa, xu_before + xu);
    let m = menu(&mut r, &mut w).await;
    assert_eq!(
        (m.taken, m.actions),
        (1, vec![(ACCEPT, "Nhận nhiệm vụ".to_string())])
    );

    exchange(
        &mut r,
        &mut w,
        c2s::DAILY_ACTION,
        &daily::action(102, ACCEPT),
    )
    .await;
    drop((r, w));
    let (mut r, mut w) = login(addr, user).await;
    enter(&mut r, &mut w).await;
    let f = read_frame(&mut r).await.unwrap();
    assert_eq!(f.opcode, s2c::DAILY_QUEST);
    assert!(matches!(
        daily::read_quest(&f.payload),
        Some(QuestInfo::Quest {
            id: 116,
            progress: 0,
            ..
        })
    ));

    let got = exchange(
        &mut r,
        &mut w,
        c2s::DAILY_ACTION,
        &daily::action(102, CANCEL),
    )
    .await;
    assert_eq!(quest_news(&got), [QuestInfo::None]);
    assert_eq!(notice(&got), "Hủy nhiệm vụ thành công");
    exchange(
        &mut r,
        &mut w,
        c2s::DAILY_ACTION,
        &daily::action(102, ACCEPT),
    )
    .await;
    exchange(
        &mut r,
        &mut w,
        c2s::DAILY_ACTION,
        &daily::action(102, CANCEL),
    )
    .await;
    let m = menu(&mut r, &mut w).await;
    assert_eq!(
        (m.text.as_str(), m.taken),
        ("Hôm nay con đã nhận 3/3 nhiệm vụ hàng ngày.", 3)
    );
    let got = exchange(
        &mut r,
        &mut w,
        c2s::DAILY_ACTION,
        &daily::action(102, ACCEPT),
    )
    .await;
    assert_eq!(
        notice(&got),
        "Hôm nay con đã nhận đủ 3/3 nhiệm vụ hàng ngày."
    );
    assert!(quest_news(&got).is_empty());

    day.fetch_add(1, Ordering::SeqCst);
    assert_eq!(menu(&mut r, &mut w).await.taken, 0);
    let got = exchange(
        &mut r,
        &mut w,
        c2s::DAILY_ACTION,
        &daily::action(102, ACCEPT),
    )
    .await;
    assert_eq!(notice(&got), "Nhận nhiệm vụ hàng ngày thành công.");
    assert_eq!(menu(&mut r, &mut w).await.taken, 1);

    let got = exchange(&mut r, &mut w, c2s::MOVE, &client::move_to(1400, 400)).await;
    assert!(got.is_empty());
    let got = exchange(
        &mut r,
        &mut w,
        c2s::DAILY_ACTION,
        &daily::action(102, CANCEL),
    )
    .await;
    assert_eq!(notice(&got), "Hãy lại gần Hương Lão Trần Bá để nói chuyện");
}

#[tokio::test]
async fn daily_quests_at_the_village_elder() {
    daily_flow(
        Arc::new(MemoryStore::default()),
        today_memory,
        &DAY_MEMORY,
        "hang_ngay_01",
        "HangNgayMot",
    )
    .await;
}

#[tokio::test]
async fn daily_quests_are_saved_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect(&url).await.unwrap();
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    daily_flow(
        Arc::new(pg),
        today_pg,
        &DAY_PG,
        &format!("hn_{tag}"),
        &format!("Ngay{tag}"),
    )
    .await;
}

#[tokio::test]
async fn coins_from_a_won_battle_count_for_the_coin_quest() {
    let mut cat = arena(DailyKind::Xu);
    for q in &mut cat.daily.quests {
        (q.count, q.per_level) = (1000, 0);
    }
    // Lợn Rừng luôn rơi một đống 137 Xu khóa và một Bình máu nhỏ.
    cat.mobs
        .iter_mut()
        .find(|m| m.id == 1)
        .unwrap()
        .drops
        .clear();
    cat.drop_bands = vec![DropBand {
        min_level: 1,
        max_level: 10,
        chests: Vec::new(),
        rolls: vec![
            DropRoll {
                chance: 1.0,
                items: vec![41],
                gear_level: None,
                min: 137,
                max: 137,
                quality: 1,
                unlocked: 0.0,
            },
            DropRoll {
                chance: 1.0,
                items: vec![1],
                gear_level: None,
                min: 1,
                max: 1,
                quality: 1,
                unlocked: 0.0,
            },
        ],
    }];
    let addr = start(Arc::new(MemoryStore::default()), cat, fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "nhat_xu_01", "NhatXuMot").await;
    let got = exchange(
        &mut r,
        &mut w,
        c2s::DAILY_ACTION,
        &daily::action(102, ACCEPT),
    )
    .await;
    assert!(matches!(
        quest_news(&got)[..],
        [QuestInfo::Quest {
            id: 113,
            target: 1000,
            ..
        }]
    ));
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(1)).await;
    let board = client::battle_start(find(&got, s2c::BATTLE_START))
        .unwrap()
        .board;
    let got = fight_to_the_end(&mut r, &mut w, board).await;
    let (result, _, xu, _) = client::battle_end(find(&got, s2c::BATTLE_END)).unwrap();
    assert_eq!(result, 1);
    assert_eq!(xu, 5, "quái cho 5 Xu; thỏi vàng không còn trả Xu");
    assert!(quest_news(&got).is_empty(), "Xu của trận không tính");
    let (_, rows) = client::ground_items(find(&got, s2c::GROUND_ADD)).unwrap();
    assert_eq!(
        rows.iter().map(|r| (r.item_id, r.qty)).collect::<Vec<_>>(),
        [(41, 137), (1, 1)]
    );
    let got = exchange(&mut r, &mut w, c2s::PICK_UP, &client::pick_up(rows[1].id)).await;
    assert!(quest_news(&got).is_empty(), "nhặt đồ khác không tính");
    let got = exchange(&mut r, &mut w, c2s::PICK_UP, &client::pick_up(rows[0].id)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Bạn vừa nhận được 137 Xu khóa")
    );
    assert_eq!(
        quest_news(&got),
        [QuestInfo::Progress {
            progress: 137,
            target: 1000
        }]
    );
}
