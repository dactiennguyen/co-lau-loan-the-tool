//! Bốn lỗi mà rust-i18n không tự báo (thiếu khoá thì người chơi thấy tên khoá, khoá khai hai lần thì một bản bị bỏ
//! im lặng, thiếu tham số thì người chơi thấy `%{x}`), và câu giữ đúng từng ký tự như trước khi chuyển sang i18n.

use std::collections::{BTreeMap, BTreeSet};
use std::path::Path;

use game_core::action::{CommonError, Msg, Notice, ProtocolError};
use game_core::auto::AutoError;
use game_core::battle::{BattleError, BattleNotice};
use game_core::boss::{BossError, BossNotice, BossText};
use game_core::common::Quality;
use game_core::inventory::{InventoryError, InventoryNotice};
use game_core::luyen_nguc::{LuyenNgucError, LuyenNgucNotice};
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
    each::<BattleError>(&mut v);
    each::<BattleNotice>(&mut v);
    each::<BossError>(&mut v);
    each::<BossNotice>(&mut v);
    each::<BossText>(&mut v);
    each::<LuyenNgucError>(&mut v);
    each::<LuyenNgucNotice>(&mut v);
    each::<AutoError>(&mut v);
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
        // battle (core::battle, mobs, handlers/fight)
        (Box::new(BattleError::Over), "Trận đã kết thúc"),
        (Box::new(BattleError::NotYourTurn), "Chưa tới lượt"),
        (Box::new(BattleError::BadMove), "Nước đi không hợp lệ"),
        (
            Box::new(BattleError::NoMana { need: 25, have: 0 }),
            "Không đủ nội lực: cần 25, có 0",
        ),
        (Box::new(BattleError::MobBusy), "Quái đang bị người khác đánh"),
        (Box::new(BattleError::MobDead), "Quái chưa hồi sinh"),
        (
            Box::new(BattleError::NoSuchMob { mob: 999 }),
            "Không có quái 999",
        ),
        (
            Box::new(BattleError::ComeCloser {
                mob: s("Sói Xám"),
            }),
            "Hãy lại gần Sói Xám để thách đấu",
        ),
        (Box::new(BattleError::NotInBattle), "Không ở trong trận"),
        (
            Box::new(BattleError::OutOfBattleOnly {
                item: s("Tẩy Tủy Đan"),
            }),
            "Tẩy Tủy Đan chỉ dùng được ngoài trận",
        ),
        (Box::new(BattleError::MpFull), "Nội lực đã đầy"),
        (Box::new(BattleError::HpMpFull), "HP và nội lực đã đầy"),
        (
            Box::new(BattleError::NotLearned {
                skill: s("Liệt Hỏa Chi Kiếm"),
            }),
            "Chưa học Liệt Hỏa Chi Kiếm",
        ),
        (
            Box::new(BattleError::NoBattleEffect {
                skill: s("Hồi Xuân"),
            }),
            "Hồi Xuân không có tác dụng trong trận",
        ),
        (
            Box::new(BattleNotice::LostExp { exp: 41 }),
            "Thua trận, mất 41 kinh nghiệm",
        ),
        (
            Box::new(BattleNotice::NoReward {
                mob: s("Lợn Rừng"),
                gap: 20,
            }),
            "Cao hơn Lợn Rừng quá 20 cấp: không có thưởng",
        ),
        (Box::new(BattleNotice::LevelUp { level: 2 }), "Lên cấp 2!"),
        // boss
        (
            Box::new(BossError::NotOpen {
                boss: s("Hổ Trắng"),
                at: s("21:00"),
            }),
            "Hổ Trắng chưa xuất hiện (lần tới lúc 21:00)",
        ),
        (
            Box::new(BossError::TooLow {
                level: 30,
                boss: s("Bạch Hổ"),
            }),
            "Cần đạt cấp 30 để đánh Bạch Hổ",
        ),
        (
            Box::new(BossError::NoSuchBoss { spawn: 7 }),
            "Không có boss thế giới 7",
        ),
        (
            Box::new(BossError::NotHere {
                boss: s("Thủ Lĩnh Mẫu"),
            }),
            "Thủ Lĩnh Mẫu chưa xuất hiện ở khu này",
        ),
        (
            Box::new(BossNotice::Escaped {
                boss: s("Hổ Trắng"),
            }),
            "Hổ Trắng đã tẩu thoát",
        ),
        (
            Box::new(BossNotice::MailSent {
                title: s("Quà tham gia Hổ Trắng"),
            }),
            "Quà tham gia Hổ Trắng đã gửi vào hộp thư",
        ),
        (
            Box::new(BossNotice::Opened {
                boss: s("Bạch Hổ"),
                map: s("Hang Bạch Hổ"),
            }),
            "Bạch Hổ đã phá vỡ Phong Ấn, đang ẩn náu tại Hang Bạch Hổ",
        ),
        (
            Box::new(BossNotice::Killed {
                boss: s("Bạch Hổ"),
                killer: s("?"),
            }),
            "Bạch Hổ vừa bị tiêu diệt bởi @?. Xem kết quả ở bảng công trạng",
        ),
        (
            Box::new(BossNotice::KilledLeaders {
                boss: s("Bạch Hổ"),
                killer: s("An"),
                leaders: s("@An (cấp 30–50) và @Bình (cấp 151+)"),
            }),
            "Bạch Hổ vừa bị tiêu diệt bởi @An, công lớn thuộc về @An (cấp 30–50) và @Bình (cấp 151+). Xem kết quả ở bảng công trạng",
        ),
        (
            Box::new(BossNotice::EscapedFrom {
                boss: s("Bạch Hổ"),
                map: s("Hang Bạch Hổ"),
            }),
            "Bạch Hổ đã tẩu thoát khỏi Hang Bạch Hổ",
        ),
        (
            Box::new(BossNotice::MapBossStill {
                boss: s("Hổ Tinh"),
                map: s("Bạch Nham"),
                zone: 79,
            }),
            "Hổ Tinh vẫn đang ở Bạch Nham khu 79",
        ),
        (
            Box::new(BossNotice::MapBossAppeared {
                boss: s("Hổ Tinh"),
                map: s("Tam Khê"),
                zone: 52,
            }),
            "Hổ Tinh đã xuất hiện tại Tam Khê khu 52",
        ),
        (
            Box::new(BossNotice::MapBossZones {
                boss: s("Thủ Lĩnh Sơn Tặc"),
                map: s("Làng Thanh Khê"),
                zones: vec![0, 1, 2],
            }),
            "BOSS Thủ Lĩnh Sơn Tặc đang ở Làng Thanh Khê: khu 0, 1, 2",
        ),
        (
            Box::new(BossText::TitleJoin { tier: 1, min: 1 }),
            "Quà tham gia bậc 1 (cấp 1+)",
        ),
        (
            Box::new(BossText::TitleJoinRange {
                tier: 1,
                min: 1,
                max: 50,
            }),
            "Quà tham gia bậc 1 (cấp 1–50)",
        ),
        (
            Box::new(BossText::TitleTop { rank: 1, tier: 1 }),
            "Hạng 1 bậc 1",
        ),
        (Box::new(BossText::TitleKiller), "Kết liễu"),
        (
            Box::new(BossText::Leader {
                name: s("Bình"),
                min: 151,
            }),
            "@Bình (cấp 151+)",
        ),
        (
            Box::new(BossText::LeaderRange {
                name: s("An"),
                min: 30,
                max: 50,
            }),
            "@An (cấp 30–50)",
        ),
        (Box::new(BossText::LeaderSep), " và "),
        (
            Box::new(BossText::MailJoinTitle {
                boss: s("Bạch Hổ Thống Lĩnh"),
            }),
            "Quà tham gia Bạch Hổ Thống Lĩnh",
        ),
        (
            Box::new(BossText::MailJoinBody {
                boss: s("Bạch Hổ Thống Lĩnh"),
                day: 21,
                month: 11,
                year: 2026,
                range: s("1-50"),
            }),
            "Bạn đã đánh Bạch Hổ Thống Lĩnh ngày 21/11/2026 đủ ngưỡng tham gia của bậc 1-50",
        ),
        (
            Box::new(BossText::MailTopTitle {
                rank: 2,
                boss: s("Hổ Trắng"),
            }),
            "Quà hạng 2 Hổ Trắng",
        ),
        (
            Box::new(BossText::MailTopBody {
                rank: 2,
                range: s("151+"),
                boss: s("Hổ Trắng"),
                day: 1,
                month: 2,
                year: 2027,
            }),
            "Bạn đứng hạng 2 về sát thương ở bậc 151+ khi đánh Hổ Trắng ngày 01/02/2027",
        ),
        (
            Box::new(BossText::MailKillerTitle {
                boss: s("Bạch Hổ Thống Lĩnh"),
            }),
            "Quà kết liễu Bạch Hổ Thống Lĩnh",
        ),
        (
            Box::new(BossText::MailKillerBody {
                boss: s("Hổ Trắng"),
                day: 5,
                month: 12,
                year: 2026,
            }),
            "Bạn đã kết liễu Hổ Trắng ngày 05/12/2026",
        ),
        (Box::new(BossText::PrizeXu { amount: 1100 }), "1100 Xu"),
        (
            Box::new(BossText::PrizeXuKhoa { amount: 5000 }),
            "5000 Xu khóa",
        ),
        (
            Box::new(BossText::PrizeItem {
                qty: 3,
                item: s("Đá cấp 5"),
            }),
            "3 Đá cấp 5",
        ),
        // luyen-nguc
        (
            Box::new(LuyenNgucError::NeedRing { floor: 1 }),
            "Cần đeo Nhẫn Luyện Ngục 1 trở lên còn độ bền để đánh quái ở đây",
        ),
        (
            Box::new(LuyenNgucNotice::NeedRing { floor: 4 }),
            "Cần đeo Nhẫn Luyện Ngục 4 trở lên còn độ bền để đánh quái ở đây",
        ),
        // auto
        (Box::new(AutoError::PickMobs), "Hãy chọn ít nhất một loại quái."),
        (
            Box::new(AutoError::LowLevel { level: 10 }),
            "Đạt cấp 10 để dùng tự động.",
        ),
        (
            Box::new(AutoError::NotHere),
            "Quái đã chọn không có ở bản đồ này.",
        ),
        (
            Box::new(AutoError::OutOfTime),
            "Đã hết giờ tự động, dùng Bùa Tự Động để cộng thêm giờ.",
        ),
        (Box::new(Quality::Rare), "Hiếm"),
    ];
    for (m, want) in cases {
        assert_eq!(vi(m.as_ref()), want, "{}", m.key());
    }
}
