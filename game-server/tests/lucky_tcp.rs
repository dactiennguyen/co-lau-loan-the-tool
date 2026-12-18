//! Lật hình may mắn qua TCP (`docs/rules/lucky.md`): Chọn, Lật x10, các lần từ chối, giới hạn ngày, cả trên PostgreSQL.

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::Catalog;
use game_core::lucky::{
    self, Card, LuckyPrize, LuckyRules, Milestone, MilestoneItem, BATCH, SINGLE, TICKET,
};
use game_core::model::BagItem;
use game_core::rng::Rng;
use game_protocol::{c2s, s2c, Frame};
use game_server::client;
use game_server::client::lucky as lc;
use game_storage::{MemoryStore, PgStore, Store};

const SEED: u64 = 7;

const PICK: &str = "Vui lòng chọn 1 ô để lật";

fn received_text(cat: &Catalog, rewards: &[Card]) -> String {
    format!(
        "Bạn nhận được: {}",
        game_i18n::vi(&lucky::received_list(cat, rewards))
    )
}

fn daily_full(max: u32) -> String {
    format!("Hôm nay bạn đã lật đủ {max} lượt, hãy quay lại vào ngày mai")
}

/// Bảng hai quà cố định cho test: Xu khóa 100–300 và Bình máu nhỏ (món 1) ×1–2; giới hạn 11 lượt một ngày.
fn world() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.welfare = Default::default();
    cat.lucky_flip = LuckyRules {
        ticket: TICKET,
        batch: 10,
        daily_max: 11,
        prizes: vec![
            LuckyPrize {
                weight: 1,
                item: 41,
                min: 100,
                max: 300,
                locked: true,
                lock_rate: None,
            },
            LuckyPrize {
                weight: 1,
                item: 1,
                min: 1,
                max: 2,
                locked: true,
                lock_rate: None,
            },
        ],
        ..Default::default()
    };
    cat
}

fn notices(got: &[Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .into_iter()
        .map(|p| client::notice(p).unwrap())
        .collect()
}

fn result(got: &[Frame]) -> lc::LuckyResult {
    lc::lucky_result(find(got, s2c::LUCKY_RESULT)).unwrap()
}

async fn give(store: &Arc<dyn Store>, user: &str, tickets: u16) {
    let id = store.character(user).await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(move |p| {
                p.bag = vec![BagItem {
                    slot: 3,
                    item_id: TICKET,
                    qty: tickets,
                    locked: true,
                    ..Default::default()
                }];
                p.character.xu_khoa = 0;
            }),
        )
        .await
        .unwrap();
}

/// Lưới server sẽ chia cho lần bấm tiếp theo: mỗi lần bấm lấy một số của bộ sinh của kết nối làm hạt.
fn boards(cat: &Catalog, conn: &mut Rng, flips: u32) -> Vec<Vec<Card>> {
    let mut rng = Rng::new(conn.next_u64());
    (0..flips)
        .map(|_| lucky::deal(&cat.lucky_flip, &mut rng))
        .collect()
}

fn row(c: &Card) -> (u32, u32, bool) {
    (c.item, c.qty, c.locked)
}

async fn flip_flow(store: Arc<dyn Store>, user: &str, name: &str) {
    let cat = world();
    let addr = start(store.clone(), cat.clone(), fixed_day, |s| s.with_seed(SEED)).await;
    let (mut r, mut w) = new_player(addr, user, name).await;
    // Kết nối đầu tiên của server: Rng::new(SEED ^ 1).
    let mut conn = Rng::new(SEED ^ 1);

    // Không có vé: Notice + LuckyResult không được, không đổi gì.
    let got = exchange(&mut r, &mut w, c2s::LUCKY_FLIP, &lc::lucky_flip(SINGLE, 4)).await;
    conn.next_u64();
    assert_eq!(notices(&got), ["Bạn không có Vé may mắn"]);
    let res = result(&got);
    assert!(!res.ok && res.board.is_empty());
    assert_eq!(res.text, "Bạn không có Vé may mắn");

    give(&store, user, 12).await;
    // Ô ngoài lưới.
    let got = exchange(&mut r, &mut w, c2s::LUCKY_FLIP, &lc::lucky_flip(SINGLE, 9)).await;
    conn.next_u64();
    assert_eq!(notices(&got), [PICK]);

    // Chọn ô 4: một vé, quà của ô 4 của lưới.
    let b = boards(&cat, &mut conn, 1);
    let got = exchange(&mut r, &mut w, c2s::LUCKY_FLIP, &lc::lucky_flip(SINGLE, 4)).await;
    let res = result(&got);
    assert!(res.ok);
    assert_eq!((res.mode, res.cell), (SINGLE, 4));
    assert_eq!(
        res.board
            .iter()
            .map(|c| (c.0, c.2, c.3))
            .collect::<Vec<_>>(),
        b[0].iter().map(row).collect::<Vec<_>>()
    );
    let prize = b[0][4];
    assert_eq!(
        res.rewards
            .iter()
            .map(|c| (c.0, c.2, c.3))
            .collect::<Vec<_>>(),
        [row(&prize)]
    );
    assert_eq!(res.text, received_text(&cat, &[prize]));
    let slots = client::bag_slots(find(&got, s2c::BAG_SLOTS)).unwrap();
    let ticket = slots.iter().find(|(s, _)| *s == 3).unwrap();
    assert_eq!(ticket.1.as_ref().unwrap().qty, 11);
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    let mut xu = if prize.item == 41 {
        prize.qty as u64
    } else {
        0
    };
    assert_eq!(info.character.xu_khoa, xu);

    // Lật x10 ô 2: mười vé, mười quà, lưới của lượt cuối.
    let b = boards(&cat, &mut conn, 10);
    let got = exchange(&mut r, &mut w, c2s::LUCKY_FLIP, &lc::lucky_flip(BATCH, 2)).await;
    let res = result(&got);
    assert!(res.ok);
    let won: Vec<Card> = b.iter().map(|g| g[2]).collect();
    assert_eq!(
        res.rewards
            .iter()
            .map(|c| (c.0, c.2, c.3))
            .collect::<Vec<_>>(),
        won.iter().map(row).collect::<Vec<_>>()
    );
    assert_eq!(
        res.board
            .iter()
            .map(|c| (c.0, c.2, c.3))
            .collect::<Vec<_>>(),
        b[9].iter().map(row).collect::<Vec<_>>()
    );
    assert_eq!(res.text, received_text(&cat, &won));
    xu += won
        .iter()
        .filter(|c| c.item == 41)
        .map(|c| c.qty as u64)
        .sum::<u64>();
    let c = store.character(user).await.unwrap().unwrap();
    assert_eq!(c.xu_khoa, xu);
    let bag = store.bag(c.id).await.unwrap();
    assert_eq!(bag.iter().find(|b| b.slot == 3).unwrap().qty, 1);
    let potions: u32 = std::iter::once(prize)
        .chain(won.iter().copied())
        .filter(|c| c.item == 1)
        .map(|c| c.qty)
        .sum();
    let held: u32 = bag
        .iter()
        .filter(|b| b.item_id == 1)
        .map(|b| b.qty as u32)
        .sum();
    assert_eq!(held, potions);
    assert!(bag.iter().filter(|b| b.item_id == 1).all(|b| b.locked));

    // Còn 1 vé: Lật x10 cần 10.
    let got = exchange(&mut r, &mut w, c2s::LUCKY_FLIP, &lc::lucky_flip(BATCH, 2)).await;
    conn.next_u64();
    assert_eq!(notices(&got), ["Cần ít nhất 10 Vé may mắn để lật x10"]);
    assert!(!result(&got).ok);

    // Đã lật 11 lượt hôm nay (giới hạn 11): còn vé vẫn bị từ chối, vé giữ nguyên.
    let got = exchange(&mut r, &mut w, c2s::LUCKY_FLIP, &lc::lucky_flip(SINGLE, 0)).await;
    assert_eq!(notices(&got), [daily_full(11)]);
    let c = store.character(user).await.unwrap().unwrap();
    let bag = store.bag(c.id).await.unwrap();
    assert_eq!(bag.iter().find(|b| b.slot == 3).unwrap().qty, 1);
    let mut flips = 0;
    store
        .update_player(c.id, Box::new(|p| flips = p.welfare.lucky_flips))
        .await
        .unwrap();
    assert_eq!(flips, 11);
}

#[tokio::test]
async fn tickets_flip_for_the_cell_prize() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    flip_flow(store, "lucky_01", "LatHinh").await;
}

#[tokio::test]
async fn tickets_flip_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect(&url).await.unwrap();
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    flip_flow(Arc::new(pg), &format!("lk_{tag}"), &format!("Lat{tag}")).await;
}

/// Thưởng mốc: đợt quanh giờ thật (đồng hồ của server test là giờ máy), mốc 2 lượt (Xu khóa 500, Bình máu nhỏ ×2 không
/// khoá) và mốc 10 lượt (Bình máu nhỏ ×3 khoá); không giới hạn ngày.
fn milestone_world() -> Catalog {
    let mut cat = world();
    let now = game_core::common::time::now_ms();
    let r = &mut cat.lucky_flip;
    r.daily_max = 0;
    r.event_start = now - 3_600_000;
    r.event_end = now + 86_400_000;
    let item = |item, qty, locked| MilestoneItem { item, qty, locked };
    r.milestones = vec![
        Milestone {
            id: 5,
            need: 10,
            item: 0,
            items: vec![item(1, 3, true)],
        },
        Milestone {
            id: 4,
            need: 2,
            item: 0,
            items: vec![item(41, 500, true), item(1, 2, false)],
        },
    ];
    assert!(cat.problems().is_empty(), "{:?}", cat.problems());
    cat
}

/// LuckyMilestones cuối cùng: gói của lúc vào game có thể còn nằm trước gói vừa xin.
fn milestones(got: &[Frame]) -> lc::LuckyMilestones {
    let last = *all(got, s2c::LUCKY_MILESTONES).last().unwrap();
    lc::lucky_milestones(last).unwrap()
}

const REACHED_2: &str = "Đạt mốc 2 lượt: quà đã gửi vào Hòm thư";
const REACHED_10: &str = "Đạt mốc 10 lượt: quà đã gửi vào Hòm thư";

async fn milestone_flow(store: Arc<dyn Store>, user: &str, name: &str) {
    let cat = milestone_world();
    let addr = start(store.clone(), cat.clone(), fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, user, name).await;
    give(&store, user, 15).await;
    let id = store.character(user).await.unwrap().unwrap().id;

    // Mở cửa sổ: đợt đang diễn ra, chưa lật, hai mốc theo số lượt tăng dần, chưa gửi.
    let m = milestones(&exchange(&mut r, &mut w, c2s::LUCKY_MILESTONES, &[]).await);
    assert_eq!(
        (m.state, m.start, m.end, m.flips),
        (2, cat.lucky_flip.event_start, cat.lucky_flip.event_end, 0)
    );
    assert_eq!(
        m.rows
            .iter()
            .map(|x| (x.id, x.need, x.sent))
            .collect::<Vec<_>>(),
        [(4, 2, false), (5, 10, false)]
    );
    assert_eq!(
        m.rows[0].items,
        [
            (41, "Xu khóa".to_string(), 500, false),
            (1, cat.item_name(1), 2, false)
        ]
    );

    // Lượt 1: chưa tới mốc.
    let got = exchange(&mut r, &mut w, c2s::LUCKY_FLIP, &lc::lucky_flip(SINGLE, 0)).await;
    assert!(!result(&got).text.contains('\n'));
    assert_eq!(milestones(&got).flips, 1);
    assert!(all(&got, s2c::MAIL_UNREAD).is_empty());

    // Lượt 2: đạt mốc 2, thư vào hòm thư cùng lúc, chấm đỏ hòm thư.
    let got = exchange(&mut r, &mut w, c2s::LUCKY_FLIP, &lc::lucky_flip(SINGLE, 0)).await;
    assert!(result(&got).text.ends_with(&format!("\n{REACHED_2}")));
    let m = milestones(&got);
    assert_eq!(m.flips, 2);
    assert_eq!(
        m.rows.iter().map(|x| x.sent).collect::<Vec<_>>(),
        [true, false]
    );
    assert_eq!(
        client::mail_unread(find(&got, s2c::MAIL_UNREAD)),
        Some(true)
    );
    let mails = store.mails(id, 50).await.unwrap();
    assert_eq!(mails.len(), 1);
    // MailNew mang mã thư đã lưu: Hòm thư đang mở tự thêm thư.
    assert_eq!(mail_news(&got), [(mails[0].id, mails[0].title.clone())]);
    assert_eq!(mails[0].title, "Thưởng mốc 2 lượt Lật hình may mắn");
    assert_eq!(mails[0].sender, "Hệ Thống");
    assert_eq!((mails[0].xu, mails[0].xu_khoa, mails[0].luong), (0, 500, 0));
    assert_eq!(
        mails[0]
            .items
            .iter()
            .map(|i| (i.item_id, i.qty, i.locked))
            .collect::<Vec<_>>(),
        [(1, 2, false)]
    );

    // Lật x10: 12 lượt, vượt mốc 10; mốc 2 không gửi lại.
    let got = exchange(&mut r, &mut w, c2s::LUCKY_FLIP, &lc::lucky_flip(BATCH, 0)).await;
    let text = result(&got).text;
    assert!(text.ends_with(&format!("\n{REACHED_10}")), "{text}");
    assert!(!text.contains(REACHED_2));
    let mails = store.mails(id, 50).await.unwrap();
    assert_eq!(mails.len(), 2);
    assert_eq!(mails[0].title, "Thưởng mốc 10 lượt Lật hình may mắn");
    assert_eq!(mail_news(&got), [(mails[0].id, mails[0].title.clone())]);
    assert_eq!(
        mails[0]
            .items
            .iter()
            .map(|i| (i.item_id, i.qty, i.locked))
            .collect::<Vec<_>>(),
        [(1, 3, true)]
    );

    // Hỏi lại: 12 lượt, cả hai mốc đã gửi; đã lưu trong nhân vật. Không có mốc mới: không thư, không lời.
    let got = exchange(&mut r, &mut w, c2s::LUCKY_MILESTONES, &[]).await;
    assert!(all(&got, s2c::MAIL_NEW).is_empty() && notices(&got).is_empty());
    let m = milestones(&got);
    assert_eq!(m.flips, 12);
    assert!(m.rows.iter().all(|x| x.sent));
    let mut seen = (0, 0, Vec::new());
    store
        .update_player(
            id,
            Box::new(|p| {
                let wf = &p.welfare;
                seen = (wf.lucky_event, wf.lucky_event_flips, wf.lucky_sent.clone());
            }),
        )
        .await
        .unwrap();
    assert_eq!(seen, (cat.lucky_flip.event_start, 12, vec![4, 5]));

    // Vào lại game: server gửi LuckyMilestones ngay vì có đợt.
    drop((r, w));
    let (mut r, mut w) = login(addr, user).await;
    let got = exchange(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert_eq!(milestones(&got).flips, 12);
}

#[tokio::test]
async fn milestones_mail_their_gift_once() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    milestone_flow(store, "lucky_03", "LatMoc").await;
}

#[tokio::test]
async fn milestones_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect(&url).await.unwrap();
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    milestone_flow(Arc::new(pg), &format!("lm_{tag}"), &format!("Moc{tag}")).await;
}

/// `(mã thư, tiêu đề)` của các MailNew theo thứ tự nhận.
fn mail_news(got: &[Frame]) -> Vec<(u64, String)> {
    all(got, s2c::MAIL_NEW)
        .into_iter()
        .map(|p| {
            let h = client::mail_new(p).unwrap();
            (h.id, h.title)
        })
        .collect()
}

/// Đặt tiến độ đợt của nhân vật như sau khi quản trị sửa mốc: `flips` lượt trong đợt, đã gửi `sent`.
async fn set_progress(store: &Arc<dyn Store>, id: i64, start: u64, flips: u32, sent: Vec<u32>) {
    store
        .update_player(
            id,
            Box::new(move |p| {
                let wf = &mut p.welfare;
                (wf.lucky_event, wf.lucky_event_flips, wf.lucky_sent) = (start, flips, sent);
            }),
        )
        .await
        .unwrap();
}

async fn settle_flow(store: Arc<dyn Store>, user: &str, name: &str) {
    let cat = milestone_world();
    let start_at = cat.lucky_flip.event_start;
    let addr = start(store.clone(), cat.clone(), fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, user, name).await;
    let id = store.character(user).await.unwrap().unwrap().id;

    // Mở cửa sổ khi mốc 10 lượt đã đến hạn mà chưa gửi (quản trị hạ need): gửi ngay, không cần lật.
    set_progress(&store, id, start_at, 12, vec![4]).await;
    let got = exchange(&mut r, &mut w, c2s::LUCKY_MILESTONES, &[]).await;
    assert_eq!(notices(&got), [REACHED_10]);
    let m = milestones(&got);
    assert_eq!(m.flips, 12);
    assert!(m.rows.iter().all(|x| x.sent));
    let mails = store.mails(id, 50).await.unwrap();
    assert_eq!(mails.len(), 1);
    assert_eq!(mails[0].title, "Thưởng mốc 10 lượt Lật hình may mắn");
    assert_eq!(mail_news(&got), [(mails[0].id, mails[0].title.clone())]);
    assert_eq!(
        client::mail_unread(find(&got, s2c::MAIL_UNREAD)),
        Some(true)
    );
    // Mở lại: không gửi lại.
    let got = exchange(&mut r, &mut w, c2s::LUCKY_MILESTONES, &[]).await;
    assert!(all(&got, s2c::MAIL_NEW).is_empty() && notices(&got).is_empty());
    assert_eq!(store.mails(id, 50).await.unwrap().len(), 1);

    // Vào game khi mốc 2 lượt đến hạn mà chưa gửi (quản trị thêm mốc): gửi lúc vào game.
    drop((r, w));
    set_progress(&store, id, start_at, 12, vec![5]).await;
    let (mut r, mut w) = login(addr, user).await;
    let got = exchange(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert!(notices(&got).contains(&REACHED_2.to_string()));
    let m = milestones(&got);
    assert_eq!(m.flips, 12);
    assert!(m.rows.iter().all(|x| x.sent));
    let mails = store.mails(id, 50).await.unwrap();
    assert_eq!(mails.len(), 2);
    assert_eq!(mails[0].title, "Thưởng mốc 2 lượt Lật hình may mắn");
    assert_eq!(mail_news(&got), [(mails[0].id, mails[0].title.clone())]);
    let mut seen = Vec::new();
    store
        .update_player(id, Box::new(|p| seen = p.welfare.lucky_sent.clone()))
        .await
        .unwrap();
    assert_eq!(seen, [5, 4]);

    // Vào lại khi không có mốc đến hạn: không thư mới.
    drop((r, w));
    let (mut r, mut w) = login(addr, user).await;
    let got = exchange(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
    assert!(all(&got, s2c::MAIL_NEW).is_empty());
    assert_eq!(milestones(&got).flips, 12);
}

#[tokio::test]
async fn due_milestones_are_mailed_on_open_and_on_enter() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    settle_flow(store, "lucky_04", "LatBu").await;
}

#[tokio::test]
async fn due_milestones_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect(&url).await.unwrap();
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    settle_flow(Arc::new(pg), &format!("ls_{tag}"), &format!("Bu{tag}")).await;
}

#[tokio::test]
async fn a_bad_flip_packet_closes_the_connection() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store, world(), fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "lucky_02", "LatHinhHai").await;
    let f = call(&mut r, &mut w, c2s::LUCKY_FLIP, &[0, 1, 2]).await;
    assert_eq!(f.opcode, s2c::ERROR);
}
