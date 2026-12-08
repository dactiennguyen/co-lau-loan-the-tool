//! Thẻ danh hiệu và danh vọng qua TCP (`docs/rules/arena.md#danh-hiệu`, `#danh-vọng`, giao thức 13): dùng thẻ Võ sĩ Lôi Đài
//! (726) thì thẻ mất, CharacterInfo có danh hiệu + hạn 30 ngày, người cùng bản đồ nhận PlayerLook có danh hiệu; dùng thẻ 7 ngày
//! (737) cùng danh hiệu thì cộng dồn hạn; Xem thông tin có danh hiệu và danh vọng; đăng nhập lại vẫn còn. Cả trên PostgreSQL.

mod common;

use std::sync::Arc;

use common::*;
use game_core::common::time::DAY_MS;
use game_core::data::{Catalog, Start};
use game_core::model::{BagItem, Player};
use game_protocol::{c2s, s2c, Frame};
use game_server::client;
use game_storage::{MemoryStore, PgStore, Store};

fn world() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.start = Start {
        map: 29,
        x: 1568,
        y: 512,
    };
    // Không có chấm đỏ Phúc lợi sau EnterGame: test đọc đúng từng gói.
    cat.welfare = Default::default();
    cat
}

fn card(slot: u8, item_id: u32) -> BagItem {
    BagItem {
        slot,
        item_id,
        qty: 1,
        locked: true,
        ..Default::default()
    }
}

async fn edit(
    store: &Arc<dyn Store>,
    user: &str,
    f: impl FnOnce(&mut Player) + Send + 'static,
) -> i64 {
    let id = store.character(user).await.unwrap().unwrap().id;
    store.update_player(id, Box::new(f)).await.unwrap();
    id
}

fn notices(got: &[Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .into_iter()
        .map(|p| client::notice(p).unwrap())
        .collect()
}

fn info(got: &[Frame]) -> client::Info {
    client::character_info(find(got, s2c::CHARACTER_INFO)).unwrap()
}

fn now_ms() -> u64 {
    std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis() as u64
}

async fn title_flow(store: Arc<dyn Store>, tag: &str) {
    let addr = start(store.clone(), world(), fixed_day, |s| s).await;
    let (ua, ub) = (format!("dh_a{tag}"), format!("dh_b{tag}"));
    let (mut ra, mut wa) = new_player(addr, &ua, &format!("DhA{tag}")).await;
    let (mut rb, mut wb) = new_player(addr, &ub, &format!("DhB{tag}")).await;
    // A có 726 (ô 0), 737 (ô 1) và 1234 danh vọng.
    let ia = edit(&store, &ua, |p| {
        p.bag = vec![card(0, 726), card(1, 737)];
        p.character.fame = 1234;
    })
    .await;
    exchange(&mut rb, &mut wb, c2s::PING, &0u32.to_be_bytes()).await;

    // Dùng 726: thẻ mất, danh hiệu 726 còn 30 ngày.
    let before = now_ms();
    let got = exchange(&mut ra, &mut wa, c2s::USE_ITEM, &client::use_item(0)).await;
    assert_eq!(
        notices(&got),
        ["Đã dùng Võ sĩ Lôi Đài: đeo danh hiệu Võ sĩ Lôi Đài, còn 30 ngày"]
    );
    let i = info(&got);
    assert_eq!((i.title, i.character.fame), (726, 1234));
    assert!((before + 30 * DAY_MS..=now_ms() + 30 * DAY_MS).contains(&i.title_until));
    let rows = client::bag_slots(find(&got, s2c::BAG_SLOTS)).unwrap();
    assert_eq!(rows.len(), 1);
    assert!(rows[0].1.is_none(), "thẻ đã dùng hết");

    // B cùng bản đồ thấy danh hiệu trên đầu A.
    let f = tokio::time::timeout(std::time::Duration::from_secs(5), async {
        loop {
            let f = client::read_frame(&mut rb).await.unwrap();
            if f.opcode == s2c::PLAYER_LOOK {
                return f;
            }
        }
    })
    .await
    .expect("B không nhận PlayerLook");
    let (who, look) = client::player_look(&f.payload).unwrap();
    assert_eq!((who, look.title), (ia, 726));

    // 737 cùng danh hiệu 726: cộng thêm 7 ngày.
    let until = i.title_until;
    let got = exchange(&mut ra, &mut wa, c2s::USE_ITEM, &client::use_item(1)).await;
    assert_eq!(
        notices(&got),
        ["Đã dùng Võ sĩ Lôi Đài (7 ngày): đeo danh hiệu Võ sĩ Lôi Đài, còn 37 ngày"]
    );
    assert_eq!(info(&got).title_until, until + 7 * DAY_MS);

    // Xem thông tin của A (từ B): danh hiệu ở đuôi đồ, danh vọng ở cuối.
    let got = exchange(
        &mut rb,
        &mut wb,
        c2s::PLAYER_INFO,
        &client::social::player_info(ia),
    )
    .await;
    let sheet = client::social::player_info_of(find(&got, s2c::PLAYER_INFO)).unwrap();
    assert_eq!((sheet.title, sheet.fame), (726, 1234));

    // Đăng nhập lại: còn danh hiệu, hạn, danh vọng (lưu trong kho).
    drop((ra, wa));
    let (mut ra, mut wa) = login(addr, &ua).await;
    let i = enter(&mut ra, &mut wa).await;
    assert_eq!(
        (i.title, i.title_until, i.character.fame),
        (726, until + 7 * DAY_MS, 1234)
    );
    let c = store.player(ia).await.unwrap().unwrap().1.character;
    assert_eq!(
        (c.title, c.title_until, c.fame),
        (726, until + 7 * DAY_MS, 1234)
    );

    // Hết hạn: không còn danh hiệu trong CharacterInfo, Players (đăng nhập lại).
    edit(&store, &ua, |p| p.character.title_until = 1).await;
    drop((ra, wa));
    let (mut ra, mut wa) = login(addr, &ua).await;
    let i = enter(&mut ra, &mut wa).await;
    assert_eq!((i.title, i.title_until), (0, 0));
}

#[tokio::test]
async fn a_title_card_is_worn_seen_by_others_and_kept() {
    title_flow(Arc::new(MemoryStore::default()), "mem").await;
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua PostgreSQL: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect(&url).await.unwrap();
    let tag = now_ms() % 100_000_000;
    title_flow(Arc::new(pg), &tag.to_string()).await;
}
