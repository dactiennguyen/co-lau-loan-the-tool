//! Gói Refused qua TCP (`docs/rules/protocol.md#từ-chối-một-yêu-cầu`): client nhận Refused (opcode của gói bị từ chối)
//! ngay sau Notice; gói được làm thì không có Refused. Mọi bản game còn vào được (từ `MIN_PROTOCOL_VERSION`) đều hiểu
//! Refused; bản chào bằng số cũ bị từ chối ngay ở Hello. Thế giới thật, M1: nhân vật mới ở (90, 672), xa Pháp sư; Gà Điên
//! spawn 2 đi trên hàng 672.

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::Catalog;
use game_core::layout::Layouts;
use game_core::match3::Move;
use game_core::movement::{self, state};
use game_protocol::{c2s, s2c, Frame, PROTOCOL_VERSION, REFUSED_PROTOCOL};
use game_server::client;
use game_server::client::craft as cc;
use game_storage::MemoryStore;
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

const HEN: u32 = 2;
const FLOOR: u16 = 672;
/// Bản game trước khi có Refused.
const OLD: u16 = REFUSED_PROTOCOL - 1;

/// Như `common::new_player` nhưng chào bằng số giao thức `version`.
async fn player(
    addr: std::net::SocketAddr,
    user: &str,
    name: &str,
    version: u16,
) -> (OwnedReadHalf, OwnedWriteHalf) {
    let (mut r, mut w) = connect(addr).await;
    let f = call(&mut r, &mut w, c2s::HELLO, &client::hello_as(version)).await;
    assert_eq!(f.opcode, s2c::WELCOME);
    let reg = client::register(&form(user));
    let f = call(&mut r, &mut w, c2s::REGISTER, &reg).await;
    assert!(matches!(client::result(&f.payload), Some(Ok(_))));
    let create = client::create(name, [0; 6]);
    call(&mut r, &mut w, c2s::CREATE_CHARACTER, &create).await;
    enter(&mut r, &mut w).await;
    (r, w)
}

async fn walk(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf, from: u16, to: u16) {
    let m1 = Layouts::builtin();
    let m1 = m1.get(1).unwrap();
    let mut x = from;
    while x != to {
        x = (x + 20).min(to);
        assert_eq!(movement::drop_to_ground(m1, x, FLOOR), FLOOR);
        let got = exchange(r, w, c2s::MOVE, &client::move_as(x, FLOOR, state::RUN, 1)).await;
        assert!(!got.iter().any(|f| f.opcode == s2c::POSITION));
    }
    exchange(r, w, c2s::MOVE, &client::move_as(x, FLOOR, state::STAND, 1)).await;
}

/// Các gói của một lời từ chối `request` với câu `text`: Notice, rồi Refused mang opcode của gói bị từ chối nếu client
/// hiểu gói đó.
fn assert_refused(got: &[Frame], version: u16, request: u16, text: &str) {
    let what = format!("giao thức {version}, gói {request}: {:?}", opcodes(got));
    assert_eq!(got[0].opcode, s2c::NOTICE, "{what}");
    assert_eq!(client::notice(&got[0].payload).as_deref(), Some(text));
    if version < REFUSED_PROTOCOL {
        assert_eq!(opcodes(got), [s2c::NOTICE], "{what}");
        return;
    }
    assert_eq!(opcodes(got), [s2c::NOTICE, s2c::REFUSED], "{what}");
    assert_eq!(
        client::request_refused(&got[1].payload),
        Some(request),
        "{what}"
    );
}

fn has_refused(got: &[Frame]) -> bool {
    got.iter().any(|f| f.opcode == s2c::REFUSED)
}

async fn refusals(version: u16) {
    let store = Arc::new(MemoryStore::default());
    let mut cat = Catalog::measured();
    // Không có chấm đỏ Phúc lợi, mốc Lật hình sau EnterGame: test đọc đúng từng gói.
    cat.welfare = Default::default();
    cat.lucky_flip.milestones.clear();
    let addr = start(store, cat, fixed_day, |s| s).await;
    let user = format!("tu_choi_{version}");
    let (mut r, mut w) = player(addr, &user, &format!("TuChoi{version}"), version).await;
    let (r, w) = (&mut r, &mut w);

    // Pháp sư: Bắt đầu nâng cấp khi đứng xa (luật từ chối trong `act`).
    let go = client::smith_upgrade(true, false, 0, None, &[(1, 1)]);
    let got = exchange(r, w, c2s::SMITH_UPGRADE, &go).await;
    assert_refused(&got, version, c2s::SMITH_UPGRADE, "Hãy lại gần Pháp sư");
    // Hỏi giá có gói trả lời riêng (SmithQuote mang lời): không phải từ chối.
    let ask = client::smith_upgrade(false, false, 0, None, &[(1, 1)]);
    let got = exchange(r, w, c2s::SMITH_UPGRADE, &ask).await;
    assert_eq!(opcodes(&got), [s2c::SMITH_QUOTE]);

    // Chế tạo khi đứng xa.
    let got = exchange(r, w, c2s::CRAFT, &cc::craft(1, 1)).await;
    assert_refused(&got, version, c2s::CRAFT, "Hãy lại gần Pháp sư");

    // Trận: thách đấu khi đứng xa quái, đi nước khi không ở trong trận (handler tự từ chối).
    let got = exchange(r, w, c2s::CHALLENGE, &client::challenge(HEN)).await;
    let far = "Hãy lại gần Gà Điên để thách đấu";
    assert_refused(&got, version, c2s::CHALLENGE, far);
    let swap = client::battle_move(&Move::new(0, 0, 0, 1), 0);
    let got = exchange(r, w, c2s::BATTLE_MOVE, &swap).await;
    assert_refused(&got, version, c2s::BATTLE_MOVE, "Không ở trong trận");

    // Thách đấu được: BattleStart, không có Refused.
    walk(r, w, 90, 640).await;
    let got = exchange(r, w, c2s::CHALLENGE, &client::challenge(HEN)).await;
    assert!(!has_refused(&got), "{:?}", opcodes(&got));
    let mut board = client::battle_start(find(&got, s2c::BATTLE_START))
        .unwrap()
        .board;

    // Trong trận: `router` chặn gói Pháp sư.
    let got = exchange(r, w, c2s::SMITH_UPGRADE, &go).await;
    assert_refused(&got, version, c2s::SMITH_UPGRADE, "Đang trong trận");
    // Gói có gói trả lời riêng (SpendClaim → SpendInfo) không báo Refused dù bị chặn.
    let got = exchange(r, w, c2s::SPEND_CLAIM, &0u32.to_be_bytes()).await;
    assert_eq!(opcodes(&got), [s2c::NOTICE]);

    // Nước sai luật: Notice rồi Refused; nước đúng luật: BattleTurn, không có Refused.
    let bad = client::battle_move(&Move::new(0, 0, 7, 7), 0);
    let got = exchange(r, w, c2s::BATTLE_MOVE, &bad).await;
    assert_refused(&got, version, c2s::BATTLE_MOVE, "Nước đi không hợp lệ");
    let good = client::battle_move(&best_sword_move(&board), 0);
    let got = exchange(r, w, c2s::BATTLE_MOVE, &good).await;
    assert_eq!(got[0].opcode, s2c::BATTLE_TURN, "{:?}", opcodes(&got));
    assert!(!has_refused(&got), "{:?}", opcodes(&got));
    replay_all(&mut board, &got);
    // Hết trận (gồm cả lượt quái, phần thưởng): không gói nào là lời từ chối của nước đã có kết quả.
    if !got.iter().any(|f| f.opcode == s2c::BATTLE_END) {
        let got = fight_on(r, w, board, seq_after(&got, 0)).await;
        assert!(!has_refused(&got), "{:?}", opcodes(&got));
    }
}

#[tokio::test]
async fn a_refused_request_gets_notice_then_refused() {
    refusals(PROTOCOL_VERSION).await;
}

/// Bản game chào bằng số nhỏ hơn `MIN_PROTOCOL_VERSION`, hay bằng một số trước khi đặt lại về 1 (giao thức 20, 21 của các
/// bản thử), không vào được.
#[tokio::test]
async fn an_older_client_is_turned_away_at_hello() {
    let addr = start(
        Arc::new(MemoryStore::default()),
        Catalog::measured(),
        fixed_day,
        |s| s,
    )
    .await;
    for version in [OLD, 20, 21] {
        let (mut r, mut w) = connect(addr).await;
        let f = call(&mut r, &mut w, c2s::HELLO, &client::hello_as(version)).await;
        assert_eq!(f.opcode, s2c::ERROR, "giao thức {version}");
        // Cả số trước khi đặt lại về 1 cũng được báo là bản cũ, không phải giao thức lạ.
        let text = client::notice(&f.payload).unwrap_or_default();
        assert!(
            text.starts_with("Phiên bản game đã cũ"),
            "giao thức {version}: {text}"
        );
    }
}
