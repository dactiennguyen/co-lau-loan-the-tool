//! Chợ trời: món quá 24 giờ về hòm thư người bán (`docs/rules/market.md`).

use crate::handlers::mail::push;
use crate::prelude::*;

pub const EXPIRE_EVERY: Duration = Duration::from_secs(30);

pub(crate) async fn run(shared: Shared) {
    let mut every = tokio::time::interval(EXPIRE_EVERY);
    every.set_missed_tick_behavior(tokio::time::MissedTickBehavior::Skip);
    loop {
        every.tick().await;
        expire(&shared, common::time::now_ms()).await;
    }
}

/// Lỗi database thì để lần quét sau. Trả số thư đã gửi.
pub(crate) async fn expire(shared: &Shared, now: u64) -> usize {
    match shared
        .store
        .market_expire(&shared.cat(), now, crate::text::translate())
        .await
    {
        Ok(sent) => {
            for (to, m) in &sent {
                push(shared, *to, m);
            }
            sent.len()
        }
        Err(e) => {
            tracing::error!("không trả được món hết hạn của Chợ trời: {e:?}; thử lại sau");
            0
        }
    }
}
