//! Đấu Trường và Khiêu chiến tự do qua TCP với hai, ba nhân vật (`docs/rules/arena.md`): vào, ra bằng NPC, Luật, mời,
//! chờ mời lại, từ chối, hết hạn, trận hai người (máu đầy, ai đi trước, gói nhìn từ hai phía, hết giờ lượt, không kỹ năng,
//! không bình, chat trong trận, đầu hàng, rớt mạng), bộ đếm thắng thua; tự từ chối lúc hết hạn (đồng hồ giả); khiêu chiến có
//! phần thưởng (giữ tiền hai bên, trả người thắng trừ phí, hoàn khi server tắt giữa trận, lịch sử đồ).

mod common;

use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::arena::Flags;
use game_core::data::{Catalog, Start};
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, arena as ac, read_frame, write_frame};
use game_storage::{MemoryStore, PgStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

type Conn = (OwnedReadHalf, OwnedWriteHalf);

/// Gói vị trí, ra vào của người khác trong map: tới lúc nào tuỳ nhịp gửi của server, test không đợi chúng nên bỏ đi
/// (CI 05/12: PLAYER_MOVE của A tới B đúng lúc B trả lời lời mời).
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

/// Gói đã tới (Ping rồi đọc tới Pong).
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

fn notice_of(got: &[Frame]) -> String {
    client::notice(find(got, s2c::NOTICE)).unwrap()
}

/// Tạo nhân vật, đặt cấp, đăng nhập lại (cấp người khác thấy là cấp lúc vào game).
async fn fighter(
    store: &dyn Store,
    addr: std::net::SocketAddr,
    user: &str,
    name: &str,
    level: u16,
) -> (Conn, i64) {
    drop(new_player(addr, user, name).await);
    let id = store.character(user).await.unwrap().unwrap().id;
    // Chờ phiên cũ rời game rồi mới sửa (phiên cũ lưu chỗ đứng lúc rời).
    tokio::time::sleep(Duration::from_millis(100)).await;
    store
        .update_player(id, Box::new(move |p| p.character.level = level))
        .await
        .unwrap();
    let (mut r, mut w) = login(addr, user).await;
    enter(&mut r, &mut w).await;
    ((r, w), id)
}

/// Vệ Binh Lê Dũng (111), dòng "Vào Đấu Trường": NpcClose rồi Map của M29.
async fn enter_arena(c: &mut Conn) {
    let got = ask(c, c2s::TALK_NPC, &client::talk(111)).await;
    let (_, name, text, rows) = client::npc_say(find(&got, s2c::NPC_SAY)).unwrap();
    assert_eq!(name, "Vệ Binh Lê Dũng");
    assert_eq!(
        text,
        "Ngươi muốn về doanh trại của sứ quân hay vào Đấu Trường?"
    );
    assert_eq!(
        rows,
        [
            (0, "Vào doanh trại".to_string()),
            (1, "Vào Đấu Trường".to_string()),
            (2, "Vào Tranh Bá".to_string()),
            (3, "Đóng".to_string())
        ]
    );
    let got = ask(c, c2s::NPC_CHOOSE, &client::choose(111, 1)).await;
    assert_eq!(got[0].opcode, s2c::NPC_CLOSE);
    let map = client::map(find(&got, s2c::MAP)).unwrap();
    assert_eq!(
        (map.id, map.name.as_str(), map.x, map.y),
        (29, "Đấu Trường", 392, 544)
    );
}

fn duel_start(got: &[Frame]) -> ac::DuelStart {
    ac::duel_start(find(got, s2c::DUEL_START)).unwrap()
}

async fn flow(store: Arc<dyn Store>, addr: std::net::SocketAddr, tag: &str) {
    let (an, bn, cn) = (
        format!("DauAn{tag}"),
        format!("DauBinh{tag}"),
        format!("DauCuong{tag}"),
    );
    let (mut a, ia) = fighter(store.as_ref(), addr, &format!("dau_a_{tag}"), &an, 30).await;
    let (mut b, ib) = fighter(store.as_ref(), addr, &format!("dau_b_{tag}"), &bn, 20).await;
    let flags = Flags::default();

    // Ngoài Đấu Trường: server chặn [Đo DT3].
    let got = ask(&mut a, c2s::DUEL_INVITE, &ac::invite(&bn, flags)).await;
    assert_eq!(notice_of(&got), "Chỉ khiêu chiến được trong Đấu Trường");

    enter_arena(&mut a).await;
    let got = ask(&mut a, c2s::DUEL_INVITE, &ac::invite(&bn, flags)).await;
    assert_eq!(notice_of(&got), "Người này không còn ở Đấu Trường");
    enter_arena(&mut b).await;
    let got = ask(&mut a, c2s::DUEL_INVITE, &ac::invite(&an, flags)).await;
    assert_eq!(notice_of(&got), "Không thể khiêu chiến chính mình.");

    // Lôi Đài Quan: Luật là lời s2c/0 nguyên văn với một nút OK.
    let got = ask(&mut a, c2s::MOVE, &client::move_to(800, 544)).await;
    assert!(all(&got, s2c::NOTICE).is_empty(), "{:?}", opcodes(&got));
    let got = ask(&mut a, c2s::TALK_NPC, &client::talk(168)).await;
    let (_, _, _, rows) = client::npc_say(find(&got, s2c::NPC_SAY)).unwrap();
    assert_eq!(rows.len(), 7);
    let got = ask(&mut a, c2s::NPC_CHOOSE, &client::choose(168, 5)).await;
    let (_, _, text, rows) = client::npc_say(find(&got, s2c::NPC_SAY)).unwrap();
    assert_eq!(text, "Ngươi muốn xem luật hay phần thưởng của Đấu trường?");
    assert_eq!(rows.len(), 3);
    let got = ask(&mut a, c2s::NPC_CHOOSE, &client::choose(168, 0)).await;
    let (_, _, text, rows) = client::npc_say(find(&got, s2c::NPC_SAY)).unwrap();
    assert!(text.starts_with("Trong Đấu Trường, từ cấp 10"), "{text}");
    assert_eq!(rows, [(0, "OK".to_string())]);
    let got = ask(&mut a, c2s::NPC_CHOOSE, &client::choose(168, 0)).await;
    assert_eq!(opcodes(&got), [s2c::NPC_CLOSE]);
    ask(&mut a, c2s::TALK_NPC, &client::talk(168)).await;
    // Dòng xếp hạng (tests/arena_ranked_tcp.rs): Rời hàng chờ trả lời như nhau lúc nào cũng vậy.
    let got = ask(&mut a, c2s::NPC_CHOOSE, &client::choose(168, 1)).await;
    assert_eq!(notice_of(&got), "Đã rời hàng chờ Đấu trường");
    ask(&mut a, c2s::TALK_NPC, &client::talk(168)).await;
    let got = ask(&mut a, c2s::NPC_CHOOSE, &client::choose(168, 6)).await;
    assert_eq!(opcodes(&got), [s2c::NPC_CLOSE]);

    // Mời: người mời không nhận gì; người được mời nhận lời mời có cấp, thắng thua, cờ, 20 giây.
    let watch = Flags {
        watch: true,
        no_skills: false,
    };
    let got = ask(&mut a, c2s::DUEL_INVITE, &ac::invite(&bn, watch)).await;
    assert!(got.is_empty(), "{:?}", opcodes(&got));
    let inv = ac::invited(find(&inbox(&mut b).await, s2c::DUEL_INVITED)).unwrap();
    assert_eq!(
        (
            inv.from,
            inv.name.as_str(),
            inv.level,
            inv.wins,
            inv.losses,
            inv.flags,
            inv.secs
        ),
        (ia, an.as_str(), 30, 0, 0, watch, 20)
    );
    // Mời lại trong 30 giây [Đo DT3].
    let got = ask(&mut a, c2s::DUEL_INVITE, &ac::invite(&bn, watch)).await;
    assert!(
        notice_of(&got).starts_with("Vui lòng chờ "),
        "{}",
        notice_of(&got)
    );
    assert!(notice_of(&got).ends_with(" giây để mời lại người này"));
    // Từ chối: người mời nhận tên người từ chối; trả lời lần nữa là hết hạn.
    let got = ask(&mut b, c2s::DUEL_ANSWER, &ac::answer(inv.id, false)).await;
    assert!(got.is_empty(), "{:?}", opcodes(&got));
    let got = inbox(&mut a).await;
    assert_eq!(ac::refused(find(&got, s2c::DUEL_REFUSED)), Some(bn.clone()));
    let got = ask(&mut b, c2s::DUEL_ANSWER, &ac::answer(inv.id, true)).await;
    assert_eq!(notice_of(&got), "Lời mời giao chiến đã hết hạn");

    // Chiều ngược lại không phải chờ. B (cấp 20) mời A (cấp 30), "Cho xem" và "Không dùng kỹ năng".
    let both = Flags {
        watch: true,
        no_skills: true,
    };
    ask(&mut b, c2s::DUEL_INVITE, &ac::invite(&an, both)).await;
    let inv = ac::invited(find(&inbox(&mut a).await, s2c::DUEL_INVITED)).unwrap();
    let got_a = ask(&mut a, c2s::DUEL_ANSWER, &ac::answer(inv.id, true)).await;
    let got_b = inbox(&mut b).await;
    let (sa, sb) = (duel_start(&got_a), duel_start(&got_b));
    assert_eq!((sa.foe_id, sa.foe_name.as_str()), (ib, bn.as_str()));
    assert_eq!((sb.foe_id, sb.foe_name.as_str()), (ia, an.as_str()));
    assert_eq!(sa.id, sb.id);
    assert_eq!(sa.flags, both);
    // Máu đầy, mình là bên 0; `first.duel = level` (`catalog`): cấp cao hơn (A) đi trước: A thấy 0, B thấy 1.
    for s in [&sa, &sb] {
        assert_eq!(s.start.player.hp, s.start.player.max_hp);
        assert_eq!(s.start.foe.hp, s.start.foe.max_hp);
        assert_eq!((s.start.spawn, s.start.mob, s.start.kind), (0, 0, 0));
    }
    assert_eq!((sa.start.first, sb.start.first), (0, 1));
    assert_eq!(sa.start.player, sb.start.foe);
    assert_eq!(sa.start.board, sb.start.board);
    assert_eq!((sa.start.name.as_str(), sb.start.level), (bn.as_str(), 30));
    // Báo khắp nơi: dòng của game gốc, người mời trước.
    let chat = client::chat_message(find(&got_b, s2c::CHAT)).unwrap();
    assert_eq!(
        chat.3,
        format!("[Đấu trường] {bn} (Lv.20) đang thi đấu với {an} (Lv.30)")
    );

    // Trong trận: không kỹ năng, không bình, không nói chuyện NPC, không mời ai.
    let got = ask(&mut a, c2s::BATTLE_SKILL, &client::battle_skill(1, 0)).await;
    assert_eq!(notice_of(&got), "Trận này không dùng kỹ năng");
    let got = ask(&mut a, c2s::USE_ITEM, &client::battle_use_item(0, 0)).await;
    assert_eq!(notice_of(&got), "Không dùng bình trong trận khiêu chiến");
    let got = ask(&mut a, c2s::TALK_NPC, &client::talk(168)).await;
    assert_eq!(notice_of(&got), "Đang trong trận");

    // Chat trong trận (docs/rules/arena.md#chat-trong-trận): đối thủ nhận chữ đã làm sạch ở bên 1 của mình, người nói
    // không nhận lại; trống hay quá nhanh thì người nói nhận BattleChat mã 0 với lời từ chối (không phải Notice, để client
    // không nhầm với lời từ chối nước đi).
    let got = ask(&mut b, c2s::BATTLE_CHAT, &ac::battle_chat("  chào   bạn ")).await;
    assert!(got.is_empty(), "{:?}", opcodes(&got));
    let said = ac::battle_chat_said(find(&inbox(&mut a).await, s2c::BATTLE_CHAT)).unwrap();
    assert_eq!(said, (ib, 1, "chào bạn".to_string()));
    let got = ask(&mut a, c2s::BATTLE_CHAT, &ac::battle_chat("ok")).await;
    assert!(got.is_empty(), "{:?}", opcodes(&got));
    let said = ac::battle_chat_said(find(&inbox(&mut b).await, s2c::BATTLE_CHAT)).unwrap();
    assert_eq!(said, (ia, 1, "ok".to_string()));
    let got = ask(&mut a, c2s::BATTLE_CHAT, &ac::battle_chat("   ")).await;
    assert_eq!(
        ac::battle_chat_said(find(&got, s2c::BATTLE_CHAT)),
        Some((0, 0, "Chưa nhập nội dung chat.".to_string()))
    );
    assert!(all(&got, s2c::NOTICE).is_empty(), "{:?}", opcodes(&got));
    for _ in 0..2 {
        ask(&mut b, c2s::BATTLE_CHAT, &ac::battle_chat("nhanh")).await;
    }
    let got = ask(&mut b, c2s::BATTLE_CHAT, &ac::battle_chat("nhanh")).await;
    assert_eq!(
        ac::battle_chat_said(find(&got, s2c::BATTLE_CHAT)),
        Some((0, 0, "Bạn chat quá nhanh".to_string()))
    );
    assert!(all(&got, s2c::NOTICE).is_empty(), "{:?}", opcodes(&got));
    let got = inbox(&mut a).await;
    assert_eq!(all(&got, s2c::BATTLE_CHAT).len(), 2);

    // Hết giờ lượt (turn_secs = 2 trong test): chỉ mất lượt, cả hai nhận BattleSkip theo phía mình.
    tokio::time::sleep(Duration::from_millis(2300)).await;
    let skip_a = client::battle_skip(find(&inbox(&mut a).await, s2c::BATTLE_SKIP)).unwrap();
    let skip_b = client::battle_skip(find(&inbox(&mut b).await, s2c::BATTLE_SKIP)).unwrap();
    assert_eq!((skip_a, skip_b), ((0, 1), (1, 1)));

    // Tới lượt B: nước của A bị từ chối, nước cũ (seq 0) của B bị bỏ, nước đúng tới cả hai.
    let mut board = sb.start.board.clone();
    let mv = best_sword_move(&board);
    let got = ask(&mut a, c2s::BATTLE_MOVE, &client::battle_move(&mv, 1)).await;
    assert_eq!(notice_of(&got), "Chưa tới lượt");
    let got = ask(&mut b, c2s::BATTLE_MOVE, &client::battle_move(&mv, 0)).await;
    assert!(got.is_empty(), "{:?}", opcodes(&got));
    let got_b = ask(&mut b, c2s::BATTLE_MOVE, &client::battle_move(&mv, 1)).await;
    let tb = client::battle_turn(find(&got_b, s2c::BATTLE_TURN)).unwrap();
    let ta = client::battle_turn(find(&inbox(&mut a).await, s2c::BATTLE_TURN)).unwrap();
    assert_eq!((tb.side, ta.side), (0, 1));
    assert_eq!((tb.seq, ta.seq), (2, 2));
    assert_eq!(tb.damage, ta.damage);
    assert_eq!(tb.player, ta.foe);
    assert!(client::replay(&mut board, &tb));
    assert_eq!(board.crc32(), ta.crc);

    // Đầu hàng (Flee): người đầu hàng nhận kết quả 2, người kia thắng; 0 EXP, 0 Xu; CharacterInfo cho cả hai.
    let got_b = ask(&mut b, c2s::FLEE, &[]).await;
    assert_eq!(
        client::battle_end(find(&got_b, s2c::BATTLE_END)),
        Some((2, 0, 0, vec![]))
    );
    assert!(!all(&got_b, s2c::CHARACTER_INFO).is_empty());
    let got_a = inbox(&mut a).await;
    assert_eq!(
        client::battle_end(find(&got_a, s2c::BATTLE_END)),
        Some((1, 0, 0, vec![]))
    );
    assert!(!all(&got_a, s2c::CHARACTER_INFO).is_empty());
    // Trận với người không cộng điểm thanh vàng, kể cả cho người thắng (docs/rules/gold-bar.md).
    for got in [&got_a, &got_b] {
        assert_eq!(client::battle_end_gold(find(got, s2c::BATTLE_END)), Some(0));
        let info = client::character_info(all(got, s2c::CHARACTER_INFO).last().unwrap()).unwrap();
        assert_eq!(info.character.gold_bar, 0);
    }
    // Hết trận: nói chuyện NPC lại được.
    let got = ask(&mut a, c2s::TALK_NPC, &client::talk(168)).await;
    assert!(all(&got, s2c::NOTICE).is_empty(), "{:?}", opcodes(&got));
    // Ngoài trận khiêu chiến không có chat trận.
    let got = ask(&mut a, c2s::BATTLE_CHAT, &ac::battle_chat("hết rồi")).await;
    assert_eq!(notice_of(&got), "Không ở trong trận");

    // Người thứ ba: thấp cấp thì không mời được; đủ cấp thì đánh, rớt mạng là thua.
    let (mut c, ic) = fighter(store.as_ref(), addr, &format!("dau_c_{tag}"), &cn, 9).await;
    enter_arena(&mut c).await;
    let got = ask(&mut a, c2s::DUEL_INVITE, &ac::invite(&cn, flags)).await;
    assert_eq!(notice_of(&got), "Người chơi này chưa đạt cấp 10");
    let got = ask(&mut c, c2s::DUEL_INVITE, &ac::invite(&an, flags)).await;
    assert_eq!(notice_of(&got), "Cần đạt cấp 10 để khiêu chiến");
    drop(c);
    tokio::time::sleep(Duration::from_millis(100)).await;
    store
        .update_player(ic, Box::new(|p| p.character.level = 30))
        .await
        .unwrap();
    let mut c = login(addr, &format!("dau_c_{tag}")).await;
    enter(&mut c.0, &mut c.1).await;
    ask(&mut a, c2s::DUEL_INVITE, &ac::invite(&cn, flags)).await;
    let inv = ac::invited(find(&inbox(&mut c).await, s2c::DUEL_INVITED)).unwrap();
    // Lời mời ghi trận A đã thắng.
    assert_eq!((inv.wins, inv.losses), (1, 0));
    // B đang rảnh, nhưng A đang chờ trả lời: B vẫn mời A được (lời mời không giữ chỗ).
    let got = ask(&mut c, c2s::DUEL_ANSWER, &ac::answer(inv.id, true)).await;
    duel_start(&got);
    duel_start(&inbox(&mut a).await);
    // B mời người đang trong trận: báo bận.
    let got = ask(&mut b, c2s::DUEL_INVITE, &ac::invite(&cn, flags)).await;
    assert_eq!(notice_of(&got), format!("{cn} đang trong trận đấu"));
    drop(c);
    let mut end = None;
    for _ in 0..50 {
        tokio::time::sleep(Duration::from_millis(20)).await;
        let got = inbox(&mut a).await;
        if let Some(f) = got.iter().find(|f| f.opcode == s2c::BATTLE_END) {
            end = client::battle_end(&f.payload);
            break;
        }
    }
    assert_eq!(end, Some((1, 0, 0, vec![])));

    // Bộ đếm thắng thua lưu trong nhân vật.
    for (id, want) in [(ia, (2, 0)), (ib, (0, 1)), (ic, (0, 1))] {
        let c = store.player(id).await.unwrap().unwrap().1.character;
        assert_eq!((c.duel_wins, c.duel_losses), want, "{}", c.name);
    }

    // Người Dẫn Đường: về M1.
    ask(&mut a, c2s::MOVE, &client::move_to(496, 544)).await;
    ask(&mut a, c2s::TALK_NPC, &client::talk(170)).await;
    let got = ask(&mut a, c2s::NPC_CHOOSE, &client::choose(170, 0)).await;
    let map = client::map(find(&got, s2c::MAP)).unwrap();
    assert_eq!((map.id, map.x), (1, 1183));
}

fn catalog() -> Catalog {
    let mut cat = Catalog::measured();
    cat.start = Start {
        map: 1,
        x: 1183,
        y: 704,
    };
    cat.battle.turn_secs = 2;
    // Khiêu chiến theo cấp để biết chắc ai đi trước; bốc theo Thân Pháp kiểm ở `core::arena::tests`.
    cat.arena.first.duel = game_core::arena::FirstBy::Level;
    cat
}

#[tokio::test]
async fn arena_duels_over_tcp() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), catalog(), fixed_day, |s| s).await;
    flow(store, addr, "mem").await;
}

#[tokio::test]
async fn arena_duels_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let store = Arc::new(PgStore::connect(&url).await.unwrap());
    let pg: Arc<dyn Store> = store.clone();
    let ms = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis();
    let tag = format!("{}", ms % 100_000);
    let addr = start(pg.clone(), catalog(), fixed_day, |s| s).await;
    flow(pg, addr, &tag).await;
    let users: Vec<String> = ["a", "b", "c"]
        .iter()
        .map(|x| format!("dau_{x}_{tag}"))
        .collect();
    sqlx::query("DELETE FROM accounts WHERE username = ANY($1)")
        .bind(&users)
        .execute(store.pool())
        .await
        .unwrap();
}

const T: u64 = 1_796_180_400_000;
static CLOCK: AtomicU64 = AtomicU64::new(T);

fn clock() -> u64 {
    CLOCK.load(Ordering::SeqCst)
}

/// Hết 20 giây client người được mời tự gửi từ chối, đếm từ lúc gói mời tới nên tới server sau 20 giây một chút: người mời
/// vẫn nhận DuelRefused như bấm Từ chối, người từ chối không nhận gì [Đo DT3]. Đồng ý quá 20 giây thì hết hạn.
#[tokio::test]
async fn arena_auto_refusal_at_expiry_over_tcp() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), catalog(), fixed_day, |s| s.with_clock(clock)).await;
    let (an, bn) = ("HanAn", "HanBinh");
    let (mut a, _) = fighter(store.as_ref(), addr, "hethan_a", an, 30).await;
    let (mut b, _) = fighter(store.as_ref(), addr, "hethan_b", bn, 20).await;
    enter_arena(&mut a).await;
    enter_arena(&mut b).await;
    let flags = Flags::default();

    ask(&mut a, c2s::DUEL_INVITE, &ac::invite(bn, flags)).await;
    let inv = ac::invited(find(&inbox(&mut b).await, s2c::DUEL_INVITED)).unwrap();
    CLOCK.fetch_add(21_000, Ordering::SeqCst);
    let got = ask(&mut b, c2s::DUEL_ANSWER, &ac::answer(inv.id, false)).await;
    assert!(got.is_empty(), "{:?}", opcodes(&got));
    let got = inbox(&mut a).await;
    assert_eq!(
        ac::refused(find(&got, s2c::DUEL_REFUSED)),
        Some(bn.to_string())
    );

    ask(&mut b, c2s::DUEL_INVITE, &ac::invite(an, flags)).await;
    let inv = ac::invited(find(&inbox(&mut a).await, s2c::DUEL_INVITED)).unwrap();
    CLOCK.fetch_add(20_000, Ordering::SeqCst);
    let got = ask(&mut a, c2s::DUEL_ANSWER, &ac::answer(inv.id, true)).await;
    assert_eq!(notice_of(&got), "Lời mời giao chiến đã hết hạn");
    let got = inbox(&mut b).await;
    assert!(
        all(&got, s2c::DUEL_START).is_empty() && all(&got, s2c::DUEL_REFUSED).is_empty(),
        "{:?}",
        opcodes(&got)
    );
}

/// A mời B với phần thưởng, B đồng ý, cả hai vào trận. Trả lời mời B nhận.
async fn prize_duel(
    a: &mut Conn,
    b: &mut Conn,
    bn: &str,
    currency: u8,
    stake: u64,
) -> (u8, u64, u64, u8) {
    let body = ac::invite_prize(bn, Flags::default(), currency, stake);
    let got = ask(a, c2s::DUEL_INVITE, &body).await;
    assert!(got.is_empty(), "{:?}", opcodes(&got));
    let got = inbox(b).await;
    assert!(all(&got, s2c::DUEL_INVITED).is_empty());
    let (inv, prize) = ac::prize_invited(find(&got, s2c::DUEL_PRIZE_INVITED)).unwrap();
    let got = ask(b, c2s::DUEL_ANSWER, &ac::answer(inv.id, true)).await;
    duel_start(&got);
    duel_start(&inbox(a).await);
    prize
}

/// (Xu, Kim) đang có của nhân vật.
async fn purse(store: &dyn Store, id: i64) -> (u64, u64) {
    let c = store.player(id).await.unwrap().unwrap().1.character;
    (c.xu, c.kim)
}

/// Lịch sử nguồn `duel` của nhân vật, cũ trước: (mã món, số lượng, còn lại). Ghi ở nền nên chờ đủ `n` dòng.
async fn duel_log(store: &dyn Store, id: i64, n: usize) -> Vec<(u32, i64, i64)> {
    for _ in 0..100 {
        let page = store.item_log(id, Some("duel"), None, 50, 0).await.unwrap();
        if page.rows.len() >= n {
            let row = |r: &game_storage::ItemRow| (r.item_id, r.qty, r.balance_after);
            return page.rows.iter().rev().map(row).collect();
        }
        tokio::time::sleep(Duration::from_millis(50)).await;
    }
    panic!("thiếu dòng lịch sử duel của {id}");
}

async fn prize_flow(store: Arc<dyn Store>, tag: &str) {
    let mut cat = catalog();
    cat.battle.turn_secs = 60;
    cat.arena.cooldown_secs = 0;
    let off = start(store.clone(), cat.clone(), fixed_day, |s| s).await;
    let (an, bn) = (format!("ThuongAn{tag}"), format!("ThuongBi{tag}"));
    let (ua, ub) = (format!("thuong_a_{tag}"), format!("thuong_b_{tag}"));
    let (mut a, ia) = fighter(store.as_ref(), off, &ua, &an, 30).await;
    let (mut b, ib) = fighter(store.as_ref(), off, &ub, &bn, 20).await;
    let flags = Flags::default();

    // Đang tắt (mặc định): vào game không có gói luật, gói mời có phần thưởng bị từ chối, mời thường vẫn được.
    enter_arena(&mut a).await;
    enter_arena(&mut b).await;
    let wanted = ac::invite_prize(&bn, flags, 0, 1_000);
    let got = ask(&mut a, c2s::DUEL_INVITE, &wanted).await;
    assert_eq!(notice_of(&got), "Phần thưởng khiêu chiến đang tắt");
    assert!(inbox(&mut b).await.is_empty());
    drop((a, b));
    tokio::time::sleep(Duration::from_millis(100)).await;

    cat.arena.prize.enabled = true;
    cat.arena.prize.per_day = 4;
    let addr = start(store.clone(), cat.clone(), fixed_day, |s| s).await;
    for id in [ia, ib] {
        store
            .update_player(
                id,
                Box::new(|p| (p.character.xu, p.character.kim) = (5_000, 50)),
            )
            .await
            .unwrap();
    }
    let mut a = login(addr, &ua).await;
    let info = enter_frames(&mut a).await;
    assert_eq!(
        ac::prize_rules(find(&info, s2c::DUEL_PRIZE_RULES)),
        Some((3, 10, [1_000, 1_000_000, 10, 1_000], 4))
    );
    let mut b = login(addr, &ub).await;
    enter_frames(&mut b).await;

    // Số ngoài khoảng, không đủ tiền, loại tiền lạ: người mời nhận lý do, không ai nhận lời mời.
    for (currency, stake, why) in [
        (0, 999, "Phần thưởng mỗi bên góp từ 1.000 tới 1.000.000 Xu"),
        (2, 9, "Phần thưởng mỗi bên góp từ 10 tới 1.000 Kim"),
        (1, 1_000, "Phần thưởng khiêu chiến đang tắt"),
        (9, 1_000, "Phần thưởng khiêu chiến đang tắt"),
        (0, 5_001, "Không đủ Xu để thực hiện"),
    ] {
        let body = ac::invite_prize(&bn, flags, currency, stake);
        let got = ask(&mut a, c2s::DUEL_INVITE, &body).await;
        assert_eq!(notice_of(&got), why, "{currency} {stake}");
    }
    assert!(inbox(&mut b).await.is_empty());

    // Xu: trừ cả hai lúc vào trận; người đầu hàng thua, người thắng nhận tổng trừ 10%.
    let prize = prize_duel(&mut a, &mut b, &bn, 0, 1_500).await;
    assert_eq!(prize, (0, 1_500, 2_700, 10));
    assert_eq!(purse(store.as_ref(), ia).await, (3_500, 50));
    assert_eq!(purse(store.as_ref(), ib).await, (3_500, 50));
    let got = ask(&mut b, c2s::FLEE, &[]).await;
    assert_eq!(notice_of(&got), "Bạn thua, mất 1.500 Xu đã góp");
    let got = inbox(&mut a).await;
    assert_eq!(notice_of(&got), "Bạn thắng, nhận 2.700 Xu (đã trừ phí 10%)");
    // CharacterInfo cuối mang số dư mới.
    let info = client::character_info(all(&got, s2c::CHARACTER_INFO).last().unwrap()).unwrap();
    assert_eq!(info.character.xu, 6_200);
    assert_eq!(purse(store.as_ref(), ia).await, (6_200, 50));
    assert_eq!(purse(store.as_ref(), ib).await, (3_500, 50));

    // Kim: rớt mạng giữa trận là thua.
    let prize = prize_duel(&mut a, &mut b, &bn, 2, 25).await;
    assert_eq!(prize, (2, 25, 45, 10));
    drop(b);
    let mut told = Vec::new();
    for _ in 0..100 {
        told = inbox(&mut a).await;
        if !all(&told, s2c::NOTICE).is_empty() {
            break;
        }
        tokio::time::sleep(Duration::from_millis(20)).await;
    }
    assert_eq!(notice_of(&told), "Bạn thắng, nhận 45 Kim (đã trừ phí 10%)");
    assert_eq!(purse(store.as_ref(), ia).await, (6_200, 70));
    assert_eq!(purse(store.as_ref(), ib).await, (3_500, 25));

    // Người đồng ý không đủ tiền: người mời nhận DuelRefused, không ai mất gì.
    tokio::time::sleep(Duration::from_millis(100)).await;
    let mut b = login(addr, &ub).await;
    enter_frames(&mut b).await;
    ask(
        &mut a,
        c2s::DUEL_INVITE,
        &ac::invite_prize(&bn, flags, 0, 6_000),
    )
    .await;
    let got = inbox(&mut b).await;
    let (inv, _) = ac::prize_invited(find(&got, s2c::DUEL_PRIZE_INVITED)).unwrap();
    let got = ask(&mut b, c2s::DUEL_ANSWER, &ac::answer(inv.id, true)).await;
    assert_eq!(notice_of(&got), "Không đủ Xu để thực hiện");
    let got = inbox(&mut a).await;
    assert_eq!(ac::refused(find(&got, s2c::DUEL_REFUSED)), Some(bn.clone()));
    assert_eq!(purse(store.as_ref(), ia).await, (6_200, 70));

    // Người mời khoá đồ sau khi mời: lời mời không thành, tiền của họ còn nguyên.
    let op = game_server::client::pin_lock::op;
    ask(&mut a, c2s::PIN_LOCK, &op(3, &["2580"])).await;
    ask(
        &mut a,
        c2s::DUEL_INVITE,
        &ac::invite_prize(&bn, flags, 0, 1_000),
    )
    .await;
    let got = inbox(&mut b).await;
    let (inv, _) = ac::prize_invited(find(&got, s2c::DUEL_PRIZE_INVITED)).unwrap();
    ask(&mut a, c2s::PIN_LOCK, &op(2, &[])).await;
    let got = ask(&mut b, c2s::DUEL_ANSWER, &ac::answer(inv.id, true)).await;
    assert_eq!(
        notice_of(&got),
        format!("Đồ của {an} đang khoá nên không góp được phần thưởng")
    );
    let got = inbox(&mut a).await;
    assert_eq!(ac::refused(find(&got, s2c::DUEL_REFUSED)), Some(bn.clone()));
    assert_eq!(purse(store.as_ref(), ia).await, (6_200, 70));
    ask(&mut a, c2s::PIN_LOCK, &op(5, &["2580"])).await;

    // Ví người thắng đầy lúc trận hết: phần thưởng vào Hòm thư.
    prize_duel(&mut a, &mut b, &bn, 0, 1_000).await;
    store
        .update_player(ia, Box::new(|p| p.character.xu = game_core::data::XU_MAX))
        .await
        .unwrap();
    ask(&mut b, c2s::FLEE, &[]).await;
    let got = inbox(&mut a).await;
    assert_eq!(
        notice_of(&got),
        "Bạn thắng 1.800 Xu (đã trừ phí 10%), ví đầy nên phần thưởng gửi vào Hòm thư"
    );
    let mails = store.mails(ia, 50).await.unwrap();
    let m = mails
        .iter()
        .find(|m| m.title == "Phần thưởng khiêu chiến")
        .unwrap();
    assert_eq!((m.xu, m.kim), (1_800, 0));

    // Lịch sử: mỗi lần trừ, cộng đúng một dòng nguồn `duel`, kể cả sau các lệnh kế tiếp của hai người.
    ask(&mut a, c2s::TALK_NPC, &client::talk(168)).await;
    ask(&mut b, c2s::TALK_NPC, &client::talk(168)).await;
    let (xu, kim) = (
        game_core::wallet::Currency::Xu.item_id(),
        game_core::wallet::Currency::Kim.item_id(),
    );
    assert_eq!(
        duel_log(store.as_ref(), ia, 5).await,
        [
            (xu, -1_500, 3_500),
            (xu, 2_700, 6_200),
            (kim, -25, 25),
            (kim, 45, 70),
            (xu, -1_000, 5_200),
        ]
    );
    assert_eq!(
        duel_log(store.as_ref(), ib, 3).await,
        [(xu, -1_500, 3_500), (kim, -25, 25), (xu, -1_000, 2_500)]
    );

    // Server tắt giữa trận (trận thứ 4 trong ngày): dòng còn mở, lần khởi động sau hoàn cả hai bằng thư.
    store
        .update_player(ia, Box::new(|p| p.character.xu = 5_000))
        .await
        .unwrap();
    let prize = cat
        .arena
        .prize
        .prize(Some(game_core::wallet::Currency::Xu), 2_000)
        .unwrap();
    let now = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis() as u64;
    let today = game_core::welfare::day_start(now);
    let opened = store
        .duel_prize_open(ia, ib, prize, 4, today, now - 1)
        .await
        .unwrap();
    assert_eq!(opened.unwrap().balances, [3_000, 500]);
    // Hết lượt trong ngày.
    let over = store.duel_prize_open(ia, ib, prize, 4, today, now).await;
    assert!(over.unwrap().is_err());
    let body = ac::invite_prize(&bn, flags, 0, 1_000);
    let got = ask(&mut a, c2s::DUEL_INVITE, &body).await;
    assert_eq!(
        notice_of(&got),
        "Hôm nay bạn đã đánh đủ 4 trận có phần thưởng"
    );
    drop((a, b));
    start(store.clone(), cat, fixed_day, |s| s).await;
    for id in [ia, ib] {
        let mut back = None;
        for _ in 0..100 {
            let mails = store.mails(id, 50).await.unwrap();
            back = mails.iter().map(|m| m.xu).find(|&xu| xu == 2_000);
            if back.is_some() {
                break;
            }
            tokio::time::sleep(Duration::from_millis(50)).await;
        }
        assert_eq!(back, Some(2_000));
    }
    assert!(store.duel_prizes_open(now + 1).await.unwrap().is_empty());
    // Trận đã hoàn không tính vào lượt trong ngày.
    assert_eq!(store.duel_prizes_since(ia, today).await.unwrap(), 3);
}

/// Vào game, giữ mọi gói lúc vào.
async fn enter_frames(c: &mut Conn) -> Vec<Frame> {
    exchange(&mut c.0, &mut c.1, c2s::ENTER_GAME, &[]).await
}

#[tokio::test]
async fn arena_prize_duels_over_tcp() {
    prize_flow(Arc::new(MemoryStore::default()), "mem").await;
}

#[tokio::test]
async fn arena_prize_duels_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let store = Arc::new(PgStore::connect(&url).await.unwrap());
    let ms = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis();
    let tag = format!("{}", ms % 100_000);
    prize_flow(store.clone(), &tag).await;
    sqlx::query("DELETE FROM accounts WHERE username = ANY($1)")
        .bind(["a", "b"].map(|x| format!("thuong_{x}_{tag}")).to_vec())
        .execute(store.pool())
        .await
        .unwrap();
}
