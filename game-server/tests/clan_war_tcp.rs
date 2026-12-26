//! Tranh Bá Sứ Quân qua TCP (`docs/rules/clan.md#tranh-bá-sứ-quân`): Hello 17 vẫn vào game nhưng không vào Tranh Bá được,
//! Hello 16 bị từ chối; NPC 111 dòng "Vào Tranh Bá" trước giờ báo chưa tới giờ; giờ săn boss: vào chiến trường (M32),
//! ClanWarState, chưa khiêu chiến được, Đại Thú Vương ra theo đồng hồ server, hạ được thì sát thương vào bảng boss; giờ Tàn
//! Sát: đánh boss báo boss đã rời đi; không khiêu chiến người cùng sứ quân, khiêu chiến mở trận ngay (không
//! hộp mời), người bấm đi trước, người đầu hàng thua, +10 điểm, người thua được bảo vệ; bảng ClanWarBoard; hết giờ: mọi người
//! về Làng Thanh Khê, kết quả ghi sổ, thư quà cho thành viên đủ điều kiện của sứ quân hạng 1. Chạy trên bộ nhớ và PostgreSQL.
//! Đầu hàng trước `min_turns_for_points` lượt: người thắng không điểm, không chuỗi, người thua vẫn thua.

mod common;

use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::arena::ranked::week_of;
use game_core::arena::Flags;
use game_core::clan::war::{Board, RankPrize, WarTier};
use game_core::clan::{Admission, Clan, Member, Role};
use game_core::data::{Catalog, Start};
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, arena as ac, clan_war as wc};
use game_storage::{ClanWrite, MemoryStore, PgStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

type Conn = (OwnedReadHalf, OwnedWriteHalf);

const DAY_MS: u64 = 86_400_000;
const MINUTE_MS: u64 = 60_000;
/// Thứ Hai 2026-12-07 09:40 giờ Việt Nam (ms).
const MONDAY: u64 = 1_796_611_200_000;
/// Vệ Binh Lê Dũng (M1), dòng 2 "Vào Tranh Bá" (world.toml).
const NPC: u32 = 111;
const ENTER_ROW: u8 = 2;

static CLOCK_MEM: AtomicU64 = AtomicU64::new(MONDAY);
static CLOCK_PG: AtomicU64 = AtomicU64::new(MONDAY);

fn clock_mem() -> u64 {
    CLOCK_MEM.load(Ordering::SeqCst)
}

fn clock_pg() -> u64 {
    CLOCK_PG.load(Ordering::SeqCst)
}

/// Gói của người khác trong khu và ClanWarState server tự đẩy mỗi nhịp: tới lúc nào tuỳ nhịp, test bỏ đi.
fn noise(opcode: u16) -> bool {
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

async fn ask(c: &mut Conn, opcode: u16, body: &[u8]) -> Vec<Frame> {
    let mut got = exchange(&mut c.0, &mut c.1, opcode, body).await;
    got.retain(|f| !noise(f.opcode));
    got
}

/// Gói server tự gửi tới giờ (PING rồi đọc tới PONG).
async fn inbox(c: &mut Conn) -> Vec<Frame> {
    ask(c, c2s::PING, &7u32.to_be_bytes()).await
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

fn last_state(got: &[Frame]) -> wc::State {
    let p = all(got, s2c::CLAN_WAR_STATE)
        .into_iter()
        .last()
        .unwrap_or_else(|| panic!("không có ClanWarState trong {:?}", opcodes(got)));
    wc::state(p).unwrap()
}

/// Lời từ chối một DuelInvite ở chiến trường: Notice `text` rồi ngay sau đó Refused mang opcode DuelInvite (giao thức
/// 19, docs/rules/protocol.md#từ-chối-một-yêu-cầu).
fn assert_challenge_refused(got: &[Frame], text: &str) {
    let ops = opcodes(got);
    let at = ops.iter().position(|o| *o == s2c::NOTICE);
    let at = at.unwrap_or_else(|| panic!("không có Notice: {ops:?}"));
    assert_eq!(client::notice(&got[at].payload).as_deref(), Some(text));
    let next = got.get(at + 1).map(|f| (f.opcode, f.payload.as_slice()));
    let refused = next
        .filter(|(o, _)| *o == s2c::REFUSED)
        .and_then(|(_, p)| client::request_refused(p));
    assert_eq!(refused, Some(c2s::DUEL_INVITE), "{ops:?}");
}

fn map_id(got: &[Frame]) -> u16 {
    client::map(find(got, s2c::MAP)).unwrap().id
}

fn catalog() -> Catalog {
    let mut cat = Catalog::builtin();
    // Đứng cạnh Vệ Binh Lê Dũng (111) ở M1.
    cat.start = Start {
        map: 1,
        x: 1183,
        y: 704,
    };
    let r = &mut cat.clan_war;
    r.enabled = true;
    r.check_secs = 1;
    r.flush_secs = 1;
    r.min_level = 1;
    // Một khu: mọi người cùng khu, khiêu chiến được nhau.
    r.zones = 1;
    // Đại Thú Vương yếu, máu ít: một trận là hạ.
    r.boss_hp = 30;
    r.boss_tiers = vec![WarTier {
        min_level: 1,
        attack: 0,
        defense: 0,
    }];
    r.pk_prizes = vec![RankPrize {
        from: 1,
        to: 1,
        xu: 1_000,
        items: Vec::new(),
    }];
    // Luồng chính đầu hàng ngay lượt đầu mà vẫn tính điểm: tắt luật bỏ trận sớm (0); luật đó có test riêng
    // (`fleeing_on_the_first_turn_scores_nothing`).
    r.min_turns_for_points = 0;
    cat
}

fn member(id: i64, name: &str, role: Role, joined_at: u64, merit: u32) -> Member {
    Member {
        id,
        name: name.into(),
        level: 1,
        role,
        joined_at,
        merit_week: merit,
        merit_total: merit as u64,
        donated_week: 0,
        prestige_week: 0,
        wins_week: 0,
        activity_week: 0,
        merit_spent: 0,
        bought_week: Default::default(),
        raid_week: 0,
        war_week: 0,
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

/// Đăng nhập với số giao thức `version` rồi vào game.
async fn back_with(addr: std::net::SocketAddr, user: &str, version: u16) -> Conn {
    let (mut r, mut w) = connect(addr).await;
    let f = call(&mut r, &mut w, c2s::HELLO, &version.to_be_bytes()).await;
    assert_eq!(f.opcode, s2c::WELCOME);
    // Welcome nhắc lại số giao thức của client.
    assert_eq!(&f.payload[..2], &version.to_be_bytes());
    let f = call(&mut r, &mut w, c2s::LOGIN, &client::login(user, "secret1")).await;
    assert!(matches!(client::result(&f.payload), Some(Ok(_))));
    enter(&mut r, &mut w).await;
    (r, w)
}

async fn back(addr: std::net::SocketAddr, user: &str) -> Conn {
    back_with(addr, user, game_protocol::PROTOCOL_VERSION).await
}

async fn npc_enter(c: &mut Conn) -> Vec<Frame> {
    let got = ask(c, c2s::TALK_NPC, &client::talk(NPC)).await;
    let (_, _, _, rows) = client::npc_say(find(&got, s2c::NPC_SAY)).unwrap();
    assert_eq!(
        rows[ENTER_ROW as usize],
        (ENTER_ROW, "Vào Tranh Bá".to_string())
    );
    ask(c, c2s::NPC_CHOOSE, &client::choose(NPC, ENTER_ROW)).await
}

/// Đánh Đại Thú Vương (máu 30 ở `catalog`) tới khi hạ; chờ boss ra theo nhịp boss bản đồ.
async fn kill_boss(a: &mut Conn, spawn: u32) {
    let mut started = None;
    for _ in 0..40 {
        let got = ask(a, c2s::CHALLENGE, &client::challenge(spawn)).await;
        if let Some(f) = got.iter().find(|f| f.opcode == s2c::BATTLE_START) {
            started = client::battle_start(&f.payload);
            break;
        }
        tokio::time::sleep(Duration::from_millis(100)).await;
    }
    let s0 = started.expect("Đại Thú Vương chưa ra");
    assert_eq!(s0.foe.hp, 30);
    let mut fight = (s0.board, 0u32);
    for _ in 0..200 {
        let mv = client::battle_move(&best_sword_move(&fight.0), fight.1);
        let got = ask(a, c2s::BATTLE_MOVE, &mv).await;
        replay_all(&mut fight.0, &got);
        fight.1 = seq_after(&got, fight.1);
        if got.iter().any(|f| f.opcode == s2c::BATTLE_END) {
            return;
        }
    }
    panic!("chưa hạ được Đại Thú Vương");
}

async fn flow(
    store: Arc<dyn Store>,
    tag: &str,
    ids_from: u32,
    clock: &'static AtomicU64,
    now: fn() -> u64,
) {
    let s = store.as_ref();
    let r = catalog().clan_war;
    let week = week_of(MONDAY);
    clock.store(MONDAY, Ordering::SeqCst);
    let first = start(store.clone(), catalog(), fixed_day, |s| s.with_clock(now)).await;
    let users: Vec<String> = ["a", "b", "c"]
        .iter()
        .map(|x| format!("cw_{x}_{tag}"))
        .collect();
    let names: Vec<String> = ["A", "B", "C"]
        .iter()
        .map(|x| format!("Tranh{x}{tag}"))
        .collect();
    let mut ids = Vec::new();
    for (u, n) in users.iter().zip(&names) {
        drop(new_player(first, u, n).await);
        ids.push(s.character(u).await.unwrap().unwrap().id);
    }
    // Sứ quân 1: A (Chủ soái, đủ điều kiện quà), B (vào sứ quân 1 ngày trước giờ kết thúc: chưa đủ 3 ngày). Sứ quân 2: C.
    let (one, two) = (ids_from, ids_from + 1);
    let joined = MONDAY - 10 * DAY_MS;
    let clan_one = format!("TranhBa{tag}");
    let clans = vec![
        clan(
            one,
            &clan_one,
            vec![
                // A không có quân công nào khác trong tuần: đủ điều kiện quà nhờ quân công tham gia (`join_merit`).
                member(ids[0], &names[0], Role::Leader, joined, 0),
                member(ids[1], &names[1], Role::Soldier, r.end_at(week) - DAY_MS, 5),
            ],
            MONDAY,
        ),
        clan(
            two,
            &format!("SuQuan{tag}"),
            vec![member(ids[2], &names[2], Role::Leader, joined, 5)],
            MONDAY,
        ),
    ];
    s.clan_commit(ClanWrite {
        charge: None,
        save: clans,
        delete: Vec::new(),
        waits: Vec::new(),
        now: MONDAY,
    })
    .await
    .unwrap()
    .unwrap();
    let addr = start(store.clone(), catalog(), fixed_day, |s| s.with_clock(now)).await;

    // Hello dưới MIN_PROTOCOL_VERSION, hay một số trước khi đặt lại về 1 (kể cả bản 17 từng vào được mà không có Tranh Bá), bị
    // từ chối.
    for old in [game_protocol::MIN_PROTOCOL_VERSION - 1, 16u16, 17, 21] {
        let (mut r16, mut w16) = connect(addr).await;
        let f = call(&mut r16, &mut w16, c2s::HELLO, &old.to_be_bytes()).await;
        assert_eq!(f.opcode, s2c::ERROR, "giao thức {old}");
    }

    let mut a = back(addr, &users[0]).await;
    let mut c = back(addr, &users[2]).await;

    // Trước giờ: NPC không cho vào.
    let got = npc_enter(&mut a).await;
    assert_eq!(got[0].opcode, s2c::NPC_CLOSE, "{:?}", opcodes(&got));
    assert_eq!(notice_of(&got), "Chưa tới giờ Tranh Bá Sứ Quân");
    let got = ask(&mut a, c2s::CLAN_WAR, &wc::ask_state()).await;
    // Giờ server đi trước trong gói riêng; ClanWarState giữ 93 byte cho bản game giao thức 18 đầu tiên.
    assert_eq!(
        opcodes(&got),
        vec![s2c::CLAN_WAR_CLOCK, s2c::CLAN_WAR_STATE]
    );
    assert_eq!(got[1].payload.len(), 93);
    let st = wc::state(&got[1].payload).unwrap();
    // Trước giờ mở cửa: giờ server trong gói nhỏ hơn giờ mở.
    let sent_at = wc::clan_war_clock(&got[0].payload).unwrap();
    assert!(
        sent_at > 0 && sent_at < st.open_at,
        "{sent_at} {}",
        st.open_at
    );
    assert_eq!((st.phase, st.inside, st.zone), (0, false, 255));
    assert_eq!(
        (st.open_at, st.start_at, st.switch_at, st.end_at),
        (
            r.open_at(week),
            r.start_at(week),
            r.switch_at(week),
            r.end_at(week)
        )
    );
    assert_eq!(st.clan, one);

    // Giờ săn boss.
    clock.store(r.start_at(week) + MINUTE_MS, Ordering::SeqCst);
    // Một phiên của B vào rồi ra trước khi vào chiến trường (trước giao thức 20 chỗ này thử bản game 17, nay bị từ chối ở
    // Hello): phiên này xem được tab BXH Tranh Bá.
    {
        let mut early = back(addr, &users[1]).await;
        let got = ask(&mut early, c2s::RANKING_TAB, &[13]).await;
        assert!(all(&got, s2c::NOTICE).is_empty(), "{:?}", opcodes(&got));
    }
    tokio::time::sleep(Duration::from_millis(100)).await;
    let mut b = back(addr, &users[1]).await;

    let got = npc_enter(&mut a).await;
    assert_eq!(got[0].opcode, s2c::NPC_CLOSE, "{:?}", opcodes(&got));
    assert_eq!(map_id(&got), r.map);
    assert_eq!(notice_of(&got), "Đã vào chiến trường Tranh Bá, khu 0");
    let st = last_state(&got);
    assert_eq!((st.phase, st.inside, st.zone, st.clan), (2, true, 0, one));
    assert_eq!(st.phase_end, r.switch_at(week));
    for p in [&mut b, &mut c] {
        let got = npc_enter(p).await;
        assert_eq!(map_id(&got), r.map);
    }
    // Đổi khu ở chiến trường không được.
    let got = ask(&mut a, c2s::ZONE_SWITCH, &[1]).await;
    assert!(!notices(&got).is_empty(), "{:?}", opcodes(&got));
    // Giờ săn boss chưa khiêu chiến được.
    let flags = Flags::default();
    let got = ask(&mut a, c2s::DUEL_INVITE, &ac::invite(&names[2], flags)).await;
    assert_challenge_refused(&got, "Chưa tới giờ Tàn Sát");
    // Đại Thú Vương ra theo đồng hồ của server (nhịp boss bản đồ): A đánh tới khi hạ, sát thương cộng cho A và sứ quân.
    kill_boss(&mut a, r.boss_spawn).await;
    let st = wc::state(find(
        &ask(&mut a, c2s::CLAN_WAR, &wc::ask_state()).await,
        s2c::CLAN_WAR_STATE,
    ))
    .unwrap();
    assert_eq!((st.damage, st.clan_damage, st.boss_rank), (30, 30, 1));

    // Giờ Tàn Sát.
    clock.store(r.switch_at(week) + MINUTE_MS, Ordering::SeqCst);
    // Boss rời đi: đánh boss báo đang Tàn Sát.
    let got = ask(&mut a, c2s::CHALLENGE, &client::challenge(r.boss_spawn)).await;
    assert_eq!(
        notice_of(&got),
        "Đại Thú Vương đã rời đi, chiến trường đang Tàn Sát"
    );
    let got = ask(&mut a, c2s::DUEL_INVITE, &ac::invite(&names[1], flags)).await;
    assert_challenge_refused(&got, "Không thể khiêu chiến người cùng sứ quân");
    // Khiêu chiến mở trận ngay, không hộp mời; người bấm (A) đi trước.
    let got_a = ask(&mut a, c2s::DUEL_INVITE, &ac::invite(&names[2], flags)).await;
    let got_c = inbox(&mut c).await;
    assert!(all(&got_c, s2c::DUEL_INVITED).is_empty());
    let sa = ac::duel_start(find(&got_a, s2c::DUEL_START)).unwrap();
    let sc = ac::duel_start(find(&got_c, s2c::DUEL_START)).unwrap();
    assert_eq!((sa.foe_id, sc.foe_id), (ids[2], ids[0]));
    assert_eq!((sa.start.first, sc.start.first), (0, 1));
    // C đầu hàng: A thắng, +10 điểm (chuỗi 1); C được bảo vệ 15 giây, về một chỗ xuất phát.
    // BattleEnd và các Notice tới qua kênh đẩy của phiên: đọc tới khi có.
    client::write_frame(&mut c.1, c2s::FLEE, &[]).await.unwrap();
    let mut got_c = wait_for(&mut c, s2c::BATTLE_END, |_| true).await;
    assert_eq!(
        client::battle_end(find(&got_c, s2c::BATTLE_END)).unwrap().0,
        2
    );
    if !notices(&got_c).iter().any(|n| n.starts_with("Bạn đã thua")) {
        got_c.extend(
            wait_for(&mut c, s2c::NOTICE, |p| {
                client::notice(p).is_some_and(|n| n.starts_with("Bạn đã thua"))
            })
            .await,
        );
    }
    assert!(
        notices(&got_c).contains(&format!("Bạn đã thua, được bảo vệ {} giây", r.protect_secs)),
        "{:?}",
        notices(&got_c)
    );
    let got_a = wait_for(&mut a, s2c::NOTICE, |p| {
        client::notice(p).is_some_and(|n| n.contains("điểm Tranh Bá"))
    })
    .await;
    assert!(
        notices(&got_a).contains(&"+10 điểm Tranh Bá (chuỗi 1)".to_string()),
        "{:?}",
        notices(&got_a)
    );
    // Người thua đang được bảo vệ.
    let got = ask(&mut a, c2s::DUEL_INVITE, &ac::invite(&names[2], flags)).await;
    let n = notice_of(&got);
    assert!(
        n.starts_with(&format!("{} đang được bảo vệ, còn ", names[2])),
        "{n}"
    );

    // Trạng thái và bảng trực tiếp.
    let st = wc::state(find(
        &ask(&mut a, c2s::CLAN_WAR, &wc::ask_state()).await,
        s2c::CLAN_WAR_STATE,
    ))
    .unwrap();
    assert_eq!(st.phase, 3);
    assert_eq!((st.points, st.streak, st.wins, st.losses), (10, 1, 1, 0));
    assert_eq!((st.clan_points, st.pk_rank, st.boss_rank), (10, 1, 1));
    let st = wc::state(find(
        &ask(&mut c, c2s::CLAN_WAR, &wc::ask_state()).await,
        s2c::CLAN_WAR_STATE,
    ))
    .unwrap();
    assert_eq!((st.points, st.wins, st.losses), (0, 0, 1));
    assert!(st.protect_until > r.switch_at(week));
    let got = ask(&mut a, c2s::CLAN_WAR, &wc::ask_board()).await;
    let board = wc::board(find(&got, s2c::CLAN_WAR_BOARD)).unwrap();
    assert!(board.live);
    assert_eq!(board.boss.rows.len(), 1, "{:?}", board.boss.rows);
    assert_eq!((board.boss.rows[0].1, board.boss.rows[0].4), (one, 30));
    assert_eq!((board.boss.my_rank, board.boss.my_value), (1, 30));
    assert_eq!(board.pk.rows, [(1, one, clan_one.clone(), 1, 10)]);
    assert_eq!((board.pk.my_rank, board.pk.my_value), (1, 10));

    // Hết giờ: mọi người về Làng Thanh Khê; chốt, ghi sổ, thư quà.
    clock.store(r.end_at(week) + MINUTE_MS, Ordering::SeqCst);
    for p in [&mut a, &mut b, &mut c] {
        wait_for(p, s2c::MAP, |m| {
            client::map(m).is_some_and(|m| m.id == r.leave_map)
        })
        .await;
    }
    let mut result = None;
    for _ in 0..80 {
        if let Some(res) = s.clan_war_result(Some(week)).await.unwrap() {
            if res.mailed {
                result = Some(res);
                break;
            }
        }
        tokio::time::sleep(Duration::from_millis(100)).await;
    }
    let result = result.expect("chưa chốt Tranh Bá");
    assert_eq!(result.boss.len(), 1);
    assert_eq!((result.boss[0].clan, result.boss[0].value), (one, 30));
    assert_eq!(result.pk.len(), 1);
    assert_eq!((result.pk[0].clan, result.pk[0].value), (one, 10));
    // Chỉ A đủ điều kiện (B vào sứ quân chưa đủ 3 ngày; sứ quân của C không có hạng). A không có quân công nào khác trong
    // tuần: đủ là nhờ quân công tham gia buổi.
    let mails = s.clan_war_mails(week).await.unwrap();
    assert_eq!(mails.len(), 1, "{mails:?}");
    assert_eq!(
        s.clan_war_mail_counts(&[week - 1, week]).await.unwrap(),
        vec![(week, 1)]
    );
    let m = &mails[0].mail;
    assert_eq!(
        (m.board, m.rank, m.clan, m.character),
        (Board::Pk, 1, one, ids[0])
    );
    // Sau giờ: NPC báo đã hết giờ vào.
    let got = npc_enter(&mut a).await;
    assert_eq!(notice_of(&got), "Chưa tới giờ Tranh Bá Sứ Quân");
    let got = ask(&mut a, c2s::CLAN_WAR, &wc::ask_board()).await;
    let board = wc::board(find(&got, s2c::CLAN_WAR_BOARD)).unwrap();
    assert!(!board.live);
    assert_eq!(board.pk.rows.len(), 1);
}

#[tokio::test]
async fn clan_war_over_tcp() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    flow(store, "m", 1, &CLOCK_MEM, clock_mem).await;
}

async fn wipe_week(store: &PgStore) {
    for table in [
        "clan_war_people",
        "clan_war_clans",
        "clan_war_results",
        "clan_war_mails",
    ] {
        sqlx::query(&format!("DELETE FROM {table} WHERE week = $1"))
            .bind(week_of(MONDAY))
            .execute(store.pool())
            .await
            .unwrap();
    }
}

#[tokio::test]
async fn clan_war_on_postgres() {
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
    let id = 980_000 + n * 2;
    // Tuần của test là chung cho mọi lần chạy: xoá sổ tuần đó trước và sau.
    wipe_week(&store).await;
    flow(pg, &tag, id, &CLOCK_PG, clock_pg).await;
    sqlx::query("DELETE FROM clans WHERE id = ANY($1)")
        .bind(vec![id as i32, id as i32 + 1])
        .execute(store.pool())
        .await
        .unwrap();
    wipe_week(&store).await;
    let users: Vec<String> = ["a", "b", "c"]
        .iter()
        .map(|x| format!("cw_{x}_{tag}"))
        .collect();
    sqlx::query("DELETE FROM accounts WHERE username = ANY($1)")
        .bind(&users)
        .execute(store.pool())
        .await
        .unwrap();
}

static CLOCK_FLEE: AtomicU64 = AtomicU64::new(MONDAY);

fn clock_flee() -> u64 {
    CLOCK_FLEE.load(Ordering::SeqCst)
}

/// Sứ quân phụ đổi điểm: C bấm bỏ chạy ngay lượt đầu của trận Tàn Sát. A thắng nhưng không điểm, không lên chuỗi, Notice
/// báo đối thủ bỏ trận sớm; C vẫn thua, không được bảo vệ (bị khiêu chiến lại ngay).
#[tokio::test]
async fn fleeing_on_the_first_turn_scores_nothing() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let s = store.as_ref();
    let mut cat = catalog();
    cat.clan_war.min_turns_for_points = 3;
    let r = cat.clan_war.clone();
    let week = week_of(MONDAY);
    CLOCK_FLEE.store(MONDAY, Ordering::SeqCst);
    let first = start(store.clone(), cat.clone(), fixed_day, |s| {
        s.with_clock(clock_flee)
    })
    .await;
    let users = ["cw_flee_a", "cw_flee_c"];
    let names = ["TranhChayA", "TranhChayC"];
    let mut ids = Vec::new();
    for (u, n) in users.iter().zip(names) {
        drop(new_player(first, u, n).await);
        ids.push(s.character(u).await.unwrap().unwrap().id);
    }
    let joined = MONDAY - 10 * DAY_MS;
    s.clan_commit(ClanWrite {
        charge: None,
        save: vec![
            clan(
                70,
                "TranhChay1",
                vec![member(ids[0], names[0], Role::Leader, joined, 5)],
                MONDAY,
            ),
            clan(
                71,
                "TranhChay2",
                vec![member(ids[1], names[1], Role::Leader, joined, 5)],
                MONDAY,
            ),
        ],
        delete: Vec::new(),
        waits: Vec::new(),
        now: MONDAY,
    })
    .await
    .unwrap()
    .unwrap();
    // Giờ Tàn Sát (còn vào được).
    CLOCK_FLEE.store(r.switch_at(week) + MINUTE_MS, Ordering::SeqCst);
    let addr = start(store.clone(), cat, fixed_day, |s| s.with_clock(clock_flee)).await;
    let mut a = back(addr, users[0]).await;
    let mut c = back(addr, users[1]).await;
    for p in [&mut a, &mut c] {
        let got = npc_enter(p).await;
        assert_eq!(map_id(&got), r.map);
    }
    let got_a = ask(
        &mut a,
        c2s::DUEL_INVITE,
        &ac::invite(names[1], Flags::default()),
    )
    .await;
    assert!(
        got_a.iter().any(|f| f.opcode == s2c::DUEL_START),
        "{:?}",
        opcodes(&got_a)
    );
    inbox(&mut c).await;
    client::write_frame(&mut c.1, c2s::FLEE, &[]).await.unwrap();
    let got_c = wait_for(&mut c, s2c::BATTLE_END, |_| true).await;
    assert_eq!(
        client::battle_end(find(&got_c, s2c::BATTLE_END)).unwrap().0,
        2
    );
    let got_a = wait_for(&mut a, s2c::NOTICE, |p| {
        client::notice(p)
            .is_some_and(|n| n.contains("không tính điểm") || n.contains("điểm Tranh Bá"))
    })
    .await;
    assert!(
        notices(&got_a)
            .contains(&"Đối thủ bỏ trận trước 3 lượt, trận này không tính điểm".to_string()),
        "{:?}",
        notices(&got_a)
    );
    // A: thắng 1, không điểm, chuỗi 0; sứ quân không điểm. C: thua 1.
    let st = wc::state(find(
        &ask(&mut a, c2s::CLAN_WAR, &wc::ask_state()).await,
        s2c::CLAN_WAR_STATE,
    ))
    .unwrap();
    assert_eq!(
        (st.points, st.streak, st.wins, st.losses, st.clan_points),
        (0, 0, 1, 0, 0)
    );
    let st = wc::state(find(
        &ask(&mut c, c2s::CLAN_WAR, &wc::ask_state()).await,
        s2c::CLAN_WAR_STATE,
    ))
    .unwrap();
    assert_eq!((st.points, st.wins, st.losses), (0, 0, 1));
    // Bỏ trận sớm: không được bảo vệ, A khiêu chiến lại ngay được.
    assert_eq!(st.protect_until, 0);
    let got_a = ask(
        &mut a,
        c2s::DUEL_INVITE,
        &ac::invite(names[1], Flags::default()),
    )
    .await;
    assert!(
        got_a.iter().any(|f| f.opcode == s2c::DUEL_START),
        "{:?}",
        notices(&got_a)
    );
}

static CLOCK_STOP: AtomicU64 = AtomicU64::new(MONDAY);

fn clock_stop() -> u64 {
    CLOCK_STOP.load(Ordering::SeqCst)
}

/// Server dừng giữa một trận Tàn Sát (README.md, mục "Dừng server"): trận huỷ, không bên nào bị coi là bỏ trận. Sau khi
/// server chạy lại, sổ buổi không có trận thắng, trận thua hay điểm nào của trận đó, và không ai bị ghi thua.
#[tokio::test]
async fn stopping_mid_slaughter_duel_scores_nothing() {
    const SOON: Duration = Duration::from_secs(60);
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let s = store.as_ref();
    let cat = catalog();
    let r = cat.clan_war.clone();
    let week = week_of(MONDAY);
    CLOCK_STOP.store(MONDAY, Ordering::SeqCst);
    let first = start(store.clone(), cat.clone(), fixed_day, |s| {
        s.with_clock(clock_stop)
    })
    .await;
    let users = ["cw_stop_a", "cw_stop_c"];
    let names = ["TranhDungA", "TranhDungC"];
    let mut ids = Vec::new();
    for (u, n) in users.iter().zip(names) {
        drop(new_player(first, u, n).await);
        ids.push(s.character(u).await.unwrap().unwrap().id);
    }
    let joined = MONDAY - 10 * DAY_MS;
    let leader = |i: usize| vec![member(ids[i], names[i], Role::Leader, joined, 5)];
    s.clan_commit(ClanWrite {
        charge: None,
        save: vec![
            clan(72, "TranhDung1", leader(0), MONDAY),
            clan(73, "TranhDung2", leader(1), MONDAY),
        ],
        delete: Vec::new(),
        waits: Vec::new(),
        now: MONDAY,
    })
    .await
    .unwrap()
    .unwrap();
    // Giờ Tàn Sát (còn vào được), trên một server dừng được.
    CLOCK_STOP.store(r.switch_at(week) + MINUTE_MS, Ordering::SeqCst);
    let listener = tokio::net::TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addr = listener.local_addr().unwrap();
    let shared = game_server::Shared::with_today(store.clone(), fixed_day)
        .with_walk_speed(u32::MAX)
        .with_catalog(cat.clone())
        .with_seed(42)
        .with_clock(clock_stop);
    let server = tokio::spawn(game_server::serve(listener, shared.clone()));
    let mut a = back(addr, users[0]).await;
    let mut c = back(addr, users[1]).await;
    for p in [&mut a, &mut c] {
        let got = npc_enter(p).await;
        assert_eq!(map_id(&got), r.map);
    }
    let invite = ac::invite(names[1], Flags::default());
    let got_a = ask(&mut a, c2s::DUEL_INVITE, &invite).await;
    assert!(
        got_a.iter().any(|f| f.opcode == s2c::DUEL_START),
        "{:?}",
        opcodes(&got_a)
    );
    inbox(&mut c).await;

    assert!(shared.shutdown.stop(game_server::Stop::Asked));
    let stop = tokio::time::timeout(SOON, server)
        .await
        .expect("serve phải trả về");
    assert_eq!(stop.unwrap().unwrap(), game_server::Stop::Asked);
    drop((a, c));

    // Server chạy lại trong cùng giờ Tàn Sát: sổ buổi đọc từ database.
    let again = start(store.clone(), cat, fixed_day, |s| s.with_clock(clock_stop)).await;
    for user in users {
        let mut p = back(again, user).await;
        let got = npc_enter(&mut p).await;
        assert_eq!(map_id(&got), r.map);
        let st = wc::state(find(
            &ask(&mut p, c2s::CLAN_WAR, &wc::ask_state()).await,
            s2c::CLAN_WAR_STATE,
        ))
        .unwrap();
        assert_eq!(
            (st.points, st.streak, st.wins, st.losses, st.clan_points),
            (0, 0, 0, 0, 0),
            "{user}"
        );
        assert_eq!(
            st.protect_until, 0,
            "{user}: không thua nên không có miễn PK"
        );
    }
}

static CLOCK_LIVE: AtomicU64 = AtomicU64::new(MONDAY);
static CLOCK_LATE: AtomicU64 = AtomicU64::new(MONDAY);

fn clock_live() -> u64 {
    CLOCK_LIVE.load(Ordering::SeqCst)
}

fn clock_late() -> u64 {
    CLOCK_LATE.load(Ordering::SeqCst)
}

/// Server tắt trước giờ kết thúc, mở lại sau 00:00 thứ Hai (quân công tuần đã về 0): buổi chưa chốt vẫn chốt lúc mở, thư quà
/// gửi theo bản chụp thành viên đủ điều kiện lúc buổi còn chạy; tuần đã chốt không mở lại.
#[tokio::test]
async fn an_unsettled_week_settles_after_restart_from_the_eligibility_snapshot() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let s = store.as_ref();
    let mut cat = catalog();
    cat.clan_war.boss_prizes = vec![RankPrize {
        from: 1,
        to: 1,
        xu: 500,
        items: Vec::new(),
    }];
    let r = cat.clan_war.clone();
    let week = week_of(MONDAY);
    // Server đang chạy dừng ở giờ săn boss (không tự chốt).
    CLOCK_LIVE.store(r.start_at(week) + MINUTE_MS, Ordering::SeqCst);
    let first = start(store.clone(), cat.clone(), fixed_day, |s| {
        s.with_clock(clock_live)
    })
    .await;
    drop(new_player(first, "cw_late", "TranhTre").await);
    let id = s.character("cw_late").await.unwrap().unwrap().id;
    let joined = MONDAY - 10 * DAY_MS;
    s.clan_commit(ClanWrite {
        charge: None,
        save: vec![clan(
            90,
            "TranhBaTre",
            vec![member(id, "TranhTre", Role::Leader, joined, 5)],
            MONDAY,
        )],
        delete: Vec::new(),
        waits: Vec::new(),
        now: MONDAY,
    })
    .await
    .unwrap()
    .unwrap();
    let live = start(store.clone(), cat.clone(), fixed_day, |s| {
        s.with_clock(clock_live)
    })
    .await;
    let mut a = back(live, "cw_late").await;
    let got = npc_enter(&mut a).await;
    assert_eq!(map_id(&got), r.map);
    kill_boss(&mut a, r.boss_spawn).await;
    // Chờ sổ buổi (kèm bản chụp) ghi xuống store: đồng hồ test đứng yên, nhích qua `flush_secs`.
    CLOCK_LIVE.fetch_add(5_000, Ordering::SeqCst);
    let mut saved = false;
    for _ in 0..50 {
        let (_, clans) = s.clan_war_load(week).await.unwrap();
        if clans
            .iter()
            .any(|c| c.clan == 90 && c.damage > 0 && !c.eligible.is_empty())
        {
            saved = true;
            break;
        }
        tokio::time::sleep(Duration::from_millis(100)).await;
    }
    assert!(
        saved,
        "sổ buổi chưa ghi: {:?}",
        s.clan_war_load(week).await.unwrap()
    );
    assert_eq!(s.clan_war_open_weeks().await.unwrap(), [week]);

    // Sang tuần mới: quân công tuần về 0 trước khi buổi kịp chốt.
    let late = r.end_at(week) + 4 * 3_600_000;
    s.clan_commit(ClanWrite {
        charge: None,
        save: vec![clan(
            90,
            "TranhBaTre",
            vec![member(id, "TranhTre", Role::Leader, joined, 0)],
            late,
        )],
        delete: Vec::new(),
        waits: Vec::new(),
        now: late,
    })
    .await
    .unwrap()
    .unwrap();
    CLOCK_LATE.store(late, Ordering::SeqCst);
    let after = start(store.clone(), cat, fixed_day, |s| s.with_clock(clock_late)).await;
    let mut result = None;
    for _ in 0..80 {
        if let Some(res) = s.clan_war_result(Some(week)).await.unwrap() {
            if res.mailed {
                result = Some(res);
                break;
            }
        }
        tokio::time::sleep(Duration::from_millis(100)).await;
    }
    let result = result.expect("buổi chưa chốt sau khi mở lại");
    assert_eq!((result.boss[0].clan, result.boss[0].value), (90, 30));
    let mails = s.clan_war_mails(week).await.unwrap();
    assert_eq!(mails.len(), 1, "{mails:?}");
    let m = &mails[0].mail;
    assert_eq!(
        (m.board, m.rank, m.clan, m.character),
        (Board::Boss, 1, 90, id)
    );
    assert!(s.clan_war_open_weeks().await.unwrap().is_empty());
    // Đã chốt thì không mở lại trong cùng tuần (như khi quản trị dời giờ muộn hơn).
    CLOCK_LATE.store(r.start_at(week) + MINUTE_MS, Ordering::SeqCst);
    drop(a);
    tokio::time::sleep(Duration::from_millis(100)).await;
    let mut a = back(after, "cw_late").await;
    let got = npc_enter(&mut a).await;
    assert_eq!(notice_of(&got), "Tranh Bá Sứ Quân đã kết thúc");
}
