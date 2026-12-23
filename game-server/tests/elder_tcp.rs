//! Hương Lão Trần Bá qua TCP, hai dòng còn lại của menu gốc (`docs/rules/npc-menu.md#dòng-server-tự-làm`): Mã quà tặng
//! mở tab Giftcode (GiftCodeOpen, như `s2c/1224` của game gốc), Nhiệm vụ hàng ngày là menu con trong cùng hộp thoại
//! (như `s2c/57`), chọn là Nhận, Hoàn thành hay Hủy ngay (`docs/rules/daily.md`). Lần bấm nào cũng có một gói tắt hộp
//! chờ của client (NpcSay, Notice hay NpcClose).

mod common;

use std::sync::Arc;

use common::*;
use game_core::daily::DailyKind;
use game_core::data::{Catalog, Start};
use game_protocol::{c2s, s2c, Frame};
use game_server::client::{self, daily::QuestInfo};
use game_storage::{MemoryStore, Store};

type Rows = Vec<(u8, String)>;
type Io = (
    tokio::net::tcp::OwnedReadHalf,
    tokio::net::tcp::OwnedWriteHalf,
);

fn rows(labels: &[&str]) -> Rows {
    labels
        .iter()
        .enumerate()
        .map(|(i, l)| (i as u8, l.to_string()))
        .collect()
}

/// Bản đi kèm, nhân vật mới đứng cạnh Hương Lão (M1, 336, 576); nhiệm vụ ngày chỉ bật Sử dụng vật phẩm (116, mục tiêu 3).
fn world() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.welfare = Default::default();
    // Đợt Lật hình của chủ game (admin production 12/12) có mốc: bỏ để không có gói LuckyMilestones sau EnterGame, test
    // đọc đúng từng gói.
    cat.lucky_flip.milestones.clear();
    cat.start = Start {
        map: 1,
        x: 336,
        y: 576,
    };
    for q in &mut cat.daily.quests {
        q.enabled = q.kind == DailyKind::UseItem;
    }
    cat
}

fn say(got: &[Frame]) -> (String, Rows) {
    assert_eq!(opcodes(got), [s2c::NPC_SAY], "chỉ một NpcSay");
    let (npc, name, text, buttons) = client::npc_say(&got[0].payload).unwrap();
    assert_eq!((npc, name.as_str()), (102, "Hương Lão Trần Bá"));
    (text, buttons)
}

fn notice(got: &[Frame]) -> String {
    client::notice(find(got, s2c::NOTICE)).unwrap()
}

fn quest(got: &[Frame]) -> QuestInfo {
    client::daily::read_quest(find(got, s2c::DAILY_QUEST)).unwrap()
}

async fn choose(c: &mut Io, row: u8) -> Vec<Frame> {
    exchange(
        &mut c.0,
        &mut c.1,
        c2s::NPC_CHOOSE,
        &client::choose(102, row),
    )
    .await
}

/// Nói chuyện với Hương Lão rồi bấm dòng `row` của menu gốc.
async fn open(c: &mut Io, row: u8) -> Vec<Frame> {
    let got = exchange(&mut c.0, &mut c.1, c2s::TALK_NPC, &client::talk(102)).await;
    let (_, buttons) = say(&got);
    assert_eq!(
        buttons,
        rows(&[
            "Mã quà tặng",
            "Đổi Kim",
            "Nhiệm vụ hàng ngày",
            "Điểm năng động"
        ])
    );
    choose(c, row).await
}

/// Mở Nhiệm vụ hàng ngày: lời "đã nhận N/3" và các nút.
async fn daily_menu(c: &mut Io, taken: u8) -> Rows {
    let (text, buttons) = say(&open(c, 2).await);
    assert_eq!(
        text,
        format!("Hôm nay con đã nhận {taken}/3 nhiệm vụ hàng ngày.")
    );
    buttons
}

async fn set(
    store: &Arc<dyn Store>,
    user: &str,
    f: impl FnOnce(&mut game_core::model::Player) + Send + 'static,
) {
    let id = store.character(user).await.unwrap().unwrap().id;
    store.update_player(id, Box::new(f)).await.unwrap();
}

#[tokio::test]
async fn elder_opens_the_gift_code_tab_and_the_daily_menu() {
    let store: Arc<dyn Store> = Arc::new(MemoryStore::default());
    let addr = start(store.clone(), world(), fixed_day, |s| s).await;
    let mut c: Io = new_player(addr, "elder_gift", "LaoQua").await;
    set(&store, "elder_gift", |p| p.character.level = 31).await;

    // Mã quà tặng: GiftCodeOpen rỗng, rồi NpcClose; menu đã đóng nên bấm lại chỉ còn NpcClose.
    let got = open(&mut c, 0).await;
    assert_eq!(opcodes(&got), [s2c::GIFT_CODE_OPEN, s2c::NPC_CLOSE]);
    assert!(got[0].payload.is_empty());
    assert_eq!(opcodes(&choose(&mut c, 0).await), [s2c::NPC_CLOSE]);

    // Nhiệm vụ hàng ngày: chưa giữ nhiệm vụ thì một nút Nhận; nút ngoài menu thì NpcClose, menu vẫn mở.
    assert_eq!(daily_menu(&mut c, 0).await, rows(&["Nhận nhiệm vụ"]));
    assert_eq!(opcodes(&choose(&mut c, 3).await), [s2c::NPC_CLOSE]);
    let got = choose(&mut c, 0).await;
    assert_eq!(opcodes(&got), [s2c::NOTICE, s2c::DAILY_QUEST]);
    assert_eq!(notice(&got), "Nhận nhiệm vụ hàng ngày thành công.");
    assert_eq!(
        quest(&got),
        QuestInfo::Quest {
            id: 116,
            name: "Sử dụng vật phẩm".into(),
            text: "Sử dụng %d vật phẩm trong trận đấu".into(),
            progress: 0,
            target: 3
        }
    );
    // Menu đóng sau khi chọn: bấm lại không nhận thêm.
    assert_eq!(opcodes(&choose(&mut c, 0).await), [s2c::NPC_CLOSE]);

    // Đang giữ, chưa xong: chỉ Hủy. Đủ tiến độ: Hoàn thành đứng trước Hủy.
    assert_eq!(
        daily_menu(&mut c, 1).await,
        rows(&["Hủy nhiệm vụ hiện tại"])
    );
    set(&store, "elder_gift", |p| {
        p.daily.quest.as_mut().unwrap().progress = 3;
    })
    .await;
    assert_eq!(
        daily_menu(&mut c, 1).await,
        rows(&["Hoàn thành nhiệm vụ", "Hủy nhiệm vụ hiện tại"])
    );
    // Hoàn thành: không có lời báo như game gốc (NP1), nên NpcClose tắt hộp chờ.
    let got = choose(&mut c, 0).await;
    assert_eq!(
        opcodes(&got),
        [s2c::DAILY_QUEST, s2c::CHARACTER_INFO, s2c::NPC_CLOSE]
    );
    let QuestInfo::Done { name, rewards } = quest(&got) else {
        panic!("không phải DailyQuest vừa trả: {:?}", quest(&got));
    };
    assert_eq!(name, "Sử dụng vật phẩm");
    assert_eq!(rewards.len(), 2, "{rewards:?}");
    let c1 = store.character("elder_gift").await.unwrap().unwrap();
    assert!(c1.xu_khoa > 0, "Xu khóa thưởng");

    // Nhận lượt hai rồi Hủy: DailyQuest không giữ, lời báo; hủy vẫn tính lượt.
    assert_eq!(daily_menu(&mut c, 1).await, rows(&["Nhận nhiệm vụ"]));
    choose(&mut c, 0).await;
    assert_eq!(
        daily_menu(&mut c, 2).await,
        rows(&["Hủy nhiệm vụ hiện tại"])
    );
    let got = choose(&mut c, 0).await;
    assert_eq!(opcodes(&got), [s2c::NOTICE, s2c::DAILY_QUEST]);
    assert_eq!(notice(&got), "Hủy nhiệm vụ thành công");
    assert_eq!(quest(&got), QuestInfo::None);

    // Lượt ba, hủy; lượt thứ tư bị từ chối bằng Notice, không đổi gì.
    daily_menu(&mut c, 2).await;
    choose(&mut c, 0).await;
    daily_menu(&mut c, 3).await;
    choose(&mut c, 0).await;
    assert_eq!(daily_menu(&mut c, 3).await, rows(&["Nhận nhiệm vụ"]));
    let got = choose(&mut c, 0).await;
    assert_eq!(opcodes(&got), [s2c::NOTICE, s2c::REFUSED]);
    assert_eq!(
        notice(&got),
        "Hôm nay con đã nhận đủ 3/3 nhiệm vụ hàng ngày."
    );

    // Đi xa rồi bấm dòng của menu nhiệm vụ: báo lại gần, không làm gì.
    daily_menu(&mut c, 3).await;
    let got = exchange(&mut c.0, &mut c.1, c2s::MOVE, &client::move_to(900, 576)).await;
    assert!(got.is_empty(), "Move bị từ chối: {:?}", opcodes(&got));
    let got = choose(&mut c, 0).await;
    assert_eq!(opcodes(&got), [s2c::NOTICE]);
    assert_eq!(notice(&got), "Hãy lại gần Hương Lão Trần Bá để nói chuyện");
}
