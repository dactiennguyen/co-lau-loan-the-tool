//! Sổ danh hiệu và danh vọng qua TCP (`docs/rules/arena.md#danh-hiệu`, `#danh-vọng`, giao thức 14), đồng hồ giả:
//! dùng thẻ thì danh hiệu vào sổ và được đeo (CharacterInfo, Titles, người cùng khu nhận PlayerLook), thẻ cùng danh hiệu cộng
//! dồn hạn, thẻ khác giữ danh hiệu cũ trong sổ; Tháo, Đeo; Xem thông tin; đăng nhập lại vẫn còn; tới hạn thì server tự báo
//! (không cần gói nào của client): danh hiệu không đeo chỉ đổi sổ, danh hiệu đang đeo có Notice + CharacterInfo + Titles và
//! PlayerLook cho người cùng khu; hết hạn lúc offline báo ngay sau khi vào game; hết hạn giữa trận thì người cùng khu thấy
//! ngay, người đeo nhận sau trận. Cả trên PostgreSQL.

mod common;

use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::common::time::DAY_MS;
use game_core::data::{Catalog, Start};
use game_core::model::{BagItem, OwnedTitle, Player};
use game_protocol::{c2s, s2c, Frame};
use game_server::client;
use game_server::client::titles::Book;
use game_storage::{MemoryStore, PgStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

const T0: u64 = 1_800_000_000_000;
/// Router đặt lại giờ thức dậy cách hạn chừng này (ms thật) trước khi test đẩy đồng hồ giả tới hạn.
const LEAD: u64 = 200;

static BOOK_CLOCK: AtomicU64 = AtomicU64::new(T0);
static FIGHT_CLOCK: AtomicU64 = AtomicU64::new(T0);
static DUEL_CLOCK: AtomicU64 = AtomicU64::new(T0);

fn book_clock() -> u64 {
    BOOK_CLOCK.load(Ordering::SeqCst)
}

fn fight_clock() -> u64 {
    FIGHT_CLOCK.load(Ordering::SeqCst)
}

fn duel_clock() -> u64 {
    DUEL_CLOCK.load(Ordering::SeqCst)
}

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

fn book(got: &[Frame]) -> Book {
    client::titles::titles(find(got, s2c::TITLES)).unwrap()
}

fn has(got: &[Frame], opcode: u16) -> bool {
    got.iter().any(|f| f.opcode == opcode)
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

async fn look_of(r: &mut OwnedReadHalf) -> (i64, u16) {
    let got = wait_for(r, s2c::PLAYER_LOOK).await;
    let (who, look) = client::player_look(&got.last().unwrap().payload).unwrap();
    (who, look.title)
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

async fn title_flow(store: Arc<dyn Store>, tag: &str) {
    let t0 = book_clock();
    let addr = start(store.clone(), world(), fixed_day, |s| {
        s.with_clock(book_clock)
    })
    .await;
    let (ua, ub) = (format!("dh_a{tag}"), format!("dh_b{tag}"));
    let (mut ra, mut wa) = new_player(addr, &ua, &format!("DhA{tag}")).await;
    let (mut rb, mut wb) = new_player(addr, &ub, &format!("DhB{tag}")).await;
    // A có 726 (ô 0), 737 (ô 1), 723 (ô 2) và 1234 danh vọng.
    let ia = edit(&store, &ua, |p| {
        p.bag = vec![card(0, 726), card(1, 737), card(2, 723)];
        p.character.fame = 1234;
    })
    .await;
    ping(&mut rb, &mut wb).await;

    // Sổ rỗng.
    let got = exchange(&mut ra, &mut wa, c2s::TITLES, &[]).await;
    assert_eq!(
        book(&got),
        Book {
            now: t0,
            worn: 0,
            rows: vec![]
        }
    );

    // Dùng 726: thẻ mất, danh hiệu 726 vào sổ, được đeo, còn 30 ngày.
    let got = exchange(&mut ra, &mut wa, c2s::USE_ITEM, &client::use_item(0)).await;
    assert_eq!(
        notices(&got),
        ["Đã dùng Dũng Sĩ Lôi Đài: đeo danh hiệu Dũng Sĩ Lôi Đài, còn 30 ngày"]
    );
    let i = info(&got);
    assert_eq!(
        (i.title, i.title_until, i.character.fame),
        (726, t0 + 30 * DAY_MS, 1234)
    );
    let rows = client::bag_slots(find(&got, s2c::BAG_SLOTS)).unwrap();
    assert_eq!(rows.len(), 1);
    assert!(rows[0].1.is_none(), "thẻ đã dùng hết");
    assert_eq!(
        book(&got),
        Book {
            now: t0,
            worn: 726,
            rows: vec![(726, t0 + 30 * DAY_MS)]
        }
    );
    // B cùng khu thấy danh hiệu trên đầu A.
    assert_eq!(look_of(&mut rb).await, (ia, 726));

    // 737 cùng danh hiệu 726: cộng thêm 7 ngày, vẫn một dòng.
    let u726 = t0 + 37 * DAY_MS;
    let got = exchange(&mut ra, &mut wa, c2s::USE_ITEM, &client::use_item(1)).await;
    assert_eq!(
        notices(&got),
        ["Đã dùng Dũng Sĩ Lôi Đài (7 ngày): đeo danh hiệu Dũng Sĩ Lôi Đài, còn 37 ngày"]
    );
    assert_eq!(info(&got).title_until, u726);
    assert_eq!(book(&got).rows, [(726, u726)]);

    // 723 là danh hiệu khác: được đeo, 726 ở lại trong sổ với hạn của nó.
    let u723 = t0 + 7 * DAY_MS;
    let got = exchange(&mut ra, &mut wa, c2s::USE_ITEM, &client::use_item(2)).await;
    assert_eq!(
        notices(&got),
        ["Đã dùng Đấu Trường Vô Song: đeo danh hiệu Đấu Trường Vô Song, còn 7 ngày; danh hiệu Dũng Sĩ Lôi Đài vẫn ở trong Sổ danh hiệu"]
    );
    assert_eq!((info(&got).title, info(&got).title_until), (723, u723));
    let both = vec![(723, u723), (726, u726)];
    assert_eq!(
        book(&got),
        Book {
            now: t0,
            worn: 723,
            rows: both.clone()
        }
    );
    assert_eq!(look_of(&mut rb).await, (ia, 723));

    // Tháo: không còn danh hiệu trên đầu, sổ giữ cả hai. Tháo lần nữa bị từ chối.
    let off = client::titles::title_wear(0);
    let got = exchange(&mut ra, &mut wa, c2s::TITLE_WEAR, &off).await;
    assert_eq!(notices(&got), ["Đã tháo danh hiệu Đấu Trường Vô Song"]);
    assert_eq!((info(&got).title, info(&got).title_until), (0, 0));
    assert_eq!(
        book(&got),
        Book {
            now: t0,
            worn: 0,
            rows: both.clone()
        }
    );
    assert_eq!(look_of(&mut rb).await, (ia, 0));
    let got = exchange(&mut ra, &mut wa, c2s::TITLE_WEAR, &off).await;
    assert_eq!(notices(&got), ["Bạn đang không đeo danh hiệu nào"]);
    assert!(!has(&got, s2c::CHARACTER_INFO) && !has(&got, s2c::TITLES));

    // Đeo 726 trong sổ: đúng hạn còn lại của nó. Danh hiệu chưa có, mã lạ bị từ chối bằng Notice.
    let wear = |t| client::titles::title_wear(t);
    let got = exchange(&mut ra, &mut wa, c2s::TITLE_WEAR, &wear(726)).await;
    assert_eq!(notices(&got), ["Đã đeo danh hiệu Dũng Sĩ Lôi Đài"]);
    assert_eq!((info(&got).title, info(&got).title_until), (726, u726));
    assert_eq!((book(&got).worn, book(&got).rows), (726, both.clone()));
    assert_eq!(look_of(&mut rb).await, (ia, 726));
    for (title, say) in [
        (725, "Bạn chưa có danh hiệu Đấu Trường Quý Quân"),
        (1, "Không có danh hiệu này"),
        (u16::MAX, "Không có danh hiệu này"),
    ] {
        let got = exchange(&mut ra, &mut wa, c2s::TITLE_WEAR, &wear(title)).await;
        assert_eq!(notices(&got), [say]);
        assert!(!has(&got, s2c::CHARACTER_INFO) && !has(&got, s2c::TITLES));
    }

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

    // Đăng nhập lại: còn danh hiệu đang đeo, hạn, danh vọng và cả sổ (lưu trong kho).
    drop((ra, wa));
    let (mut ra, mut wa) = login(addr, &ua).await;
    let i = enter(&mut ra, &mut wa).await;
    assert_eq!(
        (i.title, i.title_until, i.character.fame),
        (726, u726, 1234)
    );
    let p = store.player(ia).await.unwrap().unwrap().1;
    assert_eq!(
        (p.character.title, p.character.title_until, p.character.fame),
        (726, u726, 1234)
    );
    let stored = |p: &Player| -> Vec<(u16, u64)> {
        p.titles.iter().map(|t| (t.title as u16, t.until)).collect()
    };
    assert_eq!(stored(&p), both);
    let got = exchange(&mut ra, &mut wa, c2s::TITLES, &[]).await;
    assert_eq!((book(&got).worn, book(&got).rows), (726, both.clone()));
    // B thấy A vào lại (PlayerEnter); bỏ các gói đó để lần đọc sau là gói của lúc hết hạn.
    ping(&mut rb, &mut wb).await;

    // Cả hai đổi sang khu 3 trước giờ hết hạn: đồng hồ hết hạn của kết nối không mất khi đổi khu.
    for (r, w) in [(&mut ra, &mut wa), (&mut rb, &mut wb)] {
        let got = exchange(r, w, c2s::ZONE_SWITCH, &client::zones::switch(3)).await;
        let (_, zone, _) = client::zones::zone(find(&got, s2c::ZONE)).unwrap();
        assert_eq!(zone, 3);
    }
    // A thấy B vào khu (PlayerEnter); bỏ gói đó.
    ping(&mut ra, &mut wa).await;

    // 723 (không đeo) tới hạn: server tự gửi Titles, không có Notice hay CharacterInfo, dáng không đổi.
    reach(&BOOK_CLOCK, u723, &mut ra, &mut wa).await;
    let got = wait_for(&mut ra, s2c::TITLES).await;
    assert_eq!(opcodes(&got), [s2c::TITLES]);
    assert_eq!(
        book(&got),
        Book {
            now: u723,
            worn: 726,
            rows: vec![(726, u726)]
        }
    );
    assert!(ping(&mut ra, &mut wa).await.is_empty(), "chỉ báo một lần");
    let p = store.player(ia).await.unwrap().unwrap().1;
    assert_eq!(stored(&p), [(726, u726)], "dòng hết hạn đã bị bỏ");
    assert!(
        !has(&ping(&mut rb, &mut wb).await, s2c::PLAYER_LOOK),
        "danh hiệu đang đeo còn hạn: người khác không nhận gì"
    );

    // 726 đang đeo tới hạn: A nhận Notice + CharacterInfo + Titles, B nhận PlayerLook không còn danh hiệu.
    reach(&BOOK_CLOCK, u726, &mut ra, &mut wa).await;
    let got = wait_for(&mut ra, s2c::TITLES).await;
    assert_eq!(
        opcodes(&got),
        [s2c::NOTICE, s2c::CHARACTER_INFO, s2c::TITLES]
    );
    assert_eq!(notices(&got), ["Danh hiệu Dũng Sĩ Lôi Đài đã hết hạn"]);
    assert_eq!((info(&got).title, info(&got).title_until), (0, 0));
    assert_eq!(
        book(&got),
        Book {
            now: u726,
            worn: 0,
            rows: vec![]
        }
    );
    assert_eq!(look_of(&mut rb).await, (ia, 0));
    assert!(ping(&mut ra, &mut wa).await.is_empty(), "chỉ báo một lần");
    let p = store.player(ia).await.unwrap().unwrap().1;
    assert_eq!((p.character.title, p.character.title_until), (0, 0));
    assert!(p.titles.is_empty());

    // Hết hạn lúc offline: vào game không có danh hiệu, rồi được báo ngay và sổ sạch.
    drop((ra, wa));
    let gone = book_clock() - 1;
    edit(&store, &ua, move |p| {
        (p.character.title, p.character.title_until) = (724, gone);
        p.titles = vec![OwnedTitle {
            title: 724,
            until: gone,
        }];
    })
    .await;
    let (mut ra, mut wa) = login(addr, &ua).await;
    let i = enter(&mut ra, &mut wa).await;
    assert_eq!((i.title, i.title_until), (0, 0));
    let got = wait_for(&mut ra, s2c::TITLES).await;
    assert_eq!(notices(&got), ["Danh hiệu Đấu Trường Á Quân đã hết hạn"]);
    assert_eq!((book(&got).worn, book(&got).rows), (0, vec![]));
    let p = store.player(ia).await.unwrap().unwrap().1;
    assert!(p.character.title == 0 && p.titles.is_empty());

    // Gói sai bố cục: Error rồi đóng kết nối (không phải Notice).
    client::write_frame(&mut wb, c2s::TITLE_WEAR, &[1])
        .await
        .unwrap();
    wait_for(&mut rb, s2c::ERROR).await;
}

#[tokio::test]
async fn the_title_book_is_worn_unworn_seen_by_others_kept_and_expires_on_time() {
    title_flow(Arc::new(MemoryStore::default()), "mem").await;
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
    title_flow(Arc::new(pg), &tag.to_string()).await;
}

/// Thế giới mẫu: Lợn Rừng (mob 1) không đánh, đủ máu để trận kéo dài vài nước; thêm thẻ 726 của world.toml.
fn fight_world() -> Catalog {
    let mut cat = Catalog::sample();
    let full = Catalog::builtin();
    cat.items.extend(full.item(726).cloned());
    cat.arena.titles = full
        .arena
        .titles
        .iter()
        .filter(|c| c.item == 726)
        .cloned()
        .collect();
    cat.start = Start {
        map: 2,
        x: 780,
        y: 400,
    };
    let m = cat.mobs.iter_mut().find(|m| m.id == 1).unwrap();
    (m.hp, m.attack) = (150, 0);
    m.drops.clear();
    cat.drop_bands.clear();
    cat.welfare = Default::default();
    cat.level_mails.clear();
    cat
}

#[tokio::test]
async fn a_title_that_expires_in_battle_leaves_the_look_at_once_and_is_told_after_the_battle() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), fight_world(), fixed_day, |s| {
        s.with_clock(fight_clock)
    })
    .await;
    let (mut ra, mut wa) = new_player(addr, "dh_tran_a", "DhTranA").await;
    let (mut rb, mut wb) = new_player(addr, "dh_tran_b", "DhTranB").await;
    let ia = edit(&store, "dh_tran_a", |p| p.bag.push(card(40, 726))).await;
    ping(&mut rb, &mut wb).await;
    let got = exchange(&mut ra, &mut wa, c2s::USE_ITEM, &client::use_item(40)).await;
    let until = info(&got).title_until;
    assert_eq!(until, T0 + 30 * DAY_MS);
    assert_eq!(look_of(&mut rb).await, (ia, 726));

    // Vào trận rồi tới hạn: B thấy A mất danh hiệu ngay, A chưa nhận gì; Đeo / Tháo trong trận bị từ chối.
    let got = exchange(&mut ra, &mut wa, c2s::CHALLENGE, &client::challenge(1)).await;
    let board = client::battle_start(find(&got, s2c::BATTLE_START))
        .unwrap()
        .board;
    FIGHT_CLOCK.store(until - LEAD, Ordering::SeqCst);
    assert!(ping(&mut ra, &mut wa).await.is_empty());
    FIGHT_CLOCK.store(until, Ordering::SeqCst);
    assert_eq!(look_of(&mut rb).await, (ia, 0));
    let got = ping(&mut ra, &mut wa).await;
    assert!(got.is_empty(), "giữa trận: {:?}", opcodes(&got));
    let off = client::titles::title_wear(0);
    let got = exchange(&mut ra, &mut wa, c2s::TITLE_WEAR, &off).await;
    assert_eq!(notices(&got), ["Đang trong trận"]);
    // Xin sổ thì được (chỉ đọc): danh hiệu hết hạn không còn trong gói.
    let got = exchange(&mut ra, &mut wa, c2s::TITLES, &[]).await;
    assert_eq!((book(&got).worn, book(&got).rows), (0, vec![]));

    // Hết trận: Notice hết hạn, CharacterInfo không còn danh hiệu, Titles rỗng; B không nhận PlayerLook lần hai.
    let got = fight_to_the_end(&mut ra, &mut wa, board).await;
    assert!(has(&got, s2c::BATTLE_END));
    assert!(
        notices(&got).contains(&"Danh hiệu Dũng Sĩ Lôi Đài đã hết hạn".to_string()),
        "{:?}",
        notices(&got)
    );
    let last = got
        .iter()
        .rev()
        .find(|f| f.opcode == s2c::CHARACTER_INFO)
        .unwrap();
    let i = client::character_info(&last.payload).unwrap();
    assert_eq!((i.title, i.title_until), (0, 0));
    assert_eq!((book(&got).worn, book(&got).rows), (0, vec![]));
    assert!(ping(&mut ra, &mut wa).await.is_empty(), "chỉ báo một lần");
    let p = store.player(ia).await.unwrap().unwrap().1;
    assert!(p.character.title == 0 && p.titles.is_empty());
    assert!(!has(&ping(&mut rb, &mut wb).await, s2c::PLAYER_LOOK));
}

/// Trận Khiêu chiến cũng là "trong trận": danh hiệu đang đeo của A hết hạn giữa trận thì người cùng khu (C) thấy mất ngay,
/// A chỉ nhận Notice, CharacterInfo, Titles sau khi trận kết thúc (B đầu hàng), và danh hiệu không đeo hết hạn cùng lúc
/// cũng rời sổ ở lần đó.
#[tokio::test]
async fn a_title_that_expires_in_a_duel_is_told_after_the_duel() {
    use game_core::arena::Flags;
    use game_server::client::arena as ac;

    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let mut cat = world();
    cat.arena.duel_level = 1;
    let addr = start(store.clone(), cat, fixed_day, |s| s.with_clock(duel_clock)).await;
    let (mut ra, mut wa) = new_player(addr, "dh_dau_a", "DhDauA").await;
    let (mut rb, mut wb) = new_player(addr, "dh_dau_b", "DhDauB").await;
    let (mut rc, mut wc) = new_player(addr, "dh_dau_c", "DhDauC").await;
    let until = T0 + 30 * DAY_MS;
    // A có thẻ 726 và sẵn danh hiệu 723 (không đeo) hết hạn cùng lúc với 726.
    let ia = edit(&store, "dh_dau_a", move |p| {
        p.bag.push(card(40, 726));
        p.titles.push(OwnedTitle { title: 723, until });
    })
    .await;
    ping(&mut rc, &mut wc).await;
    let got = exchange(&mut ra, &mut wa, c2s::USE_ITEM, &client::use_item(40)).await;
    assert_eq!(info(&got).title_until, until);
    assert_eq!(book(&got).rows.len(), 2);
    assert_eq!(look_of(&mut rc).await, (ia, 726));

    // A mời, B đồng ý: cả hai vào trận.
    let invite = ac::invite("DhDauB", Flags::default());
    exchange(&mut ra, &mut wa, c2s::DUEL_INVITE, &invite).await;
    let got = wait_for(&mut rb, s2c::DUEL_INVITED).await;
    let inv = ac::invited(&got.last().unwrap().payload).unwrap();
    let got = exchange(
        &mut rb,
        &mut wb,
        c2s::DUEL_ANSWER,
        &ac::answer(inv.id, true),
    )
    .await;
    assert!(has(&got, s2c::DUEL_START), "{:?}", opcodes(&got));
    wait_for(&mut ra, s2c::DUEL_START).await;

    // Tới hạn giữa trận: C thấy A mất danh hiệu ngay, A chưa nhận Notice, CharacterInfo hay Titles.
    DUEL_CLOCK.store(until - LEAD, Ordering::SeqCst);
    ping(&mut ra, &mut wa).await;
    DUEL_CLOCK.store(until, Ordering::SeqCst);
    assert_eq!(look_of(&mut rc).await, (ia, 0));
    let got = ping(&mut ra, &mut wa).await;
    assert!(
        !has(&got, s2c::NOTICE) && !has(&got, s2c::CHARACTER_INFO) && !has(&got, s2c::TITLES),
        "giữa trận: {:?}",
        opcodes(&got)
    );
    let off = client::titles::title_wear(0);
    let got = exchange(&mut ra, &mut wa, c2s::TITLE_WEAR, &off).await;
    assert_eq!(notices(&got), ["Đang trong trận"]);

    // B đầu hàng: A nhận kết quả trận rồi Notice hết hạn, CharacterInfo không còn danh hiệu, Titles rỗng (cả 723).
    let got = exchange(&mut rb, &mut wb, c2s::FLEE, &[]).await;
    assert!(has(&got, s2c::BATTLE_END), "{:?}", opcodes(&got));
    let got = wait_for(&mut ra, s2c::TITLES).await;
    assert!(has(&got, s2c::BATTLE_END), "{:?}", opcodes(&got));
    assert_eq!(notices(&got), ["Danh hiệu Dũng Sĩ Lôi Đài đã hết hạn"]);
    let last = got
        .iter()
        .rev()
        .find(|f| f.opcode == s2c::CHARACTER_INFO)
        .unwrap();
    let i = client::character_info(&last.payload).unwrap();
    assert_eq!((i.title, i.title_until), (0, 0));
    assert_eq!((book(&got).worn, book(&got).rows), (0, vec![]));
    let got = ping(&mut ra, &mut wa).await;
    assert!(
        !has(&got, s2c::TITLES) && !has(&got, s2c::NOTICE),
        "chỉ báo một lần: {:?}",
        opcodes(&got)
    );
    let p = store.player(ia).await.unwrap().unwrap().1;
    assert!(p.character.title == 0 && p.titles.is_empty());
    assert!(!has(&ping(&mut rc, &mut wc).await, s2c::PLAYER_LOOK));
}
