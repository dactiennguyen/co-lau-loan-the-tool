//! Lời của túi đồ, đồ mặc, điểm, kỹ năng, bán cho NPC. Câu: `crates/i18n/locales/inventory/vi.toml`.

use strum::EnumIter;

use crate::action::Msg;
use crate::wallet::Currency;

/// Tham số tên (món, kỹ năng, NPC, chỉ số) lấy từ world.toml nên là chuỗi.
#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum InventoryError {
    NotUsable {
        item: String,
    },
    HpFull,
    /// Bình Kinh Nghiệm khi đã cấp tối đa và đầy thanh EXP.
    ExpFull,
    BattleOnly {
        item: String,
    },
    /// Dùng nhiều (c2s UseMany) món không cộng dồn được (túi vải, tẩy điểm, bình máu...).
    OneAtATime {
        item: String,
    },
    NoPointsSpent,
    NoSkillsLearned,
    NoEquipSlot,
    EquipSlotEmpty {
        slot: String,
    },
    /// Gói Repair có vị trí khác 0 (đang mặc) và 1 (trong túi).
    BadPlace,
    NoDurability {
        item: String,
    },
    NotRepairable,
    FullyRepaired {
        item: String,
        max: u32,
    },
    NeedHammers {
        need: u32,
    },
    NotWearable {
        item: String,
    },
    LevelToWear {
        level: u32,
        item: String,
    },
    FemaleOnly {
        item: String,
    },
    MaleOnly {
        item: String,
    },
    BagFullUnequip,
    NoSuchStat,
    ZeroPoints,
    PointsLeft {
        left: u32,
    },
    StatMaxed,
    NoSuchSkill {
        skill: u32,
    },
    WrongElement {
        skill: String,
    },
    LearnFirst {
        skill: String,
    },
    SkillMaxed {
        skill: String,
    },
    LevelToLearn {
        need: u32,
        skill: String,
        next: u32,
    },
    SkillPoints {
        cost: u32,
        have: u32,
    },
    NoShop {
        npc: String,
    },
    ComeCloser {
        npc: String,
    },
    NotSellable {
        item: String,
    },
    SellQty {
        max: u32,
    },
    /// Túi đã đủ `max` ô (`items::expand`).
    BagMax {
        max: u8,
    },
    /// Phải dùng Túi vải cấp `level` trước.
    BagNeedLevel {
        level: u8,
    },
    BagLevelUsed {
        level: u8,
    },
    /// Cải trang hết hạn không mặc được (docs/rules/items.md#hạn-cải-trang).
    CostumeEnded {
        item: String,
    },
}

impl Msg for InventoryError {
    fn key(&self) -> &'static str {
        match self {
            Self::NotUsable { .. } => "inventory.not_usable",
            Self::HpFull => "inventory.hp_full",
            Self::ExpFull => "inventory.exp_full",
            Self::BattleOnly { .. } => "inventory.battle_only",
            Self::OneAtATime { .. } => "inventory.one_at_a_time",
            Self::NoPointsSpent => "inventory.no_points_spent",
            Self::NoSkillsLearned => "inventory.no_skills_learned",
            Self::NoEquipSlot => "inventory.no_equip_slot",
            Self::EquipSlotEmpty { .. } => "inventory.equip_slot_empty",
            Self::BadPlace => "inventory.bad_place",
            Self::NoDurability { .. } => "inventory.no_durability",
            Self::NotRepairable => "inventory.not_repairable",
            Self::FullyRepaired { .. } => "inventory.fully_repaired",
            Self::NeedHammers { .. } => "inventory.need_hammers",
            Self::NotWearable { .. } => "inventory.not_wearable",
            Self::LevelToWear { .. } => "inventory.level_to_wear",
            Self::FemaleOnly { .. } => "inventory.female_only",
            Self::MaleOnly { .. } => "inventory.male_only",
            Self::BagFullUnequip => "inventory.bag_full_unequip",
            Self::NoSuchStat => "inventory.no_such_stat",
            Self::ZeroPoints => "inventory.zero_points",
            Self::PointsLeft { .. } => "inventory.points_left",
            Self::StatMaxed => "inventory.stat_maxed",
            Self::NoSuchSkill { .. } => "inventory.no_such_skill",
            Self::WrongElement { .. } => "inventory.wrong_element",
            Self::LearnFirst { .. } => "inventory.learn_first",
            Self::SkillMaxed { .. } => "inventory.skill_maxed",
            Self::LevelToLearn { .. } => "inventory.level_to_learn",
            Self::SkillPoints { .. } => "inventory.skill_points",
            Self::NoShop { .. } => "inventory.no_shop",
            Self::ComeCloser { .. } => "inventory.come_closer",
            Self::NotSellable { .. } => "inventory.not_sellable",
            Self::SellQty { .. } => "inventory.sell_qty",
            Self::BagMax { .. } => "inventory.bag_max",
            Self::BagNeedLevel { .. } => "inventory.bag_need_level",
            Self::BagLevelUsed { .. } => "inventory.bag_level_used",
            Self::CostumeEnded { .. } => "inventory.costume_ended",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::NotUsable { item }
            | Self::BattleOnly { item }
            | Self::OneAtATime { item }
            | Self::NoDurability { item }
            | Self::NotWearable { item }
            | Self::FemaleOnly { item }
            | Self::MaleOnly { item }
            | Self::NotSellable { item }
            | Self::CostumeEnded { item } => vec![("item", item.clone())],
            Self::EquipSlotEmpty { slot } => vec![("slot", slot.clone())],
            Self::FullyRepaired { item, max } => {
                vec![("item", item.clone()), ("max", max.to_string())]
            }
            Self::NeedHammers { need } => vec![("need", need.to_string())],
            Self::LevelToWear { level, item } => {
                vec![("level", level.to_string()), ("item", item.clone())]
            }
            Self::PointsLeft { left } => vec![("left", left.to_string())],
            Self::NoSuchSkill { skill } => vec![("skill", skill.to_string())],
            Self::WrongElement { skill }
            | Self::LearnFirst { skill }
            | Self::SkillMaxed { skill } => {
                vec![("skill", skill.clone())]
            }
            Self::LevelToLearn { need, skill, next } => vec![
                ("need", need.to_string()),
                ("skill", skill.clone()),
                ("next", next.to_string()),
            ],
            Self::SkillPoints { cost, have } => {
                vec![("cost", cost.to_string()), ("have", have.to_string())]
            }
            Self::NoShop { npc } | Self::ComeCloser { npc } => vec![("npc", npc.clone())],
            Self::SellQty { max } => vec![("max", max.to_string())],
            Self::BagMax { max } => vec![("max", max.to_string())],
            Self::BagNeedLevel { level } | Self::BagLevelUsed { level } => {
                vec![("level", level.to_string())]
            }
            Self::HpFull
            | Self::ExpFull
            | Self::NoPointsSpent
            | Self::NoSkillsLearned
            | Self::NoEquipSlot
            | Self::BadPlace
            | Self::NotRepairable
            | Self::BagFullUnequip
            | Self::NoSuchStat
            | Self::ZeroPoints
            | Self::StatMaxed => Vec::new(),
        }
    }
}

#[derive(Debug, Clone, PartialEq, Eq, EnumIter)]
pub enum InventoryNotice {
    BagExpanded {
        item: String,
        added: u32,
        cap: u32,
        max: u32,
    },
    PointsReset {
        item: String,
        points: u32,
    },
    SkillsReset {
        item: String,
        points: u32,
    },
    /// `left`: giờ tự động còn lại đã viết thành chữ (`auto::clock_text`).
    AutoTime {
        item: String,
        left: String,
    },
    /// Bình Kinh Nghiệm: `exp` là số EXP đã viết có dấu chấm (`wallet::amount_text`).
    ExpGained {
        item: String,
        exp: String,
    },
    ExpX2 {
        item: String,
        hours: u64,
        minutes: u64,
    },
    /// Ẩn Binh Phù: không nhận EXP khi đánh, còn bấy nhiêu ngày giờ.
    ExpLocked {
        item: String,
        days: u64,
        hours: u64,
    },
    /// Bốn câu trên khi dùng nhiều một lần (`inventory::use_many`): `count` món.
    AutoTimeMany {
        item: String,
        count: u16,
        left: String,
    },
    ExpGainedMany {
        item: String,
        count: u16,
        exp: String,
    },
    ExpX2Many {
        item: String,
        count: u16,
        hours: u64,
        minutes: u64,
    },
    ExpLockedMany {
        item: String,
        count: u16,
        days: u64,
        hours: u64,
    },
    /// Gỡ sớm khoá EXP (`inventory::end_exp_lock`).
    ExpUnlocked,
    /// Dùng thẻ danh hiệu (`titles::grant`): danh hiệu vào Sổ danh hiệu và được đeo, số ngày còn lại
    /// (docs/rules/arena.md#danh-hiệu).
    TitleWorn {
        item: String,
        title: String,
        days: u32,
    },
    /// Như `TitleWorn` khi đang đeo danh hiệu khác: danh hiệu cũ `before` ở lại trong sổ với hạn của nó.
    TitleSwitched {
        item: String,
        before: String,
        title: String,
        days: u32,
    },
    Healed {
        item: String,
        hp: u32,
    },
    Repaired {
        item: String,
        max: u32,
    },
    Dropped {
        item: String,
    },
    DroppedMany {
        item: String,
        qty: u32,
    },
    Equipped {
        item: String,
    },
    Unequipped {
        item: String,
    },
    PointsAdded {
        stat: PointStat,
        count: u32,
    },
    SkillLearned {
        skill: String,
        level: u32,
    },
    /// `amount`: số tiền đã viết thành chữ (`wallet::amount_text`), `currency`: tên tiền (`names.currency.*`).
    Sold {
        qty: u32,
        item: String,
        amount: String,
        currency: Currency,
    },
    /// Đồ đang mặc vừa hết độ bền sau trận (`items::wear`).
    Broken {
        item: String,
    },
    /// Độ bền vừa xuống dưới ngưỡng báo (`items::wear`).
    NearlyBroken {
        item: String,
    },
    /// Cải trang trong túi (hay trên người khi túi đầy) vừa hết hạn.
    CostumeExpired {
        item: String,
    },
    /// Cải trang đang mặc vừa hết hạn và đã cất vào túi.
    CostumeStored {
        item: String,
    },
}

impl Msg for InventoryNotice {
    fn key(&self) -> &'static str {
        match self {
            Self::BagExpanded { .. } => "inventory.bag_expanded",
            Self::PointsReset { .. } => "inventory.points_reset",
            Self::SkillsReset { .. } => "inventory.skills_reset",
            Self::AutoTime { .. } => "inventory.auto_time",
            Self::ExpGained { .. } => "inventory.exp_gained",
            Self::ExpX2 { .. } => "inventory.exp_x2",
            Self::ExpLocked { .. } => "inventory.exp_locked",
            Self::AutoTimeMany { .. } => "inventory.auto_time_many",
            Self::ExpGainedMany { .. } => "inventory.exp_gained_many",
            Self::ExpX2Many { .. } => "inventory.exp_x2_many",
            Self::ExpLockedMany { .. } => "inventory.exp_locked_many",
            Self::ExpUnlocked => "inventory.exp_unlocked",
            Self::TitleWorn { .. } => "inventory.title_worn",
            Self::TitleSwitched { .. } => "inventory.title_switched",
            Self::Healed { .. } => "inventory.healed",
            Self::Repaired { .. } => "inventory.repaired",
            Self::Dropped { .. } => "inventory.dropped",
            Self::DroppedMany { .. } => "inventory.dropped_many",
            Self::Equipped { .. } => "inventory.equipped",
            Self::Unequipped { .. } => "inventory.unequipped",
            Self::PointsAdded { .. } => "inventory.points_added",
            Self::SkillLearned { .. } => "inventory.skill_learned",
            Self::Sold { .. } => "inventory.sold",
            Self::Broken { .. } => "inventory.broken",
            Self::NearlyBroken { .. } => "inventory.nearly_broken",
            Self::CostumeExpired { .. } => "inventory.costume_expired",
            Self::CostumeStored { .. } => "inventory.costume_stored",
        }
    }

    fn args(&self) -> Vec<(&'static str, String)> {
        match self {
            Self::BagExpanded {
                item,
                added,
                cap,
                max,
            } => vec![
                ("item", item.clone()),
                ("added", added.to_string()),
                ("cap", cap.to_string()),
                ("max", max.to_string()),
            ],
            Self::PointsReset { item, points } | Self::SkillsReset { item, points } => {
                vec![("item", item.clone()), ("points", points.to_string())]
            }
            Self::AutoTime { item, left } => vec![("item", item.clone()), ("left", left.clone())],
            Self::ExpUnlocked => Vec::new(),
            Self::ExpGained { item, exp } => vec![("item", item.clone()), ("exp", exp.clone())],
            Self::ExpLocked { item, days, hours } => vec![
                ("item", item.clone()),
                ("days", days.to_string()),
                ("hours", hours.to_string()),
            ],
            Self::ExpX2 {
                item,
                hours,
                minutes,
            } => vec![
                ("item", item.clone()),
                ("hours", hours.to_string()),
                ("minutes", format!("{minutes:02}")),
            ],
            Self::AutoTimeMany { item, count, left } => vec![
                ("item", item.clone()),
                ("count", count.to_string()),
                ("left", left.clone()),
            ],
            Self::ExpGainedMany { item, count, exp } => vec![
                ("item", item.clone()),
                ("count", count.to_string()),
                ("exp", exp.clone()),
            ],
            Self::ExpX2Many {
                item,
                count,
                hours,
                minutes,
            } => vec![
                ("item", item.clone()),
                ("count", count.to_string()),
                ("hours", hours.to_string()),
                ("minutes", format!("{minutes:02}")),
            ],
            Self::ExpLockedMany {
                item,
                count,
                days,
                hours,
            } => vec![
                ("item", item.clone()),
                ("count", count.to_string()),
                ("days", days.to_string()),
                ("hours", hours.to_string()),
            ],
            Self::TitleWorn { item, title, days } => vec![
                ("item", item.clone()),
                ("title", title.clone()),
                ("days", days.to_string()),
            ],
            Self::TitleSwitched {
                item,
                before,
                title,
                days,
            } => vec![
                ("item", item.clone()),
                ("before", before.clone()),
                ("title", title.clone()),
                ("days", days.to_string()),
            ],
            Self::Healed { item, hp } => vec![("item", item.clone()), ("hp", hp.to_string())],
            Self::Repaired { item, max } => vec![("item", item.clone()), ("max", max.to_string())],
            Self::Dropped { item } | Self::Equipped { item } | Self::Unequipped { item } => {
                vec![("item", item.clone())]
            }
            Self::DroppedMany { item, qty } => {
                vec![("item", item.clone()), ("qty", qty.to_string())]
            }
            Self::PointsAdded { count, .. } => vec![("count", count.to_string())],
            Self::SkillLearned { skill, level } => {
                vec![("skill", skill.clone()), ("level", level.to_string())]
            }
            Self::Sold {
                qty, item, amount, ..
            } => vec![
                ("qty", qty.to_string()),
                ("item", item.clone()),
                ("amount", amount.clone()),
            ],
            Self::Broken { item }
            | Self::NearlyBroken { item }
            | Self::CostumeExpired { item }
            | Self::CostumeStored { item } => vec![("item", item.clone())],
        }
    }

    fn nested(&self) -> Vec<(&'static str, Box<dyn Msg + '_>)> {
        match self {
            Self::Sold { currency, .. } => vec![("currency", Box::new(*currency))],
            Self::PointsAdded { stat, .. } => vec![("stat", Box::new(*stat))],
            _ => Vec::new(),
        }
    }
}

/// Bốn chỉ số tiềm năng theo thứ tự trong gói tin và `Character::alloc` (`model::STATS`).
#[derive(Debug, Clone, Copy, Default, PartialEq, Eq, EnumIter)]
pub enum PointStat {
    #[default]
    Power,
    Agility,
    Inner,
    Vitality,
}

impl Msg for PointStat {
    fn key(&self) -> &'static str {
        match self {
            Self::Power => "inventory.point_stat.power",
            Self::Agility => "inventory.point_stat.agility",
            Self::Inner => "inventory.point_stat.inner",
            Self::Vitality => "inventory.point_stat.vitality",
        }
    }
}
