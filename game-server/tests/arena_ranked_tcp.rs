//! Đấu Trường xếp hạng qua TCP (`docs/rules/arena.md#đấu-trường-xếp-hạng`) với đồng hồ giả: báo danh ngoài phiên, dưới cấp
//! 30, Rời hàng chờ, Điểm của tôi, ArenaStatus; trong phiên: báo danh, rời hàng, ghép hai người (ArenaMatchFound, DuelStart,
//! tin chạy), lỡ lượt (báo ở lượt 2, thua ở lượt 3) và điểm Elo, tự vào lại hàng sau 5 giây, đầu hàng (bên ở lại 0 điểm), BXH
//! tab 7–10, trận đầu hàng không tính cho bên bỏ, danh sách trận có cờ xếp hạng và bậc, khiêu chiến tự do vẫn như cũ; đóng phiên (tin chạy, trạng thái mang phiên
//! kế, thư thưởng ngày một lần cho người đủ 3 trận, không cho người ít hơn, trận đang đánh vẫn tính). Bộ nhớ, và PostgreSQL
//! khi có `TEST_DATABASE_URL`.

mod common;

use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::arena::ranked::{elo, Bracket, Status};
use game_core::arena::Flags;
use game_core::data::{Catalog, Start};
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, arena as ac, ranking as rc, read_frame, write_frame};
use game_storage::{MemoryStore, PgStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

type Conn = (OwnedReadHalf, OwnedWriteHalf);

/// Thứ Hai 07/12/2026 20:00 giờ Việt Nam: phiên mặc định thứ Hai–thứ Bảy 20:00, 45 phút.
const MON_20: u64 = 1_796_648_400_000;
/// Chủ nhật 06/12/2026 12:00 giờ Việt Nam: không có phiên.
const SUN_NOON: u64 = 1_796_533_200_000;
const MIN: u64 = 60_000;

static CLOCK: AtomicU64 = AtomicU64::new(SUN_NOON);

fn clock() -> u64 {
    CLOCK.load(Ordering::SeqCst)
}

fn set_clock(t: u64) {
    CLOCK.store(t, Ordering::SeqCst);
}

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

async fn ask(c: &mut Conn, opcode: u16, body: &[u8]) -> Vec<Frame> {
    let mut got = exchange(&mut c.0, &mut c.1, opcode, body).await;
    got.retain(|f| !from_others(f.opcode));
    got
}

async fn inbox(c: &mut Conn) -> Vec<Frame> {
    write_frame(&mut c.1, c2s::PING, &0u32.to_be_bytes())
        .await
        .unwrap();
    let mut got = Vec::new();
    loop {
        let f = read_frame(&mut c.0).await.unwrap();
        if f.opcode == s2c::PONG {
            return got;
        }
        if !from_others(f.opcode) {
            got.push(f);
        }
    }
}

/// Gom gói tới khi `done` đúng với các gói đã tới (tối đa 15 giây).
async fn until_by(c: &mut Conn, done: impl Fn(&[Frame]) -> bool) -> Vec<Frame> {
    let mut all = Vec::new();
    for _ in 0..300 {
        all.extend(inbox(c).await);
        if done(&all) {
            return all;
        }
        tokio::time::sleep(Duration::from_millis(50)).await;
    }
    panic!("không thấy gói chờ: {:?}", opcodes(&all));
}

/// Gom gói tới khi có gói `opcode`.
async fn until(c: &mut Conn, opcode: u16) -> Vec<Frame> {
    until_by(c, |got| got.iter().any(|f| f.opcode == opcode)).await
}

/// Hỏi trạng thái tới khi đứng trong hàng (tự vào lại hàng).
async fn queued(c: &mut Conn) -> Status {
    for _ in 0..100 {
        let s = status(c).await;
        if s.in_queue {
            return s;
        }
        tokio::time::sleep(Duration::from_millis(30)).await;
    }
    panic!("không vào lại hàng chờ");
}

fn notices(got: &[Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .into_iter()
        .map(|b| client::notice(b).unwrap())
        .collect()
}

fn notice_of(got: &[Frame]) -> String {
    client::notice(find(got, s2c::NOTICE)).unwrap()
}

/// ArenaStatus cuối cùng (gói tự gửi có thể tới trước câu trả lời).
fn status_of(got: &[Frame]) -> Status {
    last_status(got).expect("không có ArenaStatus")
}

/// Trạng thái mới nhất trong các gói đã tới.
fn last_status(got: &[Frame]) -> Option<Status> {
    all(got, s2c::ARENA_STATUS)
        .last()
        .map(|b| ac::status(b).unwrap())
}

fn chats(got: &[Frame]) -> Vec<String> {
    all(got, s2c::CHAT)
        .into_iter()
        .map(|b| client::chat_message(b).unwrap().3)
        .collect()
}

async fn status(c: &mut Conn) -> Status {
    status_of(&ask(c, c2s::ARENA_STATUS, &[]).await)
}

/// Hỏi trạng thái tới khi điểm khác `old` (điểm ghi sau BattleEnd).
async fn points_after(c: &mut Conn, old: u32) -> Status {
    for _ in 0..100 {
        let s = status(c).await;
        if s.points != old {
            return s;
        }
        tokio::time::sleep(Duration::from_millis(30)).await;
    }
    panic!("điểm không đổi");
}

/// Hỏi trạng thái tới khi số trận hôm nay khác `old` (trận tính cho người thắng 0 điểm: điểm không đổi).
async fn today_after(c: &mut Conn, old: u16) -> Status {
    for _ in 0..100 {
        let s = status(c).await;
        if s.today != old {
            return s;
        }
        tokio::time::sleep(Duration::from_millis(30)).await;
    }
    panic!("số trận hôm nay không đổi");
}

async fn player(
    store: &dyn Store,
    addr: std::net::SocketAddr,
    user: &str,
    name: &str,
    level: u16,
) -> (Conn, i64) {
    drop(new_player(addr, user, name).await);
    let id = store.character(user).await.unwrap().unwrap().id;
    tokio::time::sleep(Duration::from_millis(100)).await;
    store
        .update_player(id, Box::new(move |p| p.character.level = level))
        .await
        .unwrap();
    let (mut r, mut w) = login(addr, user).await;
    enter(&mut r, &mut w).await;
    ((r, w), id)
}

/// Vào Đấu Trường bằng Vệ Binh rồi tới cạnh Lôi Đài Quan.
async fn enter_arena(c: &mut Conn) {
    ask(c, c2s::TALK_NPC, &client::talk(111)).await;
    let got = ask(c, c2s::NPC_CHOOSE, &client::choose(111, 1)).await;
    assert_eq!(client::map(find(&got, s2c::MAP)).unwrap().id, 29);
    let got = ask(c, c2s::MOVE, &client::move_to(800, 544)).await;
    assert!(all(&got, s2c::NOTICE).is_empty(), "{:?}", opcodes(&got));
}

/// Một dòng của Lôi Đài Quan (0 Báo danh, 1 Rời hàng chờ, 2 Điểm của tôi, 3 Bảng xếp hạng, 4 Danh sách trận đấu).
async fn judge(c: &mut Conn, row: u8) -> Vec<Frame> {
    let got = ask(c, c2s::TALK_NPC, &client::talk(168)).await;
    let say = client::npc_say(find(&got, s2c::NPC_SAY)).unwrap();
    assert_eq!(say.3.len(), 7);
    ask(c, c2s::NPC_CHOOSE, &client::choose(168, row)).await
}

async fn sign_up(c: &mut Conn) {
    let got = judge(c, 0).await;
    assert_eq!(
        notices(&got),
        ["Đã báo danh, đang tìm đối thủ"],
        "{:?}",
        opcodes(&got)
    );
    // ArenaStatus (trong hàng) trước Notice [Đo DT5].
    let ops = opcodes(&got);
    let st = ops.iter().rposition(|o| *o == s2c::ARENA_STATUS).unwrap();
    assert!(st < ops.iter().position(|o| *o == s2c::NOTICE).unwrap());
    // Đồng hồ giả đứng yên: vừa vào hàng thì đã chờ 0 giây.
    assert_eq!(
        (status_of(&got).in_queue, status_of(&got).queued_secs),
        (true, 0)
    );
}

async fn my_points(c: &mut Conn) -> String {
    let got = judge(c, 2).await;
    let say = client::npc_say(find(&got, s2c::NPC_SAY)).unwrap();
    assert_eq!(say.3, [(0, "OK".to_string())]);
    let got = ask(c, c2s::NPC_CHOOSE, &client::choose(168, 0)).await;
    assert_eq!(opcodes(&got), [s2c::NPC_CLOSE]);
    say.2.replace('\n', " ")
}

/// Chờ ghép: cả hai nhận ArenaMatchFound rồi DuelStart.
async fn matched(a: &mut Conn, b: &mut Conn) -> (Vec<Frame>, Vec<Frame>) {
    let ga = until(a, s2c::DUEL_START).await;
    let gb = until(b, s2c::DUEL_START).await;
    for g in [&ga, &gb] {
        let ops = opcodes(g);
        let found = ops
            .iter()
            .position(|o| *o == s2c::ARENA_MATCH_FOUND)
            .unwrap();
        let start = ops.iter().position(|o| *o == s2c::DUEL_START).unwrap();
        assert!(found < start, "{ops:?}");
    }
    (ga, gb)
}

fn duel_start(got: &[Frame]) -> ac::DuelStart {
    ac::duel_start(find(got, s2c::DUEL_START)).unwrap()
}

fn end_of(got: &[Frame]) -> u8 {
    client::battle_end(find(got, s2c::BATTLE_END)).unwrap().0
}

fn catalog() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.start = Start {
        map: 1,
        x: 1183,
        y: 704,
    };
    cat.battle.turn_secs = 1;
    // Đấu Trường xếp hạng theo số đo game gốc (3 trận một phiên, 15 trận một tuần, thưởng 800–2.800 Xu khóa): world.toml
    // mang số chủ game chọn (admin production 12/12).
    cat.arena.ranked = game_core::arena::ranked::RankedRules::default();
    cat
}

/// Đợi một nhịp của việc chạy nền (250 ms) sau khi đổi giờ.
async fn tick() {
    tokio::time::sleep(Duration::from_millis(400)).await;
}

async fn flow(store: Arc<dyn Store>, addr: std::net::SocketAddr, tag: &str) {
    set_clock(SUN_NOON);
    let n = |x: &str| format!("Hang{x}{tag}");
    let (an, bn) = (n("An"), n("Binh"));
    let (mut a, ia) = player(store.as_ref(), addr, &format!("xh_a_{tag}"), &an, 40).await;
    let (mut b, ib) = player(store.as_ref(), addr, &format!("xh_b_{tag}"), &bn, 45).await;
    let (mut c, ic) = player(
        store.as_ref(),
        addr,
        &format!("xh_c_{tag}"),
        &n("Cuong"),
        60,
    )
    .await;
    let (mut d, id) = player(store.as_ref(), addr, &format!("xh_d_{tag}"), &n("Dung"), 70).await;
    let (mut e, _) = player(store.as_ref(), addr, &format!("xh_e_{tag}"), &n("Em"), 20).await;
    for p in [&mut a, &mut b, &mut c, &mut d, &mut e] {
        enter_arena(p).await;
    }
    // ArenaSignup ngoài Đấu Trường: chỉ báo [Suy luận]; không vào hàng.
    let (mut f, _) = player(store.as_ref(), addr, &format!("xh_f_{tag}"), &n("Phuc"), 40).await;
    let got = ask(&mut f, c2s::ARENA_SIGNUP, &[]).await;
    assert_eq!(notices(&got), ["Chỉ báo danh được trong Đấu Trường"]);
    assert!(all(&got, s2c::ARENA_STATUS).is_empty());
    drop(f);

    // Ngoài phiên (Chủ nhật): giờ phiên kế [Đo DT5]; trạng thái mang phiên kế.
    let got = judge(&mut a, 0).await;
    assert_eq!(notice_of(&got), "Đấu trường mở lúc 20:00 ngày 07/12");
    assert!(all(&got, s2c::ARENA_STATUS).is_empty());
    // Gói riêng của tab "Đấu" trả như dòng 0.
    let got = ask(&mut a, c2s::ARENA_SIGNUP, &[]).await;
    assert_eq!(notice_of(&got), "Đấu trường mở lúc 20:00 ngày 07/12");
    assert!(all(&got, s2c::ARENA_STATUS).is_empty());
    let s = status(&mut a).await;
    assert_eq!(
        (s.in_queue, s.bracket, s.points, s.rank, s.open_now),
        (false, Some(Bracket::From30), 1000, 0, false)
    );
    assert_eq!((s.open, s.close), (MON_20, MON_20 + 45 * MIN));
    assert_eq!((s.daily, s.weekly, s.today, s.week), (3, 15, 0, 0));
    // Rời hàng chờ khi không đứng trong hàng: vẫn trả như vậy [Đo DT5].
    let got = judge(&mut a, 1).await;
    assert_eq!(opcodes(&got), [s2c::ARENA_STATUS, s2c::NOTICE]);
    assert_eq!(notice_of(&got), "Đã rời hàng chờ Đấu trường");
    let got = ask(&mut a, c2s::ARENA_LEAVE_QUEUE, &[]).await;
    assert_eq!(notice_of(&got), "Đã rời hàng chờ Đấu trường");
    assert_eq!(
        my_points(&mut a).await,
        "Bậc 30-50: 1000 điểm, chưa có hạng. Hôm nay 0/3 trận, tuần này 0 trận (cần 15 trận để xếp hạng)."
    );
    // Dưới cấp 30 [project đặt].
    let got = judge(&mut e, 0).await;
    assert_eq!(notice_of(&got), "Cần đạt cấp 30 để báo danh Đấu trường");
    let got = ask(&mut e, c2s::ARENA_SIGNUP, &[]).await;
    assert_eq!(notice_of(&got), "Cần đạt cấp 30 để báo danh Đấu trường");
    assert_eq!(status(&mut e).await.bracket, None);

    // Mở phiên: báo danh, rời hàng, báo danh lại; B báo danh thì ghép (cùng bậc 30-50).
    set_clock(MON_20 + 1000);
    tick().await;
    assert!(status(&mut a).await.open_now);
    sign_up(&mut a).await;
    let got = judge(&mut a, 1).await;
    assert!(!status_of(&got).in_queue);
    // Báo danh bằng gói riêng của tab "Đấu", không mở menu Lôi Đài Quan: ArenaStatus (trong hàng) rồi Notice như dòng 0.
    let got = ask(&mut a, c2s::ARENA_SIGNUP, &[]).await;
    assert_eq!(notices(&got), ["Đã báo danh, đang tìm đối thủ"]);
    assert_eq!(
        opcodes(&got)
            .into_iter()
            .filter(|o| [s2c::ARENA_STATUS, s2c::NOTICE].contains(o))
            .collect::<Vec<_>>(),
        [s2c::ARENA_STATUS, s2c::NOTICE]
    );
    assert!(status_of(&got).in_queue);
    let got = ask(&mut a, c2s::ARENA_LEAVE_QUEUE, &[]).await;
    assert!(!status_of(&got).in_queue);
    sign_up(&mut a).await;
    set_clock(clock() + 7000);
    tick().await;
    let s = status(&mut a).await;
    assert!(s.in_queue, "một mình thì chưa ghép");
    // "Tìm đối thủ... 0:07": giây đã chờ [Code 1.2.0].
    assert_eq!(s.queued_secs, 7);
    sign_up(&mut b).await;
    let (ga, gb) = matched(&mut a, &mut b).await;
    let fa = ac::match_found(find(&ga, s2c::ARENA_MATCH_FOUND)).unwrap();
    let fb = ac::match_found(find(&gb, s2c::ARENA_MATCH_FOUND)).unwrap();
    assert_eq!(
        (fa.bracket, fa.foe_id, fa.foe_name.as_str(), fa.foe_level),
        (1, ib, bn.as_str(), 45)
    );
    assert_eq!((fa.foe_points, fa.my_points), (1000, 1000));
    assert_eq!((fb.foe_id, fb.foe_level), (ia, 40));
    // A chờ lâu hơn: bên 0 của trận, tên trước trong tin chạy [Đo DT1].
    let line = format!("[Đấu trường] {an} (Lv.40) đang thi đấu với {bn} (Lv.45)");
    assert_eq!(chats(&until(&mut e, s2c::CHAT).await), [line]);
    let (sa, sb) = (duel_start(&ga), duel_start(&gb));
    // Trong trận: ArenaSignup bị chặn như các gói khác.
    let got = ask(&mut a, c2s::ARENA_SIGNUP, &[]).await;
    assert_eq!(notices(&got), ["Đang trong trận"]);
    assert_eq!(sa.id, sb.id);
    assert_eq!(
        sa.flags,
        Flags {
            watch: true,
            no_skills: false
        }
    );
    assert_eq!((sa.start.kind, sb.start.kind), (0, 0));
    // Ghép xong thì không còn trong hàng.
    let s = status(&mut a).await;
    assert_eq!((s.in_queue, s.queued_secs), (false, 0));

    // Lỡ lượt (1 giây/lượt trong test): ai đi trước lỡ lượt thứ 3 trước thì thua; lỡ 2 lượt thì được báo [Đo DT5]. Thua vì lỡ
    // lượt là kết thúc sớm: bên lỡ bị trừ như thua, không tính trận; bên kia tính trận, 0 điểm [project đặt].
    let (first, second, first_id) = if sa.start.first == 0 {
        (&mut a, &mut b, ia)
    } else {
        (&mut b, &mut a, ib)
    };
    let g1 = until(first, s2c::BATTLE_END).await;
    let g2 = until(second, s2c::BATTLE_END).await;
    let warn = "Bạn đã bỏ lỡ 2 lượt, bỏ lỡ lượt thứ 3 sẽ bị xử thua".to_string();
    assert!(notices(&g1).contains(&warn), "{:?}", notices(&g1));
    assert!(notices(&g2).contains(&warn), "{:?}", notices(&g2));
    assert_eq!((end_of(&g1), end_of(&g2)), (0, 1));
    let lost = points_after(first, 1000).await;
    let won = today_after(second, 0).await;
    assert_eq!((lost.points, lost.today, lost.week), (990, 0, 0));
    assert_eq!((won.points, won.today, won.week), (1000, 1, 1));
    // Chỉ người có trận được tính tuần này mới có hạng.
    assert_eq!((won.rank, lost.rank), (1, 0));
    // Người thắng tự vào lại hàng 5 giây sau [Đo DT5]; người treo máy ra khỏi hàng (Luật).
    // Trong 5 giây chờ vẫn hiện trong hàng (giây chờ 0) để bấm Rời hàng được [project đặt].
    set_clock(clock() + 4000);
    tick().await;
    let s = status(second).await;
    assert_eq!((s.in_queue, s.queued_secs), (true, 0), "chờ tự vào lại");
    set_clock(clock() + 1000);
    tick().await;
    set_clock(clock() + 2000);
    assert_eq!(
        queued(second).await.queued_secs,
        2,
        "tự vào lại hàng: đếm lại từ lúc vào"
    );
    assert!(!status(first).await.in_queue);

    // Trận 2: người thua báo danh lại; người thắng bỏ chạy ngay, trước lượt đầu: vẫn là bỏ trận (không có đường huỷ miễn phí),
    // bên ở lại không được điểm, bên bỏ bị trừ như thua; trận không tính cho bên bỏ (không cày thưởng ngày bằng đầu hàng), vẫn
    // tính cho bên ở lại [Suy luận, project đặt].
    sign_up(first).await;
    matched(first, second).await;
    let got = ask(second, c2s::FLEE, &[]).await;
    assert_eq!(end_of(&got), 2);
    assert_eq!(end_of(&until(first, s2c::BATTLE_END).await), 1);
    let quit = points_after(second, 1000).await;
    assert_eq!(quit.points as i32, 1000 + elo(1000, 990, false, 20));
    assert_eq!((quit.points, quit.today, quit.week), (990, 1, 1));
    let stay = today_after(first, 0).await;
    assert_eq!((stay.points, stay.today, stay.week), (990, 1, 1));
    // Người ở lại tự vào lại hàng, người đầu hàng thì không.
    set_clock(clock() + 5000);
    queued(first).await;
    assert!(!status(second).await.in_queue);

    // Trận 3: người kia đầu hàng.
    sign_up(second).await;
    matched(first, second).await;
    until(first, s2c::BATTLE_SKIP).await;
    ask(first, c2s::FLEE, &[]).await;
    until(second, s2c::BATTLE_END).await;
    let quit = points_after(first, 990).await;
    assert_eq!(quit.points as i32, 990 + elo(990, 990, false, 20));
    assert_eq!((quit.points, quit.today, quit.week), (980, 1, 1));
    let s = today_after(second, 1).await;
    assert_eq!((s.points, s.today, s.week), (990, 2, 2));

    // Điểm của tôi, BXH: điểm cao nhất tuần, đạt trước xếp trên; dòng của mình là điểm hiện tại.
    let winner_name = if first_id == ia { &bn } else { &an };
    let (winner_id, loser_id) = if first_id == ia { (ib, ia) } else { (ia, ib) };
    assert_eq!(
        my_points(second).await,
        "Bậc 30-50: 990 điểm, hạng 1. Hôm nay 2/3 trận, tuần này 2 trận (cần 15 trận để xếp hạng)."
    );
    let got = judge(first, 3).await;
    assert_eq!(
        opcodes(&got),
        [s2c::NPC_CLOSE, s2c::RANKING_TABS, s2c::RANKING_LIST]
    );
    let tabs = rc::ranking_tabs(find(&got, s2c::RANKING_TABS)).unwrap();
    let names: Vec<(u8, &str, &str)> = tabs
        .iter()
        .map(|(t, n, c)| (*t, n.as_str(), c.as_str()))
        .collect();
    assert_eq!(
        names,
        [
            (7, "Đấu 30+", "Điểm"),
            (8, "Đấu 51+", "Điểm"),
            (9, "Đấu 101+", "Điểm"),
            (10, "Đấu 151+", "Điểm")
        ]
    );
    let board = rc::ranking_list(find(&got, s2c::RANKING_LIST)).unwrap();
    assert_eq!(board.tab, 7);
    let rows: Vec<(u32, i64, &str, u32)> = board
        .rows
        .iter()
        .map(|r| (r.rank, r.id, r.name.as_str(), r.value))
        .collect();
    // Cùng điểm cao nhất 1000: người đạt trước (trận đầu được tính) đứng trên.
    assert_eq!(rows[0], (1, winner_id, winner_name.as_str(), 1000));
    assert_eq!((rows[1].0, rows[1].1, rows[1].3), (2, loser_id, 1000));
    assert_eq!(rows.len(), 2);
    assert_eq!((board.mine.rank, board.mine.value), (2, 980));
    // Đổi tab Đấu Trường bằng RankingTab; BXH chung vẫn 7 tab 0–6, tab Danh vọng (11) và hai tab Tranh Bá (12, 13; client
    // giao thức 18), không có tab Đấu Trường.
    let got = ask(first, c2s::RANKING_TAB, &rc::ranking_tab(8)).await;
    let other = rc::ranking_list(find(&got, s2c::RANKING_LIST)).unwrap();
    assert_eq!((other.tab, other.rows.len(), other.mine.rank), (8, 0, 0));
    let got = ask(first, c2s::RANKING_OPEN, &[]).await;
    let tabs = rc::ranking_tabs(find(&got, s2c::RANKING_TABS)).unwrap();
    assert_eq!(
        tabs.iter().map(|t| t.0).collect::<Vec<_>>(),
        [0, 1, 2, 3, 4, 5, 6, 11, 12, 13]
    );

    // Trận 4: người thua trận 1 đầu hàng sau lượt đầu, người kia đủ 3 trận hôm nay. Cả hai bấm Rời hàng giữa trận: hết trận
    // người ở lại cũng không tự vào lại hàng.
    sign_up(first).await;
    sign_up(second).await;
    matched(first, second).await;
    for p in [&mut *first, &mut *second] {
        let got = ask(p, c2s::ARENA_LEAVE_QUEUE, &[]).await;
        assert!(notices(&got).contains(&"Đã rời hàng chờ Đấu trường".to_string()));
    }
    until(first, s2c::BATTLE_SKIP).await;
    ask(first, c2s::FLEE, &[]).await;
    until(second, s2c::BATTLE_END).await;
    let quit = points_after(first, 980).await;
    assert_eq!(quit.points as i32, 980 + elo(980, 990, false, 20));
    assert_eq!(quit.today, 1);
    let s = today_after(second, 2).await;
    assert_eq!((s.points, s.today, s.week), (990, 3, 3));
    set_clock(clock() + 5000);
    tick().await;
    assert!(!status(first).await.in_queue && !status(second).await.in_queue);

    // Khiêu chiến tự do giữa phiên vẫn như cũ: không cờ xếp hạng, hết giờ lượt không xử thua, không báo lỡ lượt.
    ask(&mut a, c2s::ARENA_LEAVE_QUEUE, &[]).await;
    ask(&mut b, c2s::ARENA_LEAVE_QUEUE, &[]).await;
    let today_before = (status(&mut a).await.today, status(&mut b).await.today);
    let flags = Flags {
        watch: true,
        no_skills: false,
    };
    let got = ask(&mut a, c2s::DUEL_INVITE, &ac::invite(&bn, flags)).await;
    assert!(notices(&got).is_empty(), "{:?}", notices(&got));
    let got = until(&mut b, s2c::DUEL_INVITED).await;
    let inv = ac::invited(find(&got, s2c::DUEL_INVITED)).unwrap();
    let got_b = ask(&mut b, c2s::DUEL_ANSWER, &ac::answer(inv.id, true)).await;
    let free = duel_start(&got_b);
    until(&mut a, s2c::DUEL_START).await;
    assert!(all(&got_b, s2c::ARENA_MATCH_FOUND).is_empty());
    let got = judge(&mut e, 4).await;
    let (_, rows) = ac::watch_list_rows(find(&got, s2c::WATCH_LIST)).unwrap();
    let row = rows.iter().find(|r| r.id == free.id).unwrap();
    assert_eq!((row.ranked, row.bracket), (false, 0));
    ask(&mut e, c2s::WATCH_LIST, &ac::watch_list(true)).await;
    tokio::time::sleep(Duration::from_millis(3500)).await;
    for p in [&mut a, &mut b] {
        let got = inbox(p).await;
        assert!(
            all(&got, s2c::BATTLE_SKIP).len() >= 2,
            "{:?}",
            opcodes(&got)
        );
        assert!(all(&got, s2c::BATTLE_END).is_empty());
        assert!(!notices(&got).contains(&warn));
    }
    ask(&mut b, c2s::FLEE, &[]).await;
    until(&mut a, s2c::BATTLE_END).await;
    tokio::time::sleep(Duration::from_millis(100)).await;
    assert_eq!(
        (status(&mut a).await.today, status(&mut b).await.today),
        today_before,
        "khiêu chiến tự do không tính trận xếp hạng"
    );

    // Bậc 51-100: C (60) gặp D (70); trận còn đang đánh lúc đóng phiên. Danh sách trận: cờ xếp hạng, bậc 2.
    sign_up(&mut a).await;
    sign_up(&mut c).await;
    sign_up(&mut d).await;
    let (gc, _) = matched(&mut c, &mut d).await;
    let found = ac::match_found(find(&gc, s2c::ARENA_MATCH_FOUND)).unwrap();
    assert_eq!(found.bracket, 2);
    let got = judge(&mut e, 4).await;
    let (_, rows) = ac::watch_list_rows(find(&got, s2c::WATCH_LIST)).unwrap();
    let ranked: Vec<(bool, u8)> = rows.iter().map(|r| (r.ranked, r.bracket)).collect();
    assert_eq!(ranked, [(true, 2)]);
    ask(&mut e, c2s::WATCH_LIST, &ac::watch_list(true)).await;

    // Đóng phiên lúc 20:45: tin chạy, trạng thái mang phiên thứ Ba, hàng chờ bỏ hết; thư thưởng ngày cho người đủ 3 trận.
    let closed = "Đấu trường đã đóng, hẹn gặp lại ở phiên sau".to_string();
    set_clock(MON_20 + 45 * MIN);
    let got = until_by(&mut a, |got| {
        chats(got).contains(&closed) && last_status(got).is_some_and(|s| !s.open_now)
    })
    .await;
    let s = last_status(&got).unwrap();
    assert!(!s.in_queue);
    assert_eq!(
        (s.open, s.close),
        (MON_20 + 24 * 60 * MIN, MON_20 + 24 * 60 * MIN + 45 * MIN)
    );
    let got = judge(&mut a, 0).await;
    assert_eq!(notice_of(&got), "Đấu trường mở lúc 20:00 ngày 08/12");
    // Người thua trận 1 chỉ có 1 trận được tính (trận 2): không thư.
    tokio::time::sleep(Duration::from_millis(300)).await;
    let mails = store.mails(loser_id, 50).await.unwrap();
    assert!(mails.iter().all(|m| m.title != "Quà Đấu trường"));
    {
        let who = winner_id;
        let mut gifts = Vec::new();
        for _ in 0..50 {
            let mails = store.mails(who, 50).await.unwrap();
            gifts = mails
                .into_iter()
                .filter(|m| m.title == "Quà Đấu trường")
                .collect();
            if !gifts.is_empty() {
                break;
            }
            tokio::time::sleep(Duration::from_millis(40)).await;
        }
        assert_eq!(gifts.len(), 1, "{who}");
        let m = &gifts[0];
        assert_eq!(m.sender, "Hệ Thống");
        assert_eq!(
            m.body,
            "Bạn đã hoàn thành 3 trận Đấu trường hôm nay\nDanh vọng +10 (đã cộng vào nhân vật)"
        );
        assert_eq!(m.xu_khoa, 800);
        assert_eq!(
            fame_of(store.as_ref(), who, 10).await,
            10,
            "+10 danh vọng ngày"
        );
        let items: Vec<(u32, u32, bool)> = m
            .items
            .iter()
            .map(|i| (i.item_id, i.qty as u32, i.locked))
            .collect();
        assert_eq!(items, [(716, 3, true)]);
    }
    // Trận C–D hết sau lúc đóng vẫn tính điểm; một trận thì không có thư.
    until(&mut d, s2c::BATTLE_SKIP).await;
    ask(&mut d, c2s::FLEE, &[]).await;
    until(&mut c, s2c::BATTLE_END).await;
    let s = points_after(&mut d, 1000).await;
    assert_eq!((s.points, s.today), (990, 0));
    tokio::time::sleep(Duration::from_millis(200)).await;
    let s = status(&mut c).await;
    assert_eq!((s.points, s.today), (1000, 1));
    for who in [ic, id] {
        let mails = store.mails(who, 50).await.unwrap();
        assert!(mails.iter().all(|m| m.title != "Quà Đấu trường"));
    }
    // Hết phiên không tự vào lại hàng.
    set_clock(clock() + 10_000);
    tick().await;
    assert!(!status(&mut c).await.in_queue);
}

#[tokio::test]
async fn ranked_arena_over_tcp() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), catalog(), fixed_day, |s| s.with_clock(clock)).await;
    flow(store, addr, "mem").await;

    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua PostgreSQL: chưa đặt TEST_DATABASE_URL");
        return;
    };
    // Hai test dùng chung database và cùng tuần giả: phần PostgreSQL chạy lần lượt (đóng phiên trả thư cho mọi dòng của phiên).
    let _pg = PG.lock().await;
    let store = Arc::new(PgStore::connect(&url).await.unwrap());
    // Tuần của đồng hồ giả: bỏ dòng cũ của lần chạy trước để BXH chỉ có nhân vật của lần này.
    let week = game_core::arena::ranked::week_of(MON_20);
    sqlx::query("DELETE FROM arena_standings WHERE week = $1")
        .bind(week)
        .execute(store.pool())
        .await
        .unwrap();
    let pg: Arc<dyn Store> = store.clone();
    let ms = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis();
    // Tên nhân vật tối đa 15 ký tự: "Hạng Cường 1234".
    let tag = format!("{}", ms % 10_000);
    let addr = start(pg.clone(), catalog(), fixed_day, |s| s.with_clock(clock)).await;
    flow(pg, addr, &tag).await;
    let users: Vec<String> = ["a", "b", "c", "d", "e"]
        .iter()
        .map(|x| format!("xh_{x}_{tag}"))
        .collect();
    sqlx::query("DELETE FROM accounts WHERE username = ANY($1)")
        .bind(&users)
        .execute(store.pool())
        .await
        .unwrap();
}

/// Phần PostgreSQL của hai test chạy lần lượt (`ranked_arena_over_tcp` đóng phiên thứ Hai, trả thư cho mọi dòng của phiên đó trong
/// database, kể cả dòng `restart_flow` vừa ghi; nó cũng xoá dòng của tuần giả lúc bắt đầu).
static PG: tokio::sync::Mutex<()> = tokio::sync::Mutex::const_new(());

/// Đồng hồ riêng của `daily_mail_after_restart` (hai test chạy song song).
static CLOCK2: AtomicU64 = AtomicU64::new(MON_20 - 60 * MIN);

fn clock2() -> u64 {
    CLOCK2.load(Ordering::SeqCst)
}

/// Thư "Quà Đấu trường" của `who` (chờ tới khi có `want` thư, tối đa 3 giây).
async fn daily_gifts(store: &dyn Store, who: i64, want: usize) -> usize {
    let mut n = 0;
    for _ in 0..60 {
        let mails = store.mails(who, 50).await.unwrap();
        n = mails.iter().filter(|m| m.title == "Quà Đấu trường").count();
        if n >= want {
            break;
        }
        tokio::time::sleep(Duration::from_millis(50)).await;
    }
    n
}

/// Server không chạy lúc đóng phiên: lần lên lại trả thư thưởng ngày còn sót (phiên trong 7 ngày), lên lại lần nữa không gửi
/// lần hai; người thiếu trận, phiên quá 7 ngày thì không.
async fn restart_flow(store: Arc<dyn Store>, tag: &str) {
    use game_core::arena::ranked::{vn_day, week_of, Standing};
    CLOCK2.store(MON_20 - 60 * MIN, Ordering::SeqCst);
    // Server 1 trước phiên: tạo nhân vật; nó không thấy phiên mở nên không đóng phiên nào (như đã tắt lúc 20:45).
    let addr = start(store.clone(), catalog(), fixed_day, |s| {
        s.with_clock(clock2)
    })
    .await;
    let mut ids = Vec::new();
    for (x, level) in [("a", 40), ("b", 60), ("c", 40)] {
        let user = format!("xb_{x}_{tag}");
        let (_conn, id) = player(store.as_ref(), addr, &user, &format!("Bu{x}{tag}"), level).await;
        ids.push(id);
    }
    let (a, b, c) = (ids[0], ids[1], ids[2]);
    const DAY: u64 = 24 * 60 * MIN;
    let standing = |at: u64, bracket: u8, matches: u16| Standing {
        week: week_of(at),
        bracket: Bracket::from_id(bracket).unwrap(),
        points: 1010,
        best: 1010,
        best_at: at,
        day: vn_day(at),
        matches_day: matches,
        matches_week: matches,
        opponents: vec![],
    };
    // A: 3 trận phiên thứ Hai (bậc 1); B: 2 trận (bậc 2); C: 3 trận phiên thứ Hai tuần trước (đóng hơn 7 ngày trước lúc
    // server 2 lên: quá hạn bù).
    store
        .arena_save(a, standing(MON_20 + MIN, 1, 3))
        .await
        .unwrap();
    store
        .arena_save(b, standing(MON_20 + MIN, 2, 2))
        .await
        .unwrap();
    store
        .arena_save(c, standing(MON_20 - 7 * DAY + MIN, 1, 3))
        .await
        .unwrap();
    CLOCK2.store(MON_20 + 50 * MIN, Ordering::SeqCst);
    tick().await;
    assert_eq!(
        daily_gifts(store.as_ref(), a, 0).await,
        0,
        "server 1 không đóng phiên"
    );

    // Server 2 lên sau 20:45: nhịp đầu trả thư của phiên thứ Hai.
    start(store.clone(), catalog(), fixed_day, |s| {
        s.with_clock(clock2)
    })
    .await;
    assert_eq!(daily_gifts(store.as_ref(), a, 1).await, 1);
    let m = store
        .mails(a, 50)
        .await
        .unwrap()
        .into_iter()
        .find(|m| m.title == "Quà Đấu trường")
        .unwrap();
    assert_eq!(
        m.body,
        "Bạn đã hoàn thành 3 trận Đấu trường hôm nay\nDanh vọng +10 (đã cộng vào nhân vật)"
    );
    assert_eq!(m.xu_khoa, 800);
    assert_eq!(
        fame_of(store.as_ref(), a, 10).await,
        10,
        "+10 danh vọng ngày"
    );
    // Server 3 (lên lại lần nữa, hôm sau): không gửi lần hai; B, C không có thư.
    CLOCK2.store(MON_20 + DAY + 60 * MIN, Ordering::SeqCst);
    start(store.clone(), catalog(), fixed_day, |s| {
        s.with_clock(clock2)
    })
    .await;
    tokio::time::sleep(Duration::from_millis(800)).await;
    assert_eq!(daily_gifts(store.as_ref(), a, 2).await, 1);
    assert_eq!(daily_gifts(store.as_ref(), b, 1).await, 0);
    assert_eq!(daily_gifts(store.as_ref(), c, 1).await, 0);
}

#[tokio::test]
async fn daily_mail_after_restart() {
    restart_flow(Arc::new(MemoryStore::default()), "mem").await;
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        return;
    };
    let _pg = PG.lock().await;
    let store = Arc::new(PgStore::connect(&url).await.unwrap());
    let ms = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis();
    let tag = format!("{}", ms % 100_000);
    let pg: Arc<dyn Store> = store.clone();
    restart_flow(pg, &tag).await;
    let users: Vec<String> = ["a", "b", "c"]
        .iter()
        .map(|x| format!("xb_{x}_{tag}"))
        .collect();
    sqlx::query("DELETE FROM accounts WHERE username = ANY($1)")
        .bind(&users)
        .execute(store.pool())
        .await
        .unwrap();
}

/// Đồng hồ riêng của `weekly_mail_after_restart`.
static CLOCK3: AtomicU64 = AtomicU64::new(MON_20);

fn clock3() -> u64 {
    CLOCK3.load(Ordering::SeqCst)
}

/// Thứ Bảy 19/12/2026 20:00 giờ Việt Nam: phiên cuối của tuần 14/12 (tuần giả riêng của thưởng tuần).
const SAT_20_NEXT: u64 = MON_20 + 12 * 24 * 60 * MIN;

/// Thư "Thưởng tuần Đấu trường" của `who` (chờ tới khi có `want` thư, tối đa 3 giây; `want` 0 là đọc ngay).
async fn weekly_gifts(store: &dyn Store, who: i64, want: usize) -> Vec<game_core::mail::Mail> {
    let mut got = Vec::new();
    for _ in 0..60 {
        got = store
            .mails(who, 50)
            .await
            .unwrap()
            .into_iter()
            .filter(|m| m.title == "Thưởng tuần Đấu trường")
            .collect();
        if got.len() >= want {
            break;
        }
        tokio::time::sleep(Duration::from_millis(50)).await;
    }
    got
}

/// Danh vọng của nhân vật `who` trong kho, chờ tới khi bằng `want` (server cộng ngay sau khi gửi thư, docs/rules/arena.md#danh-vọng).
async fn fame_of(store: &dyn Store, who: i64, want: u32) -> u32 {
    let mut fame = 0;
    for _ in 0..60 {
        fame = store.player(who).await.unwrap().unwrap().1.character.fame;
        if fame == want {
            break;
        }
        tokio::time::sleep(Duration::from_millis(50)).await;
    }
    fame
}

fn mail_items(m: &game_core::mail::Mail) -> Vec<(u32, u32, bool)> {
    m.items
        .iter()
        .map(|i| (i.item_id, i.qty as u32, i.locked))
        .collect()
}

/// Thưởng tuần (`docs/rules/arena.md#thưởng-tuần`): server không chạy lúc phiên thứ Bảy đóng, lần lên lại trả thư bù theo
/// BXH của tuần; chỉ người đủ 15 trận và 5 đối thủ khác nhau được xếp hạng; hạng k nhận Xu khi bậc có ít nhất 2k người được
/// xếp hạng, không thì nhận bằng Xu khóa; lên lại lần nữa không gửi lần hai.
async fn weekly_flow(store: Arc<dyn Store>, tag: &str) {
    use game_core::arena::ranked::{vn_day, week_of, Standing};
    CLOCK3.store(SAT_20_NEXT - 60 * MIN, Ordering::SeqCst);
    let addr = start(store.clone(), catalog(), fixed_day, |s| {
        s.with_clock(clock3)
    })
    .await;
    let mut ids = Vec::new();
    for (x, level) in [
        ("a", 40),
        ("b", 40),
        ("c", 40),
        ("d", 40),
        ("e", 40),
        ("f", 60),
    ] {
        let user = format!("xw_{x}_{tag}");
        let (_conn, id) = player(store.as_ref(), addr, &user, &format!("Tw{x}x{tag}"), level).await;
        ids.push(id);
    }
    let at = SAT_20_NEXT + MIN;
    let standing = |bracket: u8, best: u32, matches: u16, opponents: usize| Standing {
        week: week_of(at),
        bracket: Bracket::from_id(bracket).unwrap(),
        points: best,
        best,
        best_at: at,
        day: vn_day(at),
        matches_day: 0,
        matches_week: matches,
        opponents: (100..100 + opponents as i64).collect(),
    };
    // Bậc 30-50: A, B, C đủ điều kiện (BXH A > B > C); D điểm cao nhất mà 14 trận, E đủ trận mà 4 đối thủ: không xếp hạng.
    // Bậc 51-100: F một mình.
    let rows = [
        standing(1, 1200, 15, 5),
        standing(1, 1100, 20, 6),
        standing(1, 1050, 15, 5),
        standing(1, 1500, 14, 9),
        standing(1, 1400, 30, 4),
        standing(2, 1000, 15, 5),
    ];
    for (id, s) in ids.iter().zip(rows) {
        store.arena_save(*id, s).await.unwrap();
    }
    // Server 1 tắt trước 20:45 (không thấy phiên đóng).
    CLOCK3.store(SAT_20_NEXT + 50 * MIN, Ordering::SeqCst);
    tick().await;
    assert!(weekly_gifts(store.as_ref(), ids[0], 0).await.is_empty());
    assert!(!store.arena_week_paid(week_of(at)).await.unwrap());

    // Server 2 lên sau 20:45: trả thưởng tuần bù.
    start(store.clone(), catalog(), fixed_day, |s| {
        s.with_clock(clock3)
    })
    .await;
    let a = weekly_gifts(store.as_ref(), ids[0], 1).await;
    assert_eq!(a.len(), 1);
    assert_eq!(a[0].sender, "Hệ Thống");
    assert_eq!(
        a[0].body,
        "Bạn đứng hạng 1 bậc 30-50 Đấu trường tuần qua\nDanh vọng +100 (đã cộng vào nhân vật)"
    );
    assert_eq!((a[0].xu, a[0].xu_khoa), (30_000, 0));
    assert_eq!(
        mail_items(&a[0]),
        [(716, 40, true), (9, 3, true), (5, 1, true), (723, 1, true)]
    );
    assert_eq!(fame_of(store.as_ref(), ids[0], 100).await, 100);
    // B hạng 2 cần 4 người được xếp hạng, bậc chỉ có 3: Xu khóa.
    let b = weekly_gifts(store.as_ref(), ids[1], 1).await;
    assert_eq!(
        b[0].body,
        "Bạn đứng hạng 2 bậc 30-50 Đấu trường tuần qua. Bậc chưa có đủ 4 người được xếp hạng nên phần Xu nhận bằng Xu khóa\nDanh vọng +60 (đã cộng vào nhân vật)"
    );
    assert_eq!((b[0].xu, b[0].xu_khoa), (0, 25_000));
    assert_eq!(
        mail_items(&b[0]),
        [(716, 30, true), (9, 2, true), (724, 1, true)]
    );
    assert_eq!(fame_of(store.as_ref(), ids[1], 60).await, 60);
    let c = weekly_gifts(store.as_ref(), ids[2], 1).await;
    assert_eq!((c[0].xu, c[0].xu_khoa), (0, 20_000));
    assert_eq!(
        mail_items(&c[0]),
        [(716, 20, true), (9, 1, true), (725, 1, true)]
    );
    assert_eq!(fame_of(store.as_ref(), ids[2], 40).await, 40);
    let f = weekly_gifts(store.as_ref(), ids[5], 1).await;
    assert_eq!(
        f[0].body.split('.').next().unwrap(),
        "Bạn đứng hạng 1 bậc 51-100 Đấu trường tuần qua"
    );
    assert_eq!((f[0].xu, f[0].xu_khoa), (0, 50_000));
    assert_eq!(
        mail_items(&f[0]),
        [
            (716, 40, true),
            (9, 3, true),
            (10, 3, true),
            (5, 1, true),
            (723, 1, true)
        ]
    );
    // Dấu "tuần đã trả" ghi sau thư cuối.
    let mut paid = false;
    for _ in 0..60 {
        paid = store.arena_week_paid(week_of(at)).await.unwrap();
        if paid {
            break;
        }
        tokio::time::sleep(Duration::from_millis(50)).await;
    }
    assert!(paid);
    // Mọi thư tuần đã gửi xong: danh vọng của thư vào BXH Danh vọng (tab 11, docs/rules/ranking.md) có mốc lúc cộng. A và F
    // cùng 100 (hạng 1 hai bậc), A được cộng trước nên đứng trên; D, E không có thưởng nên không có tên.
    assert_eq!(fame_of(store.as_ref(), ids[5], 100).await, 100);
    {
        use game_core::ranking::{Mine, Source, TOP};
        let top = store.ranking_top(Source::Fame, TOP).await.unwrap();
        let pos = |who: i64| top.iter().position(|r| r.id == who);
        let order = [ids[0], ids[5], ids[1], ids[2]].map(pos);
        assert!(
            order[0].is_some() && order.windows(2).all(|w| w[0] < w[1]),
            "{order:?}"
        );
        assert_eq!((pos(ids[3]), pos(ids[4])), (None, None));
        let mine = store.ranking_mine(Source::Fame, ids[1]).await.unwrap();
        assert_eq!(mine.value, 60);
        assert_eq!(mine.rank as usize, order[2].unwrap() + 1);
        assert!(mine.at > 0, "mốc ghi lúc cộng danh vọng");
        assert_eq!(
            store.ranking_mine(Source::Fame, ids[3]).await.unwrap(),
            Mine::default()
        );
    }

    // Server 3 (lên lại lần nữa, hôm sau): không gửi lần hai; D, E không có thư.
    CLOCK3.store(SAT_20_NEXT + 24 * 60 * MIN, Ordering::SeqCst);
    start(store.clone(), catalog(), fixed_day, |s| {
        s.with_clock(clock3)
    })
    .await;
    tokio::time::sleep(Duration::from_millis(800)).await;
    for (i, want) in [(0, 1), (1, 1), (2, 1), (3, 0), (4, 0), (5, 1)] {
        assert_eq!(
            weekly_gifts(store.as_ref(), ids[i], 0).await.len(),
            want,
            "{i}"
        );
    }
}

#[tokio::test]
async fn weekly_mail_after_restart() {
    weekly_flow(Arc::new(MemoryStore::default()), "mem").await;
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        return;
    };
    let _pg = PG.lock().await;
    let store = Arc::new(PgStore::connect(&url).await.unwrap());
    // Tuần giả của test: bỏ dòng và dấu đã trả của lần chạy trước (tuần trước nó cũng được trả bù lúc server lên).
    let clean = || async {
        for week in [
            game_core::arena::ranked::week_of(SAT_20_NEXT),
            game_core::arena::ranked::week_of(MON_20),
        ] {
            sqlx::query("DELETE FROM arena_weeks_paid WHERE week = $1")
                .bind(week)
                .execute(store.pool())
                .await
                .unwrap();
        }
        sqlx::query("DELETE FROM arena_standings WHERE week = $1")
            .bind(game_core::arena::ranked::week_of(SAT_20_NEXT))
            .execute(store.pool())
            .await
            .unwrap();
    };
    clean().await;
    let ms = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis();
    let tag = format!("{}", ms % 100_000);
    let pg: Arc<dyn Store> = store.clone();
    weekly_flow(pg, &tag).await;
    clean().await;
    let users: Vec<String> = ["a", "b", "c", "d", "e", "f"]
        .iter()
        .map(|x| format!("xw_{x}_{tag}"))
        .collect();
    sqlx::query("DELETE FROM accounts WHERE username = ANY($1)")
        .bind(&users)
        .execute(store.pool())
        .await
        .unwrap();
}
