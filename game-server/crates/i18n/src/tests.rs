//! Bốn lỗi mà rust-i18n không tự báo (thiếu khoá thì người chơi thấy tên khoá, khoá khai hai lần thì một bản bị bỏ
//! im lặng, thiếu tham số thì người chơi thấy `%{x}`), và câu giữ đúng từng ký tự như trước khi chuyển sang i18n.

use std::collections::{BTreeMap, BTreeSet};
use std::path::Path;

use game_core::action::{CommonError, GameError, Msg, Notice, ProtocolError};
use game_core::action::{CommonNotice, List, Name};
use game_core::activity::{ActivityError, ActivityLine, ActivityNotice, ActivityPrice};
use game_core::admin::perms::{Perm, PermGroup, PermInfo, Role, RoleInfo};
use game_core::admin::{AdminError, AdminText};
use game_core::announce::AnnounceError;
use game_core::arena::ranked::{RankedError, RankedNotice};
use game_core::arena::{ArenaError, ArenaText};
use game_core::auto::AutoError;
use game_core::battle::{BattleError, BattleNotice};
use game_core::boss::{BossError, BossNotice, BossText};
use game_core::characters::{CharactersError, OptionRow};
use game_core::chat::ChatError;
use game_core::clan::{
    ClanError, ClanLabel, ClanLog, ClanMail, ClanNotice, ClanSay, Role as ClanRole,
};
use game_core::common::Gender;
use game_core::common::Quality;
use game_core::craft::{CraftError, CraftNotice};
use game_core::daily::{DailyError, DailyNotice};
use game_core::friends::{FriendsError, FriendsNotice};
use game_core::gear::{Line, Stat, StatLower};
use game_core::giftcode::{GiftCodeError, GiftCodeNotice};
use game_core::gold_bar::{GoldBarNotice, GoldBarText};
use game_core::ground::{GroundError, GroundNotice};
use game_core::inventory::PointStat;
use game_core::inventory::{InventoryError, InventoryNotice};
use game_core::lucky::LuckyRow;
use game_core::lucky::{LuckyError, LuckyNotice, LuckyText};
use game_core::luyen_nguc::{LuyenNgucError, LuyenNgucNotice};
use game_core::mail::{MailError, MailNotice, MailText};
use game_core::market::MarketMail;
use game_core::market::{MarketCategory, MarketError, MarketLabel, MarketNotice};
use game_core::open::{OpenError, OpenNotice, OpenRow};
use game_core::quests::QuestNotice;
use game_core::ranking::RankingError;
use game_core::ranking::RankingLabel;
use game_core::rules::{AccountError, AccountNotice, WebError};
use game_core::shops::{ShopsError, ShopsNotice};
use game_core::smith::{CharmRates, ReelementNeeds, SmithDone, SmithError, SmithLine, StatList};
use game_core::social::SocialError;
use game_core::titles::{TitlesError, TitlesNotice};
use game_core::travel::TravelError;
use game_core::wallet::Currency;
use game_core::welfare::GiftPart;
use game_core::welfare::{PartName, WelfareError, WelfareNotice};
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
    each::<OpenRow>(&mut v);
    each::<RankingError>(&mut v);
    each::<MailError>(&mut v);
    each::<MailNotice>(&mut v);
    each::<MailText>(&mut v);
    each::<GiftCodeError>(&mut v);
    each::<GiftCodeNotice>(&mut v);
    each::<ClanError>(&mut v);
    each::<ClanNotice>(&mut v);
    each::<ClanLog>(&mut v);
    each::<ClanSay>(&mut v);
    each::<ClanMail>(&mut v);
    each::<ClanLabel>(&mut v);
    each::<game_core::clan::war::ClanWarError>(&mut v);
    each::<game_core::clan::war::ClanWarNotice>(&mut v);
    each::<game_core::clan::war::ClanWarSay>(&mut v);
    each::<game_core::clan::war::ClanWarMail>(&mut v);
    each::<game_core::clan::war::ClanWarLabel>(&mut v);
    each::<ClanRole>(&mut v);
    each::<FriendsError>(&mut v);
    each::<FriendsNotice>(&mut v);
    each::<SocialError>(&mut v);
    each::<ChatError>(&mut v);
    each::<ZonesError>(&mut v);
    each::<SmithError>(&mut v);
    each::<ReelementNeeds>(&mut v);
    each::<CharmRates>(&mut v);
    each::<StatList>(&mut v);
    each::<SmithLine>(&mut v);
    each::<SmithDone>(&mut v);
    each::<BattleError>(&mut v);
    each::<BattleNotice>(&mut v);
    each::<BossError>(&mut v);
    each::<BossNotice>(&mut v);
    each::<BossText>(&mut v);
    each::<LuyenNgucError>(&mut v);
    each::<LuyenNgucNotice>(&mut v);
    each::<ArenaError>(&mut v);
    each::<ArenaText>(&mut v);
    each::<RankedError>(&mut v);
    each::<RankedNotice>(&mut v);
    each::<TitlesError>(&mut v);
    each::<TitlesNotice>(&mut v);
    each::<AutoError>(&mut v);
    each::<DailyError>(&mut v);
    each::<DailyNotice>(&mut v);
    each::<PartName>(&mut v);
    each::<WelfareError>(&mut v);
    each::<WelfareNotice>(&mut v);
    each::<ActivityError>(&mut v);
    each::<ActivityNotice>(&mut v);
    each::<ActivityPrice>(&mut v);
    each::<GoldBarNotice>(&mut v);
    each::<GoldBarText>(&mut v);
    each::<LuckyError>(&mut v);
    each::<LuckyNotice>(&mut v);
    each::<LuckyText>(&mut v);
    each::<game_core::stash::StashError>(&mut v);
    each::<game_core::pin_lock::PinLockError>(&mut v);
    each::<game_core::pin_lock::PinLockNotice>(&mut v);
    each::<game_core::pin_lock::PinLockMail>(&mut v);
    each::<game_core::snow::SnowError>(&mut v);
    each::<game_core::snow::SnowNotice>(&mut v);
    each::<game_core::snow::SnowText>(&mut v);
    each::<game_core::spend::SpendError>(&mut v);
    each::<game_core::spend::SpendText>(&mut v);
    each::<game_core::spend::Source>(&mut v);
    each::<QuestNotice>(&mut v);
    each::<TravelError>(&mut v);
    each::<AccountError>(&mut v);
    each::<AccountNotice>(&mut v);
    each::<WebError>(&mut v);
    each::<CharactersError>(&mut v);
    each::<OptionRow>(&mut v);
    each::<Gender>(&mut v);
    each::<AdminError>(&mut v);
    each::<AdminText>(&mut v);
    each::<Perm>(&mut v);
    each::<PermGroup>(&mut v);
    each::<Role>(&mut v);
    each::<RoleInfo>(&mut v);
    each::<PermInfo>(&mut v);
    each::<AnnounceError>(&mut v);
    each::<game_core::history::ActionKind>(&mut v);
    each::<game_core::history::ActionResult>(&mut v);
    each::<game_core::history::LoginChannel>(&mut v);
    each::<game_core::history::LoginResult>(&mut v);
    each::<game_core::history::SessionEnd>(&mut v);
    each::<game_core::history::JournalKind>(&mut v);
    each::<game_core::alerts::AlertRule>(&mut v);
    each::<game_core::alerts::Severity>(&mut v);
    each::<game_core::alerts::AlertStatus>(&mut v);
    each::<CommonNotice>(&mut v);
    each::<Currency>(&mut v);
    each::<PointStat>(&mut v);
    each::<RankingLabel>(&mut v);
    each::<MarketMail>(&mut v);
    each::<game_core::donate::DonateError>(&mut v);
    each::<game_core::donate::DonateText>(&mut v);
    each::<game_core::referral::ReferralError>(&mut v);
    each::<game_core::referral::ReferralText>(&mut v);
    each::<game_core::profile::ProfileError>(&mut v);
    each::<game_core::profile::ProfileNotice>(&mut v);
    each::<game_core::donate::DonationStatus>(&mut v);
    each::<GiftPart>(&mut v);
    each::<game_core::device::DeviceNotice>(&mut v);
    each::<game_core::device::DeviceFlag>(&mut v);
    each::<game_core::recover::RecoverError>(&mut v);
    each::<game_core::recover::RecoverMail>(&mut v);
    each::<game_core::verify::VerifyError>(&mut v);
    each::<game_core::verify::VerifyNotice>(&mut v);
    each::<game_core::verify::VerifyMail>(&mut v);
    each::<game_core::register_guard::GuardError>(&mut v);
    each::<game_core::device::Platform>(&mut v);
    v.extend(Stat::ALL.map(|s| Box::new(s) as Box<dyn Msg>));
    v.extend(Stat::ALL.map(|s| Box::new(StatLower(s)) as Box<dyn Msg>));
    v.push(Box::new(LuckyRow::default()));
    v.push(Box::new(ActivityLine::default()));
    v.push(Box::new(List::<Currency>::Empty));
    v.push(Box::new(List::One(Currency::Xu)));
    v.push(Box::new(List::from(vec![Currency::Xu, Currency::Kim])));
    v.push(Box::new(Name::Money(Currency::Xu)));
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
    let full: GameError = CommonError::FullBag.into();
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
        (Box::new(CommonError::ServerError), "Lỗi máy chủ, thử lại sau"),
        (
            Box::new(CommonError::FullBag),
            "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa",
        ),
        (
            Box::new(ProtocolError::UnknownOpcode { opcode: 999 }),
            "Opcode không hỗ trợ: 999",
        ),
        (
            Box::new(ProtocolError::BadLayout {
                packet: s("Challenge"),
            }),
            "Gói Challenge sai bố cục",
        ),
        (
            Box::new(ProtocolError::TooManyConnections),
            "Quá nhiều kết nối từ địa chỉ này",
        ),
        (
            Box::new(ProtocolError::BadLength { len: 70000 }),
            "Độ dài gói sai: 70000",
        ),
        (Box::new(ProtocolError::TooFast), "Gửi gói quá nhanh"),
        (Box::new(ProtocolError::HelloFirst), "Phải gửi Hello trước"),
        (Box::new(ProtocolError::NotLoggedIn), "Chưa đăng nhập"),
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
            Box::new(N::ExpLocked {
                item: s("Ẩn Binh Phù (7 ngày)"),
                days: 7,
                hours: 0,
            }),
            "Đã dùng Ẩn Binh Phù (7 ngày): không nhận kinh nghiệm khi đánh, còn 7 ngày 0 giờ",
        ),
        (
            Box::new(N::ExpUnlocked),
            "Đã gỡ khóa kinh nghiệm: đánh lại nhận kinh nghiệm như thường",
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
                stat: PointStat::Power,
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
                currency: Currency::Xu,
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
            Box::new(BattleNotice::SurrenderLostExp { exp: 27 }),
            "Rời trận, mất 27 kinh nghiệm",
        ),
        (
            Box::new(BattleNotice::NoReward {
                mob: s("Lợn Rừng"),
                gap: 20,
            }),
            "Cao hơn Lợn Rừng quá 20 cấp: không có thưởng",
        ),
        (Box::new(CommonNotice::LevelUp { level: 2 }), "Lên cấp 2!"),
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
            Box::new(BossError::NoSuchSession { id: 12 }),
            "Không tìm thấy phiên boss 12",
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
            "Bạch Hổ vừa bị tiêu diệt bởi @?. Xem kết quả ở mục Bạch Hổ",
        ),
        (
            Box::new(BossNotice::KilledLeaders {
                boss: s("Bạch Hổ"),
                killer: s("An"),
                leaders: s("@Bình (151+) và @An (30-50)"),
            }),
            "Bạch Hổ vừa bị tiêu diệt bởi @An, công lớn thuộc về @Bình (151+) và @An (30-50). Xem kết quả ở mục Bạch Hổ",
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
            "Hổ Tinh vẫn đang tác oai tác quái tại Bạch Nham khu 79",
        ),
        (
            Box::new(BossNotice::MapBossAppeared {
                boss: s("Hổ Tinh"),
                map: s("Tam Khê"),
                zone: 52,
            }),
            "Yêu Ma loạn thế! Hổ Tinh đang tác oai tác quái tại Tam Khê khu 52",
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
            "@Bình (151+)",
        ),
        (
            Box::new(BossText::LeaderRange {
                name: s("An"),
                min: 30,
                max: 50,
            }),
            "@An (30-50)",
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
        // arena
        (
            Box::new(ArenaError::Wait { secs: 6 }),
            "Vui lòng chờ 6 giây để mời lại người này",
        ),
        (
            Box::new(ArenaError::LowLevel { level: 10 }),
            "Cần đạt cấp 10 để khiêu chiến",
        ),
        (
            Box::new(GameError::from(ArenaError::PrizeRange {
                currency: Currency::Kim,
                min: 10,
                max: 1_000,
            })),
            "Phần thưởng mỗi bên góp từ 10 tới 1.000 Kim",
        ),
        (
            Box::new(GameError::from(ArenaError::PrizeFoeNoMoney {
                name: s("An"),
                currency: Currency::Xu,
            })),
            "An không đủ Xu để góp phần thưởng",
        ),
        (
            Box::new(ArenaText::Watch {
                a: s("Thanh Long"),
                a_level: 35,
                b: s("Bạch Hổ"),
                b_level: 39,
            }),
            "[Đấu trường] Thanh Long (Lv.35) đang thi đấu với Bạch Hổ (Lv.39)",
        ),
        (
            Box::new(RankedError::OpensAt {
                time: s("20:00"),
                date: s("05/12"),
            }),
            "Đấu trường mở lúc 20:00 ngày 05/12",
        ),
        (
            Box::new(RankedNotice::PointsUnranked {
                range: s("101-150"),
                points: 1000,
                today: 0,
                daily: 3,
                week: 0,
                weekly: 15,
            }),
            "Bậc 101-150: 1000 điểm, chưa có hạng. Hôm nay 0/3 trận, tuần này 0 trận (cần 15 trận để xếp hạng).",
        ),
        (
            Box::new(RankedNotice::Points {
                range: s("101-150"),
                points: 983,
                rank: 16,
                today: 6,
                daily: 3,
                week: 13,
                weekly: 15,
            }),
            "Bậc 101-150: 983 điểm, hạng 16. Hôm nay 6/3 trận, tuần này 13 trận (cần 15 trận để xếp hạng).",
        ),
        (
            Box::new(RankedNotice::MissedWarn {
                missed: 2,
                limit: 3,
            }),
            "Bạn đã bỏ lỡ 2 lượt, bỏ lỡ lượt thứ 3 sẽ bị xử thua",
        ),
        (
            Box::new(RankedNotice::MailBody { matches: 3 }),
            "Bạn đã hoàn thành 3 trận Đấu trường hôm nay",
        ),
        (Box::new(RankingLabel::Arena { min: 101 }), "Đấu 101+"),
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
        // Cửa hàng NPC, Đổi Kim.
        (Box::new(ShopsError::NoShop), "Không có cửa hàng này"),
        (Box::new(ShopsError::NoRow), "Cửa hàng không có món này"),
        (Box::new(ShopsError::BadQty), "Số lượng không chính xác!"),
        (
            Box::new(ShopsError::NotEnough {
                currency: Currency::XuKhoa,
            }),
            "Không đủ Xu khóa để thực hiện",
        ),
        (
            Box::new(CommonError::FullBag),
            "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa",
        ),
        (
            Box::new(ShopsError::NoExchange {
                npc: s("Bà Tư Hạnh"),
            }),
            "Bà Tư Hạnh không đổi Kim",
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
                currency: Currency::XuKhoa,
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
            Box::new(game_core::market::rules(&Default::default())),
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
                currency: Currency::XuKhoa,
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
                currency: Currency::XuKhoa,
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
                currency: Currency::XuKhoa,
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
                currency: Currency::XuKhoa,
            }),
            "Đập Trứng Gà thành công, trừ 500 Xu khóa",
        ),
        (
            Box::new(OpenNotice::ReceivedMany {
                list: vec![
                    OpenRow::Money {
                        amount: s("1.250"),
                        currency: Currency::XuKhoa,
                    },
                    OpenRow::Item {
                        qty: s("3"),
                        item: s("Huyết Thạch"),
                    },
                    OpenRow::GearPlus {
                        qty: s("1"),
                        item: s("Nón Thần Long"),
                        plus: 12,
                    },
                ]
                .into(),
            }),
            "Nhận: 1.250 Xu khóa, 3 × Huyết Thạch, 1 × Nón Thần Long +12",
        ),
        (
            Box::new(OpenNotice::SmashedMany {
                count: 5,
                item: s("Trứng Gà"),
                fee: s("2.500"),
                currency: Currency::XuKhoa,
            }),
            "Đập 5 Trứng Gà thành công, trừ 2.500 Xu khóa",
        ),
        (
            Box::new(OpenNotice::OpenedMany {
                count: 3,
                item: s("Rương Đá Nâng Cấp"),
            }),
            "Mở 3 Rương Đá Nâng Cấp thành công",
        ),
        (
            Box::new(OpenNotice::Stopped {
                reason: Box::new(
                    OpenError::NeedRoom {
                        slots: game_core::open::FREE_SLOTS,
                    }
                    .into(),
                ),
                after: 3,
                asked: 10,
            }),
            "Cần ít nhất 3 ô trống trong hành trang để đập trứng. Đã dừng, mở được 3/10",
        ),
        // Bảng xếp hạng.
        (Box::new(RankingError::BadTab), "Không thể thực hiện"),
    ];
    let cases = cases
        .into_iter()
        .chain(daily_texts())
        .chain(welfare_texts())
        .chain(activity_texts())
        .chain(gold_bar_texts())
        .chain(lucky_texts())
        .chain(quest_texts())
        .chain(movement_texts());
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
        (Box::new(GiftCodeError::NotYet), "Mã chưa đến giờ dùng"),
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
        (Box::new(E::NoKim), "Không đủ Kim để thực hiện"),
        (Box::new(E::NoXu), "Không đủ Xu khóa và Xu để thực hiện"),
        (
            Box::new(E::NoCurrency {
                currency: Currency::Xu,
            }),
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
            Box::new(E::PlusLevelCap {
                item: s("Cánh Quỷ"),
                cap: 8,
                level: 101,
            }),
            "Cánh Quỷ: nhân vật cần cấp 101 để nâng quá +8",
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
            Box::new(E::ReelementPrompt {
                needs: ReelementNeeds::new(&[(vec![1, 21], 1), (vec![51], 3), (vec![101], 10)]),
            }),
            "Đổi hệ: 1 trang bị và Linh Châu\nBậc 1, 21: 1 viên · bậc 51: 3 viên · bậc 101: 10 viên",
        ),
        (
            Box::new(E::CharmNeedMore {
                item: s("Bùa bảo vệ sơ cấp"),
                rates: CharmRates::new(2, &[40, 60, 80, 100]),
            }),
            "Bùa bảo vệ sơ cấp: cần thêm bùa cùng loại\n2 bùa: 40%, 3 bùa: 60%, 4 bùa: 80%, 5 bùa: 100%",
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
            Box::new(E::ReelementMixed),
            "Linh Châu phải cùng loại (khoá và không khoá dùng chung được)",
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
                step: 3,
            }),
            "Khai Linh: 1 thú cưng và 1 Khai Linh Đan\nMỗi lần +1 (tối đa +8), thêm 3% một chỉ số ngẫu nhiên",
        ),
        (
            Box::new(E::WashPrompt {
                item: s("Tẩy Linh Phù"),
                keep: s("Định Linh Phù"),
            }),
            "Tẩy Linh: 1 thú cưng và 1 Tẩy Linh Phù\nThú về +0, xoá hết các dòng Khai Linh\nThêm 1 Định Linh Phù: giữ lại 1 \
             dòng, thú về cấp của dòng đó, tốn 1 Định Linh Phù mỗi cấp",
        ),
        (
            Box::new(E::WashChooseLine {
                item: s("Định Linh Phù"),
            }),
            "Chọn dòng Khai Linh giữ lại bằng Định Linh Phù",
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
            Box::new(E::GearWashPrompt {
                wing_cost: 1,
                wing_item: s("Tẩy Vũ Phù"),
                costume_cost: 2,
                costume_item: s("Tẩy Diện Phù"),
            }),
            "Tẩy chỉ số: 1 cánh và 1 Tẩy Vũ Phù, hoặc 1 cải trang và 2 Tẩy Diện Phù\nBốc lại mọi dòng chỉ số, giữ nguyên \
             cấp +",
        ),
        (
            Box::new(E::GearWashNeedItem {
                gear: s("Cánh Quỷ +5"),
                cost: 2,
                item: s("Tẩy Vũ Phù"),
            }),
            "Tẩy chỉ số: Cánh Quỷ +5\nCần 2 Tẩy Vũ Phù",
        ),
        (
            Box::new(E::GearWashWrongItem {
                gear: s("Cánh Quỷ +5"),
                item: s("Tẩy Vũ Phù"),
            }),
            "Cánh Quỷ +5 dùng Tẩy Vũ Phù",
        ),
        (
            Box::new(L::FeeXuKhoa { fee: 1_000 }),
            "Cần: 1.000 Xu khóa (không đủ sẽ sử dụng cả Xu)",
        ),
        (
            Box::new(L::Fee {
                fee: 2,
                currency: Currency::Xu,
            }),
            "Cần: 2 Xu",
        ),
        (Box::new(L::Kim { kim: 0 }), "Cần: 0 Kim"),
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
            Box::new(L::CharmResultMaybeLocked {
                item: s("Bùa bảo vệ trung cấp"),
                lock: 3000,
            }),
            "Ghép thành: Bùa bảo vệ trung cấp (30% khoá giao dịch)",
        ),
        (
            Box::new(L::CharmResultMaybeLocked {
                item: s("Bùa bảo vệ trung cấp"),
                lock: 3305,
            }),
            "Ghép thành: Bùa bảo vệ trung cấp (33,05% khoá giao dịch)",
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
            Box::new(L::WashKeepStep {
                stat: Stat::AttackPct.lower(),
                pct: 9,
                level: 3,
            }),
            "Giữ 9% sức tấn công, về +3, xoá các dòng còn lại",
        ),
        (
            Box::new(L::KeepChoice {
                stat: Stat::ExpPct.lower(),
                pct: 6,
                level: 2,
            }),
            "6% kinh nghiệm (về +2)",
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
            Box::new(D::CharmOk {
                item: s("Bùa bảo vệ trung cấp"),
            }),
            "Ghép thành công! Nhận được 1 Bùa bảo vệ trung cấp",
        ),
        (
            Box::new(D::CharmFail {
                lost: 2,
                item: s("Bùa bảo vệ sơ cấp"),
            }),
            "Ghép thất bại, mất 2 Bùa bảo vệ sơ cấp",
        ),
        (
            Box::new(D::SpiritOpen {
                pet: s("Thú cưng Dơi nhỏ +1"),
                pct: 3,
                stat: Stat::AttackPct.lower(),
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
            Box::new(D::SpiritWashKeep {
                pet: s("Thú cưng Slime +3"),
                pct: 9,
                stat: Stat::AttackPct.lower(),
            }),
            "Tẩy Linh thành công! Thú cưng Slime +3 giữ 9% sức tấn công",
        ),
        (
            Box::new(L::GearWashHeader {
                gear: s("Cánh Quỷ +5"),
            }),
            "Tẩy chỉ số: Cánh Quỷ +5",
        ),
        (
            Box::new(L::GearWashNow {
                stats: StatList::Empty,
            }),
            "Đang có: chưa có",
        ),
        (
            Box::new(L::GearWashNow {
                stats: StatList::new(&[Line { stat: Stat::HpPct, base: 10, plus: 8 }, Line { stat: Stat::Attack, base: 200, plus: 70 }]),
            }),
            "Đang có: sinh lực +18%, tấn công +270",
        ),
        (
            Box::new(L::GearWashStep { plus: 5 }),
            "Bốc lại mọi dòng, giữ nguyên +5. Chỉ số mới có thể thấp hơn",
        ),
        (
            Box::new(L::GearLockedNote {
                item: s("Tẩy Vũ Phù"),
            }),
            "Dùng Tẩy Vũ Phù khoá thì món khoá giao dịch",
        ),
        (
            Box::new(D::GearWash {
                gear: s("Cánh Quỷ +5"),
                stats: StatList::new(&[Line { stat: Stat::HpPct, base: 10, plus: 0 }]),
            }),
            "Tẩy thành công! Cánh Quỷ +5: sinh lực +10%",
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
    // Báo giá Luyện đá và Nâng cấp (thiếu Kim) như câu `format!` cũ: các dòng nối bằng "\n".
    let lines: Vec<QuoteLine> = vec![
        SmithLine::FuseTargetLocked { level: 3 }.into(),
        SmithLine::FeeXuKhoa { fee: 7 }.into(),
        SmithLine::Rate { rate: 100 }.into(),
        SmithError::NoKim.into(),
        game_core::action::GameError::Text("câu cũ".into()).into(),
    ];
    let text: Vec<String> = lines.iter().map(vi).collect();
    assert_eq!(
        text.join("\n"),
        "Luyện thành Đá cấp 3 Khóa\nCần: 7 Xu khóa (không đủ sẽ sử dụng cả Xu)\nTỉ lệ thành công: 100%\nKhông đủ Kim để \
         thực hiện\ncâu cũ"
    );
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
        (Box::new(CommonNotice::LevelUp { level: 25 }), "Lên cấp 25!"),
        (
            Box::new(CommonNotice::RewardExp { exp: 727 }),
            "727 kinh nghiệm",
        ),
        (Box::new(N::RewardXuKhoa { xu: 590 }), "590 xu khóa"),
        (Box::new(N::RewardXu { xu: 1200 }), "1200 xu"),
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
    let full = || Box::new(GameError::from(CommonError::FullBag));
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
        (Box::new(CommonError::FullBag), FULL_BAG),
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
                gift: vec![GiftPart::Item {
                    qty: 5,
                    item: s("Kim Đan Dược"),
                }]
                .into(),
            }),
            "Điểm danh ngày 20: nhận 5 Kim Đan Dược",
        ),
        (
            Box::new(N::MonthReward {
                need: 7,
                gift: vec![
                    GiftPart::Money {
                        amount: s("1.500"),
                        currency: Currency::XuKhoa,
                    },
                    GiftPart::Item {
                        qty: 1,
                        item: s("Vé may mắn"),
                    },
                ]
                .into(),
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

fn gold_bar_texts() -> Cases {
    use GoldBarNotice as N;
    let s = String::from;
    vec![
        (
            Box::new(N::Exchanged {
                amount: s("10"),
                currency: Currency::Kim,
            }),
            "Thanh vàng đã đầy, bạn nhận được 10 Kim.",
        ),
        (
            Box::new(N::ExchangedMany {
                times: 3,
                amount: s("30.000"),
                currency: Currency::Xu,
            }),
            "Thanh vàng đầy 3 lần, bạn nhận được 30.000 Xu.",
        ),
        (
            Box::new(N::Mailed {
                amount: s("10"),
                currency: Currency::Kim,
            }),
            "Thanh vàng đã đầy, 10 Kim đã gửi vào Hòm thư.",
        ),
        (
            Box::new(N::MailedMany {
                times: 3,
                amount: s("30.000"),
                currency: Currency::Xu,
            }),
            "Thanh vàng đầy 3 lần, 30.000 Xu đã gửi vào Hòm thư.",
        ),
        (Box::new(GoldBarText::MailTitle), "Thưởng Thanh vàng"),
        (
            Box::new(GoldBarText::MailBody { times: 3 }),
            "Thanh vàng của bạn đã đầy 3 lần. Bấm nhận để lấy thưởng.",
        ),
        (
            Box::new(N::WalletFull {
                currency: Currency::XuKhoa,
            }),
            "Thanh vàng đã đầy nhưng Xu khóa đã tới mức tối đa nên chưa đổi được.",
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
        (
            Box::new(E::NoPoints { cost: 50, left: 24 }),
            "Không đủ điểm để đổi (cần 50 điểm, còn 24 điểm).",
        ),
        (
            Box::new(E::ItemWeekly { max: 1 }),
            "Tuần này con đã đổi món này đủ 1 lần rồi.",
        ),
        (
            Box::new(E::ItemSoldOut {
                item: s("Đá cấp 5"),
            }),
            "Tuần này Đá cấp 5 đã hết suất đổi.",
        ),
        (
            Box::new(E::Stale),
            "Danh sách đổi vừa thay đổi, con mở lại để xem.",
        ),
        (
            Box::new(N::MenuItems {
                points: 74,
                need: 100,
                level: 79,
                xu: s("7.000"),
                cost: s("7.700"),
                left: 500,
                slots: 500,
                spend: 24,
            }),
            "Điểm năng động tuần này: 74/100\nHạn mức đổi (cấp 79): 7.000 Xu, cần 7.700 Xu khóa\nTuần này còn 500/500 \
             suất. Hết tuần lúc 00:00 thứ Hai.\nĐiểm còn để đổi vật phẩm: 24",
        ),
        (
            Box::new(N::HelpItems {
                quest_points: 5,
                quest_max: 3,
                steps: s("10 / 20 / 30"),
                win_points: 2,
                boss_level: 30,
                boss_points: 3,
                need: 100,
                slots: 500,
                items: vec![
                    ActivityLine {
                        qty: 5,
                        item: s("Đá cấp 5"),
                        price: ActivityPrice::PointsXu {
                            points: 50,
                            xu: s("10.000"),
                        },
                        weekly: 1,
                        slots: s("500"),
                    },
                    ActivityLine {
                        qty: 1,
                        item: s("Tẩy Tủy Đan"),
                        price: ActivityPrice::Points { points: 30 },
                        weekly: 2,
                        slots: s("1.000"),
                    },
                ]
                .into(),
            }),
            "Điểm năng động tính theo tuần (bắt đầu 00:00 thứ Hai): Nhận thưởng nhiệm vụ ngày: 5 điểm (tối đa 3 nhiệm \
             vụ / ngày); Thắng 10 / 20 / 30 trận đánh quái trong ngày: +2 điểm mỗi mốc (quái không quá thấp so với \
             con); Tham gia Bạch Hổ (cấp 30+): 3 điểm / ngày; Nhiệm vụ Bảo Điển ngày (khi có mùa): 1 điểm (tối đa 4 / \
             ngày). Đủ 100 điểm: đổi Xu khóa lấy Xu một lần mỗi tuần, hạn mức theo cấp. Mỗi tuần chỉ 500 người đổi đầu \
             tiên có suất. Đổi vật phẩm trừ vào điểm tuần này (đổi Xu vẫn tính đủ điểm đã kiếm; điểm đã trừ không kiếm \
             lại được trong tuần): 5 Đá cấp 5 giá 50 điểm + 10.000 Xu (mỗi người 1 lần / tuần; cả server 500 suất / tuần), 1 Tẩy \
             Tủy Đan giá 30 điểm (mỗi người 2 lần / tuần; cả server 1.000 suất / tuần).",
        ),
        (
            Box::new(N::ItemExchanged {
                qty: 5,
                item: s("Đá cấp 5"),
                price: ActivityPrice::Points { points: 50 },
                left: 24,
            }),
            "Bạn vừa đổi 50 điểm lấy 5 Đá cấp 5. Điểm còn để đổi: 24",
        ),
        (
            Box::new(N::ItemExchanged {
                qty: 5,
                item: s("Đá cấp 5"),
                price: ActivityPrice::PointsXu {
                    points: 50,
                    xu: s("10.000"),
                },
                left: 24,
            }),
            "Bạn vừa đổi 50 điểm + 10.000 Xu lấy 5 Đá cấp 5. Điểm còn để đổi: 24",
        ),
        (Box::new(N::RowExchange), "Đổi Xu"),
        (
            Box::new(N::RowItem {
                qty: 5,
                item: s("Đá cấp 5"),
                price: ActivityPrice::Points { points: 50 },
            }),
            "Đổi 5 Đá cấp 5 (50 điểm)",
        ),
        (
            Box::new(N::RowItem {
                qty: 5,
                item: s("Đá cấp 5"),
                price: ActivityPrice::PointsXu {
                    points: 50,
                    xu: s("10.000"),
                },
            }),
            "Đổi 5 Đá cấp 5 (50 điểm + 10.000 Xu)",
        ),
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
        (Box::new(CommonError::FullBag), FULL_BAG),
        (Box::new(E::Failed), "Không lật được"),
        (
            Box::new(N::Received {
                list: vec![
                    LuckyRow {
                        name: Name::Text(s("Đá cấp 5")),
                        qty: s("3"),
                    },
                    LuckyRow {
                        name: Name::Money(Currency::XuKhoa),
                        qty: s("3.000"),
                    },
                ]
                .into(),
            }),
            "Bạn nhận được: Đá cấp 5 x3, Xu khóa x3.000",
        ),
        (
            Box::new(N::Stopped {
                reason: Box::new(CommonError::FullBag.into()),
                after: 3,
            }),
            "Rương đã đầy. Vui lòng bỏ bớt đồ ra hoặc mua thêm ngăn chứa. Đã dừng sau 3 lượt",
        ),
        (
            Box::new(N::Milestone { need: 1000 }),
            "Đạt mốc 1.000 lượt: quà đã gửi vào Hòm thư",
        ),
        (
            Box::new(LuckyText::MilestoneTitle { need: 20 }),
            "Thưởng mốc 20 lượt Lật hình may mắn",
        ),
        (
            Box::new(LuckyText::MilestoneBody { need: 20 }),
            "Chúc mừng bạn đã lật đủ 20 lượt Lật hình may mắn trong đợt sự kiện! Bấm nhận để lấy quà.",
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
        (Box::new(CommonNotice::LevelUp { level: 2 }), "Lên cấp 2!"),
        (Box::new(CommonNotice::RewardExp { exp: 88 }), "88 kinh nghiệm"),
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

/// Câu của tài khoản, API web, tạo nhân vật (ảnh chụp lấy từ code trước refactor).
#[test]
fn texts_unchanged_accounts() {
    use AccountError as A;
    use CharactersError as C;
    use WebError as W;
    let s = String::from;
    let cases: Cases = vec![
        (
            Box::new(A::UsernameLength),
            "Tên tài khoản từ 6 đến 50 ký tự!",
        ),
        (
            Box::new(A::UsernameChars),
            "Tên tài khoản chỉ gồm chữ không dấu, số và dấu gạch dưới!",
        ),
        (Box::new(A::PasswordLength), "Mật khẩu từ 6 đến 50 ký tự!"),
        (
            Box::new(A::ConfirmMismatch),
            "Mật khẩu xác nhận chưa khớp, vui lòng nhập lại!",
        ),
        (Box::new(A::FullNameEmpty), "Vui lòng nhập họ và tên!"),
        (Box::new(A::FullNameLength), "Họ và tên từ 3 đến 100 ký tự!"),
        (Box::new(A::BirthDateEmpty), "Vui lòng chọn ngày sinh!"),
        (Box::new(A::BirthDateInvalid), "Ngày sinh không hợp lệ!"),
        (
            Box::new(A::BirthDateFuture),
            "Ngày sinh không được sau hôm nay!",
        ),
        (Box::new(A::EmailEmpty), "Vui lòng nhập email!"),
        (
            Box::new(A::EmailNotGmail),
            "Chỉ nhận email Gmail (đuôi @gmail.com)!",
        ),
        (Box::new(A::EmailInvalid), "Địa chỉ Gmail không hợp lệ!"),
        (
            Box::new(A::TooManyWrongPasswords { minutes: 7 }),
            "Sai mật khẩu quá nhiều lần, hãy thử lại sau 7 phút",
        ),
        (Box::new(AccountNotice::PasswordSaved), "Đã đổi mật khẩu"),
        (Box::new(A::UsernameTaken), "Tên tài khoản đã có người dùng"),
        (Box::new(A::WrongLogin), "Sai tên tài khoản hoặc mật khẩu"),
        (Box::new(A::EmptyLogin), "Chưa nhập tài khoản và mật khẩu!"),
        (
            Box::new(A::TooManyRegisters),
            "Địa chỉ này đã đăng ký quá nhiều tài khoản, hãy thử lại sau",
        ),
        (Box::new(A::TooManyLoginFails), "Sai mật khẩu quá nhiều lần"),
        (
            Box::new(A::PasswordChanged),
            "Mật khẩu của tài khoản vừa được đổi, hãy đăng nhập lại",
        ),
        (
            Box::new(A::RememberExpired),
            "Ghi nhớ đăng nhập trên máy này đã hết hạn, hãy nhập lại mật khẩu",
        ),
        (
            Box::new(A::LockedForever),
            "Tài khoản đã bị khoá vĩnh viễn.",
        ),
        (
            Box::new(A::LockedForeverReason {
                reason: s("Dùng phần mềm thứ ba"),
            }),
            "Tài khoản đã bị khoá vĩnh viễn. Lý do: Dùng phần mềm thứ ba",
        ),
        (
            Box::new(A::LockedUntil {
                until: s("10:30 01/12/2026"),
            }),
            "Tài khoản đã bị khoá tới 10:30 01/12/2026.",
        ),
        (
            Box::new(A::LockedUntilReason {
                until: s("10:30 01/12/2026"),
                reason: s("Dùng phần mềm thứ ba"),
            }),
            "Tài khoản đã bị khoá tới 10:30 01/12/2026. Lý do: Dùng phần mềm thứ ba",
        ),
        (
            Box::new(A::OldClient { server: 4 }),
            "Phiên bản game đã cũ, vui lòng cập nhật bản mới (server dùng giao thức 4)",
        ),
        (
            Box::new(A::UnsupportedProtocol { server: 4 }),
            "Phiên bản giao thức không hỗ trợ (server dùng 4)",
        ),
        // API web.
        (
            Box::new(W::SessionsOff),
            "Đăng nhập trên web chưa được bật, hãy đăng nhập trong game",
        ),
        (Box::new(W::NotLoggedIn), "Bạn chưa đăng nhập"),
        (
            Box::new(W::SessionEnded),
            "Phiên đăng nhập đã hết, hãy đăng nhập lại",
        ),
        (
            Box::new(W::TooManyRequests),
            "Gửi quá nhiều yêu cầu, hãy thử lại sau ít phút",
        ),
        (
            Box::new(W::TooManyFails),
            "Sai mật khẩu quá nhiều lần, hãy thử lại sau ít phút",
        ),
        (Box::new(W::TooLarge), "Thân request quá lớn (tối đa 4 KB)"),
        (Box::new(W::NotFound), "Không có đường dẫn API này"),
        (
            Box::new(W::WrongMethod),
            "Đường dẫn này không nhận method đó",
        ),
        (
            Box::new(W::NotJson),
            "Thân request phải là JSON (Content-Type: application/json)",
        ),
        (
            Box::new(W::BadBody {
                detail: s("missing field `x`"),
            }),
            "Thân request sai: missing field `x`",
        ),
        (Box::new(W::Other), "Lỗi"),
        (
            Box::new(W::CurrentEmpty),
            "Vui lòng nhập mật khẩu hiện tại!",
        ),
        (Box::new(W::CurrentWrong), "Mật khẩu hiện tại không đúng"),
        (
            Box::new(W::SamePassword),
            "Mật khẩu mới phải khác mật khẩu hiện tại!",
        ),
        // Tạo nhân vật.
        (Box::new(C::NameEmpty), "Chưa nhập tên nhân vật"),
        (Box::new(C::NameLength), "Tên nhân vật từ 5 đến 15 ký tự!"),
        (
            Box::new(C::NameChars),
            "Tên nhân vật chỉ gồm chữ không dấu (hoa, thường) và số!",
        ),
        (
            Box::new(C::NotChosen {
                row: OptionRow::Element,
            }),
            "Chưa chọn Hệ",
        ),
        (Box::new(C::HasCharacter), "Tài khoản đã có nhân vật"),
        (Box::new(C::NameTaken), "Tên nhân vật đã có người dùng"),
        (Box::new(OptionRow::Gender), "Giới Tính"),
        (Box::new(OptionRow::Face), "Khuôn Mặt"),
        (Box::new(OptionRow::Hair), "Kiểu Tóc"),
        (Box::new(OptionRow::Skin), "Màu Da"),
        (Box::new(OptionRow::HairColour), "Màu Tóc"),
        (Box::new(OptionRow::Element), "Hệ"),
        (Box::new(Gender::Male), "Nam"),
        (Box::new(Gender::Female), "Nữ"),
    ];
    for (m, want) in cases {
        assert_eq!(vi(m.as_ref()), want, "{}", m.key());
    }
    // Qua `GameError` (lời con của hàng vẫn dịch).
    let e: GameError = C::NotChosen {
        row: OptionRow::Skin,
    }
    .into();
    assert_eq!(vi(&e), "Chưa chọn Màu Da");
}

/// Câu của API quản trị giống hệt câu `format!` cũ trong `crates/admin` (trang quản trị và test HTTP hiện y như trước).
#[test]
fn texts_unchanged_admin() {
    use AdminError as E;
    use AdminText as T;
    let s = String::from;
    let cases: Cases = vec![
        (Box::new(E::BadBody { reason: s("expected value") }), "Thân request sai: expected value"),
        (Box::new(E::BadPath { reason: s("expected value") }), "Đường dẫn sai: expected value"),
        (Box::new(E::BadQuery { reason: s("expected value") }), "Tham số sai: expected value"),
        (Box::new(E::BodyTooLarge { kb: 3 }), "Thân request quá lớn (tối đa 3 KB)"),
        (Box::new(E::NeedJson), "Thân request phải là JSON (Content-Type: application/json)"),
        (Box::new(E::MethodNotAllowed), "Đường dẫn này không nhận method đó"),
        (Box::new(E::NoRoute), "Không có đường dẫn API này"),
        (Box::new(E::NoUi), "Server chưa bật trang quản trị (GAME_ADMIN_UI)"),
        (Box::new(E::Other), "Lỗi"),
        (Box::new(E::TooManyRequests), "Quá nhiều request, thử lại sau"),
        (Box::new(E::NotLoggedIn), "Chưa đăng nhập"),
        (Box::new(E::WrongLogin), "Sai tên đăng nhập hoặc mật khẩu"),
        (Box::new(E::AccountLocked), "Tài khoản quản trị đã bị khoá"),
        (Box::new(E::TokenExpired), "Phiên đăng nhập đã hết hạn"),
        (Box::new(E::LoginAgain), "Phiên đăng nhập đã hết, đăng nhập lại"),
        (Box::new(E::BasicGone), "Đăng nhập bằng Basic đã bỏ: lấy access token qua POST /auth/login rồi gửi Authorization: Bearer <token>"),
        (Box::new(E::LoginThrottled { wait: 3 }), "Sai quá nhiều lần, thử lại sau 3 giây"),
        (Box::new(E::SamePassword), "Mật khẩu mới phải khác mật khẩu cũ"),
        (Box::new(E::WrongCurrentPassword), "Mật khẩu đang dùng không đúng"),
        (Box::new(E::BadUsername { min: 3, max: 4 }), "Tên đăng nhập 3–4 ký tự, chỉ gồm chữ thường không dấu, số, _ . -"),
        (Box::new(E::BadPassword { min: 3, max: 4 }), "Mật khẩu phải 3–4 ký tự"),
        (Box::new(E::NoAdminAccount { id: 3 }), "Không có tài khoản quản trị 3"),
        (Box::new(E::UsernameTaken { username: s("tiheo") }), "Tên đăng nhập tiheo đã có"),
        (Box::new(E::CannotLockSelf), "Không khoá được chính mình"),
        (Box::new(E::LastOpenAdmin), "Phải còn ít nhất một tài khoản quản trị đang mở"),
        (
            Box::new(E::Forbidden {
                need: vec![Perm::WorldEdit, Perm::Gift].into(),
            }),
            "Tài khoản của bạn không có quyền Thế giới (Sửa), Tặng đồ/tiền",
        ),
        (Box::new(E::OwnPasswordElsewhere), "Mật khẩu của mình đổi ở Đổi mật khẩu (cần mật khẩu cũ)"),
        (Box::new(E::NoCharacter { id: 3 }), "Không có nhân vật 3"),
        (Box::new(E::NoAccount { username: s("tiheo") }), "Không có tài khoản tiheo"),
        (Box::new(E::NoPinLock), "Nhân vật chưa đặt mã khoá đồ"),
        (Box::new(E::NoReferral), "Nhân vật chưa nhập mã giới thiệu"),
        (Box::new(E::PlayerOnline), "Người chơi đang online"),
        (Box::new(E::PlayerOffline), "Người chơi không online"),
        (Box::new(E::KickPending), "Đã đẩy ra nhưng kết nối chưa rời game kịp, thử lại sau"),
        (Box::new(E::LockUntilPast), "Thời hạn khoá phải sau bây giờ"),
        (Box::new(E::NeedLockReason), "Cần lý do khoá"),
        (Box::new(E::ReasonTooLong { max: 3 }), "Lý do dài quá (tối đa 3 ký tự)"),
        (Box::new(E::PasswordSpaces), "Mật khẩu không được có khoảng trắng ở đầu hay cuối"),
        (Box::new(E::ListingGone), "Tin không còn trên Chợ trời"),
        (Box::new(E::NeedTitle), "Cần tiêu đề"),
        (Box::new(E::TitleTooLong { max: 3 }), "Tiêu đề dài quá (tối đa 3 ký tự)"),
        (Box::new(E::BodyTooLong { max: 3 }), "Nội dung dài quá (tối đa 3 ký tự)"),
        (Box::new(E::BadDedupKey { max: 3 }), "dedup_key cần 1–3 ký tự chữ, số, - _ : ."),
        (Box::new(E::MoneyPerMail { currency: s("Xu khóa"), max: 4 }), "Xu khóa tối đa 4 mỗi thư"),
        (Box::new(E::TooManyItems { max: 3 }), "Tối đa 3 món mỗi thư"),
        (Box::new(E::NoItem { id: 3 }), "Không có vật phẩm 3"),
        (Box::new(E::ItemQty { item: s("Kiếm gỗ"), max: 4 }), "Kiếm gỗ: số lượng cần 1–4"),
        (Box::new(E::BadRecipients { value: s("\"ai\"") }), "to là danh sách mã nhân vật hay \"all\", không phải \"ai\""),
        (Box::new(E::NoRecipients), "Chưa chọn người nhận"),
        (Box::new(E::TooManyRecipients { max: 3 }), "Tối đa 3 người nhận; gửi cho mọi người thì dùng \"all\""),
        (Box::new(E::MissingCharacters { ids: s("[3, 9]") }), "Không có nhân vật: [3, 9]"),
        (Box::new(E::NeedAnnouncement), "Cần nội dung thông báo"),
        (Box::new(E::NothingToEdit), "Không có gì để sửa"),
        (Box::new(E::LevelRange { max: 3 }), "Cấp cần 1–3"),
        (Box::new(E::ExpRange { max: 50 }), "EXP cộng thêm cần 1–50"),
        (Box::new(E::NoMap { id: 3 }), "Không có bản đồ 3"),
        (Box::new(E::NeedXY), "Đổi bản đồ thì cần cả x và y"),
        (Box::new(E::OutsideMapSize { map: s("Thanh Khê"), width: 4, height: 5 }), "Toạ độ ngoài Thanh Khê (4×5)"),
        (Box::new(E::NoQuest { id: 3 }), "Không có nhiệm vụ 3"),
        (Box::new(E::QuestSteps { quest: s("Tìm Lão Trư"), steps: 4 }), "Tìm Lão Trư chỉ có 4 bước (bước tính từ 0; bằng số bước là chờ nhận thưởng)"),
        (Box::new(E::ProgressMax { max: 3 }), "Tiến độ bước này tối đa 3"),
        (Box::new(E::MoneyTooLarge { currency: s("Xu khóa") }), "Xu khóa lớn quá"),
        (Box::new(E::OutsideMap), "Toạ độ ngoài bản đồ"),
        (Box::new(E::QtyRange { max: 3 }), "Số lượng cần 1–3"),
        (Box::new(E::NotGearNoStats { item: s("Kiếm gỗ") }), "Kiếm gỗ không phải trang bị: không có cường hoá, hệ, phẩm chất"),
        (Box::new(E::PetPlus { item: s("Kiếm gỗ") }), "Kiếm gỗ lên + bằng Khai Linh (Pháp sư → Chế tạo → Linh thú), không đặt cường hoá"),
        (Box::new(E::CostumePlus { item: s("Ninja Ảnh Sát"), max: 8 }), "Ninja Ảnh Sát là cải trang: cường hoá tối đa +8"),
        (Box::new(E::TermKeepsLock { item: s("Ninja Ảnh Sát") }), "Ninja Ảnh Sát đang đếm hạn hay đã hết hạn: không mở khoá được"),
        (Box::new(E::NoTerm { item: s("Kiếm gỗ") }), "Kiếm gỗ không phải cải trang: không đặt hạn dùng"),
        (Box::new(E::TermDays { max: 3650 }), "Hạn dùng cần 0–3650 ngày (0 là vĩnh viễn)"),
        (Box::new(E::PlusRange { max: 3 }), "Cường hoá cần 0–3"),
        (Box::new(E::BagElement), "Hệ cần 0 (không hệ), 1 Hỏa, 2 Lôi, 4 Thủy"),
        (Box::new(E::BagQuality), "Phẩm chất cần 0 Thường, 1 Hiếm, 2 Quý, 3 Sử Thi"),
        (Box::new(E::BagNoRoom { free: 3 }), "Túi không đủ ô trống (còn 3 ô)"),
        (Box::new(E::SlotChanged), "Ô này đã đổi từ lúc xem; tải lại rồi thử lại"),
        (Box::new(E::BagSlotEmpty { slot: 3 }), "Ô túi 3 trống"),
        (Box::new(E::RemoveQty { qty: 3 }), "Số lượng bỏ cần 1–3 (ô đang có 3)"),
        (Box::new(E::EquipSlotEmpty { slot: 3 }), "Ô trang bị 3 trống"),
        (Box::new(E::EquipWhole), "Đồ đang mặc chỉ bỏ được cả món"),
        (Box::new(E::NoConfigKey { key: s("shops"), keys: s("shops, maps") }), "Không có mục cấu hình shops (có: shops, maps)"),
        (Box::new(E::NoteTooLong { max: 3 }), "Ghi chú dài quá (tối đa 3 ký tự)"),
        (Box::new(E::StaleConfig { current: 3, yours: 4 }), "Có người vừa sửa mục này (phiên bản 3, bạn đang sửa trên 4); tải lại rồi sửa"),
        (Box::new(E::ConfigProblems { count: 3, first: s("shops: món 9 không có") }), "Bản sửa có 3 lỗi: shops: món 9 không có"),
        (Box::new(E::NoConfigVersion { id: 3, key: s("shops") }), "Không có phiên bản 3 của shops"),
        (Box::new(E::ResetFailed), "Không về mặc định được"),
        (Box::new(E::KeepNeedsNote), "Giữ bản sửa cần ghi chú: vì sao vẫn chạy bản sửa khi world.toml đã đổi"),
        (Box::new(E::NothingToKeep { key: s("shops") }), "Mục shops đang chạy mặc định world.toml, không có bản sửa để giữ"),
        (Box::new(E::WorldBossOpen { spawns: s("[7]"), reason: s("expected value") }), "Boss thế giới spawn [7]: expected value"),
        (
            Box::new(E::LevelBelowPlayers { max: 200, level: 251, name: s("An") }),
            "level_exp: cấp tối đa mới 200 thấp hơn cấp 251 của nhân vật An; không hạ cấp tối đa dưới cấp người chơi đã đạt",
        ),
        (
            Box::new(E::ItemGroupInUse { key: s("tien"), places: s("drop_band 1–10 rương 2") }),
            "item_groups: nhóm tien đang được dùng ở drop_band 1–10 rương 2; không bỏ hay đổi mã được (đổi bảng rơi sang nhóm khác trước)",
        ),
        (Box::new(E::DraftProblems { first: s("shops: món 9 không có") }), "Bản nháp có lỗi: shops: món 9 không có"),
        (Box::new(E::NoMob { id: 3 }), "Không có quái 3"),
        (Box::new(E::BatchName { max: 3 }), "Tên lô cần 1–3 ký tự"),
        (Box::new(E::BatchCount { max: 3 }), "Số mã cần 1–3"),
        (Box::new(E::BatchGone), "Lô vừa tạo không còn"),
        (Box::new(E::BatchShort { count: 3, id: 4 }), "Chỉ tạo được 3 mã (lô 4): tăng độ dài phần ngẫu nhiên rồi tạo lô khác"),
        (Box::new(E::NoBatch { id: 3 }), "Không có lô 3"),
        (Box::new(E::NoTab { tab: 3 }), "Không có tab 3"),
        (Box::new(E::NoSource { source: s("abc") }), "Không có nguồn abc"),
        (Box::new(E::DaysRange { max: 3 }), "Số ngày cần 1–3"),
        (Box::new(E::BadMobList), "mobs: mã quái cách nhau dấu phẩy"),
        (Box::new(E::NoBoss { spawn: 3 }), "Không có boss ở spawn 3"),
        (
            Box::new(E::NoBossSession { id: 12 }),
            "Không có phiên boss 12",
        ),
        (Box::new(E::BossOpen), "Boss đang mở rồi"),
        (Box::new(E::NoWorldFile), "Server không chạy từ file world.toml (dữ liệu đi kèm)"),
        (Box::new(E::SimElement), "Hệ cần 1 (Hỏa), 2 (Lôi) hay 4 (Thủy)"),
        (Box::new(E::NotGear { id: 3 }), "Vật phẩm 3 không phải trang bị"),
        (Box::new(E::SimGearRange), "Phẩm chất 0–3, cường hoá 0–16 (vũ khí 0–20)"),
        (Box::new(E::NoSkill { id: 3 }), "Không có kỹ năng 3"),
        (Box::new(E::RunsRange { max: 3 }), "Số lần chạy 1–3"),
        (Box::new(E::BadPolicy), "policy là \"greedy\" hay \"greedy_skill\""),
        (Box::new(E::CharacterOrPlayer), "Chỉ gửi một trong characterId hay player"),
        (Box::new(E::NeedCharacterOrPlayer), "Cần characterId hay player"),
        (Box::new(E::SimBusy), "Đang chạy một mô phỏng khác, thử lại sau"),
        (Box::new(E::StaleEvents { current: 3, yours: 4 }), "Có người vừa sửa sự kiện (phiên bản 3, bạn đang sửa trên 4); tải lại rồi sửa"),
        (Box::new(E::NoEvent { id: 3 }), "Không có sự kiện 3"),
        (Box::new(E::NotMapBoss { spawn: 3 }), "Spawn 3 không phải boss bản đồ"),
        (Box::new(E::NothingToChange), "Không có gì để đổi (enabled, zones, count, hp, respawnSecs)"),
        (Box::new(E::MapBossRemoved { spawn: 3 }), "Spawn 3 vừa bị bỏ khỏi bảng boss bản đồ; tải lại"),
        (Box::new(E::BossDisabled), "Boss đang tắt; bật lên trước"),
        (Box::new(E::BossFull), "Đủ con rồi, không con nào đang chờ ra"),
        (Box::new(E::SearchTooLong { max: 3 }), "Chuỗi tìm dài quá (tối đa 3 ký tự)"),
        (Box::new(E::LevelOrder), "Cấp từ phải ≤ cấp tới"),
        (Box::new(E::BadSort { sort: s("x"), options: s("id, level, -level") }), "sort không có: x (id, level, -level)"),
        (Box::new(E::FieldTooLong { field: s("actor"), max: 4 }), "actor dài quá (tối đa 4 ký tự)"),
        (Box::new(E::FromBeforeTo), "from phải trước to"),
        (Box::new(E::SellerTooLong { max: 3 }), "Tên người bán dài quá (tối đa 3 ký tự)"),
        (Box::new(E::PriceOrder), "Giá từ phải ≤ giá tới"),
        (Box::new(E::AmountOrder { field: s("xu") }), "Khoảng xu: số từ phải ≤ số tới"),
        (Box::new(T::ConfigDropBands), "Đồ rơi theo cấp quái"),
        (Box::new(T::ConfigMobDrops), "Đồ rơi riêng từng quái"),
        (Box::new(T::ConfigDropQuality), "Phẩm chất đồ rơi"),
        (Box::new(T::ConfigShops), "Cửa hàng"),
        (Box::new(T::ConfigKimExchange), "Đổi Kim"),
        (Box::new(T::ConfigMapBosses), "Boss bản đồ"),
        (Box::new(T::ConfigMaps), "Tên bản đồ"),
        (Box::new(T::ConfigNpcs), "NPC"),
        (Box::new(T::ConfigPortals), "Cổng"),
        (Box::new(T::ConfigMobs), "Chỉ số quái"),
        (Box::new(T::ConfigSpawns), "Chỗ quái đứng"),
        (Box::new(T::ConfigQuests), "Nhiệm vụ"),
        (Box::new(T::ConfigGiftCodes), "Mã quà tặng"),
        (Box::new(T::ConfigLuckyFlip), "Lật hình may mắn"),
        (Box::new(T::ConfigSpendEvent), "Quà tri ân"),
        (Box::new(T::ConfigSnowEvent), "Sự kiện Noel"),
        (Box::new(T::ConfigSmith), "Pháp sư"),
        (Box::new(T::ConfigCrafts), "Chế tạo"),
        (Box::new(T::ConfigWelfare), "Phúc lợi"),
        (Box::new(T::ConfigDaily), "Nhiệm vụ hằng ngày"),
        (Box::new(T::ConfigWorldBosses), "Boss thế giới"),
        (Box::new(T::ConfigOpen), "Mở hộp"),
        (Box::new(T::ConfigGear), "Trang bị"),
        (Box::new(T::ConfigLevelMail), "Quà lên cấp"),
        (Box::new(T::ConfigLevelExp), "Bảng EXP lên cấp"),
        (Box::new(T::ConfigMarket), "Chợ trời"),
        (Box::new(T::ConfigBattle), "Luật trận"),
        (Box::new(T::ConfigCharacter), "Chỉ số nhân vật"),
        (Box::new(T::ConfigAuto), "Giờ tự động"),
        (Box::new(T::ConfigActivity), "Điểm năng động"),
        (Box::new(T::ConfigArena), "Đấu Trường"),
        (Box::new(T::ConfigClanCamp), "Doanh Trại sứ quân"),
        (Box::new(T::ConfigClanRaid), "Tiễu phỉ"),
        (Box::new(T::ConfigGround), "Đồ rơi trên đất"),
        (Box::new(T::ConfigLuyenNguc), "Luyện Ngục"),
        (Box::new(T::ConfigGoldBar), "Thanh vàng"),
        (Box::new(T::ConfigPinLock), "Khoá đồ"),
        (Box::new(T::ConfigReferral), "Mã giới thiệu"),
        (Box::new(T::ConfigProfile), "Đổi tên, ngoại hình"),
        (Box::new(T::ConfigElements), "Hệ số theo hệ"),
        (Box::new(T::ConfigItemGroups), "Nhóm vật phẩm"),
        (Box::new(T::ConfigPets), "Thú cưng"),
        (Box::new(T::KindMoney), "Tiền"),
        (Box::new(T::KindGear), "Trang bị"),
        (Box::new(T::KindStone), "Đá"),
        (Box::new(T::KindCharm), "Bùa"),
        (Box::new(T::KindUsable), "Dùng được"),
        (Box::new(T::KindOther), "Khác"),
        (Box::new(T::MobNumber { id: 3 }), "Quái #3"),
        (Box::new(T::SkillNumber { id: 3 }), "Kỹ năng #3"),
        (Box::new(T::QuestNumber { id: 3 }), "Nhiệm vụ #3"),
        (Box::new(T::LevelBand { lo: 3, hi: 4 }), "Cấp 3–4"),
        (Box::new(T::QuestAwaitingReward), "Xong các bước, chờ nhận thưởng"),
        (Box::new(T::Restored { id: 3 }), "Quay lại phiên bản 3"),
        (Box::new(T::Batch), "Lô"),
    ];
    for (m, want) in cases {
        assert_eq!(vi(m.as_ref()), want, "{}", m.key());
    }
}

/// Câu của tiền, chỉ số, danh sách, thư Chợ trời, cửa hàng, túi vải, xếp hạng sau khi chuyển khỏi `format!` (ảnh chụp lấy
/// từ code trước refactor: wallet, gear::Stat::name, model::STATS, items::expand/wear, market, shops, npc_menu, ranking).
#[test]
fn texts_unchanged_helpers() {
    use InventoryError as IE;
    use InventoryNotice as IN;
    use MarketError as ME;
    use MarketMail as MM;
    use RankingLabel as R;
    let s = String::from;
    let mut cases: Cases =
        vec![
        // wallet
        (Box::new(Currency::Xu), "Xu"),
        (Box::new(Currency::XuKhoa), "Xu khóa"),
        (Box::new(Currency::Kim), "Kim"),
        (
            Box::new(CommonError::NoMoney {
                currency: Currency::Xu,
            }),
            "Không đủ Xu để thực hiện",
        ),
        (
            Box::new(CommonError::NoMoney {
                currency: Currency::Kim,
            }),
            "Không đủ Kim để thực hiện",
        ),
        (
            Box::new(CommonError::MoneyFull {
                currency: Currency::XuKhoa,
            }),
            "Xu khóa đã tới mức tối đa, không nhận thêm được",
        ),
        (
            Box::new(CommonError::NoFee),
            "Không đủ Xu khóa và Xu để thực hiện",
        ),
        // npc_menu::reach, unavailable_notice
        (
            Box::new(CommonError::GoToNpc {
                map: s("Làng Khởi Đầu"),
                npc: s("Trưởng Làng"),
            }),
            "Hãy đến Làng Khởi Đầu để gặp Trưởng Làng",
        ),
        (
            Box::new(CommonError::TalkCloser {
                npc: s("Trưởng Làng"),
            }),
            "Hãy lại gần Trưởng Làng để nói chuyện",
        ),
        (
            Box::new(CommonNotice::Unavailable { label: s("Tách đá") }),
            "Tách đá: chức năng này chưa mở.",
        ),
        // Lên cấp, kinh nghiệm (trận, nhiệm vụ, nhiệm vụ ngày)
        (Box::new(CommonNotice::LevelUp { level: 37 }), "Lên cấp 37!"),
        (
            Box::new(CommonNotice::RewardExp { exp: 1500 }),
            "1500 kinh nghiệm",
        ),
        // model::STATS
        (Box::new(PointStat::Power), "Cường Lực"),
        (Box::new(PointStat::Agility), "Thân Pháp"),
        (Box::new(PointStat::Inner), "Nội Lực"),
        (Box::new(PointStat::Vitality), "Thể Lực"),
        // items::expand, items::wear
        (Box::new(IE::BagMax { max: 90 }), "Hành trang đã đạt tối đa 90 ô"),
        (
            Box::new(IE::BagNeedLevel { level: 1 }),
            "Phải dùng Túi vải cấp 1 trước",
        ),
        (
            Box::new(IE::BagLevelUsed { level: 3 }),
            "Đã dùng Túi vải cấp 3 rồi",
        ),
        (Box::new(IN::Broken { item: s("Áo vải") }), "Áo vải đã hỏng"),
        (
            Box::new(IN::NearlyBroken { item: s("Kiếm gỗ") }),
            "Kiếm gỗ sắp hỏng, hãy sửa",
        ),
        // shops
        (
            Box::new(ShopsError::Stale),
            "Cửa hàng vừa cập nhật, hãy mở lại",
        ),
        (Box::new(ShopsNotice::NpcShopName), "Cửa hàng"),
        (Box::new(ShopsNotice::ExchangeText), "Con muốn đổi gì."),
        (
            Box::new(ShopsNotice::ExchangeLabel {
                kim: 50,
                amount: s("50.000"),
                currency: Currency::Xu,
            }),
            "50 Kim nhận 50.000 Xu",
        ),
        (
            Box::new(ShopsNotice::ExchangeLabel {
                kim: 50,
                amount: s("55.000"),
                currency: Currency::XuKhoa,
            }),
            "50 Kim nhận 55.000 Xu khóa",
        ),
        // ranking::TABS
        (Box::new(R::Masters), "Cao thủ"),
        (Box::new(R::Lords), "Sứ quân"),
        (Box::new(R::Provinces), "12 châu"),
        (Box::new(R::Plus), "Cường hoá"),
        (Box::new(R::Fire), "Hỏa"),
        (Box::new(R::Thunder), "Lôi"),
        (Box::new(R::Water), "Thủy"),
        (Box::new(R::LevelColumn), "Cấp độ"),
        (Box::new(R::LevelShortColumn), "Cấp"),
        (Box::new(R::PlusColumn), "Tổng cấp"),
        (Box::new(R::Fame), "Danh vọng"),
        (Box::new(R::FameColumn), "Danh vọng"),
        // mail::SYSTEM
        (Box::new(MailText::Sender), "Hệ Thống"),
        // market
        (
            Box::new(ME::BadPrice {
                min: s("1.000"),
                max: s("100.000.000"),
                currency: Currency::Xu,
            }),
            "Giá bán phải từ 1.000 tới 100.000.000 Xu",
        ),
        // Bán bằng Kim (chủ game chọn 13/12).
        (
            Box::new(ME::BadPrice {
                min: s("1"),
                max: s("100.000"),
                currency: Currency::Kim,
            }),
            "Giá bán phải từ 1 tới 100.000 Kim",
        ),
        (Box::new(ME::NoCurrency), "Chỉ rao bán được bằng Xu hoặc Kim"),
        (
            Box::new(ME::KimOff),
            "Chợ trời đang tạm ngừng rao bán bằng Kim",
        ),
        (Box::new(ME::NoBagItem), "Ô túi không có vật phẩm"),
        (Box::new(ME::NotEnoughQty), "Không đủ số lượng để rao bán"),
        (Box::new(ME::NotListable), "Vật phẩm không thể rao bán!"),
        (
            Box::new(ME::TooManyListings { max: 20 }),
            "Chỉ được rao bán tối đa 20 vật phẩm",
        ),
        (
            Box::new(ME::OwnListing),
            "Không thể mua vật phẩm của chính mình",
        ),
        (Box::new(ME::Gone), "Vật phẩm không còn trên chợ"),
        (Box::new(MM::CancelTitle), "Chợ trời: thu hồi vật phẩm"),
        (
            Box::new(MM::CancelBody {
                item: s("Kiếm gỗ"),
                qty: 2,
            }),
            "Rương đã đầy, Kiếm gỗ x2 thu hồi từ Chợ trời được gửi về hộp thư.",
        ),
        (Box::new(MM::SoldTitle), "Chợ trời: đã bán vật phẩm"),
        (
            Box::new(MM::SoldBody {
                item: s("Kiếm gỗ"),
                qty: 1,
                price: s("20.000"),
                percent: 5,
                fee: s("1.000"),
                net: s("19.000"),
                currency: Currency::Xu,
            }),
            "Kiếm gỗ x1 đã bán được 20.000 Xu. Phí chợ 5%: 1.000 Xu, thực nhận 19.000 Xu.",
        ),
        (
            Box::new(MM::SoldBody {
                item: s("Kiếm gỗ"),
                qty: 1,
                price: s("200"),
                percent: 5,
                fee: s("10"),
                net: s("190"),
                currency: Currency::Kim,
            }),
            "Kiếm gỗ x1 đã bán được 200 Kim. Phí chợ 5%: 10 Kim, thực nhận 190 Kim.",
        ),
        (Box::new(MM::ExpiredTitle), "Chợ trời: vật phẩm hết hạn"),
        (
            Box::new(MM::ExpiredBody {
                item: s("Bình máu nhỏ"),
                qty: 10,
            }),
            "Bình máu nhỏ x10 không bán được trong 24 giờ, vật phẩm được gửi trả về hộp thư.",
        ),
        (Box::new(MM::RemovedTitle), "Chợ trời: vật phẩm bị gỡ"),
        (
            Box::new(MM::RemovedBody {
                item: s("Kiếm gỗ"),
                qty: 1,
            }),
            "Kiếm gỗ x1 đã bị quản trị viên gỡ khỏi Chợ trời, vật phẩm được gửi trả về hộp thư.",
        ),
        // welfare::Gift::text, lucky::received_list: các phần nối bằng ", "
        (Box::new(List::<GiftPart>::Empty), ""),
        (
            Box::new(List::from(vec![
                GiftPart::Money {
                    amount: s("1.500"),
                    currency: Currency::XuKhoa,
                },
                GiftPart::Item {
                    qty: 1,
                    item: s("Đá cấp 6"),
                },
                GiftPart::Item {
                    qty: 5,
                    item: s("Kim Đan Dược"),
                },
            ])),
            "1.500 Xu khóa, 1 Đá cấp 6, 5 Kim Đan Dược",
        ),
        (
            Box::new(LuckyRow {
                name: Name::Money(Currency::Kim),
                qty: s("20"),
            }),
            "Kim x20",
        ),
        (
            Box::new(List::from(vec![
                LuckyRow {
                    name: Name::Text(s("Đá cấp 5")),
                    qty: s("3"),
                },
                LuckyRow {
                    name: Name::Money(Currency::XuKhoa),
                    qty: s("3.000"),
                },
            ])),
            "Đá cấp 5 x3, Xu khóa x3.000",
        ),
    ];
    // gear::Stat::name và tên viết thường chữ đầu của Khai Linh (`smith::spirit` cũ: `lower_first`).
    let names = [
        "Cường lực",
        "Thân pháp",
        "Nội lực",
        "Thể lực",
        "Tấn công",
        "Phòng thủ",
        "Sinh lực",
        "Chính xác",
        "Né tránh",
        "Chí mạng",
        "Hấp thu sát thương",
        "Đánh xuyên giáp",
        "Cản đòn",
        "Sức tấn công",
        "Sinh lực",
        "Kinh nghiệm",
        "Phòng thủ",
        "Sát thương đánh thường lên quái",
        "Sát thương kỹ năng lên quái",
    ];
    for (stat, name) in Stat::ALL.into_iter().zip(names) {
        assert_eq!(vi(&stat), name);
        let mut lower = name.chars();
        let first = lower.next().unwrap().to_lowercase().collect::<String>();
        assert_eq!(vi(&stat.lower()), first + lower.as_str());
    }
    cases.push((
        Box::new(SmithError::NoCurrency {
            currency: Currency::Kim,
        }),
        "Không đủ Kim để thực hiện",
    ));
    for (m, want) in cases {
        assert_eq!(vi(m.as_ref()), want, "{}", m.key());
    }
    // Tên món: món tiền là tên tiền, món khác là tên trong world.toml.
    let cat = game_core::data::Catalog::builtin();
    assert_eq!(item_name("vi", &cat, 41), "Xu khóa");
    assert_eq!(item_name("vi", &cat, 415), cat.item_name(415));
    // Thư Chợ trời qua `translate_vi` (như admin gỡ tin).
    let text = translate_vi();
    assert_eq!(text(&MailText::Sender), "Hệ Thống");
    assert_eq!(text(&MM::SoldTitle), "Chợ trời: đã bán vật phẩm");
}

#[test]
fn snow_texts() {
    use game_core::snow::{SnowError as E, SnowNotice as N, SnowText as T};
    let item = || "Hoa Tuyết".to_string();
    let event = || "Sự kiện Noel".to_string();
    let cases: Vec<(Box<dyn Msg>, &str)> = vec![
        (
            Box::new(E::Lack {
                item: item(),
                need: 2,
                have: 1,
            }),
            "Cần 2 Hoa Tuyết (đang có 1)",
        ),
        (
            Box::new(N::Mailed {
                qty: 3,
                item: item(),
            }),
            "Túi đầy, 3 Hoa Tuyết đã gửi vào Hòm thư",
        ),
        (
            Box::new(N::Built { qty: 2, total: 30 }),
            "Đã đắp thêm 2 Khối Tuyết (tổng 30)",
        ),
        (
            Box::new(T::MailTitle {
                event: event(),
                need: 50,
            }),
            "Sự kiện Noel: quà mốc 50",
        ),
        (
            Box::new(T::BuildMail {
                event: event(),
                need: 5,
            }),
            "Bạn đã đắp đủ 5 Khối Tuyết trong Sự kiện Noel nhưng chưa nhận quà mốc. Bấm nhận để lấy quà.",
        ),
    ];
    for (msg, want) in cases {
        assert_eq!(vi(msg.as_ref()), want);
    }
}

#[test]
fn spend_texts() {
    use game_core::spend::{Source, SpendError as E, SpendRules, SpendText as T};
    let only_shop = SpendRules {
        smith: false,
        open: false,
        craft: false,
        exchange: false,
        snow: false,
        ..SpendRules::default()
    };
    let cases: Vec<(Box<dyn Msg>, &str)> = vec![
        (
            Box::new(E::Closed),
            "Đợt quà tri ân đã kết thúc, quà chưa nhận sẽ gửi vào Hòm thư",
        ),
        (
            Box::new(T::MailTitle { need: 2000 }),
            "Quà tri ân: mốc 2.000 Kim",
        ),
        (
            Box::new(game_core::spend::note(&SpendRules::default())),
            "Tính Kim tiêu ở: Cửa hàng, Pháp sư, Mở rương, Chế tạo, Đổi Kim lấy Xu, Sự kiện Noel. Mua ở Chợ trời không tính.",
        ),
        (
            Box::new(game_core::spend::note(&only_shop)),
            "Tính Kim tiêu ở: Cửa hàng. Mua ở Chợ trời không tính.",
        ),
        (Box::new(Source::Smith), "Pháp sư"),
    ];
    for (msg, want) in cases {
        assert_eq!(vi(msg.as_ref()), want);
    }
}
