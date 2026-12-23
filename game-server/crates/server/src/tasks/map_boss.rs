//! Đồng hồ boss bản đồ máu chung (`docs/rules/boss.md#boss-bản-đồ`): mỗi nhịp đồng bộ với cấu hình đang chạy (admin
//! đổi được lúc chạy), cho con mới xuất hiện, báo khu có thay đổi.

use std::collections::BTreeMap;
use std::sync::Mutex;

use game_core::boss::{BossNotice, Change, MapBosses, RoamLoot};

use crate::prelude::*;
use crate::text::tr;

pub const TICK: Duration = Duration::from_millis(500);

/// Trạng thái mới đã đồng bộ với `cat` (lúc khởi động hay đổi cả catalog trong test).
pub(crate) fn fresh(cat: &Catalog) -> Arc<Mutex<MapBosses>> {
    let mut b = MapBosses::new(common::time::now_ms());
    b.sync(cat, common::time::now_ms());
    // Boss lang thang ra lúc khởi động không qua `report`: nhịp đầu báo "vẫn đang ở" cho cả server.
    b.remind_soon();
    Arc::new(Mutex::new(b))
}

/// Khoá trạng thái boss bản đồ. Một kết nối panic lúc giữ khoá không được làm việc nền này panic theo (việc nền chết là
/// cả server dừng, `shutdown::Supervisor`): lấy lại khoá như các khoá khác của server.
fn bosses(shared: &Shared) -> std::sync::MutexGuard<'_, MapBosses> {
    shared.map_bosses.lock().unwrap_or_else(|e| e.into_inner())
}

pub(crate) async fn run(shared: Shared) {
    let mut every = tokio::time::interval(TICK);
    every.set_missed_tick_behavior(tokio::time::MissedTickBehavior::Skip);
    loop {
        every.tick().await;
        refresh(&shared);
        flush(&shared);
    }
}

/// Đống đồ của các boss lang thang vừa chết: báo cả server và giao việc gửi thư quà chia. Đồng hồ gọi mỗi nhịp; lúc dừng
/// server `net::serve` gọi thêm một lần (đống đồ của nhịp cuối chưa kịp lấy) rồi chờ các việc gửi thư (`Shared::spawn_job`).
pub(crate) fn flush(shared: &Shared) {
    // Giữ dấu việc từ trước khi lấy đống đồ khỏi bộ nhớ tới khi mọi thư đã thành việc `spawn_job`: lúc dừng, `serve`
    // không thể thấy "không còn việc nào" giữa hai bước (đống đồ đã lấy mà thư chưa giao).
    let _paying = shared.shutdown.job();
    let loot = bosses(shared).take_loot();
    for l in loot {
        announce_loot(shared, &l);
        pay_loot(shared, &l);
    }
}

/// Báo cả server boss lang thang đã bị hạ và bao nhiêu phần quà chia cho bao nhiêu người (chỉ khung chat).
fn announce_loot(shared: &Shared, l: &RoamLoot) {
    let cat = shared.cat();
    let (boss, _, map) = crate::handlers::boss::names(&cat, l.spawn);
    let killed = BossNotice::RoamKilled {
        boss,
        map,
        items: l.shares.iter().filter(|s| s.prize.is_some()).count(),
        players: l.shares.len(),
        min: cat.map_boss(l.spawn).map_or(0, |d| d.loot_min()),
    };
    shared
        .presence
        .announce_chat_only(&crate::text::tr(&killed));
}

/// Lần thử gửi thư quà chia tối đa (mỗi `PAYOUT_RETRY_MS`, chừng 10 phút) khi database lỗi.
const PAY_TRIES: u32 = 120;

/// Gửi thư quà chia (và quà kết liễu) của boss lang thang ngoài khoá boss, mỗi thư một task: database lỗi với một người thì người đó thử
/// lại, người khác không phải chờ; thư đã gửi không gửi lại (khoá thư).
fn pay_loot(shared: &Shared, l: &RoamLoot) {
    let cat = shared.cat();
    let boss = crate::handlers::boss::names(&cat, l.spawn).0;
    let sender = tr(&game_core::mail::MailText::Sender);
    let (title, body) = l.last_hit_texts(&boss);
    let last = l.last_hit_mail(&cat, &sender, &tr(&title), &tr(&body));
    let killer = last.as_ref().map(|(id, _)| *id);
    if let Some((id, m)) = last {
        shared.spawn_job(pay_share(shared.clone(), l.spawn, l.gen, id, m));
    }
    for (rank, share) in l.shares.iter().enumerate() {
        let (title, body) = l.mail_texts(&boss, rank + 1, share);
        match l.mail(&cat, share, &sender, &tr(&title), &tr(&body)) {
            Some(m) => {
                shared.spawn_job(pay_share(shared.clone(), l.spawn, l.gen, share.id, m));
            }
            // Người kết liễu có thư quà kết liễu: không báo "không nhận được phần quà nào".
            None if killer == Some(share.id) => {}
            None => {
                let none = BossNotice::RoamNoItem {
                    boss: boss.clone(),
                    damage: share.damage,
                };
                shared.presence.send_to(
                    &[share.id],
                    s2c::NOTICE,
                    &crate::packets::quests::notice_body(&tr(&none)),
                );
            }
        }
    }
}

async fn pay_share(shared: Shared, spawn: u32, gen: u32, id: i64, m: game_core::mail::NewMail) {
    for n in 1..=PAY_TRIES {
        match shared
            .store
            .send_mail(id, m.clone(), common::time::now_ms())
            .await
        {
            Ok(Some(m)) => {
                crate::handlers::mail::push(&shared, id, &m);
                let text = tr(&BossNotice::MailSent {
                    title: m.title.clone(),
                });
                shared.presence.send_to(
                    &[id],
                    s2c::NOTICE,
                    &crate::packets::quests::notice_body(&text),
                );
                return;
            }
            // Khoá thư đã có: thư này gửi rồi.
            Ok(None) => return,
            Err(e) => {
                if n == 1 || n == PAY_TRIES {
                    tracing::error!(
                        "không gửi được thư quà boss lang thang (spawn {spawn}, lần {gen}) cho {id} (lần thử {n}): {e:?}"
                    );
                }
                tokio::time::sleep(Duration::from_millis(game_core::boss::PAYOUT_RETRY_MS)).await;
            }
        }
    }
}

/// Đồng bộ rồi báo: gói Mobs cho khu có thay đổi, lời báo "BOSS … đang ở …" cho con mới xuất hiện (chỉ khung chat, không
/// lên thanh tin chạy: chủ game chọn 05/12). Admin gọi
/// ngay sau khi đổi cấu hình hay "Ra ngay" để không chờ nhịp kế tiếp; trả các thay đổi.
pub fn refresh(shared: &Shared) -> Vec<Change> {
    let cat = shared.cat();
    let now = common::time::now_ms();
    let (changes, reminders) = {
        let mut b = bosses(shared);
        let changes = b.sync_at(&cat, now, (shared.clock)());
        (changes, b.reminders(now))
    };
    report(shared, &cat, &changes);
    for (spawn, zone) in reminders {
        let (boss, _, map) = crate::handlers::boss::names(&cat, spawn);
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
        // Đại Thú Vương: đồng hồ Tranh Bá báo riêng một câu lúc boss ra (`handlers::clan::war`).
        if cat.clan_war.is_boss(spawn) {
            continue;
        }
        let (boss, _, map) = crate::handlers::boss::names(cat, spawn);
        if cat.map_boss(spawn).is_some_and(|d| d.roam.is_some()) {
            // Boss lang thang có câu riêng, báo từng khu.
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
