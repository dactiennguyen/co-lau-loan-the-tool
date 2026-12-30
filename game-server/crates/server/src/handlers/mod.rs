//! Xử lý gói của client theo tính năng; `router` chọn module theo opcode.

pub(crate) mod arena;
pub(crate) mod auth;
pub(crate) mod auto;
pub(crate) mod boss;
pub(crate) mod chat;
pub(crate) mod clan;
pub(crate) mod craft;
pub(crate) mod daily;
pub(crate) mod device;
pub(crate) mod donate;
pub(crate) mod effects;
pub(crate) mod elder;
pub(crate) mod fight;
pub(crate) mod friends;
pub(crate) mod gear;
pub(crate) mod giftcode;
pub(crate) mod gold_bar;
pub(crate) mod ground;
pub(crate) mod items;
pub(crate) mod lucky;
pub(crate) mod mail;
pub(crate) mod mailsend;
pub(crate) mod market;
pub(crate) mod open;
pub(crate) mod package_guard;
pub(crate) mod pin_lock;
pub(crate) mod profile;
pub(crate) mod ranking;
pub(crate) mod referral;
pub(crate) mod remember;
pub(crate) mod security;
pub(crate) mod smith;
pub(crate) mod snow;
pub(crate) mod social;
pub(crate) mod spend;
pub(crate) mod stash;
pub(crate) mod titles;
pub(crate) mod topup;
pub(crate) mod trials;
pub(crate) mod verify;
pub(crate) mod welfare;
pub(crate) mod world;
pub(crate) mod zones;

use game_core::rng::Rng;

use crate::session::{Conn, Shared};

/// Ghi một dòng Lịch sử đập, mở cho nhân vật đang chơi (chỉ gọi khi việc đã làm xong).
pub(crate) fn log_action(shared: &Shared, conn: &Conn, a: game_core::history::Action) {
    if let Some(id) = conn.character_id {
        shared.history.action(id, (shared.clock)(), a);
    }
}

/// Số ngẫu nhiên của kết nối (Pháp sư, đập trứng, chỉ số đồ mua); có seed (test) thì `Rng::new(seed ^ mã kết nối)`
/// để test đoán trước được.
pub(crate) fn conn_rng<'a>(shared: &Shared, conn: &'a mut Conn) -> &'a mut Rng {
    let (seed, id) = (shared.seed, conn.id);
    conn.rng.get_or_insert_with(|| match seed {
        Some(s) => Rng::new(s ^ id),
        None => Rng::from_os(),
    })
}
