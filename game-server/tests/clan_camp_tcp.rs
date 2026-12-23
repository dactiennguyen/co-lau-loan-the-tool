//! Doanh Trại và Hậu cần qua TCP (`docs/rules/clan.md#doanh-trại`): vào bằng Vệ Binh, mỗi sứ quân một khu, không đổi khu,
//! người chưa có sứ quân bị chặn; Hậu Cần Trại mở bảng Hậu cần; Binh pháp (quyền, trừ Quân lương, gói 27); Quân nhu (3 ngày,
//! cấp sứ quân, trừ quân công, món khoá vào túi); rời doanh trại về M1. Chạy trên bộ nhớ và PostgreSQL.

mod common;

use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::clan::{Admission, Charge, Clan, Member, Role};
use game_core::data::{Catalog, Start};
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, clan as cc, zones as zc};
use game_storage::{ClanWrite, MemoryStore, PgStore, Store};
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

fn clan_of(got: &[Frame], kind: u8) -> &[u8] {
    all(got, s2c::CLAN)
        .into_iter()
        .rev()
        .find(|p| cc::kind_of(p) == Some(kind))
        .unwrap_or_else(|| panic!("không có Clan loại {kind} trong {:?}", opcodes(got)))
}

fn now_ms() -> u64 {
    std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis() as u64
}

fn catalog() -> Catalog {
    let mut cat = Catalog::builtin();
    // Đứng cạnh Vệ Binh Lê Dũng (111) ở M1.
    cat.start = Start {
        map: 1,
        x: 1183,
        y: 704,
    };
    cat
}

fn member(id: i64, name: &str, role: Role, joined_at: u64, merit: u64) -> Member {
    Member {
        id,
        name: name.into(),
        level: 40,
        role,
        joined_at,
        merit_week: 0,
        merit_total: merit,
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

fn clan(id: u32, name: &str, level: u8, fund: u64, members: Vec<Member>, now: u64) -> Clan {
    Clan {
        id,
        name: name.into(),
        flag: 1,
        level,
        level_at: now,
        prestige: 0,
        fund,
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

/// Vào lại game trên server `addr` (phiên trên server trước đã đóng).
async fn back(addr: std::net::SocketAddr, user: &str) -> Conn {
    let (mut r, mut w) = login(addr, user).await;
    enter(&mut r, &mut w).await;
    let mut c = (r, w);
    // Bỏ các gói vào game còn lại (Config, Mine, ClanTags…).
    ask(&mut c, c2s::CLAN, &cc::cmd(cc::MINE)).await;
    c
}

/// Vệ Binh 111, dòng 0 "Vào doanh trại": NpcClose, Map M26 và khu được chia.
async fn enter_camp(c: &mut Conn) -> u8 {
    ask(c, c2s::TALK_NPC, &client::talk(111)).await;
    let got = ask(c, c2s::NPC_CHOOSE, &client::choose(111, 0)).await;
    assert_eq!(got[0].opcode, s2c::NPC_CLOSE, "{:?}", opcodes(&got));
    let map = client::map(find(&got, s2c::MAP)).unwrap();
    assert_eq!(
        (map.id, map.name.as_str(), map.x, map.y),
        (26, "Doanh Trại", 392, 544)
    );
    let (m, zone, _) = zc::zone(find(&got, s2c::ZONE)).unwrap();
    assert_eq!(m, 26);
    zone
}

async fn flow(store: Arc<dyn Store>, tag: &str, ids: (u32, u32)) {
    let s = store.as_ref();
    // Tạo nhân vật trên một server, ghi hai sứ quân thẳng vào database, rồi mở server mới (nạp sổ lúc khởi động).
    let first = start(store.clone(), catalog(), fixed_day, |s| s).await;
    let names: Vec<String> = ["A", "B", "C", "D"]
        .iter()
        .map(|x| format!("Trai{x}{tag}"))
        .collect();
    let users: Vec<String> = ["a", "b", "c", "d"]
        .iter()
        .map(|x| format!("dt_{x}_{tag}"))
        .collect();
    let mut id = Vec::new();
    for (u, n) in users.iter().zip(&names) {
        drop(new_player(first, u, n).await);
        id.push(s.character(u).await.unwrap().unwrap().id);
    }
    tokio::time::sleep(Duration::from_millis(100)).await;
    let now = now_ms();
    let a = clan(
        ids.0,
        &format!("DoanhA{tag}"),
        5,
        400_000,
        vec![
            member(id[0], &names[0], Role::Leader, now - 10 * DAY_MS, 300),
            member(id[1], &names[1], Role::Soldier, now - DAY_MS, 300),
        ],
        now,
    );
    let b = clan(
        ids.1,
        &format!("DoanhB{tag}"),
        1,
        0,
        vec![member(id[2], &names[2], Role::Leader, now - 10 * DAY_MS, 0)],
        now,
    );
    s.clan_commit(ClanWrite {
        charge: None,
        save: vec![a, b],
        delete: Vec::new(),
        waits: Vec::new(),
        now,
    })
    .await
    .unwrap()
    .unwrap();
    let addr = start(store.clone(), catalog(), fixed_day, |s| s).await;
    let mut lead = back(addr, &users[0]).await;
    let mut soldier = back(addr, &users[1]).await;
    let mut other = back(addr, &users[2]).await;
    let mut lone = back(addr, &users[3]).await;

    // Chưa có sứ quân: không vào được [project đặt].
    ask(&mut lone, c2s::TALK_NPC, &client::talk(111)).await;
    let got = ask(&mut lone, c2s::NPC_CHOOSE, &client::choose(111, 0)).await;
    assert_eq!(notice_of(&got), "Bạn chưa ở sứ quân nào");
    assert!(all(&got, s2c::MAP).is_empty());

    // Mỗi sứ quân một khu; cùng sứ quân cùng khu; không đổi khu được ở doanh trại [Đo code sqai.d].
    let za = enter_camp(&mut lead).await;
    let zb = enter_camp(&mut other).await;
    assert_ne!(za, zb);
    assert_eq!(enter_camp(&mut soldier).await, za);
    let got = ask(&mut lead, c2s::ZONE_SWITCH, &zc::switch(zb)).await;
    assert_eq!(notice_of(&got), "Không thể đổi khu ở nơi này");

    // Hậu Cần Trại: dòng Binh pháp mở bảng Hậu cần ở thẻ 0, Quân nhu ở thẻ 1.
    let got = ask(&mut lead, c2s::MOVE, &client::move_to(1576, 544)).await;
    assert!(all(&got, s2c::NOTICE).is_empty(), "{:?}", opcodes(&got));
    let got = ask(&mut lead, c2s::TALK_NPC, &client::talk(167)).await;
    let (_, name, _, rows) = client::npc_say(find(&got, s2c::NPC_SAY)).unwrap();
    assert_eq!((name.as_str(), rows.len()), ("Hậu Cần Trại", 3));
    let got = ask(&mut lead, c2s::NPC_CHOOSE, &client::choose(167, 0)).await;
    assert_eq!(got[0].opcode, s2c::NPC_CLOSE);
    assert_eq!(clan_of(&got, 104), [104, 0]);
    ask(&mut lead, c2s::TALK_NPC, &client::talk(167)).await;
    let got = ask(&mut lead, c2s::NPC_CHOOSE, &client::choose(167, 1)).await;
    assert_eq!(clan_of(&got, 104), [104, 1]);

    // Binh pháp: 7 mục; Quân sư trở lên mới được nghiên cứu; trừ Quân lương, gói 27 có cấp mới.
    let got = ask(&mut lead, c2s::CLAN, &cc::cmd(cc::TACTICS)).await;
    let (rows, names_t) = cc::tactics(clan_of(&got, cc::TACTICS)).unwrap();
    assert_eq!(rows.len(), 7);
    assert_eq!(names_t[0], "Luyện binh");
    assert_eq!(rows[0], (1, 0, 5, 2, 50_000, false));
    let got = ask(&mut soldier, c2s::CLAN, &cc::research(1)).await;
    assert_eq!(notice_of(&got), "Bạn không có quyền làm việc này");
    let got = ask(&mut lead, c2s::CLAN, &cc::research(1)).await;
    assert_eq!(notice_of(&got), "Đã nghiên cứu Luyện binh cấp 1");
    let (rows, _) = cc::tactics(clan_of(&got, cc::RESEARCH)).unwrap();
    assert_eq!(rows[0], (1, 1, 5, 2, 100_000, true));
    let m = cc::mine(clan_of(&got, cc::MINE)).unwrap();
    assert_eq!(m.fund, 350_000);
    // Uy danh cần sứ quân cấp 10.
    let got = ask(&mut lead, c2s::CLAN, &cc::research(7)).await;
    assert_eq!(notice_of(&got), "Mở ở sứ quân cấp 10");

    // Quân nhu: chưa đủ 3 ngày, mục chưa mở, mua được (trừ quân công, món khoá vào túi).
    let got = ask(&mut soldier, c2s::CLAN, &cc::buy(1, 1)).await;
    assert_eq!(notice_of(&got), "Cần ở sứ quân từ 3 ngày trở lên.");
    let got = ask(&mut lead, c2s::CLAN, &cc::buy(6, 1)).await;
    assert_eq!(notice_of(&got), "Cần sứ quân cấp 8 để mở mục này");
    let got = ask(&mut lead, c2s::CLAN, &cc::cmd(cc::SUPPLIES)).await;
    let (merit, rows, days) = cc::supplies(clan_of(&got, cc::SUPPLIES)).unwrap();
    assert_eq!((merit, rows.len(), days), (300, 7, 3));
    assert_eq!(rows[0], (1, 10_003, 7, 0, 7, 1, true));
    assert_eq!(rows[5], (6, 6, 230, 0, 1, 8, false));
    let got = ask(&mut lead, c2s::CLAN, &cc::buy(1, 1)).await;
    assert_eq!(notice_of(&got), "Đã mua 1 Trứng Gà, tiêu 7 quân công");
    let (merit, rows, _) = cc::supplies(clan_of(&got, cc::BUY)).unwrap();
    assert_eq!((merit, rows[0].3), (293, 1));
    let bag = s.bag(id[0]).await.unwrap();
    assert!(
        bag.iter()
            .any(|b| b.item_id == 10_003 && b.qty == 1 && b.locked),
        "{bag:?}"
    );

    // `clan_commit_grant` trừ tiền như `clan_commit` (không bỏ qua `charge`): không đủ Xu thì không ghi gì; trừ tiền
    // của người khác là lỗi.
    let cat = catalog();
    let grant = || vec![game_core::items::Grant::locked(10_003, 1)];
    let rich = Charge {
        currency: game_core::wallet::Currency::Xu,
        amount: u64::MAX,
    };
    let write = |charge| ClanWrite {
        charge,
        save: Vec::new(),
        delete: Vec::new(),
        waits: Vec::new(),
        now: now_ms(),
    };
    let bag_before = s.bag(id[0]).await.unwrap();
    let r = s
        .clan_commit_grant(&cat, write(Some((id[0], rich))), id[0], grant())
        .await
        .unwrap();
    assert!(r.is_err(), "không đủ Xu: {r:?}");
    assert_eq!(s.bag(id[0]).await.unwrap(), bag_before, "không ghi gì");
    assert!(s
        .clan_commit_grant(&cat, write(Some((id[1], rich))), id[0], grant())
        .await
        .is_err());

    // Rời doanh trại: Lính Gác Doanh đưa về M1 cạnh Vệ Binh.
    ask(&mut lead, c2s::MOVE, &client::move_to(488, 544)).await;
    ask(&mut lead, c2s::TALK_NPC, &client::talk(164)).await;
    let got = ask(&mut lead, c2s::NPC_CHOOSE, &client::choose(164, 0)).await;
    let map = client::map(find(&got, s2c::MAP)).unwrap();
    assert_eq!((map.id, map.x, map.y), (1, 1183, 704));
}

#[tokio::test]
async fn camp_over_tcp() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    flow(store, "m", (1, 2)).await;
}

#[tokio::test]
async fn camp_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let store = Arc::new(PgStore::connect(&url).await.unwrap());
    let pg: Arc<dyn Store> = store.clone();
    let n = (now_ms() % 100_000) as u32;
    let tag = format!("{n}");
    let ids = (900_000 + 2 * n, 900_001 + 2 * n);
    flow(pg, &tag, ids).await;
    sqlx::query("DELETE FROM clans WHERE id = ANY($1)")
        .bind(vec![ids.0 as i32, ids.1 as i32])
        .execute(store.pool())
        .await
        .unwrap();
    let users: Vec<String> = ["a", "b", "c", "d"]
        .iter()
        .map(|x| format!("dt_{x}_{tag}"))
        .collect();
    sqlx::query("DELETE FROM accounts WHERE username = ANY($1)")
        .bind(&users)
        .execute(store.pool())
        .await
        .unwrap();
}
