//! 12 châu qua TCP (`docs/rules/clan.md#12-châu`): bảng (lệnh 31); Quân sĩ không khởi binh được; Chủ soái khởi binh
//! Bạch Nham thứ Hai (Notice, Mine, bảng có châu mình, dòng kênh); NPC châu chưa cho vào trước giờ; Chủ nhật 19:00 dòng
//! kênh "đã bắt đầu"; "Vào Công thành" đưa vào khu Công thành (khu 100 trở lên, chỉ quái thủ thành mang cấp map của châu),
//! không đổi khu được; thắng Tướng thủ thành +3 điểm; 21:00 chốt: sứ quân giữ châu, thuế vào quỹ, người còn trong khu
//! Công thành về khu thường, thư "Thưởng giữ châu" cho Chủ soái đúng một lần; tab "12 châu" của Bảng xếp hạng. Chạy trên
//! bộ nhớ và PostgreSQL.

mod common;

use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::arena::ranked::week_of;
use game_core::clan::{Admission, Clan, Member, Role};
use game_core::data::{Catalog, Start};
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, clan as cc};
use game_storage::{ClanWrite, MemoryStore, PgStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

type Conn = (OwnedReadHalf, OwnedWriteHalf);

const DAY_MS: u64 = 86_400_000;
const MINUTE_MS: u64 = 60_000;
/// Thứ Hai 2026-12-07 09:40 giờ Việt Nam (ms).
const MONDAY: u64 = 1_796_611_200_000;
/// Bạch Nham: châu 4, M8, NPC 134 "Lính Bạch Nham" ở (2416, 224); Tướng Trấn Thành spawn 50404 (world.toml).
const BACH_NHAM: u8 = 4;
const NPC: u32 = 134;
const GENERAL: u32 = 50_404;

/// Đồng hồ của server mỗi test (ms Unix, test đặt).
static CLOCK_MEM: AtomicU64 = AtomicU64::new(MONDAY);
static CLOCK_PG: AtomicU64 = AtomicU64::new(MONDAY);

fn clock_mem() -> u64 {
    CLOCK_MEM.load(Ordering::SeqCst)
}

fn clock_pg() -> u64 {
    CLOCK_PG.load(Ordering::SeqCst)
}

/// Bỏ gói vị trí, ra vào của người khác.
async fn ask(c: &mut Conn, opcode: u16, body: &[u8]) -> Vec<Frame> {
    let mut got = exchange(&mut c.0, &mut c.1, opcode, body).await;
    got.retain(|f| {
        !matches!(
            f.opcode,
            s2c::PLAYER_ENTER
                | s2c::PLAYER_LEAVE
                | s2c::PLAYER_MOVE
                | s2c::PLAYER_UPDATE
                | s2c::PLAYER_LOOK
                | s2c::PLAYER_HP
        )
    });
    got
}

/// Đọc tới khi có gói `opcode` thoả `ok`, tối đa 8 giây.
async fn wait_for(c: &mut Conn, opcode: u16, ok: impl Fn(&[u8]) -> bool) -> Vec<Frame> {
    let mut got = Vec::new();
    let done = tokio::time::timeout(Duration::from_secs(8), async {
        loop {
            let f = client::read_frame(&mut c.0).await.unwrap();
            let hit = f.opcode == opcode && ok(&f.payload);
            got.push(f);
            if hit {
                return;
            }
        }
    })
    .await;
    assert!(
        done.is_ok(),
        "không đợi được gói {opcode}: {:?}",
        opcodes(&got)
    );
    got
}

/// Gói server tự gửi tới giờ (PING rồi đọc tới PONG).
async fn drain(c: &mut Conn) -> Vec<Frame> {
    client::write_frame(&mut c.1, c2s::PING, &7u32.to_be_bytes())
        .await
        .unwrap();
    let mut got = Vec::new();
    loop {
        let f = client::read_frame(&mut c.0).await.unwrap();
        if f.opcode == s2c::PONG {
            return got;
        }
        got.push(f);
    }
}

fn notices(got: &[Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .into_iter()
        .filter_map(client::notice)
        .collect()
}

fn notice_of(got: &[Frame]) -> String {
    let n = notices(got);
    assert!(!n.is_empty(), "không có Notice trong {:?}", opcodes(got));
    n[0].clone()
}

/// Dòng hệ thống của kênh sứ quân (kênh 3, người gửi 0).
fn says(got: &[Frame]) -> Vec<String> {
    all(got, s2c::CHAT)
        .into_iter()
        .filter_map(client::chat_message)
        .filter(|(ch, from, _, _)| *ch == 3 && *from == 0)
        .map(|(_, _, _, text)| text)
        .collect()
}

fn board_of(got: &[Frame]) -> cc::Board {
    let p = all(got, s2c::CLAN)
        .into_iter()
        .rev()
        .find(|p| cc::kind_of(p) == Some(31))
        .unwrap_or_else(|| panic!("không có bảng 12 châu trong {:?}", opcodes(got)));
    cc::board(p).unwrap()
}

fn catalog() -> Catalog {
    let mut cat = Catalog::builtin();
    // Đứng cạnh Lính Bạch Nham (134) ở M8.
    cat.start = Start {
        map: 8,
        x: 2416,
        y: 224,
    };
    cat.clan_siege.check_secs = 1;
    // Quái thủ thành yếu, không kỹ năng: nhân vật cấp 1 không đồ cũng thắng chắc.
    for id in [cat.clan_siege.soldier, cat.clan_siege.general] {
        let m = cat.mobs.iter_mut().find(|m| m.id == id).unwrap();
        (m.hp, m.attack, m.defense) = (10, 1, 0);
        m.skills = Some(Vec::new());
    }
    cat
}

fn member(id: i64, name: &str, role: Role, joined_at: u64) -> Member {
    Member {
        id,
        name: name.into(),
        level: 1,
        role,
        joined_at,
        merit_week: 0,
        merit_total: 0,
        donated_week: 0,
        prestige_week: 0,
        wins_week: 0,
        activity_week: 0,
        merit_spent: 0,
        bought_week: Default::default(),
        raid_week: 0,
    }
}

fn clan(id: u32, name: &str, members: Vec<Member>, now: u64) -> Clan {
    Clan {
        id,
        name: name.into(),
        flag: 1,
        level: 5,
        level_at: now,
        prestige: 0,
        fund: 0,
        notice: String::new(),
        admission: Admission::Review,
        min_level: 1,
        created_at: now - 30 * DAY_MS,
        disband_at: 0,
        unpaid_weeks: 0,
        week: week_of(now),
        wins_week: 0,
        goal_done: false,
        activity_week: 0,
        activity_done: false,
        members,
        applications: Vec::new(),
        logs: Vec::new(),
        chat: Vec::new(),
        tactics: Default::default(),
        raid: Default::default(),
        siege: Default::default(),
    }
}

async fn back(addr: std::net::SocketAddr, user: &str) -> Conn {
    let (mut r, mut w) = login(addr, user).await;
    enter(&mut r, &mut w).await;
    let mut c = (r, w);
    ask(&mut c, c2s::CLAN, &cc::cmd(cc::MINE)).await;
    c
}

/// Lính Bạch Nham, dòng `row` (0 "Vào Công thành", 1 "Rời Công thành").
async fn npc_row(c: &mut Conn, row: u8) -> Vec<Frame> {
    ask(c, c2s::TALK_NPC, &client::talk(NPC)).await;
    ask(c, c2s::NPC_CHOOSE, &client::choose(NPC, row)).await
}

async fn flow(
    store: Arc<dyn Store>,
    tag: &str,
    id: u32,
    clock: &'static AtomicU64,
    now: fn() -> u64,
) {
    let s = store.as_ref();
    let cat = catalog();
    let r = cat.clan_siege.clone();
    clock.store(MONDAY, Ordering::SeqCst);
    let first = start(store.clone(), catalog(), fixed_day, |s| s.with_clock(now)).await;
    let users: Vec<String> = ["a", "b"].iter().map(|x| format!("cc_{x}_{tag}")).collect();
    let names: Vec<String> = ["A", "B"].iter().map(|x| format!("Chau{x}{tag}")).collect();
    let mut ids = Vec::new();
    for (u, n) in users.iter().zip(&names) {
        drop(new_player(first, u, n).await);
        ids.push(s.character(u).await.unwrap().unwrap().id);
    }
    let clan_name = format!("Chau{tag}");
    let c = clan(
        id,
        &clan_name,
        vec![
            member(ids[0], &names[0], Role::Leader, MONDAY - 10 * DAY_MS),
            member(ids[1], &names[1], Role::Soldier, MONDAY - 10 * DAY_MS),
        ],
        MONDAY,
    );
    s.clan_commit(ClanWrite {
        charge: None,
        save: vec![c],
        delete: Vec::new(),
        waits: Vec::new(),
        now: MONDAY,
    })
    .await
    .unwrap()
    .unwrap();
    let addr = start(store.clone(), catalog(), fixed_day, |s| s.with_clock(now)).await;
    let mut lead = back(addr, &users[0]).await;
    let mut soldier = back(addr, &users[1]).await;

    // Bảng: 12 châu, đang khởi binh, chưa khởi binh châu nào.
    let got = ask(&mut soldier, c2s::CLAN, &cc::cmd(cc::SIEGE_BOARD)).await;
    let b = board_of(&got);
    assert_eq!((b.phase, b.rows.len(), b.mine), (0, 12, 0));
    assert!(b.in_clan && !b.leader);
    assert_eq!(b.start_at, r.start_at(week_of(MONDAY)));
    let row = &b.rows[3];
    assert_eq!(
        (row.id, row.name.as_str(), row.level, row.stone_percent),
        (4, "Bạch Nham", 50, 25)
    );
    assert_eq!(
        (b.tax_xu, b.tax_xu_per_level, b.tax_prestige),
        (10_000, 1_000, 1_000)
    );
    assert_eq!(b.gifts[0].0, 6);
    assert_eq!((b.soldier_points, b.general_points, b.stay_days), (1, 3, 3));

    // Quân sĩ không khởi binh được [Đo code `sqc.b`].
    let got = ask(&mut soldier, c2s::CLAN, &cc::siege_declare(BACH_NHAM)).await;
    assert_eq!(notice_of(&got), "Chỉ Chủ soái mới khởi binh được");
    // Chủ soái khởi binh Bạch Nham.
    let got = ask(&mut lead, c2s::CLAN, &cc::siege_declare(BACH_NHAM)).await;
    assert_eq!(
        notice_of(&got),
        "Đã khởi binh châu Bạch Nham. Công thành vào giờ đã hẹn"
    );
    let b = board_of(&got);
    assert_eq!((b.mine, b.rows[3].declared), (BACH_NHAM, 1));
    assert!(b.leader);
    assert_eq!(
        says(&got),
        [format!(
            "{} khởi binh châu Bạch Nham, Công thành vào giờ đã hẹn",
            names[0]
        )]
    );
    // Trước giờ: NPC châu chưa cho vào.
    let got = npc_row(&mut lead, 0).await;
    assert_eq!(got[0].opcode, s2c::NPC_CLOSE, "{:?}", opcodes(&got));
    assert_eq!(notice_of(&got), "Chưa tới giờ Công thành");

    // Chủ nhật 19:01: dòng kênh "đã bắt đầu".
    clock.store(r.start_at(week_of(MONDAY)) + MINUTE_MS, Ordering::SeqCst);
    let got = wait_for(&mut lead, s2c::CHAT, |p| {
        client::chat_message(p).is_some_and(|(_, _, _, t)| t.contains("đã bắt đầu"))
    })
    .await;
    assert_eq!(
        says(&got).last().unwrap(),
        "Công thành châu Bạch Nham đã bắt đầu, gặp NPC châu để vào"
    );
    // Quân sĩ không vào; Chủ soái vào khu Công thành: chỉ quái thủ thành, cấp 50.
    let got = npc_row(&mut lead, 0).await;
    let (map, zone, _) = client::zones::zone(find(&got, s2c::ZONE)).unwrap();
    assert_eq!(map, 8);
    assert!(zone >= 100, "khu Công thành: {zone}");
    let mobs = client::mobs(find(&got, s2c::MOBS)).unwrap();
    assert_eq!(mobs.len(), 8);
    assert!(mobs
        .iter()
        .all(|m| m.level == 50 && (m.mob == r.soldier || m.mob == r.general)));
    assert_eq!(notice_of(&got), "Vào Công thành châu Bạch Nham");
    // Khu thường không có quái thủ thành.
    let got = ask(&mut soldier, c2s::ZONE_SWITCH, &client::zones::switch(1)).await;
    let mobs = client::mobs(find(&got, s2c::MOBS)).unwrap();
    assert!(!mobs.is_empty());
    assert!(mobs
        .iter()
        .all(|m| m.mob != r.soldier && m.mob != r.general));
    // Quân sĩ ở khu thường thách đấu quái thủ thành: chặn.
    let got = ask(&mut soldier, c2s::CHALLENGE, &client::challenge(GENERAL)).await;
    assert!(all(&got, s2c::BATTLE_START).is_empty());
    // Trong khu Công thành không đổi khu được (câu `sqc` của game gốc).
    let got = ask(&mut lead, c2s::ZONE_SWITCH, &client::zones::switch(1)).await;
    assert_eq!(
        notice_of(&got),
        "Đang trong Công thành, không thể đổi khu. Gặp NPC châu chọn \"Rời Công thành\" để về khu thường"
    );

    // Thắng Tướng Trấn Thành: +3 điểm, không rơi đồ.
    let g = mobs_at(&cat, GENERAL);
    let got = ask(&mut lead, c2s::MOVE, &client::move_to(g.0, g.1)).await;
    assert!(notices(&got).is_empty(), "{:?}", notices(&got));
    let got = ask(&mut lead, c2s::CHALLENGE, &client::challenge(GENERAL)).await;
    let st = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    assert_eq!((st.name.as_str(), st.level), ("Tướng Trấn Thành", 50));
    let mut end = fight_to_the_end(&mut lead.0, &mut lead.1, st.board.clone()).await;
    assert_eq!(
        client::battle_end(find(&end, s2c::BATTLE_END)).unwrap().0,
        1
    );
    assert!(all(&end, s2c::GROUND_ADD).is_empty());
    end.extend(drain(&mut lead).await);
    assert!(
        notices(&end).contains(&"+3 điểm Công thành (sứ quân 3, bạn 3)".to_string()),
        "{:?}",
        notices(&end)
    );
    let got = ask(&mut lead, c2s::CLAN, &cc::cmd(cc::SIEGE_BOARD)).await;
    let b = board_of(&got);
    assert_eq!(
        (b.phase, b.clan_points, b.my_points, b.rows[3].best),
        (2, 3, 3, 3)
    );

    // 21:00: chốt. Sứ quân giữ Bạch Nham; người còn ở khu Công thành về khu thường.
    clock.store(r.end_at(week_of(MONDAY)) + 1_000, Ordering::SeqCst);
    let got = wait_for(&mut lead, s2c::NOTICE, |p| {
        client::notice(p).is_some_and(|t| t == "Công thành đã kết thúc, về khu thường")
    })
    .await;
    let (_, zone, _) = client::zones::zone(find(&got, s2c::ZONE)).unwrap();
    assert!(zone < 100);
    let lines = says(&got);
    assert!(
        lines.contains(&"Đã chiếm châu Bạch Nham với 3 điểm".to_string()),
        "{lines:?}"
    );
    // Thuế châu vào quỹ, thư quà Chủ soái đúng một lần.
    let mut paid = Vec::new();
    for _ in 0..40 {
        paid = s
            .mails(ids[0], 10)
            .await
            .unwrap()
            .into_iter()
            .filter(|m| m.title == "Thưởng giữ châu")
            .collect();
        if !paid.is_empty() {
            break;
        }
        tokio::time::sleep(Duration::from_millis(100)).await;
    }
    assert_eq!(paid.len(), 1);
    tokio::time::sleep(Duration::from_millis(1_500)).await;
    let n = s
        .mails(ids[0], 10)
        .await
        .unwrap()
        .iter()
        .filter(|m| m.title == "Thưởng giữ châu")
        .count();
    assert_eq!(n, 1, "thư chỉ gửi một lần");
    assert!(s
        .mails(ids[1], 10)
        .await
        .unwrap()
        .iter()
        .all(|m| m.title != "Thưởng giữ châu"));
    let (clans, _) = s.clan_load(now()).await.unwrap();
    let saved = clans.into_iter().find(|c| c.id == id).unwrap();
    assert!(saved.siege.holds(BACH_NHAM) && saved.siege.settled);
    assert_eq!(saved.fund, 60_000);
    // Thuế 1.000 Thanh thế, cộng Thanh thế của trận thắng.
    assert_eq!(saved.prestige, 1_000 + 1);

    // Bảng: châu có chủ; Bảng xếp hạng tab "12 châu".
    let got = ask(&mut soldier, c2s::CLAN, &cc::cmd(cc::SIEGE_BOARD)).await;
    let b = board_of(&got);
    assert_eq!(
        (b.rows[3].holder, b.rows[3].holder_name.as_str()),
        (id, clan_name.as_str())
    );
    let got = ask(
        &mut soldier,
        c2s::RANKING_TAB,
        &client::ranking::ranking_tab(game_core::ranking::PROVINCES),
    )
    .await;
    let rank = client::ranking::ranking_list(find(&got, s2c::RANKING_LIST)).unwrap();
    let rows: Vec<_> = rank.rows.iter().filter(|row| row.id == id as i64).collect();
    assert_eq!(rows.len(), 1);
    assert_eq!(rank.rows.len(), 12);
    assert_eq!(rank.rows[0].name, "Hồng Giang: chưa có chủ");
    assert_eq!(rows[0].name, format!("Bạch Nham: {clan_name}"));
    assert_eq!(rows[0].value, 50);
    assert_eq!(rank.mine.value, 50);
}

/// Chỗ đứng của spawn `id`.
fn mobs_at(cat: &Catalog, id: u32) -> (u16, u16) {
    let s = cat.spawn(id).unwrap();
    (s.x, s.y)
}

#[tokio::test]
async fn siege_over_tcp() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    flow(store, "m", 1, &CLOCK_MEM, clock_mem).await;
}

#[tokio::test]
async fn siege_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let store = Arc::new(PgStore::connect(&url).await.unwrap());
    let pg: Arc<dyn Store> = store.clone();
    let n = (std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000) as u32;
    let tag = format!("{n}");
    let id = 970_000 + n;
    flow(pg, &tag, id, &CLOCK_PG, clock_pg).await;
    sqlx::query("DELETE FROM clans WHERE id = $1")
        .bind(id as i32)
        .execute(store.pool())
        .await
        .unwrap();
    let users: Vec<String> = ["a", "b"].iter().map(|x| format!("cc_{x}_{tag}")).collect();
    sqlx::query("DELETE FROM accounts WHERE username = ANY($1)")
        .bind(&users)
        .execute(store.pool())
        .await
        .unwrap();
}
