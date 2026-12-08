//! Sứ quân qua TCP, trên bộ nhớ và PostgreSQL (`docs/rules/clan.md`): lập (trừ Lượng), xin và duyệt, mời, chat kênh 3,
//! thẻ trên đầu, đổi chức, góp (trừ Xu), rời và thời gian chờ, trục xuất, nhật ký, BXH Sứ quân, giải tán, nạp lại sổ khi
//! server khởi động lại.

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::Catalog;
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, clan as cc, clan_info as ci};
use game_storage::{MemoryStore, PgStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

type Conn = (OwnedReadHalf, OwnedWriteHalf);

async fn ask(c: &mut Conn, opcode: u16, body: &[u8]) -> Vec<Frame> {
    exchange(&mut c.0, &mut c.1, opcode, body).await
}

async fn clan(c: &mut Conn, body: &[u8]) -> Vec<Frame> {
    ask(c, c2s::CLAN, body).await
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

/// Gói Clan loại `kind` cuối cùng trong `got`.
fn clan_of(got: &[Frame], kind: u8) -> &[u8] {
    all(got, s2c::CLAN)
        .into_iter()
        .rev()
        .find(|p| cc::kind_of(p) == Some(kind))
        .unwrap_or_else(|| panic!("không có Clan loại {kind} trong {:?}", opcodes(got)))
}

fn mine(got: &[Frame]) -> cc::Mine {
    cc::mine(clan_of(got, cc::MINE)).unwrap()
}

fn chats(got: &[Frame]) -> Vec<(u8, i64, String, String)> {
    all(got, s2c::CHAT)
        .into_iter()
        .filter_map(client::chat_message)
        .collect()
}

/// ClanChat cuối cùng trong `got`: `(thay, dòng)`.
fn history(got: &[Frame]) -> (bool, Vec<ci::ChatRow>) {
    let p = all(got, s2c::CLAN_CHAT)
        .into_iter()
        .last()
        .unwrap_or_else(|| panic!("không có ClanChat trong {:?}", opcodes(got)));
    ci::chat_history(p).unwrap()
}

fn tags(got: &[Frame]) -> Vec<cc::TagRow> {
    all(got, s2c::CLAN_TAGS)
        .into_iter()
        .flat_map(|p| cc::tags(p).unwrap())
        .collect()
}

/// Nhân vật cấp 40 có `xu` Xu, `luong` Lượng, đã vào game lại (cấp mới có ở server).
async fn player(
    store: &dyn Store,
    addr: std::net::SocketAddr,
    user: &str,
    name: &str,
    xu: u64,
    luong: u64,
) -> (Conn, i64) {
    let c = new_player(addr, user, name).await;
    drop(c);
    let id = store.character(user).await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(move |p| {
                p.character.level = 40;
                p.character.xu = xu;
                p.character.luong = luong;
            }),
        )
        .await
        .unwrap();
    // Phiên cũ rời game trước khi vào lại.
    let mut c = None;
    for _ in 0..50 {
        let (mut r, mut w) = login(addr, user).await;
        let f = call(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
        if client::enter_result(&f.payload) == Some(true) {
            c = Some((r, w));
            break;
        }
        tokio::time::sleep(std::time::Duration::from_millis(20)).await;
    }
    let mut c = c.expect("không vào lại được game");
    // Bỏ các gói vào game còn lại.
    ask(&mut c, c2s::CLAN, &cc::cmd(cc::MINE)).await;
    (c, id)
}

async fn money(store: &dyn Store, user: &str) -> (u64, u64) {
    let c = store.character(user).await.unwrap().unwrap();
    (c.xu, c.luong)
}

/// Trả mã sứ quân đã lập.
async fn flow(store: Arc<dyn Store>, addr: std::net::SocketAddr, tag: &str) -> u32 {
    let s = store.as_ref();
    let (an, bn, cn) = (
        format!("SuQuanA{tag}"),
        format!("SuQuanB{tag}"),
        format!("SuQuanC{tag}"),
    );
    let (ua, ub, uc) = (
        format!("sq_a_{tag}"),
        format!("sq_b_{tag}"),
        format!("sq_c_{tag}"),
    );
    let name = format!("Long{tag}");
    let (mut a, ia) = player(s, addr, &ua, &an, 100_000, 1_000).await;
    let (mut b, ib) = player(s, addr, &ub, &bn, 100_000, 0).await;
    let (mut c, ic) = player(s, addr, &uc, &cn, 0, 0).await;

    // Chưa ở sứ quân: Mine rỗng, chat kênh 3 bị từ chối.
    let got = clan(&mut a, &cc::cmd(cc::MINE)).await;
    assert!(!mine(&got).joined);
    let got = ask(&mut c, c2s::CHAT, &client::chat(3, "alo")).await;
    assert_eq!(notice_of(&got), "Bạn chưa ở sứ quân nào");

    // Lập: trừ 500 Lượng, Mine, thẻ của mình; tên trùng, đã ở sứ quân bị từ chối.
    let got = clan(&mut c, &cc::create(&name, 3)).await;
    assert_eq!(notice_of(&got), "Không đủ Lượng để thực hiện");
    let got = clan(&mut a, &cc::create("ab", 3)).await;
    assert!(notice_of(&got).starts_with("Tên sứ quân dài 4–14 ký tự"));
    let got = clan(&mut a, &cc::create(&name, 3)).await;
    assert_eq!(notice_of(&got), format!("Đã lập sứ quân {name}"));
    assert!(!all(&got, s2c::CHARACTER_INFO).is_empty());
    let m = mine(&got);
    assert!(m.joined);
    assert_eq!(
        (m.name.as_str(), m.flag, m.level, m.role),
        (name.as_str(), 3, 1, 4)
    );
    assert_eq!(
        (m.members, m.capacity, m.leader.as_str()),
        (1, 20, an.as_str())
    );
    let id = m.id;
    assert!(tags(&got).contains(&(ia, id, name.clone(), 3, 4, 0)));
    assert_eq!(money(s, &ua).await, (100_000, 500));
    let got = clan(&mut a, &cc::create(&name, 1)).await;
    assert_eq!(notice_of(&got), "Bạn đã ở một sứ quân");
    let got = clan(&mut c, &cc::create(&name.to_uppercase(), 1)).await;
    assert_eq!(notice_of(&got), "Tên sứ quân đã có người dùng");

    // Xin (Xét duyệt), danh sách có cờ "đã xin", duyệt: người được duyệt nhận Mine, thẻ, chat hệ thống.
    let got = clan(&mut b, &cc::list(&name, 1)).await;
    let (_, _, rows) = cc::list_page(clan_of(&got, cc::LIST)).unwrap();
    assert_eq!(rows, vec![(id, name.clone(), 1, false)]);
    let got = clan(&mut b, &cc::with_clan(cc::APPLY, id)).await;
    assert_eq!(notice_of(&got), format!("Đã gửi đơn xin vào {name}"));
    assert_eq!(mine(&got).applied, vec![id]);
    let got = clan(&mut b, &cc::with_clan(cc::APPLY, id)).await;
    assert_eq!(notice_of(&got), "Bạn đã xin vào sứ quân này");
    let got = clan(&mut b, &cc::list(&name, 1)).await;
    let (_, _, rows) = cc::list_page(clan_of(&got, cc::LIST)).unwrap();
    assert!(rows[0].3);
    let got = clan(&mut b, &cc::cmd(cc::APPLICATIONS)).await;
    assert_eq!(notice_of(&got), "Bạn chưa ở sứ quân nào");
    let got = clan(&mut a, &cc::cmd(cc::APPLICATIONS)).await;
    assert_eq!(
        cc::applications(clan_of(&got, cc::APPLICATIONS)).unwrap(),
        vec![(ib, bn.clone())]
    );
    assert_eq!(mine(&clan(&mut a, &cc::cmd(cc::MINE)).await).pending, 1);
    let got = clan(&mut a, &cc::with_character(cc::APPROVE, ib)).await;
    assert_eq!(notice_of(&got), format!("Đã duyệt đơn của {bn}"));
    assert!(cc::applications(clan_of(&got, cc::APPLICATIONS))
        .unwrap()
        .is_empty());
    let members = cc::members(clan_of(&got, cc::MEMBERS)).unwrap();
    assert_eq!(members.len(), 2);
    assert_eq!((members[0].0, members[0].2), (ia, 4));
    assert!(chats(&got).contains(&(3, 0, String::new(), format!("{bn} đã gia nhập sứ quân"))));
    let got = clan(&mut b, &cc::cmd(cc::MEMBERS)).await;
    let m = mine(&got);
    assert!(m.joined && m.role == 0);
    assert!(tags(&got).contains(&(ib, id, name.clone(), 3, 0, 0)));

    // Chat kênh 3: chỉ thành viên nhận, kèm mã, tên người gửi.
    let got = ask(&mut b, c2s::CHAT, &client::chat(3, "  chào   cả nhà ")).await;
    let line = (3, ib, bn.clone(), "chào cả nhà".to_string());
    assert!(chats(&got).contains(&line));
    let got = clan(&mut a, &cc::cmd(cc::MINE)).await;
    assert!(chats(&got).contains(&line));
    let got = clan(&mut c, &cc::cmd(cc::MINE)).await;
    assert!(chats(&got).iter().all(|l| l.0 != 3));

    // Mời: người được mời nhận Invite; đồng ý thì vào.
    let got = clan(&mut a, &cc::with_text(cc::INVITE, "KhongCoAi")).await;
    assert_eq!(notice_of(&got), "Người được mời phải đang online");
    let got = clan(&mut a, &cc::with_text(cc::INVITE, &bn)).await;
    assert_eq!(notice_of(&got), "Người này đã ở một sứ quân");
    let got = clan(&mut a, &cc::with_text(cc::INVITE, &cn)).await;
    assert_eq!(notice_of(&got), format!("Đã gửi lời mời tới {cn}"));
    let got = clan(&mut c, &cc::cmd(cc::MINE)).await;
    let (inv_id, inv_name, inviter, secs) = cc::invite(clan_of(&got, 102)).unwrap();
    assert_eq!(
        (inv_id, inv_name.as_str(), inviter.as_str(), secs),
        (id, name.as_str(), an.as_str(), 60)
    );
    let got = clan(&mut c, &cc::answer(id + 1000, true)).await;
    assert_eq!(notice_of(&got), "Lời mời đã hết hạn");
    let got = clan(&mut c, &cc::answer(id, true)).await;
    assert_eq!(notice_of(&got), format!("Đã gia nhập sứ quân {name}"));
    assert_eq!(mine(&got).members, 3);
    // Vừa vào: lịch sử kênh sứ quân thay cả kênh, cũ trước, có dòng của người chơi và dòng hệ thống.
    let (replace, lines) = history(&got);
    assert!(replace);
    let said = lines.iter().position(|l| {
        (l.1, l.2.as_str(), l.3, l.4.as_str()) == (ib, bn.as_str(), 0, "chào cả nhà")
    });
    let joined = lines
        .iter()
        .position(|l| l.1 == 0 && l.4 == format!("{cn} đã gia nhập sứ quân"));
    assert!(said.unwrap() < joined.unwrap(), "{lines:?}");
    assert!(lines.iter().all(|l| l.0 > 0));

    // Đổi chức: chỉ Chủ soái; Quân sư nâng cấp được nhưng thiếu Thanh thế.
    let got = clan(&mut b, &cc::set_role(ic, 2)).await;
    assert_eq!(notice_of(&got), "Bạn không có quyền làm việc này");
    let got = clan(&mut a, &cc::set_role(ib, 1)).await;
    assert_eq!(notice_of(&got), "Chức không hợp lệ");
    let got = clan(&mut a, &cc::set_role(ib, 3)).await;
    assert_eq!(notice_of(&got), format!("{bn} giờ là Quân sư"));
    assert!(tags(&got).contains(&(ib, id, name.clone(), 3, 3, 0)));
    let got = clan(&mut b, &cc::cmd(cc::UPGRADE)).await;
    assert_eq!(notice_of(&got), "Cần 1.000 Thanh thế");

    // Góp: trừ Xu, quân công tối đa 50 mỗi tuần, chat hệ thống, nhật ký.
    let got = clan(&mut b, &cc::donate(500)).await;
    assert_eq!(notice_of(&got), "Mỗi lần góp tối thiểu 1.000 Xu");
    let got = clan(&mut b, &cc::donate(200_000)).await;
    assert_eq!(notice_of(&got), "Không đủ Xu để thực hiện");
    let got = clan(&mut b, &cc::donate(12_000)).await;
    assert_eq!(notice_of(&got), "Đã góp 12.000 Xu, +50 quân công");
    let info = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(info.character.xu, 88_000);
    let m = mine(&got);
    assert_eq!((m.fund, m.donated, m.merit_week), (12_000, 50, 50));
    assert!(chats(&got).contains(&(
        3,
        0,
        String::new(),
        format!("{bn} góp 12.000 Xu vào quân lương")
    )));
    assert_eq!(money(s, &ub).await.0, 88_000);
    let got = clan(&mut b, &cc::donate(1_000)).await;
    assert_eq!(notice_of(&got), "Đã góp 1.000 Xu, +0 quân công");

    // Cáo thị, cách nhận người.
    let got = clan(&mut c, &cc::with_text(cc::NOTICE, "x")).await;
    assert_eq!(notice_of(&got), "Bạn không có quyền làm việc này");
    let got = clan(&mut b, &cc::with_text(cc::NOTICE, "Tối nay  đánh boss")).await;
    assert_eq!(notice_of(&got), "Đã cập nhật cáo thị");
    assert_eq!(mine(&got).notice, "Tối nay đánh boss");
    let got = clan(&mut a, &cc::admission(0, 5)).await;
    assert_eq!(notice_of(&got), "Cấp tối thiểu từ 10 đến 300");
    let got = clan(&mut a, &cc::admission(2, 30)).await;
    assert_eq!(notice_of(&got), "Đã lưu cách nhận người");
    assert_eq!((mine(&got).admission, mine(&got).min_level), (2, 30));

    // Rời: chờ 24 giờ; thẻ bỏ (mã 0).
    let got = clan(&mut a, &cc::cmd(cc::LEAVE)).await;
    assert_eq!(
        notice_of(&got),
        "Chủ soái phải nhường chức hoặc giải tán trước khi rời"
    );
    let got = clan(&mut c, &cc::cmd(cc::LEAVE)).await;
    assert_eq!(notice_of(&got), format!("Đã rời sứ quân {name}"));
    let m = mine(&got);
    assert!(!m.joined && m.rejoin_at > 0);
    assert!(tags(&got).contains(&(ic, 0, String::new(), 0, 0, 0)));
    assert_eq!(history(&got), (true, Vec::new()));
    let got = clan(&mut c, &cc::with_clan(cc::APPLY, id)).await;
    assert!(notice_of(&got).starts_with("Vừa rời sứ quân, còn 2"));

    // Trục xuất: không phải chờ; người bị trục xuất nhận Mine rỗng.
    let got = clan(&mut a, &cc::with_character(cc::KICK, ib)).await;
    assert_eq!(notice_of(&got), format!("Đã trục xuất {bn}"));
    assert_eq!(cc::members(clan_of(&got, cc::MEMBERS)).unwrap().len(), 1);
    let got = clan(&mut b, &cc::cmd(cc::MINE)).await;
    let m = mine(&got);
    assert!(!m.joined && m.rejoin_at == 0);

    // Nhật ký mới nhất trước; Hoạt động có mục tiêu tuần.
    let got = clan(&mut a, &cc::cmd(cc::LOGS)).await;
    let logs = cc::logs(clan_of(&got, cc::LOGS)).unwrap();
    assert_eq!(logs[0], format!("{an} trục xuất {bn}"));
    assert!(logs.contains(&format!("{bn} góp 12.000 Xu vào quân lương")));
    assert!(logs.contains(&format!("{bn} gia nhập sứ quân, {an} duyệt đơn")));
    assert!(logs.contains(&format!("{cn} gia nhập sứ quân theo lời mời của {an}")));
    assert_eq!(logs.last().unwrap(), &format!("{an} lập sứ quân"));
    let got = clan(&mut a, &cc::cmd(cc::ACTIVITY)).await;
    let goals = cc::activity(clan_of(&got, cc::ACTIVITY)).unwrap();
    assert_eq!((goals[0].0, goals[0].2), (1, 500));
    assert_eq!((goals[1].0, goals[1].2), (2, 1_000));

    // BXH tab Sứ quân: dòng là sứ quân, giá trị là cấp; dòng của mình.
    let got = ask(&mut a, c2s::RANKING_TAB, &client::ranking::ranking_tab(1)).await;
    let board = client::ranking::ranking_list(find(&got, s2c::RANKING_LIST)).unwrap();
    let row = board.rows.iter().find(|r| r.id == id as i64).unwrap();
    assert_eq!((row.name.as_str(), row.value), (name.as_str(), 1));
    assert_eq!(board.mine.rank, row.rank);

    // Chi tiết một sứ quân (lệnh 2): người ngoài xem, có đơn thì cờ "đã xin"; không có sứ quân.
    let got = clan(&mut b, &ci::detail(id)).await;
    let d = ci::detail_of(clan_of(&got, 2)).unwrap();
    assert_eq!(
        (
            d.id,
            d.name.as_str(),
            d.flag,
            d.level,
            d.members,
            d.capacity
        ),
        (id, name.as_str(), 3, 1, 1, 20)
    );
    assert_eq!(
        (d.admission, d.min_level, d.leader.as_str()),
        (2, 30, an.as_str())
    );
    assert_eq!((d.notice.as_str(), d.applied), ("Tối nay đánh boss", false));
    assert_eq!(d.rank, row.rank as u16);
    let got = clan(&mut b, &ci::detail(id + 1000)).await;
    assert_eq!(notice_of(&got), "Không tìm thấy sứ quân này");

    // Lệnh chưa làm, gói sai.
    let got = clan(&mut a, &[24]).await;
    assert_eq!(notice_of(&got), "Chức năng đang được cập nhật.");

    // Giải tán: gõ sai tên, huỷ, đặt lại.
    let got = clan(&mut a, &cc::with_text(cc::DISBAND, "sai")).await;
    assert_eq!(notice_of(&got), format!("Hãy gõ lại tên Sứ quân {name}"));
    let got = clan(&mut a, &cc::with_text(cc::DISBAND, &name)).await;
    assert_eq!(notice_of(&got), "Sứ quân sẽ giải tán sau 24 giờ");
    assert!(mine(&got).disband_at > 0);
    let got = clan(&mut a, &cc::cmd(cc::CANCEL_DISBAND)).await;
    assert_eq!(notice_of(&got), "Đã huỷ giải tán");
    assert_eq!(mine(&got).disband_at, 0);

    let f = call(&mut a.0, &mut a.1, c2s::CLAN, &[1, 2]).await;
    assert_eq!(f.opcode, s2c::ERROR);
    id
}

/// Server khởi động lại trên cùng database: sổ nạp lại, thẻ có khi vào game.
async fn reload(store: Arc<dyn Store>, tag: &str, id: u32) {
    let addr = start(store.clone(), Catalog::sample(), fixed_day, |s| s).await;
    let (mut r, mut w) = login(addr, &format!("sq_a_{tag}")).await;
    let mut a = None;
    for _ in 0..50 {
        let f = call(&mut r, &mut w, c2s::ENTER_GAME, &[]).await;
        if client::enter_result(&f.payload) == Some(true) {
            a = Some((r, w));
            break;
        }
        tokio::time::sleep(std::time::Duration::from_millis(20)).await;
    }
    let mut a = a.expect("không vào lại được game");
    let got = clan(&mut a, &cc::cmd(cc::MINE)).await;
    assert!(!all(&got, s2c::CLAN)
        .into_iter()
        .filter(|p| cc::kind_of(p) == Some(100))
        .collect::<Vec<_>>()
        .is_empty());
    assert!(tags(&got).iter().any(|t| t.1 == id && t.4 == 4));
    // Lịch sử kênh sứ quân đã ghi cùng tài liệu sứ quân: còn sau khi khởi động lại.
    let (replace, lines) = history(&got);
    assert!(
        replace && lines.iter().any(|l| l.4 == "chào cả nhà"),
        "{lines:?}"
    );
    let m = mine(&got);
    assert_eq!((m.id, m.members, m.fund), (id, 1, 13_000));
}

#[tokio::test]
async fn clans_over_tcp() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), Catalog::sample(), fixed_day, |s| s).await;
    let id = flow(store.clone(), addr, "1").await;
    reload(store, "1", id).await;
}

#[tokio::test]
async fn clans_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let store = Arc::new(PgStore::connect(&url).await.unwrap());
    let pg: Arc<dyn Store> = store.clone();
    let ms = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis();
    let tag = format!("{}", ms % 100_000);
    let addr = start(pg.clone(), Catalog::sample(), fixed_day, |s| s).await;
    let id = flow(pg.clone(), addr, &tag).await;
    reload(pg, &tag, id).await;
    sqlx::query("DELETE FROM clans WHERE id = $1")
        .bind(id as i32)
        .execute(store.pool())
        .await
        .unwrap();
    let users: Vec<String> = ["a", "b", "c"]
        .iter()
        .map(|x| format!("sq_{x}_{tag}"))
        .collect();
    sqlx::query("DELETE FROM accounts WHERE username = ANY($1)")
        .bind(&users)
        .execute(store.pool())
        .await
        .unwrap();
}
