//! Bản đồ thế giới, khoá bản đồ, cổng đặc biệt qua TCP (`docs/rules/movement.md#khoá-bản-đồ`, số đo của game gốc ở
//! docs/app/map-travel.md), trên thế giới thật (`data/world.toml`).

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::Catalog;
use game_core::model::QuestProgress;
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, read_frame, write_frame};
use game_storage::{MemoryStore, Store};

/// Lời từ chối của `s2c/1256` game gốc.
const QUEST: &str = "Bạn cần hoàn thành nhiệm vụ trước khi tới đây";

fn level_text(level: u16, map: &str) -> String {
    format!("Bạn phải đạt cấp {level} mới vào được {map}")
}

fn notices(got: &[Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .into_iter()
        .map(|p| client::notice(p).unwrap())
        .collect()
}

/// Đặt cấp và nhiệm vụ chính đang làm (mọi nhiệm vụ trước đã xong) thẳng trong database.
async fn set_story(store: &Arc<dyn Store>, user: &str, level: u16, quest: u32) {
    let id = store.character(user).await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(move |p| {
                p.character.level = level;
                p.quests = (1..=quest)
                    .map(|q| QuestProgress {
                        quest_id: q,
                        step: 0,
                        progress: 0,
                        done: q < quest,
                    })
                    .collect();
            }),
        )
        .await
        .unwrap();
}

fn locked(info: &client::WorldMapInfo) -> Vec<usize> {
    (0..info.rows.len())
        .filter(|&i| info.rows[i].1)
        .map(|i| i + 1)
        .collect()
}

#[tokio::test]
async fn world_map_locks_entries_and_special_portals() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = Catalog::builtin();
    let addr = start(store.clone(), cat, fixed_day, |s| s).await;
    let user = "travel_01";
    let (mut r, mut w) = new_player(addr, user, "LuKhach").await;

    // Cấp 1 ở M1: mọi dòng khoá trừ M1 (như phamnguyen cấp 2 ở MT1); không có lần nào đổi chỗ.
    let got = exchange(&mut r, &mut w, c2s::WORLD_MAP, &[]).await;
    let wm = client::world_map(find(&got, s2c::WORLD_MAP)).unwrap();
    assert!(!wm.open);
    assert_eq!(wm.current, 0);
    // + M26–M29 đóng giữ chỗ, M30 Tuyết Lĩnh, M31 Hỏa Diệm Sơn (ô thêm 10/12), M32 đóng giữ chỗ, M33 Vạn Độc Trạch,
    // M34 Bích Hải Đảo
    assert_eq!(wm.rows.len(), 34);
    assert_eq!(locked(&wm), (2..=34).collect::<Vec<_>>());
    assert_eq!(wm.rows[2], (130, true));
    assert_eq!(wm.rows[15], (150, true)); // M16 Thiên Môn vẽ mới, mở cấp 150
    assert_eq!(wm.rows[16], (170, true)); // M17 Mẫu Sơn vẽ mới, mở cấp 170

    let got = exchange(&mut r, &mut w, c2s::ENTER_REGION, &client::enter_region(1)).await;
    assert_eq!(notices(&got), [level_text(10, "Trại Vân Sơn")]);
    assert!(all(&got, s2c::MAP).is_empty());
    let got = exchange(&mut r, &mut w, c2s::ENTER_REGION, &client::enter_region(15)).await;
    assert_eq!(notices(&got), [level_text(150, "Thiên Môn")]);

    // Như HB1 (cấp 146, nhiệm vụ 59): M3 khoá vì nhiệm vụ; M16, M17 (game gốc chưa mở) bản làm lại khoá vì cấp.
    set_story(&store, user, 146, 59).await;
    let got = exchange(&mut r, &mut w, c2s::WORLD_MAP, &[]).await;
    let wm = client::world_map(find(&got, s2c::WORLD_MAP)).unwrap();
    assert_eq!(locked(&wm), [3, 16, 17, 26, 27, 28, 29, 30, 31, 32, 33, 34]);
    let got = exchange(&mut r, &mut w, c2s::ENTER_REGION, &client::enter_region(2)).await;
    assert_eq!(notices(&got), [QUEST]);
    let got = exchange(&mut r, &mut w, c2s::ENTER_REGION, &client::enter_region(16)).await;
    assert_eq!(notices(&got), [level_text(170, "Mẫu Sơn")]);

    // Luyện Ngục 5 vào thẳng từ M1, ở chỗ đến chung (x 108); cổng ra về Cổng Luyện Ngục (M15, mở từ 12/12, game gốc chặn).
    let got = exchange(&mut r, &mut w, c2s::ENTER_REGION, &client::enter_region(21)).await;
    assert_eq!(
        opcodes(&got)[..5],
        [
            s2c::MAP,
            s2c::ZONE,
            s2c::MOB_BOSSES,
            s2c::MOBS,
            s2c::PLAYERS
        ]
    );
    let map = client::map(find(&got, s2c::MAP)).unwrap();
    assert_eq!((map.id, map.x), (22, 108));
    assert!(map.portals.iter().any(|p| p.0 == 2122));
    let got = exchange(&mut r, &mut w, c2s::USE_PORTAL, &client::portal(2122)).await;
    let map = client::map(find(&got, s2c::MAP)).unwrap();
    assert_eq!((map.id, map.x), (15, 366));

    // Cổng Luyện Ngục (M15): biển "Trở Về" mở Bản đồ thế giới, không đổi bản đồ.
    let got = exchange(&mut r, &mut w, c2s::ENTER_REGION, &client::enter_region(14)).await;
    assert_eq!(client::map(find(&got, s2c::MAP)).unwrap().id, 15);
    let got = exchange(&mut r, &mut w, c2s::USE_PORTAL, &client::portal(1415)).await;
    assert_eq!(opcodes(&got), [s2c::WORLD_MAP]);
    let wm = client::world_map(find(&got, s2c::WORLD_MAP)).unwrap();
    assert!(wm.open);
    assert_eq!(wm.current, 14);

    // Nhiệm vụ 60 mở Cổ Phong; vào là xong bước "Đến vùng đất Cổ Phong".
    set_story(&store, user, 146, 60).await;
    let got = exchange(&mut r, &mut w, c2s::ENTER_REGION, &client::enter_region(2)).await;
    assert_eq!(client::map(find(&got, s2c::MAP)).unwrap().id, 3);
    let quests = client::quests(find(&got, s2c::QUESTS)).unwrap();
    let q60 = quests.iter().find(|q| q.id == 60).unwrap();
    assert!(q60.step >= 1);
    let got = exchange(&mut r, &mut w, c2s::WORLD_MAP, &[]).await;
    let wm = client::world_map(find(&got, s2c::WORLD_MAP)).unwrap();
    assert_eq!(
        (wm.current, locked(&wm)),
        (2, vec![16, 17, 26, 27, 28, 29, 30, 31, 32, 33, 34])
    );
}

#[tokio::test]
async fn bad_world_map_packets_close_the_connection() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store, Catalog::builtin(), fixed_day, |s| s).await;
    for (user, name, opcode, body) in [
        ("travel_02", "LuKhachHai", c2s::ENTER_REGION, vec![1, 2]),
        ("travel_03", "LuKhachBa", c2s::WORLD_MAP, vec![0]),
    ] {
        let (mut r, mut w) = new_player(addr, user, name).await;
        write_frame(&mut w, opcode, &body).await.unwrap();
        // Gói tự gửi sau khi vào game (Phúc lợi…) có thể tới trước.
        loop {
            match read_frame(&mut r).await {
                Ok(f) if f.opcode == s2c::ERROR => break,
                Ok(_) => continue,
                Err(e) => panic!("đóng kết nối mà không có Error: {e:?}"),
            }
        }
    }
}
