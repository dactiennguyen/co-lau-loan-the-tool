//! Hộp thoại NPC có menu qua TCP (`docs/rules/npc-menu.md`): TalkNpc gửi lời và nút của menu gốc, NpcChoose mở menu
//! con trong cùng hộp thoại, việc chưa có thì báo, nút OK hay nút không thuộc menu đang mở thì chỉ trả NpcClose. Lần
//! nào cũng có đúng một gói trả lời để client tắt hộp "Vui lòng chờ...".

mod common;

use std::sync::Arc;

use common::*;
use game_core::data::{Catalog, Start};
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
    let (mut r, mut w) = new_player(addr, "menu_an", "Menu An").await;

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
    assert_eq!(buttons, rows(&["Mã quà tặng", "Đổi lượng"]));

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
    assert_eq!(
        buttons,
        rows(&["50 lượng nhận 50.000 Xu", "50 lượng nhận 55.000 Xu khóa"])
    );

    // Việc chưa có: báo, đóng menu; bấm lại chỉ còn NpcClose.
    let got = exchange(&mut r, &mut w, c2s::NPC_CHOOSE, &client::choose(102, 1)).await;
    assert_eq!(opcodes(&got), [s2c::NOTICE]);
    assert_eq!(
        client::notice(&got[0].payload).as_deref(),
        Some("50 lượng nhận 55.000 Xu khóa: chức năng này chưa mở.")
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
