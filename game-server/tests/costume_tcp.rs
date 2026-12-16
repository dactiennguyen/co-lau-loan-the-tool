//! Cải trang qua TCP (`docs/rules/items.md#cải-trang`), đồng hồ giả: gói Costume báo Ẩn Cải Trang và hạn từng bộ; mặc thì hạn
//! bắt đầu đếm; Ẩn Cải Trang chỉ đổi dáng người khác thấy; tới hạn server tự báo, cất bộ đang mặc vào túi và
//! không cho mặc lại; đăng nhập lại vẫn còn đủ hạn và cờ ẩn. Người không có cải trang không nhận gói Costume. Cả trên PostgreSQL.

mod common;

use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::common::time::DAY_MS;
use game_core::data::{Catalog, Start};
use game_core::model::{BagItem, Player, Term};
use game_protocol::{c2s, s2c, Frame};
use game_server::client;
use game_storage::{MemoryStore, PgStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

const T0: u64 = 1_900_000_000_000;
/// Router đặt lại giờ thức dậy cách hạn chừng này (ms thật) trước khi test đẩy đồng hồ giả tới hạn.
const LEAD: u64 = 200;
const WORN: u8 = 8;

static CLOCK: AtomicU64 = AtomicU64::new(T0);

fn clock() -> u64 {
    CLOCK.load(Ordering::SeqCst)
}

fn world() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.start = Start {
        map: 29,
        x: 1568,
        y: 512,
    };
    cat.welfare = Default::default();
    cat
}

fn item(slot: u8, item_id: u32, qty: u16, term: Term) -> BagItem {
    BagItem {
        slot,
        item_id,
        qty,
        roll: 7,
        term,
        ..Default::default()
    }
}

async fn edit(store: &Arc<dyn Store>, user: &str, f: impl FnOnce(&mut Player) + Send + 'static) {
    let id = store.character(user).await.unwrap().unwrap().id;
    store.update_player(id, Box::new(f)).await.unwrap();
}

fn state(got: &[Frame]) -> client::CostumeState {
    client::costume(find(got, s2c::COSTUME)).unwrap()
}

fn notices(got: &[Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .into_iter()
        .map(|p| client::notice(p).unwrap())
        .collect()
}

/// Gửi một Ping, đọc tới Pong; trả các gói tới trước Pong. Vòng phiên của server đặt lại giờ thức dậy sau gói này.
async fn ping(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf) -> Vec<Frame> {
    client::write_frame(w, c2s::PING, &7u32.to_be_bytes())
        .await
        .unwrap();
    let mut got = Vec::new();
    loop {
        let f = client::read_frame(r).await.unwrap();
        if f.opcode == s2c::PONG {
            return got;
        }
        got.push(f);
    }
}

/// Đọc (không gửi gì) tới khi có gói `opcode`, tối đa 5 giây; trả mọi gói đã đọc.
async fn wait_for(r: &mut OwnedReadHalf, opcode: u16) -> Vec<Frame> {
    tokio::time::timeout(Duration::from_secs(5), async {
        let mut got = Vec::new();
        loop {
            let f = client::read_frame(r).await.unwrap();
            let done = f.opcode == opcode;
            got.push(f);
            if done {
                return got;
            }
        }
    })
    .await
    .unwrap_or_else(|_| panic!("không nhận gói {opcode} trong 5 giây"))
}

/// Đưa đồng hồ giả tới `at` sao cho vòng phiên của người `r`, `w` tự thức dậy (không có gói nào của client lúc tới hạn).
async fn reach(clock: &AtomicU64, at: u64, r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf) {
    clock.store(at - LEAD, Ordering::SeqCst);
    assert!(
        ping(r, w).await.is_empty(),
        "chưa tới hạn: không có gói nào"
    );
    clock.store(at, Ordering::SeqCst);
}

async fn clothing_of(r: &mut OwnedReadHalf) -> i32 {
    let got = wait_for(r, s2c::PLAYER_LOOK).await;
    let (_, look) = client::player_look(&got.last().unwrap().payload).unwrap();
    look.clothing
}

async fn flow(store: Arc<dyn Store>, tag: &str) {
    let t0 = clock();
    let addr = start(store.clone(), world(), fixed_day, |s| s.with_clock(clock)).await;
    let (ua, ub) = (format!("ct_a{tag}"), format!("ct_b{tag}"));
    // Nhân vật mới không có cải trang: `enter` kiểm đủ thứ tự gói, không có gói Costume.
    let (mut ra, mut wa) = new_player(addr, &ua, &format!("CtA{tag}")).await;
    let (mut rb, mut wb) = new_player(addr, &ub, &format!("CtB{tag}")).await;
    let until = t0 + 5 * DAY_MS;
    edit(&store, &ua, move |p| {
        p.bag = vec![
            item(0, 799, 1, Term::Until(until)),
            item(1, 800, 1, Term::Days(7)),
            item(2, 801, 1, Term::Forever),
        ];
        p.bag[0].plus = 4;
    })
    .await;
    ping(&mut rb, &mut wb).await;

    // Mặc bộ đang đếm ngày: hạn giữ nguyên, người cùng khu thấy dáng mới.
    let got = exchange(&mut ra, &mut wa, c2s::EQUIP, &client::use_item(0)).await;
    let s = state(&got);
    assert!(!s.hidden);
    assert_eq!(s.rows, [(0, WORN, 2, until), (1, 1, 1, 7)]);
    assert_eq!(clothing_of(&mut rb).await, 140700);

    // Ẩn Cải Trang: người khác thấy áo, chỉ số và hạn không đổi; hiện lại.
    let hp = |got: &[Frame]| client::character_info(find(got, s2c::CHARACTER_INFO)).unwrap();
    let shown = hp(&got);
    let got = exchange(
        &mut ra,
        &mut wa,
        c2s::HIDE_COSTUME,
        &client::hide_costume(true),
    )
    .await;
    assert!(state(&got).hidden);
    assert_eq!(hp(&got), shown);
    assert_eq!(clothing_of(&mut rb).await, 0);

    // Vào lại: cờ ẩn, hạn và cấp cường hoá còn nguyên.
    drop((ra, wa));
    let (mut ra, mut wa) = login(addr, &ua).await;
    client::write_frame(&mut wa, c2s::ENTER_GAME, &[])
        .await
        .unwrap();
    let got = wait_for(&mut ra, s2c::COSTUME).await;
    assert_eq!(state(&got), client::CostumeState { hidden: true, ..s });
    ping(&mut ra, &mut wa).await;
    let got = exchange(
        &mut ra,
        &mut wa,
        c2s::HIDE_COSTUME,
        &client::hide_costume(false),
    )
    .await;
    assert!(!state(&got).hidden);

    // Tới hạn: không có gói nào của client mà bộ tự về túi, dáng đổi; mặc lại bị từ chối.
    ping(&mut rb, &mut wb).await;
    reach(&CLOCK, until, &mut ra, &mut wa).await;
    let got = wait_for(&mut ra, s2c::DURABILITY).await;
    assert_eq!(
        notices(&got),
        ["Thuyền Trưởng Hải Tặc đã hết hạn, đã cất vào túi đồ"]
    );
    assert_eq!(state(&got).rows, [(1, 0, 0, 0), (1, 1, 1, 7)]);
    assert_eq!(clothing_of(&mut rb).await, 0);
    let got = exchange(&mut ra, &mut wa, c2s::EQUIP, &client::use_item(0)).await;
    assert_eq!(
        notices(&got),
        ["Thuyền Trưởng Hải Tặc đã hết hạn, không mặc được nữa"]
    );

    // Vẫn nằm trong túi với cấp cường hoá, không sửa được như đồ hỏng.
    let got = exchange(&mut ra, &mut wa, c2s::REPAIR, &client::repair(1, 0)).await;
    assert_eq!(notices(&got).len(), 1);
    assert!(!has(&got, s2c::COSTUME));
    let id = store.character(&ua).await.unwrap().unwrap().id;
    let p = store.player(id).await.unwrap().unwrap().1;
    assert_eq!(p.bag[0].plus, 4);
    assert_eq!(p.bag[0].term, Term::Ended);
}

fn has(got: &[Frame], opcode: u16) -> bool {
    got.iter().any(|f| f.opcode == opcode)
}

#[tokio::test]
async fn costumes_expire_and_hide() {
    flow(Arc::new(MemoryStore::default()), "mem").await;
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua PostgreSQL: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect(&url).await.unwrap();
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    flow(Arc::new(pg), &tag.to_string()).await;
}
