//! Dọn đồ trên đất hết hạn (`docs/rules/drops.md`).

use game_core::ground::EXPIRED;

use crate::packets::ground::remove_body;
use crate::prelude::*;

/// Món hết hạn mà chưa dọn cũng không nhặt được.
pub const SWEEP_EVERY: Duration = Duration::from_millis(500);

pub(crate) async fn run(shared: Shared) {
    let mut tick = tokio::time::interval(SWEEP_EVERY);
    tick.set_missed_tick_behavior(tokio::time::MissedTickBehavior::Delay);
    loop {
        tick.tick().await;
        for (map, id) in shared.ground.sweep() {
            let body = remove_body(map, id, EXPIRED);
            shared.presence.send_on_map(map, s2c::GROUND_REMOVE, &body);
        }
    }
}
