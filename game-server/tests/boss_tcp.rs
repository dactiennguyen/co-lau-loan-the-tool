//! Boss thế giới qua TCP; boss mẫu Hổ Trắng (spawn 6, máu chung 300) của `tests/sample-world.toml`.

mod common;

use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::data::{Catalog, Start};
use game_core::match3::{Board, Move};
use game_protocol::{c2s, s2c, Frame};
use game_server::client::boss;
use game_server::client::{self, read_frame};
use game_storage::MailStore;
use game_storage::{MemoryStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

const BOSS: u32 = 6;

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

/// Một nước trên `(bàn, số thứ tự gói trận)` của người chơi đó.
async fn step(c: &mut Conn, fight: &mut (Board, u32)) -> Vec<Frame> {
    let mv = client::battle_move(&best_sword_move(&fight.0), fight.1);
    let got = exchange(&mut c.0, &mut c.1, c2s::BATTLE_MOVE, &mv).await;
    replay_all(&mut fight.0, &got);
    fight.1 = seq_after(&got, fight.1);
    got
}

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
        ("tho_san_01", "ThoSanMot"),
        ("tho_san_02", "ThoSanHai"),
        ("tho_san_03", "ThoSanBa"),
    ] {
        ps.push(new_player(addr, user, name).await);
    }
    let mut boards = Vec::new();
    for c in ps.iter_mut() {
        let s = challenge(c).await;
        assert_eq!((s.spawn, s.name.as_str()), (BOSS, "Hổ Trắng"));
        assert_eq!((s.foe.hp, s.foe.max_hp), (300, 300));
        assert_eq!(
            s.kind, 1,
            "boss thế giới: kiểu trận 1 như Bạch Hổ của game gốc"
        );
        boards.push((s.board, 0));
    }

    let mut quitter = new_player(addr, "tho_san_04", "ThoSanBon").await;
    let mut qb = (challenge(&mut quitter).await.board, 0);
    let quit_dmg = dealt(&step(&mut quitter, &mut qb).await);
    drop(quitter);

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
    for e in &ends {
        assert_eq!(e.as_ref().unwrap(), &(1, 0, 0, vec![]));
    }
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
        let mobs = client::mobs(find(f, s2c::MOBS)).unwrap();
        assert_eq!(mobs.iter().find(|m| m.spawn == BOSS).unwrap().state, 2);
    }

    let (r, w) = &mut ps[0];
    let got = exchange(r, w, c2s::BOSS_BOARD, &boss::ask_board(BOSS)).await;
    let b = boss::board(find(&got, s2c::BOSS_BOARD)).unwrap();
    // Bảng đẩy lúc boss chết có thể tới trong lần hỏi này (máy chậm): giữ lại cho người 0, khỏi chờ một bảng không tới nữa.
    frames[0].extend(got.iter().filter(|f| f.opcode == s2c::BOSS_BOARD).cloned());
    assert_eq!((b.state, b.session, b.hp, b.max_hp), (1, 1, 0, 300));
    let rows = &b.tiers[0].rows;
    let total: u64 = rows.iter().map(|r| r.damage).sum();
    assert_eq!(total, 300, "tổng sát thương đúng bằng máu chung: {rows:?}");
    let killer = b.killer.clone().expect("có người kết liễu");
    if quit_dmg > 0 {
        let q = rows.iter().find(|r| r.name == "ThoSanBon").unwrap();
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
        let name = ["ThoSanMot", "ThoSanHai", "ThoSanBa"][i];
        assert_eq!(
            me.damage,
            rows.iter().find(|r| r.name == name).map_or(0, |r| r.damage)
        );
        // Ngưỡng 20: 50 Xu + 1 Bình máu nhỏ; top 2: thêm 100 Xu; kết liễu: thêm 1 Bình nội lực nhỏ.
        // Server gửi BossReward sau khi đã lưu hết thư: chỉ tin danh sách thư hỏi SAU lần thấy BossReward. Hỏi ngay khi thấy
        // thư đầu tiên thì có lúc mới có một phần thư và chưa có BossReward (CI 28/12/2026).
        let mut list = Vec::new();
        let mut reward_seen = false;
        for _ in 0..30 {
            tokio::time::sleep(Duration::from_millis(100)).await;
            let got = exchange(&mut c.0, &mut c.1, c2s::MAIL_LIST, &[]).await;
            f.extend(got.iter().cloned());
            list = client::mail_list(find(&got, s2c::MAIL_LIST)).unwrap();
            if me.damage < 20 || reward_seen {
                break;
            }
            reward_seen = f.iter().any(|f| f.opcode == s2c::BOSS_REWARD);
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
        // Quà kết liễu khai bằng ô ngẫu nhiên một món: món đã bốc hiện ở BossReward và vào túi, chỉ của người kết liễu.
        assert_eq!(lines.contains(&"1 Bình nội lực nhỏ".to_string()), killed);
        assert_eq!(
            slots
                .iter()
                .filter_map(|(_, row)| row.as_ref())
                .any(|row| row.item_id == 2 && row.qty == 1 && row.locked),
            killed
        );
        rewarded += 1;
    }
    assert!(
        rewarded >= 1,
        "300 sát thương chia cho 4 người: ít nhất một người đủ ngưỡng 20"
    );

    let (r, w) = &mut ps[1];
    let got = exchange(r, w, c2s::CHALLENGE, &client::challenge(BOSS)).await;
    let n = client::notice(find(&got, s2c::NOTICE)).unwrap();
    assert!(n.starts_with("Hổ Trắng chưa xuất hiện"), "{n}");
    let got = exchange(
        r,
        w,
        c2s::BATTLE_MOVE,
        &client::battle_move(&Move::new(0, 0, 0, 1), 0),
    )
    .await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Không ở trong trận")
    );

    // Lịch sử phiên (docs/rules/boss.md#lịch-sử-phiên): server ghi ngoài khoá boss ngay sau khi phiên hết.
    let (r, w) = &mut ps[0];
    let mut page = None;
    for _ in 0..50 {
        let got = exchange(r, w, c2s::BOSS_HISTORY, &boss::ask_history(0, 1)).await;
        let p = boss::history(find(&got, s2c::BOSS_HISTORY)).unwrap();
        if p.4.len() == 1 {
            page = Some(p);
            break;
        }
        tokio::time::sleep(Duration::from_millis(100)).await;
    }
    let (spawn, n, pages, total, rows) = page.expect("phiên vừa hết có trong lịch sử");
    assert_eq!((spawn, n, pages, total), (BOSS, 1, 1, 1));
    let s = &rows[0];
    assert_eq!(s.end, game_core::boss::End::Killed);
    assert_eq!(
        s.killer.as_ref().map(|k| k.name.as_str()),
        Some(killer.name.as_str())
    );
    assert_eq!(s.leaders.len(), 1);
    assert_eq!(s.leaders[0].row, b.tiers[0].rows[0]);
    assert!(s.started > 0 && s.ended >= s.started);
    let got = exchange(r, w, c2s::BOSS_SESSION, &boss::ask_session(s.id)).await;
    let (id, ended, past) = boss::session(find(&got, s2c::BOSS_SESSION)).unwrap();
    assert_eq!((id, ended), (s.id, s.ended));
    assert_eq!(
        (past.state, past.next_open, past.hp, past.max_hp),
        (1, 0, 0, 300)
    );
    assert_eq!(past.tiers, b.tiers, "cùng bảng như lúc phiên hết");
    assert_eq!(past.killer, b.killer);
    assert_eq!(past.me, b.me, "dòng của người xem");
    let got = exchange(r, w, c2s::BOSS_SESSION, &boss::ask_session(999_999)).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Không tìm thấy phiên boss 999999")
    );
    let got = exchange(r, w, c2s::BOSS_HISTORY, &boss::ask_history(BOSS, 2)).await;
    let (_, n, pages, total, rows) = boss::history(find(&got, s2c::BOSS_HISTORY)).unwrap();
    assert_eq!(
        (n, pages, total, rows.len()),
        (2, 1, 1, 0),
        "trang sau trang cuối: trống"
    );
}

#[tokio::test]
async fn a_player_who_left_still_gets_the_reward() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), cave(), fixed_day, |s| s).await;
    let mut a = new_player(addr, "tho_san_07", "ThoSanBay").await;
    let mut board = (challenge(&mut a).await.board, 0);
    let mut mine = 0;
    while mine < 20 {
        mine += dealt(&step(&mut a, &mut board).await);
    }
    drop(a);
    let mut b = new_player(addr, "tho_san_08", "ThoSanTam").await;
    let mut board = (challenge(&mut b).await.board, 0);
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
    let a_row = rows.iter().find(|r| r.name == "ThoSanBay").unwrap();
    assert_eq!(a_row.damage, mine);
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
    let f = read_frame(&mut r).await.unwrap();
    assert_eq!(f.opcode, s2c::MAIL_UNREAD);
    assert_eq!(client::mail_unread(&f.payload), Some(true));
    let got = exchange(&mut r, &mut w, c2s::MAIL_LIST, &[]).await;
    let list = client::mail_list(find(&got, s2c::MAIL_LIST)).unwrap();
    let titles: Vec<&str> = list.iter().map(|m| m.title.as_str()).collect();
    let top = format!("Quà hạng {} Hổ Trắng", a_row.rank);
    assert_eq!(titles.len(), 2, "{titles:?}");
    assert!(titles.contains(&top.as_str()) && titles.contains(&"Quà tham gia Hổ Trắng"));
    let got = exchange(&mut r, &mut w, c2s::MAIL_CLAIM_ALL, &[]).await;
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(info.character.xu, 150);
}

#[tokio::test]
async fn a_loser_leaves_alone_and_keeps_the_damage() {
    let mut cat = cave();
    let m = cat.mobs.iter_mut().find(|m| m.id == 3).unwrap();
    m.attack = 5_000;
    m.accuracy = 10_000;
    // Trận tính giờ: boss không đi viên, đánh theo đồng hồ; rút nhịp xuống 2 s cho test.
    cat.battle.timed_blow_secs = (2, 2);
    let addr = start(Arc::new(MemoryStore::default()), cat, fixed_day, |s| s).await;
    let mut a = new_player(addr, "tho_san_05", "ThoSanNam").await;
    let s = challenge(&mut a).await;
    assert_eq!(
        (s.kind, s.turn_secs),
        (1, 2),
        "giây lượt là giây tới đòn đầu"
    );
    let mut board = (s.board, 0);
    let mut mine = 0;
    // Đi liên tục, không có lượt của boss.
    for _ in 0..3 {
        let got = step(&mut a, &mut board).await;
        assert!(all(&got, s2c::BATTLE_TURN)
            .iter()
            .all(|p| client::battle_turn(p).unwrap().side == 0));
        mine += dealt(&got);
    }
    let got = read_until(&mut a.0, s2c::BATTLE_END).await;
    let blow = client::battle_blow(find(&got, s2c::BATTLE_BLOW)).unwrap();
    assert_eq!(
        (blow.3.hp, blow.5, blow.6),
        (0, 255, 0),
        "một đòn 5.000 là hết HP, hết trận"
    );
    let end = client::battle_end(find(&got, s2c::BATTLE_END)).unwrap();
    assert_eq!(end.0, 0, "thua");
    let got = exchange(&mut a.0, &mut a.1, c2s::BOSS_BOARD, &boss::ask_board(BOSS)).await;
    let b = boss::board(find(&got, s2c::BOSS_BOARD)).unwrap();
    assert_eq!((b.state, b.hp), (0, 300 - mine as u32), "boss vẫn còn");
    assert_eq!(b.me.map_or(0, |m| m.damage), mine);
    let mut c = new_player(addr, "tho_san_06", "ThoSanSau").await;
    let s = challenge(&mut c).await;
    assert_eq!(s.foe.hp, 300 - mine as u32);
    let s = challenge(&mut a).await;
    assert_eq!(s.foe.hp, 300 - mine as u32);
    assert_eq!(s.player.hp, s.player.max_hp);
}

#[tokio::test]
async fn joining_sends_the_shared_hp_and_board_zero_means_the_world_boss() {
    let addr = start(Arc::new(MemoryStore::default()), cave(), fixed_day, |s| s).await;
    let mut a = new_player(addr, "tho_san_07", "ThoSanBay").await;
    let got = exchange(&mut a.0, &mut a.1, c2s::CHALLENGE, &client::challenge(BOSS)).await;
    let ops = opcodes(&got);
    let start = ops.iter().position(|&o| o == s2c::BATTLE_START).unwrap();
    let hp = ops
        .iter()
        .position(|&o| o == s2c::BOSS_HP)
        .expect("BossHp lúc vào trận");
    assert!(hp > start, "BossHp đi sau BattleStart");
    let (spawn, s) = boss::hp(&got[hp].payload).unwrap();
    assert_eq!((spawn, s.hp, s.max_hp, s.session), (BOSS, 300, 300, 1));

    let got = exchange(&mut a.0, &mut a.1, c2s::BOSS_BOARD, &boss::ask_board(0)).await;
    let b = boss::board(find(&got, s2c::BOSS_BOARD)).unwrap();
    assert_eq!(
        (b.spawn, b.state, b.hp),
        (BOSS, 0, 300),
        "spawn 0: boss thế giới đầu tiên"
    );
    let got = exchange(
        &mut a.0,
        &mut a.1,
        c2s::BOSS_HISTORY,
        &boss::ask_history(0, 0),
    )
    .await;
    assert_eq!(
        boss::history(find(&got, s2c::BOSS_HISTORY)),
        Some((BOSS, 1, 0, 0, vec![])),
        "chưa có phiên nào hết; trang 0 coi như 1"
    );
    let got = exchange(
        &mut a.0,
        &mut a.1,
        c2s::BOSS_HISTORY,
        &boss::ask_history(77, 1),
    )
    .await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Không có boss thế giới 77")
    );
}
