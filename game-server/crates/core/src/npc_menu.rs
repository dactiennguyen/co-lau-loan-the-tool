//! Hộp thoại NPC có menu (`docs/rules/npc-menu.md`), như `s2c/57` / `c2s/57` của game gốc: NpcSay mang lời và các nút;
//! bấm nút thì client gửi NpcChoose (mã NPC, mã dòng); nút có menu con thì server gửi NpcSay mới với các nút của menu
//! con, client vẽ lại nút trong cùng hộp thoại. Server nhớ một menu đang mở cho mỗi kết nối, gói NpcChoose không nói
//! tầng nào. Hàm ở đây không đổi `Player`.

mod config;

pub use config::{problems, NpcMenuRules, OffRow, OFF_MAX};

use crate::action::{CommonError, CommonNotice};
use crate::data::{Catalog, MenuRow, NpcDef, TALK_RANGE};

/// Nút duy nhất của hộp thoại không có menu (lời nhiệm vụ, NPC chỉ chào).
pub const OK: &str = "OK";

/// Mã dòng "quay lại": NpcChoose với mã này đưa về menu cha (menu con khai trong dữ liệu) hay menu gốc của NPC. Không
/// trùng nút nào (`MENU_ROWS_MAX` = 20).
pub const BACK: u8 = u8::MAX;

/// Một nút gửi xuống client: `(mã dòng, chữ)`.
pub type Row = (u8, String);

/// Menu đang mở của một kết nối.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Open {
    pub npc: u32,
    /// Mã dòng đã chọn ở từng tầng (rỗng là menu gốc). `None`: hộp chỉ có nút OK (lời nhiệm vụ).
    pub path: Option<Vec<u8>>,
    /// Menu server dựng theo người chơi (không khai trong `[[npc.menu]]`); có thì nút của menu này do server làm.
    pub dynamic: Option<Dynamic>,
}

impl Open {
    /// Menu khai trong dữ liệu ở `path`.
    pub fn at(npc: u32, path: Option<Vec<u8>>) -> Open {
        Open {
            npc,
            path,
            dynamic: None,
        }
    }
}

/// Menu con server dựng (docs/rules/npc-menu.md#dòng-server-tự-làm).
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum Dynamic {
    /// Đổi Kim: lựa chọn (`shops::Exchange::option`) của từng nút theo mã dòng, và tỉ giá lúc gửi menu (admin đổi
    /// xen giữa thì không đổi theo tỉ giá người chơi chưa thấy).
    Kim {
        options: Vec<u8>,
        rates: crate::shops::ExchangeRules,
    },
    /// Điểm năng động: Đổi Xu, các dòng Đổi vật phẩm `items` (như cấu hình lúc gửi menu: admin sửa xen giữa thì không đổi
    /// theo dòng người chơi chưa thấy), Cách tính điểm, Đóng (`activity::row`).
    Activity {
        items: Vec<crate::activity::ActivityItem>,
    },
    /// Nhiệm vụ hàng ngày: việc DailyAction (`daily::ACCEPT`, `COMPLETE`, `CANCEL`) của từng nút theo mã dòng, như
    /// `daily::Menu::actions` lúc gửi menu.
    Daily { actions: Vec<u8> },
    /// NPC của Sự kiện Noel: nút theo `snow::menu` (docs/rules/snow.md#npc).
    Snow,
}

/// Dòng lá server tự làm thay cho báo "chưa mở".
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Action {
    /// "Đổi Kim" của NPC trong `[kim_exchange]`: menu con là các dòng đổi, chọn là đổi ngay.
    Kim,
    /// Dòng `label` của NPC trong `[activity]`: menu Điểm năng động.
    Activity,
    /// "Mã quà tặng": client mở cửa sổ Phúc lợi ở tab Giftcode (GiftCodeOpen, như `s2c/1224` của game gốc).
    GiftCode,
    /// "Nhiệm vụ hàng ngày" của NPC trong `[daily]`: menu nhiệm vụ ngày trong cùng hộp thoại (như `s2c/57` của game gốc).
    Daily,
    /// Dòng `enter_label` của `[arena] enter_npc`: tới Đấu Trường (docs/rules/arena.md#vào-và-ra).
    ArenaEnter,
    /// Dòng `leave_label` của `[arena] leave_npc`: rời Đấu Trường.
    ArenaLeave,
    /// Dòng `rules_label` / `reward_label` của `[arena] judge_npc`: lời Luật / Thưởng với một nút OK (game gốc: `s2c/0`).
    ArenaRules,
    ArenaReward,
    /// Dòng `matches_label` của `[arena] judge_npc`: cửa sổ "Trận đang diễn ra" (docs/rules/arena.md#xem-trận).
    ArenaMatches,
    /// Bốn dòng `[arena.ranked]` của `judge_npc` (docs/rules/arena.md#đấu-trường-xếp-hạng): Báo danh, Rời hàng chờ, Điểm
    /// của tôi, Bảng xếp hạng.
    RankedSignup,
    RankedLeave,
    RankedPoints,
    RankedBoard,
    /// Dòng `enter_label` của `[clan_camp] enter_npc`: tới Doanh Trại của sứ quân mình (docs/rules/clan.md#doanh-trại).
    CampEnter,
    /// Dòng `leave_label` của `[clan_camp] leave_npc`: rời Doanh Trại.
    CampLeave,
    /// Dòng `tactics_label` / `supplies_label` của `[clan_camp] logistics_npc`: bảng Hậu cần ở thẻ Binh pháp / Quân nhu.
    CampTactics,
    CampSupplies,
    /// Dòng `start_label` của `[clan_raid] start_npc`: khởi binh Tiễu phỉ; `gate_label` của `gate_npc`: vào ải
    /// (docs/rules/clan.md#tiễu-phỉ).
    RaidStart,
    RaidEnter,
    /// Dòng `warlord_label` của `[clan_raid] start_npc` khi có Phỉ tướng (`warlord` ≠ 0): khởi binh Phỉ tướng
    /// (docs/rules/clan.md#phỉ-tướng); không có thì dòng báo "chưa mở" như việc chưa làm.
    WarlordStart,
    /// Dòng `enter_label` / `leave_label` của NPC châu (`[clan_siege] chau.npc`): vào / rời khu Công thành của bản đồ châu
    /// (docs/rules/clan.md#12-châu).
    SiegeEnter,
    SiegeLeave,
    /// Dòng `enter_label` của `[clan_war] enter_npc`: vào chiến trường Tranh Bá; `leave_label` của `leave_npc`: rời
    /// (docs/rules/clan.md#tranh-bá-sứ-quân). Nhận cả khi tắt: server báo "chưa mở" bằng lời riêng.
    WarEnter,
    WarLeave,
    /// "Kho đồ" (game gốc 1.2.1): client mở cửa sổ Kho đồ (docs/rules/stash.md).
    Stash,
    /// Dòng `label` của `[trials] npc`: client mở cửa sổ Thập Nhị Ải. Nhận cả khi tắt: server báo "chưa mở" bằng lời riêng.
    Trials,
    /// Dòng "Đóng" của NPC nào cũng vậy: đóng hộp thoại (game gốc DT1: các hộp có dòng Đóng).
    Close,
}

// Các chữ dưới đây là chữ của dòng `[[npc.menu]]` trong world.toml (nội dung game) mà `action` so để nhận ra việc server
// tự làm, không phải lời server ghép: không vào i18n (docs/rules/i18n.md#không-đưa-vào-i18n).

/// Chữ của dòng Đổi Kim (game gốc: "Đổi lượng", J1; tiền Lượng của game gốc ở bản này tên là Kim).
pub const KIM_LABEL: &str = "Đổi Kim";
/// Chữ của dòng Mã quà tặng (game gốc, G1).
pub const GIFT_LABEL: &str = "Mã quà tặng";
/// Chữ của dòng Nhiệm vụ hàng ngày (game gốc, G1).
pub const DAILY_LABEL: &str = "Nhiệm vụ hàng ngày";
/// Chữ của dòng Kho đồ (tên cửa sổ của game gốc 1.2.1); NPC nào có dòng này là nơi mở kho (`stash::near_keeper`).
pub const STASH_LABEL: &str = "Kho đồ";
/// Chữ của dòng đóng hộp thoại (game gốc, DT1).
pub const CLOSE_LABEL: &str = "Đóng";

/// Bấm một nút thì ra gì.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum Picked {
    /// Menu con: server gửi NpcSay với lời và nút này, nhớ `path`.
    Menu {
        path: Vec<u8>,
        text: String,
        rows: Vec<Row>,
    },
    /// Nút OK: đóng hộp thoại; server chỉ gửi NpcClose.
    Close,
    /// Việc của NPC mà bản này chưa có (chữ trên nút, đã bỏ xuống dòng).
    Unavailable(String),
    /// Nút bị quản trị viên tắt lúc menu đang mở (`[npc_menu] off`).
    Off(String),
    /// Việc server tự làm (`action`).
    Action(Action),
}

/// NPC `npc_id` nói chuyện được từ chỗ `(map, x, y)` (chân nhân vật) không: cùng bản đồ và trong `TALK_RANGE` quanh
/// chân NPC ([`NpcDef::reaches`]).
pub fn reach(cat: &Catalog, map: u16, x: u16, y: u16, npc_id: u32) -> Result<&NpcDef, CommonError> {
    let npc = cat
        .npc(npc_id)
        .ok_or(CommonError::NoSuchNpc { npc: npc_id })?;
    stands_by(cat, npc, map, x, y)?;
    Ok(npc)
}

/// Như [`reach`] với NPC đã biết (NPC của Sự kiện Noel không nằm trong `[[npc]]`).
pub fn stands_by(cat: &Catalog, npc: &NpcDef, map: u16, x: u16, y: u16) -> Result<(), CommonError> {
    if npc.map != map {
        return Err(CommonError::GoToNpc {
            map: cat.map_name(npc.map),
            npc: npc.name.clone(),
        });
    }
    if !npc.reaches(x, y, TALK_RANGE) {
        return Err(CommonError::TalkCloser {
            npc: npc.name.clone(),
        });
    }
    Ok(())
}

/// Lời và các nút ở `path` của menu NPC; `None` khi đường đi không còn đúng (admin vừa sửa menu).
pub fn at<'a>(npc: &'a NpcDef, path: &[u8]) -> Option<(&'a str, &'a [MenuRow])> {
    let mut text = npc.text.as_str();
    let mut rows = npc.menu.as_slice();
    for &i in path {
        let r = rows.get(i as usize)?;
        if r.menu.is_empty() {
            return None;
        }
        if let Some(t) = &r.text {
            text = t;
        }
        rows = &r.menu;
    }
    Some((text, rows))
}

/// Chữ trên nút viết trên một dòng ("Nón Nam\n[Xu]" → "Nón Nam [Xu]"): so với `[npc_menu] off` và câu báo.
pub fn plain(label: &str) -> String {
    label.replace('\n', " ")
}

/// Nút `label` của NPC đang bị quản trị viên tắt (`[npc_menu] off`); không xét nút cha.
fn is_off(cat: &Catalog, npc: u32, label: &str) -> bool {
    let off = &cat.npc_menu.off;
    !off.is_empty() && {
        let label = plain(label);
        off.iter().any(|o| o.npc == npc && plain(&o.label) == label)
    }
}

/// Nút có hiện không: không bị tắt; nút có menu con thì còn ít nhất một nút con hiện.
fn shown(cat: &Catalog, npc: u32, row: &MenuRow) -> bool {
    !is_off(cat, npc, &row.label)
        && (row.menu.is_empty() || row.menu.iter().any(|r| shown(cat, npc, r)))
}

/// Việc của nút lá `label` có đang mở không: nút đó và mọi nút cha không bị tắt. Nút không có trong menu của NPC (menu đã
/// sửa ở trang quản trị) thì chỉ xét chính nó.
pub fn open(cat: &Catalog, npc: u32, label: &str) -> bool {
    /// Có nút `label` dưới `rows` không, và có đường nào tới nó không bị tắt.
    fn find(cat: &Catalog, npc: u32, rows: &[MenuRow], label: &str, on: bool) -> (bool, bool) {
        let (mut found, mut open) = (false, false);
        for r in rows {
            let on = on && !is_off(cat, npc, &r.label);
            if r.menu.is_empty() && plain(&r.label) == label {
                (found, open) = (true, open || on);
            }
            let sub = find(cat, npc, &r.menu, label, on);
            (found, open) = (found || sub.0, open || sub.1);
        }
        (found, open)
    }
    if cat.npc_menu.off.is_empty() {
        return true;
    }
    let rows = cat.npc(npc).map_or(&[][..], |n| &n.menu);
    let (found, open) = find(cat, npc, rows, &plain(label), true);
    if found {
        open
    } else {
        !is_off(cat, npc, label)
    }
}

/// Như [`open`], tắt thì là lỗi "chức năng này chưa mở" (việc gửi thẳng gói, không qua nút).
pub fn check(cat: &Catalog, npc: u32, label: &str) -> Result<(), CommonError> {
    if open(cat, npc, label) {
        Ok(())
    } else {
        Err(CommonError::MenuOff {
            label: plain(label),
        })
    }
}

/// Nút gửi xuống cho các mục của một menu, bỏ nút bị tắt; không còn nút nào là một nút OK. Mã dòng là thứ tự nút trong dữ
/// liệu (0, 1, 2… như game gốc), không đổi khi nút khác bị tắt.
pub fn rows(cat: &Catalog, npc: u32, items: &[MenuRow]) -> Vec<Row> {
    let rows: Vec<Row> = items
        .iter()
        .enumerate()
        .filter(|(_, r)| shown(cat, npc, r))
        .map(|(i, r)| (i as u8, r.label.clone()))
        .collect();
    if rows.is_empty() {
        ok()
    } else {
        rows
    }
}

pub fn ok() -> Vec<Row> {
    vec![(0, OK.to_string())]
}

/// Lời và nút của menu gốc (NPC không có việc nhiệm vụ).
pub fn root(cat: &Catalog, npc: &NpcDef) -> (String, Vec<Row>) {
    (npc.text.clone(), rows(cat, npc.id, &npc.menu))
}

/// Menu cha của menu đang mở: menu con khai trong dữ liệu thì lên một tầng; menu server dựng, lời chỉ có nút OK thì về menu
/// gốc. `None`: đang ở menu gốc, hay admin vừa sửa menu.
pub fn back(cat: &Catalog, npc: &NpcDef, open: &Open) -> Option<Picked> {
    let path = match &open.path {
        Some(p) => p.split_last()?.1.to_vec(),
        None => Vec::new(),
    };
    let (text, items) = at(npc, &path)?;
    Some(Picked::Menu {
        text: text.to_string(),
        rows: rows(cat, npc.id, items),
        path,
    })
}

/// Nút cha đầu tiên trên đường `path` đang bị tắt (`path` đúng, như sau [`at`]).
fn off_parent<'a>(cat: &Catalog, npc: &'a NpcDef, path: &[u8]) -> Option<&'a MenuRow> {
    let mut rows = npc.menu.as_slice();
    for &i in path {
        let r = rows.get(i as usize)?;
        if is_off(cat, npc.id, &r.label) {
            return Some(r);
        }
        rows = &r.menu;
    }
    None
}

/// Bấm nút `row` của menu đang mở `open` (cùng NPC). `None`: không có nút đó (gói cũ, admin vừa sửa menu): không làm gì.
/// Nút vừa bị tắt lúc menu đang mở thì báo "chưa mở".
pub fn pick(cat: &Catalog, npc: &NpcDef, open: &Open, row: u8) -> Option<Picked> {
    let Some(path) = &open.path else {
        return (row == 0).then_some(Picked::Close);
    };
    let (_, items) = at(npc, path)?;
    if !items.iter().any(|r| shown(cat, npc.id, r)) {
        return (row == 0).then_some(Picked::Close);
    }
    let item = items.get(row as usize)?;
    // Nhóm cha vừa bị tắt lúc menu con đang mở: nút con cũng tắt theo (menu gửi xuống đã ẩn cả nhóm).
    if let Some(off) = off_parent(cat, npc, path) {
        return Some(Picked::Off(plain(&off.label)));
    }
    if !shown(cat, npc.id, item) {
        return Some(Picked::Off(plain(&item.label)));
    }
    if item.menu.is_empty() {
        return Some(Picked::Unavailable(plain(&item.label)));
    }
    let mut next = path.clone();
    next.push(row);
    let (text, sub) = at(npc, &next)?;
    Some(Picked::Menu {
        path: next,
        text: text.to_string(),
        rows: rows(cat, npc.id, sub),
    })
}

/// Dòng lá `label` của NPC `npc_id` có phải việc server tự làm không. Mã quà tặng không cần NPC (GiftCode gửi ở đâu cũng
/// được), nên dòng "Mã quà tặng" của NPC nào cũng mở tab Giftcode; dòng "Kho đồ" ở NPC nào thì NPC đó giữ kho; các dòng
/// khác chỉ ở NPC của cấu hình.
pub fn action(cat: &Catalog, npc_id: u32, label: &str) -> Option<Action> {
    let kim = &cat.kim_exchange;
    if kim.npc != 0 && kim.npc == npc_id && label == KIM_LABEL {
        return Some(Action::Kim);
    }
    let a = &cat.activity;
    if a.enabled() && a.npc == npc_id && label == a.label {
        return Some(Action::Activity);
    }
    if label == GIFT_LABEL {
        return Some(Action::GiftCode);
    }
    if label == STASH_LABEL {
        return Some(Action::Stash);
    }
    if cat.daily.npc != 0 && cat.daily.npc == npc_id && label == DAILY_LABEL {
        return Some(Action::Daily);
    }
    let r = &cat.arena;
    if r.enabled() {
        if r.enter_npc == npc_id && label == r.enter_label {
            return Some(Action::ArenaEnter);
        }
        if r.leave_npc == npc_id && label == r.leave_label {
            return Some(Action::ArenaLeave);
        }
        if r.judge_npc == npc_id && label == r.rules_label {
            return Some(Action::ArenaRules);
        }
        if r.judge_npc == npc_id && label == r.reward_label {
            return Some(Action::ArenaReward);
        }
        if r.judge_npc == npc_id && label == r.matches_label {
            return Some(Action::ArenaMatches);
        }
        let k = &r.ranked;
        if r.judge_npc == npc_id && k.enabled() {
            for (l, a) in [
                (&k.signup_label, Action::RankedSignup),
                (&k.leave_label, Action::RankedLeave),
                (&k.points_label, Action::RankedPoints),
                (&k.board_label, Action::RankedBoard),
            ] {
                if label == l {
                    return Some(a);
                }
            }
        }
    }
    let c = &cat.clan_camp;
    if c.enabled() {
        for (n, l, a) in [
            (c.enter_npc, &c.enter_label, Action::CampEnter),
            (c.leave_npc, &c.leave_label, Action::CampLeave),
            (c.logistics_npc, &c.tactics_label, Action::CampTactics),
            (c.logistics_npc, &c.supplies_label, Action::CampSupplies),
        ] {
            if n == npc_id && label == l {
                return Some(a);
            }
        }
    }
    let r = &cat.clan_raid;
    if r.enabled() {
        for (n, l, a) in [
            (r.start_npc, &r.start_label, Action::RaidStart),
            (r.gate_npc, &r.gate_label, Action::RaidEnter),
        ] {
            if n == npc_id && label == l {
                return Some(a);
            }
        }
        if r.warlord_enabled() && r.start_npc == npc_id && label == r.warlord_label {
            return Some(Action::WarlordStart);
        }
    }
    let g = &cat.clan_siege;
    if g.enabled() && g.chaus.iter().any(|c| c.npc == npc_id) {
        if label == g.enter_label {
            return Some(Action::SiegeEnter);
        }
        if label == g.leave_label {
            return Some(Action::SiegeLeave);
        }
    }
    let t = &cat.clan_war;
    if t.enter_npc == npc_id && label == t.enter_label {
        return Some(Action::WarEnter);
    }
    if t.leave_npc == npc_id && label == t.leave_label {
        return Some(Action::WarLeave);
    }
    if cat.trials.npc != 0 && cat.trials.npc == npc_id && label == cat.trials.label {
        return Some(Action::Trials);
    }
    if label == CLOSE_LABEL {
        return Some(Action::Close);
    }
    None
}

/// Như `pick`, dòng lá là việc server tự làm thì ra `Picked::Action`.
pub fn choose(cat: &Catalog, npc: &NpcDef, open: &Open, row: u8) -> Option<Picked> {
    match pick(cat, npc, open, row)? {
        Picked::Unavailable(label) => Some(match action(cat, npc.id, &label) {
            Some(a) => Picked::Action(a),
            None => Picked::Unavailable(label),
        }),
        other => Some(other),
    }
}

/// Số ký tự tối đa một dòng lời server tự xuống dòng (`wrap`). Hộp thoại của client vẽ mỗi dòng một hàng, không tự xuống
/// dòng; hộp rộng 60% màn hình, chữ cỡ 16 [project đặt].
pub const LINE_MAX: usize = 56;

/// Xuống dòng lời dài theo từ, mỗi dòng tối đa `width` ký tự (từ dài hơn thì để nguyên một dòng); giữ các `\n` có sẵn.
pub fn wrap(text: &str, width: usize) -> String {
    let mut out = Vec::new();
    for para in text.split('\n') {
        let mut line = String::new();
        for word in para.split(' ').filter(|w| !w.is_empty()) {
            if !line.is_empty() && line.chars().count() + 1 + word.chars().count() > width {
                out.push(std::mem::take(&mut line));
            }
            if !line.is_empty() {
                line.push(' ');
            }
            line.push_str(word);
        }
        out.push(line);
    }
    out.join("\n")
}

/// Lời báo khi bấm một việc bản này chưa có.
pub fn unavailable_notice(label: &str) -> CommonNotice {
    CommonNotice::Unavailable {
        label: label.to_string(),
    }
}

#[cfg(test)]
mod tests;
