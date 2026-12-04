//! Hương Lão Trần Bá qua TCP (`docs/rules/activity.md`, `docs/rules/npc-menu.md#dòng-server-tự-làm`): Đổi lượng và Điểm
//! năng động là menu con của hộp thoại NPC, chọn là làm ngay; Đổi Xu một lần mỗi tuần, cả server tối đa `slots` người;
//! vào trận boss thế giới được điểm một lần mỗi ngày. Cả trên PostgreSQL.

mod common;

use std::sync::Arc;

use common::*;
use game_core::activity::{self, week_of};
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

/// Bản đi kèm, nhân vật mới đứng cạnh Hương Lão (M1, 336, 576); một suất mỗi tuần để thử hết suất.
/// Cách tính điểm với `[activity]` của [`world`] (một suất mỗi tuần).
const HELP: &str = "Điểm năng động tính theo tuần (bắt đầu 00:00 thứ Hai): Nhận thưởng nhiệm vụ ngày: 5 điểm (tối đa 3 \
                    nhiệm vụ / ngày); Thắng 10 / 20 / 30 trận đánh quái trong ngày: +2 điểm mỗi mốc (quái không quá \
                    thấp so với con); Tham gia Bạch Hổ (cấp 30+): 3 điểm / ngày; Nhiệm vụ Bảo Điển ngày (khi có mùa): 1 \
                    điểm (tối đa 4 / ngày). Đủ 100 điểm: đổi Xu khóa lấy Xu một lần mỗi tuần, hạn mức theo cấp. Mỗi tuần \
                    chỉ 1 người đổi đầu tiên có suất.";

fn world() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.welfare = Default::default();
    cat.start = Start {
        map: 1,
        x: 336,
        y: 576,
    };
    cat.activity.slots = 1;
    cat
}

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

async fn choose(c: &mut Io, row: u8) -> Vec<Frame> {
    exchange(
        &mut c.0,
        &mut c.1,
        c2s::NPC_CHOOSE,
        &client::choose(102, row),
    )
    .await
}

/// Nói chuyện với Hương Lão rồi bấm dòng `row` của menu gốc.
async fn open(c: &mut Io, row: u8) -> Vec<Frame> {
    let got = exchange(&mut c.0, &mut c.1, c2s::TALK_NPC, &client::talk(102)).await;
    let (_, buttons) = say(&got);
    assert_eq!(
        buttons,
        rows(&[
            "Mã quà tặng",
            "Đổi lượng",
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
        .update_player(id, Box::new(|p| a = p.welfare.activity))
        .await
        .unwrap();
    a
}

async fn elder_flow(store: Arc<dyn Store>, tag: &str) {
    let addr = start(store.clone(), world(), fixed_day, |s| s).await;
    let today = fixed_day();
    let (ua, ub) = (format!("{tag}_a"), format!("{tag}_b"));
    let mut a: Io = new_player(addr, &ua, &format!("Lão {tag} A")).await;
    set(&store, &ua, |p| {
        p.character.level = 31;
        p.character.luong = 120;
        p.character.xu_khoa = 10_000;
    })
    .await;

    // Đổi lượng: menu con "Con muốn đổi gì.", chọn là đổi ngay.
    let (text, buttons) = say(&open(&mut a, 1).await);
    assert_eq!(text, "Con muốn đổi gì.");
    assert_eq!(
        buttons,
        rows(&["50 lượng nhận 50.000 Xu", "50 lượng nhận 55.000 Xu khóa"])
    );
    let got = choose(&mut a, 0).await;
    assert_eq!(opcodes(&got), [s2c::NOTICE, s2c::CHARACTER_INFO]);
    assert_eq!(notice(&got), "Bạn vừa nhận được 50.000 Xu");
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!((info.character.luong, info.character.xu), (70, 50_000));
    // Menu đã đóng: bấm lại chỉ NpcClose, không đổi lần nữa.
    assert_eq!(opcodes(&choose(&mut a, 0).await), [s2c::NPC_CLOSE]);
    // Dòng Xu khóa; rồi thiếu Lượng.
    say(&open(&mut a, 1).await);
    let got = choose(&mut a, 1).await;
    assert_eq!(notice(&got), "Bạn vừa nhận được 55.000 Xu khóa");
    say(&open(&mut a, 1).await);
    let got = choose(&mut a, 0).await;
    assert_eq!(opcodes(&got), [s2c::NOTICE]);
    assert_eq!(notice(&got), "Không đủ Lượng để thực hiện");
    let c = store.character(&ua).await.unwrap().unwrap();
    assert_eq!((c.luong, c.xu, c.xu_khoa), (20, 50_000, 65_000));
    // Nút ngoài menu con: NpcClose, menu vẫn mở.
    say(&open(&mut a, 1).await);
    assert_eq!(opcodes(&choose(&mut a, 5).await), [s2c::NPC_CLOSE]);

    // Điểm năng động: lời theo tuần, ba nút.
    let (text, buttons) = say(&open(&mut a, 3).await);
    assert_eq!(
        text,
        "Điểm năng động tuần này: 0/100\nHạn mức đổi (cấp 31): 3.000 Xu, cần 3.300 Xu khóa\nTuần này còn 1/1 suất. Hết tuần lúc 00:00 thứ Hai."
    );
    assert_eq!(buttons, rows(&["Đổi Xu", "Cách tính điểm", "Đóng"]));
    let got = choose(&mut a, activity::EXCHANGE).await;
    assert_eq!(opcodes(&got), [s2c::NOTICE]);
    assert_eq!(notice(&got), "Chưa đủ 100 điểm năng động (đang có 0).");

    // Cách tính điểm: lời trong hộp thoại với nút OK; OK đóng.
    say(&open(&mut a, 3).await);
    let (text, buttons) = say(&choose(&mut a, activity::HELP).await);
    assert_eq!(text, npc_menu::wrap(HELP, npc_menu::LINE_MAX));
    assert_eq!(buttons, rows(&["OK"]));
    assert_eq!(opcodes(&choose(&mut a, 0).await), [s2c::NPC_CLOSE]);
    // Đóng: NpcClose (game gốc không trả gì).
    say(&open(&mut a, 3).await);
    assert_eq!(
        opcodes(&choose(&mut a, activity::CLOSE).await),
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
    let got = choose(&mut a, activity::EXCHANGE).await;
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
    assert!(text.contains("Tuần này còn 0/1 suất."), "{text}");
    assert_eq!(
        notice(&choose(&mut a, activity::EXCHANGE).await),
        "Tuần này con đã đổi rồi."
    );

    // Người thứ hai cùng tuần: hết suất, không tốn gì.
    let mut b: Io = new_player(addr, &ub, &format!("Lão {tag} B")).await;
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
        notice(&choose(&mut b, activity::EXCHANGE).await),
        "Tuần này đã hết suất đổi."
    );
    let c = store.character(&ub).await.unwrap().unwrap();
    assert_eq!((c.xu, c.xu_khoa), (0, 10_000));
    assert!(!activity_of(&store, &ub).await.exchanged);
}

#[tokio::test]
async fn elder_exchanges_luong_and_activity_points() {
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
    if used > 0 {
        eprintln!("bỏ qua: tuần thử đã có {used} người đổi trong database này");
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
    let (mut r, mut w) = new_player(addr, "lao_boss", "Lão Boss").await;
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
