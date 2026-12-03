//! Thách đấu quái đang đi trên đường của nó (`docs/rules/battle.md#thách-đấu`): thế giới thật, M1, nhân vật mới ở (90, 672).
//! Gà Điên spawn 2 sinh ở ô (15, 20) = (480, 672), đi qua lại cột 8–21 (đơn vị server 256…704).

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::Catalog;
use game_core::layout::Layouts;
use game_core::movement::{self, state};
use game_protocol::{c2s, s2c, Frame};
use game_server::client;
use game_storage::MemoryStore;
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

const HEN: u32 = 2;
const FLOOR: u16 = 672;
const NOTICE: &str = "Hãy lại gần Gà Điên để thách đấu";

async fn walk(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf, from: u16, to: u16) {
    let m1 = Layouts::builtin();
    let m1 = m1.get(1).unwrap();
    let mut x = from;
    while x != to {
        x = if to > x {
            (x + 20).min(to)
        } else {
            x.saturating_sub(20).max(to)
        };
        assert_eq!(
            movement::drop_to_ground(m1, x, FLOOR),
            FLOOR,
            "nền hàng 21 ở x {x}"
        );
        let got = exchange(r, w, c2s::MOVE, &client::move_as(x, FLOOR, state::RUN, 1)).await;
        assert!(
            !got.iter().any(|f| f.opcode == s2c::POSITION),
            "đi tới {x}: {:?}",
            opcodes(&got)
        );
    }
    let got = exchange(r, w, c2s::MOVE, &client::move_as(x, FLOOR, state::STAND, 1)).await;
    assert!(!got.iter().any(|f| f.opcode == s2c::POSITION));
}

fn notice(got: &[Frame]) -> Option<String> {
    got.iter()
        .find(|f| f.opcode == s2c::NOTICE)
        .and_then(|f| client::notice(&f.payload))
}

#[tokio::test]
async fn a_mob_that_walked_away_from_its_spawn_can_be_challenged_anywhere_on_its_lane() {
    let addr = start(
        Arc::new(MemoryStore::default()),
        Catalog::builtin(),
        fixed_day,
        |s| s,
    )
    .await;
    let (mut r, mut w) = new_player(addr, "thach_dau_duong", "Người Thách").await;

    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(HEN)).await;
    assert_eq!(
        notice(&got).as_deref(),
        Some(NOTICE),
        "x 90: cách đầu đường 256 hơn 96"
    );
    assert!(!got.iter().any(|f| f.opcode == s2c::BATTLE_START));

    // Đứng ở đầu phải của đường, cách điểm sinh 160 (> 96): con gà đi tới đây trên client thì phải đánh được.
    walk(&mut r, &mut w, 90, 640).await;
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(HEN)).await;
    assert_eq!(notice(&got), None, "{:?}", opcodes(&got));
    let start = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    assert_eq!((start.spawn, start.name.as_str()), (HEN, "Gà Điên"));
}

#[tokio::test]
async fn beyond_the_lane_ends_the_range_still_counts() {
    let addr = start(
        Arc::new(MemoryStore::default()),
        Catalog::builtin(),
        fixed_day,
        |s| s,
    )
    .await;
    let (mut r, mut w) = new_player(addr, "thach_dau_mep", "Người Mép").await;
    // x 150 cách đầu trái 256 của đường 106 (> 96): vẫn xa.
    walk(&mut r, &mut w, 90, 150).await;
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(HEN)).await;
    assert_eq!(
        notice(&got).as_deref(),
        Some(NOTICE),
        "x 150: cách đầu đường 106"
    );
    // x 170: cách đầu trái 86, trong tầm 96 dù cách điểm sinh 310.
    walk(&mut r, &mut w, 150, 170).await;
    let got = exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(HEN)).await;
    assert_eq!(notice(&got), None, "{:?}", opcodes(&got));
    assert!(got.iter().any(|f| f.opcode == s2c::BATTLE_START));
}
