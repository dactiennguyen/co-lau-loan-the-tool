//! Bốn lỗi mà rust-i18n không tự báo (thiếu khoá thì người chơi thấy tên khoá, khoá khai hai lần thì một bản bị bỏ
//! im lặng, thiếu tham số thì người chơi thấy `%{x}`), và câu giữ đúng từng ký tự như trước khi chuyển sang i18n.

use std::collections::{BTreeMap, BTreeSet};
use std::path::Path;

use game_core::action::{CommonError, Msg, Notice, ProtocolError};
use game_core::common::Quality;
use game_core::inventory::{InventoryError, InventoryNotice};
use game_core::smith::{SmithDone, SmithError, SmithLine};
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
    each::<SmithError>(&mut v);
    each::<SmithLine>(&mut v);
    each::<SmithDone>(&mut v);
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
        let args: BTreeSet<String> = m.args().into_iter().map(|(k, _)| k.to_string()).collect();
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
    let cases = cases.into_iter().chain(smith_cases());
    for (m, want) in cases {
        assert_eq!(vi(m.as_ref()), want, "{}", m.key());
    }
}

/// Câu của Pháp sư trước khi chuyển (giá trị mẫu lấy từ test cũ của `core::smith`).
fn smith_cases() -> Vec<(Box<dyn Msg>, &'static str)> {
    use SmithDone as D;
    use SmithError as E;
    use SmithLine as L;
    let s = String::from;
    vec![
        (Box::new(E::NoSmith), "Không có Pháp sư"),
        (
            Box::new(E::ComeCloser { npc: s("Pháp sư") }),
            "Hãy lại gần Pháp sư",
        ),
        (Box::new(E::BadQty), "Số lượng không chính xác!"),
        (Box::new(E::NotEnoughQty), "Vật phẩm không đủ số lượng"),
        (Box::new(E::NotSuitable), "Vật phẩm không phù hợp"),
        (
            Box::new(E::NeedItemAndStones),
            "Cần chọn trang bị và đá (có thể thêm bùa bảo vệ)",
        ),
        (Box::new(E::NeedUpgraded), "Cần chọn trang bị đã nâng cấp"),
        (Box::new(E::BagNoRoom), "Rương đồ không đủ ô trống"),
        (
            Box::new(E::NeedTransmute),
            "Cần trang bị nguồn (đã cường hoá), trang bị đích (+0) và vật phẩm Chuyển hoá",
        ),
        (
            Box::new(E::TransmuteSameKind),
            "Trang bị đích phải cùng loại với trang bị nguồn",
        ),
        (
            Box::new(E::TransmuteTier),
            "Trang bị đích phải cùng bậc hoặc cao hơn trang bị nguồn",
        ),
        (
            Box::new(E::TransmuteMax {
                item: s("Chuyển hoá trang bị sơ cấp"),
                max: 10,
            }),
            "Chuyển hoá trang bị sơ cấp chỉ chuyển được trang bị tới +10",
        ),
        (
            Box::new(E::NeedFuseCount { min: 2, max: 24 }),
            "Cần chọn đá số lượng 2 đến 24",
        ),
        (
            Box::new(E::FuseRateTooLow { rate: 40 }),
            "Tỉ lệ trên 40% mới có thể thực hiện",
        ),
        (
            Box::new(E::FuseTooHigh),
            "Không luyện được đá cao hơn Đá cấp 12",
        ),
        (
            Box::new(E::NoStoneItem),
            "Không có Đá cấp này trong dữ liệu",
        ),
        (Box::new(E::NoLuong), "Không đủ Lượng để thực hiện"),
        (Box::new(E::NoXu), "Không đủ Xu khóa và Xu để thực hiện"),
        (
            Box::new(E::NoCurrency { currency: s("Xu") }),
            "Không đủ Xu để thực hiện",
        ),
        (
            Box::new(E::PlusMaxed {
                item: s("Nhẫn Thái Cực"),
                cap: 8,
            }),
            "Nhẫn Thái Cực đã đạt cấp cường hoá tối đa (+8)",
        ),
        (
            Box::new(E::CharmTooLow {
                item: s("Bùa bảo vệ sơ cấp"),
                max: 8,
            }),
            "Bùa bảo vệ sơ cấp chỉ dùng cho lần nâng tới +8",
        ),
        (
            Box::new(E::TooManyStones { max: 18 }),
            "Tối đa 18 viên đá",
        ),
        (
            Box::new(E::ReelementPrompt),
            "Đổi hệ: 1 trang bị và Linh Châu\nBậc 1, 21: 1 viên · bậc 51: 3 viên · bậc 101: 10 viên",
        ),
        (
            Box::new(E::ReelementNeed {
                item: s("Nhẫn Trơn +3"),
                element: s("Hỏa"),
                need: 1,
            }),
            "Đổi hệ: Nhẫn Trơn +3 (hệ Hỏa)\nCần 1 Linh Châu",
        ),
        (
            Box::new(E::ReelementNeedNoElement {
                item: s("Nhẫn Trơn"),
                need: 3,
            }),
            "Đổi hệ: Nhẫn Trơn (hệ không hệ)\nCần 3 Linh Châu",
        ),
        (
            Box::new(E::AlreadyElement {
                item: s("Nhẫn Trơn +3"),
                element: s("Hỏa"),
            }),
            "Nhẫn Trơn +3 đã là hệ Hỏa",
        ),
        (
            Box::new(E::NeedItems {
                need: 3,
                item: s("Thủy Linh Châu"),
                have: 2,
            }),
            "Cần 3 Thủy Linh Châu (đang có 2)",
        ),
        (
            Box::new(E::RingPrompt { rate: 50, n: 0 }),
            "Ghép Nhẫn Luyện Ngục: 50% thành công, miễn phí\nNhẫn: 0/2\nĐặt 2 nhẫn cùng tầng còn nguyên độ bền, ghép lên \
             tầng kế tiếp\nThất bại mất 1 nhẫn (nhẫn khoá giao dịch mất trước)",
        ),
        (Box::new(E::RingSameTier), "Cần 2 nhẫn cùng tầng"),
        (
            Box::new(E::RingWorn {
                item: s("Luyện Ngục Tầng 1"),
            }),
            "Luyện Ngục Tầng 1 chưa còn nguyên độ bền",
        ),
        (
            Box::new(E::RingTop {
                item: s("Luyện Ngục Tầng 4"),
            }),
            "Luyện Ngục Tầng 4 là tầng cao nhất",
        ),
        (
            Box::new(E::OpenPrompt {
                cost: 1,
                pill: s("Khai Linh Đan"),
                max: 8,
                common: 3,
                rare: 4,
                precious: 5,
                epic: 6,
            }),
            "Khai Linh: 1 thú cưng và 1 Khai Linh Đan\nMỗi lần +1 (tối đa +8), thêm % một chỉ số ngẫu nhiên\nThường 3%, Hiếm 4%, \
             Quý 5%, Sử Thi 6%",
        ),
        (
            Box::new(E::WashPrompt {
                item: s("Tẩy Linh Phù"),
            }),
            "Tẩy Linh: 1 thú cưng và 1 Tẩy Linh Phù\nThú về +0, xoá hết các dòng Khai Linh",
        ),
        (
            Box::new(E::ReleasePrompt),
            "Phóng sinh: đặt 1 thú cưng\nThú cưng sẽ mất hẳn",
        ),
        (
            Box::new(E::ReleasePromptRefund {
                n: 1,
                item: s("Khai Linh Đan"),
            }),
            "Phóng sinh: đặt 1 thú cưng\nThú cưng sẽ mất hẳn, nhận lại 1 Khai Linh Đan mỗi cấp +",
        ),
        (
            Box::new(E::SpiritMaxed {
                pet: s("Thú cưng Dơi nhỏ +8"),
                max: 8,
            }),
            "Thú cưng Dơi nhỏ +8 đã đạt cấp tối đa (+8)",
        ),
        (
            Box::new(E::OpenNeedPill {
                pet: s("Thú cưng Dơi nhỏ"),
                cost: 1,
                pill: s("Khai Linh Đan"),
            }),
            "Khai Linh: Thú cưng Dơi nhỏ\nCần 1 Khai Linh Đan",
        ),
        (
            Box::new(E::NeverOpened {
                pet: s("Thú cưng Slime"),
            }),
            "Thú cưng Slime chưa Khai Linh lần nào",
        ),
        (
            Box::new(E::WashNeedItem {
                pet: s("Thú cưng Slime +3"),
                item: s("Tẩy Linh Phù"),
            }),
            "Tẩy Linh: Thú cưng Slime +3\nCần 1 Tẩy Linh Phù",
        ),
        (
            Box::new(L::FeeXuKhoa { fee: 1_000 }),
            "Cần: 1.000 Xu khóa (không đủ sẽ sử dụng cả Xu)",
        ),
        (
            Box::new(L::Fee {
                fee: 2,
                currency: s("Xu"),
            }),
            "Cần: 2 Xu",
        ),
        (Box::new(L::Luong { luong: 0 }), "Cần: 0 Lượng"),
        (Box::new(L::Rate { rate: 16 }), "Tỉ lệ thành công: 16%"),
        (Box::new(L::FailTo { plus: 4 }), "Thất bại: về +4"),
        (Box::new(L::FuseTarget { level: 2 }), "Luyện thành Đá cấp 2"),
        (
            Box::new(L::FuseTargetLocked { level: 6 }),
            "Luyện thành Đá cấp 6 Khóa",
        ),
        (
            Box::new(L::Received {
                items: vec![(2, s("Đá cấp 1"))],
            }),
            "Nhận được: 2 Đá cấp 1, ",
        ),
        (
            Box::new(L::Received {
                items: vec![(3, s("Đá cấp 1")), (1, s("Đá cấp 4"))],
            }),
            "Nhận được: 3 Đá cấp 1, 1 Đá cấp 4, ",
        ),
        (
            Box::new(L::Transmute {
                source: s("Nhẫn Quỷ +1"),
                source_tier: s("II"),
                target: s("Anh Hùng Nhẫn"),
                target_tier: s("II"),
                item: s("Chuyển hoá trang bị sơ cấp"),
                max: 10,
                plus: 1,
                source_item: s("Nhẫn Quỷ"),
            }),
            "Nguồn: Nhẫn Quỷ +1 (bậc II)\nĐích: Anh Hùng Nhẫn (bậc II)\nVật phẩm: Chuyển hoá trang bị sơ cấp \
             (tối đa +10)\nSau khi chuyển: Anh Hùng Nhẫn +1 và bị khoá giao dịch, Nhẫn Quỷ về +0",
        ),
        (
            Box::new(L::Reelement {
                item: s("Nhẫn Trơn +3"),
                from: s("Hỏa"),
                to: s("Lôi"),
            }),
            "Đổi hệ: Nhẫn Trơn +3 (hệ Hỏa → Lôi)",
        ),
        (
            Box::new(L::ReelementFromNone {
                item: s("Nhẫn Trơn"),
                to: s("Lôi"),
            }),
            "Đổi hệ: Nhẫn Trơn (hệ không hệ → Lôi)",
        ),
        (
            Box::new(L::ItemCount {
                item: s("Lôi Linh Châu"),
                have: 5,
                need: 1,
            }),
            "Lôi Linh Châu: 5/1",
        ),
        (
            Box::new(L::ReelementLockedNote),
            "Dùng Linh Châu khoá thì trang bị khoá giao dịch",
        ),
        (
            Box::new(L::RingResult {
                item: s("Luyện Ngục Tầng 2"),
            }),
            "Thành công: Luyện Ngục Tầng 2",
        ),
        (
            Box::new(L::RingResultLocked {
                item: s("Luyện Ngục Tầng 2"),
            }),
            "Thành công: Luyện Ngục Tầng 2 (khoá giao dịch)",
        ),
        (
            Box::new(L::OpenHeader {
                pet: s("Thú cưng Dơi nhỏ"),
            }),
            "Khai Linh: Thú cưng Dơi nhỏ",
        ),
        (
            Box::new(L::OpenStep {
                level: 0,
                next: 1,
                pct: 3,
            }),
            "+0 → +1: thêm 3% một chỉ số ngẫu nhiên",
        ),
        (
            Box::new(L::PetLockedNote {
                item: s("Khai Linh Đan"),
            }),
            "Dùng Khai Linh Đan khoá thì thú cưng khoá giao dịch",
        ),
        (
            Box::new(L::WashHeader {
                pet: s("Thú cưng Slime +3"),
            }),
            "Tẩy Linh: Thú cưng Slime +3",
        ),
        (
            Box::new(L::WashStep { level: 3 }),
            "Về +0, xoá 3 lần Khai Linh",
        ),
        (
            Box::new(L::ReleaseHeader {
                pet: s("Thú cưng Slime +2"),
            }),
            "Phóng sinh: Thú cưng Slime +2",
        ),
        (Box::new(L::ReleaseGone), "Thú cưng sẽ mất hẳn"),
        (
            Box::new(L::ReleaseBack {
                qty: 2,
                item: s("Khai Linh Đan"),
            }),
            "Nhận lại: 2 Khai Linh Đan",
        ),
        (Box::new(L::ReleaseNothing), "Không nhận lại gì"),
        (
            Box::new(D::UpgradeOk {
                item: s("Kiếm gỗ"),
                plus: 3,
            }),
            "Nâng cấp thành công! Kiếm gỗ +3",
        ),
        (
            Box::new(D::UpgradeFail {
                item: s("Kiếm gỗ +4"),
            }),
            "Nâng cấp thất bại! Kiếm gỗ +4",
        ),
        (
            Box::new(D::UpgradeFailCharm {
                item: s("Kiếm gỗ +7"),
            }),
            "Nâng cấp thất bại! Bùa bảo vệ giữ Kiếm gỗ +7",
        ),
        (
            Box::new(D::FuseOk {
                item: s("Đá cấp 2"),
            }),
            "Luyện đá thành công! Nhận được 1 Đá cấp 2",
        ),
        (
            Box::new(D::FuseFail {
                lost: 1,
                kept: s("Đá cấp 1"),
            }),
            "Luyện đá thất bại! Mất 1 viên đá, còn lại 1 Đá cấp 1",
        ),
        (
            Box::new(D::Split {
                items: vec![(2, s("Đá cấp 1"))],
            }),
            "Tách đá thành công! Nhận được: 2 Đá cấp 1, ",
        ),
        (
            Box::new(D::Transmute {
                target: s("Anh Hùng Nhẫn +1"),
                source: s("Nhẫn Quỷ"),
            }),
            "Chuyển hoá thành công! Anh Hùng Nhẫn +1, Nhẫn Quỷ về +0",
        ),
        (
            Box::new(D::Reelement {
                item: s("Nhẫn Trơn +3"),
                element: s("Lôi"),
            }),
            "Đổi hệ thành công! Nhẫn Trơn +3 thành hệ Lôi",
        ),
        (
            Box::new(D::RingOk {
                item: s("Luyện Ngục Tầng 2"),
            }),
            "Ghép thành công! Nhận được Luyện Ngục Tầng 2",
        ),
        (
            Box::new(D::RingFail {
                item: s("Luyện Ngục Tầng 1"),
            }),
            "Ghép thất bại, mất 1 Luyện Ngục Tầng 1",
        ),
        (
            Box::new(D::SpiritOpen {
                pet: s("Thú cưng Dơi nhỏ +1"),
                pct: 3,
                stat: s("sức tấn công"),
            }),
            "Khai Linh thành công! Thú cưng Dơi nhỏ +1: thêm 3% sức tấn công",
        ),
        (
            Box::new(D::SpiritWash {
                pet: s("Thú cưng Slime"),
            }),
            "Tẩy Linh thành công! Thú cưng Slime về +0",
        ),
        (
            Box::new(D::SpiritRelease {
                pet: s("Thú cưng Slime +2"),
            }),
            "Đã phóng sinh Thú cưng Slime +2",
        ),
    ]
}

#[test]
fn smith_quote_lines_join_like_before() {
    use game_core::smith::QuoteLine;
    // Báo giá Luyện đá và Nâng cấp (thiếu Lượng) như câu `format!` cũ: các dòng nối bằng "\n".
    let lines: Vec<QuoteLine> = vec![
        SmithLine::FuseTargetLocked { level: 3 }.into(),
        SmithLine::FeeXuKhoa { fee: 7 }.into(),
        SmithLine::Rate { rate: 100 }.into(),
        SmithError::NoLuong.into(),
        game_core::action::GameError::Text("câu cũ".into()).into(),
    ];
    let text: Vec<String> = lines.iter().map(vi).collect();
    assert_eq!(
        text.join("\n"),
        "Luyện thành Đá cấp 3 Khóa\nCần: 7 Xu khóa (không đủ sẽ sử dụng cả Xu)\nTỉ lệ thành công: 100%\nKhông đủ Lượng để \
         thực hiện\ncâu cũ"
    );
}
