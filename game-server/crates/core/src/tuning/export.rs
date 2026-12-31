//! "Xuất TOML" (docs/rules/admin.md#xuất-toml): các mục đang khác `world.toml` in thành TOML để chép vào repo khi muốn
//! giữ lâu dài. Mỗi mục thay **cả mục** cùng tên trong `world.toml`; `mob_drops` in dòng `drops = [...]` (và `drop_none`), `mobs` in các
//! dòng chỉ số đã đổi cho từng `[[mob]]` cần sửa, `pets` in dòng `equip = {...}` của từng thú cưng đã đổi, `exp_potions` in
//! dòng `use = {...}` của từng bình đã đổi.

use serde::Serialize;

use super::{MobStats, Patch, EXP_POTIONS, KEYS, MOBS, MOB_DROPS, PETS};
use crate::data::Catalog;

/// Tên mục trong `world.toml` của mỗi `key`.
pub fn section(key: &str) -> &'static str {
    match key {
        super::DROP_BANDS => "[[drop_band]]",
        super::MOB_DROPS => "drops của [[mob]]",
        super::DROP_QUALITY => "[[gear.drop_quality]]",
        super::SHOPS => "[[shop]]",
        super::KIM_EXCHANGE => "[kim_exchange]",
        super::MAP_BOSSES => "[[map_boss]]",
        super::MAPS => "[[map]]",
        super::NPCS => "[[npc]]",
        super::PORTALS => "[[portal]]",
        super::MOBS => "chỉ số của [[mob]]",
        super::SPAWNS => "[[spawn]]",
        super::QUESTS => "[[quest]]",
        super::GIFT_CODES => "[[gift_code]]",
        super::LUCKY_FLIP => "[lucky_flip]",
        super::SPEND_EVENT => "[spend_event]",
        super::TOPUP_EVENT => "[topup_event]",
        super::SNOW_EVENT => "[snow_event]",
        super::SMITH => "[smith]",
        super::CRAFTS => "[[craft]]",
        super::WELFARE => "[welfare]",
        super::DAILY => "[daily]",
        super::WORLD_BOSSES => "[[world_boss]]",
        super::OPEN => "[[open]]",
        super::GEAR => "[gear] (trừ [[gear.drop_quality]], gồm [gear.wing])",
        super::LEVEL_MAIL => "[[level_mail]]",
        super::LEVEL_EXP => "level_exp",
        super::MARKET => "[market]",
        super::ALERTS => "[alerts]",
        super::DONATE => "[donate]",
        super::BATTLE => "[battle]",
        super::CHARACTER => "[character]",
        super::AUTO => "[auto]",
        super::ACTIVITY => "[activity]",
        super::ARENA => "[arena] (cả [arena.ranked])",
        super::CLAN_CAMP => "[clan_camp]",
        super::CLAN_RAID => "[clan_raid]",
        super::CLAN_SIEGE => "[clan_siege]",
        super::GROUND => "[ground]",
        super::LUYEN_NGUC => "[luyen_nguc]",
        super::CLAN_RULES => "[clan_rules]",
        super::GOLD_BAR => "[gold_bar]",
        super::PIN_LOCK => "[pin_lock]",
        super::REFERRAL => "[referral]",
        super::CLAN_WAR => "[clan_war]",
        super::PROFILE => "[profile]",
        super::SITE => "[site]",
        super::LOGIN_NOTICE => "[login_notice]",
        super::PACKAGE_GUARD => {
            "[package_guard] và [[package_guard.android]], [[package_guard.ios]]"
        }
        super::NPC_MENU => "[npc_menu]",
        super::TRIALS => "[trials] (cả [trials.cards], [[trials.gates]], [[trials.gifts]])",
        super::MOB_AI => "[[ai_tier]] và [ai_boss]",
        super::ELEMENTS => "[[element]]",
        super::ITEM_GROUPS => "[[item_group]]",
        super::CLAN_CORE => "[clan_core]",
        super::PETS => "equip của [[item]] thú cưng",
        super::EXP_POTIONS => "use của [[item]] Bình Kinh Nghiệm",
        _ => "",
    }
}

fn table<T: Serialize>(name: &str, v: &T) -> Result<String, String> {
    let mut m = toml::Table::new();
    m.insert(
        name.into(),
        toml::Value::try_from(v).map_err(|e| e.to_string())?,
    );
    toml::to_string(&m).map_err(|e| e.to_string())
}

/// TOML của một mục như đang có trong `cat`.
pub fn toml_of(key: &str, cat: &Catalog, default: &Catalog) -> Result<String, String> {
    let Some(p) = Patch::current(key, cat, default) else {
        return Err(format!("Không có mục cấu hình {key}"));
    };
    match &p {
        Patch::DropBands(b) => table("drop_band", b),
        Patch::DropQuality(q) => {
            let mut gear = toml::Table::new();
            gear.insert(
                "drop_quality".into(),
                toml::Value::try_from(q).map_err(|e| e.to_string())?,
            );
            table("gear", &gear)
        }
        Patch::Shops(s) => table("shop", s),
        Patch::KimExchange(e) => table("kim_exchange", e),
        Patch::MapBosses(b) => table("map_boss", b),
        Patch::Maps(m) => table("map", m),
        Patch::Npcs(n) => table("npc", n),
        Patch::Portals(p) => table("portal", p),
        Patch::Spawns(s) => table("spawn", s),
        Patch::Quests(q) => table("quest", q),
        Patch::GiftCodes(g) => table("gift_code", g),
        Patch::LuckyFlip(l) => table("lucky_flip", l),
        Patch::SpendEvent(x) => table("spend_event", x),
        Patch::TopupEvent(x) => table("topup_event", x),
        Patch::SnowEvent(x) => table("snow_event", &**x),
        Patch::Smith(x) => table("smith", x),
        Patch::Crafts(x) => table("craft", x),
        Patch::Welfare(x) => table("welfare", x),
        Patch::Daily(x) => table("daily", x),
        Patch::WorldBosses(x) => table("world_boss", x),
        Patch::Open(x) => table("open", x),
        // Số bảng dòng, bảng cũ của cánh do server giữ, không thuộc world.toml.
        Patch::Gear(x) => table("gear", &x.without_history()),
        Patch::LevelMail(x) => table("level_mail", x),
        // world.toml lưu mốc tích luỹ, không phải EXP mỗi cấp.
        Patch::LevelExp(rows) => {
            let t = super::levels::table_of(rows).map_err(|e| e.join("; "))?;
            table("level_exp", &t)
        }
        Patch::Market(x) => table("market", x),
        Patch::Alerts(x) => table("alerts", x),
        Patch::Donate(x) => table("donate", x),
        Patch::Battle(x) => table("battle", x),
        Patch::Character(x) => table("character", x),
        Patch::Auto(x) => table("auto", x),
        Patch::Activity(x) => table("activity", x),
        Patch::Arena(x) => table("arena", x),
        Patch::ClanCamp(x) => table("clan_camp", x),
        Patch::ClanRaid(x) => table("clan_raid", x),
        Patch::ClanSiege(x) => table("clan_siege", x),
        Patch::Ground(x) => table("ground", x),
        Patch::LuyenNguc(x) => table("luyen_nguc", x),
        Patch::ClanRules(x) => table("clan_rules", x),
        Patch::GoldBar(x) => table("gold_bar", x),
        Patch::PinLock(x) => table("pin_lock", x),
        Patch::Referral(x) => table("referral", x),
        Patch::ClanWar(x) => table("clan_war", x),
        Patch::Profile(x) => table("profile", x),
        Patch::NpcMenu(x) => table("npc_menu", x),
        Patch::Trials(x) => table("trials", x),
        Patch::Site(x) => table("site", x),
        Patch::LoginNotice(x) => table("login_notice", x),
        Patch::PackageGuard(x) => table("package_guard", x),
        Patch::ClanCore(x) => table("clan_core", x),
        Patch::MobAi(x) => Ok(format!(
            "{}\n{}",
            table("ai_tier", &x.tiers)?,
            table("ai_boss", &x.boss)?
        )),
        Patch::Elements(x) => table("element", x),
        Patch::ItemGroups(x) => table("item_group", x),
        Patch::Pets(list) => Ok(super::pets::toml_of(list, cat, default)),
        Patch::ExpPotions(list) => Ok(super::exp_potions::toml_of(list, cat, default)),
        Patch::Mobs(list) => {
            let mut out = String::new();
            for s in list {
                let Some(d) = default.mob(s.id).map(MobStats::of) else {
                    continue;
                };
                let (now, old) = (
                    toml::Value::try_from(s).map_err(|e| e.to_string())?,
                    toml::Value::try_from(&d).map_err(|e| e.to_string())?,
                );
                let (Some(now), Some(old)) = (now.as_table(), old.as_table()) else {
                    continue;
                };
                let lines: Vec<String> = now
                    .iter()
                    .filter(|(k, v)| old.get(*k) != Some(*v))
                    .map(|(k, v)| format!("{k} = {v}"))
                    .collect();
                // Trường về `null` (exp, skills theo mặc định) không có trong TOML: ghi chú để xoá dòng đó.
                let gone: Vec<String> = old
                    .keys()
                    .filter(|k| !now.contains_key(*k))
                    .map(|k| format!("# bỏ dòng {k}"))
                    .collect();
                if lines.is_empty() && gone.is_empty() {
                    continue;
                }
                out.push_str(&format!("# [[mob]] id = {} ({})\n", s.id, d.name));
                for l in lines.iter().chain(&gone) {
                    out.push_str(l);
                    out.push('\n');
                }
                out.push('\n');
            }
            Ok(out)
        }
        Patch::MobDrops(m) => {
            let mut out = String::new();
            for (id, set) in m {
                let name = cat.mob(*id).map_or("", |x| x.name.as_str());
                let v = toml::Value::try_from(&set.drops).map_err(|e| e.to_string())?;
                out.push_str(&format!("# [[mob]] id = {id} ({name})\ndrops = {v}\n"));
                // `drop_none` in khi bản sửa hay world.toml khác 0 (world.toml có mà bản sửa bỏ thì in 0.0).
                let was = default.mob(*id).map_or(0.0, |x| x.drop_none);
                if set.none != 0.0 || was != 0.0 {
                    out.push_str(&format!("drop_none = {}\n", toml::Value::Float(set.none)));
                }
                out.push('\n');
            }
            Ok(out)
        }
    }
}

/// Mọi mục đang khác `world.toml`, kèm chú thích mục nào thay mục nào. Không có thì một dòng chú thích.
pub fn export(cat: &Catalog, default: &Catalog) -> Result<String, String> {
    let mut out = String::new();
    for key in KEYS {
        let (Some(a), Some(b)) = (
            Patch::current(key, cat, default),
            Patch::current(key, default, default),
        ) else {
            continue;
        };
        if a == b
            || matches!((&a, &b), (Patch::Gear(x), Patch::Gear(y)) if x.without_history() == y.without_history())
        {
            continue;
        }
        let body = toml_of(key, cat, default)?;
        if (key == MOB_DROPS || key == MOBS || key == PETS || key == EXP_POTIONS) && body.is_empty()
        {
            continue;
        }
        out.push_str(&format!(
            "# ===== {key}: thay {} trong world.toml =====\n{body}\n",
            section(key)
        ));
    }
    if out.is_empty() {
        out.push_str("# Không có mục nào khác world.toml.\n");
    }
    Ok(out)
}
