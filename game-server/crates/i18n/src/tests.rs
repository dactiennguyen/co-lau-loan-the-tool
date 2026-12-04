//! Bốn lỗi mà rust-i18n không tự báo (thiếu khoá thì người chơi thấy tên khoá, khoá khai hai lần thì một bản bị bỏ
//! im lặng, thiếu tham số thì người chơi thấy `%{x}`), và câu giữ đúng từng ký tự như trước khi chuyển sang i18n.

use std::collections::{BTreeMap, BTreeSet};
use std::path::Path;

use game_core::action::{CommonError, GameError, Msg, Notice, ProtocolError};
use game_core::activity::{ActivityError, ActivityNotice};
use game_core::common::Quality;
use game_core::daily::{DailyError, DailyNotice};
use game_core::inventory::{InventoryError, InventoryNotice};
use game_core::lucky::{LuckyError, LuckyNotice};
use game_core::quests::QuestNotice;
use game_core::travel::TravelError;
use game_core::welfare::{PartName, WelfareError, WelfareNotice};
use strum::IntoEnumIterator;

use super::*;

/// Mọi lời mà code tạo ra: mỗi biến thể một lần (tham số mặc định). Thêm enum lời mới thì thêm vào đây.
fn all_messages() -> Vec<Box<dyn Msg>> {
    fn each<T: Msg + IntoEnumIterator + 'static>(v: &mut Vec<Box<dyn Msg>>) {
        v.extend(T::iter().map(|m| Box::new(m) as Box<dyn Msg>));
    }
    let mut v: Vec<Box<dyn Msg>> = vec![Box::new(Notice::Text(String::new()))];
    each::<CommonError>(&mut v);
    each::<ProtocolError>(&mut v);
    each::<Quality>(&mut v);
    each::<InventoryError>(&mut v);
    each::<InventoryNotice>(&mut v);
    each::<DailyError>(&mut v);
    each::<DailyNotice>(&mut v);
    each::<PartName>(&mut v);
    each::<WelfareError>(&mut v);
    each::<WelfareNotice>(&mut v);
    each::<ActivityError>(&mut v);
    each::<ActivityNotice>(&mut v);
    each::<LuckyError>(&mut v);
    each::<LuckyNotice>(&mut v);
    each::<QuestNotice>(&mut v);
    each::<TravelError>(&mut v);
    v
}

/// Khoá dùng ngoài enum.
const EXTRA_KEYS: &[&str] = &["names.quality.unknown"];

/// `(khoá → (file, câu))` của một ngôn ngữ; lỗi nếu khoá không bắt đầu bằng tên thư mục hoặc khai hai lần.
fn load(locale: &str) -> BTreeMap<String, (String, String)> {
    fn flatten(prefix: &str, v: &toml::Value, out: &mut Vec<(String, String)>) {
        match v {
            toml::Value::Table(t) => {
                for (k, v) in t {
                    let key = if prefix.is_empty() {
                        k.clone()
                    } else {
                        format!("{prefix}.{k}")
                    };
                    flatten(&key, v, out);
                }
            }
            toml::Value::String(s) => out.push((prefix.to_string(), s.clone())),
            other => panic!("{prefix}: câu phải là chuỗi, không phải {other:?}"),
        }
    }
    let root = Path::new(env!("CARGO_MANIFEST_DIR")).join("locales");
    let mut all = BTreeMap::new();
    let mut dirs: Vec<_> = std::fs::read_dir(&root)
        .unwrap()
        .map(|e| e.unwrap().path())
        .collect();
    dirs.sort();
    for dir in dirs {
        let folder = dir.file_name().unwrap().to_str().unwrap().to_string();
        let file = dir.join(format!("{locale}.toml"));
        let Ok(text) = std::fs::read_to_string(&file) else {
            continue;
        };
        let value: toml::Value =
            toml::from_str(&text).unwrap_or_else(|e| panic!("{}: {e}", file.display()));
        let mut pairs = Vec::new();
        flatten("", &value, &mut pairs);
        for (key, text) in pairs {
            assert!(
                key.starts_with(&format!("{folder}.")),
                "{}: khoá {key} phải bắt đầu bằng \"{folder}.\"",
                file.display()
            );
            let name = format!("{folder}/{locale}.toml");
            if let Some((other, _)) = all.insert(key.clone(), (name.clone(), text)) {
                panic!("khoá {key} khai hai lần: {other} và {name}");
            }
        }
    }
    all
}

/// Tên các `%{x}` trong câu.
fn placeholders(text: &str) -> BTreeSet<String> {
    let mut out = BTreeSet::new();
    let mut rest = text;
    while let Some(i) = rest.find("%{") {
        let tail = &rest[i + 2..];
        let end = tail.find('}').expect("thiếu `}`");
        out.insert(tail[..end].to_string());
        rest = &tail[end + 1..];
    }
    out
}

#[test]
fn every_key_exists_and_args_match() {
    let vi = load("vi");
    for m in all_messages() {
        let key = m.key();
        let (file, text) = vi
            .get(key)
            .unwrap_or_else(|| panic!("thiếu khoá {key} trong locales/*/vi.toml"));
        // Tham số thường và tham số là lời khác (`nested`, khoá của lời con có trong `all_messages` riêng).
        let args: BTreeSet<String> = m
            .args()
            .into_iter()
            .map(|(k, _)| k.to_string())
            .chain(m.nested().into_iter().map(|(k, _)| k.to_string()))
            .collect();
        assert_eq!(
            placeholders(text),
            args,
            "{file}: tham số của {key} không khớp trường của enum"
        );
    }
}

#[test]
fn no_unused_keys() {
    let used: BTreeSet<&str> = all_messages()
        .iter()
        .map(|m| m.key())
        .chain(EXTRA_KEYS.iter().copied())
        .collect();
    for (key, (file, _)) in load("vi") {
        assert!(
            used.contains(key.as_str()),
            "{file}: khoá {key} không còn code nào dùng"
        );
    }
}

#[test]
fn other_locales_only_translate_known_keys() {
    let vi = load("vi");
    let root = Path::new(env!("CARGO_MANIFEST_DIR")).join("locales");
    let mut locales = BTreeSet::new();
    for dir in std::fs::read_dir(root).unwrap() {
        for f in std::fs::read_dir(dir.unwrap().path()).unwrap() {
            let name = f.unwrap().file_name().into_string().unwrap();
            locales.insert(name.trim_end_matches(".toml").to_string());
        }
    }
    for locale in locales.iter().filter(|l| *l != "vi") {
        for (key, (file, text)) in load(locale) {
            let (_, vi_text) = vi
                .get(&key)
                .unwrap_or_else(|| panic!("{file}: khoá {key} không có ở vi"));
            assert_eq!(
                placeholders(&text),
                placeholders(vi_text),
                "{file}: tham số của {key} khác bản vi"
            );
        }
    }
}

#[test]
fn nested_messages_are_translated_in_the_same_locale() {
    let full: GameError = WelfareError::FullBag.into();
    let m = WelfareNotice::ClaimedSome {
        n: 1,
        skipped: 2,
        reason: Box::new(full.clone()),
    };
    assert_eq!(
        tr("en", &m),
        "Đã nhận 1 phần thưởng, còn 2 phần thưởng chưa nhận: Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa"
    );
    // Lời con trong lời con: Notice → WelfareNotice::Refused → GameError → WelfareError::NoMilestone → PartName.
    let deep = Notice::from(WelfareNotice::Refused {
        reason: Box::new(
            WelfareError::NoMilestone {
                id: 9,
                part: PartName::Online,
            }
            .into(),
        ),
    });
    assert_eq!(vi(&deep), "Không có mốc 9 trong Online mỗi ngày");
}

/// Lời từ chối đổi bản đồ đúng từng byte chữ của `s2c/1256` bắt được: captures/hb1-2026-12-02/trace2.jsonl (lời nhiệm
/// vụ), captures/mt1-2026-12-03/probe/trace.jsonl (còn lại).
#[test]
fn movement_refusals_are_the_bytes_of_the_original() {
    let hex = |s: &str| s.bytes().map(|b| format!("{b:02x}")).collect::<String>();
    let level = |level, map: &str| TravelError::Level {
        level,
        map: map.to_string(),
    };
    let seen = [
        (TravelError::Quest, "42e1baa16e2063e1baa76e20686fc3a06e207468c3a06e68206e6869e1bb876d2076e1bba5207472c6b0e1bb9b63206b68692074e1bb9b6920c491c3a279"),
        (TravelError::Closed, "4b68752076e1bbb163206ec3a079206869e1bb876e2074e1baa169206368c6b061206de1bb9f"),
        (TravelError::Blocked, "4b68c3b46e67207468e1bb832063687579e1bb836e206b68752076e1bbb163"),
        (level(130, "Cổ Phong"), "42e1baa16e207068e1baa36920c491e1baa1742063e1baa57020313330206de1bb9b692076c3a06f20c491c6b0e1bba3632043e1bb952050686f6e67"),
        (level(110, "Tân Trạch"), "42e1baa16e207068e1baa36920c491e1baa1742063e1baa57020313130206de1bb9b692076c3a06f20c491c6b0e1bba3632054c3a26e205472e1baa16368"),
        (level(120, "Lam Lĩnh"), "42e1baa16e207068e1baa36920c491e1baa1742063e1baa57020313230206de1bb9b692076c3a06f20c491c6b0e1bba363204c616d204cc4a96e68"),
    ];
    for (m, bytes) in seen {
        let text = vi(&m);
        assert_eq!(hex(&text), bytes, "{text}");
    }
}

#[test]
fn falls_back_to_vietnamese() {
    let m = InventoryError::NeedHammers { need: 3 };
    assert_eq!(tr("en", &m), "Cần 3 búa để sửa chữa");
    assert_eq!(vi(&Notice::Text("câu cũ".into())), "câu cũ");
    assert_eq!(quality_name("vi", 3), "Sử Thi");
    assert_eq!(quality_name("vi", 9), "?");
}

/// Câu sau khi chuyển phải giống hệt câu `format!` cũ (ảnh chụp lấy từ code trước refactor).
#[test]
fn texts_unchanged() {
    use InventoryError as E;
    use InventoryNotice as N;
    let s = String::from;
    let cases: Vec<(Box<dyn Msg>, &str)> = vec![
        (Box::new(CommonError::NotInGame), "Chưa vào game"),
        (Box::new(CommonError::InBattle), "Đang trong trận"),
        (Box::new(CommonError::SlotEmpty), "Ô này không có đồ"),
        (
            Box::new(CommonError::ItemGone),
            "Vật phẩm không còn trong dữ liệu",
        ),
        (
            Box::new(CommonError::NoSuchNpc { npc: 7 }),
            "Không có NPC 7",
        ),
        (
            Box::new(ProtocolError::BadLayout {
                packet: s("Challenge"),
            }),
            "Gói Challenge sai bố cục",
        ),
        (
            Box::new(E::NotUsable {
                item: s("Kiếm gỗ")
            }),
            "Kiếm gỗ không dùng được",
        ),
        (Box::new(E::HpFull), "HP đã đầy"),
        (
            Box::new(E::BattleOnly {
                item: s("Kim Đan Dược"),
            }),
            "Kim Đan Dược chỉ dùng được trong trận",
        ),
        (Box::new(E::NoPointsSpent), "Chưa cộng điểm tiềm năng nào"),
        (Box::new(E::NoSkillsLearned), "Chưa học kỹ năng nào"),
        (Box::new(E::NoEquipSlot), "Ô trang bị không có"),
        (
            Box::new(E::EquipSlotEmpty { slot: s("áo") }),
            "Ô áo đang trống",
        ),
        (
            Box::new(E::BadPlace),
            "Chỉ sửa được đồ đang mặc (0) hoặc trong túi (1)",
        ),
        (
            Box::new(E::NoDurability {
                item: s("Bình máu nhỏ"),
            }),
            "Bình máu nhỏ không có độ bền",
        ),
        (Box::new(E::NotRepairable), "Không thể sửa chữa"),
        (
            Box::new(E::FullyRepaired {
                item: s("Áo vải"),
                max: 60,
            }),
            "Áo vải còn nguyên độ bền (60/60)",
        ),
        (
            Box::new(E::NeedHammers { need: 5 }),
            "Cần 5 búa để sửa chữa",
        ),
        (
            Box::new(E::NotWearable {
                item: s("Bình máu nhỏ"),
            }),
            "Bình máu nhỏ không mặc được",
        ),
        (
            Box::new(E::LevelToWear {
                level: 5,
                item: s("Kiếm sắt"),
            }),
            "Cần đạt cấp 5 để mặc Kiếm sắt",
        ),
        (
            Box::new(E::FemaleOnly {
                item: s("Giáp Đại Tướng"),
            }),
            "Giáp Đại Tướng chỉ dành cho nhân vật nữ",
        ),
        (
            Box::new(E::MaleOnly { item: s("Giáp") }),
            "Giáp chỉ dành cho nhân vật nam",
        ),
        (Box::new(E::BagFullUnequip), "Túi đầy, không cởi được"),
        (Box::new(E::NoSuchStat), "Chỉ số không có"),
        (Box::new(E::ZeroPoints), "Số điểm phải lớn hơn 0"),
        (
            Box::new(E::PointsLeft { left: 0 }),
            "Chỉ còn 0 điểm tiềm năng",
        ),
        (Box::new(E::StatMaxed), "Chỉ số đã tối đa"),
        (
            Box::new(E::NoSuchSkill { skill: 12 }),
            "Không có kỹ năng 12",
        ),
        (
            Box::new(E::WrongElement {
                skill: s("Xích Lôi Công"),
            }),
            "Xích Lôi Công không thuộc hệ của bạn",
        ),
        (
            Box::new(E::LearnFirst {
                skill: s("Hỏa Cầu Thuật"),
            }),
            "Phải học Hỏa Cầu Thuật trước",
        ),
        (
            Box::new(E::SkillMaxed {
                skill: s("Hỏa Cầu Thuật"),
            }),
            "Hỏa Cầu Thuật đã đạt cấp tối đa",
        ),
        (
            Box::new(E::LevelToLearn {
                need: 12,
                skill: s("Hỏa Cầu Thuật"),
                next: 3,
            }),
            "Cần đạt cấp 12 để học Hỏa Cầu Thuật cấp 3",
        ),
        (
            Box::new(E::SkillPoints { cost: 1, have: 0 }),
            "Không đủ điểm kỹ năng: cần 1, có 0",
        ),
        (
            Box::new(E::NoShop {
                npc: s("Trưởng Làng"),
            }),
            "Trưởng Làng không bán hàng",
        ),
        (
            Box::new(E::ComeCloser {
                npc: s("Bà Bán Thuốc"),
            }),
            "Hãy lại gần Bà Bán Thuốc để mua bán",
        ),
        (
            Box::new(E::NotSellable {
                item: s("Lệnh bài"),
            }),
            "Lệnh bài không bán được",
        ),
        (Box::new(E::SellQty { max: 4 }), "Số lượng từ 1 đến 4"),
        (
            Box::new(N::BagExpanded {
                item: s("Túi vải cấp 1"),
                added: 6,
                cap: 48,
                max: 90,
            }),
            "Đã dùng Túi vải cấp 1: hành trang thêm 6 ô (48/90 ô)",
        ),
        (
            Box::new(N::PointsReset {
                item: s("Tẩy Tủy Đan"),
                points: 106,
            }),
            "Đã dùng Tẩy Tủy Đan: nhận lại 106 điểm tiềm năng",
        ),
        (
            Box::new(N::SkillsReset {
                item: s("Tẩy Kinh Đan"),
                points: 9,
            }),
            "Đã dùng Tẩy Kinh Đan: nhận lại 9 điểm kỹ năng",
        ),
        (
            Box::new(N::AutoTime {
                item: s("Bùa Tự Động"),
                left: s("5:00:00"),
            }),
            "Đã dùng Bùa Tự Động: giờ tự động còn 5:00:00",
        ),
        (
            Box::new(N::ExpX2 {
                item: s("Tăng Kinh Nghiệm"),
                hours: 24,
                minutes: 0,
            }),
            "Đã dùng Tăng Kinh Nghiệm: x2 EXP còn 24 giờ 00 phút",
        ),
        (
            Box::new(N::Healed {
                item: s("Bình máu nhỏ"),
                hp: 50,
            }),
            "Dùng Bình máu nhỏ: +50 HP",
        ),
        (
            Box::new(N::Repaired {
                item: s("Áo vải"),
                max: 60,
            }),
            "Đã sửa Áo vải (60/60)",
        ),
        (
            Box::new(N::Dropped {
                item: s("Kiếm gỗ")
            }),
            "Đã vứt bỏ Kiếm gỗ",
        ),
        (
            Box::new(N::DroppedMany {
                item: s("Bình nội lực nhỏ"),
                qty: 10,
            }),
            "Đã vứt bỏ Bình nội lực nhỏ ×10",
        ),
        (
            Box::new(N::Equipped {
                item: s("Áo vải")
            }),
            "Đã mặc Áo vải",
        ),
        (
            Box::new(N::Unequipped {
                item: s("Áo vải")
            }),
            "Đã cởi Áo vải",
        ),
        (
            Box::new(N::PointsAdded {
                stat: s("Cường Lực"),
                count: 3,
            }),
            "Cường Lực +3",
        ),
        (
            Box::new(N::SkillLearned {
                skill: s("Hỏa Cầu Thuật"),
                level: 2,
            }),
            "Hỏa Cầu Thuật cấp 2",
        ),
        (
            Box::new(N::Sold {
                qty: 2,
                item: s("Bình máu nhỏ"),
                amount: s("1.000"),
                currency: s("Xu"),
            }),
            "Đã bán 2 Bình máu nhỏ được 1.000 Xu",
        ),
        (Box::new(Quality::Rare), "Hiếm"),
    ];
    let cases = cases
        .into_iter()
        .chain(daily_texts())
        .chain(welfare_texts())
        .chain(activity_texts())
        .chain(lucky_texts())
        .chain(quest_texts())
        .chain(movement_texts());
    for (m, want) in cases {
        assert_eq!(vi(m.as_ref()), want, "{}", m.key());
    }
}

type Cases = Vec<(Box<dyn Msg>, &'static str)>;

const FULL_BAG: &str = "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa";

fn daily_texts() -> Cases {
    use DailyError as E;
    use DailyNotice as N;
    let s = String::from;
    vec![
        (
            Box::new(E::NotDailyNpc),
            "NPC này không giao nhiệm vụ hàng ngày",
        ),
        (
            Box::new(E::GoTo {
                map: s("Làng Khởi Đầu"),
                npc: s("Hương Lão Trần Bá"),
            }),
            "Hãy đến Làng Khởi Đầu để gặp Hương Lão Trần Bá",
        ),
        (
            Box::new(E::ComeCloser {
                npc: s("Hương Lão Trần Bá"),
            }),
            "Hãy lại gần Hương Lão Trần Bá để nói chuyện",
        ),
        (
            Box::new(E::HasQuest),
            "Con đang làm một nhiệm vụ hàng ngày rồi.",
        ),
        (
            Box::new(E::TakenAll {
                taken: 3,
                per_day: 3,
            }),
            "Hôm nay con đã nhận đủ 3/3 nhiệm vụ hàng ngày.",
        ),
        (Box::new(E::NoQuests), "Hiện chưa có nhiệm vụ hàng ngày nào"),
        (
            Box::new(E::NoQuest),
            "Con chưa nhận nhiệm vụ hàng ngày nào.",
        ),
        (
            Box::new(E::NotDone {
                what: s("Sử dụng 0/3 vật phẩm trong trận đấu"),
            }),
            "Nhiệm vụ chưa xong: Sử dụng 0/3 vật phẩm trong trận đấu",
        ),
        (
            Box::new(E::NotDoneCount {
                progress: 2,
                target: 10,
            }),
            "Nhiệm vụ chưa xong: 2/10",
        ),
        (
            Box::new(E::NoAction { action: 7 }),
            "Không có việc 7 trong menu nhiệm vụ ngày",
        ),
        (Box::new(N::Accepted), "Nhận nhiệm vụ hàng ngày thành công."),
        (Box::new(N::Cancelled), "Hủy nhiệm vụ thành công"),
        (Box::new(N::LevelUp { level: 25 }), "Lên cấp 25!"),
        (Box::new(N::RewardExp { exp: 727 }), "727 kinh nghiệm"),
        (Box::new(N::RewardXuKhoa { xu: 590 }), "590 xu khóa"),
        (
            Box::new(N::Menu {
                taken: 0,
                per_day: 3,
            }),
            "Hôm nay con đã nhận 0/3 nhiệm vụ hàng ngày.",
        ),
        (Box::new(N::AcceptLabel), "Nhận nhiệm vụ"),
        (Box::new(N::CompleteLabel), "Hoàn thành nhiệm vụ"),
        (Box::new(N::CancelLabel), "Hủy nhiệm vụ hiện tại"),
        (Box::new(N::RemovedName { id: 116 }), "Nhiệm vụ ngày #116"),
    ]
}

fn welfare_texts() -> Cases {
    use WelfareError as E;
    use WelfareNotice as N;
    let s = String::from;
    let full = || Box::new(GameError::from(E::FullBag));
    vec![
        (Box::new(PartName::CheckIn), "Điểm danh"),
        (Box::new(PartName::Month), "Điểm danh tháng"),
        (Box::new(PartName::Level), "Quà thăng cấp"),
        (Box::new(PartName::Online), "Online mỗi ngày"),
        (Box::new(E::Closed), "Điểm danh chưa mở"),
        (
            Box::new(E::NoPart { part: 9 }),
            "Không có phần 9 trong Phúc lợi",
        ),
        (
            Box::new(E::NoMilestone {
                id: 47,
                part: PartName::Level,
            }),
            "Không có mốc 47 trong Quà thăng cấp",
        ),
        (Box::new(E::FullBag), FULL_BAG),
        (Box::new(N::Checked), "Hôm nay bạn đã điểm danh"),
        (Box::new(N::Already), "Phần thưởng này đã nhận rồi"),
        (
            Box::new(N::NotYet),
            "Chưa đủ điều kiện nhận phần thưởng này",
        ),
        (Box::new(N::Nothing), "Không có phần thưởng nào để nhận"),
        (
            Box::new(N::CheckedIn {
                day: 20,
                gift: s("5 Kim Đan Dược"),
            }),
            "Điểm danh ngày 20: nhận 5 Kim Đan Dược",
        ),
        (
            Box::new(N::MonthReward {
                need: 7,
                gift: s("1.500 Xu khóa, 1 Vé may mắn"),
            }),
            "Điểm danh đủ 7 ngày: nhận 1.500 Xu khóa, 1 Vé may mắn",
        ),
        (Box::new(N::Claimed { n: 5 }), "Đã nhận 5 phần thưởng"),
        (
            Box::new(N::ClaimedSome {
                n: 2,
                skipped: 2,
                reason: full(),
            }),
            "Đã nhận 2 phần thưởng, còn 2 phần thưởng chưa nhận: Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm \
             ngăn chứa",
        ),
        (Box::new(N::Refused { reason: full() }), FULL_BAG),
        (
            Box::new(N::Refused {
                reason: Box::new(GameError::Text(s(
                    "Xu khóa đã tới mức tối đa, không nhận thêm được",
                ))),
            }),
            "Xu khóa đã tới mức tối đa, không nhận thêm được",
        ),
    ]
}

fn activity_texts() -> Cases {
    use ActivityError as E;
    use ActivityNotice as N;
    let s = String::from;
    vec![
        (Box::new(E::Closed), "Điểm năng động chưa mở"),
        (
            Box::new(E::NotEnough {
                need: 100,
                have: 12,
            }),
            "Chưa đủ 100 điểm năng động (đang có 12).",
        ),
        (Box::new(E::Already), "Tuần này con đã đổi rồi."),
        (Box::new(E::LevelTooLow), "Cần đạt cấp 10 để đổi."),
        (Box::new(E::SoldOut), "Tuần này đã hết suất đổi."),
        (
            Box::new(N::Exchanged { xu: s("3.000") }),
            "Bạn vừa nhận được 3.000 Xu",
        ),
        (
            Box::new(N::Menu {
                points: 54,
                need: 100,
                level: 79,
                xu: s("7.000"),
                cost: s("7.700"),
                left: 500,
                slots: 500,
            }),
            "Điểm năng động tuần này: 54/100\nHạn mức đổi (cấp 79): 7.000 Xu, cần 7.700 Xu khóa\nTuần này còn 500/500 \
             suất. Hết tuần lúc 00:00 thứ Hai.",
        ),
        (
            Box::new(N::Help {
                quest_points: 5,
                quest_max: 3,
                steps: s("10 / 20 / 30"),
                win_points: 2,
                boss_level: 30,
                boss_points: 3,
                need: 100,
                slots: 500,
            }),
            "Điểm năng động tính theo tuần (bắt đầu 00:00 thứ Hai): Nhận thưởng nhiệm vụ ngày: 5 điểm (tối đa 3 nhiệm \
             vụ / ngày); Thắng 10 / 20 / 30 trận đánh quái trong ngày: +2 điểm mỗi mốc (quái không quá thấp so với \
             con); Tham gia Bạch Hổ (cấp 30+): 3 điểm / ngày; Nhiệm vụ Bảo Điển ngày (khi có mùa): 1 điểm (tối đa 4 / \
             ngày). Đủ 100 điểm: đổi Xu khóa lấy Xu một lần mỗi tuần, hạn mức theo cấp. Mỗi tuần chỉ 500 người đổi đầu \
             tiên có suất.",
        ),
        (Box::new(N::RowExchange), "Đổi Xu"),
        (Box::new(N::RowHelp), "Cách tính điểm"),
        (Box::new(N::RowClose), "Đóng"),
    ]
}

fn lucky_texts() -> Cases {
    use LuckyError as E;
    use LuckyNotice as N;
    let s = String::from;
    vec![
        (
            Box::new(E::NoTicket {
                ticket: s("Vé may mắn"),
            }),
            "Bạn không có Vé may mắn",
        ),
        (
            Box::new(E::NeedTickets {
                need: 10,
                ticket: s("Vé may mắn"),
            }),
            "Cần ít nhất 10 Vé may mắn để lật x10",
        ),
        (
            Box::new(E::DailyFull { max: 11 }),
            "Hôm nay bạn đã lật đủ 11 lượt, hãy quay lại vào ngày mai",
        ),
        (Box::new(E::Pick), "Vui lòng chọn 1 ô để lật"),
        (Box::new(E::Closed), "Sự kiện Lật hình may mắn chưa mở"),
        (Box::new(E::BadMode), "Không thể thực hiện"),
        (Box::new(E::FullBag), FULL_BAG),
        (Box::new(E::Failed), "Không lật được"),
        (
            Box::new(N::Received {
                list: s("Đá cấp 5 x3, Xu khóa x3.000"),
            }),
            "Bạn nhận được: Đá cấp 5 x3, Xu khóa x3.000",
        ),
        (
            Box::new(N::Stopped {
                reason: Box::new(E::FullBag.into()),
                after: 3,
            }),
            "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa. Đã dừng sau 3 lượt",
        ),
    ]
}

fn quest_texts() -> Cases {
    use QuestNotice as N;
    let s = String::from;
    vec![
        (
            Box::new(N::BagFull {
                giver: s("Trưởng Làng"),
                quest: s("Nhiệm vụ tân thủ"),
            }),
            "Túi đầy: hãy dọn túi rồi nói chuyện với Trưởng Làng để nhận thưởng nhiệm vụ \"Nhiệm vụ tân thủ\"",
        ),
        (
            Box::new(N::BagFullNoGiver {
                quest: s("Nhiệm vụ tân thủ"),
            }),
            "Túi đầy: hãy dọn túi rồi nói chuyện với người giao nhiệm vụ để nhận thưởng nhiệm vụ \"Nhiệm vụ tân thủ\"",
        ),
        (Box::new(N::LevelUp { level: 2 }), "Lên cấp 2!"),
        (Box::new(N::RewardExp { exp: 88 }), "88 kinh nghiệm"),
        (Box::new(N::RewardXuKhoa { xu: 630 }), "630 Xu khóa"),
        (
            Box::new(N::RewardItem {
                qty: 5,
                item: s("Bình máu nhỏ"),
            }),
            "5 Bình máu nhỏ",
        ),
        (
            Box::new(N::NotEnough {
                have: 3,
                count: 5,
                item: s("Bình máu nhỏ"),
            }),
            "Cậu mới có 3/5 Bình máu nhỏ. Đủ rồi hãy quay lại nhé.",
        ),
    ]
}

fn movement_texts() -> Cases {
    use TravelError as E;
    let s = String::from;
    vec![
        (Box::new(E::Closed), "Khu vực này hiện tại chưa mở"),
        (
            Box::new(E::Quest),
            "Bạn cần hoàn thành nhiệm vụ trước khi tới đây",
        ),
        (Box::new(E::Blocked), "Không thể chuyển khu vực"),
        (
            Box::new(E::Level {
                level: 130,
                map: s("Cổ Phong"),
            }),
            "Bạn phải đạt cấp 130 mới vào được Cổ Phong",
        ),
        (Box::new(E::NoPortal { id: 7 }), "Không có cổng 7"),
        (
            Box::new(E::ComeCloser {
                portal: s("Cổng Thanh Khê"),
            }),
            "Hãy lại gần Cổng Thanh Khê để đi qua",
        ),
    ]
}
