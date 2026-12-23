//! Tiễu phỉ qua TCP (`docs/rules/clan.md#tiễu-phỉ`): một lượt đủ từ khởi binh tới khi về Doanh Trại. Quân sĩ không khởi
//! binh được; Chủ soái khởi binh ở Quân Sư Trại (Notice, Activity có lượt, Raid cho cả sứ quân, dòng kênh); lệnh 25 bị từ
//! chối; vào ải ở Tiên Phong Trại; trận trong ải (quái mang cấp người đánh, tính trận lúc thách đấu và ghi database ngay,
//! đủ số trận thì chặn); phá ải chung cả sứ quân, ghi ngay; hạ Thủ lĩnh thì lượt xong: nhật ký, quân công, thư "Thưởng Tiễu
//! phỉ" đúng một lần, Notice cho người ở ải, về M26 sau `return_secs`. Lượt hai: người bị trục xuất ở ải về M1; chưa hết
//! `return_secs` thì chưa khởi binh lại; hết giờ (đồng hồ của server chạy tới), hết lượt tuần; vào lại game ở ải khi không
//! còn lượt thì về Doanh Trại. Chạy trên bộ nhớ và PostgreSQL.
//!
//! Phỉ tướng (`docs/rules/clan.md#phỉ-tướng`): thẻ có Uy danh; khởi binh ở dòng "Phỉ tướng" của Quân Sư Trại (lượt có
//! Hiệu triệu cấp 5); trong lượt chỉ đánh được Phỉ Tướng; khí lực chung; hạ được thì nhật ký, quân công có Hiệu triệu,
//! thư "Thưởng Phỉ tướng", không tính mục tiêu tuần 3; về Doanh Trại sau `return_secs`.

mod common;

use std::sync::atomic::{AtomicU64, Ordering};
use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::clan::{Admission, Clan, Member, Role};
use game_core::data::{Catalog, Start};
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, clan as cc};
use game_storage::{ClanWrite, MemoryStore, PgStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

type Conn = (OwnedReadHalf, OwnedWriteHalf);

const DAY_MS: u64 = 86_400_000;
const MINUTE_MS: u64 = 60_000;
/// Spawn Sơn Tặc và Thủ lĩnh ở M27 (world.toml).
const BANDIT: u32 = 49_003;
const CHIEF: u32 = 49_004;
/// Spawn Phỉ Tướng ở M27 (world.toml).
const WARLORD: u32 = 49_005;

/// Đồng hồ của server mỗi test (cộng thêm để cho lượt hết giờ).
static SHIFT_MEM: AtomicU64 = AtomicU64::new(0);
static SHIFT_PG: AtomicU64 = AtomicU64::new(0);

/// Giờ thật, trừ khi đang trong 3 giờ cuối tuần (từ 21:00 Chủ nhật giờ Việt Nam): khi đó lùi 4 giờ, để đồng hồ test (cộng
/// thêm tới 61 phút) không sang thứ Hai mà làm mới lượt Tiễu phỉ tuần giữa chừng.
fn now_ms() -> u64 {
    const HOUR: u64 = 60 * MINUTE_MS;
    const DAY: u64 = 24 * HOUR;
    let t = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis() as u64;
    let vn = t + 7 * HOUR;
    // 01/01/1970 là thứ Năm: (ngày + 3) % 7 cho 0 = thứ Hai … 6 = Chủ nhật.
    let sunday = (vn / DAY + 3) % 7 == 6;
    if sunday && vn % DAY >= 21 * HOUR {
        t - 4 * HOUR
    } else {
        t
    }
}

fn clock_mem() -> u64 {
    now_ms() + SHIFT_MEM.load(Ordering::SeqCst)
}

fn clock_pg() -> u64 {
    now_ms() + SHIFT_PG.load(Ordering::SeqCst)
}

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

/// Đọc tới khi có gói `opcode` thoả `ok` (gói server tự gửi: hết giờ, về trại), tối đa 8 giây.
async fn wait_for(c: &mut Conn, opcode: u16, ok: impl Fn(&[u8]) -> bool) -> Vec<Frame> {
    let mut got = Vec::new();
    let done = tokio::time::timeout(Duration::from_secs(8), async {
        loop {
            let f = client::read_frame(&mut c.0).await.unwrap();
            let hit = f.opcode == opcode && ok(&f.payload);
            got.push(f);
            if hit {
                return;
            }
        }
    })
    .await;
    assert!(
        done.is_ok(),
        "không đợi được gói {opcode}: {:?}",
        opcodes(&got)
    );
    got
}

/// Gói server tự gửi tới giờ (PING rồi đọc tới PONG).
async fn drain(c: &mut Conn) -> Vec<Frame> {
    client::write_frame(&mut c.1, c2s::PING, &7u32.to_be_bytes())
        .await
        .unwrap();
    let mut got = Vec::new();
    loop {
        let f = client::read_frame(&mut c.0).await.unwrap();
        if f.opcode == s2c::PONG {
            return got;
        }
        got.push(f);
    }
}

fn notices(got: &[Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .into_iter()
        .filter_map(client::notice)
        .collect()
}

fn notice_of(got: &[Frame]) -> String {
    let n = notices(got);
    assert!(!n.is_empty(), "không có Notice trong {:?}", opcodes(got));
    n[0].clone()
}

/// Dòng hệ thống của kênh sứ quân (kênh 3, người gửi 0).
fn says(got: &[Frame]) -> Vec<String> {
    all(got, s2c::CHAT)
        .into_iter()
        .filter_map(client::chat_message)
        .filter(|(ch, from, _, _)| *ch == 3 && *from == 0)
        .map(|(_, _, _, text)| text)
        .collect()
}

fn clan_of(got: &[Frame], kind: u8) -> &[u8] {
    all(got, s2c::CLAN)
        .into_iter()
        .rev()
        .find(|p| cc::kind_of(p) == Some(kind))
        .unwrap_or_else(|| panic!("không có Clan loại {kind} trong {:?}", opcodes(got)))
}

/// Raid (loại 103) cuối cùng trong `got`.
fn raid_of(got: &[Frame]) -> Option<cc::Raid> {
    cc::raid(clan_of(got, 103)).unwrap()
}

fn catalog() -> Catalog {
    let mut cat = Catalog::builtin();
    // Đứng cạnh Vệ Binh Lê Dũng (111) ở M1.
    cat.start = Start {
        map: 1,
        x: 1183,
        y: 704,
    };
    // Ải nhỏ cho test: 2 con, 1 con, rồi Thủ lĩnh; 3 trận mỗi người; về trại sau 1 giây, kiểm mỗi giây.
    let r = &mut cat.clan_raid;
    r.stages = vec![2, 1];
    r.battles = 3;
    r.return_secs = 1;
    r.check_secs = 1;
    // Quái ải yếu, không kỹ năng: nhân vật cấp 1 không đồ cũng thắng chắc.
    // Phỉ tướng nhỏ: 2 khí lực, 3 trận mỗi người.
    r.warlord_hits = 2;
    r.warlord_battles = 3;
    for id in [BANDIT, CHIEF, WARLORD] {
        let m = cat.mobs.iter_mut().find(|m| m.id == id).unwrap();
        (m.hp, m.attack, m.defense) = (200, 1, 0);
        m.skills = Some(Vec::new());
    }
    cat
}

fn member(id: i64, name: &str, role: Role, joined_at: u64) -> Member {
    Member {
        id,
        name: name.into(),
        level: 1,
        role,
        joined_at,
        merit_week: 0,
        merit_total: 0,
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

fn clan(id: u32, name: &str, members: Vec<Member>, now: u64) -> Clan {
    Clan {
        id,
        name: name.into(),
        flag: 1,
        level: 5,
        level_at: now,
        prestige: 0,
        fund: 0,
        notice: String::new(),
        admission: Admission::Review,
        min_level: 1,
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

/// Vào lại game trên server `addr`, bỏ các gói vào game còn lại.
async fn back(addr: std::net::SocketAddr, user: &str) -> (Conn, client::Info) {
    let (mut r, mut w) = login(addr, user).await;
    let info = enter(&mut r, &mut w).await;
    let mut c = (r, w);
    ask(&mut c, c2s::CLAN, &cc::cmd(cc::MINE)).await;
    (c, info)
}

/// Vệ Binh 111, dòng 0 "Vào doanh trại".
async fn enter_camp(c: &mut Conn) {
    ask(c, c2s::TALK_NPC, &client::talk(111)).await;
    let got = ask(c, c2s::NPC_CHOOSE, &client::choose(111, 0)).await;
    let map = client::map(find(&got, s2c::MAP)).unwrap();
    assert_eq!((map.id, map.x, map.y), (26, 392, 544));
}

/// Tới cạnh NPC `npc` (đứng ở `x`, hàng chân 544 của M26) và chọn dòng `row`.
async fn npc_row(c: &mut Conn, npc: u32, x: u16, row: u8) -> Vec<Frame> {
    let got = ask(c, c2s::MOVE, &client::move_to(x + 8, 544)).await;
    assert!(notices(&got).is_empty(), "{:?}", notices(&got));
    ask(c, c2s::TALK_NPC, &client::talk(npc)).await;
    ask(c, c2s::NPC_CHOOSE, &client::choose(npc, row)).await
}

async fn start_raid(c: &mut Conn) -> Vec<Frame> {
    npc_row(c, 165, 800, 0).await
}

/// Tiên Phong Trại, "Vào ải": Map M27 ở chỗ vào, Raid có lượt.
async fn enter_raid(c: &mut Conn) -> Vec<Frame> {
    let got = npc_row(c, 166, 1248, 0).await;
    assert_eq!(got[0].opcode, s2c::NPC_CLOSE, "{:?}", opcodes(&got));
    let map = client::map(find(&got, s2c::MAP)).unwrap();
    assert_eq!(
        (map.id, map.name.as_str(), map.x, map.y),
        (27, "Sơn Trại", 104, 672)
    );
    assert!(raid_of(&got).is_some());
    got
}

/// Thách đấu `spawn` và đánh tới hết: (BattleStart, gói tới hết trận và tới khi trận thắng đã vào sổ sứ quân).
async fn fight(c: &mut Conn, spawn: u32) -> (client::BattleStart, Vec<Frame>) {
    let got = ask(c, c2s::CHALLENGE, &client::challenge(spawn)).await;
    let start = client::battle_start(find(&got, s2c::BATTLE_START)).unwrap();
    let mut end = fight_to_the_end(&mut c.0, &mut c.1, start.board.clone()).await;
    let first = got;
    end.splice(0..0, first);
    let result = client::battle_end(find(&end, s2c::BATTLE_END)).unwrap();
    assert_eq!(result.0, 1, "phải thắng");
    // Trận thắng vào sổ sau gói kết quả trận (hàng việc): chờ nó xong, lấy cả Raid và dòng kênh nó gửi.
    end.extend(clan_settled(&mut c.0, &mut c.1).await);
    (start, end)
}

/// Lượt Tiễu phỉ đang có của sứ quân `id` như đã ghi trong database.
async fn saved_raid(s: &dyn Store, id: u32) -> game_core::clan::Raid {
    let (clans, _) = s.clan_load(now_ms()).await.unwrap();
    let c = clans.into_iter().find(|c| c.id == id).unwrap();
    c.raid.current.unwrap()
}

async fn flow(
    store: Arc<dyn Store>,
    tag: &str,
    id: u32,
    shift: &'static AtomicU64,
    clock: fn() -> u64,
) {
    let s = store.as_ref();
    shift.store(0, Ordering::SeqCst);
    let first = start(store.clone(), catalog(), fixed_day, |s| s.with_clock(clock)).await;
    let users: Vec<String> = ["a", "b", "c"]
        .iter()
        .map(|x| format!("tp_{x}_{tag}"))
        .collect();
    let names: Vec<String> = ["A", "B", "C"]
        .iter()
        .map(|x| format!("Phi{x}{tag}"))
        .collect();
    let mut ids = Vec::new();
    for (u, n) in users.iter().zip(&names) {
        drop(new_player(first, u, n).await);
        ids.push(s.character(u).await.unwrap().unwrap().id);
    }
    tokio::time::sleep(Duration::from_millis(100)).await;
    let now = clock();
    let c = clan(
        id,
        &format!("Phi{tag}"),
        vec![
            member(ids[0], &names[0], Role::Leader, now - 10 * DAY_MS),
            member(ids[1], &names[1], Role::Soldier, now - DAY_MS),
            member(ids[2], &names[2], Role::Soldier, now - DAY_MS),
        ],
        now,
    );
    s.clan_commit(ClanWrite {
        charge: None,
        save: vec![c],
        delete: Vec::new(),
        waits: Vec::new(),
        now,
    })
    .await
    .unwrap()
    .unwrap();
    let addr = start(store.clone(), catalog(), fixed_day, |s| s.with_clock(clock)).await;
    let (mut lead, _) = back(addr, &users[0]).await;
    let (mut soldier, _) = back(addr, &users[1]).await;
    enter_camp(&mut lead).await;
    enter_camp(&mut soldier).await;

    // Quân sĩ không khởi binh được; chưa có lượt thì không vào ải.
    let got = start_raid(&mut soldier).await;
    assert_eq!(notice_of(&got), "Thống lĩnh trở lên mới được khởi binh");
    let got = npc_row(&mut soldier, 166, 1248, 0).await;
    assert_eq!(notice_of(&got), "Chưa có lượt nào đang diễn ra");
    assert!(all(&got, s2c::MAP).is_empty());

    // Khởi binh: không hỏi lại; Notice, Activity (lượt còn 1 / 2, Phỉ tướng 1 / 1 ở sứ quân cấp 5, có lượt), Raid.
    let got = start_raid(&mut lead).await;
    assert_eq!(got[0].opcode, s2c::NPC_CLOSE, "{:?}", opcodes(&got));
    assert_eq!(
        notice_of(&got),
        "Khởi binh Tiễu phỉ thành công, vào doanh trại gặp Tiên Phong Trại để xuất trận"
    );
    let (goals, turns, raid) = cc::activity_full(clan_of(&got, cc::ACTIVITY)).unwrap();
    assert_eq!(goals.len(), 3);
    assert_eq!(goals[2], (3, 0, 1, 0));
    assert_eq!(turns, [1, 2, 1, 1]);
    let raid = raid.unwrap();
    let ends = raid.4;
    assert_eq!(raid, (0, 1, 2, 2, ends, 0, 3, 2, names[0].clone()));
    assert!(
        ends.abs_diff(clock() + 60 * MINUTE_MS) < 5_000,
        "hết lượt sau 1 giờ"
    );
    assert_eq!(raid_of(&got).unwrap(), raid);
    assert_eq!(
        says(&got),
        [format!(
            "{} khởi binh Tiễu phỉ, bọn phỉ chiếm 2 ải và sào huyệt",
            names[0]
        )]
    );
    // Người khác của sứ quân: Raid, Activity có lượt, "X khởi binh…", dòng kênh.
    let got = drain(&mut soldier).await;
    assert_eq!(raid_of(&got).unwrap().0, 0);
    let (_, turns, r) = cc::activity_full(clan_of(&got, cc::ACTIVITY)).unwrap();
    assert_eq!((turns, r.map(|r| r.0)), ([1, 2, 1, 1], Some(0)));
    assert_eq!(
        notice_of(&got),
        format!(
            "{} khởi binh Tiễu phỉ, vào doanh trại gặp Tiên Phong Trại để xuất trận",
            names[0]
        )
    );
    let got = ask(&mut lead, c2s::TALK_NPC, &client::talk(165)).await;
    assert!(!got.is_empty());
    let got = ask(&mut lead, c2s::NPC_CHOOSE, &client::choose(165, 0)).await;
    assert_eq!(notice_of(&got), "Sứ quân đang có lượt đánh phỉ");
    // Lệnh 25 của game gốc: chỉ vào ải qua NPC [Đo gói DP1].
    let got = ask(&mut lead, c2s::CLAN, &cc::cmd(cc::RAID_ENTER)).await;
    assert_eq!(notice_of(&got), "Hãy vào ải qua doanh trại.");

    // Vào ải, mỗi sứ quân một khu như Doanh Trại.
    enter_raid(&mut lead).await;
    enter_raid(&mut soldier).await;
    drain(&mut lead).await;

    // Thủ lĩnh chưa đánh được ở ải 1.
    let got = ask(&mut lead, c2s::CHALLENGE, &client::challenge(CHIEF)).await;
    assert_eq!(notice_of(&got), "Quái này không ở ải đang đánh");
    assert!(all(&got, s2c::BATTLE_START).is_empty());

    // Ba trận của Chủ soái: quái mang cấp người đánh, không rơi đồ; phá ải 1 rồi ải 2 (vào sào huyệt).
    let level = 1;
    let (b, got) = fight(&mut lead, BANDIT).await;
    assert_eq!((b.name.as_str(), b.level), ("Sơn Tặc", level));
    assert!(all(&got, s2c::GROUND_ADD).is_empty());
    let r = raid_of(&got).unwrap();
    assert_eq!((r.1, r.2, r.5), (1, 1, 1), "ải 1 còn 1 con, đã đánh 1");
    // Trận đã đánh được ghi ngay lúc thách đấu (server sập cũng không được đánh lại).
    assert_eq!(saved_raid(s, id).await.fights.get(&ids[0]), Some(&1));
    let (_, got) = fight(&mut lead, BANDIT).await;
    assert_eq!(says(&got), ["Đã phá ải 1"]);
    let r = raid_of(&got).unwrap();
    assert_eq!((r.1, r.2, r.3, r.5), (2, 1, 1, 2));
    // Phá ải cũng ghi ngay.
    let saved = saved_raid(s, id).await;
    assert_eq!(
        (saved.stage, saved.broken, saved.fights.get(&ids[0])),
        (2, 1, Some(&2))
    );
    let (_, got) = fight(&mut lead, BANDIT).await;
    assert_eq!(says(&got), ["Đã phá ải 2, tiến vào sào huyệt"]);
    let got = ask(&mut lead, c2s::CHALLENGE, &client::challenge(CHIEF)).await;
    assert_eq!(notice_of(&got), "Bạn đã đánh đủ 3 trận trong lượt này");
    // Ải chung: Quân sĩ thấy ải đổi theo trận của người khác.
    let got = drain(&mut soldier).await;
    let r = raid_of(&got).unwrap();
    assert_eq!((r.1, r.2, r.5), (3, 1, 0));
    let got = ask(&mut soldier, c2s::CHALLENGE, &client::challenge(BANDIT)).await;
    assert_eq!(notice_of(&got), "Quái này không ở ải đang đánh");

    // Quân sĩ hạ Thủ lĩnh: lượt xong.
    let (b, got) = fight(&mut soldier, CHIEF).await;
    assert_eq!(b.name, "Thủ Lĩnh Phỉ");
    assert_eq!(
        says(&got),
        [
            "Đã hạ Thủ lĩnh phỉ, Tiễu phỉ toàn thắng",
            "Tiễu phỉ kết thúc: phá 2 ải, hạ Thủ lĩnh phỉ",
            "Đạt mục tiêu tuần: Phá hết một lượt Tiễu phỉ",
        ]
    );
    assert_eq!(raid_of(&got), None);
    assert!(
        notices(&got)
            .contains(&"Lượt đánh phỉ đã kết thúc, sau 1 giây sẽ về doanh trại".to_string()),
        "{:?}",
        notices(&got)
    );
    // Thư thưởng gửi ở việc riêng, sau khi trận thắng đã vào sổ: MailNew tới ngay sau đó, có thể sau các gói của `fight`.
    if all(&got, s2c::MAIL_NEW).is_empty() {
        wait_for(&mut soldier, s2c::MAIL_NEW, |_| true).await;
    }

    // Nhật ký, quân công, mục tiêu tuần 3.
    let got = ask(&mut lead, c2s::CLAN, &cc::cmd(cc::LOGS)).await;
    let logs = cc::logs(clan_of(&got, cc::LOGS)).unwrap();
    assert!(
        logs.iter().any(|l| l
            .contains("Tiễu phỉ: phá 2 ải, hạ Thủ lĩnh, Thanh thế +900, quân lương +10.000 Xu")),
        "{logs:?}"
    );
    let got = ask(&mut lead, c2s::CLAN, &cc::cmd(cc::MINE)).await;
    let m = cc::mine(clan_of(&got, cc::MINE)).unwrap();
    assert_eq!(m.merit_week, 5, "quân công cuối lượt");
    assert_eq!(m.fund, 10_000);
    let got = ask(&mut lead, c2s::CLAN, &cc::cmd(cc::ACTIVITY)).await;
    let (goals, turns, raid) = cc::activity_full(clan_of(&got, cc::ACTIVITY)).unwrap();
    assert_eq!(goals[2], (3, 1, 1, 1));
    assert_eq!(turns[..2], [1, 2]);
    assert_eq!(raid, None);
    // Thư "Thưởng Tiễu phỉ" của Hệ Thống: 1 Trứng Gà khoá cho mỗi người đã đánh.
    // Thư gửi một lần dù việc nền kiểm lại mỗi giây (mã thư theo lượt và người); người không đánh không có thư.
    tokio::time::sleep(Duration::from_millis(2_500)).await;
    for &who in &ids[..2] {
        let mails = s.mails(who, 10).await.unwrap();
        let paid: Vec<_> = mails
            .iter()
            .filter(|m| m.title == "Thưởng Tiễu phỉ")
            .collect();
        assert_eq!(paid.len(), 1, "{mails:?}");
        let m = paid[0];
        assert_eq!(m.sender, "Hệ Thống");
        assert_eq!(
            m.body,
            format!("Sứ quân Phi{tag} phá 2 ải. Phần thưởng của bạn kèm theo thư, quân công +5")
        );
        assert_eq!(m.items.len(), 1);
        assert_eq!(
            (m.items[0].item_id, m.items[0].qty, m.items[0].locked),
            (10_003, 1, true)
        );
    }

    // Sau `return_secs`: cả hai về Doanh Trại.
    for c in [&mut lead, &mut soldier] {
        let got = wait_for(c, s2c::MAP, |p| client::map(p).is_some_and(|m| m.id == 26)).await;
        let map = client::map(&got.last().unwrap().payload).unwrap();
        assert_eq!((map.x, map.y), (392, 544));
        drain(c).await;
    }

    let mails = s.mails(ids[2], 10).await.unwrap();
    assert!(mails.iter().all(|m| m.title != "Thưởng Tiễu phỉ"));

    // Lượt hai: Quân sĩ vào ải rồi thoát; đồng hồ chạy tới hết giờ: phá 0 ải, không quân công.
    start_raid(&mut lead).await;
    drain(&mut soldier).await;
    // Người bị trục xuất khi đang ở ải về chỗ ra của Doanh Trại (M1 cạnh Vệ Binh), không ở lại khu của sứ quân.
    let (mut third, _) = back(addr, &users[2]).await;
    enter_camp(&mut third).await;
    enter_raid(&mut third).await;
    let got = ask(&mut lead, c2s::CLAN, &cc::with_character(cc::KICK, ids[2])).await;
    assert_eq!(notice_of(&got), format!("Đã trục xuất {}", names[2]));
    let got = wait_for(&mut third, s2c::MAP, |_| true).await;
    let map = client::map(&got.last().unwrap().payload).unwrap();
    assert_eq!((map.id, map.x, map.y), (1, 1183, 704));
    drop(third);
    enter_raid(&mut soldier).await;
    drop(soldier);
    tokio::time::sleep(Duration::from_millis(300)).await;
    shift.store(61 * MINUTE_MS, Ordering::SeqCst);
    let got = wait_for(&mut lead, s2c::CLAN, |p| {
        cc::raid(p).is_some_and(|r| r.is_none())
    })
    .await;
    let got = [got, drain(&mut lead).await].concat();
    assert_eq!(says(&got), ["Tiễu phỉ kết thúc: phá 0 ải"]);
    assert!(all(&got, s2c::MAIL_NEW).is_empty());
    // Lượt cũ còn chờ đưa người về (`return_secs`): chưa khởi binh lượt mới được, trận của lượt cũ không lẫn sang.
    let got = start_raid(&mut lead).await;
    assert_eq!(notice_of(&got), "Sứ quân đang có lượt đánh phỉ");
    tokio::time::sleep(Duration::from_millis(2_500)).await;
    // Hết lượt tuần.
    let got = start_raid(&mut lead).await;
    assert_eq!(notice_of(&got), "Sứ quân đã hết lượt Tiễu phỉ tuần này");
    let got = ask(&mut lead, c2s::CLAN, &cc::cmd(cc::ACTIVITY)).await;
    let (_, turns, _) = cc::activity_full(clan_of(&got, cc::ACTIVITY)).unwrap();
    assert_eq!(turns[..2], [0, 2]);
    // Vào lại game ở ải khi không còn lượt: về chỗ vào Doanh Trại [project đặt].
    let (_, info) = back(addr, &users[1]).await;
    // y ở mép trên bản đồ như mọi lần vào game (client rơi xuống mặt đứng, `session::enter`).
    let c = &info.character;
    assert_eq!((c.map, c.x), (26, 392));
}

/// Phỉ tướng: sứ quân cấp 5 có Hiệu triệu cấp 5 (+50% quân công, +1 lượt) và Uy danh.
async fn warlord_flow(store: Arc<dyn Store>, tag: &str, id: u32, clock: fn() -> u64) {
    let s = store.as_ref();
    let first = start(store.clone(), catalog(), fixed_day, |s| s.with_clock(clock)).await;
    let users: Vec<String> = ["a", "b"].iter().map(|x| format!("pt_{x}_{tag}")).collect();
    let names: Vec<String> = ["A", "B"]
        .iter()
        .map(|x| format!("Tuong{x}{tag}"))
        .collect();
    let mut ids = Vec::new();
    for (u, n) in users.iter().zip(&names) {
        drop(new_player(first, u, n).await);
        ids.push(s.character(u).await.unwrap().unwrap().id);
    }
    tokio::time::sleep(Duration::from_millis(100)).await;
    let now = clock();
    let mut c = clan(
        id,
        &format!("Tuong{tag}"),
        vec![
            member(ids[0], &names[0], Role::Leader, now - 10 * DAY_MS),
            member(ids[1], &names[1], Role::Soldier, now - DAY_MS),
        ],
        now,
    );
    // Hiệu triệu (5) cấp 5, Uy danh (7) cấp 1.
    c.tactics = [(5, 5), (7, 1)].into_iter().collect();
    s.clan_commit(ClanWrite {
        charge: None,
        save: vec![c],
        delete: Vec::new(),
        waits: Vec::new(),
        now,
    })
    .await
    .unwrap()
    .unwrap();
    let addr = start(store.clone(), catalog(), fixed_day, |s| s.with_clock(clock)).await;
    let (mut lead, _) = back(addr, &users[0]).await;
    let (mut soldier, _) = back(addr, &users[1]).await;

    // Thẻ sứ quân có Uy danh: danh = 1 (giao thức 12).
    ask(&mut lead, c2s::TALK_NPC, &client::talk(111)).await;
    let got = ask(&mut lead, c2s::NPC_CHOOSE, &client::choose(111, 0)).await;
    let tags: Vec<cc::TagRow> = all(&got, s2c::CLAN_TAGS)
        .into_iter()
        .flat_map(|p| cc::tags(p).unwrap())
        .collect();
    let mine = tags.iter().find(|t| t.0 == ids[0]).expect("thẻ của mình");
    assert_eq!((mine.1, mine.4, mine.5), (id, Role::Leader.id(), 1));
    enter_camp(&mut soldier).await;

    // Quân sĩ không khởi binh được.
    let got = npc_row(&mut soldier, 165, 800, 1).await;
    assert_eq!(notice_of(&got), "Thống lĩnh trở lên mới được khởi binh");

    // Khởi binh: Notice, Activity (Tiễu phỉ 2 / 2, Phỉ tướng còn 1 / 2), Raid loại 1 (khí lực 2 / 2, 0 ải, 3 trận).
    let got = npc_row(&mut lead, 165, 800, 1).await;
    assert_eq!(got[0].opcode, s2c::NPC_CLOSE, "{:?}", opcodes(&got));
    assert_eq!(
        notice_of(&got),
        "Khởi binh Phỉ tướng thành công, vào doanh trại gặp Tiên Phong Trại để xuất trận"
    );
    let (_, turns, raid) = cc::activity_full(clan_of(&got, cc::ACTIVITY)).unwrap();
    assert_eq!(turns, [2, 2, 1, 2]);
    let raid = raid.unwrap();
    let ends = raid.4;
    assert_eq!(raid, (1, 1, 2, 2, ends, 0, 3, 0, names[0].clone()));
    assert!(
        ends.abs_diff(clock() + 30 * MINUTE_MS) < 5_000,
        "hết lượt sau 30 phút"
    );
    assert_eq!(
        says(&got),
        [format!(
            "{} khởi binh đánh Phỉ tướng, cả sứ quân cùng xuất trận",
            names[0]
        )]
    );
    let got = drain(&mut soldier).await;
    assert_eq!(raid_of(&got).unwrap().0, 1);
    assert_eq!(
        notice_of(&got),
        format!(
            "{} khởi binh đánh Phỉ tướng, vào doanh trại gặp Tiên Phong Trại để xuất trận",
            names[0]
        )
    );
    // Chung chỗ lượt với Tiễu phỉ.
    let got = npc_row(&mut lead, 165, 800, 0).await;
    assert_eq!(notice_of(&got), "Sứ quân đang có lượt đánh phỉ");

    enter_raid(&mut lead).await;
    enter_raid(&mut soldier).await;
    drain(&mut lead).await;

    // Trong lượt Phỉ tướng chỉ đánh Phỉ Tướng.
    let got = ask(&mut lead, c2s::CHALLENGE, &client::challenge(BANDIT)).await;
    assert_eq!(notice_of(&got), "Quái này không ở ải đang đánh");
    assert!(all(&got, s2c::BATTLE_START).is_empty());

    // Mỗi trận thắng trừ một khí lực chung; người thứ hai hạ Phỉ tướng.
    let (b, got) = fight(&mut lead, WARLORD).await;
    assert_eq!((b.name.as_str(), b.level), ("Phỉ Tướng", 1));
    let r = raid_of(&got).unwrap();
    assert_eq!((r.0, r.2, r.3, r.5), (1, 1, 2, 1));
    drain(&mut soldier).await;
    let (_, got) = fight(&mut soldier, WARLORD).await;
    assert_eq!(
        says(&got),
        [
            "Đã hạ Phỉ tướng",
            "Đánh Phỉ tướng kết thúc: đã hạ Phỉ tướng"
        ]
    );
    assert_eq!(raid_of(&got), None);

    // Nhật ký, quân lương, quân công 10 + 50%; mục tiêu tuần 3 không đổi.
    let got = ask(&mut lead, c2s::CLAN, &cc::cmd(cc::LOGS)).await;
    let logs = cc::logs(clan_of(&got, cc::LOGS)).unwrap();
    assert!(
        logs.iter()
            .any(|l| l.contains("Phỉ tướng: đã hạ, Thanh thế +800, quân lương +8.000 Xu")),
        "{logs:?}"
    );
    let got = ask(&mut lead, c2s::CLAN, &cc::cmd(cc::MINE)).await;
    let m = cc::mine(clan_of(&got, cc::MINE)).unwrap();
    assert_eq!((m.merit_week, m.fund), (15, 8_000));
    let got = ask(&mut lead, c2s::CLAN, &cc::cmd(cc::ACTIVITY)).await;
    let (goals, turns, raid) = cc::activity_full(clan_of(&got, cc::ACTIVITY)).unwrap();
    assert_eq!(goals[2], (3, 0, 1, 0));
    assert_eq!(turns, [2, 2, 1, 2]);
    assert_eq!(raid, None);

    // Thư "Thưởng Phỉ tướng": 2 Trứng Gà khoá cho mỗi người đã đánh, một lần.
    tokio::time::sleep(Duration::from_millis(2_500)).await;
    for &who in &ids {
        let mails = s.mails(who, 10).await.unwrap();
        let paid: Vec<_> = mails
            .iter()
            .filter(|m| m.title == "Thưởng Phỉ tướng")
            .collect();
        assert_eq!(paid.len(), 1, "{mails:?}");
        let m = paid[0];
        assert_eq!(m.sender, "Hệ Thống");
        assert_eq!(
            m.body,
            format!(
                "Sứ quân Tuong{tag} đã hạ Phỉ tướng. Phần thưởng của bạn kèm theo thư, quân công +15"
            )
        );
        assert_eq!(
            m.items
                .iter()
                .map(|i| (i.item_id, i.qty, i.locked))
                .collect::<Vec<_>>(),
            [(10_003, 2, true)]
        );
    }

    // Về Doanh Trại như Tiễu phỉ.
    for c in [&mut lead, &mut soldier] {
        let got = wait_for(c, s2c::MAP, |p| client::map(p).is_some_and(|m| m.id == 26)).await;
        let map = client::map(&got.last().unwrap().payload).unwrap();
        assert_eq!((map.x, map.y), (392, 544));
    }
}

#[tokio::test]
async fn warlord_over_tcp() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    warlord_flow(store, "m", 2, now_ms).await;
}

#[tokio::test]
async fn warlord_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let store = Arc::new(PgStore::connect(&url).await.unwrap());
    let pg: Arc<dyn Store> = store.clone();
    let n = (now_ms() % 100_000) as u32;
    let tag = format!("{n}");
    let id = 960_000 + n;
    warlord_flow(pg, &tag, id, now_ms).await;
    sqlx::query("DELETE FROM clans WHERE id = $1")
        .bind(id as i32)
        .execute(store.pool())
        .await
        .unwrap();
    let users: Vec<String> = ["a", "b"].iter().map(|x| format!("pt_{x}_{tag}")).collect();
    sqlx::query("DELETE FROM accounts WHERE username = ANY($1)")
        .bind(&users)
        .execute(store.pool())
        .await
        .unwrap();
}

#[tokio::test]
async fn raid_over_tcp() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    flow(store, "m", 1, &SHIFT_MEM, clock_mem).await;
}

#[tokio::test]
async fn raid_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let store = Arc::new(PgStore::connect(&url).await.unwrap());
    let pg: Arc<dyn Store> = store.clone();
    let n = (now_ms() % 100_000) as u32;
    let tag = format!("{n}");
    let id = 950_000 + n;
    flow(pg, &tag, id, &SHIFT_PG, clock_pg).await;
    sqlx::query("DELETE FROM clans WHERE id = $1")
        .bind(id as i32)
        .execute(store.pool())
        .await
        .unwrap();
    let users: Vec<String> = ["a", "b", "c"]
        .iter()
        .map(|x| format!("tp_{x}_{tag}"))
        .collect();
    sqlx::query("DELETE FROM accounts WHERE username = ANY($1)")
        .bind(&users)
        .execute(store.pool())
        .await
        .unwrap();
}
