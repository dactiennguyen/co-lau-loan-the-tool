//! Boss thế giới nhiều người qua TCP (`boss.rs`): nhiều người cùng đánh một con boss, sát thương của ai cũng trừ vào
//! một thanh máu chung; máu về 0 thì trận của mọi người kết thúc thắng, quà chia theo sát thương; thua thì chỉ mình
//! ra, sát thương đã gây vẫn tính; quà đến bằng thư (hòm thư, `mail.rs`). Boss mẫu: Hổ Trắng (spawn 6, Hang Hổ
//! Trắng, máu chung 300) của `tests/sample-world.toml`.

mod common;

use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_server::boss::client as boss;
use game_server::mail::MailStore;
use game_server::match3::Board;
use game_server::protocol::{c2s, s2c, Frame};
use game_server::server::client::{self, read_frame};
use game_server::store::{MemoryStore, Store};
use game_server::world::{Catalog, Start};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

const BOSS: u32 = 6;

/// Nhân vật mới xuất hiện trong Hang Hổ Trắng, cạnh boss.
fn cave() -> Catalog {
    let mut cat = Catalog::sample();
    cat.start = Start {
        map: 3,
        x: 780,
        y: 400,
    };
    cat
}

type Conn = (OwnedReadHalf, OwnedWriteHalf);

/// Đọc tới khi gặp gói `opcode`, tối đa 5 giây; trả mọi gói đã đọc.
async fn read_until(r: &mut OwnedReadHalf, opcode: u16) -> Vec<Frame> {
    let read = async {
        let mut got = Vec::new();
        loop {
            let f = read_frame(r).await.unwrap();
            let stop = f.opcode == opcode;
            got.push(f);
            if stop {
                return got;
            }
        }
    };
    tokio::time::timeout(Duration::from_secs(5), read)
        .await
        .unwrap_or_else(|_| panic!("không nhận được gói {opcode}"))
}

async fn challenge(c: &mut Conn) -> client::BattleStart {
    let got = exchange(&mut c.0, &mut c.1, c2s::CHALLENGE, &client::challenge(BOSS)).await;
    client::battle_start(find(&got, s2c::BATTLE_START)).unwrap()
}

/// Một nước ăn nhiều kiếm nhất; trả mọi gói tới Pong (đã chạy lại BattleTurn trên bàn của client).
async fn step(c: &mut Conn, board: &mut Board) -> Vec<Frame> {
    let mv = client::battle_move(&best_sword_move(board));
    let got = exchange(&mut c.0, &mut c.1, c2s::BATTLE_MOVE, &mv).await;
    replay_all(board, &got);
    got
}

/// Sát thương người chơi gây trong các BattleTurn (bên 0).
fn dealt(frames: &[Frame]) -> u64 {
    all(frames, s2c::BATTLE_TURN)
        .iter()
        .map(|p| client::battle_turn(p).unwrap())
        .filter(|t| t.side == 0)
        .map(|t| t.damage as u64)
        .sum()
}

#[tokio::test]
async fn players_share_one_boss_hp_until_it_dies() {
    let addr = start(Arc::new(MemoryStore::default()), cave(), fixed_day, |s| s).await;
    let mut ps: Vec<Conn> = Vec::new();
    for (user, name) in [
        ("tho_san_01", "Thợ Săn Một"),
        ("tho_san_02", "Thợ Săn Hai"),
        ("tho_san_03", "Thợ Săn Ba"),
    ] {
        ps.push(new_player(addr, user, name).await);
    }
    // Cùng một con boss, không ai giữ riêng: cả ba vào trận, ai cũng thấy máu chung đầy.
    let mut boards = Vec::new();
    for c in ps.iter_mut() {
        let s = challenge(c).await;
        assert_eq!((s.spawn, s.name.as_str()), (BOSS, "Hổ Trắng"));
        assert_eq!((s.foe.hp, s.foe.max_hp), (300, 300));
        boards.push(s.board);
    }

    // Người thứ tư đánh một nước rồi mất kết nối: sát thương đã gây vẫn ở lại.
    let mut quitter = new_player(addr, "tho_san_04", "Thợ Săn Bốn").await;
    let mut qb = challenge(&mut quitter).await.board;
    let quit_dmg = dealt(&step(&mut quitter, &mut qb).await);
    drop(quitter);

    // Đánh lần lượt tới khi trận của cả ba kết thúc.
    let mut frames: Vec<Vec<Frame>> = vec![Vec::new(); 3];
    let mut ends: Vec<Option<client::BattleEnd>> = vec![None; 3];
    for _ in 0..400 {
        for i in 0..3 {
            if ends[i].is_some() {
                continue;
            }
            let got = step(&mut ps[i], &mut boards[i]).await;
            if let Some(f) = got.iter().find(|f| f.opcode == s2c::BATTLE_END) {
                ends[i] = client::battle_end(&f.payload);
            }
            frames[i].extend(got);
        }
        if ends.iter().all(Option::is_some) {
            break;
        }
    }
    // Boss chết với mọi người: ai cũng thắng, không EXP, Xu, đồ rơi (như Bạch Hổ của game gốc).
    for e in &ends {
        assert_eq!(e.as_ref().unwrap(), &(1, 0, 0, vec![]));
    }
    // Ai cũng thấy máu chung về 0; máu chung chỉ giảm dần.
    for f in &frames {
        let hps: Vec<u32> = all(f, s2c::BOSS_HP)
            .iter()
            .map(|p| boss::hp(p).unwrap())
            .map(|(spawn, s)| {
                assert_eq!((spawn, s.max_hp, s.session), (BOSS, 300, 1));
                s.hp
            })
            .collect();
        assert_eq!(hps.last(), Some(&0), "máu cuối luôn tới");
        assert!(hps.windows(2).all(|w| w[0] >= w[1]));
        // Sau trận: Mobs cho thấy boss chưa xuất hiện lại.
        let mobs = client::mobs(find(f, s2c::MOBS)).unwrap();
        assert_eq!(mobs.iter().find(|m| m.spawn == BOSS).unwrap().state, 2);
    }

    // Bảng công trạng (mỗi người nhận một bảng lúc boss chết, và hỏi được bằng BossBoard).
    let (r, w) = &mut ps[0];
    let got = exchange(r, w, c2s::BOSS_BOARD, &boss::ask_board(BOSS)).await;
    let b = boss::board(find(&got, s2c::BOSS_BOARD)).unwrap();
    assert_eq!((b.state, b.session, b.hp, b.max_hp), (1, 1, 0, 300));
    let rows = &b.tiers[0].rows;
    let total: u64 = rows.iter().map(|r| r.damage).sum();
    assert_eq!(total, 300, "tổng sát thương đúng bằng máu chung: {rows:?}");
    let killer = b.killer.clone().expect("có người kết liễu");
    if quit_dmg > 0 {
        let q = rows.iter().find(|r| r.name == "Thợ Săn Bốn").unwrap();
        assert_eq!(q.damage, quit_dmg, "người mất kết nối vẫn giữ sát thương");
    }
    let mut rewarded = 0;
    for (i, c) in ps.iter_mut().enumerate() {
        let mut f = std::mem::take(&mut frames[i]);
        if !f.iter().any(|f| f.opcode == s2c::BOSS_BOARD) {
            f.extend(read_until(&mut c.0, s2c::BOSS_BOARD).await);
        }
        let mine = boss::board(find(&f, s2c::BOSS_BOARD)).unwrap();
        assert_eq!(mine.state, 1);
        let me = mine.me.unwrap();
        let name = ["Thợ Săn Một", "Thợ Săn Hai", "Thợ Săn Ba"][i];
        assert_eq!(
            me.damage,
            rows.iter().find(|r| r.name == name).map_or(0, |r| r.damage)
        );
        // Quà đến bằng thư, gửi ở nhịp sau của đồng hồ boss: mở hòm thư tới khi có thư (người dưới ngưỡng thì xem
        // một lần sau 300 ms). Đủ ngưỡng 20 thì có thư quà tham gia (50 Xu, 1 Bình máu nhỏ); top 2 thêm thư 100 Xu;
        // kết liễu thêm thư 1 Bình nội lực nhỏ.
        let mut list = Vec::new();
        for _ in 0..30 {
            tokio::time::sleep(Duration::from_millis(100)).await;
            let got = exchange(&mut c.0, &mut c.1, c2s::MAIL_LIST, &[]).await;
            f.extend(got.iter().cloned());
            list = client::mail_list(find(&got, s2c::MAIL_LIST)).unwrap();
            if !list.is_empty() || me.damage < 20 {
                break;
            }
        }
        if me.damage < 20 {
            assert!(list.is_empty(), "dưới ngưỡng thì không có thư");
            assert!(all(&f, s2c::BOSS_REWARD).is_empty());
            continue;
        }
        let top = me.rank <= 2;
        let killed = killer.name == name;
        let titles: Vec<&str> = list.iter().map(|m| m.title.as_str()).collect();
        assert!(titles.contains(&"Quà tham gia Hổ Trắng"), "{titles:?}");
        let top_title = format!("Quà hạng {} Hổ Trắng", me.rank);
        assert_eq!(titles.contains(&top_title.as_str()), top, "{titles:?}");
        assert_eq!(titles.contains(&"Quà kết liễu Hổ Trắng"), killed);
        assert_eq!(list.len(), 1 + top as usize + killed as usize);
        assert!(list
            .iter()
            .all(|m| m.has_gift && !m.claimed && !m.read && m.sender == "Hệ Thống"));
        // Đang online: BossReward tóm tắt, mỗi thư một MailNew, Notice "… đã gửi vào hộp thư".
        let (spawn, boss_name, rtitles, lines) =
            boss::reward(find(&f, s2c::BOSS_REWARD)).expect("đủ ngưỡng thì có quà");
        assert_eq!((spawn, boss_name.as_str()), (BOSS, "Hổ Trắng"));
        assert_eq!(rtitles[0], "Quà tham gia bậc 1 (cấp 1+)");
        assert_eq!(rtitles.iter().any(|t| t.starts_with("Hạng ")), top);
        assert_eq!(rtitles.iter().any(|t| t == "Kết liễu"), killed);
        let xu = 50 + if top { 100 } else { 0 };
        assert_eq!(lines[0], format!("{xu} Xu"));
        assert!(lines.contains(&"1 Bình máu nhỏ".to_string()));
        assert_eq!(all(&f, s2c::MAIL_NEW).len(), list.len());
        assert!(all(&f, s2c::NOTICE)
            .iter()
            .any(|n| client::notice(n).unwrap() == "Quà tham gia Hổ Trắng đã gửi vào hộp thư"));
        // Nhận hết: Xu vào nhân vật, Bình máu nhỏ (đã khoá, nên không chồng vào bình cũ) vào ô mới.
        let got = exchange(&mut c.0, &mut c.1, c2s::MAIL_CLAIM_ALL, &[]).await;
        assert_eq!(
            client::notice(find(&got, s2c::NOTICE)),
            Some(format!("Đã nhận quà của {} thư", list.len()))
        );
        let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
        assert_eq!(info.character.xu, xu);
        let slots = client::bag_slots(find(&got, s2c::BAG_SLOTS)).unwrap();
        assert!(slots
            .iter()
            .filter_map(|(_, row)| row.as_ref())
            .any(|row| row.item_id == 1 && row.qty == 1 && row.locked));
        rewarded += 1;
    }
    assert!(
        rewarded >= 1,
        "300 sát thương chia cho 4 người: ít nhất một người đủ ngưỡng 20"
    );

    // Boss đã chết: chưa thách đấu được tới lần xuất hiện sau.
    let (r, w) = &mut ps[1];
    let got = exchange(r, w, c2s::CHALLENGE, &client::challenge(BOSS)).await;
    let n = client::notice(find(&got, s2c::NOTICE)).unwrap();
    assert!(n.starts_with("Hổ Trắng chưa xuất hiện"), "{n}");
    // Nước đi đến sau lúc boss chết không được tính.
    let got = exchange(r, w, c2s::BATTLE_MOVE, &[0, 0, 0, 1]).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Không ở trong trận")
    );
}

/// Người đã đánh đủ ngưỡng rồi thoát giữa trận: sát thương vẫn tính, boss chết thì thư quà vẫn gửi tới (nhân vật
/// offline); vào game lại thấy chấm đỏ của hòm thư, nhận hết thì có Xu và đồ.
#[tokio::test]
async fn a_player_who_left_still_gets_the_reward() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), cave(), fixed_day, |s| s).await;
    let mut a = new_player(addr, "tho_san_07", "Thợ Săn Bảy").await;
    let mut board = challenge(&mut a).await.board;
    let mut mine = 0;
    while mine < 20 {
        mine += dealt(&step(&mut a, &mut board).await);
    }
    drop(a);
    let mut b = new_player(addr, "tho_san_08", "Thợ Săn Tám").await;
    let mut board = challenge(&mut b).await.board;
    let mut end = None;
    for _ in 0..400 {
        let got = step(&mut b, &mut board).await;
        if let Some(f) = got.iter().find(|f| f.opcode == s2c::BATTLE_END) {
            end = client::battle_end(&f.payload);
            break;
        }
    }
    assert_eq!(end.map(|e| e.0), Some(1), "Thợ Săn Tám kết liễu");
    let got = exchange(&mut b.0, &mut b.1, c2s::BOSS_BOARD, &boss::ask_board(BOSS)).await;
    let rows = boss::board(find(&got, s2c::BOSS_BOARD)).unwrap().tiers[0]
        .rows
        .clone();
    let a_row = rows.iter().find(|r| r.name == "Thợ Săn Bảy").unwrap();
    assert_eq!(a_row.damage, mine);
    // Thư gửi ở nhịp sau của đồng hồ boss, cho cả người đã thoát.
    let me = store.character("tho_san_07").await.unwrap().unwrap().id;
    for _ in 0..50 {
        if store.mails(me, 50).await.unwrap().len() == 2 {
            break;
        }
        tokio::time::sleep(Duration::from_millis(100)).await;
    }
    let (mut r, mut w) = login(addr, "tho_san_07").await;
    let info = enter(&mut r, &mut w).await;
    assert_eq!(info.character.xu, 0, "quà nằm trong hòm thư, chưa nhận");
    // Có thư chưa đọc: MailUnread ngay sau các gói vào game.
    let f = read_frame(&mut r).await.unwrap();
    assert_eq!(f.opcode, s2c::MAIL_UNREAD);
    assert_eq!(client::mail_unread(&f.payload), Some(true));
    let got = exchange(&mut r, &mut w, c2s::MAIL_LIST, &[]).await;
    let list = client::mail_list(find(&got, s2c::MAIL_LIST)).unwrap();
    let titles: Vec<&str> = list.iter().map(|m| m.title.as_str()).collect();
    let top = format!("Quà hạng {} Hổ Trắng", a_row.rank);
    assert_eq!(titles.len(), 2, "{titles:?}");
    assert!(titles.contains(&top.as_str()) && titles.contains(&"Quà tham gia Hổ Trắng"));
    // Hai người, top 2: quà tham gia 50 Xu + 1 Bình máu nhỏ, thêm 100 Xu.
    let got = exchange(&mut r, &mut w, c2s::MAIL_CLAIM_ALL, &[]).await;
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(info.character.xu, 150);
}

/// Thua trận của mình thì chỉ mình ra: boss vẫn còn, sát thương đã gây vẫn tính, người khác thấy máu đã giảm.
#[tokio::test]
async fn a_loser_leaves_alone_and_keeps_the_damage() {
    let mut cat = cave();
    let m = cat.mobs.iter_mut().find(|m| m.id == 3).unwrap();
    m.attack = 5_000;
    m.accuracy = 10_000;
    let addr = start(Arc::new(MemoryStore::default()), cat, fixed_day, |s| s).await;
    let mut a = new_player(addr, "tho_san_05", "Thợ Săn Năm").await;
    let mut board = challenge(&mut a).await.board;
    let mut mine = 0;
    let mut end = None;
    for _ in 0..50 {
        let got = step(&mut a, &mut board).await;
        mine += dealt(&got);
        if let Some(f) = got.iter().find(|f| f.opcode == s2c::BATTLE_END) {
            end = client::battle_end(&f.payload);
            break;
        }
    }
    let end = end.expect("boss đánh 5.000 thì nhân vật cấp 1 phải thua");
    assert_eq!(end.0, 0, "thua");
    let got = exchange(&mut a.0, &mut a.1, c2s::BOSS_BOARD, &boss::ask_board(BOSS)).await;
    let b = boss::board(find(&got, s2c::BOSS_BOARD)).unwrap();
    assert_eq!((b.state, b.hp), (0, 300 - mine as u32), "boss vẫn còn");
    assert_eq!(b.me.map_or(0, |m| m.damage), mine);
    // Người khác vào sau thấy máu chung đã giảm.
    let mut c = new_player(addr, "tho_san_06", "Thợ Săn Sáu").await;
    let s = challenge(&mut c).await;
    assert_eq!(s.foe.hp, 300 - mine as u32);
    // Người vừa thua vào lại ngay được (game gốc: thua thì hồi đầy máu, vào lại ngay).
    let s = challenge(&mut a).await;
    assert_eq!(s.foe.hp, 300 - mine as u32);
    assert_eq!(s.player.hp, s.player.max_hp);
}
