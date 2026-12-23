//! Từ cấm và Quân nhu tại chỗ qua TCP (docs/rules/clan.md#lọc-từ-cấm, #quân-nhu): tên sứ quân, cáo thị có từ cấm bị từ
//! chối, chat sứ quân thay mỗi ký tự của từ cấm bằng `*`; gói mua Quân nhu chỉ làm được khi đứng cạnh Hậu Cần Trại.

mod common;

use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::clan::{Admission, Clan, Member, Role};
use game_core::data::{Catalog, Start};
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, clan as cc};
use game_storage::{ClanWrite, MemoryStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

type Conn = (OwnedReadHalf, OwnedWriteHalf);

const DAY_MS: u64 = 86_400_000;

/// Bỏ gói vị trí, ra vào của người khác: tới lúc nào tuỳ nhịp gửi của server.
async fn ask(c: &mut Conn, opcode: u16, body: &[u8]) -> Vec<Frame> {
    let mut got = exchange(&mut c.0, &mut c.1, opcode, body).await;
    got.retain(|f| {
        !matches!(
            f.opcode,
            s2c::PLAYER_ENTER
                | s2c::PLAYER_LEAVE
                | s2c::PLAYER_MOVE
                | s2c::PLAYER_UPDATE
                | s2c::PLAYER_LOOK
                | s2c::PLAYER_HP
        )
    });
    got
}

fn notice_of(got: &[Frame]) -> String {
    let n: Vec<String> = all(got, s2c::NOTICE)
        .into_iter()
        .filter_map(client::notice)
        .collect();
    assert!(!n.is_empty(), "không có Notice trong {:?}", opcodes(got));
    n[0].clone()
}

fn chats(got: &[Frame]) -> Vec<(u8, i64, String, String)> {
    all(got, s2c::CHAT)
        .into_iter()
        .filter_map(client::chat_message)
        .collect()
}

fn now_ms() -> u64 {
    std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis() as u64
}

fn member(id: i64, name: &str, role: Role, now: u64) -> Member {
    Member {
        id,
        name: name.into(),
        level: 40,
        role,
        joined_at: now - 10 * DAY_MS,
        merit_week: 0,
        merit_total: 300,
        donated_week: 0,
        prestige_week: 0,
        wins_week: 0,
        activity_week: 0,
        merit_spent: 0,
        bought_week: Default::default(),
        raid_week: 0,
        war_week: 0,
    }
}

fn clan(members: Vec<Member>, now: u64) -> Clan {
    Clan {
        id: 1,
        name: "LongHo".into(),
        flag: 1,
        level: 5,
        level_at: now,
        prestige: 0,
        fund: 0,
        notice: String::new(),
        admission: Admission::Review,
        min_level: 10,
        created_at: now - 30 * DAY_MS,
        disband_at: 0,
        unpaid_weeks: 0,
        week: game_core::arena::ranked::week_of(now),
        wins_week: 0,
        goal_done: false,
        activity_week: 0,
        activity_done: false,
        members,
        applications: Vec::new(),
        logs: Vec::new(),
        chat: Vec::new(),
        tactics: Default::default(),
        raid: Default::default(),
        siege: Default::default(),
    }
}

/// Vào lại game trên server `addr`; bỏ các gói vào game còn lại.
async fn back(addr: std::net::SocketAddr, user: &str) -> Conn {
    let (mut r, mut w) = login(addr, user).await;
    enter(&mut r, &mut w).await;
    let mut c = (r, w);
    ask(&mut c, c2s::CLAN, &cc::cmd(cc::MINE)).await;
    c
}

#[tokio::test]
async fn banned_words_and_supplies_at_the_npc() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let mut cat = Catalog::builtin();
    // Đứng cạnh Vệ Binh Lê Dũng (111) ở M1.
    cat.start = Start {
        map: 1,
        x: 1183,
        y: 704,
    };
    assert!(
        cat.clan_rules.filter.words.iter().any(|w| w == "vcl"),
        "world.toml có từ cấm"
    );
    let first = start(store.clone(), cat.clone(), fixed_day, |s| s).await;
    let users = ["tucam_a", "tucam_b", "tucam_c"];
    let names = ["TuCamA", "TuCamB", "TuCamC"];
    let mut id = Vec::new();
    for (u, n) in users.iter().zip(names) {
        drop(new_player(first, u, n).await);
        id.push(store.character(u).await.unwrap().unwrap().id);
    }
    tokio::time::sleep(Duration::from_millis(100)).await;
    let now = now_ms();
    store
        .clan_commit(ClanWrite {
            save: vec![clan(
                vec![
                    member(id[0], names[0], Role::Leader, now),
                    member(id[1], names[1], Role::Soldier, now),
                ],
                now,
            )],
            now,
            ..ClanWrite::default()
        })
        .await
        .unwrap()
        .unwrap();
    let addr = start(store.clone(), cat, fixed_day, |s| s).await;
    let mut lead = back(addr, users[0]).await;
    let mut soldier = back(addr, users[1]).await;
    let mut lone = back(addr, users[2]).await;

    // Tên sứ quân có từ cấm: từ chối, báo đúng đoạn người chơi gõ (không phân biệt hoa thường).
    let got = ask(&mut lone, c2s::CLAN, &cc::create("Hoi VCL", 1)).await;
    assert_eq!(notice_of(&got), "Tên sứ quân có từ không được dùng: VCL");
    // Cáo thị có từ cấm: từ chối; không có thì lưu như cũ.
    let bad = cc::with_text(cc::NOTICE, "tối nay vcl nhé");
    let got = ask(&mut lead, c2s::CLAN, &bad).await;
    assert_eq!(notice_of(&got), "Cáo thị có từ không được dùng: vcl");
    let good = cc::with_text(cc::NOTICE, "tối nay đánh boss");
    let got = ask(&mut lead, c2s::CLAN, &good).await;
    assert_eq!(notice_of(&got), "Đã cập nhật cáo thị");
    // Chat sứ quân: từ cấm thay bằng * từng ký tự, cả người gửi và người nhận.
    let got = ask(&mut soldier, c2s::CHAT, &client::chat(3, "ôi Vcl thật")).await;
    let line = (3, id[1], names[1].to_string(), "ôi *** thật".to_string());
    assert!(chats(&got).contains(&line), "{:?}", chats(&got));
    let got = ask(&mut lead, c2s::CLAN, &cc::cmd(cc::MINE)).await;
    assert!(chats(&got).contains(&line), "{:?}", chats(&got));

    // Quân nhu: gói mua gửi từ M1 hay từ cổng Doanh Trại không mua được; đứng cạnh Hậu Cần Trại thì được.
    let got = ask(&mut lead, c2s::CLAN, &cc::buy(1, 1)).await;
    assert_eq!(notice_of(&got), "Hãy đến Doanh Trại để gặp Hậu Cần Trại");
    ask(&mut lead, c2s::TALK_NPC, &client::talk(111)).await;
    let got = ask(&mut lead, c2s::NPC_CHOOSE, &client::choose(111, 0)).await;
    assert_eq!(client::map(find(&got, s2c::MAP)).unwrap().id, 26);
    let got = ask(&mut lead, c2s::CLAN, &cc::buy(1, 1)).await;
    assert_eq!(notice_of(&got), "Hãy lại gần Hậu Cần Trại để nói chuyện");
    let bag = store.bag(id[0]).await.unwrap();
    assert!(bag.iter().all(|b| b.item_id != 10_003), "{bag:?}");
    ask(&mut lead, c2s::MOVE, &client::move_to(1576, 544)).await;
    let got = ask(&mut lead, c2s::CLAN, &cc::buy(1, 1)).await;
    assert_eq!(notice_of(&got), "Đã mua 1 Trứng Gà, tiêu 7 quân công");
}
