//! Boss bản đồ máu chung qua TCP (`docs/rules/boss.md#boss-bản-đồ`): mẫu thêm boss "Thủ Lĩnh Mẫu" (spawn 7, bản đồ 2)
//! với `[[map_boss]]` ở khu 0 và 1, máu chung 300, xuất hiện lại sau 1 giây.

mod common;

use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::data::{Catalog, Start, SAMPLE};
use game_core::match3::Board;
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, zones as zc};
use game_storage::MemoryStore;
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

const BOSS: u32 = 7;

const EXTRA: &str = r#"
[[mob]]
id = 4
name = "Thủ Lĩnh Mẫu"
level = 5
element = 1
hp = 900
attack = 0
defense = 0
boss = true
skills = []

[[spawn]]
id = 7
mob = 4
map = 2
x = 2300
y = 400
respawn_secs = 40

[[map_boss]]
spawn = 7
zones = [0, 1]
hp = 300
respawn_secs = 1
"#;

fn world() -> Catalog {
    world_with("")
}

fn world_with(more: &str) -> Catalog {
    let mut cat = Catalog::parse(&format!("{SAMPLE}\n{EXTRA}{more}")).unwrap();
    cat.start = Start {
        map: 2,
        x: 2280,
        y: 400,
    };
    cat
}

type Conn = (OwnedReadHalf, OwnedWriteHalf);

async fn challenge(c: &mut Conn) -> Vec<Frame> {
    exchange(&mut c.0, &mut c.1, c2s::CHALLENGE, &client::challenge(BOSS)).await
}

/// Một nước trên `(bàn, số thứ tự gói trận)` của người chơi đó.
async fn step(c: &mut Conn, fight: &mut (Board, u32)) -> Vec<Frame> {
    let mv = client::battle_move(&best_sword_move(&fight.0), fight.1);
    let got = exchange(&mut c.0, &mut c.1, c2s::BATTLE_MOVE, &mv).await;
    replay_all(&mut fight.0, &got);
    fight.1 = seq_after(&got, fight.1);
    got
}

fn boss_state(frames: &[Frame]) -> Option<u8> {
    let rows = client::mobs(find(frames, s2c::MOBS))?;
    rows.iter().find(|m| m.spawn == BOSS).map(|m| m.state)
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
async fn two_players_share_one_boss_hp_in_their_zone() {
    let addr = start(Arc::new(MemoryStore::default()), world(), fixed_day, |s| s).await;
    let mut a = new_player(addr, "thu_linh_01", "DanhBossMot").await;
    let mut b = new_player(addr, "thu_linh_02", "DanhBossHai").await;

    // Cùng khu 0: cả hai vào trận với cùng một thanh máu 300 (không ai giữ riêng con boss).
    let mut boards = Vec::new();
    for c in [&mut a, &mut b] {
        let got = challenge(c).await;
        let s = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
        assert_eq!((s.spawn, s.foe.hp, s.foe.max_hp), (BOSS, 300, 300));
        assert_eq!(s.kind, 0, "boss bản đồ: kiểu trận 0 như quái thường");
        boards.push((s.board, 0));
    }

    // Người ở khu không có trong danh sách không thấy boss.
    let mut c = new_player(addr, "thu_linh_03", "DungKhuNam").await;
    let got = exchange(&mut c.0, &mut c.1, c2s::ZONE_SWITCH, &zc::switch(5)).await;
    assert_eq!(boss_state(&got), Some(2));
    let got = challenge(&mut c).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Thủ Lĩnh Mẫu chưa xuất hiện ở khu này")
    );

    let mut ends: Vec<Option<client::BattleEnd>> = vec![None, None];
    let mut total = 0;
    let conns = [&mut a, &mut b];
    let [ca, cb] = conns;
    for _ in 0..400 {
        for (i, conn) in [&mut *ca, &mut *cb].into_iter().enumerate() {
            if ends[i].is_some() {
                continue;
            }
            let got = step(conn, &mut boards[i]).await;
            total += dealt(&got);
            if let Some(f) = got.iter().find(|f| f.opcode == s2c::BATTLE_END) {
                ends[i] = client::battle_end(&f.payload);
            }
        }
        if ends.iter().all(Option::is_some) {
            break;
        }
    }
    let ends: Vec<client::BattleEnd> = ends.into_iter().map(Option::unwrap).collect();
    // Cả hai thắng; đúng một người kết liễu có thưởng, người kia thắng không thưởng.
    assert!(ends.iter().all(|e| e.0 == 1), "{ends:?}");
    let rewarded = ends.iter().filter(|e| e.1 > 0).count();
    assert_eq!(rewarded, 1, "{ends:?}");
    assert!(ends.iter().any(|e| e == &(1, 0, 0, vec![])), "{ends:?}");
    assert!(total >= 300, "tổng sát thương hai người {total}");

    // Con ở khu 0 đã chết: chưa đánh được; 1 giây sau con mới ra ở khu còn trống (khu 0).
    let got = challenge(&mut *ca).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Thủ Lĩnh Mẫu chưa xuất hiện ở khu này")
    );
    tokio::time::sleep(Duration::from_millis(1_700)).await;
    let got = challenge(&mut *ca).await;
    let s = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    assert_eq!((s.foe.hp, s.foe.max_hp), (300, 300));
}

#[tokio::test]
async fn disabling_at_runtime_ends_the_fight_without_reward_and_hides_the_boss() {
    let cell: Arc<std::sync::Mutex<Option<Arc<game_server::CatalogCell>>>> = Arc::default();
    let keep = cell.clone();
    let addr = start(
        Arc::new(MemoryStore::default()),
        world(),
        fixed_day,
        move |s| {
            *keep.lock().unwrap() = Some(s.catalog.clone());
            s
        },
    )
    .await;
    let mut a = new_player(addr, "thu_linh_04", "DangDanhBoss").await;
    let got = challenge(&mut a).await;
    let mut board = (
        client::battle_start(find(&got, s2c::BATTLE_START))
            .unwrap()
            .board,
        0,
    );

    // Admin tắt boss lúc đang đánh: đồng hồ 0,5 s bỏ mọi con.
    let off = world_with("enabled = false\n");
    cell.lock()
        .unwrap()
        .clone()
        .unwrap()
        .replace(off, "map_bosses");
    tokio::time::sleep(Duration::from_millis(1_200)).await;

    // Nước kế tiếp: thắng không thưởng (không thành trận quái thường).
    let got = step(&mut a, &mut board).await;
    let end = client::battle_end(find(&got, s2c::BATTLE_END)).unwrap();
    assert_eq!(end, (1, 0, 0, vec![]));

    // Tắt rồi: không đánh được ở khu nào, gói Mobs báo trạng thái 2.
    let got = challenge(&mut a).await;
    assert_eq!(
        client::notice(find(&got, s2c::NOTICE)).as_deref(),
        Some("Thủ Lĩnh Mẫu chưa xuất hiện ở khu này")
    );
    let got = exchange(&mut a.0, &mut a.1, c2s::ZONE_SWITCH, &zc::switch(1)).await;
    assert_eq!(boss_state(&got), Some(2));
}

#[tokio::test]
async fn a_roaming_boss_fights_by_turns_by_default_and_by_the_clock_when_admin_says_so() {
    let roaming = |more: &str| {
        let mut cat = world_with(&format!("roam = \"Thử\"\n{more}"));
        cat.map_bosses[0].hp = Some(1_000_000);
        cat.map_bosses[0].zones = vec![0];
        cat
    };
    let store = Arc::new(MemoryStore::default());
    let by_turns = roaming("blow_pct = [90, 90]\nturn_blow_pct = [40, 40]\nturn_kill_pct = 0\n");
    let addr = start(store, by_turns, fixed_day, |s| s).await;
    let mut a = new_player(addr, "yeu_ma_01", "DanhYeuMa").await;
    let got = challenge(&mut a).await;
    let s = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    assert_eq!((s.kind, s.foe.hp), (0, 1_000_000), "mặc định theo lượt");
    // Boss có Tấn công 0: mọi đòn là 40% máu tối đa, và đánh trong lượt của nó chứ không theo đồng hồ.
    let hit = (s.player.max_hp * 40).div_ceil(100);
    let mut fight = (s.board, 0);
    let (mut hits, mut end) = (0, None);
    for _ in 0..400 {
        let got = step(&mut a, &mut fight).await;
        assert!(all(&got, s2c::BATTLE_BLOW).is_empty());
        for t in all(&got, s2c::BATTLE_TURN) {
            let t = client::battle_turn(t).unwrap();
            if t.side == 1 && t.damage > 0 {
                assert!(t.damage == hit || t.player.hp == 0, "{t:?}");
                hits += 1;
            }
        }
        if let Some(f) = got.iter().find(|f| f.opcode == s2c::BATTLE_END) {
            end = client::battle_end(&f.payload);
            break;
        }
    }
    assert_eq!(
        end,
        Some((0, 0, 0, vec![])),
        "thua không mất, không được gì"
    );
    assert!(hits >= 3, "{hits}");
    // Thua thì vào lại đánh tiếp ngay con đó, máu chung giữ phần đã trừ.
    let got = challenge(&mut a).await;
    let s = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    assert!(s.foe.hp < 1_000_000);
    assert_eq!(s.player.hp, s.player.max_hp);

    let store = Arc::new(MemoryStore::default());
    let timed = roaming("fight = \"timed\"\n");
    let addr = start(store, timed, fixed_day, |s| s).await;
    let mut b = new_player(addr, "yeu_ma_02", "DanhTinhGio").await;
    let got = challenge(&mut b).await;
    let s = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    assert_eq!(s.kind, 1, "admin đặt tính giờ");
}
