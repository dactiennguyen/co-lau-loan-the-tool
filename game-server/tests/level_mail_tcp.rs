//! Thư quà đạt cấp qua TCP (`docs/rules/mail.md#thư-quà-đạt-cấp`): thắng trận lên tới mốc thì Hệ Thống gửi thư
//! "Quà đạt cấp N" (MailNew, MailUnread); mỗi mốc một lần, không gửi bù mốc đã qua từ trước.

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::{Catalog, Start};
use game_core::mail::level::LevelMail;
use game_core::welfare::Gift;
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, read_frame, write_frame};
use game_storage::{MemoryStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

/// Lợn Rừng (mob 1) yếu, không rơi gì; mốc 2 và 10.
fn world() -> Catalog {
    let mut cat = Catalog::sample();
    cat.start = Start {
        map: 2,
        x: 780,
        y: 400,
    };
    let m = cat.mobs.iter_mut().find(|m| m.id == 1).unwrap();
    (m.hp, m.attack) = (20, 0);
    m.drops.clear();
    cat.drop_bands.clear();
    cat.spawns
        .iter_mut()
        .find(|s| s.id == 1)
        .unwrap()
        .respawn_secs = 0;
    cat.welfare = Default::default();
    cat.level_mails = vec![
        LevelMail {
            level: 2,
            gift: Gift {
                xu_khoa: 500,
                items: vec![(4, 1).into()],
            },
        },
        LevelMail {
            level: 10,
            gift: Gift {
                xu_khoa: 900,
                items: vec![],
            },
        },
    ];
    cat
}

/// Thắng một trận Lợn Rừng, gom mọi gói tới khi server trả Pong (thư đi qua hàng đợi của kết nối).
async fn win(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf) -> Vec<Frame> {
    let got = exchange(r, w, c2s::CHALLENGE, &client::challenge(1)).await;
    let board = client::battle_start(find(&got, s2c::BATTLE_START))
        .unwrap()
        .board;
    let mut got = fight_to_the_end(r, w, board).await;
    assert_eq!(
        client::battle_end(find(&got, s2c::BATTLE_END)).unwrap().0,
        1,
        "thắng"
    );
    write_frame(w, c2s::PING, &7u32.to_be_bytes())
        .await
        .unwrap();
    loop {
        let f = read_frame(r).await.unwrap();
        if f.opcode == s2c::PONG {
            return got;
        }
        got.push(f);
    }
}

async fn set(store: &Arc<dyn Store>, user: &str, level: u16, exp: u64) {
    let id = store.character(user).await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(move |p| {
                p.character.level = level;
                p.character.exp = exp;
            }),
        )
        .await
        .unwrap();
}

/// Đăng nhập lại và vào game (nhân vật đã sửa trong kho lúc offline).
async fn relogin(addr: std::net::SocketAddr, user: &str) -> (OwnedReadHalf, OwnedWriteHalf) {
    let (mut r, mut w) = login(addr, user).await;
    enter(&mut r, &mut w).await;
    (r, w)
}

fn titles(got: &[Frame]) -> Vec<String> {
    all(got, s2c::MAIL_NEW)
        .into_iter()
        .map(|b| client::mail_new(b).unwrap().title)
        .collect()
}

#[tokio::test]
async fn level_mail_once_per_milestone() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let cat = world();
    let to_next = cat.exp_to_next(1);
    let addr = start(store.clone(), cat, fixed_day, |s| s).await;

    // Cấp 1 thiếu 1 EXP: thắng là lên cấp 2, thư mốc 2 tới ngay.
    let (mut r, mut w) = new_player(addr, "capthu_a", "CapThuA").await;
    set(&store, "capthu_a", 1, to_next - 1).await;
    drop((r, w));
    (r, w) = relogin(addr, "capthu_a").await;
    let got = win(&mut r, &mut w).await;
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert!(
        (2..10).contains(&info.character.level),
        "lên cấp 2, chưa tới mốc 10"
    );
    assert_eq!(titles(&got), ["Quà đạt cấp 2"]);
    let head = client::mail_new(find(&got, s2c::MAIL_NEW)).unwrap();
    assert!(head.has_gift);
    assert_eq!(
        client::mail_unread(find(&got, s2c::MAIL_UNREAD)),
        Some(true)
    );

    // Thắng tiếp (không qua mốc): không có thư.
    assert!(titles(&win(&mut r, &mut w).await).is_empty());

    // Đã nhận mốc 2: kéo về cấp 1 rồi lên lại cũng không có thư thứ hai.
    drop((r, w));
    set(&store, "capthu_a", 1, to_next - 1).await;
    (r, w) = relogin(addr, "capthu_a").await;
    assert!(titles(&win(&mut r, &mut w).await).is_empty());
    let id = store.character("capthu_a").await.unwrap().unwrap().id;
    let mails = store.mails(id, 50).await.unwrap();
    let level: Vec<_> = mails
        .iter()
        .filter(|m| m.title.starts_with("Quà đạt cấp"))
        .collect();
    assert_eq!(level.len(), 1);
    let m = level[0];
    assert_eq!(m.body, "Chúc mừng bạn đạt cấp 2! Bấm nhận để lấy quà.");
    assert_eq!(m.xu_khoa, 500);
    assert_eq!(
        m.items
            .iter()
            .map(|i| (i.item_id, i.qty, i.locked))
            .collect::<Vec<_>>(),
        [(4, 1, true)]
    );

    // Nhân vật đã quá mốc 2 từ trước (cấp 3 lên 4): không gửi bù.
    let (mut r, mut w) = new_player(addr, "capthu_b", "CapThuB").await;
    set(&store, "capthu_b", 3, 0).await;
    drop((r, w));
    (r, w) = relogin(addr, "capthu_b").await;
    assert!(titles(&win(&mut r, &mut w).await).is_empty());
    let id = store.character("capthu_b").await.unwrap().unwrap().id;
    assert!(store.mails(id, 50).await.unwrap().is_empty());
}
