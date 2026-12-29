//! Dừng server có trật tự (README.md, mục "Dừng server"; `game_server::shutdown`): thôi nhận kết nối, mọi kết nối rời game
//! như thường (vị trí, phút online đã lưu) rồi bị đóng không kèm gói Kicked hay Error (client tự nối lại), lịch sử ghi nốt
//! trước khi `serve` trả về. Trận
//! khiêu chiến dở dang lúc dừng thì huỷ: phần thưởng hoàn cả hai, không ai thắng thua, trận xếp hạng không ghi điểm.

mod common;

use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::arena::Flags;
use game_core::data::{Catalog, Start};
use game_core::history::SessionEnd;
use game_core::model::Player;
use game_protocol::{c2s, s2c, FrameError};
use game_server::client::{self, arena as ac, read_frame};
use game_server::{serve, Shared, Stop};
use game_storage::{LoginFilter, MemoryStore, PgStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};
use tokio::net::{TcpListener, TcpStream};

/// Câu ghi vào lịch sử đăng nhập lúc server dừng (`protocol.maintenance`), không gửi cho client.
const MAINTENANCE: &str = "Server bảo trì, vui lòng đăng nhập lại sau ít phút";

/// 20/11/2026 10:00 giờ Việt Nam.
const T: u64 = 1_795_143_600_000;
/// Người chơi online chừng này trước khi server dừng.
const ONLINE_SECS: u64 = 90;
/// Hạn của mỗi bước chờ trong test; server dừng xong sớm hơn nhiều (không kết nối nào treo).
const SOON: Duration = Duration::from_secs(60);

/// Mỗi test một đồng hồ giả: các test trong file chạy song song.
static CLOCK_MEMORY: AtomicU64 = AtomicU64::new(T);
static CLOCK_PG: AtomicU64 = AtomicU64::new(T);

fn clock_memory() -> u64 {
    CLOCK_MEMORY.load(Ordering::SeqCst)
}

fn clock_pg() -> u64 {
    CLOCK_PG.load(Ordering::SeqCst)
}

async fn player(store: &dyn Store, id: i64) -> Player {
    let got = Arc::new(std::sync::Mutex::new(None));
    let out = got.clone();
    store
        .update_player(
            id,
            Box::new(move |p| *out.lock().unwrap() = Some(p.clone())),
        )
        .await
        .unwrap();
    let p = got.lock().unwrap().take();
    p.unwrap()
}

/// Đọc tới lúc server đóng kết nối; không được có gói Kicked hay Error (client coi hai gói đó là "bị chặn" và không tự nối
/// lại, đóng không kèm câu thì client coi là đứt mạng và nối lại khi server mới lên).
async fn closed_without_kick(r: &mut OwnedReadHalf) {
    let read = async {
        loop {
            match read_frame(r).await {
                Ok(f) => {
                    assert_ne!(f.opcode, s2c::KICKED, "dừng server không gửi Kicked");
                    assert_ne!(f.opcode, s2c::ERROR, "dừng server không gửi Error");
                }
                Err(FrameError::Closed | FrameError::Io(_)) => break,
                Err(e) => panic!("khung sai trước khi đóng: {e:?}"),
            }
        }
    };
    tokio::time::timeout(SOON, read)
        .await
        .expect("server phải đóng kết nối")
}

async fn flow(store: Arc<dyn Store>, tag: &str, clock: &'static AtomicU64, now: fn() -> u64) {
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addr = listener.local_addr().unwrap();
    let shared = Shared::with_today(store.clone(), fixed_day)
        .with_walk_speed(u32::MAX)
        .with_catalog(Catalog::builtin())
        .with_seed(42)
        .with_clock(now);
    let server = tokio::spawn(serve(listener, shared.clone()));
    let (user, name) = (format!("tatmay_{tag}"), format!("TatMay{tag}"));

    // Một người đang ở trong game và vừa đi (chỗ mới chỉ server giữ, chưa ghi database).
    let (mut r, mut w) = new_player(addr, &user, &name).await;
    let id = store.character(&user).await.unwrap().unwrap().id;
    let before = player(store.as_ref(), id).await;
    let (x, y) = (before.character.x + 40, before.character.y);
    let got = exchange(&mut r, &mut w, c2s::MOVE, &client::move_to(x, y)).await;
    assert!(
        !opcodes(&got).contains(&s2c::POSITION),
        "bước đi phải được nhận"
    );
    let at = player(store.as_ref(), id).await.character;
    assert_eq!((at.x, at.y), (before.character.x, before.character.y));
    // Một kết nối mới Hello (chưa đăng nhập) và một kết nối chưa gửi gì.
    let (mut r2, mut w2) = connect(addr).await;
    call(&mut r2, &mut w2, c2s::HELLO, &client::hello()).await;
    let (mut r3, _w3) = connect(addr).await;
    // Kết nối vừa mở xong phía client có thể chưa được server nhận (`accept`): chờ server đếm đủ ba kết nối, kẻo cổng đóng
    // trước khi nhận nó (kết nối chưa nhận thì bị ngắt, không có ai để báo).
    tokio::time::timeout(SOON, async {
        while shared.shutdown.connections() < 3 {
            tokio::task::yield_now().await;
        }
    })
    .await
    .expect("server nhận đủ ba kết nối");
    assert_eq!(shared.presence.online(), 1);

    clock.fetch_add(ONLINE_SECS * 1000, Ordering::SeqCst);
    assert!(shared.shutdown.stop(Stop::Asked));

    // Mọi kết nối, kể cả chưa vào game, bị đóng không kèm gói Kicked (client tự nối lại).
    for r in [&mut r, &mut r2, &mut r3] {
        closed_without_kick(r).await;
    }
    // Socket chỉ đóng sau khi nhân vật rời game: client thấy đóng (rồi nối lại) thì vị trí đã nằm trong database.
    let at_close = player(store.as_ref(), id).await.character;
    assert_eq!((at_close.x, at_close.y), (x, y), "đóng socket sau khi lưu");
    let stop = tokio::time::timeout(SOON, server)
        .await
        .expect("serve phải trả về")
        .unwrap()
        .unwrap();
    assert_eq!(stop, Stop::Asked);

    // `serve` đã trả về: không chờ gì thêm, mọi thứ phải có sẵn trong database.
    assert_eq!(shared.presence.online(), 0);
    assert_eq!(shared.shutdown.connections(), 0);
    let saved = player(store.as_ref(), id).await;
    assert_eq!(
        (saved.character.x, saved.character.y),
        (x, y),
        "vị trí lúc dừng đã lưu"
    );
    assert_eq!(
        saved.welfare.online_secs as u64, ONLINE_SECS,
        "phút online đã cộng"
    );
    let filter = LoginFilter {
        username: Some(user.clone()),
        ..LoginFilter::default()
    };
    let rows = store.login_log(&filter, 10, 0).await.unwrap().rows;
    let row = rows
        .iter()
        .find(|l| l.character_id == Some(id))
        .unwrap_or_else(|| panic!("phải có dòng đăng nhập đã vào game: {rows:?}"));
    assert_eq!(row.end_reason, Some(SessionEnd::Kicked));
    assert_eq!(row.end_note.as_deref(), Some(MAINTENANCE));
    assert!(row.ended_at.is_some());
    assert_eq!(
        (shared.history.queued(), shared.history.dropped()),
        (0, 0),
        "hàng đợi lịch sử đã ghi hết"
    );
    // Cổng đã đóng: không nhận kết nối mới.
    assert!(TcpStream::connect(addr).await.is_err());
}

#[tokio::test]
async fn stopping_saves_everyone_and_drains_history() {
    flow(
        Arc::new(MemoryStore::default()),
        "m",
        &CLOCK_MEMORY,
        clock_memory,
    )
    .await;
}

#[tokio::test]
async fn stopping_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let store = Arc::new(PgStore::connect(&url).await.unwrap());
    let tag = format!(
        "p{}",
        std::time::SystemTime::now()
            .duration_since(std::time::UNIX_EPOCH)
            .unwrap()
            .as_millis()
            % 100_000
    );
    flow(store, &tag, &CLOCK_PG, clock_pg).await;
}

/// Server đang dừng thì lần dừng thứ hai không đổi lý do, và `serve` vẫn trả về khi không có kết nối nào.
#[tokio::test]
async fn an_idle_server_stops_at_once() {
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let shared = Shared::with_today(Arc::new(MemoryStore::default()), fixed_day)
        .with_catalog(Catalog::sample());
    let server = tokio::spawn(serve(listener, shared.clone()));
    assert!(shared.shutdown.stop(Stop::Asked));
    assert!(!shared.shutdown.stop(Stop::Asked));
    let stop = tokio::time::timeout(SOON, server).await.unwrap().unwrap();
    assert_eq!(stop.unwrap(), Stop::Asked);
}

type Conn = (OwnedReadHalf, OwnedWriteHalf);

/// Thứ Hai 07/12/2026 20:00 giờ Việt Nam: phiên xếp hạng mặc định (thứ Hai–thứ Bảy 20:00, 45 phút) đang mở.
const IN_SESSION: u64 = 1_796_648_400_000 + 60_000;

fn clock_in_session() -> u64 {
    IN_SESSION
}

/// Thế giới thật, nhân vật mới đứng cạnh Vệ Binh Lê Dũng (111) ở M1; lượt dài để không ai lỡ lượt trong lúc test.
fn arena_world() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.start = Start {
        map: 1,
        x: 1183,
        y: 704,
    };
    cat.battle.turn_secs = 60;
    cat.arena.cooldown_secs = 0;
    cat
}

/// Một server trên `store` với thế giới `cat`: địa chỉ, `Shared` (để dừng) và task `serve`.
async fn boot(
    store: Arc<dyn Store>,
    cat: Catalog,
    now: Option<fn() -> u64>,
) -> (
    std::net::SocketAddr,
    Shared,
    tokio::task::JoinHandle<std::io::Result<Stop>>,
) {
    let listener = TcpListener::bind("127.0.0.1:0").await.unwrap();
    let addr = listener.local_addr().unwrap();
    let shared = Shared::with_today(store, fixed_day)
        .with_walk_speed(u32::MAX)
        .with_catalog(cat)
        .with_seed(42);
    let shared = match now {
        Some(f) => shared.with_clock(f),
        None => shared,
    };
    let server = tokio::spawn(serve(listener, shared.clone()));
    (addr, shared, server)
}

/// Tạo nhân vật, đặt cấp và Xu (sau khi phiên tạo nhân vật đã rời game), vào game lại rồi vào Đấu Trường.
async fn fighter(
    store: &dyn Store,
    shared: &Shared,
    addr: std::net::SocketAddr,
    user: &str,
    name: &str,
    xu: u64,
) -> (Conn, i64) {
    let online = shared.presence.online();
    drop(new_player(addr, user, name).await);
    let id = store.character(user).await.unwrap().unwrap().id;
    tokio::time::timeout(SOON, async {
        while shared.presence.online() > online {
            tokio::task::yield_now().await;
        }
    })
    .await
    .expect("phiên tạo nhân vật phải rời game");
    store
        .update_player(
            id,
            Box::new(move |p| (p.character.level, p.character.xu) = (40, xu)),
        )
        .await
        .unwrap();
    let (mut r, mut w) = login(addr, user).await;
    enter(&mut r, &mut w).await;
    // Vệ Binh Lê Dũng (111), dòng 1 "Vào Đấu Trường".
    exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(111)).await;
    let got = exchange(&mut r, &mut w, c2s::NPC_CHOOSE, &client::choose(111, 1)).await;
    assert_eq!(client::map(find(&got, s2c::MAP)).unwrap().id, 29);
    ((r, w), id)
}

/// Đọc tới khi có gói `opcode` (gói server tự gửi).
async fn wait_for(r: &mut OwnedReadHalf, opcode: u16) -> Vec<u8> {
    let read = async {
        loop {
            let f = read_frame(r).await.expect("kết nối còn mở");
            if f.opcode == opcode {
                return f.payload;
            }
        }
    };
    tokio::time::timeout(SOON, read)
        .await
        .unwrap_or_else(|_| panic!("không nhận được gói {opcode}"))
}

/// Dừng server giữa trận của hai người: cả hai bị đóng kết nối (không Kicked), `serve` trả về.
async fn stop_mid_duel(
    shared: &Shared,
    server: tokio::task::JoinHandle<std::io::Result<Stop>>,
    a: &mut Conn,
    b: &mut Conn,
) {
    assert!(shared.shutdown.stop(Stop::Asked));
    for c in [a, b] {
        closed_without_kick(&mut c.0).await;
    }
    let stop = tokio::time::timeout(SOON, server)
        .await
        .expect("serve phải trả về");
    assert_eq!(stop.unwrap().unwrap(), Stop::Asked);
}

/// Server dừng giữa một trận khiêu chiến có phần thưởng: không bên nào bị coi là bỏ trận (kết nối nào rời trước cũng vậy),
/// cả hai nhận lại đủ phần đã góp ngay vào ví, không ai thêm trận thắng hay thua, trận được hoàn không tính vào lượt ngày.
#[tokio::test]
async fn stopping_mid_prize_duel_refunds_both_sides() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let s = store.as_ref();
    let mut cat = arena_world();
    cat.arena.prize.enabled = true;
    let (addr, shared, server) = boot(store.clone(), cat, None).await;
    let (mut a, ia) = fighter(s, &shared, addr, "dung_thuong_a", "DungThuongA", 5_000).await;
    let (mut b, ib) = fighter(s, &shared, addr, "dung_thuong_b", "DungThuongB", 5_000).await;

    // A mời B với 1.500 Xu mỗi bên, B đồng ý: tiền hai bên đã bị giữ, trận đang đánh.
    let body = ac::invite_prize("DungThuongB", Flags::default(), 0, 1_500);
    exchange(&mut a.0, &mut a.1, c2s::DUEL_INVITE, &body).await;
    let (inv, _) = ac::prize_invited(&wait_for(&mut b.0, s2c::DUEL_PRIZE_INVITED).await).unwrap();
    let got = exchange(
        &mut b.0,
        &mut b.1,
        c2s::DUEL_ANSWER,
        &ac::answer(inv.id, true),
    )
    .await;
    assert!(
        opcodes(&got).contains(&s2c::DUEL_START),
        "{:?}",
        opcodes(&got)
    );
    wait_for(&mut a.0, s2c::DUEL_START).await;
    for id in [ia, ib] {
        assert_eq!(player(s, id).await.character.xu, 3_500);
    }

    stop_mid_duel(&shared, server, &mut a, &mut b).await;

    // `serve` đã trả về: mọi thứ đã có trong database.
    for id in [ia, ib] {
        let c = player(s, id).await.character;
        assert_eq!(
            (c.xu, c.duel_wins, c.duel_losses),
            (5_000, 0, 0),
            "hoàn đủ, không thắng thua"
        );
        assert_eq!(s.duel_prizes_since(id, 0).await.unwrap(), 0);
        // Lịch sử đồ nguồn `duel`: một dòng trừ lúc vào trận, một dòng hoàn.
        let log = s.item_log(id, Some("duel"), None, 50, 0).await.unwrap();
        let mut moved: Vec<i64> = log.rows.iter().map(|r| r.qty).collect();
        moved.sort();
        assert_eq!(moved, [-1_500, 1_500]);
        assert!(
            s.mails(id, 50).await.unwrap().is_empty(),
            "hoàn thẳng vào ví"
        );
    }
    assert!(
        s.duel_prizes_open(u64::MAX).await.unwrap().is_empty(),
        "không còn trận nào chờ hoàn lúc khởi động lại"
    );
}

/// Server dừng giữa một trận xếp hạng: trận huỷ, không ai bị trừ điểm như bỏ trận, không ghi dòng điểm tuần nào.
#[tokio::test]
async fn stopping_mid_ranked_match_writes_no_points() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let s = store.as_ref();
    let mut cat = arena_world();
    cat.arena.ranked = game_core::arena::ranked::RankedRules::default();
    let (addr, shared, server) = boot(store.clone(), cat, Some(clock_in_session)).await;
    let (mut a, ia) = fighter(s, &shared, addr, "dung_hang_a", "DungHangA", 0).await;
    let (mut b, ib) = fighter(s, &shared, addr, "dung_hang_b", "DungHangB", 0).await;

    // Cả hai báo danh trong phiên: việc nền ghép và mở trận.
    for c in [&mut a, &mut b] {
        let got = exchange(&mut c.0, &mut c.1, c2s::ARENA_SIGNUP, &[]).await;
        let said: Vec<String> = all(&got, s2c::NOTICE)
            .into_iter()
            .filter_map(client::notice)
            .collect();
        assert_eq!(said, ["Đã báo danh, đang tìm đối thủ"]);
    }
    wait_for(&mut a.0, s2c::DUEL_START).await;
    wait_for(&mut b.0, s2c::DUEL_START).await;

    stop_mid_duel(&shared, server, &mut a, &mut b).await;

    for id in [ia, ib] {
        assert_eq!(
            s.arena_standing(id).await.unwrap(),
            None,
            "không điểm, không tính trận"
        );
        let c = player(s, id).await.character;
        assert_eq!((c.duel_wins, c.duel_losses), (0, 0));
    }
}
