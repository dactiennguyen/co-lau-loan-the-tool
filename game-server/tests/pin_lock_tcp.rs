//! Khoá đồ qua TCP (`docs/rules/pin-lock.md`): đang khoá thì mọi việc mất đồ hay tiền bị từ chối và client được bảo hiện ô nhập
//! mã; đánh quái, dùng bình, sửa bằng búa, mặc đồ vẫn được. Nhập sai, máy khác, hết giờ, quên mã. Cả trên PostgreSQL.

mod common;

use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::{Arc, Mutex};

use common::*;
use game_core::data::{Catalog, Start};
use game_core::model::BagItem;
use game_protocol::{c2s, s2c, Frame};
use game_server::client;
use game_server::client::device::{device_report, Machine};
use game_server::client::pin_lock::{op as lock_op, StateInfo as LockInfo};
use game_server::client::stash::StashInfo;
use game_server::email::{self, KeyChange, MailSender, OutMail};
use game_server::Shared;
use game_storage::{BoxFuture, MemoryStore, PgStore, Store};

const KEEPER: u32 = 104;
const SWORD: u32 = 738;
const HAMMER: u32 = 10002;
const EGG: u32 = 10003;

fn world() -> Catalog {
    let mut cat = Catalog::builtin();
    let npc = cat.npc(KEEPER).unwrap();
    cat.start = Start {
        map: npc.map,
        x: npc.x,
        y: npc.y,
    };
    cat
}

fn info(got: &[Frame]) -> StashInfo {
    client::stash::stash(find(got, s2c::STASH)).unwrap()
}

fn lock(got: &[Frame]) -> LockInfo {
    client::pin_lock::state(find(got, s2c::PIN_LOCK)).unwrap()
}

fn notices(got: &[Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .into_iter()
        .map(|p| client::notice(p).unwrap())
        .collect()
}

fn slots(i: &StashInfo) -> Vec<(u8, u32, u16)> {
    i.rows
        .iter()
        .map(|r| (r.item.slot, r.item.item_id, r.item.qty))
        .collect()
}

fn has(got: &[Frame], opcode: u16) -> bool {
    got.iter().any(|f| f.opcode == opcode)
}

/// Hai test của `lock_flow` cùng vặn một đồng hồ: chạy lần lượt.
static TURN: tokio::sync::Mutex<()> = tokio::sync::Mutex::const_new(());
static CLOCK: AtomicU64 = AtomicU64::new(1_800_000_000_000);

const MINUTE: u64 = 60_000;
const HOUR: u64 = 60 * MINUTE;

fn clock() -> u64 {
    CLOCK.load(Ordering::SeqCst)
}

fn later(ms: u64) {
    CLOCK.fetch_add(ms, Ordering::SeqCst);
}

#[derive(Default)]
struct Fake(Mutex<Vec<OutMail>>);

impl MailSender for Fake {
    fn send<'a>(
        &'a self,
        _key: &'a str,
        _from: &'a str,
        mail: &'a OutMail,
    ) -> BoxFuture<'a, Result<(), String>> {
        self.0.lock().unwrap().push(mail.clone());
        Box::pin(async { Ok(()) })
    }
}

impl Fake {
    /// Mã trong thư cuối.
    fn code(&self) -> String {
        let mails = self.0.lock().unwrap();
        let t = &mails.last().unwrap().text;
        let at = t.find("là:").unwrap() + "là:".len();
        t[at..].trim_start().chars().take(6).collect()
    }

    fn count(&self) -> usize {
        self.0.lock().unwrap().len()
    }
}

/// Vào game rồi báo máy `id`, như client làm vài giây sau khi vào.
async fn enter_on(
    addr: std::net::SocketAddr,
    user: &str,
    id: &str,
) -> (
    tokio::net::tcp::OwnedReadHalf,
    tokio::net::tcp::OwnedWriteHalf,
) {
    let (mut r, mut w) = login(addr, user).await;
    enter(&mut r, &mut w).await;
    exchange(&mut r, &mut w, c2s::DEVICE_REPORT, &report_of(id)).await;
    (r, w)
}

fn report_of(id: &str) -> Vec<u8> {
    let machine = Machine {
        model: "Pixel 8",
        os: "Android 15",
        id: &id.repeat(32),
    };
    device_report(1, 0, 7, "0.1.152", machine, &[])
}

async fn lock_flow(store: Arc<dyn Store>, tag: &str) {
    let _turn = TURN.lock().await;
    let held: Arc<Mutex<Option<Shared>>> = Arc::default();
    let keep = held.clone();
    let addr = start(store.clone(), world(), fixed_day, move |mut s| {
        s.clock = clock;
        *keep.lock().unwrap() = Some(s.clone());
        s
    })
    .await;
    let user = format!("kd_{tag}");
    drop(new_player(addr, &user, &format!("Kd{tag}")).await);
    let id = store.character(&user).await.unwrap().unwrap().id;
    let pile = BagItem {
        slot: 0,
        item_id: 0,
        qty: 10,
        ..Default::default()
    };
    let put = move |p: &mut game_core::model::Player| {
        p.stash = vec![pile];
        p.bag = vec![BagItem { qty: 5, ..pile }];
    };
    store.update_player(id, Box::new(put)).await.unwrap();

    // Lúc vào game client biết ngay trạng thái.
    let (mut r, mut w) = login(addr, &user).await;
    let l = lock(&exchange(&mut r, &mut w, c2s::ENTER_GAME, &[]).await);
    assert_eq!((l.what, l.ok, l.state, l.auto_minutes), (0, true, 0, 480));
    drop((r, w));

    let (mut r, mut w) = enter_on(addr, &user, "a").await;
    macro_rules! ask {
        ($what:expr, $texts:expr) => {
            lock(&exchange(&mut r, &mut w, c2s::PIN_LOCK, &lock_op($what, $texts)).await)
        };
    }
    let take = client::stash::withdraw(0, 0, 1);

    // Chưa đặt mã: không có gì để mở. Mã dễ đoán không đặt được. Đặt xong thì mở 8 giờ trên máy này.
    assert_eq!(ask!(1, &["2580"]).text, "Chưa đặt mã khoá đồ");
    let l = ask!(3, &["1234"]);
    assert!(!l.ok && l.state == 0, "{l:?}");
    let l = ask!(3, &["2580"]);
    assert!(l.ok && l.state == 2 && l.open_secs == 8 * 3600, "{l:?}");
    let got = exchange(&mut r, &mut w, c2s::STASH, &take).await;
    assert!(notices(&got).is_empty() && !has(&got, s2c::PIN_LOCK));
    assert_eq!(slots(&info(&got)), [(0, 0, 9)]);

    // Khoá ngay: không lấy ra được, vẫn cất và sắp xếp được.
    let l = ask!(2, &[]);
    assert!(l.ok && l.state == 1 && l.tries == 5, "{l:?}");
    let got = exchange(&mut r, &mut w, c2s::STASH, &take).await;
    assert_eq!(
        opcodes(&got),
        [s2c::PIN_LOCK, s2c::NOTICE, s2c::STASH],
        "client biết hiện ô nhập mã, kho vẫn đúng"
    );
    let l = lock(&got);
    assert_eq!((l.what, l.ok, l.state), (0, false, 1));
    assert_eq!(notices(&got), ["Đồ đang khoá, hãy nhập mã 4 số để mở"]);
    assert_eq!(slots(&info(&got)), [(0, 0, 9)]);
    let put = client::stash::deposit(0, 0, 1);
    let got = exchange(&mut r, &mut w, c2s::STASH, &put).await;
    assert_eq!(slots(&info(&got)), [(0, 0, 10)]);
    let got = exchange(&mut r, &mut w, c2s::STASH, &client::stash::sort()).await;
    assert!(notices(&got).is_empty());

    // Sai: đếm cả khi đăng nhập lại. Đúng: mở, tính lại từ đầu.
    assert_eq!(ask!(1, &["0001"]).tries, 4);
    drop((r, w));
    let (mut r, mut w) = enter_on(addr, &user, "a").await;
    macro_rules! ask {
        ($what:expr, $texts:expr) => {
            lock(&exchange(&mut r, &mut w, c2s::PIN_LOCK, &lock_op($what, $texts)).await)
        };
    }
    assert_eq!(ask!(1, &["0001"]).tries, 3);
    let l = ask!(1, &["2580"]);
    assert!(l.ok && l.state == 2 && l.tries == 5, "{l:?}");

    // Đăng nhập lại trên máy cũ: vẫn mở. Máy khác: khoá.
    drop((r, w));
    let (mut r, mut w) = enter_on(addr, &user, "a").await;
    let got = exchange(&mut r, &mut w, c2s::STASH, &take).await;
    assert!(notices(&got).is_empty());
    drop((r, w));
    let (mut r, mut w) = enter_on(addr, &user, "b").await;
    let got = exchange(&mut r, &mut w, c2s::STASH, &take).await;
    assert_eq!(lock(&got).state, 1);
    drop((r, w));

    // Mở khi chưa báo máy: chỉ mở trong phiên đó, đăng nhập lại mà chưa báo máy là khoá. Báo máy trong cùng phiên thì mở trên máy đó.
    for report in [false, true] {
        let (mut r, mut w) = login(addr, &user).await;
        enter(&mut r, &mut w).await;
        let got = exchange(&mut r, &mut w, c2s::STASH, &take).await;
        assert_eq!(lock(&got).state, 1, "chưa biết máy là khoá");
        let got = exchange(&mut r, &mut w, c2s::PIN_LOCK, &lock_op(1, &["2580"])).await;
        assert_eq!(lock(&got).state, 2);
        if report {
            let got = exchange(&mut r, &mut w, c2s::DEVICE_REPORT, &report_of("a")).await;
            assert_eq!(lock(&got).state, 2);
        }
    }

    // Hết 8 giờ thì tự khoá, kể cả khi đang ở trong game.
    let (mut r, mut w) = enter_on(addr, &user, "a").await;
    let got = exchange(&mut r, &mut w, c2s::STASH, &put).await;
    assert!(notices(&got).is_empty());
    let got = exchange(&mut r, &mut w, c2s::STASH, &take).await;
    assert!(notices(&got).is_empty(), "mở từ phiên trước, cùng máy");
    later(8 * HOUR);
    let got = exchange(&mut r, &mut w, c2s::STASH, &take).await;
    assert_eq!(lock(&got).state, 1);
    macro_rules! ask {
        ($what:expr, $texts:expr) => {
            lock(&exchange(&mut r, &mut w, c2s::PIN_LOCK, &lock_op($what, $texts)).await)
        };
    }

    // Đổi và bỏ khoá đều hỏi mã đang dùng.
    let l = ask!(4, &["0001", "7391"]);
    assert!(!l.ok && l.tries == 4, "{l:?}");
    assert!(ask!(4, &["2580", "7391"]).ok);
    assert!(!ask!(5, &["2580"]).ok);

    // Năm lần sai liền: chặn 15 phút, mã đúng cũng không được.
    for left in [3, 2, 1] {
        assert_eq!(ask!(1, &["0001"]).tries, left);
    }
    let l = ask!(1, &["0001"]);
    assert_eq!((l.ok, l.blocked_secs), (false, 15 * 60));
    assert!(!ask!(1, &["7391"]).ok);

    // Quên mã: chưa xác minh Gmail thì không xin được.
    let l = ask!(6, &[]);
    assert!(!l.ok && l.email.is_empty(), "{l:?}");
    let shared = held.lock().unwrap().clone().unwrap();
    let mails = Arc::new(Fake::default());
    shared.email.set_sender(mails.clone());
    let key = KeyChange::Set("re_test_123456789".into());
    email::set_settings(&shared, true, "no-reply@anhhungloanthe.com", key, "admin")
        .await
        .unwrap();
    // Gmail xác minh sau khi đặt mã: có thể là của người lấy được mật khẩu, nên không gửi mã.
    let verify = |on: bool, now: u64| {
        let (shared, user) = (shared.clone(), user.clone());
        async move {
            game_server::verify::set_by_admin(&shared, &user, on, now)
                .await
                .unwrap()
        }
    };
    verify(true, clock() + 1).await;
    let l = ask!(6, &[]);
    assert!(
        !l.ok && l.email.is_empty() && l.text.contains("xác minh sau"),
        "{l:?}"
    );
    assert_eq!(mails.count(), 0);
    verify(false, clock()).await;
    verify(true, 1).await;
    let l = ask!(6, &[]);
    assert!(l.ok && l.resend_secs == 60, "{l:?}");
    assert!(l.email.ends_with("•••@gmail.com"), "{l:?}");
    assert!(!ask!(6, &[]).ok, "chưa hết giờ chờ");
    assert_eq!(mails.count(), 1);
    assert!(!ask!(7, &["000000", "4826"]).ok);
    let code = mails.code();
    // Mã kho mới hỏng thì không mất mã trong thư. Đặt lại xong hết bị chặn.
    assert!(!ask!(7, &[&code, "1111"]).ok);
    let l = ask!(7, &[&code, "4826"]);
    assert!(l.ok && l.state == 2 && l.blocked_secs == 0, "{l:?}");
    assert!(!ask!(7, &[&code, "5937"]).ok, "mã chỉ dùng một lần");

    // Người chơi tự chọn giờ tự khoá, hay tắt: có mã mới đổi được, còn nguyên sau khi đăng nhập lại.
    macro_rules! auto {
        ($pin:expr, $minutes:expr) => {
            lock(
                &exchange(
                    &mut r,
                    &mut w,
                    c2s::PIN_LOCK,
                    &client::pin_lock::auto($pin, $minutes),
                )
                .await,
            )
        };
    }
    let l = auto!("0001", 0);
    assert!(!l.ok && l.auto_minutes == 480, "{l:?}");
    let l = auto!("4826", 15);
    assert_eq!((l.ok, l.open_secs, l.auto_minutes), (true, 15 * 60, 15));
    later(15 * MINUTE);
    assert_eq!(ask!(2, &[]).state, 1);
    assert!(ask!(1, &["4826"]).text.contains("15 phút"));
    let l = auto!("4826", 0);
    assert_eq!(
        (l.ok, l.state, l.open_secs, l.auto_minutes),
        (true, 2, 0, 0)
    );
    later(30 * 24 * HOUR);
    drop((r, w));
    let (mut r, mut w) = enter_on(addr, &user, "a").await;
    macro_rules! ask {
        ($what:expr, $texts:expr) => {
            lock(&exchange(&mut r, &mut w, c2s::PIN_LOCK, &lock_op($what, $texts)).await)
        };
    }
    let got = exchange(&mut r, &mut w, c2s::STASH, &take).await;
    assert!(notices(&got).is_empty(), "tắt tự khoá thì vẫn mở");

    let l = ask!(5, &["4826"]);
    assert!(l.ok && l.state == 0, "{l:?}");
    assert!(store
        .character(&user)
        .await
        .unwrap()
        .unwrap()
        .pin_lock
        .is_none());

    // Quản trị viên gỡ: client đang online biết ngay.
    game_server::admin_support::pin_lock_removed(&shared, id);
    let l = lock(&exchange(&mut r, &mut w, c2s::STASH, &client::stash::sort()).await);
    assert_eq!((l.what, l.ok, l.state), (0, true, 0));

    // Gói sai bố cục: đóng kết nối như mọi gói.
    let got = call(&mut r, &mut w, c2s::PIN_LOCK, &[9]).await;
    assert_eq!(got.opcode, s2c::ERROR);
}

/// Đang khoá: từng việc mất đồ hay tiền bị từ chối, không đổi gì; việc của tự động vẫn chạy.
#[tokio::test]
async fn locked_items_stay_and_auto_still_works() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(), fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "kd_gate", "KdGate").await;
    let id = store.character("kd_gate").await.unwrap().unwrap().id;
    let put = |p: &mut game_core::model::Player| {
        let it = |slot: u8, item_id: u32, qty: u16, durability: u32| BagItem {
            slot,
            item_id,
            qty,
            durability,
            ..Default::default()
        };
        p.bag = vec![
            it(0, SWORD, 1, 9),
            it(1, HAMMER, 20, 0),
            it(2, 0, 5, 0),
            it(3, EGG, 2, 0),
        ];
        p.character.xu = 1_000_000;
        p.character.xu_khoa = 10_000;
        p.character.kim = 1_000;
        p.character.hp = 1;
    };
    store.update_player(id, Box::new(put)).await.unwrap();
    let set = exchange(&mut r, &mut w, c2s::PIN_LOCK, &lock_op(3, &["2580"])).await;
    assert!(lock(&set).ok);
    exchange(&mut r, &mut w, c2s::PIN_LOCK, &lock_op(2, &[])).await;
    let before = store.player(id).await.unwrap().unwrap().1;

    let pair = [0, 1, 0];
    let mail = client::mailsend::mail_send("Ai", "Chào", "", &[]);
    let duel = |prize: bool| {
        let flags = game_core::arena::Flags {
            watch: true,
            no_skills: false,
        };
        if prize {
            client::arena::invite_prize("Ai", flags, 0, 100)
        } else {
            client::arena::invite("Ai", flags)
        }
    };
    let held: Vec<(u16, Vec<u8>)> = vec![
        (c2s::SELL, client::sell(KEEPER, 0, 1)),
        (c2s::DROP_ITEM, client::drop_item(0)),
        (c2s::BUY, vec![0; 11]),
        (c2s::MARKET_SELL, client::market_sell(0, 1, 5_000, 0)),
        (c2s::MARKET_BUY, vec![0; 8]),
        (c2s::MARKET_EXTEND, vec![0; 8]),
        (c2s::MAIL_SEND, mail),
        (c2s::SMITH_UPGRADE, pair.to_vec()),
        (c2s::SMITH_FUSE, pair.to_vec()),
        (c2s::SMITH_SPLIT, pair.to_vec()),
        (c2s::SMITH_TRANSMUTE, pair.to_vec()),
        (c2s::KIM_EXCHANGE, vec![0; 5]),
        (c2s::SMITH_REELEMENT, pair.to_vec()),
        (c2s::SMITH_RING_MERGE, pair.to_vec()),
        (c2s::SMITH_SPIRIT, pair.to_vec()),
        (c2s::SMITH_CHARM, pair.to_vec()),
        (c2s::SMITH_GEAR_WASH, pair.to_vec()),
        (c2s::CRAFT, vec![0; 4]),
        (c2s::OPEN_ITEM, vec![0]),
        // Sử dụng trứng là đập trứng.
        (c2s::USE_ITEM, client::use_item(3)),
        (c2s::LUCKY_FLIP, vec![0, 0]),
        (c2s::SNOW, vec![3, 0, 1]),
        (c2s::STASH, client::stash::withdraw(0, 0, 1)),
        (c2s::CLAN, vec![20, 0, 0, 0, 100]),
        (c2s::DUEL_INVITE, duel(true)),
    ];
    for (op, body) in held {
        let got = exchange(&mut r, &mut w, op, &body).await;
        let l = lock(&got);
        assert_eq!((l.what, l.ok, l.state), (0, false, 1), "gói {op}");
        assert_eq!(
            notices(&got),
            ["Đồ đang khoá, hãy nhập mã 4 số để mở"],
            "gói {op}"
        );
        let wait = match op {
            c2s::MAIL_SEND => Some(s2c::MAIL_SEND_RESULT),
            c2s::LUCKY_FLIP => Some(s2c::LUCKY_RESULT),
            c2s::SNOW => Some(s2c::SNOW_INFO),
            c2s::STASH => Some(s2c::STASH),
            _ => None,
        };
        assert!(
            wait.is_none_or(|x| has(&got, x)),
            "gói {op}: client hết chờ"
        );
    }
    let after = store.player(id).await.unwrap().unwrap().1;
    assert_eq!(
        (&after.bag, after.character.xu),
        (&before.bag, before.character.xu)
    );
    assert_eq!(
        (after.character.kim, after.character.xu_khoa),
        (before.character.kim, before.character.xu_khoa)
    );

    // Việc của tự động và việc không mất gì.
    let free: Vec<(u16, Vec<u8>)> = vec![
        (c2s::REPAIR, client::repair(1, 0)),
        (c2s::USE_ITEM, client::use_item(2)),
        (c2s::SORT_BAG, vec![]),
        (c2s::STASH, client::stash::deposit(2, 0, 1)),
        (c2s::DUEL_INVITE, duel(false)),
    ];
    for (op, body) in free {
        let got = exchange(&mut r, &mut w, op, &body).await;
        assert!(!has(&got, s2c::PIN_LOCK), "gói {op}: {:?}", notices(&got));
    }
    let after = store.player(id).await.unwrap().unwrap().1;
    let sword = after.bag.iter().find(|b| b.item_id == SWORD).unwrap();
    assert!(sword.durability > 9, "búa sửa được khi đang khoá");
    let hammers = |p: &game_core::model::Player| {
        let of = p.bag.iter().filter(|b| b.item_id == HAMMER);
        of.map(|b| b.qty).sum::<u16>()
    };
    assert!(hammers(&after) < hammers(&before));
    assert!(after.character.hp > 1, "bình máu dùng được khi đang khoá");

    // Mở khoá thì làm được lại.
    let l = lock(&exchange(&mut r, &mut w, c2s::PIN_LOCK, &lock_op(1, &["2580"])).await);
    assert!(l.ok && l.state == 2, "{l:?}");
    let slot = after.bag.iter().find(|b| b.item_id == SWORD).unwrap().slot;
    let got = exchange(&mut r, &mut w, c2s::DROP_ITEM, &client::drop_item(slot)).await;
    assert!(!has(&got, s2c::PIN_LOCK));
    let after = store.player(id).await.unwrap().unwrap().1;
    assert!(after.bag.iter().all(|b| b.item_id != SWORD));
    let egg = after.bag.iter().find(|b| b.item_id == EGG).unwrap().slot;
    let got = exchange(&mut r, &mut w, c2s::USE_ITEM, &client::use_item(egg)).await;
    assert!(has(&got, s2c::OPEN_RESULT), "{:?}", notices(&got));
}

#[tokio::test]
async fn the_lock_over_tcp() {
    lock_flow(Arc::new(MemoryStore::default()), "mem").await;
}

#[tokio::test]
async fn the_lock_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let tag = game_core::common::time::now_ms() % 1_000_000;
    let store = PgStore::connect_with(&url, 2).await.unwrap();
    let store: Arc<dyn Store> = Arc::new(store);
    lock_flow(store, &tag.to_string()).await;
}
