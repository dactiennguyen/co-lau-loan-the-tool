//! Bảng xếp hạng qua TCP, trên bộ nhớ và PostgreSQL: thứ tự, hoà điểm theo lúc đạt, tab theo hệ, Cường hoá, Danh vọng,
//! tab rỗng, hạng của mình, top 100 giữ trong bộ nhớ đệm mà hạng của mình vẫn mới.

mod common;

use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::data::Catalog;
use game_core::model::{Equipped, Player};
use game_core::ranking::{self, Board, Mine};
use game_protocol::{c2s, s2c, Frame};
use game_server::client;
use game_storage::{MemoryStore, PgStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

type Conn = (OwnedReadHalf, OwnedWriteHalf);

/// Hệ theo hàng cuối của màn tạo nhân vật: 0 Hỏa, 1 Lôi, 2 Thủy.
/// Câu khi hỏi tab không có (`crates/i18n/locales/ranking/vi.toml`).
const BAD_TAB: &str = "Không thể thực hiện";
const HOA: u8 = 0;
const LOI: u8 = 1;
const THUY: u8 = 2;

async fn player(addr: std::net::SocketAddr, user: &str, name: &str, element: u8) -> Conn {
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(
        &mut r,
        &mut w,
        c2s::REGISTER,
        &client::register(&form(user)),
    )
    .await;
    assert!(matches!(client::result(&f.payload), Some(Ok(_))));
    call(
        &mut r,
        &mut w,
        c2s::CREATE_CHARACTER,
        &client::create(name, [0, 0, 0, 0, 0, element]),
    )
    .await;
    enter(&mut r, &mut w).await;
    (r, w)
}

async fn id_of(store: &dyn Store, user: &str) -> i64 {
    store.character(user).await.unwrap().unwrap().id
}

async fn set(store: &dyn Store, id: i64, f: impl FnOnce(&mut Player) + Send) {
    store.update_player(id, Box::new(f)).await.unwrap();
    // Mốc "đạt lúc" tính bằng ms: cách nhau vài ms để hai lần đạt không trùng mốc.
    tokio::time::sleep(Duration::from_millis(5)).await;
}

async fn level(store: &dyn Store, id: i64, level: u16) {
    set(store, id, move |p| p.character.level = level).await;
}

async fn fame(store: &dyn Store, id: i64, fame: u32) {
    set(store, id, move |p| p.character.fame = fame).await;
}

/// Mặc đủ sáu ô trang bị với tổng cấp cường hoá `plus` (mỗi món tối đa +16).
async fn wear_plus(store: &dyn Store, id: i64, plus: u8) {
    set(store, id, move |p| {
        let mut left = plus;
        p.equipment = (0..6)
            .map(|slot| {
                let v = left.min(16);
                left -= v;
                Equipped {
                    slot,
                    item_id: 3,
                    durability: 10,
                    locked: true,
                    plus: v,
                    ..Default::default()
                }
            })
            .collect();
    })
    .await;
}

/// Bỏ các gói về người chơi khác (PlayerEnter, PlayerMove…), đến xen giữa lúc nào cũng được.
async fn ask(c: &mut Conn, opcode: u16, body: &[u8]) -> Vec<Frame> {
    let mut got = exchange(&mut c.0, &mut c.1, opcode, body).await;
    got.retain(|f| {
        !(s2c::PLAYERS..=s2c::PLAYER_UPDATE).contains(&f.opcode)
            && !matches!(f.opcode, s2c::PLAYER_LOOK | s2c::PLAYER_HP)
    });
    got
}

async fn tab(c: &mut Conn, t: u8) -> Board {
    let got = ask(c, c2s::RANKING_TAB, &client::ranking::ranking_tab(t)).await;
    assert_eq!(opcodes(&got), [s2c::RANKING_LIST]);
    let b = client::ranking::ranking_list(&got[0].payload).unwrap();
    assert_eq!(b.tab, t);
    b
}

fn ids(b: &Board) -> Vec<i64> {
    b.rows.iter().map(|r| r.id).collect()
}

/// Các nhân vật `want` đứng theo thứ tự đó (giữa có thể có nhân vật khác khi database dùng chung), hạng đúng chỗ.
fn in_order(b: &Board, want: &[i64]) {
    let pos: Vec<usize> = want
        .iter()
        .map(|id| b.rows.iter().position(|r| r.id == *id).unwrap())
        .collect();
    assert!(
        pos.windows(2).all(|w| w[0] < w[1]),
        "{want:?} sai thứ tự: {pos:?}"
    );
    for (i, r) in b.rows.iter().enumerate() {
        assert_eq!(r.rank as usize, i + 1);
    }
}

/// Dòng của mình khớp dòng của mình trong top 100.
fn mine_matches_row(b: &Board, me: i64) {
    let row = b.rows.iter().find(|r| r.id == me).unwrap();
    assert_eq!(
        (b.mine.rank, b.mine.value, b.mine.at),
        (row.rank, row.value, row.at)
    );
}

/// Cùng một kịch bản trên bộ nhớ và PostgreSQL; `exact`: chỉ có nhân vật của kịch bản (bộ nhớ).
async fn flow(
    store: Arc<dyn Store>,
    addr: std::net::SocketAddr,
    tag: &str,
    base: u16,
    exact: bool,
) {
    // B tạo trước A (mã nhỏ hơn) nhưng A đạt cấp trước: A phải đứng trên B.
    let mut b = player(addr, &format!("xhb_{tag}"), &format!("HangB{tag}"), LOI).await;
    let mut a = player(addr, &format!("xha_{tag}"), &format!("HangA{tag}"), HOA).await;
    let c = player(addr, &format!("xhc_{tag}"), &format!("HangC{tag}"), HOA).await;
    let mut d = player(addr, &format!("xhd_{tag}"), &format!("HangD{tag}"), THUY).await;
    let s = store.as_ref();
    let [ib, ia, ic, id] = [
        id_of(s, &format!("xhb_{tag}")).await,
        id_of(s, &format!("xha_{tag}")).await,
        id_of(s, &format!("xhc_{tag}")).await,
        id_of(s, &format!("xhd_{tag}")).await,
    ];
    level(s, ic, base + 1).await;
    level(s, ia, base).await;
    level(s, ib, base).await;
    level(s, id, base - 1).await;

    // Mở bảng: danh sách tab rồi tab 0.
    let got = ask(&mut a, c2s::RANKING_OPEN, &[]).await;
    assert_eq!(opcodes(&got), [s2c::RANKING_TABS, s2c::RANKING_LIST]);
    let tabs = client::ranking::ranking_tabs(&got[0].payload).unwrap();
    let names: Vec<_> = tabs
        .iter()
        .map(|t| (t.0, t.1.clone(), t.2.clone()))
        .collect();
    // Client giao thức 18: 7 tab gốc, Danh vọng, rồi hai tab Tranh Bá.
    assert_eq!(
        names,
        ranking::TABS
            .iter()
            .chain(ranking::WAR_TABS.iter())
            .map(|t| (t.0, game_i18n::vi(&t.1), game_i18n::vi(&t.2)))
            .collect::<Vec<_>>()
    );
    let top = client::ranking::ranking_list(&got[1].payload).unwrap();
    assert_eq!(top.tab, ranking::MASTERS);
    in_order(&top, &[ic, ia, ib, id]);
    mine_matches_row(&top, ia);
    let rows: Vec<_> = top
        .rows
        .iter()
        .filter(|r| [ia, ib].contains(&r.id))
        .collect();
    assert_eq!((rows[0].value, rows[1].value), (base as u32, base as u32));
    assert!(rows[0].at < rows[1].at, "A đạt trước B");
    if exact {
        assert_eq!(ids(&top), [ic, ia, ib, id]);
        assert_eq!(top.mine.rank, 2);
        assert_eq!(top.rows[0].name, format!("HangC{tag}"));
    }
    assert_eq!(
        tab(&mut b, ranking::MASTERS).await.mine.rank,
        top.mine.rank + 1
    );

    // Tab theo hệ: chỉ nhân vật của hệ đó, cùng thứ tự.
    let fire = tab(&mut a, ranking::FIRE).await;
    in_order(&fire, &[ic, ia]);
    assert!(!fire.rows.iter().any(|r| [ib, id].contains(&r.id)));
    mine_matches_row(&fire, ia);
    let thunder = tab(&mut a, ranking::THUNDER).await;
    assert!(thunder.rows.iter().any(|r| r.id == ib));
    assert!(!thunder.rows.iter().any(|r| [ia, ic, id].contains(&r.id)));
    assert_eq!(thunder.mine, Mine::default(), "A không phải hệ Lôi");
    let water = tab(&mut d, ranking::WATER).await;
    mine_matches_row(&water, id);
    if exact {
        assert_eq!(ids(&fire), [ic, ia]);
        assert_eq!(ids(&thunder), [ib]);
        assert_eq!(ids(&water), [id]);
    }

    // Cường hoá: chưa ai mặc đồ cường hoá thì không ai có tên; bằng tổng thì ai đạt trước đứng trên.
    let plus = tab(&mut a, ranking::PLUS).await;
    assert!(!plus.rows.iter().any(|r| [ia, ib, ic, id].contains(&r.id)));
    assert_eq!(plus.mine, Mine::default());
    wear_plus(s, ib, 91).await;
    wear_plus(s, ia, 91).await;
    wear_plus(s, ic, 90).await;
    let plus = tab(&mut a, ranking::PLUS).await;
    in_order(&plus, &[ib, ia, ic]);
    mine_matches_row(&plus, ia);
    assert_eq!(plus.mine.value, 91);
    // Bằng tổng, B đạt trước: hai hạng liền nhau.
    assert_eq!(
        tab(&mut b, ranking::PLUS).await.mine.rank + 1,
        plus.mine.rank
    );
    if exact {
        assert_eq!(ids(&plus), [ib, ia, ic]);
    }
    // Đổi đồ mà tổng không đổi thì mốc giữ nguyên.
    let before = plus.mine;
    wear_plus(s, ia, 91).await;
    assert_eq!(tab(&mut a, ranking::PLUS).await.mine, before);

    // Sứ quân, 12 châu: server chưa có, bảng rỗng.
    for t in [ranking::LORDS, ranking::PROVINCES] {
        let e = tab(&mut a, t).await;
        assert!(e.rows.is_empty());
        assert_eq!(e.mine, Mine::default());
    }
    // Tranh Bá (12, 13): chưa có buổi nào, bảng rỗng.
    for t in [ranking::WAR_BOSS, ranking::WAR_PK] {
        let e = tab(&mut a, t).await;
        assert!(e.rows.is_empty());
        assert_eq!(e.mine, Mine::default());
    }
    // Tab không có: như game gốc (7–10 là tab Đấu Trường, `arena_ranked_tcp.rs`; 11 là Danh vọng; 12, 13 Tranh Bá).
    let got = ask(&mut a, c2s::RANKING_TAB, &[14]).await;
    assert_eq!(client::notice(find(&got, s2c::NOTICE)).unwrap(), BAD_TAB);

    // Danh vọng (tab 11): chưa ai có danh vọng thì không ai có tên; bằng danh vọng thì ai đạt trước đứng trên.
    let board = tab(&mut a, ranking::FAME).await;
    assert!(!board.rows.iter().any(|r| [ia, ib, ic, id].contains(&r.id)));
    assert_eq!(board.mine, Mine::default());
    // Số lớn theo `base`: trên PostgreSQL dùng chung, nhân vật của kịch bản vẫn nằm trong top 100.
    let high = 1_000_000 + base as u32 * 100;
    fame(s, ib, high).await;
    fame(s, ia, high).await;
    fame(s, ic, high - 10).await;
    let board = tab(&mut a, ranking::FAME).await;
    in_order(&board, &[ib, ia, ic]);
    assert!(
        !board.rows.iter().any(|r| r.id == id),
        "D chưa có danh vọng"
    );
    mine_matches_row(&board, ia);
    assert_eq!(board.mine.value, high);
    assert!(board.mine.at > 0);
    assert_eq!(
        tab(&mut b, ranking::FAME).await.mine.rank + 1,
        board.mine.rank,
        "bằng danh vọng, B đạt trước: hai hạng liền nhau"
    );
    assert_eq!(tab(&mut d, ranking::FAME).await.mine, Mine::default());
    if exact {
        assert_eq!(ids(&board), [ib, ia, ic]);
        assert_eq!(board.mine.rank, 2);
    }
    // Sửa thứ khác (danh vọng giữ nguyên) thì mốc giữ nguyên.
    let before = board.mine;
    set(s, ia, |p| p.character.xu += 1).await;
    assert_eq!(tab(&mut a, ranking::FAME).await.mine, before);
    // Cộng thêm như thư thưởng Đấu Trường (`titles::add_fame`): vượt B, mốc mới.
    set(s, ia, |p| game_core::titles::add_fame(&mut p.character, 10)).await;
    let board = tab(&mut a, ranking::FAME).await;
    in_order(&board, &[ia, ib, ic]);
    mine_matches_row(&board, ia);
    assert_eq!(board.mine.value, high + 10);
    assert!(board.mine.at > before.at);
    // Về 0 (admin sửa): mất tên trong bảng.
    fame(s, ia, 0).await;
    let board = tab(&mut a, ranking::FAME).await;
    in_order(&board, &[ib, ic]);
    assert!(!board.rows.iter().any(|r| r.id == ia));
    assert_eq!(board.mine, Mine::default());
    // Danh vọng không đụng tới tab cấp.
    mine_matches_row(&tab(&mut a, ranking::MASTERS).await, ia);

    // B lên cấp: vượt A, mốc mới.
    level(s, ib, base + 2).await;
    let top = tab(&mut b, ranking::MASTERS).await;
    in_order(&top, &[ib, ic, ia, id]);
    mine_matches_row(&top, ib);
    assert!(top.mine.at > rows[1].at);
    drop((a, b, c, d));
}

#[tokio::test]
async fn ranking_over_tcp() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), Catalog::sample(), fixed_day, |s| {
        s.with_ranking_ttl(Duration::ZERO)
    })
    .await;
    flow(store, addr, "mem", 20, true).await;
}

#[tokio::test]
async fn the_top_hundred_is_cached_but_my_rank_is_fresh() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), Catalog::sample(), fixed_day, |s| {
        s.with_ranking_ttl(Duration::from_millis(1500))
    })
    .await;
    drop(new_player(addr, "bo_dem_a", "DemA1").await);
    let mut b = new_player(addr, "bo_dem_b", "DemB1").await;
    let s = store.as_ref();
    let (ia, ib) = (id_of(s, "bo_dem_a").await, id_of(s, "bo_dem_b").await);
    level(s, ia, 5).await;
    level(s, ib, 3).await;
    fame(s, ia, 50).await;
    fame(s, ib, 30).await;
    let first = tab(&mut b, ranking::MASTERS).await;
    assert_eq!(ids(&first), [ia, ib]);
    assert_eq!(first.mine.rank, 2);
    let first_fame = tab(&mut b, ranking::FAME).await;
    assert_eq!(ids(&first_fame), [ia, ib]);
    assert_eq!((first_fame.mine.rank, first_fame.mine.value), (2, 30));

    level(s, ib, 9).await;
    fame(s, ib, 90).await;
    let cached = tab(&mut b, ranking::MASTERS).await;
    assert_eq!(cached.rows, first.rows, "top 100 chưa đọc lại");
    assert_eq!((cached.mine.rank, cached.mine.value), (1, 9));
    // Tab Danh vọng giữ như tab Cao thủ: dòng trong top còn số cũ, dòng của mình đã mới.
    let cached = tab(&mut b, ranking::FAME).await;
    assert_eq!(
        cached.rows, first_fame.rows,
        "top 100 danh vọng chưa đọc lại"
    );
    assert_eq!((cached.mine.rank, cached.mine.value), (1, 90));

    tokio::time::sleep(Duration::from_millis(1600)).await;
    let fresh = tab(&mut b, ranking::MASTERS).await;
    assert_eq!(ids(&fresh), [ib, ia]);
    mine_matches_row(&fresh, ib);
    let fresh = tab(&mut b, ranking::FAME).await;
    assert_eq!(ids(&fresh), [ib, ia]);
    mine_matches_row(&fresh, ib);
}

#[tokio::test]
async fn ranking_works_in_battle_and_bad_layout_closes() {
    let store = Arc::new(MemoryStore::default());
    let mut cat = Catalog::sample();
    let sp = cat.spawns[0].clone();
    cat.start = game_core::data::Start {
        map: sp.map,
        x: sp.x,
        y: sp.y,
    };
    let addr = start(store.clone(), cat, fixed_day, |s| s).await;
    let mut a = new_player(addr, "xh_tran", "XepHangTran").await;
    let got = ask(&mut a, c2s::CHALLENGE, &client::challenge(sp.id)).await;
    assert!(!all(&got, s2c::BATTLE_START).is_empty());
    let got = ask(&mut a, c2s::RANKING_OPEN, &[]).await;
    assert_eq!(opcodes(&got), [s2c::RANKING_TABS, s2c::RANKING_LIST]);
    let b = client::ranking::ranking_list(&got[1].payload).unwrap();
    assert_eq!((b.mine.rank, b.mine.value), (1, 1));

    let f = call(&mut a.0, &mut a.1, c2s::RANKING_TAB, &[]).await;
    assert_eq!(f.opcode, s2c::ERROR);

    // Chưa vào game: đóng kết nối.
    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(&mut r, &mut w, c2s::RANKING_OPEN, &[]).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

#[tokio::test]
async fn ranking_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let store = Arc::new(PgStore::connect(&url).await.unwrap());
    let pg: Arc<dyn Store> = store.clone();
    let ms = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis();
    let tag = format!("{}", ms % 100_000_000);
    // Cấp cao khác nhau mỗi lần chạy: nhân vật của kịch bản nằm trong top 100, không trùng cấp lần chạy cũ.
    let base = 2_000 + (ms % 60_000) as u16;
    let addr = start(pg.clone(), Catalog::sample(), fixed_day, |s| {
        s.with_ranking_ttl(Duration::ZERO)
    })
    .await;
    flow(pg.clone(), addr, &tag, base, false).await;
    // Dọn nhân vật của kịch bản để database test không đầy dần nhân vật cấp cao.
    let users: Vec<String> = ["a", "b", "c", "d"]
        .iter()
        .map(|k| format!("xh{k}_{tag}"))
        .collect();
    let n = sqlx::query("DELETE FROM accounts WHERE username = ANY($1)")
        .bind(&users)
        .execute(store.pool())
        .await
        .unwrap()
        .rows_affected();
    assert_eq!(n, 4);
}
