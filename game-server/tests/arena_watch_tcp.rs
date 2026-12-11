//! Xem trận khiêu chiến qua TCP (`docs/rules/arena.md#xem-trận`): hai người đánh, hai người xem. Cửa sổ "Trận đang diễn ra"
//! từ Lôi Đài Quan, trận không cho xem không hiện, trận mới và số người xem tới người đang mở cửa sổ, xem từ giữa trận (ảnh
//! chụp khớp bàn đã đi), gói trận của người xem giống hệt gói của người mời, người xem bận, thôi xem, người xem rớt mạng,
//! người đánh rớt mạng (hết trận: người xem nhận kết quả của người mời rồi rảnh lại), xem hay làm mới ngoài Đấu Trường.

mod common;

use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::arena::Flags;
use game_core::data::{Catalog, Start};
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, arena as ac, read_frame, write_frame};
use game_storage::{MemoryStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

type Conn = (OwnedReadHalf, OwnedWriteHalf);

async fn ask(c: &mut Conn, opcode: u16, body: &[u8]) -> Vec<Frame> {
    exchange(&mut c.0, &mut c.1, opcode, body).await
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
        got.push(f);
    }
}

fn notice_of(got: &[Frame]) -> String {
    client::notice(find(got, s2c::NOTICE)).unwrap()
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

async fn enter_arena(c: &mut Conn) {
    ask(c, c2s::TALK_NPC, &client::talk(111)).await;
    let got = ask(c, c2s::NPC_CHOOSE, &client::choose(111, 1)).await;
    assert_eq!(client::map(find(&got, s2c::MAP)).unwrap().id, 29);
}

/// Lôi Đài Quan, dòng 4 "Danh sách trận đấu": NpcClose rồi WatchList mở cửa sổ.
async fn open_list(c: &mut Conn) -> Vec<ac::MatchRow> {
    let got = ask(c, c2s::MOVE, &client::move_to(800, 544)).await;
    assert!(all(&got, s2c::NOTICE).is_empty(), "{:?}", opcodes(&got));
    let got = ask(c, c2s::TALK_NPC, &client::talk(168)).await;
    let (_, _, _, rows) = client::npc_say(find(&got, s2c::NPC_SAY)).unwrap();
    assert_eq!(rows[4].1, "Danh sách trận đấu");
    let got = ask(c, c2s::NPC_CHOOSE, &client::choose(168, 4)).await;
    assert_eq!(opcodes(&got), [s2c::NPC_CLOSE, s2c::WATCH_LIST]);
    let (open, rows) = ac::watch_list_rows(find(&got, s2c::WATCH_LIST)).unwrap();
    assert!(open);
    rows
}

/// WatchMatch đã tới, theo thứ tự.
fn changes(got: &[Frame]) -> Vec<Result<ac::MatchRow, u64>> {
    all(got, s2c::WATCH_MATCH)
        .into_iter()
        .map(|b| ac::watch_match(b).unwrap())
        .collect()
}

/// Mời và đồng ý: trả DuelStart của người mời và người được mời.
async fn duel(
    inviter: &mut Conn,
    invitee: &mut Conn,
    name: &str,
    flags: Flags,
) -> (ac::DuelStart, ac::DuelStart) {
    let got = ask(inviter, c2s::DUEL_INVITE, &ac::invite(name, flags)).await;
    assert!(all(&got, s2c::NOTICE).is_empty(), "{:?}", opcodes(&got));
    let inv = ac::invited(find(&inbox(invitee).await, s2c::DUEL_INVITED)).unwrap();
    let got_b = ask(invitee, c2s::DUEL_ANSWER, &ac::answer(inv.id, true)).await;
    let got_a = inbox(inviter).await;
    (
        ac::duel_start(find(&got_a, s2c::DUEL_START)).unwrap(),
        ac::duel_start(find(&got_b, s2c::DUEL_START)).unwrap(),
    )
}

fn catalog() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.start = Start {
        map: 1,
        x: 1183,
        y: 704,
    };
    cat.battle.turn_secs = 30;
    cat
}

#[tokio::test]
async fn spectators_over_tcp() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), catalog(), fixed_day, |s| s).await;
    let s = store.as_ref();
    let (mut a, ia) = player(s, addr, "xem1_a_tk", "XemAn", 30).await;
    let (mut b, ib) = player(s, addr, "xem1_b_tk", "XemBinh", 20).await;
    let (mut c, _) = player(s, addr, "xem1_c_tk", "XemCuong", 25).await;
    let (mut d, _) = player(s, addr, "xem1_d_tk", "XemDung", 25).await;
    let (mut e, _) = player(s, addr, "xem1_e_tk", "XemEn", 25).await;
    for p in [&mut a, &mut b, &mut c, &mut d] {
        enter_arena(p).await;
    }

    // Chưa có trận: cửa sổ trống, xem một mã lạ là trận đã hết.
    assert!(open_list(&mut c).await.is_empty());
    let got = ask(&mut c, c2s::WATCH_START, &ac::watch(99)).await;
    assert_eq!(notice_of(&got), "Trận đấu đã kết thúc");
    // Ngoài Đấu Trường không xem được.
    let got = ask(&mut e, c2s::WATCH_START, &ac::watch(1)).await;
    assert_eq!(notice_of(&got), "Chỉ xem trận được trong Đấu Trường");
    // Ngoài Đấu Trường không làm mới (đăng ký nhận WatchMatch) được.
    let got = ask(&mut e, c2s::WATCH_LIST, &ac::watch_list(false)).await;
    assert_eq!(notice_of(&got), "Chỉ xem trận được trong Đấu Trường");
    assert!(all(&got, s2c::WATCH_LIST).is_empty());

    // Trận không "Cho xem": không báo, không hiện trong danh sách, không xem được.
    let hidden = Flags {
        watch: false,
        no_skills: false,
    };
    let (h, _) = duel(&mut a, &mut b, "XemBinh", hidden).await;
    assert!(changes(&inbox(&mut c).await).is_empty());
    let got = ask(&mut c, c2s::WATCH_LIST, &ac::watch_list(false)).await;
    let (open, rows) = ac::watch_list_rows(find(&got, s2c::WATCH_LIST)).unwrap();
    assert!(!open && rows.is_empty());
    let got = ask(&mut c, c2s::WATCH_START, &ac::watch(h.id)).await;
    assert_eq!(notice_of(&got), "Trận đấu đã kết thúc");
    ask(&mut b, c2s::FLEE, &[]).await;
    inbox(&mut a).await;

    // Trận cho xem (B mời A): người mở cửa sổ nhận trận mới.
    let shown = Flags {
        watch: true,
        no_skills: true,
    };
    let (sb, sa) = duel(&mut b, &mut a, "XemAn", shown).await;
    let rows = changes(&inbox(&mut c).await);
    let row = rows[0].clone().unwrap();
    assert_eq!(
        (
            row.id,
            row.a_id,
            row.a_name.as_str(),
            row.a_level,
            row.b_id,
            row.b_level,
            row.viewers,
            row.no_skills
        ),
        (sb.id, ib, "XemBinh", 20, ia, 30, 0, true)
    );

    // C xem: ảnh chụp từ phía người mời (B), kiểu trận 9; số người xem tăng.
    let got = ask(&mut c, c2s::WATCH_START, &ac::watch(sb.id)).await;
    let wc = ac::watch_start(find(&got, s2c::WATCH_START)).unwrap();
    assert_eq!(
        (wc.id, wc.a_id, wc.b_id, wc.b_name.as_str(), wc.no_skills),
        (sb.id, ib, ia, "XemAn", true)
    );
    assert_eq!(wc.start.kind, 9);
    assert_eq!(
        (wc.start.player.clone(), wc.start.foe.clone()),
        (sb.start.player.clone(), sb.start.foe.clone())
    );
    assert_eq!(wc.start.board, sb.start.board);
    assert_eq!(wc.start.first, sb.start.first);
    assert!(wc.turn_left > 0 && wc.turn_left <= 30);
    let rows = changes(&got);
    assert_eq!(rows.last().unwrap().clone().unwrap().viewers, 1);

    // Người xem bận: không được mời, không nói chuyện NPC, không mở trận thứ hai.
    let got = ask(&mut d, c2s::DUEL_INVITE, &ac::invite("XemCuong", hidden)).await;
    assert_eq!(notice_of(&got), "XemCuong đang trong trận đấu");
    let got = ask(&mut c, c2s::TALK_NPC, &client::talk(168)).await;
    assert_eq!(notice_of(&got), "Đang trong trận");
    let got = ask(&mut c, c2s::WATCH_START, &ac::watch(sb.id)).await;
    assert_eq!(notice_of(&got), "Đang trong trận");

    // Chat trong trận tới người xem, bên nhìn từ phía người mời (B là bên 0, A là bên 1); người xem không chat được.
    ask(&mut a, c2s::BATTLE_CHAT, &ac::battle_chat("xin chào")).await;
    let said = ac::battle_chat_said(find(&inbox(&mut c).await, s2c::BATTLE_CHAT)).unwrap();
    assert_eq!(said, (ia, 1, "xin chào".to_string()));
    assert_eq!(
        ac::battle_chat_said(find(&inbox(&mut b).await, s2c::BATTLE_CHAT)),
        Some((ia, 1, "xin chào".to_string()))
    );
    ask(&mut b, c2s::BATTLE_CHAT, &ac::battle_chat("chào")).await;
    let said = ac::battle_chat_said(find(&inbox(&mut c).await, s2c::BATTLE_CHAT)).unwrap();
    assert_eq!(said, (ib, 0, "chào".to_string()));
    inbox(&mut a).await;
    let got = ask(&mut c, c2s::BATTLE_CHAT, &ac::battle_chat("cổ vũ")).await;
    assert_eq!(notice_of(&got), "Không ở trong trận");

    // A (cấp cao hơn) đi trước. Người xem nhận đúng gói của người mời.
    let mut board = sa.start.board.clone();
    let mv = best_sword_move(&board);
    let got_a = ask(&mut a, c2s::BATTLE_MOVE, &client::battle_move(&mv, 0)).await;
    let ta = client::battle_turn(find(&got_a, s2c::BATTLE_TURN)).unwrap();
    assert!(client::replay(&mut board, &ta));
    let got_b = inbox(&mut b).await;
    let got_c = inbox(&mut c).await;
    assert_eq!(
        all(&got_c, s2c::BATTLE_TURN),
        all(&got_b, s2c::BATTLE_TURN),
        "người xem nhận bản của người mời"
    );

    // D xem từ giữa trận: bàn đã đi, máu sau nước của A.
    let got = ask(&mut d, c2s::WATCH_START, &ac::watch(sb.id)).await;
    let wd = ac::watch_start(find(&got, s2c::WATCH_START)).unwrap();
    assert_eq!(wd.start.board, board);
    let tb = client::battle_turn(find(&got_b, s2c::BATTLE_TURN)).unwrap();
    assert_eq!(
        (wd.start.player.clone(), wd.start.foe.clone()),
        (tb.player, tb.foe)
    );
    assert_eq!(
        changes(&inbox(&mut c).await)
            .last()
            .unwrap()
            .clone()
            .unwrap()
            .viewers,
        2
    );

    // D thôi xem: không trả gì, số người xem giảm, D rảnh lại.
    let got = ask(&mut d, c2s::WATCH_LEAVE, &[]).await;
    assert!(got.is_empty(), "{:?}", opcodes(&got));
    assert_eq!(
        changes(&inbox(&mut c).await)
            .last()
            .unwrap()
            .clone()
            .unwrap()
            .viewers,
        1
    );
    ask(&mut d, c2s::MOVE, &client::move_to(800, 544)).await;
    let got = ask(&mut d, c2s::TALK_NPC, &client::talk(168)).await;
    assert!(all(&got, s2c::NOTICE).is_empty(), "{:?}", opcodes(&got));
    ask(&mut d, c2s::NPC_CHOOSE, &client::choose(168, 6)).await;

    // D xem lại rồi rớt mạng: bỏ khỏi trận.
    ask(&mut d, c2s::WATCH_START, &ac::watch(sb.id)).await;
    drop(d);
    let mut viewers = Vec::new();
    for _ in 0..50 {
        tokio::time::sleep(Duration::from_millis(20)).await;
        viewers.extend(
            changes(&inbox(&mut c).await)
                .into_iter()
                .map(|r| r.unwrap().viewers),
        );
        if viewers.last() == Some(&1) {
            break;
        }
    }
    assert_eq!(viewers, [2, 1]);

    // Đóng cửa sổ: thôi nhận WatchMatch (C vẫn xem).
    ask(&mut c, c2s::WATCH_LIST, &ac::watch_list(true)).await;

    // A (người được mời) rớt mạng: B (người mời) thắng; người xem nhận kết quả của người mời và rảnh lại.
    drop(a);
    let mut end = None;
    let mut got_c = Vec::new();
    for _ in 0..50 {
        tokio::time::sleep(Duration::from_millis(20)).await;
        got_c.extend(inbox(&mut c).await);
        if let Some(f) = got_c.iter().find(|f| f.opcode == s2c::BATTLE_END) {
            end = client::battle_end(&f.payload);
            break;
        }
    }
    assert_eq!(end, Some((1, 0, 0, vec![])));
    assert!(changes(&got_c).is_empty(), "cửa sổ đã đóng");
    assert!(all(&got_c, s2c::CHARACTER_INFO).is_empty());
    let got = ask(&mut c, c2s::TALK_NPC, &client::talk(168)).await;
    assert!(all(&got, s2c::NOTICE).is_empty(), "{:?}", opcodes(&got));
    ask(&mut c, c2s::NPC_CHOOSE, &client::choose(168, 6)).await;
    // Trận đã hết: không còn trong danh sách, thôi xem lúc này không sao.
    assert!(open_list(&mut c).await.is_empty());
    let got = ask(&mut c, c2s::WATCH_LEAVE, &[]).await;
    assert!(got.is_empty(), "{:?}", opcodes(&got));
    // Thắng thua chỉ của hai người đánh.
    let bc = store.player(ib).await.unwrap().unwrap().1.character;
    assert_eq!((bc.duel_wins, bc.duel_losses), (1, 1));
}

/// Người đánh đầu hàng khi có người xem đang mở cửa sổ: người xem thấy người mời thua, danh sách bỏ trận.
#[tokio::test]
async fn spectator_sees_the_inviter_lose_and_the_match_leave_the_list() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), catalog(), fixed_day, |s| s).await;
    let s = store.as_ref();
    let (mut a, _) = player(s, addr, "xem2_a_tk", "HaiAn", 30).await;
    let (mut b, _) = player(s, addr, "xem2_b_tk", "HaiBinh", 20).await;
    let (mut c, _) = player(s, addr, "xem2_c_tk", "HaiCuong", 25).await;
    for p in [&mut a, &mut b, &mut c] {
        enter_arena(p).await;
    }
    let (sa, _) = duel(
        &mut a,
        &mut b,
        "HaiBinh",
        Flags {
            watch: true,
            no_skills: false,
        },
    )
    .await;
    let rows = open_list(&mut c).await;
    assert_eq!(rows.len(), 1);
    assert_eq!(rows[0].id, sa.id);
    ask(&mut c, c2s::WATCH_START, &ac::watch(sa.id)).await;
    // Người mời (A) đầu hàng bằng Flee.
    ask(&mut a, c2s::FLEE, &[]).await;
    let got = inbox(&mut c).await;
    assert_eq!(
        client::battle_end(find(&got, s2c::BATTLE_END)),
        Some((0, 0, 0, vec![]))
    );
    // Dòng bỏ tới sau mọi dòng thêm của trận này (dòng thêm gửi dưới khoá trận, trước lúc trận hết).
    assert_eq!(changes(&got).last(), Some(&Err(sa.id)));
    tokio::time::sleep(Duration::from_millis(50)).await;
    assert!(
        changes(&inbox(&mut c).await).is_empty(),
        "không có dòng cũ tới sau dòng bỏ"
    );
    // Đầu hàng của người xem (Flee) chỉ là thôi xem.
    let got = ask(&mut c, c2s::FLEE, &[]).await;
    assert!(all(&got, s2c::BATTLE_END).is_empty(), "{:?}", opcodes(&got));
}
