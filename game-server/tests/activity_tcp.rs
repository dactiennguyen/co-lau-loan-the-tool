//! Hương Lão Trần Bá qua TCP (`docs/rules/activity.md`, `docs/rules/npc-menu.md#dòng-server-tự-làm`): Đổi Kim và Điểm
//! năng động là menu con của hộp thoại NPC, chọn là làm ngay; Đổi Xu một lần mỗi tuần, cả server tối đa `slots` người;
//! Đổi vật phẩm trừ điểm, mỗi dòng có lượt mỗi người và suất cả server mỗi tuần; vào trận boss thế giới được điểm một lần
//! mỗi ngày. Cả trên PostgreSQL.

mod common;

use std::sync::Arc;

use common::*;
use game_core::activity::{self, week_of, Row};
use game_core::data::{Catalog, Start};
use game_core::model::Activity;
use game_core::npc_menu;
use game_protocol::{c2s, s2c, Frame};
use game_server::client;
use game_storage::{ActivityStore, MemoryStore, PgStore, Store};

type Rows = Vec<(u8, String)>;

fn rows(labels: &[&str]) -> Rows {
    labels
        .iter()
        .enumerate()
        .map(|(i, l)| (i as u8, l.to_string()))
        .collect()
}

/// Cách tính điểm với `[activity]` của [`world`] (một suất Đổi Xu, dòng Đá cấp 5 một suất mỗi tuần).
const HELP: &str = "Điểm năng động tính theo tuần (bắt đầu 00:00 thứ Hai): Nhận thưởng nhiệm vụ ngày: 5 điểm (tối đa 3 \
                    nhiệm vụ / ngày); Thắng 10 / 20 / 30 trận đánh quái trong ngày: +2 điểm mỗi mốc (quái không quá \
                    thấp so với con); Tham gia Bạch Hổ (cấp 30+): 3 điểm / ngày; Nhiệm vụ Bảo Điển ngày (khi có mùa): 1 \
                    điểm (tối đa 4 / ngày). Đủ 100 điểm: đổi Xu khóa lấy Xu một lần mỗi tuần, hạn mức theo cấp. Mỗi tuần \
                    chỉ 1 người đổi đầu tiên có suất. Đổi vật phẩm trừ vào điểm tuần này (đổi Xu vẫn tính đủ điểm đã \
                    kiếm; điểm đã trừ không kiếm lại được trong tuần): 5 Đá cấp 5 giá 50 điểm (mỗi người 1 lần / tuần; \
                    cả server 1 suất / tuần).";

/// Bản đi kèm (dòng Đổi vật phẩm Đá cấp 5 của world.toml), nhân vật mới đứng cạnh Hương Lão (M1, 336, 576); một suất Đổi
/// Xu và một suất Đá cấp 5 mỗi tuần để thử hết suất.
fn world() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.welfare = Default::default();
    // Đợt Lật hình của chủ game (admin production 12/12) có mốc: bỏ để không có gói LuckyMilestones sau EnterGame, test
    // đọc đúng từng gói.
    cat.lucky_flip.milestones.clear();
    cat.start = Start {
        map: 1,
        x: 336,
        y: 576,
    };
    cat.activity.slots = 1;
    assert_eq!(cat.activity.items.len(), 1);
    cat.activity.items[0].slots = 1;
    // Số đo trên game gốc (world.toml mang số chủ game chọn, admin production 12/12: 50 Kim = 100.000 Xu / 120.000 Xu
    // khóa, hạn mức 15.000 Xu mỗi 10 cấp): 50 Kim = 50.000 Xu / 55.000 Xu khóa, hạn mức 1.000 Xu mỗi 10 cấp.
    (cat.kim_exchange.xu, cat.kim_exchange.xu_khoa) = (50_000, 55_000);
    cat.activity.xu_per_10_levels = 1_000;
    cat
}

/// Mã dòng của nút `r` trong menu có một dòng vật phẩm.
fn at(r: Row) -> u8 {
    activity::index(1, r)
}

const BUTTONS: [&str; 4] = [
    "Đổi Xu",
    "Đổi 5 Đá cấp 5 (50 điểm)",
    "Cách tính điểm",
    "Đóng",
];

fn say(got: &[Frame]) -> (String, Rows) {
    assert_eq!(opcodes(got), [s2c::NPC_SAY], "chỉ một NpcSay");
    let (npc, name, text, buttons) = client::npc_say(&got[0].payload).unwrap();
    assert_eq!((npc, name.as_str()), (102, "Hương Lão Trần Bá"));
    (text, buttons)
}

fn notice(got: &[Frame]) -> String {
    client::notice(find(got, s2c::NOTICE)).unwrap()
}

type Io = (
    tokio::net::tcp::OwnedReadHalf,
    tokio::net::tcp::OwnedWriteHalf,
);

/// Gói vị trí, ra vào, đồ, máu của người khác trong map (người thứ hai vào cùng chỗ): tới lúc nào tuỳ nhịp gửi của server,
/// test không đợi chúng nên bỏ đi (như `arena_tcp`).
fn from_others(opcode: u16) -> bool {
    matches!(
        opcode,
        s2c::PLAYER_ENTER
            | s2c::PLAYER_LEAVE
            | s2c::PLAYER_MOVE
            | s2c::PLAYER_UPDATE
            | s2c::PLAYER_LOOK
            | s2c::PLAYER_HP
    )
}

async fn ask(c: &mut Io, opcode: u16, body: &[u8]) -> Vec<Frame> {
    let mut got = exchange(&mut c.0, &mut c.1, opcode, body).await;
    got.retain(|f| !from_others(f.opcode));
    got
}

async fn choose(c: &mut Io, row: u8) -> Vec<Frame> {
    ask(c, c2s::NPC_CHOOSE, &client::choose(102, row)).await
}

/// Nói chuyện với Hương Lão rồi bấm dòng `row` của menu gốc.
async fn open(c: &mut Io, row: u8) -> Vec<Frame> {
    let got = ask(c, c2s::TALK_NPC, &client::talk(102)).await;
    let (_, buttons) = say(&got);
    assert_eq!(
        buttons,
        rows(&[
            "Mã quà tặng",
            "Đổi Kim",
            "Nhiệm vụ hàng ngày",
            "Điểm năng động"
        ])
    );
    choose(c, row).await
}

async fn set(
    store: &Arc<dyn Store>,
    user: &str,
    f: impl FnOnce(&mut game_core::model::Player) + Send + 'static,
) {
    let id = store.character(user).await.unwrap().unwrap().id;
    store.update_player(id, Box::new(f)).await.unwrap();
}

async fn activity_of(store: &Arc<dyn Store>, user: &str) -> Activity {
    let id = store.character(user).await.unwrap().unwrap().id;
    let mut a = Activity::default();
    store
        .update_player(id, Box::new(|p| a = p.welfare.activity.clone()))
        .await
        .unwrap();
    a
}

async fn elder_flow(store: Arc<dyn Store>, tag: &str) {
    let addr = start(store.clone(), world(), fixed_day, |s| s).await;
    let today = fixed_day();
    let (ua, ub) = (format!("{tag}_a"), format!("{tag}_b"));
    let mut a: Io = new_player(addr, &ua, &format!("Lao{tag}A")).await;
    set(&store, &ua, |p| {
        p.character.level = 31;
        p.character.kim = 120;
        p.character.xu_khoa = 10_000;
    })
    .await;

    // Đổi Kim: menu con "Con muốn đổi gì.", chọn là đổi ngay.
    let (text, buttons) = say(&open(&mut a, 1).await);
    assert_eq!(text, "Con muốn đổi gì.");
    assert_eq!(
        buttons,
        rows(&["50 Kim nhận 50.000 Xu", "50 Kim nhận 55.000 Xu khóa"])
    );
    let got = choose(&mut a, 0).await;
    assert_eq!(opcodes(&got), [s2c::NOTICE, s2c::CHARACTER_INFO]);
    assert_eq!(notice(&got), "Bạn vừa nhận được 50.000 Xu");
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!((info.character.kim, info.character.xu), (70, 50_000));
    // Menu đã đóng: bấm lại chỉ NpcClose, không đổi lần nữa.
    assert_eq!(opcodes(&choose(&mut a, 0).await), [s2c::NPC_CLOSE]);
    // Dòng Xu khóa; rồi thiếu Kim.
    say(&open(&mut a, 1).await);
    let got = choose(&mut a, 1).await;
    assert_eq!(notice(&got), "Bạn vừa nhận được 55.000 Xu khóa");
    say(&open(&mut a, 1).await);
    let got = choose(&mut a, 0).await;
    assert_eq!(opcodes(&got), [s2c::NOTICE, s2c::REFUSED]);
    assert_eq!(notice(&got), "Không đủ Kim để thực hiện");
    let c = store.character(&ua).await.unwrap().unwrap();
    assert_eq!((c.kim, c.xu, c.xu_khoa), (20, 50_000, 65_000));
    // Nút ngoài menu con: NpcClose, menu vẫn mở.
    say(&open(&mut a, 1).await);
    assert_eq!(opcodes(&choose(&mut a, 5).await), [s2c::NPC_CLOSE]);

    // Điểm năng động: lời theo tuần với điểm còn để đổi vật phẩm; Đổi Xu, một nút mỗi dòng vật phẩm, Cách tính điểm, Đóng.
    let (text, buttons) = say(&open(&mut a, 3).await);
    assert_eq!(
        text,
        "Điểm năng động tuần này: 0/100\nHạn mức đổi (cấp 31): 3.000 Xu, cần 3.300 Xu khóa\nTuần này còn 1/1 suất. Hết tuần lúc 00:00 thứ Hai.\nĐiểm còn để đổi vật phẩm: 0"
    );
    assert_eq!(buttons, rows(&BUTTONS));
    let got = choose(&mut a, at(Row::Exchange)).await;
    assert_eq!(opcodes(&got), [s2c::NOTICE, s2c::REFUSED]);
    assert_eq!(notice(&got), "Chưa đủ 100 điểm năng động (đang có 0).");

    // Cách tính điểm: lời trong hộp thoại với nút OK; OK đóng.
    say(&open(&mut a, 3).await);
    let (text, buttons) = say(&choose(&mut a, at(Row::Help)).await);
    assert_eq!(text, npc_menu::wrap(HELP, npc_menu::LINE_MAX));
    assert_eq!(buttons, rows(&["OK"]));
    assert_eq!(opcodes(&choose(&mut a, 0).await), [s2c::NPC_CLOSE]);
    // Đóng: NpcClose (game gốc không trả gì).
    say(&open(&mut a, 3).await);
    assert_eq!(
        opcodes(&choose(&mut a, at(Row::Close)).await),
        [s2c::NPC_CLOSE]
    );
    assert_eq!(opcodes(&choose(&mut a, 0).await), [s2c::NPC_CLOSE]);

    // Đủ 100 điểm: đổi 3.000 Xu lấy 3.300 Xu khóa, điểm giữ, dùng một suất.
    let week = Some(week_of(today));
    set(&store, &ua, move |p| {
        p.welfare.activity = Activity {
            week,
            points: 100,
            ..Default::default()
        }
    })
    .await;
    say(&open(&mut a, 3).await);
    let got = choose(&mut a, at(Row::Exchange)).await;
    assert_eq!(opcodes(&got), [s2c::NOTICE, s2c::CHARACTER_INFO]);
    assert_eq!(notice(&got), "Bạn vừa nhận được 3.000 Xu");
    let c = store.character(&ua).await.unwrap().unwrap();
    assert_eq!((c.xu, c.xu_khoa), (53_000, 61_700));
    let act = activity_of(&store, &ua).await;
    assert!(act.exchanged && act.points == 100);
    assert_eq!(store.activity_exchanged(week_of(today)).await.unwrap(), 1);
    let (text, _) = say(&open(&mut a, 3).await);
    assert!(
        text.starts_with("Điểm năng động tuần này: 100/100\n"),
        "{text}"
    );
    assert!(text.ends_with("\nĐiểm còn để đổi vật phẩm: 100"), "{text}");
    assert!(text.contains("Tuần này còn 0/1 suất."), "{text}");
    assert_eq!(
        notice(&choose(&mut a, at(Row::Exchange)).await),
        "Tuần này con đã đổi rồi."
    );

    // Người thứ hai cùng tuần: hết suất, không tốn gì.
    let mut b: Io = new_player(addr, &ub, &format!("Lao{tag}B")).await;
    set(&store, &ub, move |p| {
        p.character.level = 40;
        p.character.xu_khoa = 10_000;
        p.welfare.activity = Activity {
            week,
            points: 100,
            ..Default::default()
        };
    })
    .await;
    say(&open(&mut b, 3).await);
    assert_eq!(
        notice(&choose(&mut b, at(Row::Exchange)).await),
        "Tuần này đã hết suất đổi."
    );
    let c = store.character(&ub).await.unwrap().unwrap();
    assert_eq!((c.xu, c.xu_khoa), (0, 10_000));
    assert!(!activity_of(&store, &ub).await.exchanged);

    // Đổi vật phẩm. Thiếu điểm: chưa đủ 50 điểm còn để đổi.
    set(&store, &ub, move |p| p.welfare.activity.points = 49).await;
    say(&open(&mut b, 3).await);
    let got = choose(&mut b, at(Row::Item(0))).await;
    assert_eq!(opcodes(&got), [s2c::NOTICE, s2c::REFUSED]);
    assert_eq!(
        notice(&got),
        "Không đủ điểm để đổi (cần 50 điểm, còn 49 điểm)."
    );
    // Túi đầy: không trừ điểm, không dùng suất.
    set(&store, &ub, move |p| {
        p.welfare.activity.points = 100;
        p.bag = (0..42)
            .map(|slot| game_core::model::BagItem {
                slot,
                item_id: 415,
                qty: 999,
                ..Default::default()
            })
            .collect();
    })
    .await;
    say(&open(&mut b, 3).await);
    let got = choose(&mut b, at(Row::Item(0))).await;
    assert_eq!(opcodes(&got), [s2c::NOTICE, s2c::REFUSED]);
    assert_eq!(
        notice(&got),
        "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa"
    );
    let act = activity_of(&store, &ub).await;
    assert_eq!((act.spent, act.items.len()), (0, 0));
    assert_eq!(
        store
            .activity_items_used(week_of(today), 415)
            .await
            .unwrap(),
        0
    );

    // Người đã Đổi Xu vẫn đổi vật phẩm được (điểm còn 100): trừ 50 điểm, 5 Đá cấp 5 khoá vào túi, dùng suất của dòng.
    say(&open(&mut a, 3).await);
    let got = choose(&mut a, at(Row::Item(0))).await;
    assert_eq!(opcodes(&got)[0], s2c::NOTICE, "{:?}", opcodes(&got));
    assert_eq!(
        notice(&got),
        "Bạn vừa đổi 50 điểm lấy 5 Đá cấp 5. Điểm còn để đổi: 50"
    );
    let slots = client::bag_slots(find(&got, s2c::BAG_SLOTS)).unwrap();
    let stone = slots
        .iter()
        .find_map(|(_, r)| r.as_ref().filter(|r| r.item_id == 415))
        .expect("Đá cấp 5 vào túi");
    assert_eq!((stone.qty, stone.locked), (5, true));
    let act = activity_of(&store, &ua).await;
    assert_eq!(
        (act.points, act.spent, act.items.clone()),
        (100, 50, vec![(415, 1)])
    );
    assert!(act.exchanged);
    assert_eq!(
        store
            .activity_items_used(week_of(today), 415)
            .await
            .unwrap(),
        1
    );
    let (text, _) = say(&open(&mut a, 3).await);
    assert!(text.ends_with("\nĐiểm còn để đổi vật phẩm: 50"), "{text}");
    // Một lần mỗi người mỗi tuần.
    assert_eq!(
        notice(&choose(&mut a, at(Row::Item(0))).await),
        "Tuần này con đã đổi món này đủ 1 lần rồi."
    );
    // Người thứ hai (túi trống lại): hết suất của dòng, không tốn gì.
    set(&store, &ub, |p| p.bag.clear()).await;
    say(&open(&mut b, 3).await);
    assert_eq!(
        notice(&choose(&mut b, at(Row::Item(0))).await),
        "Tuần này Đá cấp 5 đã hết suất đổi."
    );
    let act = activity_of(&store, &ub).await;
    assert_eq!((act.points, act.spent), (100, 0));
    // Nút ngoài menu: NpcClose.
    say(&open(&mut b, 3).await);
    assert_eq!(opcodes(&choose(&mut b, 4).await), [s2c::NPC_CLOSE]);
}

#[tokio::test]
async fn elder_exchanges_kim_and_activity_points() {
    elder_flow(Arc::new(MemoryStore::default()), "laomem").await;
}

#[tokio::test]
async fn elder_on_postgres() {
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
    // Suất là của cả database: tuần cố định của test có thể đã có người đổi từ lần chạy trước.
    let used = pg.activity_exchanged(week_of(fixed_day())).await.unwrap();
    let items = pg
        .activity_items_used(week_of(fixed_day()), 415)
        .await
        .unwrap();
    if used > 0 || items > 0 {
        eprintln!("bỏ qua: tuần thử đã có {used} người đổi Xu, {items} lần đổi Đá cấp 5 trong database này");
        return;
    }
    elder_flow(Arc::new(pg), &format!("l{tag}")).await;
}

/// Boss mẫu Hổ Trắng (spawn 6) của tests/sample-world.toml: vào trận boss thế giới được `boss_points` một lần mỗi ngày.
#[tokio::test]
async fn joining_a_world_boss_counts_once_a_day() {
    let mut cat = Catalog::sample();
    cat.start = Start {
        map: 3,
        x: 780,
        y: 400,
    };
    cat.activity.npc = 102;
    cat.activity.boss_level = 1;
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), cat, fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "lao_boss", "LaoBoss").await;
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(6)).await;
    assert!(
        got.iter().any(|f| f.opcode == s2c::BATTLE_START),
        "{:?}",
        opcodes(&got)
    );
    let a = activity_of(&store, "lao_boss").await;
    assert_eq!(
        (a.points, a.boss, a.day, a.week),
        (3, true, Some(fixed_day()), Some(week_of(fixed_day())))
    );
}

/// Lưu Đổi vật phẩm: điểm đã tiêu và số lần từng dòng đọc lại đúng; suất đã dùng của một dòng là tổng số lần món đó của
/// mọi nhân vật trong đúng tuần đó (tuần khác, món khác không tính). Tuần thử riêng mỗi lần chạy để database dùng lại được.
async fn item_counts_flow(store: Arc<dyn Store>, tag: &str, week: game_core::common::Date) {
    use game_core::model::{Account, Character};
    let mut ids = Vec::new();
    for n in 0..3 {
        let user = format!("{tag}_{n}");
        store
            .insert_account(Account {
                username: user.clone(),
                full_name: "Năng Động".into(),
                birth_date: "2000-01-01".into(),
                email: format!("{user}@example.com"),
                salt: [1; 16],
                hash: [2; 32],
                iterations: 1,
                locked_until: None,
                lock_reason: None,
                email_verified_at: None,
            })
            .await
            .unwrap();
        let c = store
            .insert_character(
                Character {
                    username: user.clone(),
                    name: format!("Nd{tag}{n}"),
                    element: 1,
                    level: 1,
                    hp: 100,
                    map: 1,
                    x: 90,
                    y: 640,
                    ..Default::default()
                },
                Vec::new(),
            )
            .await
            .unwrap();
        ids.push(c.id);
    }
    let last_week = game_core::common::Date::from_days(week.days() - 7);
    let rows = [
        (week, 60, vec![(415, 1), (416, 2)]),
        (week, 50, vec![(415, 3)]),
        (last_week, 50, vec![(415, 7)]),
    ];
    for (&id, (w, spent, items)) in ids.iter().zip(rows.clone()) {
        store
            .update_player(
                id,
                Box::new(move |p| {
                    p.welfare.activity = Activity {
                        week: Some(w),
                        points: 100,
                        spent,
                        items,
                        ..Default::default()
                    }
                }),
            )
            .await
            .unwrap();
    }
    for (&id, (w, spent, items)) in ids.iter().zip(rows) {
        let mut got = Activity::default();
        store
            .update_player(id, Box::new(|p| got = p.welfare.activity.clone()))
            .await
            .unwrap();
        assert_eq!(
            (got.week, got.points, got.spent, got.items),
            (Some(w), 100, spent, items)
        );
    }
    assert_eq!(store.activity_items_used(week, 415).await.unwrap(), 4);
    assert_eq!(store.activity_items_used(week, 416).await.unwrap(), 2);
    assert_eq!(store.activity_items_used(week, 417).await.unwrap(), 0);
    assert_eq!(store.activity_items_used(last_week, 415).await.unwrap(), 7);
    // Đổi thêm một lần ghi đè số lần của nhân vật đó (không cộng dồn dòng cũ).
    store
        .update_player(
            ids[0],
            Box::new(|p| p.welfare.activity.items = vec![(415, 2), (416, 2)]),
        )
        .await
        .unwrap();
    assert_eq!(store.activity_items_used(week, 415).await.unwrap(), 5);
}

#[tokio::test]
async fn item_counts_in_memory() {
    item_counts_flow(
        Arc::new(MemoryStore::default()),
        "ndmem",
        week_of(fixed_day()),
    )
    .await;
}

#[tokio::test]
async fn item_counts_on_postgres() {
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
    // Tuần riêng của lần chạy này (năm 2134–2191), để suất của các lần chạy trước không lẫn vào.
    let week = week_of(game_core::common::Date::from_days(
        60_000 + (tag as i64 % 3_000) * 7,
    ));
    item_counts_flow(Arc::new(pg), &format!("nd{tag}"), week).await;
}
