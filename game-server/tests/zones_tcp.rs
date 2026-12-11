//! Khu của bản đồ qua TCP (`docs/rules/zones.md`): danh sách khu, đổi khu, chỉ người cùng khu thấy nhau và nghe
//! chat bản đồ, mỗi khu một bản của mọi con quái, từ chối khi đổi sai.

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::Catalog;
use game_core::zones;
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, zones as zc};
use game_storage::{MemoryStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

type Conn = (OwnedReadHalf, OwnedWriteHalf);

async fn ask(c: &mut Conn, opcode: u16, body: &[u8]) -> Vec<Frame> {
    exchange(&mut c.0, &mut c.1, opcode, body).await
}

#[tokio::test]
async fn zones_over_tcp() {
    let store = Arc::new(MemoryStore::default());
    let mut cat = Catalog::sample();
    let sp = cat.spawns[0].clone();
    cat.start = game_core::data::Start {
        map: sp.map,
        x: sp.x,
        y: sp.y,
    };
    let addr = start(store.clone(), cat, fixed_day, |s| s).await;
    let mut a = new_player(addr, "khu_an", "KhuAn").await;
    let mut b = new_player(addr, "khu_binh", "KhuBinh").await;
    let ib = store.character("khu_binh").await.unwrap().unwrap().id;

    // Hai người vào khu 0 (khu đầu còn chỗ).
    let got = ask(&mut a, c2s::ZONE_LIST, &[]).await;
    let list = zc::zones(find(&got, s2c::ZONES)).unwrap();
    assert_eq!(list.len(), zones::ZONES as usize);
    assert_eq!(list[0], (0, 0, 2, 20));
    assert_eq!(list[1], (1, 0, 0, 20));

    // B sang khu 3: Zone, Mobs của khu 3, Players trống; A thấy B rời đi.
    let got = ask(&mut b, c2s::ZONE_SWITCH, &zc::switch(3)).await;
    assert_eq!(
        opcodes(&got),
        [s2c::ZONE, s2c::MOB_BOSSES, s2c::MOBS, s2c::PLAYERS],
        "không có đồ trên đất thì không gửi GroundList"
    );
    assert_eq!(
        zc::zone(find(&got, s2c::ZONE)),
        Some((sp.map, 3, zones::ZONES))
    );
    assert_eq!(client::players(find(&got, s2c::PLAYERS)), Some(vec![]));
    let got = ask(&mut a, c2s::ZONE_LIST, &[]).await;
    assert_eq!(
        client::player_leave(find(&got, s2c::PLAYER_LEAVE)),
        Some(ib)
    );
    let list = zc::zones(find(&got, s2c::ZONES)).unwrap();
    assert_eq!((list[0].2, list[3].2), (1, 1));

    // Chat bản đồ chỉ tới người cùng khu.
    let got = ask(&mut a, c2s::CHAT, &client::chat(0, "có ai không")).await;
    assert_eq!(
        all(&got, s2c::CHAT).len(),
        1,
        "người gửi nhận lại tin của mình"
    );
    let got = ask(&mut b, c2s::ZONE_LIST, &[]).await;
    assert!(all(&got, s2c::CHAT).is_empty());

    // Cùng một con quái: A đánh bản khu 0, B vẫn đánh được bản khu 3.
    let got = ask(&mut a, c2s::CHALLENGE, &client::challenge(sp.id)).await;
    assert!(!all(&got, s2c::BATTLE_START).is_empty());
    let got = ask(&mut b, c2s::CHALLENGE, &client::challenge(sp.id)).await;
    assert!(
        !all(&got, s2c::BATTLE_START).is_empty(),
        "{:?}",
        opcodes(&got)
    );

    // Trong trận không đổi khu; xem danh sách khu vẫn được.
    let got = ask(&mut a, c2s::ZONE_SWITCH, &zc::switch(5)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Đang trong trận")
    );
    let got = ask(&mut a, c2s::ZONE_LIST, &[]).await;
    assert!(!all(&got, s2c::ZONES).is_empty());
}

#[tokio::test]
async fn bad_zone_switches_are_refused() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store, Catalog::sample(), fixed_day, |s| s).await;
    let mut a = new_player(addr, "khu_sai", "KhuSai").await;
    let got = ask(&mut a, c2s::ZONE_SWITCH, &zc::switch(0)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Bạn đang ở khu vực này")
    );
    let got = ask(&mut a, c2s::ZONE_SWITCH, &zc::switch(zones::ZONES)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Không có khu vực này")
    );
    // Đổi khu được, nhưng đổi tiếp ngay thì phải chờ (project: zones::SWITCH_GAP).
    let got = ask(&mut a, c2s::ZONE_SWITCH, &zc::switch(1)).await;
    assert_eq!(zc::zone(find(&got, s2c::ZONE)).map(|z| z.1), Some(1));
    let got = ask(&mut a, c2s::ZONE_SWITCH, &zc::switch(2)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Đổi khu quá nhanh, vui lòng chờ một lát")
    );
    let f = call(&mut a.0, &mut a.1, c2s::ZONE_SWITCH, &[1, 2]).await;
    assert_eq!(f.opcode, s2c::ERROR);

    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(&mut r, &mut w, c2s::ZONE_LIST, &[]).await;
    assert_eq!(f.opcode, s2c::ERROR);
}
