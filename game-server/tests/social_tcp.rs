//! Xem thông tin, Chặn chat, Báo cáo qua TCP với hai nhân vật, trên bộ nhớ và PostgreSQL (`docs/rules/social.md`):
//! thông tin từ menu chỉ của người đang trong game (từ Bảng xếp hạng cả người đã thoát), danh sách chặn gửi lại đủ sau mỗi lần đổi, chặn không lọc tin ở server,
//! báo cáo ghi lại và chặn luôn người bị báo, các câu lỗi, gói sai bố cục.

mod common;

use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::data::Catalog;
use game_core::social::{BlockResult, InfoFrom, ReportResult};
use game_protocol::{c2s, s2c};
use game_server::client::{self, social as sc};
use game_storage::{MemoryStore, PgStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

type Conn = (OwnedReadHalf, OwnedWriteHalf);

async fn ask(c: &mut Conn, opcode: u16, body: &[u8]) -> Vec<game_protocol::Frame> {
    exchange(&mut c.0, &mut c.1, opcode, body).await
}

async fn blocks(c: &mut Conn, body: &[u8]) -> sc::Blocks {
    let got = ask(c, c2s::CHAT_BLOCK, body).await;
    sc::blocks(find(&got, s2c::CHAT_BLOCKS)).unwrap()
}

/// Mọi gói StatsHidden trong `got`.
fn hidden(got: &[game_protocol::Frame]) -> Vec<(i64, bool)> {
    all(got, s2c::STATS_HIDDEN)
        .into_iter()
        .map(|b| client::stats_hidden(b).unwrap())
        .collect()
}

async fn id_of(store: &Arc<dyn Store>, user: &str) -> i64 {
    store.character(user).await.unwrap().unwrap().id
}

async fn flow(store: Arc<dyn Store>, addr: std::net::SocketAddr, tag: &str) {
    let (an, bn) = (format!("SoiA{tag}"), format!("SoiB{tag}"));
    let (au, bu) = (format!("soi_a_{tag}"), format!("soi_b_{tag}"));
    let mut a = new_player(addr, &au, &an).await;
    let mut b = new_player(addr, &bu, &bn).await;
    let (ia, ib) = (id_of(&store, &au).await, id_of(&store, &bu).await);

    // Xem thông tin người đang trong game: đủ chỉ số, người kia không nhận gì.
    let got = ask(&mut a, c2s::PLAYER_INFO, &sc::player_info(ib)).await;
    let info = sc::player_info_of(find(&got, s2c::PLAYER_INFO)).unwrap();
    assert_eq!(
        (info.id, info.name.as_str(), info.level),
        (ib, bn.as_str(), 1)
    );
    assert!(info.max_hp > 0 && info.attack > 0);
    assert_eq!(info.gear, [0; 4], "chưa mặc đồ thì phần đồ cộng là 0");
    assert!(info.base.iter().all(|v| *v > 0));
    let got = ask(&mut b, c2s::CHAT_BLOCK, &sc::block_list()).await;
    assert!(all(&got, s2c::PLAYER_INFO).is_empty());
    // Mã không có: không có người đó.
    let got = ask(&mut a, c2s::PLAYER_INFO, &sc::player_info(i64::MAX - 9)).await;
    assert_eq!(
        sc::player_found(find(&got, s2c::PLAYER_INFO)),
        Some((i64::MAX - 9, false))
    );

    // Danh sách chặn lúc vào game: trống.
    assert_eq!(
        blocks(&mut a, &sc::block_list()).await,
        (0, true, String::new(), vec![])
    );
    // Chặn: chữ rỗng (client tự hiện "Đã chặn chat X"), cả danh sách; chặn lại không lỗi.
    let want = (1, true, String::new(), vec![(ib, bn.clone())]);
    assert_eq!(blocks(&mut a, &sc::block(ib)).await, want);
    assert_eq!(blocks(&mut a, &sc::block(ib)).await, want);
    // Chặn chính mình, mã không có: lời lỗi, danh sách không đổi.
    assert_eq!(
        blocks(&mut a, &sc::block(ia)).await,
        (
            1,
            false,
            "Không thể chặn chính mình".into(),
            vec![(ib, bn.clone())]
        )
    );
    assert_eq!(
        blocks(&mut a, &sc::block(i64::MAX - 9)).await,
        (
            1,
            false,
            "Không tìm thấy nhân vật này".into(),
            vec![(ib, bn.clone())]
        )
    );
    // Chặn chỉ là danh sách: server vẫn gửi tin của B cho A (client tự ẩn, như game gốc).
    let got = ask(&mut b, c2s::CHAT, &client::chat(0, "xin chào")).await;
    assert!(!all(&got, s2c::CHAT).is_empty());
    let got = ask(&mut a, c2s::CHAT_BLOCK, &sc::block_list()).await;
    let heard = client::chat_message(find(&got, s2c::CHAT)).unwrap();
    assert_eq!((heard.1, heard.3.as_str()), (ib, "xin chào"));
    // B không biết mình bị chặn.
    assert_eq!(blocks(&mut b, &sc::block_list()).await.3, vec![]);

    // Bỏ chặn, bỏ chặn lần nữa: không lỗi.
    assert_eq!(
        blocks(&mut a, &sc::unblock(ib)).await,
        (2, true, String::new(), vec![])
    );
    assert_eq!(
        blocks(&mut a, &sc::unblock(ib)).await,
        (2, true, String::new(), vec![])
    );

    // Báo cáo: chữ rỗng, người bị báo vào danh sách chặn; báo lại đổi lý do, tăng số lần.
    let got = ask(&mut a, c2s::REPORT, &sc::report(ib, 1)).await;
    assert_eq!(
        sc::report_result(find(&got, s2c::REPORT_RESULT)),
        Some((true, String::new()))
    );
    assert_eq!(
        blocks(&mut a, &sc::block_list()).await.3,
        vec![(ib, bn.clone())]
    );
    let got = ask(&mut a, c2s::REPORT, &sc::report(ib, 3)).await;
    assert_eq!(
        sc::report_result(find(&got, s2c::REPORT_RESULT)),
        Some((true, String::new()))
    );
    let (list, _) = store.reports(1000, 0).await.unwrap();
    let mine: Vec<_> = list.iter().filter(|r| r.reporter_id == ia).collect();
    assert_eq!(mine.len(), 1);
    assert_eq!(
        (
            mine[0].target_id,
            mine[0].target.as_str(),
            mine[0].reason,
            mine[0].count
        ),
        (ib, bn.as_str(), 3, 2)
    );
    // Báo chính mình, mã không có.
    let got = ask(&mut a, c2s::REPORT, &sc::report(ia, 0)).await;
    assert_eq!(
        sc::report_result(find(&got, s2c::REPORT_RESULT)),
        Some((false, "Không thể báo cáo chính mình".into()))
    );
    let got = ask(&mut a, c2s::REPORT, &sc::report(i64::MAX - 9, 0)).await;
    assert_eq!(
        sc::report_result(find(&got, s2c::REPORT_RESULT)),
        Some((false, "Không tìm thấy nhân vật này".into()))
    );

    // Đủ số người chặn (gọi thẳng database với giới hạn nhỏ): báo cáo vẫn ghi, chỉ không chặn thêm.
    assert_eq!(store.block(ib, ia, 0).await.unwrap(), BlockResult::Full);
    assert_eq!(
        store.report(ib, ia, 2, 0).await.unwrap(),
        ReportResult::Done { blocked: false }
    );

    // Ẩn Chỉ Số: B nhận lại cờ của mình; A thấy gói báo ẩn trước bảng, bảng không có số nào; A không ẩn nên không có gói báo.
    let got = ask(&mut b, c2s::HIDE_STATS, &client::hide_stats(true)).await;
    assert_eq!(hidden(&got), [(ib, true)]);
    let got = ask(&mut a, c2s::PLAYER_INFO, &sc::player_info(ib)).await;
    assert_eq!(hidden(&got), [(ib, true)]);
    let at = |op| got.iter().position(|f| f.opcode == op).unwrap();
    assert!(at(s2c::STATS_HIDDEN) < at(s2c::PLAYER_INFO));
    let info = sc::player_info_of(find(&got, s2c::PLAYER_INFO)).unwrap();
    assert_eq!((info.name.as_str(), info.level), (bn.as_str(), 1));
    assert_eq!(
        (info.max_hp, info.base, info.attack, info.fame),
        (0, [0; 4], 0, 0)
    );
    let got = ask(&mut b, c2s::PLAYER_INFO, &sc::player_info(ia)).await;
    assert_eq!(hidden(&got), []);
    // Hiện lại: có số như trước. Ẩn lần nữa để xem sau khi thoát và vào lại.
    let got = ask(&mut b, c2s::HIDE_STATS, &client::hide_stats(false)).await;
    assert_eq!(hidden(&got), [(ib, false)]);
    let got = ask(&mut a, c2s::PLAYER_INFO, &sc::player_info(ib)).await;
    assert_eq!(hidden(&got), []);
    let info = sc::player_info_of(find(&got, s2c::PLAYER_INFO)).unwrap();
    assert!(info.max_hp > 0 && info.attack > 0);
    ask(&mut b, c2s::HIDE_STATS, &client::hide_stats(true)).await;

    // B thoát: không xem được thông tin nữa.
    drop(b);
    let mut gone = false;
    for _ in 0..50 {
        tokio::time::sleep(Duration::from_millis(20)).await;
        let got = ask(&mut a, c2s::PLAYER_INFO, &sc::player_info(ib)).await;
        if sc::player_found(find(&got, s2c::PLAYER_INFO)) == Some((ib, false)) {
            gone = true;
            break;
        }
    }
    assert!(gone, "người đã thoát vẫn xem được thông tin");
    // Từ Bảng xếp hạng: người đã thoát vẫn xem được (như `c2s/1255` của game gốc).
    let got = ask(
        &mut a,
        c2s::PLAYER_INFO,
        &sc::player_info_from(ib, InfoFrom::Ranking),
    )
    .await;
    let info = sc::player_info_of(find(&got, s2c::PLAYER_INFO)).unwrap();
    assert_eq!((info.id, info.name.as_str()), (ib, bn.as_str()));
    assert_eq!((hidden(&got), info.max_hp), (vec![(ib, true)], 0));
    // B vào lại: server nhớ cờ ẩn, gửi ngay lúc vào game.
    let mut b = login(addr, &bu).await;
    let got = ask(&mut b, c2s::ENTER_GAME, &[]).await;
    assert_eq!(hidden(&got), [(ib, true)]);
    // Mã không có, từ Bảng xếp hạng: vẫn báo không có.
    let got = ask(
        &mut a,
        c2s::PLAYER_INFO,
        &sc::player_info_from(i64::MAX - 9, InfoFrom::Ranking),
    )
    .await;
    assert_eq!(
        sc::player_found(find(&got, s2c::PLAYER_INFO)),
        Some((i64::MAX - 9, false))
    );

    // Gói sai bố cục: lệnh lạ, cờ ẩn lạ, lý do lạ, thiếu mã.
    let f = call(&mut a.0, &mut a.1, c2s::CHAT_BLOCK, &[1, 2]).await;
    assert_eq!(f.opcode, s2c::ERROR);
    let mut g = new_player(addr, &format!("soi_g_{tag}"), &format!("SoiG{tag}")).await;
    let f = call(&mut g.0, &mut g.1, c2s::HIDE_STATS, &[2]).await;
    assert_eq!(f.opcode, s2c::ERROR);
    let mut a = new_player(addr, &format!("soi_c_{tag}"), &format!("SoiC{tag}")).await;
    let f = call(&mut a.0, &mut a.1, c2s::CHAT_BLOCK, &[9]).await;
    assert_eq!(f.opcode, s2c::ERROR);
    let mut a = new_player(addr, &format!("soi_d_{tag}"), &format!("SoiD{tag}")).await;
    let f = call(&mut a.0, &mut a.1, c2s::REPORT, &sc::report(ib, 4)).await;
    assert_eq!(f.opcode, s2c::ERROR);
    // Xem thông tin thiếu byte nguồn, nguồn lạ: sai bố cục.
    let mut a = new_player(addr, &format!("soi_e_{tag}"), &format!("SoiE{tag}")).await;
    let f = call(
        &mut a.0,
        &mut a.1,
        c2s::PLAYER_INFO,
        &(ib as u64).to_be_bytes(),
    )
    .await;
    assert_eq!(f.opcode, s2c::ERROR);
    let mut a = new_player(addr, &format!("soi_f_{tag}"), &format!("SoiF{tag}")).await;
    let mut body = (ib as u64).to_be_bytes().to_vec();
    body.push(7);
    let f = call(&mut a.0, &mut a.1, c2s::PLAYER_INFO, &body).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

#[tokio::test]
async fn social_over_tcp() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), Catalog::sample(), fixed_day, |s| s).await;
    flow(store, addr, "mem").await;
}

#[tokio::test]
async fn social_packets_work_in_battle_and_need_the_game() {
    let store = Arc::new(MemoryStore::default());
    let mut cat = Catalog::sample();
    let sp = cat.spawns[0].clone();
    cat.start = game_core::data::Start {
        map: sp.map,
        x: sp.x,
        y: sp.y,
    };
    let addr = start(store.clone(), cat, fixed_day, |s| s).await;
    let mut a = new_player(addr, "soi_tran", "SoiTran").await;
    let got = ask(&mut a, c2s::CHALLENGE, &client::challenge(sp.id)).await;
    assert!(!all(&got, s2c::BATTLE_START).is_empty());
    let got = ask(&mut a, c2s::CHAT_BLOCK, &sc::block_list()).await;
    assert!(sc::blocks(find(&got, s2c::CHAT_BLOCKS)).is_some());
    let got = ask(&mut a, c2s::PLAYER_INFO, &sc::player_info(1)).await;
    assert_eq!(
        sc::player_found(find(&got, s2c::PLAYER_INFO)),
        Some((1, true)),
        "xem chính mình trong trận"
    );

    let (mut r, mut w) = connect(addr).await;
    call(&mut r, &mut w, c2s::HELLO, &client::hello()).await;
    let f = call(&mut r, &mut w, c2s::PLAYER_INFO, &sc::player_info(1)).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

#[tokio::test]
async fn social_on_postgres() {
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
    let tag = format!("{}", ms % 100_000);
    let addr = start(pg.clone(), Catalog::sample(), fixed_day, |s| s).await;
    flow(pg, addr, &tag).await;
    let users: Vec<String> = ["a", "b", "c", "d", "e", "f"]
        .iter()
        .map(|x| format!("soi_{x}_{tag}"))
        .collect();
    sqlx::query("DELETE FROM accounts WHERE username = ANY($1)")
        .bind(&users)
        .execute(store.pool())
        .await
        .unwrap();
}
