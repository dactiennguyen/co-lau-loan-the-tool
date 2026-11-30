//! Đồ rơi trên đất qua TCP: hai người cùng bản đồ thấy đồ rơi, 16 s đầu chỉ người làm rơi nhặt được, nhặt từ xa, hai
//! người tranh một món thì chỉ một người được, hết hạn sau 600 s (đồng hồ của kho tua nhanh bằng `Ground::advance`),
//! túi đầy thì món nằm lại, người vào sau thấy danh sách.

mod common;

use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_server::ground::{
    client::GroundRow, DropBand, DropRoll, Ground, BAG_FULL, EXPIRED, GONE, NOT_YOURS, PICKED,
};
use game_server::pg::PgStore;
use game_server::protocol::{c2s, s2c, Frame};
use game_server::server::client::{self, read_frame, write_frame};
use game_server::store::{MemoryStore, Store};
use game_server::world::{Catalog, Start};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

/// Rừng Tre: đứng ở (780, 400) cạnh Lợn Rừng (spawn 1, 20 HP, không gây sát thương, hồi sinh ngay). Mỗi trận thắng
/// rơi đúng hai món: 137 Xu khóa và một Áo vải.
fn arena() -> Catalog {
    let mut cat = Catalog::sample();
    cat.start = Start {
        map: 2,
        x: 780,
        y: 400,
    };
    let m = cat.mobs.iter_mut().find(|m| m.id == 1).unwrap();
    (m.hp, m.attack) = (20, 0);
    m.drops.clear();
    cat.spawns
        .iter_mut()
        .find(|s| s.id == 1)
        .unwrap()
        .respawn_secs = 0;
    let roll = |item, qty| DropRoll {
        chance: 1.0,
        items: vec![item],
        min: qty,
        max: qty,
        quality: 1,
    };
    cat.drop_bands = vec![DropBand {
        min_level: 1,
        max_level: 30,
        rolls: vec![roll(41, 137), roll(4, 1)],
    }];
    cat
}

/// Server đấu trường; trả cả kho đồ trên đất để tua đồng hồ.
async fn start_arena(store: Arc<dyn Store>, cat: Catalog) -> (std::net::SocketAddr, Arc<Ground>) {
    let mut ground = None;
    let addr = start(store, cat, fixed_day, |s| {
        ground = Some(s.ground.clone());
        s
    })
    .await;
    (addr, ground.unwrap())
}

/// Ping rồi đọc tới Pong: lấy các gói người khác đẩy tới (đồ rơi, nhặt) đang chờ.
async fn drain(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf) -> Vec<Frame> {
    write_frame(w, c2s::PING, &7u32.to_be_bytes())
        .await
        .unwrap();
    let mut got = Vec::new();
    loop {
        let f = read_frame(r).await.unwrap();
        if f.opcode == s2c::PONG {
            return got;
        }
        got.push(f);
    }
}

/// Thắng Lợn Rừng; trả các món vừa rơi (GroundAdd gửi thẳng cho mình).
async fn win(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf) -> Vec<GroundRow> {
    let got = exchange(r, w, c2s::CHALLENGE, &client::challenge(1)).await;
    let board = client::battle_start(find(&got, s2c::BATTLE_START))
        .unwrap()
        .board;
    let got = fight_to_the_end(r, w, board).await;
    let end = client::battle_end(find(&got, s2c::BATTLE_END)).unwrap();
    assert_eq!(end.0, 1, "thắng");
    let (map, rows) = client::ground_items(find(&got, s2c::GROUND_ADD)).unwrap();
    assert_eq!(map, 2);
    // BattleEnd liệt kê đúng các món vừa rơi.
    let listed: Vec<_> = end
        .3
        .iter()
        .map(|(id, _, qty)| (*id, *qty as u32))
        .collect();
    let rolled: Vec<_> = rows.iter().map(|r| (r.item_id, r.qty)).collect();
    assert_eq!(listed, rolled);
    rows
}

async fn pick(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf, id: u64) -> Vec<Frame> {
    exchange(r, w, c2s::PICK_UP, &client::pick_up(id)).await
}

fn notices(got: &[Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .into_iter()
        .map(|p| client::notice(p).unwrap())
        .collect()
}

fn removed(got: &[Frame]) -> Vec<(u16, u64, u8)> {
    all(got, s2c::GROUND_REMOVE)
        .into_iter()
        .map(|p| client::ground_remove(p).unwrap())
        .collect()
}

fn added(got: &[Frame]) -> Vec<GroundRow> {
    all(got, s2c::GROUND_ADD)
        .into_iter()
        .flat_map(|p| client::ground_items(p).unwrap().1)
        .collect()
}

/// Vào game ở kết nối đã đăng nhập; trả các món trong GroundList (rỗng khi server không gửi).
async fn enter_list(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf) -> Vec<GroundRow> {
    let f = call(r, w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(client::enter_result(&f.payload), Some(true));
    let mut list = Vec::new();
    loop {
        let f = read_frame(r).await.unwrap();
        if f.opcode == s2c::GROUND_LIST {
            list = client::ground_items(&f.payload).unwrap().1;
        }
        if f.opcode == s2c::DURABILITY {
            return list;
        }
    }
}

/// Hai người ở Rừng Tre: người làm rơi nhặt ngay, người kia bị từ chối tới hết 16 s, ai cũng thấy đồ rơi và đồ mất;
/// người vào sau thấy danh sách.
async fn two_players(store: Arc<dyn Store>, tag: &str) {
    let (addr, ground) = start_arena(store, arena()).await;
    let (mut ra, mut wa) = new_player(addr, &format!("roi_a_{tag}"), &format!("Rơi A {tag}")).await;
    let (mut rb, mut wb) = new_player(addr, &format!("roi_b_{tag}"), &format!("Rơi B {tag}")).await;
    drain(&mut ra, &mut wa).await;

    let rows = win(&mut ra, &mut wa).await;
    let (xu, gear) = (&rows[0], &rows[1]);
    assert_eq!(
        (
            xu.item_id,
            xu.name.as_str(),
            xu.qty,
            xu.x,
            xu.y,
            xu.element,
            xu.quality
        ),
        (41, "Xu khóa", 137, 780, 400, 0, 0)
    );
    assert_eq!(
        (
            gear.item_id,
            gear.name.as_str(),
            gear.x,
            gear.y,
            gear.quality
        ),
        (4, "Áo vải", 812, 400, 1),
        "món sau cách 32; trang bị rơi ra Hiếm"
    );
    assert!([1, 2, 4].contains(&gear.element));
    assert_eq!(xu.owner, gear.owner);
    assert!(xu.protect_ms > 15_000 && xu.protect_ms <= 16_000);
    assert!(xu.expire_ms > 599_000 && xu.expire_ms <= 600_000);

    // Người cùng bản đồ thấy cùng các món.
    let seen = added(&drain(&mut rb, &mut wb).await);
    assert_eq!(
        seen.iter().map(|r| r.id).collect::<Vec<_>>(),
        [xu.id, gear.id]
    );
    // Chưa tới 16 s: người khác không nhặt được.
    let got = pick(&mut rb, &mut wb, gear.id).await;
    assert_eq!(notices(&got), [NOT_YOURS]);
    assert!(removed(&got).is_empty());

    // Người làm rơi nhặt ngay, đi xa rồi vẫn nhặt được (không cần đứng gần, như game gốc).
    let got = exchange(&mut ra, &mut wa, c2s::MOVE, &client::move_to(300, 400)).await;
    assert!(got.is_empty(), "{:?}", opcodes(&got));
    let got = pick(&mut ra, &mut wa, xu.id).await;
    assert_eq!(notices(&got), ["Bạn vừa nhận được 137 Xu khóa"]);
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(info.character.xu_khoa, 137);
    assert_eq!(removed(&got), [(2, xu.id, PICKED)]);
    assert_eq!(
        removed(&drain(&mut rb, &mut wb).await),
        [(2, xu.id, PICKED)]
    );
    let got = pick(&mut ra, &mut wa, xu.id).await;
    assert_eq!(notices(&got), [GONE], "nhặt rồi thì hết");

    // Hết 16 s: ai cũng nhặt được. Trang bị vào túi đã khoá, giữ hệ và phẩm chất.
    ground.advance(16_001);
    let got = pick(&mut rb, &mut wb, gear.id).await;
    assert_eq!(notices(&got), ["Bạn vừa nhận được Áo vải"]);
    let slots = client::bag_slots(find(&got, s2c::BAG_SLOTS)).unwrap();
    let row = slots[0].1.as_ref().unwrap();
    assert_eq!(
        (row.item_id, row.locked, row.element, row.quality),
        (4, true, gear.element, 1)
    );
    assert_eq!(
        removed(&drain(&mut ra, &mut wa).await),
        [(2, gear.id, PICKED)]
    );

    // Người vào sau: bản đồ trống thì không có GroundList; có đồ thì thấy đủ.
    let (mut rc, mut wc) = login(addr, &format!("roi_b_{tag}")).await;
    assert!(enter_list(&mut rc, &mut wc).await.is_empty());
    drop((rb, wb));
    exchange(&mut ra, &mut wa, c2s::MOVE, &client::move_to(780, 400)).await;
    let rows = win(&mut ra, &mut wa).await;
    let (mut rd, mut wd) = login(addr, &format!("roi_b_{tag}")).await;
    let list = enter_list(&mut rd, &mut wd).await;
    assert_eq!(
        list,
        rows.iter()
            .map(|r| GroundRow {
                protect_ms: list[0].protect_ms,
                expire_ms: list[0].expire_ms,
                ..r.clone()
            })
            .collect::<Vec<_>>()
    );
}

#[tokio::test]
async fn two_players_share_the_ground() {
    two_players(Arc::new(MemoryStore::default()), "mem").await;
}

#[tokio::test]
async fn the_ground_works_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect(&url).await.unwrap();
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000;
    two_players(Arc::new(pg), &tag.to_string()).await;
}

/// Hai người cùng nhặt một món (gửi cùng lúc): đúng một người được.
#[tokio::test]
async fn racing_for_an_item_only_one_gets_it() {
    let (addr, ground) = start_arena(Arc::new(MemoryStore::default()), arena()).await;
    let (mut ra, mut wa) = new_player(addr, "tranh_a_01", "Tranh A").await;
    let (mut rb, mut wb) = new_player(addr, "tranh_b_01", "Tranh B").await;
    for _ in 0..3 {
        let rows = win(&mut ra, &mut wa).await;
        drain(&mut rb, &mut wb).await;
        ground.advance(17_000);
        for it in &rows {
            let body = client::pick_up(it.id);
            write_frame(&mut wb, c2s::PICK_UP, &body).await.unwrap();
            write_frame(&mut wa, c2s::PICK_UP, &body).await.unwrap();
            // Món mất thì người kia được báo qua kênh của mình: đọc thêm một lượt để chắc đã nhận.
            let mut ga = drain(&mut ra, &mut wa).await;
            let mut gb = drain(&mut rb, &mut wb).await;
            ga.extend(drain(&mut ra, &mut wa).await);
            gb.extend(drain(&mut rb, &mut wb).await);
            let got: Vec<String> = notices(&ga).into_iter().chain(notices(&gb)).collect();
            assert_eq!(got.len(), 2, "{got:?}");
            assert_eq!(
                got.iter()
                    .filter(|n| n.starts_with("Bạn vừa nhận được"))
                    .count(),
                1,
                "{got:?}"
            );
            assert_eq!(got.iter().filter(|n| *n == GONE).count(), 1, "{got:?}");
            // Mỗi người thấy món đó mất đúng một lần.
            for g in [&ga, &gb] {
                assert_eq!(removed(g), [(2, it.id, PICKED)]);
            }
        }
    }
}

/// Đọc gói tới khi gặp GroundRemove (món hết hạn, do server tự gửi), tối đa 5 s.
async fn wait_removed(r: &mut OwnedReadHalf) -> (u16, u64, u8) {
    tokio::time::timeout(Duration::from_secs(5), async {
        loop {
            let f = read_frame(r).await.unwrap();
            if f.opcode == s2c::GROUND_REMOVE {
                return client::ground_remove(&f.payload).unwrap();
            }
        }
    })
    .await
    .expect("không thấy món hết hạn")
}

/// Món mất sau 600 s: mọi người trên bản đồ được báo, không nhặt được nữa, người vào sau không thấy.
#[tokio::test]
async fn items_expire_after_600_seconds() {
    let (addr, ground) = start_arena(Arc::new(MemoryStore::default()), arena()).await;
    let (mut ra, mut wa) = new_player(addr, "het_han_a1", "Hết Hạn A").await;
    let (mut rb, mut wb) = new_player(addr, "het_han_b1", "Hết Hạn B").await;
    let rows = win(&mut ra, &mut wa).await;
    drain(&mut rb, &mut wb).await;
    ground.advance(599_000);
    let got = pick(&mut rb, &mut wb, rows[0].id).await;
    assert_eq!(
        notices(&got),
        ["Bạn vừa nhận được 137 Xu khóa"],
        "599 s: còn"
    );
    drain(&mut ra, &mut wa).await;
    ground.advance(1_000);
    for r in [&mut ra, &mut rb] {
        assert_eq!(wait_removed(r).await, (2, rows[1].id, EXPIRED));
    }
    let got = pick(&mut ra, &mut wa, rows[1].id).await;
    assert_eq!(notices(&got), [GONE]);
    let (mut rc, mut wc) = login(addr, "het_han_b1").await;
    assert!(enter_list(&mut rc, &mut wc).await.is_empty());
}

/// Túi đầy: trang bị nằm lại trên đất (vẫn nhặt được sau khi dọn túi), Xu khóa vẫn vào ví.
#[tokio::test]
async fn a_full_bag_leaves_the_item_on_the_ground() {
    let mut cat = arena();
    cat.start_items = vec![(3, 1); 42];
    let (addr, _ground) = start_arena(Arc::new(MemoryStore::default()), cat).await;
    let (mut r, mut w) = new_player(addr, "tui_day_01", "Túi Đầy").await;
    let rows = win(&mut r, &mut w).await;
    let got = pick(&mut r, &mut w, rows[1].id).await;
    assert_eq!(notices(&got), [BAG_FULL]);
    assert!(removed(&got).is_empty(), "món nằm lại");
    let got = pick(&mut r, &mut w, rows[0].id).await;
    assert_eq!(notices(&got), ["Bạn vừa nhận được 137 Xu khóa"]);
    exchange(&mut r, &mut w, c2s::DROP_ITEM, &client::drop_item(0)).await;
    let got = pick(&mut r, &mut w, rows[1].id).await;
    assert_eq!(notices(&got), ["Bạn vừa nhận được Áo vải"]);
    assert_eq!(removed(&got), [(2, rows[1].id, PICKED)]);
}

/// Đang trong trận thì không nhặt; thua hay bỏ chạy thì không rơi gì.
#[tokio::test]
async fn no_pickup_in_battle_and_no_drops_without_a_win() {
    let (addr, _ground) = start_arena(Arc::new(MemoryStore::default()), arena()).await;
    let (mut r, mut w) = new_player(addr, "khong_roi_1", "Không Rơi").await;
    exchange(&mut r, &mut w, c2s::CHALLENGE, &client::challenge(1)).await;
    let got = pick(&mut r, &mut w, 1).await;
    assert_eq!(notices(&got), ["Đang trong trận"]);
    let got = exchange(&mut r, &mut w, c2s::FLEE, &[]).await;
    assert!(client::battle_end(find(&got, s2c::BATTLE_END))
        .unwrap()
        .3
        .is_empty());
    assert!(added(&got).is_empty());
    let got = pick(&mut r, &mut w, 1).await;
    assert_eq!(notices(&got), [GONE]);
}
