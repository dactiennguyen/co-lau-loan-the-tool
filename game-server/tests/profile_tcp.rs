//! Đổi tên, Ngoại hình qua TCP (`docs/rules/profile.md`): hỏi giá, các lời từ chối không mất tiền (tên trùng người khác kể cả
//! khác hoa thường, tên như cũ, sai luật tên, thiếu tiền), đổi được thì người cùng khu thấy tên và hình mới; giá bằng Xu
//! khi quản trị đổi loại tiền; gói sai bố cục. Cả trên PostgreSQL.

mod common;

use std::sync::Arc;
use std::time::Duration;

use common::*;
use game_core::data::Catalog;
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, profile};
use game_storage::{MemoryStore, PgStore, Store};
use tokio::net::tcp::OwnedReadHalf;

fn notices(got: &[Frame]) -> Vec<String> {
    all(got, s2c::NOTICE)
        .into_iter()
        .map(|p| client::notice(p).unwrap())
        .collect()
}

fn has(got: &[Frame], opcode: u16) -> bool {
    got.iter().any(|f| f.opcode == opcode)
}

/// Đọc tới khi gặp gói `opcode` (gói người khác gửi tới lúc nào tuỳ server).
async fn wait_for(r: &mut OwnedReadHalf, opcode: u16) -> Vec<Frame> {
    tokio::time::timeout(Duration::from_secs(5), async {
        let mut got = Vec::new();
        loop {
            let f = client::read_frame(r).await.unwrap();
            let done = f.opcode == opcode;
            got.push(f);
            if done {
                return got;
            }
        }
    })
    .await
    .unwrap_or_else(|_| panic!("không nhận gói {opcode} trong 5 giây"))
}

async fn wallet(store: &dyn Store, id: i64) -> (String, [u8; 6], u64, u64) {
    let c = store.player(id).await.unwrap().unwrap().1.character;
    (c.name, c.appearance, c.kim, c.xu)
}

/// Bảng mặc định với Đổi tên, Ngoại hình đã bật (world.toml để tắt).
fn opened() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.profile.rename_enabled = true;
    cat.profile.look_enabled = true;
    cat
}

async fn flow(store: Arc<dyn Store>, tag: &str) {
    let addr = start(store.clone(), opened(), fixed_day, |s| s).await;
    let (ua, ub) = (format!("pf_{tag}_a"), format!("pf_{tag}_b"));
    let (name_a, name_b) = (format!("Alpha{tag}"), format!("Bravo{tag}"));
    let (mut ra, mut wa) = new_player(addr, &ua, &name_a).await;
    let (mut rb, mut wb) = new_player(addr, &ub, &name_b).await;
    let a = store.character(&ua).await.unwrap().unwrap().id;
    store
        .update_player(a, Box::new(|p| p.character.kim = 150))
        .await
        .unwrap();

    // Hỏi giá: mặc định đổi tên 100 Kim, ngoại hình 50 Kim.
    let got = exchange(&mut ra, &mut wa, c2s::PROFILE, &profile::ask()).await;
    let info = profile::info(find(&got, s2c::PROFILE_INFO)).unwrap();
    assert_eq!(
        (info.rename_on, info.rename_currency, info.rename_price),
        (true, 2, 100)
    );
    assert_eq!(
        (info.look_on, info.look_currency, info.look_price),
        (true, 2, 50)
    );

    // Từ chối: chỉ Notice, không ProfileDone, không mất Kim.
    let refusals = [
        (name_b.to_uppercase(), "Tên nhân vật đã có người dùng"),
        (name_a.clone(), "Tên mới phải khác tên hiện tại"),
        (
            "Tên Mới".to_string(),
            "Tên nhân vật chỉ gồm chữ không dấu (hoa, thường) và số!",
        ),
    ];
    for (name, text) in &refusals {
        let got = exchange(&mut ra, &mut wa, c2s::PROFILE, &profile::rename(name)).await;
        assert_eq!(notices(&got), [*text], "{name}");
        assert!(!has(&got, s2c::PROFILE_DONE));
    }
    assert_eq!(wallet(&*store, a).await.2, 150);

    // Đổi tên được: Notice, CharacterInfo rồi ProfileDone.
    let new_name = format!("Moi{tag}");
    let got = exchange(&mut ra, &mut wa, c2s::PROFILE, &profile::rename(&new_name)).await;
    assert_eq!(notices(&got), [format!("Đổi tên thành công: {new_name}")]);
    let me = client::character_info(find(&got, s2c::CHARACTER_INFO)).unwrap();
    assert_eq!(
        (me.character.name.as_str(), me.character.kim),
        (new_name.as_str(), 50)
    );
    let done = profile::done(find(&got, s2c::PROFILE_DONE)).unwrap();
    assert_eq!(done, (1, new_name.clone(), [0; 6]));
    let pos = |op| got.iter().position(|f| f.opcode == op).unwrap();
    assert!(pos(s2c::CHARACTER_INFO) < pos(s2c::PROFILE_DONE));
    assert_eq!(wallet(&*store, a).await, (new_name.clone(), [0; 6], 50, 0));

    // Người cùng khu: PlayerLeave rồi PlayerEnter với tên mới.
    let seen = wait_for(&mut rb, s2c::PLAYER_ENTER).await;
    assert!(has(&seen, s2c::PLAYER_LEAVE));
    let other = client::player_enter(&seen.last().unwrap().payload).unwrap();
    assert_eq!((other.id, other.name.as_str()), (a, new_name.as_str()));

    // Ngoại hình: chỉ khuôn mặt, kiểu tóc, màu da, màu tóc.
    let got = exchange(&mut ra, &mut wa, c2s::PROFILE, &profile::look(2, 1, 3, 5)).await;
    assert_eq!(notices(&got), ["Đổi ngoại hình thành công"]);
    let done = profile::done(find(&got, s2c::PROFILE_DONE)).unwrap();
    // Giới tính và hệ (0) giữ nguyên.
    assert_eq!(done, (2, new_name.clone(), [0, 2, 1, 3, 5, 0]));
    assert_eq!(
        wallet(&*store, a).await,
        (new_name.clone(), [0, 2, 1, 3, 5, 0], 0, 0)
    );
    let seen = wait_for(&mut rb, s2c::PLAYER_ENTER).await;
    let other = client::player_enter(&seen.last().unwrap().payload).unwrap();
    assert_eq!(other.appearance, [0, 2, 1, 3, 5, 0]);

    // Hết Kim, ngoại hình như cũ.
    let got = exchange(&mut ra, &mut wa, c2s::PROFILE, &profile::look(1, 1, 3, 5)).await;
    assert_eq!(notices(&got), ["Không đủ Kim để thực hiện"]);
    let got = exchange(&mut ra, &mut wa, c2s::PROFILE, &profile::look(2, 1, 3, 5)).await;
    assert_eq!(notices(&got), ["Ngoại hình mới giống ngoại hình hiện tại"]);
    assert!(!has(&got, s2c::PROFILE_DONE));

    // Vào lại game: tên và hình mới còn nguyên.
    drop((ra, wa));
    let (mut ra, mut wa) = login(addr, &ua).await;
    let me = enter(&mut ra, &mut wa).await;
    assert_eq!(
        (me.character.name.as_str(), me.character.appearance),
        (new_name.as_str(), [0, 2, 1, 3, 5, 0])
    );
    // Tên cũ đã trống: người khác lấy được.
    let b = store.character(&ub).await.unwrap().unwrap().id;
    store
        .update_player(b, Box::new(|p| p.character.kim = 100))
        .await
        .unwrap();
    let got = exchange(&mut rb, &mut wb, c2s::PROFILE, &profile::rename(&name_a)).await;
    assert_eq!(notices(&got), [format!("Đổi tên thành công: {name_a}")]);
    assert_eq!(wallet(&*store, b).await.0, name_a);

    // Gói sai bố cục (việc lạ): Error rồi đóng kết nối.
    client::write_frame(&mut wa, c2s::PROFILE, &[3])
        .await
        .unwrap();
    let got = wait_for(&mut ra, s2c::ERROR).await;
    let text = client::notice(&got.last().unwrap().payload);
    assert!(text.is_some_and(|t| t.contains("Profile")), "{got:?}");
}

/// Quản trị đổi sang Xu: trừ Xu, Kim giữ nguyên.
async fn pays_in_xu(store: Arc<dyn Store>, tag: &str) {
    let mut cat = opened();
    cat.profile.rename_currency = 0;
    cat.profile.rename_price = 2_000_000;
    let addr = start(store.clone(), cat, fixed_day, |s| s).await;
    let user = format!("px_{tag}");
    let (mut r, mut w) = new_player(addr, &user, &format!("Xuxu{tag}")).await;
    let id = store.character(&user).await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(|p| {
                p.character.xu = 2_500_000;
                p.character.kim = 7;
            }),
        )
        .await
        .unwrap();
    let got = exchange(&mut r, &mut w, c2s::PROFILE, &profile::ask()).await;
    let info = profile::info(find(&got, s2c::PROFILE_INFO)).unwrap();
    assert_eq!((info.rename_currency, info.rename_price), (0, 2_000_000));
    let name = format!("Vang{tag}");
    let got = exchange(&mut r, &mut w, c2s::PROFILE, &profile::rename(&name)).await;
    assert!(has(&got, s2c::PROFILE_DONE), "{:?}", notices(&got));
    let (n, _, kim, xu) = wallet(&*store, id).await;
    assert_eq!((n, kim, xu), (name.clone(), 7, 500_000));
    let got = exchange(
        &mut r,
        &mut w,
        c2s::PROFILE,
        &profile::rename(&format!("Lai{tag}")),
    )
    .await;
    assert_eq!(notices(&got), ["Không đủ Xu để thực hiện"]);
}

#[tokio::test]
async fn profile_over_tcp() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    flow(store.clone(), "mem").await;
    pays_in_xu(store, "mem").await;
}

#[tokio::test]
async fn profile_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let tag = (game_core::common::time::now_ms() % 1_000_000).to_string();
    let store: Arc<dyn Store> = Arc::new(PgStore::connect_with(&url, 2).await.unwrap());
    flow(store.clone(), &tag).await;
    pays_in_xu(store, &tag).await;
}
