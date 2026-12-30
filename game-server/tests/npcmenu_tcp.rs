//! Hộp thoại NPC có menu qua TCP (`docs/rules/npc-menu.md`): TalkNpc gửi lời và nút của menu gốc, NpcChoose mở menu
//! con trong cùng hộp thoại, việc chưa có thì báo, nút OK hay nút không thuộc menu đang mở thì chỉ trả NpcClose. Lần
//! nào cũng có đúng một gói trả lời để client tắt hộp "Vui lòng chờ...".

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::{Catalog, Start};
use game_core::npc_menu::{OffRow, BACK};
use game_protocol::{c2s, s2c};
use game_server::client;
use game_storage::MemoryStore;

type Rows = Vec<(u8, String)>;

fn rows(labels: &[&str]) -> Rows {
    labels
        .iter()
        .enumerate()
        .map(|(i, l)| (i as u8, l.to_string()))
        .collect()
}

#[tokio::test]
async fn npc_menu_over_tcp() {
    let mut cat = Catalog::sample();
    cat.start = Start {
        map: 1,
        x: 1200,
        y: 400,
    };
    let addr = start(Arc::new(MemoryStore::default()), cat, fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "menu_an", "MenuAn").await;

    // Chưa mở hộp thoại nào: không làm gì, chỉ NpcClose.
    let got = exchange(&mut r, &mut w, c2s::NPC_CHOOSE, &client::choose(102, 0)).await;
    assert_eq!(opcodes(&got), [s2c::NPC_CLOSE]);

    let got = exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(102)).await;
    let (npc, name, text, buttons) = client::npc_say(find(&got, s2c::NPC_SAY)).unwrap();
    assert_eq!((npc, name.as_str()), (102, "Hương Lão Trần Bá"));
    assert_eq!(
        text,
        "Chào mừng con đến với Thanh Khê\nNếu cần gì hãy tới tìm ta."
    );
    assert_eq!(buttons, rows(&["Mã quà tặng", "Đổi Kim"]));

    // Nút của NPC khác, nút không có: NpcClose, menu vẫn mở.
    for (npc, row) in [(1, 0), (102, 2)] {
        let got = exchange(&mut r, &mut w, c2s::NPC_CHOOSE, &client::choose(npc, row)).await;
        assert_eq!(opcodes(&got), [s2c::NPC_CLOSE], "{npc}/{row}");
    }

    // Menu con: lời riêng, nút mới.
    let got = exchange(&mut r, &mut w, c2s::NPC_CHOOSE, &client::choose(102, 1)).await;
    assert_eq!(opcodes(&got), [s2c::NPC_SAY]);
    let (npc, _, text, buttons) = client::npc_say(&got[0].payload).unwrap();
    assert_eq!((npc, text.as_str()), (102, "Con muốn đổi gì."));
    assert_eq!(buttons, rows(&["50 Kim nhận 50.000 Xu"]));

    // Việc chưa có: báo, đóng menu; bấm lại chỉ còn NpcClose.
    let got = exchange(&mut r, &mut w, c2s::NPC_CHOOSE, &client::choose(102, 0)).await;
    assert_eq!(opcodes(&got), [s2c::NOTICE]);
    assert_eq!(
        client::notice(&got[0].payload).as_deref(),
        Some("50 Kim nhận 50.000 Xu: chức năng này chưa mở.")
    );
    let got = exchange(&mut r, &mut w, c2s::NPC_CHOOSE, &client::choose(102, 1)).await;
    assert_eq!(opcodes(&got), [s2c::NPC_CLOSE]);

    // Nói chuyện lại thì về menu gốc.
    let got = exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(102)).await;
    let (_, _, _, buttons) = client::npc_say(find(&got, s2c::NPC_SAY)).unwrap();
    assert_eq!(buttons.len(), 2);

    // Đi xa khỏi NPC rồi bấm: báo lại gần, đóng menu.
    let got = exchange(&mut r, &mut w, c2s::MOVE, &client::move_to(1310, 400)).await;
    assert!(got.is_empty(), "Move bị từ chối: {:?}", opcodes(&got));
    let got = exchange(&mut r, &mut w, c2s::NPC_CHOOSE, &client::choose(102, 1)).await;
    assert_eq!(opcodes(&got), [s2c::NOTICE]);
    assert_eq!(
        client::notice(&got[0].payload).as_deref(),
        Some("Hãy lại gần Hương Lão Trần Bá để nói chuyện")
    );
    let got = exchange(&mut r, &mut w, c2s::NPC_CHOOSE, &client::choose(102, 1)).await;
    assert_eq!(opcodes(&got), [s2c::NPC_CLOSE]);

    // Gói sai bố cục: lỗi.
    let f = call(&mut r, &mut w, c2s::NPC_CHOOSE, &[0, 0, 0, 102]).await;
    assert_eq!(f.opcode, s2c::ERROR);
}

/// Dữ liệu thật, đứng ở Thợ Rèn, với các nút `off` bị tắt.
fn at_the_smith(off: &[&str]) -> Catalog {
    let mut cat = Catalog::builtin();
    cat.start = Start {
        map: 1,
        x: 712,
        y: 512,
    };
    cat.npc_menu.off = off
        .iter()
        .map(|l| OffRow {
            npc: 161,
            label: l.to_string(),
        })
        .collect();
    cat
}

#[tokio::test]
async fn the_back_row_returns_to_the_parent_menu() {
    let store = Arc::new(MemoryStore::default());
    let addr = start(store, at_the_smith(&[]), fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "menu_ba", "MenuBa").await;
    let mut seen = Vec::new();
    exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(161)).await;
    // Chế tạo → Chế tạo trang bị → quay lại → quay lại.
    for row in [3, 0, BACK, BACK] {
        let got = exchange(&mut r, &mut w, c2s::NPC_CHOOSE, &client::choose(161, row)).await;
        assert_eq!(opcodes(&got), [s2c::NPC_SAY]);
        seen.push(client::npc_say(&got[0].payload).unwrap().3.remove(0).1);
    }
    assert_eq!(
        seen,
        [
            "Chế tạo trang bị",
            "Nón",
            "Chế tạo trang bị",
            "Nâng cấp [Thường]"
        ]
    );
    // Ở menu gốc thì không còn chỗ lùi: đóng.
    let got = exchange(&mut r, &mut w, c2s::NPC_CHOOSE, &client::choose(161, BACK)).await;
    assert_eq!(opcodes(&got), [s2c::NPC_CLOSE]);
}

#[tokio::test]
async fn an_off_button_is_not_shown_and_its_packets_are_refused() {
    let store = Arc::new(MemoryStore::default());
    let off = [
        "Luyện đá",
        "Bảo thạch",
        "Nâng cấp [Cẩn thận]",
        "Chế Băng Kiếm",
    ];
    let cat = at_the_smith(&off);
    let ice = cat.crafts.iter().find(|c| c.group == 2).unwrap().id;
    let gear = cat.crafts.iter().find(|c| c.group == 0).unwrap().id;
    let addr = start(store, cat, fixed_day, |s| s).await;
    let (mut r, mut w) = new_player(addr, "menu_ca", "MenuCa").await;
    let got = exchange(&mut r, &mut w, c2s::TALK_NPC, &client::talk(161)).await;
    let (_, _, _, buttons) = client::npc_say(find(&got, s2c::NPC_SAY)).unwrap();
    let labels: Vec<&str> = buttons.iter().map(|b| b.1.as_str()).collect();
    assert_eq!(
        labels,
        [
            "Nâng cấp [Thường]",
            "Chế tạo",
            "Trang bị",
            "Linh thú & cánh"
        ]
    );
    // Bấm nút vừa tắt (menu cũ còn trên màn).
    let got = exchange(&mut r, &mut w, c2s::NPC_CHOOSE, &client::choose(161, 2)).await;
    assert_eq!(opcodes(&got), [s2c::NOTICE]);
    let closed = |label: &str| Some(format!("{label}: chức năng này chưa mở."));
    assert_eq!(client::notice(&got[0].payload), closed("Luyện đá"));

    // Gửi thẳng gói, cả hỏi giá lẫn làm: báo và từ chối.
    let upgrade = |start: bool, careful: bool| client::smith_upgrade(start, careful, 0, None, &[]);
    let mut craft = ice.to_be_bytes().to_vec();
    craft.extend([0, 1]);
    for (op, body, label) in [
        (c2s::SMITH_FUSE, client::smith_fuse(false, &[]), "Luyện đá"),
        (c2s::SMITH_FUSE, client::smith_fuse(true, &[]), "Luyện đá"),
        (
            c2s::SMITH_UPGRADE,
            upgrade(false, true),
            "Nâng cấp [Cẩn thận]",
        ),
        (
            c2s::SMITH_UPGRADE,
            upgrade(true, true),
            "Nâng cấp [Cẩn thận]",
        ),
        (c2s::SMITH_AUTO_STONES, vec![0, 1], "Nâng cấp [Cẩn thận]"),
        (
            c2s::SMITH_GEM,
            vec![0, 11, 0, 1, 255, 255, 255, 0, 0, 0],
            "Đục lỗ",
        ),
        (c2s::CRAFT, craft, "Chế Băng Kiếm"),
    ] {
        let got = exchange(&mut r, &mut w, op, &body).await;
        assert_eq!(
            client::notice(find(&got, s2c::NOTICE)),
            closed(label),
            "{op}"
        );
        assert!(!opcodes(&got).contains(&s2c::SMITH_QUOTE), "{op}");
    }
    // Việc còn mở vẫn chạy như cũ.
    let got = exchange(&mut r, &mut w, c2s::SMITH_UPGRADE, &upgrade(false, false)).await;
    assert!(opcodes(&got).contains(&s2c::SMITH_QUOTE));
    let mut craft = gear.to_be_bytes().to_vec();
    craft.extend([0, 1]);
    let got = exchange(&mut r, &mut w, c2s::CRAFT, &craft).await;
    let said = client::notice(find(&got, s2c::NOTICE)).unwrap();
    assert!(!said.contains("chưa mở"), "{said}");
}
