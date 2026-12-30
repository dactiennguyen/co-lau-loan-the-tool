//! Pháp sư, cửa hàng, Đổi Kim qua TCP; kết nối đầu tiên dùng `Rng::new(SEED ^ 1)`, mỗi lần Bắt đầu lấy một số.

mod common;

use std::sync::Arc;

use common::*;
use game_core::daily::{DailyKind, ACCEPT};
use game_core::data::{Catalog, Start};
use game_core::layout::Layouts;
use game_core::model::BagItem;
use game_core::rng::Rng;
use game_core::smith;
use game_protocol::{c2s, s2c, Frame};
use game_server::client::daily::{self, QuestInfo};
use game_server::client::gear as gc;
use game_server::client::{self, BagRow};
use game_storage::PgStore;
use game_storage::{MemoryStore, Store};
use tokio::net::tcp::{OwnedReadHalf, OwnedWriteHalf};

const SEED: u64 = 42;
const SMITH: (u16, u16) = (712, 512);
const MERCHANT: (u16, u16) = (576, 416);
const TAILOR: (u16, u16) = (700, 608);
const ELDER: (u16, u16) = (336, 576);

fn world() -> Catalog {
    let mut cat = Catalog::measured();
    assert_eq!(cat.smith.npc, 161);
    cat.start = Start {
        map: 1,
        x: SMITH.0,
        y: SMITH.1,
    };
    for q in &mut cat.daily.quests {
        q.enabled = q.kind == DailyKind::Upgrade;
    }
    // Không có chấm đỏ Phúc lợi sau EnterGame: test đọc đúng từng gói.
    cat.welfare = Default::default();
    // Không có đợt Lật hình (chủ game có mốc, admin production 12/12): không có LuckyMilestones sau EnterGame.
    cat.lucky_flip.milestones.clear();
    cat
}

fn item(slot: u8, item_id: u32, qty: u16, plus: u8, locked: bool) -> BagItem {
    let durability = Catalog::measured().max_durability(item_id);
    BagItem {
        slot,
        item_id,
        qty,
        durability,
        locked,
        plus,
        ..Default::default()
    }
}

fn stone(k: u8) -> u32 {
    410 + k as u32
}

async fn walk(r: &mut OwnedReadHalf, w: &mut OwnedWriteHalf, at: (u16, u16)) {
    let got = exchange(r, w, c2s::MOVE, &client::move_to(at.0, at.1)).await;
    assert!(got.is_empty(), "Move bị từ chối: {:?}", opcodes(&got));
}

fn notice(got: &[Frame]) -> String {
    client::notice(find(got, s2c::NOTICE)).unwrap()
}

fn quote(got: &[Frame]) -> client::QuoteInfo {
    client::read_smith_quote(find(got, s2c::SMITH_QUOTE)).unwrap()
}

fn result(got: &[Frame]) -> client::ResultInfo {
    client::read_smith_result(find(got, s2c::SMITH_RESULT)).unwrap()
}

fn info(got: &[Frame]) -> client::Info {
    client::character_info(find(got, s2c::CHARACTER_INFO)).unwrap()
}

fn slots(got: &[Frame]) -> Vec<(u8, Option<BagRow>)> {
    client::bag_slots(find(got, s2c::BAG_SLOTS)).unwrap()
}

fn row(r: &BagRow) -> (u32, u16, u8, bool) {
    (r.item_id, r.qty, r.plus, r.locked)
}

async fn smith_flow(store: Arc<dyn Store>, user: &str, name: &str) {
    let addr = start(store.clone(), world(), fixed_day, |s| {
        s.with_layouts(Layouts::default()).with_seed(SEED)
    })
    .await;
    let (mut r, mut w) = new_player(addr, user, name).await;
    let id = store.character(user).await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(|p| {
                let c = &mut p.character;
                (c.level, c.xu, c.kim) = (60, 200_000, 200);
                p.bag = vec![
                    item(0, 306, 1, 0, false),      // Nhẫn Trơn +0, chưa khoá
                    item(1, stone(1), 5, 0, true),  // Đá cấp 1 ×5 khoá
                    item(2, stone(5), 7, 0, true),  // Đá cấp 5 ×7 khoá
                    item(3, 35, 2, 0, false),       // Bùa bảo vệ sơ cấp ×2
                    item(4, 366, 1, 1, true),       // Nhẫn Quỷ +1
                    item(5, 357, 1, 0, false),      // Anh Hùng Nhẫn +0
                    item(6, 616, 1, 0, false),      // Chuyển hoá trang bị sơ cấp
                    item(7, 179, 1, 1, true),       // Giáp Đại Tướng (nam) +1
                    item(8, stone(1), 2, 0, false), // Đá cấp 1 ×2 chưa khoá
                ];
            }),
        )
        .await
        .unwrap();
    let mut dice = Rng::new(SEED ^ 1);

    walk(&mut r, &mut w, ELDER).await;
    let got = exchange(
        &mut r,
        &mut w,
        c2s::DAILY_ACTION,
        &daily::action(102, ACCEPT),
    )
    .await;
    let news: Vec<_> = all(&got, s2c::DAILY_QUEST)
        .into_iter()
        .map(|p| daily::read_quest(p).unwrap())
        .collect();
    assert!(
        matches!(
            &news[..],
            [QuestInfo::Quest {
                id: 115,
                target: 1,
                ..
            }]
        ),
        "{news:?}"
    );

    let ask = client::smith_upgrade(false, false, 0, None, &[(1, 1)]);
    let got = exchange(&mut r, &mut w, c2s::SMITH_UPGRADE, &ask).await;
    assert_eq!(
        (quote(&got).ready, quote(&got).text),
        (false, "Hãy lại gần Pháp sư".to_string())
    );
    let go = client::smith_upgrade(true, false, 0, None, &[(1, 1)]);
    let got = exchange(&mut r, &mut w, c2s::SMITH_UPGRADE, &go).await;
    assert_eq!(notice(&got), "Hãy lại gần Pháp sư");
    assert_eq!(opcodes(&got), [s2c::NOTICE, s2c::REFUSED]);
    walk(&mut r, &mut w, SMITH).await;

    // Hỏi giá Nhẫn Trơn +0 với 1 Đá cấp 1: 16%, 10 Xu (open beta); không đổi gì.
    let got = exchange(&mut r, &mut w, c2s::SMITH_UPGRADE, &ask).await;
    assert_eq!(opcodes(&got), [s2c::SMITH_QUOTE, s2c::UPGRADE_PREVIEW]);
    // Chỉ số Nhẫn Trơn ở +1 (như s2c/1258): mỗi dòng cộng số cố định của bậc 1, phần gốc không đổi.
    let pre = gc::read_item_detail(find(&got, s2c::UPGRADE_PREVIEW)).unwrap();
    assert_eq!((pre.item_id, pre.plus, pre.tier), (306, 1, 1));
    let cat = Catalog::measured();
    let want: Vec<(u8, String, u32, u32)> = game_core::gear::lines(&cat, 306, 0, 0, 1)
        .iter()
        .map(|l| (l.stat.code(), game_i18n::vi(&l.stat), l.base, l.plus))
        .collect();
    assert_eq!(pre.lines, want);
    assert!(pre.lines.iter().any(|l| l.3 > 0), "{:?}", pre.lines);
    let q = quote(&got);
    assert_eq!(
        (q.job, q.ready, q.rate, q.fee, q.fee_currency, q.kim),
        (0, true, 16, 10, 0, 0)
    );
    assert_eq!(
        q.text,
        "Cần: 10 Xu\nTỉ lệ thành công: 16%\nThất bại: giữ +0, mất đá"
    );
    assert_eq!(row(&q.preview[0]), (306, 1, 1, true));

    let n = smith::roll(&mut dice);
    assert!(n >= 16, "SEED phải cho lần đầu thất bại (số {n})");
    let got = exchange(&mut r, &mut w, c2s::SMITH_UPGRADE, &go).await;
    let res = result(&got);
    assert_eq!((res.job, res.success), (0, false));
    assert_eq!(res.text, "Nâng cấp thất bại! Nhẫn Trơn");
    assert_eq!(row(&res.items[0]), (306, 1, 0, false));
    assert_eq!(info(&got).character.xu, 200_000 - 10);
    let s = slots(&got);
    assert_eq!(s.len(), 1);
    assert_eq!(row(s[0].1.as_ref().unwrap()), (stone(1), 4, 0, true));
    assert!(
        all(&got, s2c::DAILY_QUEST).is_empty(),
        "thất bại không tính"
    );

    let n = smith::roll(&mut dice);
    let careful = client::smith_upgrade(true, true, 0, None, &[(2, 1), (2, 1)]);
    let got = exchange(&mut r, &mut w, c2s::SMITH_UPGRADE, &careful).await;
    let res = result(&got);
    assert!(res.success, "100% luôn thành công (số {n})");
    assert_eq!(res.text, "Nâng cấp thành công! Nhẫn Trơn +1");
    assert_eq!(row(&res.items[0]), (306, 1, 1, true));
    let c = info(&got).character;
    assert_eq!((c.kim, c.xu), (195, 200_000 - 20));
    assert_eq!(
        daily::read_quest(find(&got, s2c::DAILY_QUEST)),
        Some(QuestInfo::Progress {
            progress: 1,
            target: 1
        })
    );

    let n = smith::roll(&mut dice);
    assert!(n >= 11, "SEED: lần có bùa phải thất bại (số {n})");
    let charm = client::smith_upgrade(true, false, 0, Some(3), &[(1, 1)]);
    let got = exchange(&mut r, &mut w, c2s::SMITH_UPGRADE, &charm).await;
    let res = result(&got);
    assert!(!res.success);
    assert_eq!(res.text, "Nâng cấp thất bại! Bùa bảo vệ giữ Nhẫn Trơn +1");
    assert_eq!(row(&res.items[0]), (306, 1, 1, true));
    let s = slots(&got);
    assert_eq!(
        s.iter()
            .map(|(slot, b)| (*slot, b.as_ref().map(row)))
            .collect::<Vec<_>>(),
        [
            (1, Some((stone(1), 3, 0, true))),
            (3, Some((35, 1, 0, false)))
        ]
    );
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_UPGRADE,
        &client::smith_upgrade(false, false, 0, None, &[(6, 1)]),
    )
    .await;
    assert_eq!(quote(&got).text, "Vật phẩm không phù hợp");

    let fuse = client::smith_fuse(true, &[(2, 4)]);
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_FUSE,
        &client::smith_fuse(false, &[(2, 4)]),
    )
    .await;
    assert_eq!(
        quote(&got).text,
        "Luyện thành Đá cấp 6 Khóa\nCần: 410 Xu\nTỉ lệ thành công: 100%"
    );
    smith::roll(&mut dice);
    let got = exchange(&mut r, &mut w, c2s::SMITH_FUSE, &fuse).await;
    let res = result(&got);
    assert_eq!((res.job, res.success), (1, true));
    assert_eq!(res.text, "Luyện đá thành công! Nhận được 1 Đá cấp 6");
    assert_eq!(row(&res.items[0]), (stone(6), 1, 0, true));
    let six = res.items[0].slot;
    assert_eq!(info(&got).character.xu, 200_000 - 10 - 10 - 23 - 410);
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_FUSE,
        &client::smith_fuse(false, &[(8, 2)]),
    )
    .await;
    let q = quote(&got);
    assert_eq!(
        (q.text.as_str(), q.fee_currency, q.preview[0].locked),
        (
            "Luyện thành Đá cấp 2\nCần: 2 Xu\nTỉ lệ thành công: 50%",
            0,
            false
        )
    );
    smith::roll(&mut dice);
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_FUSE,
        &client::smith_fuse(true, &[(six, 1), (1, 1)]),
    )
    .await;
    assert_eq!(notice(&got), "Tỉ lệ trên 40% mới có thể thực hiện");
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_FUSE,
        &client::smith_fuse(false, &[(1, 1)]),
    )
    .await;
    assert_eq!(quote(&got).text, "Cần chọn đá số lượng 2 đến 24");

    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_SPLIT,
        &client::smith_split(false, 7),
    )
    .await;
    assert_eq!(quote(&got).text, "Nhận được: 2 Đá cấp 1, ");
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_SPLIT,
        &client::smith_split(true, 7),
    )
    .await;
    let res = result(&got);
    assert_eq!((res.job, res.success), (2, true));
    assert_eq!(
        res.items.iter().map(row).collect::<Vec<_>>(),
        [(stone(1), 5, 0, true), (179, 1, 0, true)]
    );
    assert!(all(&got, s2c::CHARACTER_INFO).is_empty(), "không tốn tiền");
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_SPLIT,
        &client::smith_split(true, 7),
    )
    .await;
    assert_eq!(notice(&got), "Cần chọn trang bị đã nâng cấp");

    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_TRANSMUTE,
        &client::smith_transmute(false, 4, 7, 6),
    )
    .await;
    assert_eq!(
        quote(&got).text,
        "Trang bị đích phải cùng loại với trang bị nguồn"
    );
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_TRANSMUTE,
        &client::smith_transmute(true, 4, 5, 6),
    )
    .await;
    let res = result(&got);
    assert_eq!((res.job, res.success), (3, true));
    assert_eq!(
        res.items.iter().map(row).collect::<Vec<_>>(),
        [(366, 1, 0, true), (357, 1, 1, true)]
    );
    assert!(slots(&got).contains(&(6, None)), "vật phẩm Chuyển hoá mất");

    walk(&mut r, &mut w, MERCHANT).await;
    let got = exchange(&mut r, &mut w, c2s::OPEN_SHOP, &106u32.to_be_bytes()).await;
    let list = client::shop(find(&got, s2c::SHOP)).unwrap();
    assert_eq!(
        list.shops
            .iter()
            .map(|s| (s.id, s.name.as_str(), s.rows.len()))
            .collect::<Vec<_>>(),
        [
            (0, "Vũ khí [Xu]", 26),
            (6, "Dược phẩm", 4),
            (8, "Cửa hàng [Kim]", 27)
        ]
    );
    // Cửa hàng [Kim] chủ game chọn (admin production 12/12): giá mới, mọi dòng ra khoá (lock_rate 10.000).
    let kim_price = |slot: u32| {
        list.shops[2]
            .rows
            .iter()
            .find(|r| r.slot == slot)
            .unwrap()
            .price
    };
    assert_eq!((kim_price(301), kim_price(304)), (5, 80));
    let drugs = &list.shops[1].rows;
    assert_eq!(
        drugs.iter().map(|d| d.slot).collect::<Vec<_>>(),
        [0, 1, 2, 7],
        "ba dòng khoá (ô 4, 5, 6) đã bỏ"
    );
    assert_eq!(
        (
            drugs[0].slot,
            drugs[0].name.as_str(),
            drugs[0].currency,
            drugs[0].price
        ),
        (0, "Hoàn Linh Dược", 0, 200)
    );
    let got = exchange(&mut r, &mut w, c2s::BUY, &client::buy(106, 6, 4, 3)).await;
    assert_eq!(notice(&got), "Cửa hàng không có món này");
    let got = exchange(&mut r, &mut w, c2s::BUY, &client::buy(106, 6, 0, 3)).await;
    assert_eq!(notice(&got), "Bạn vừa mua thành công! 3 Hoàn Linh Dược");
    let bought = slots(&got)[0].1.clone().unwrap();
    assert_eq!(row(&bought), (0, 3, 0, false));
    let before = info(&got).character;
    let got = exchange(&mut r, &mut w, c2s::BUY, &client::buy(106, 8, 301, 2)).await;
    let bought = slots(&got)[0].1.clone().unwrap();
    assert_eq!(
        row(&bought),
        (35, 2, 0, true),
        "bùa mua ra khoá: không dồn vào bùa sơ cấp chưa khoá còn lại"
    );
    let kim = info(&got).character.kim;
    assert_eq!(kim, before.kim - 2 * 5);
    let more = (kim / 80 + 1) as u16;
    let got = exchange(&mut r, &mut w, c2s::BUY, &client::buy(106, 8, 304, more)).await;
    assert_eq!(notice(&got), "Không đủ Kim để thực hiện");

    walk(&mut r, &mut w, TAILOR).await;
    // Cửa hàng 13 (trả bằng tiền khoá của game gốc) đã bỏ.
    let got = exchange(&mut r, &mut w, c2s::BUY, &client::buy(103, 13, 397, 1)).await;
    assert_eq!(notice(&got), "Không có cửa hàng này");
    let got = exchange(&mut r, &mut w, c2s::BUY, &client::buy(103, 5, 391, 1)).await;
    let ring = slots(&got)[0].1.clone().unwrap();
    assert_eq!((row(&ring), ring.element), ((306, 1, 0, false), 1));
    let got = exchange(&mut r, &mut w, c2s::BUY, &client::buy(103, 4, 140, 2)).await;
    assert_eq!(notice(&got), "Số lượng không chính xác!");
    let got = exchange(&mut r, &mut w, c2s::BUY, &client::buy(103, 4, 140, 1)).await;
    let robe = slots(&got)[0].1.clone().unwrap();
    assert_eq!((robe.item_id, robe.locked), (198, false));
    let got = exchange(&mut r, &mut w, c2s::EQUIP, &[robe.slot]).await;
    assert_eq!(notice(&got), "Áo Lụa chỉ dành cho nhân vật nữ");

    walk(&mut r, &mut w, ELDER).await;
    let got = exchange(&mut r, &mut w, c2s::KIM_MENU, &client::kim_menu(102)).await;
    let m = client::read_kim_menu(find(&got, s2c::KIM_MENU)).unwrap();
    assert_eq!(
        (m.name.as_str(), m.text.as_str()),
        ("Hương Lão Trần Bá", "Con muốn đổi gì.")
    );
    // Chủ game chọn (admin production 12/12); game gốc [Đo] 50.000 Xu. Chỉ còn một lựa chọn.
    assert_eq!(
        m.options,
        [(0, "50 Kim nhận 100.000 Xu".to_string(), 50, 0, 100_000)]
    );
    let got = exchange(
        &mut r,
        &mut w,
        c2s::KIM_EXCHANGE,
        &client::kim_exchange(102, 1),
    )
    .await;
    assert_eq!(notice(&got), "Không có lựa chọn này", "lựa chọn 1 đã bỏ");
    let got = exchange(
        &mut r,
        &mut w,
        c2s::KIM_EXCHANGE,
        &client::kim_exchange(102, 0),
    )
    .await;
    assert_eq!(notice(&got), "Bạn vừa nhận được 100.000 Xu");
    // Kim: 200 − 5 (Cẩn thận) − 10 (2 Bùa bảo vệ sơ cấp) − 50; Xu: phí 10, 10, 23, 410, 3 Hoàn Linh Dược 600,
    // nhẫn 270, Áo Lụa 240, rồi nhận 100.000.
    let c = info(&got).character;
    assert_eq!(
        (c.kim, c.xu),
        (
            135,
            200_000 - 10 - 10 - 23 - 410 - 600 - 270 - 240 + 100_000
        )
    );
    let got = exchange(&mut r, &mut w, c2s::KIM_MENU, &client::kim_menu(103)).await;
    assert_eq!(notice(&got), "Bà Tư Hạnh không đổi Kim");

    let bag = store.bag(id).await.unwrap();
    let at = |slot| bag.iter().find(|b| b.slot == slot).copied().unwrap();
    assert_eq!((at(0).plus, at(0).locked), (1, true));
    assert_eq!((at(5).item_id, at(5).plus, at(5).locked), (357, 1, true));
    assert_eq!((at(7).item_id, at(7).plus), (179, 0));
}

#[tokio::test]
async fn smith_shops_and_kim_exchange() {
    smith_flow(Arc::new(MemoryStore::default()), "smith_01", "PhapSuMot").await;
}

#[tokio::test]
async fn smith_shops_and_kim_exchange_on_postgres() {
    let Ok(url) = std::env::var("TEST_DATABASE_URL") else {
        eprintln!("bỏ qua: chưa đặt TEST_DATABASE_URL");
        return;
    };
    let pg = PgStore::connect(&url).await.unwrap();
    let tag = std::time::SystemTime::now()
        .duration_since(std::time::UNIX_EPOCH)
        .unwrap()
        .as_millis()
        % 100_000_000;
    smith_flow(Arc::new(pg), &format!("sm_{tag}"), &format!("Phu{tag}")).await;
}

#[tokio::test]
async fn a_bad_smith_packet_closes_the_connection() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store, world(), fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "smith_02", "PhapSuHai").await;
    let f = call(&mut r, &mut w, c2s::SMITH_SPLIT, &[2, 0]).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

/// Chế tạo → Đổi hệ trang bị, Ghép Nhẫn Luyện Ngục (gói 116, 117): hỏi giá, bắt đầu, túi đổi.
#[tokio::test]
async fn reelement_and_ring_merge() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(), fixed_day, |s| {
        s.with_layouts(Layouts::default()).with_seed(SEED)
    })
    .await;
    let (mut r, mut w) = new_player(addr, "smith_03", "PhapSuBa").await;
    let id = store.character("smith_03").await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(|p| {
                p.character.level = 60;
                let mut ring = item(0, 306, 1, 2, false); // Nhẫn Trơn +2 hệ Hỏa
                ring.element = 1;
                p.bag = vec![
                    ring,
                    item(1, 20, 3, 0, false), // Thủy Linh Châu ×3
                    item(2, 375, 1, 0, false),
                    item(3, 375, 1, 0, true),
                ];
            }),
        )
        .await
        .unwrap();
    let mut dice = Rng::new(SEED ^ 1);
    walk(&mut r, &mut w, SMITH).await;

    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_REELEMENT,
        &client::smith_slots(false, &[0]),
    )
    .await;
    let q = quote(&got);
    assert_eq!((q.job, q.ready), (4, false));
    assert_eq!(q.text, "Đổi hệ: Nhẫn Trơn +2 (hệ Hỏa)\nCần 1 Linh Châu");
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_REELEMENT,
        &client::smith_slots(false, &[0, 1]),
    )
    .await;
    assert!(quote(&got).ready);
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_REELEMENT,
        &client::smith_slots(true, &[0, 1]),
    )
    .await;
    let res = result(&got);
    assert_eq!((res.job, res.success), (4, true));
    assert_eq!(res.text, "Đổi hệ thành công! Nhẫn Trơn +2 thành hệ Thủy");
    assert_eq!(
        res.items.iter().map(row).collect::<Vec<_>>(),
        [(306, 1, 2, false), (20, 2, 0, false)]
    );

    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_RING_MERGE,
        &client::smith_slots(false, &[2, 3]),
    )
    .await;
    let q = quote(&got);
    // Chủ game chọn ghép nhẫn 70% (admin production 12/12; mặc định 50%).
    assert_eq!((q.job, q.ready, q.rate), (5, true, 70));
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_RING_MERGE,
        &client::smith_slots(true, &[2, 3]),
    )
    .await;
    let res = result(&got);
    assert_eq!(res.job, 5);
    let won = smith::roll(&mut dice) < 70;
    assert_eq!(res.success, won);
    let bag = store.bag(id).await.unwrap();
    let ids: Vec<_> = bag.iter().map(|b| (b.item_id, b.locked)).collect();
    if won {
        assert!(ids.contains(&(402, true)), "{ids:?}");
        assert!(!ids.iter().any(|&(i, _)| i == 375), "{ids:?}");
    } else {
        // Mất nhẫn khoá trước.
        assert!(
            ids.contains(&(375, false)) && !ids.contains(&(375, true)),
            "{ids:?}"
        );
    }
    let el = bag.iter().find(|b| b.slot == 0).unwrap().element;
    assert_eq!(el, 4);
}

/// Ghép bùa (gói 119): báo giá, thất bại trả lại 1 bùa, đủ 5 bùa chắc chắn thành công, bùa vào túi.
#[tokio::test]
async fn charm_merge_over_tcp() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(), fixed_day, |s| {
        s.with_layouts(Layouts::default()).with_seed(SEED)
    })
    .await;
    let (mut r, mut w) = new_player(addr, "smith_05", "PhapSuNam").await;
    let id = store.character("smith_05").await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(|p| p.bag = vec![item(0, 38, 9, 0, false), item(1, 618, 5, 0, true)]),
        )
        .await
        .unwrap();
    let mut dice = Rng::new(SEED ^ 1);
    walk(&mut r, &mut w, SMITH).await;
    let send = |start, picks: &[(u8, u16)]| client::smith_charm(start, picks);

    let got = exchange(&mut r, &mut w, c2s::SMITH_CHARM, &send(false, &[(0, 2)])).await;
    let q = quote(&got);
    assert_eq!((q.job, q.ready, q.rate), (9, true, 40));
    assert_eq!(
        q.text,
        "Ghép thành: Bùa bảo vệ thần cấp\nTỉ lệ thành công: 40%\nThất bại: mất 1 bùa, còn lại 1"
    );
    let got = exchange(&mut r, &mut w, c2s::SMITH_CHARM, &send(true, &[(0, 2)])).await;
    let res = result(&got);
    let won = smith::roll(&mut dice) < 40;
    assert_eq!((res.job, res.success), (9, won));
    let bag = store.bag(id).await.unwrap();
    let left = bag.iter().find(|b| b.item_id == 38).unwrap().qty;
    assert_eq!(left, if won { 7 } else { 8 });
    assert_eq!(bag.iter().any(|b| b.item_id == 816), won);

    let got = exchange(&mut r, &mut w, c2s::SMITH_CHARM, &send(true, &[(1, 5)])).await;
    let res = result(&got);
    assert!(res.success);
    assert_eq!(
        res.text,
        "Ghép thành công! Nhận được 1 Chuyển hoá trang bị siêu cấp"
    );
    let bag = store.bag(id).await.unwrap();
    assert!(bag.iter().any(|b| b.item_id == 830 && b.locked));
    assert!(bag.iter().all(|b| b.item_id != 618));
}

/// Tự chọn đá (gói 126): các viên server chọn cho tỉ lệ cao nhất, đá khoá trước; báo giá với đúng các viên đó cùng tỉ lệ. Túi
/// không có đá: Notice + Refused, không có gói SmithAutoStones.
#[tokio::test]
async fn auto_stones_over_tcp() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(), fixed_day, |s| {
        s.with_layouts(Layouts::default()).with_seed(SEED)
    })
    .await;
    let (mut r, mut w) = new_player(addr, "smith_auto", "TuChonDa").await;
    let id = store.character("smith_auto").await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(|p| {
                p.character.xu = 1_000;
                p.bag = vec![
                    item(0, 306, 1, 0, false),
                    item(1, stone(1), 20, 0, false),
                    item(2, stone(1), 20, 0, true),
                ];
            }),
        )
        .await
        .unwrap();
    walk(&mut r, &mut w, SMITH).await;
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_AUTO_STONES,
        &client::smith_auto_stones(0, false),
    )
    .await;
    let a = client::read_auto_stones(find(&got, s2c::SMITH_AUTO_STONES)).unwrap();
    assert_eq!(a.item, 0);
    assert!(a.best);
    assert_eq!(a.picks.len(), 1);
    assert_eq!(a.picks[0].0, 2, "đá khoá trước");
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_UPGRADE,
        &client::smith_upgrade(false, false, 0, None, &a.picks),
    )
    .await;
    let q = quote(&got);
    assert!(q.ready);
    assert_eq!(q.rate, a.rate);
    // Không đổi gì trong túi.
    assert_eq!(store.bag(id).await.unwrap().len(), 3);

    store
        .update_player(id, Box::new(|p| p.bag = vec![item(0, 306, 1, 0, false)]))
        .await
        .unwrap();
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_AUTO_STONES,
        &client::smith_auto_stones(0, false),
    )
    .await;
    assert_eq!(notice(&got), "Hành trang không có đá để nâng cấp");
    assert_eq!(
        client::request_refused(find(&got, s2c::REFUSED)),
        Some(c2s::SMITH_AUTO_STONES)
    );
    assert!(got.iter().all(|f| f.opcode != s2c::SMITH_AUTO_STONES));
}

/// Chế tạo → Linh thú (gói 118): Khai Linh, Tẩy Linh, Phóng sinh qua TCP; dòng Khai Linh nằm trong mã bốc của thú.
#[tokio::test]
async fn spirit_open_wash_release() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(), fixed_day, |s| {
        s.with_layouts(Layouts::default()).with_seed(SEED)
    })
    .await;
    let (mut r, mut w) = new_player(addr, "smith_04", "PhapSuBon").await;
    let id = store.character("smith_04").await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(|p| {
                p.bag = vec![
                    item(0, 423, 1, 0, false), // Thú cưng Slime
                    item(1, 717, 3, 0, false), // Khai Linh Đan ×3
                    item(2, 718, 2, 0, false), // Tẩy Linh Phù ×2
                    item(3, 719, 1, 0, false), // Định Linh Phù
                ];
            }),
        )
        .await
        .unwrap();
    walk(&mut r, &mut w, SMITH).await;
    let send = |job, start, slots: &[u8]| client::smith_spirit(start, job, slots, None);

    let got = exchange(&mut r, &mut w, c2s::SMITH_SPIRIT, &send(0, false, &[0, 1])).await;
    let q = quote(&got);
    assert_eq!((q.job, q.ready, q.rate), (6, true, 100));
    let got = exchange(&mut r, &mut w, c2s::SMITH_SPIRIT, &send(0, true, &[0, 1])).await;
    let res = result(&got);
    assert_eq!((res.job, res.success), (6, true));
    assert!(
        res.text
            .starts_with("Khai Linh thành công! Thú cưng Slime +1: thêm 3% "),
        "{}",
        res.text
    );
    let pet = |bag: &[game_core::model::BagItem]| *bag.iter().find(|b| b.item_id == 423).unwrap();
    let bag = store.bag(id).await.unwrap();
    assert_eq!(smith::spirit_level(pet(&bag).roll as u32), 1);
    assert_eq!(pet(&bag).plus, 1);
    assert_eq!(bag.iter().find(|b| b.slot == 1).unwrap().qty, 2);

    // Tẩy Linh có Định Linh Phù: hỏi giá trả các dòng chọn được, chọn dòng 0 thì thú giữ dòng đó (+1).
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_SPIRIT,
        &send(1, false, &[0, 2, 3]),
    )
    .await;
    let q = quote(&got);
    assert_eq!((q.job, q.ready), (7, false));
    assert!(
        q.text
            .ends_with("Chọn dòng Khai Linh giữ lại bằng Định Linh Phù"),
        "{}",
        q.text
    );
    assert_eq!(q.choices.len(), 1);
    assert!(
        q.choices[0].starts_with("3% ") && q.choices[0].ends_with(" (về +1)"),
        "{:?}",
        q.choices
    );
    let keep = |start| client::smith_spirit(start, 1, &[0, 2, 3], Some(0));
    let got = exchange(&mut r, &mut w, c2s::SMITH_SPIRIT, &keep(false)).await;
    let q = quote(&got);
    assert!(q.ready, "{}", q.text);
    assert_eq!(q.preview[0].plus, 1);
    let roll = pet(&store.bag(id).await.unwrap()).roll;
    let got = exchange(&mut r, &mut w, c2s::SMITH_SPIRIT, &keep(true)).await;
    let res = result(&got);
    assert!(
        res.text
            .starts_with("Tẩy Linh thành công! Thú cưng Slime +1 giữ 3% "),
        "{}",
        res.text
    );
    let bag = store.bag(id).await.unwrap();
    assert_eq!(pet(&bag).plus, 1);
    assert_eq!(
        smith::spirit_slots(pet(&bag).roll as u32),
        smith::spirit_keepable(&world(), 423, roll as u32)
    );
    assert!(bag.iter().all(|b| b.item_id != 719));

    let got = exchange(&mut r, &mut w, c2s::SMITH_SPIRIT, &send(1, true, &[0, 2])).await;
    let res = result(&got);
    assert_eq!(
        (res.job, res.text.as_str()),
        (7, "Tẩy Linh thành công! Thú cưng Slime về +0")
    );
    let p = pet(&store.bag(id).await.unwrap());
    assert_eq!((p.roll, p.plus), (0, 0));

    let got = exchange(&mut r, &mut w, c2s::SMITH_SPIRIT, &send(2, false, &[0])).await;
    let q = quote(&got);
    assert_eq!((q.job, q.ready), (8, true));
    assert_eq!(
        q.text,
        "Phóng sinh: Thú cưng Slime\nThú cưng sẽ mất hẳn\nKhông nhận lại gì"
    );
    let got = exchange(&mut r, &mut w, c2s::SMITH_SPIRIT, &send(2, true, &[0])).await;
    assert_eq!(result(&got).text, "Đã phóng sinh Thú cưng Slime");
    assert!(store
        .bag(id)
        .await
        .unwrap()
        .iter()
        .all(|b| b.item_id != 423));
}

/// Chế tạo → Tẩy cánh, cải trang (gói 124): dòng bốc lại, cấp + giữ nguyên.
#[tokio::test]
async fn wash_wing_and_costume() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(), fixed_day, |s| {
        s.with_layouts(Layouts::default()).with_seed(SEED)
    })
    .await;
    let (mut r, mut w) = new_player(addr, "smith_05", "PhapSuNam").await;
    let id = store.character("smith_05").await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(|p| {
                p.bag = vec![
                    item(0, 396, 1, 9, false),
                    item(1, 799, 1, 12, true),
                    item(2, 831, 2, 0, false),
                    item(3, 832, 1, 0, false),
                ];
                p.bag[0].roll = 7;
                p.bag[1].roll = 7;
            }),
        )
        .await
        .unwrap();
    walk(&mut r, &mut w, SMITH).await;
    let send = client::smith_slots;

    let got = exchange(&mut r, &mut w, c2s::SMITH_GEAR_WASH, &send(false, &[])).await;
    let q = quote(&got);
    assert_eq!((q.job, q.ready), (10, false));
    assert!(
        q.text.starts_with("Tẩy chỉ số: 1 cánh và 1 Tẩy Vũ Phù"),
        "{}",
        q.text
    );
    let got = exchange(&mut r, &mut w, c2s::SMITH_GEAR_WASH, &send(false, &[0, 3])).await;
    assert_eq!(quote(&got).text, "Cánh Quỷ +9 dùng Tẩy Vũ Phù");
    let got = exchange(&mut r, &mut w, c2s::SMITH_GEAR_WASH, &send(false, &[0, 2])).await;
    let q = quote(&got);
    assert_eq!((q.job, q.ready, q.rate), (10, true, 100));
    assert_eq!(q.preview[0].plus, 9);

    let mut rolls = [7, 7];
    for (slots, name) in [
        ([0, 2], "Cánh Quỷ +9"),
        ([0, 2], "Cánh Quỷ +9"),
        ([1, 3], "Thuyền Trưởng Hải Tặc +12"),
    ] {
        let got = exchange(&mut r, &mut w, c2s::SMITH_GEAR_WASH, &send(true, &slots)).await;
        let res = result(&got);
        assert_eq!((res.job, res.success), (10, true));
        assert!(
            res.text.starts_with(&format!("Tẩy thành công! {name}: ")),
            "{}",
            res.text
        );
        let bag = store.bag(id).await.unwrap();
        let b = bag.iter().find(|b| b.slot == slots[0]).unwrap();
        let last = &mut rolls[usize::from(slots[0])];
        assert!(b.roll != 0 && b.roll != *last, "mã bốc mới: {}", b.roll);
        *last = b.roll;
    }
    let bag = store.bag(id).await.unwrap();
    let left: Vec<_> = bag.iter().map(|b| (b.item_id, b.plus, b.locked)).collect();
    assert_eq!(left, [(396, 9, false), (799, 12, true)]);
    // Hết phù thì từ chối, món không đổi.
    exchange(&mut r, &mut w, c2s::SMITH_GEAR_WASH, &send(true, &[0, 2])).await;
    assert_eq!(store.bag(id).await.unwrap(), bag);
}

/// Bảo thạch (gói 125, giao thức 21): đục lỗ → khảm → nâng sao → tháo; báo giá lặp lại số lần hỏi, bản ghi món có đuôi đá.
#[tokio::test]
async fn gem_drill_inlay_star_unsocket() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(), fixed_day, |s| {
        s.with_layouts(Layouts::default()).with_seed(SEED)
    })
    .await;
    let (mut r, mut w) = new_player(addr, "smith_gem", "PhapSuDa").await;
    let id = store.character("smith_gem").await.unwrap().unwrap().id;
    store
        .update_player(
            id,
            Box::new(|p| {
                let c = &mut p.character;
                (c.level, c.xu, c.kim) = (60, 200_000, 50);
                p.bag = vec![
                    item(0, 179, 1, 0, false), // Giáp Đại Tướng +0, chưa khoá
                    item(1, 910, 5, 0, false), // Búa Đục Lỗ ×5
                    item(2, 904, 1, 3, false), // Bảo Thạch Tấn Công cấp 3
                    item(3, 912, 3, 0, false), // Đá Tăng Sao ×3
                ];
            }),
        )
        .await
        .unwrap();
    walk(&mut r, &mut w, SMITH).await;
    let gem = |start, job, seq, item, target, hole, picks: &[(u8, u16)]| {
        client::smith_gem(start, job, seq, item, target, hole, (0, false), picks)
    };
    // Giá đã thấy lấy từ báo giá (app gửi lại đúng số này khi làm).
    let seen = |q: &client::QuoteInfo| Some((q.fee, q.kim, q.rate, q.materials.clone().unwrap()));

    // Đục lỗ: hỏi giá có số lần hỏi, xem trước món có 1 lỗ.
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_GEM,
        &gem(None, 11, 41, Some(0), None, None, &[(1, 1)]),
    )
    .await;
    let q = quote(&got);
    assert_eq!(
        (q.job, q.ready, q.rate, q.fee, q.seq),
        (11, true, 100, 10_000, Some(41))
    );
    // Búa Đục Lỗ (910) cấp 0, 1 cái.
    assert_eq!(q.materials, Some(vec![(910, 0, 1)]));
    assert_eq!(q.preview[0].gems.holes, 1);
    assert!(q.preview[0].locked);
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_GEM,
        &gem(seen(&q), 11, 42, Some(0), None, None, &[(1, 1)]),
    )
    .await;
    let res = result(&got);
    assert_eq!((res.job, res.success), (11, true));
    assert_eq!(res.text, "Giáp Đại Tướng đã đục lỗ thứ 1");
    assert_eq!((res.items[0].gems.holes, res.items[0].locked), (1, true));

    // Khảm viên Tấn Công cấp 3 vào lỗ trống đầu tiên.
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_GEM,
        &gem(None, 13, 43, Some(0), Some(2), None, &[]),
    )
    .await;
    let q = quote(&got);
    assert_eq!((q.job, q.ready, q.fee, q.seq), (13, true, 15_000, Some(43)));
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_GEM,
        &gem(seen(&q), 13, 44, Some(0), Some(2), None, &[]),
    )
    .await;
    let res = result(&got);
    assert_eq!((res.job, res.success), (13, true));
    assert_eq!(res.items[0].gems.at(0), Some((5, 3)));
    // Khảm xong món có thêm 6 tấn công (Tấn Công cấp 3), dòng mới vì giáp không có tấn công.
    assert!(
        res.items[0].stats.contains(&(5, 6)),
        "{:?}",
        res.items[0].stats
    );

    // Nâng sao 1 (1 Đá Tăng Sao). Chưa đặt đá vào ô thì chưa làm được (không tự lấy trong túi), như game gốc.
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_GEM,
        &gem(None, 12, 45, Some(0), None, None, &[]),
    )
    .await;
    let q = quote(&got);
    assert_eq!((q.job, q.ready), (12, false));
    assert!(
        q.text.contains("Đặt 1 Đá Tăng Sao vào ô rồi bấm Bắt đầu"),
        "{}",
        q.text
    );
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_GEM,
        &gem(None, 12, 45, Some(0), None, None, &[(3, 1)]),
    )
    .await;
    let q = quote(&got);
    assert_eq!((q.job, q.ready, q.fee), (12, true, 10_000));
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_GEM,
        &gem(seen(&q), 12, 50, Some(0), None, None, &[(3, 1)]),
    )
    .await;
    let res = result(&got);
    assert_eq!(
        (res.job, res.success, res.items[0].gems.stars),
        (12, true, 1)
    );

    // Tháo lỗ 1: 3 Kim, viên đá về túi khoá.
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_GEM,
        &gem(None, 14, 46, Some(0), None, Some(0), &[]),
    )
    .await;
    let q = quote(&got);
    assert_eq!(
        (q.job, q.ready, q.kim, q.seq, q.materials),
        (14, true, 3, Some(46), Some(vec![]))
    );
    // Giá app gửi khác giá hiện tại (admin vừa đổi bảng Kim tháo, app chưa nhận GemRules mới): từ chối, không trừ gì.
    let before = (store.bag(id).await.unwrap(), {
        let c = store.character("smith_gem").await.unwrap().unwrap();
        (c.xu, c.kim)
    });
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_GEM,
        &gem(
            Some((0, 2, 100, vec![])),
            14,
            47,
            Some(0),
            None,
            Some(0),
            &[],
        ),
    )
    .await;
    assert_eq!(
        notice(&got),
        "Giá vừa thay đổi, xem lại giá mới rồi bấm lại"
    );
    assert!(!opcodes(&got).contains(&s2c::SMITH_RESULT));
    // Gửi lại luật hiện tại: app đang giữ luật cũ thì tính lại được giá Tháo.
    assert!(
        opcodes(&got).contains(&s2c::GEM_RULES),
        "{:?}",
        opcodes(&got)
    );
    let c = store.character("smith_gem").await.unwrap().unwrap();
    assert_eq!((store.bag(id).await.unwrap(), (c.xu, c.kim)), before);
    let got = exchange(
        &mut r,
        &mut w,
        c2s::SMITH_GEM,
        &gem(
            Some((0, 3, 100, vec![])),
            14,
            48,
            Some(0),
            None,
            Some(0),
            &[],
        ),
    )
    .await;
    let res = result(&got);
    assert_eq!((res.job, res.success), (14, true));
    assert_eq!(res.items[0].gems.at(0), None);
    assert!(
        res.items.iter().any(|b| row(b) == (904, 1, 3, true)),
        "{:?}",
        res.items
    );

    let c = store.character("smith_gem").await.unwrap().unwrap();
    assert_eq!((c.xu, c.kim), (200_000 - 10_000 - 15_000 - 10_000, 47));
    let bag = store.bag(id).await.unwrap();
    let gear = bag.iter().find(|b| b.slot == 0).unwrap();
    assert_eq!(
        (gear.gems.holes, gear.gems.stars, gear.gems.at(0)),
        (1, 1, None)
    );
    assert!(gear.locked);
    let left: Vec<_> = bag
        .iter()
        .map(|b| (b.item_id, b.qty, b.plus, b.locked))
        .collect();
    assert!(
        left.contains(&(910, 4, 0, false)) && left.contains(&(912, 2, 0, false)),
        "{left:?}"
    );

    // Sai bố cục (việc 10 không phải việc Bảo thạch): server cắt kết nối, không đổi gì.
    let bad = client::smith_gem(
        Some((0, 0, 100, vec![])),
        10,
        49,
        Some(0),
        None,
        None,
        (0, false),
        &[],
    );
    client::write_frame(&mut w, c2s::SMITH_GEM, &bad)
        .await
        .unwrap();
    while client::read_frame(&mut r).await.is_ok() {}
    assert_eq!(store.bag(id).await.unwrap(), bag);
}
