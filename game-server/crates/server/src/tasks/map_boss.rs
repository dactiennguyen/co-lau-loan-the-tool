//! Đồng hồ boss bản đồ máu chung (`docs/rules/boss.md#boss-bản-đồ`): mỗi nhịp đồng bộ với cấu hình đang chạy (admin
//! đổi được lúc chạy), cho con mới xuất hiện, báo khu có thay đổi.

use std::collections::BTreeMap;
use std::sync::Mutex;

use game_core::boss::{BossNotice, Change, MapBosses};

use crate::prelude::*;

pub const TICK: Duration = Duration::from_millis(500);

/// Trạng thái mới đã đồng bộ với `cat` (lúc khởi động hay đổi cả catalog trong test).
pub(crate) fn fresh(cat: &Catalog) -> Arc<Mutex<MapBosses>> {
    let mut b = MapBosses::new(common::time::now_ms());
    b.sync(cat, common::time::now_ms());
    // Boss lang thang ra lúc khởi động không qua `report`: nhịp đầu báo "vẫn đang ở" cho cả server.
    b.remind_soon();
    Arc::new(Mutex::new(b))
}

pub(crate) async fn run(shared: Shared) {
    let mut every = tokio::time::interval(TICK);
    every.set_missed_tick_behavior(tokio::time::MissedTickBehavior::Skip);
    loop {
        every.tick().await;
        refresh(&shared);
    }
}

/// Đồng bộ rồi báo: gói Mobs cho khu có thay đổi, lời báo "BOSS … đang ở …" cho con mới xuất hiện (chỉ khung chat, không
/// lên thanh tin chạy: chủ game chọn 05/12). Admin gọi
/// ngay sau khi đổi cấu hình hay "Ra ngay" để không chờ nhịp kế tiếp; trả các thay đổi.
pub fn refresh(shared: &Shared) -> Vec<Change> {
    let cat = shared.cat();
    let now = common::time::now_ms();
    let (changes, reminders) = {
        let mut b = shared.map_bosses.lock().unwrap();
        let changes = b.sync(&cat, now);
        (changes, b.reminders(now))
    };
    report(shared, &cat, &changes);
    for (spawn, zone) in reminders {
        let (boss, _, map) = crate::handlers::boss::names(&cat, spawn);
        // Như s2c/45 gốc: "Hổ Tinh vẫn đang ở Bạch Nham khu 79".
        let still = BossNotice::MapBossStill { boss, map, zone };
        shared.presence.announce_chat_only(&crate::text::tr(&still));
    }
    changes
}

pub(crate) fn report(shared: &Shared, cat: &Catalog, changes: &[Change]) {
    let mut spawned: BTreeMap<u32, Vec<u8>> = BTreeMap::new();
    for c in changes {
        let (spawn, zone) = match *c {
            Change::Spawned { spawn, zone } => {
                spawned.entry(spawn).or_default().push(zone);
                (spawn, zone)
            }
            Change::Removed { spawn, zone } => (spawn, zone),
        };
        let Some(map) = cat.spawn(spawn).map(|s| s.map) else {
            continue;
        };
        send_mobs_to_room(shared, map, zone);
    }
    for (spawn, zones) in spawned {
        let (boss, _, map) = crate::handlers::boss::names(cat, spawn);
        if cat.map_boss(spawn).is_some_and(|d| d.roam.is_some()) {
            // Boss lang thang, như s2c/45 gốc: "Hổ Tinh đã xuất hiện tại Tam Khê khu 52".
            for zone in zones {
                let appeared = BossNotice::MapBossAppeared {
                    boss: boss.clone(),
                    map: map.clone(),
                    zone,
                };
                shared
                    .presence
                    .announce_chat_only(&crate::text::tr(&appeared));
            }
            continue;
        }
        // Câu như s2c/45 của game gốc ("BOSS Thủ Lĩnh Sơn Tặc đang ở Làng Thanh Khê: khu 0, 1, …"), báo lúc xuất hiện.
        let here = BossNotice::MapBossZones { boss, map, zones };
        shared.presence.announce_chat_only(&crate::text::tr(&here));
    }
}

/// Gửi lại gói Mobs cho mọi khu đang có người (sau khi quản trị viên sửa chỉ số quái hay chỗ quái đứng).
pub fn resend_mobs(shared: &Shared) {
    let cat = shared.cat();
    for m in &cat.maps {
        for (zone, n) in shared.presence.zone_counts(m.id).iter().enumerate() {
            if *n > 0 {
                // Quản trị viên có thể vừa đổi cờ boss: gửi lại mã boss trước Mobs.
                let bosses = crate::packets::battle::mob_bosses_body(shared, m.id, zone as u8);
                shared
                    .presence
                    .send_in_room((m.id, zone as u8), s2c::MOB_BOSSES, &bosses);
                let body = crate::packets::battle::mobs_body(shared, m.id, zone as u8);
                shared
                    .presence
                    .send_in_room((m.id, zone as u8), s2c::MOBS, &body);
            }
        }
    }
}

fn send_mobs_to_room(shared: &Shared, map: u16, zone: u8) {
    let here = shared
        .presence
        .zone_counts(map)
        .get(zone as usize)
        .copied()
        .unwrap_or(0);
    if here > 0 {
        let body = crate::packets::battle::mobs_body(shared, map, zone);
        shared.presence.send_in_room((map, zone), s2c::MOBS, &body);
    }
}
