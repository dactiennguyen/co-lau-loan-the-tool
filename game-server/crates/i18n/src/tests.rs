//! Bốn lỗi mà rust-i18n không tự báo (thiếu khoá thì người chơi thấy tên khoá, khoá khai hai lần thì một bản bị bỏ
//! im lặng, thiếu tham số thì người chơi thấy `%{x}`), và câu giữ đúng từng ký tự như trước khi chuyển sang i18n.

use std::collections::{BTreeMap, BTreeSet};
use std::path::Path;

use game_core::action::{CommonError, Msg, Notice, ProtocolError};
use game_core::chat::ChatError;
use game_core::common::Quality;
use game_core::craft::{CraftError, CraftNotice};
use game_core::friends::{FriendsError, FriendsNotice};
use game_core::giftcode::{GiftCodeError, GiftCodeNotice};
use game_core::ground::{GroundError, GroundNotice};
use game_core::inventory::{InventoryError, InventoryNotice};
use game_core::mail::{MailError, MailNotice, MailText};
use game_core::market::{MarketCategory, MarketError, MarketLabel, MarketNotice};
use game_core::open::{OpenError, OpenNotice};
use game_core::ranking::RankingError;
use game_core::shops::{ShopsError, ShopsNotice};
use game_core::zones::ZonesError;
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
    each::<ShopsError>(&mut v);
    each::<ShopsNotice>(&mut v);
    each::<MarketError>(&mut v);
    each::<MarketNotice>(&mut v);
    each::<MarketLabel>(&mut v);
    each::<MarketCategory>(&mut v);
    each::<CraftError>(&mut v);
    each::<CraftNotice>(&mut v);
    each::<GroundError>(&mut v);
    each::<GroundNotice>(&mut v);
    each::<OpenError>(&mut v);
    each::<OpenNotice>(&mut v);
    each::<RankingError>(&mut v);
    each::<MailError>(&mut v);
    each::<MailNotice>(&mut v);
    each::<MailText>(&mut v);
    each::<GiftCodeError>(&mut v);
    each::<GiftCodeNotice>(&mut v);
    each::<FriendsError>(&mut v);
    each::<FriendsNotice>(&mut v);
    each::<ChatError>(&mut v);
    each::<ZonesError>(&mut v);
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
        // Cửa hàng NPC, Đổi lượng.
        (Box::new(ShopsError::NoShop), "Không có cửa hàng này"),
        (Box::new(ShopsError::NoRow), "Cửa hàng không có món này"),
        (Box::new(ShopsError::BadQty), "Số lượng không chính xác!"),
        (
            Box::new(ShopsError::NotEnough {
                currency: s("Xu khóa"),
            }),
            "Không đủ Xu khóa để thực hiện",
        ),
        (
            Box::new(ShopsError::BagFull),
            "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa",
        ),
        (
            Box::new(ShopsError::NoExchange {
                npc: s("Bà Tư Hạnh"),
            }),
            "Bà Tư Hạnh không đổi lượng",
        ),
        (
            Box::new(ShopsError::ComeCloser {
                npc: s("Hướng Lão"),
            }),
            "Hãy lại gần Hướng Lão",
        ),
        (Box::new(ShopsError::NoOption), "Không có lựa chọn này"),
        (
            Box::new(ShopsNotice::Bought {
                qty: 1,
                item: s("Túi vải cấp 3"),
            }),
            "Bạn vừa mua thành công! 1 Túi vải cấp 3",
        ),
        (
            Box::new(ShopsNotice::Exchanged {
                amount: s("55.000"),
                currency: s("Xu khóa"),
            }),
            "Bạn vừa nhận được 55.000 Xu khóa",
        ),
        // Chợ trời.
        (Box::new(MarketError::NoCategory), "Không có mục này"),
        (Box::new(MarketError::NoSort), "Không có cách xếp này"),
        (
            Box::new(MarketError::QueryTooLong {
                max: game_core::market::QUERY_MAX,
            }),
            "Từ khoá tìm tối đa 32 ký tự",
        ),
        (Box::new(MarketNotice::Listed), "Rao bán vật phẩm thành công"),
        (
            Box::new(MarketNotice::CancelledToMail {
                item: s("Kiếm gỗ"),
            }),
            "Rương đã đầy, Kiếm gỗ đã gửi về hộp thư",
        ),
        (
            Box::new(MarketNotice::Cancelled {
                item: s("Kiếm gỗ"),
            }),
            "Đã nhận lại vật phẩm Kiếm gỗ",
        ),
        (Box::new(MarketNotice::Extended), "Gia hạn vật phẩm thành công"),
        (
            Box::new(game_core::market::rules()),
            "Phí đăng bán 1.000 Xu, bán trong 24 giờ, phí chợ 5% khi bán được. Tiền bán được và vật phẩm hết hạn gửi về \
             hộp thư.",
        ),
        (Box::new(MarketLabel::Selling), "Đang bán"),
        (Box::new(MarketCategory::Weapon), "Vũ Khí"),
        (Box::new(MarketCategory::Hat), "Nón"),
        (Box::new(MarketCategory::Shoes), "Giày"),
        (Box::new(MarketCategory::Armor), "Giáp"),
        (Box::new(MarketCategory::Necklace), "Dây Chuyền"),
        (Box::new(MarketCategory::Ring), "Nhẫn"),
        (Box::new(MarketCategory::Other), "Vật Phẩm Khác"),
        (Box::new(MarketCategory::Gems), "Đá Quý"),
        (Box::new(MarketCategory::Supplies), "Vật Dụng"),
        // Chế tạo.
        (Box::new(CraftError::NoRecipe), "Không có công thức này"),
        (
            Box::new(CraftError::LackGear),
            "Cần chọn đủ 2 loại nguyên liệu và Xu",
        ),
        (
            Box::new(CraftError::LevelToCraft {
                level: 51,
                recipe: s("Nón Bậc II"),
            }),
            "Cần đạt cấp 51 mới chế tạo được Nón Bậc II",
        ),
        (
            Box::new(CraftError::Lacking {
                items: s("20 Băng Tâm, 30 Kim Thạch, 30 Huyết Thạch"),
                recipe: s("Băng Kiếm"),
            }),
            "Cần 20 Băng Tâm, 30 Kim Thạch, 30 Huyết Thạch để chế tạo Băng Kiếm",
        ),
        (
            Box::new(CraftError::NeedMore {
                need: 20,
                item: s("Băng Tâm"),
                have: 2,
            }),
            "Cần 20 Băng Tâm (đang có 2)",
        ),
        (
            Box::new(CraftNotice::Received {
                item: s("Nhẫn Bậc I"),
            }),
            "Bạn vừa nhận được Nhẫn Bậc I",
        ),
        (
            Box::new(CraftNotice::ReceivedMany {
                qty: 2,
                item: s("Băng Kiếm"),
            }),
            "Bạn vừa nhận được 2 Băng Kiếm",
        ),
        (
            Box::new(CraftNotice::Failed {
                recipe: s("Cánh Tiên"),
                lost: s("1 Lông Vũ, 50 Kim Thạch, 50 Huyết Thạch"),
            }),
            "Chế tạo Cánh Tiên thất bại, mất 1 Lông Vũ, 50 Kim Thạch, 50 Huyết Thạch",
        ),
        // Đồ rơi.
        (Box::new(GroundError::Gone), "Không thể thực hiện"),
        (
            Box::new(GroundError::NotYours),
            "Không thể nhặt vật phẩm của người khác",
        ),
        (Box::new(GroundError::BagFull), "Rương đồ không đủ ô trống"),
        (
            Box::new(GroundNotice::Received {
                item: s("Áo vải"),
            }),
            "Bạn vừa nhận được Áo vải",
        ),
        (
            Box::new(GroundNotice::ReceivedMany {
                qty: 2,
                item: s("Bình máu nhỏ"),
            }),
            "Bạn vừa nhận được 2 Bình máu nhỏ",
        ),
        (
            Box::new(GroundNotice::ReceivedMoney {
                amount: s("1.639"),
                currency: s("Xu khóa"),
            }),
            "Bạn vừa nhận được 1.639 Xu khóa",
        ),
        // Đập trứng, mở rương.
        (
            Box::new(OpenError::NotOpenable {
                item: s("Đá cấp 1"),
            }),
            "Đá cấp 1 không mở được",
        ),
        (
            Box::new(OpenError::LevelToOpen {
                level: 51,
                item: s("Lam Thiết Bảo Rương"),
            }),
            "Cần đạt cấp 51 mới mở được Lam Thiết Bảo Rương",
        ),
        (
            Box::new(OpenError::NeedRoom {
                slots: game_core::open::FREE_SLOTS,
            }),
            "Cần ít nhất 3 ô trống trong hành trang để đập trứng",
        ),
        (
            Box::new(OpenError::LackFee {
                currency: s("Xu khóa"),
            }),
            "Bạn không đủ Xu khóa để đập trứng",
        ),
        (
            Box::new(OpenNotice::ReceivedGear {
                item: s("Nón Bậc II"),
            }),
            "Bạn vừa nhận được 1 Nón Bậc II",
        ),
        (
            Box::new(OpenNotice::ReceivedGearPlus {
                item: s("Nón Bậc II"),
                plus: 12,
            }),
            "Bạn vừa nhận được 1 Nón Bậc II +12",
        ),
        (
            Box::new(OpenNotice::ReceivedMoney {
                amount: s("327"),
                currency: s("Xu khóa"),
            }),
            "Bạn vừa nhận được 327 Xu khóa",
        ),
        (
            Box::new(OpenNotice::Received {
                qty: 1,
                item: s("Búa Sửa Chữa"),
            }),
            "Bạn vừa nhận được 1 Búa Sửa Chữa",
        ),
        (
            Box::new(OpenNotice::Opened {
                item: s("Rương Đá Nâng Cấp"),
            }),
            "Mở Rương Đá Nâng Cấp thành công",
        ),
        (
            Box::new(OpenNotice::Smashed {
                item: s("Trứng Gà"),
                fee: s("500"),
                currency: s("Xu khóa"),
            }),
            "Đập Trứng Gà thành công, trừ 500 Xu khóa",
        ),
        // Bảng xếp hạng.
        (Box::new(RankingError::BadTab), "Không thể thực hiện"),
    ];
    for (m, want) in cases {
        assert_eq!(vi(m.as_ref()), want, "{}", m.key());
    }
}

/// Câu của hòm thư, mã quà tặng, bạn bè, chat, khu (ảnh chụp lấy từ code trước refactor).
#[test]
fn texts_unchanged_mail_giftcode_friends_chat_zones() {
    use MailError as M;
    use MailNotice as MN;
    let s = String::from;
    let cases: Vec<(Box<dyn Msg>, &str)> = vec![
        (Box::new(M::NoGift), "Thư này không có quà"),
        (Box::new(M::AlreadyClaimed), "Thư này đã nhận quà rồi"),
        (
            Box::new(M::Expired),
            "Thư đã hết hạn, không nhận quà được nữa",
        ),
        (Box::new(M::FullBag), game_core::mail::FULL_BAG),
        (
            Box::new(M::FullBag),
            "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa",
        ),
        (Box::new(M::NotFound), "Thư không tồn tại"),
        (Box::new(M::NothingToClaim), "Không có quà nào để nhận"),
        (
            Box::new(M::HasGift),
            "Thư còn quà chưa nhận, hãy nhận quà trước khi xoá",
        ),
        (Box::new(M::Locked), "Vật phẩm không thể gửi!"),
        (Box::new(M::NoItems), "Chưa chọn vật phẩm để gửi!"),
        (Box::new(M::NoName), "Chưa nhập tên người nhận"),
        (Box::new(M::NoTitle), "Chưa nhập chủ đề"),
        (Box::new(M::SendToSelf), "Không thể gửi thư cho chính mình"),
        (Box::new(M::EmptySlot), "Ô túi không có vật phẩm"),
        (Box::new(M::NotEnough), "Không đủ số lượng để gửi"),
        (Box::new(M::SameSlot), "Một ô túi chỉ đính kèm được một lần"),
        (
            Box::new(M::NoSuchCharacter {
                name: s("Không Có Ai"),
            }),
            "Không tìm thấy nhân vật Không Có Ai",
        ),
        (
            Box::new(M::TooManyItems { max: 6 }),
            "Chỉ đính kèm được tối đa 6 vật phẩm",
        ),
        (
            Box::new(M::DailyLimit { max: 50 }),
            "Mỗi 24 giờ chỉ gửi được 50 thư, hãy thử lại sau",
        ),
        (Box::new(MN::Claimed { count: 2 }), "Đã nhận quà của 2 thư"),
        (
            Box::new(MN::ClaimedBagFull { count: 1 }),
            "Đã nhận quà của 1 thư, rương đã đầy",
        ),
        (Box::new(MN::Deleted { count: 3 }), "Đã xoá 3 thư"),
        (
            Box::new(MN::NoneDeleted),
            "Không có thư nào để xoá (thư còn quà không bị xoá)",
        ),
        (
            Box::new(MN::Sent { to: s("Lão Ngư") }),
            "Đã gửi thư cho Lão Ngư",
        ),
        (
            Box::new(MN::ConfirmSend {
                to: s("Lão Ngư"),
                attachments: 1,
                fee: 1_000,
            }),
            "Gửi thư cho Lão Ngư kèm 1 món, phí 1.000 Xu?",
        ),
        (
            Box::new(MailText::LevelTitle { level: 20 }),
            "Quà đạt cấp 20",
        ),
        (
            Box::new(MailText::LevelBody { level: 20 }),
            "Chúc mừng bạn đạt cấp 20! Bấm nhận để lấy quà.",
        ),
        (Box::new(GiftCodeError::Used), "Nhân vật này đã dùng mã rồi"),
        (Box::new(GiftCodeError::Unknown), "Mã không tồn tại"),
        (
            Box::new(GiftCodeError::TooFast),
            "Bạn nhập mã quá nhanh, vui lòng thử lại sau",
        ),
        (Box::new(GiftCodeError::Empty), "Bạn chưa nhập mã quà tặng."),
        (Box::new(GiftCodeError::Expired), "Mã đã hết hạn"),
        (
            Box::new(GiftCodeError::LowLevel),
            "Chưa đủ cấp để dùng mã này",
        ),
        (Box::new(GiftCodeError::NotYet), "Mã chưa đến ngày dùng"),
        (Box::new(GiftCodeError::SoldOut), "Mã đã hết lượt dùng"),
        (
            Box::new(GiftCodeError::NotYours),
            "Mã không dành cho nhân vật này",
        ),
        (Box::new(GiftCodeError::Taken), "Mã đã được sử dụng"),
        (Box::new(GiftCodeError::Disabled), "Mã đã ngừng sử dụng"),
        (
            Box::new(GiftCodeNotice::Redeemed),
            "Nhập mã thành công, phần thưởng đã được gửi vào hộp thư",
        ),
        (
            Box::new(FriendsError::AddSelf),
            "Không thể kết bạn với chính mình",
        ),
        (
            Box::new(FriendsError::NotFound),
            "Không tìm thấy nhân vật này",
        ),
        (
            Box::new(FriendsError::NotOnline),
            "Người này không trực tuyến",
        ),
        (
            Box::new(FriendsError::WhisperSelf),
            "Không thể chat riêng với chính mình",
        ),
        (
            Box::new(FriendsError::Already { name: s("Binh") }),
            "Binh đã có trong danh sách bạn bè",
        ),
        (
            Box::new(FriendsError::Full { max: 100 }),
            "Danh sách bạn bè đã đủ 100 người",
        ),
        (
            Box::new(FriendsError::NotAFriend),
            "Người này không có trong danh sách bạn bè",
        ),
        (
            Box::new(FriendsNotice::Added { name: s("Binh") }),
            "Đã thêm Binh vào danh sách bạn bè.",
        ),
        (
            Box::new(FriendsNotice::Removed { name: s("Binh") }),
            "Đã xóa Binh khỏi danh sách bạn bè",
        ),
        (Box::new(ChatError::Empty), "Chưa nhập nội dung chat."),
        (Box::new(ChatError::TooFast), "Bạn chat quá nhanh"),
        (
            Box::new(ChatError::TooLong { max: 120 }),
            "Tin nhắn dài quá, tối đa 120 ký tự",
        ),
        (
            Box::new(ChatError::NoSuchChannel { channel: 7 }),
            "Kênh chat không có: 7",
        ),
        (Box::new(ZonesError::Full), "Khu vực này đã đủ người"),
        (Box::new(ZonesError::Same), "Bạn đang ở khu vực này"),
        (
            Box::new(ZonesError::TooFast),
            "Đổi khu quá nhanh, vui lòng chờ một lát",
        ),
        (Box::new(ZonesError::NoSuchZone), "Không có khu vực này"),
        (Box::new(ZonesError::NotLoggedIn), "Chưa đăng nhập"),
        (Box::new(ZonesError::NoCharacter), "Chưa có nhân vật"),
    ];
    for (m, want) in cases {
        assert_eq!(vi(m.as_ref()), want, "{}", m.key());
    }
}
