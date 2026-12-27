//! Chụp byte các gói chính; `PRINT_SNAPSHOTS=1` in byte hiện tại thay vì so (chỉ khi cố ý đổi gói).

use game_core::battle::rewards::Rewards;
use game_core::battle::{BattleResult, Effect, Fighter, Side, SkillUse};
use game_core::boss::{Board, Killer, Mine, Row, Snapshot, TierBoard};
use game_core::daily::{self as dq, Menu, News};
use game_core::ground::{self as gr, Drop, GroundItem};
use game_core::items::Grant;
use game_core::mail::{Mail, MailItem};
use game_core::market::{self as mk, Listing, Page};
use game_core::model::{DailyQuest, Equipped, QuestProgress, SkillLevel};
use game_core::rng::Rng;
use game_core::shops::Exchange;
use game_core::smith::{Done, Job, Quote};
use game_core::wallet::Currency;

use super::auth::{auth_body, login_notice_body, options_body};
use super::battle::{cast_body, end_body, mobs_body, start_body, turn_body, Kind};
use super::boss::{board_body, hp_body, reward_body};
use super::character::{
    bag_body, bag_slots_body, character, durability_body, effects_body, equipment_body, info_body,
    skills_body,
};
use super::daily::{menu_body, news_body};
use super::ground::{items_body, remove_body};
use super::mail::{content_body, list_body, new_body, result_body, unread_body};
use super::map::map_body;
use super::market::{id_body, info_body as market_info_body, listed_body, page_body};
use super::players::{
    chat_body, leave_body, look_body, move_body, player_hp_body, players_body, update_body,
};
use super::quests::{quest_goals_body, quests_body};
use super::smith::{kim_menu_body, quote_body, result_body as smith_result_body, shop_body};
use crate::prelude::*;
use crate::presence::PlayerInfo;

fn hex(b: &[u8]) -> String {
    b.iter().map(|v| format!("{v:02x}")).collect()
}

fn fnv(b: &[u8]) -> u64 {
    b.iter().fold(0xcbf2_9ce4_8422_2325u64, |h, &v| {
        (h ^ v as u64).wrapping_mul(0x0000_0100_0000_01b3)
    })
}

/// Gói ngắn: hex cả gói; gói dài hơn 600 byte: `len:N head:<32 byte> fnv:<FNV-1a 64>`.
fn summary(b: &[u8]) -> String {
    if b.len() <= 600 {
        hex(b)
    } else {
        format!("len:{} head:{} fnv:{:016x}", b.len(), hex(&b[..32]), fnv(b))
    }
}

fn check(name: &str, got: &[u8], want: &str) {
    let s = summary(got);
    if std::env::var_os("PRINT_SNAPSHOTS").is_some() {
        println!("SNAPSHOT {name} = \"{s}\"");
        return;
    }
    assert_eq!(s, want, "gói {name} đổi");
}

pub(super) fn player(cat: &Catalog) -> Player {
    let c = Character {
        id: 7,
        username: "tester".into(),
        name: "Kiếm Khách".into(),
        element: 1,
        level: 12,
        exp: 1234,
        hp: 150,
        xu: 98_765,
        kim: 55,
        map: 1,
        x: 300,
        y: 200,
        appearance: [1, 2, 3, 4, 5, 1],
        points: 3,
        alloc: [4, 3, 2, 1],
        skill_points: 2,
        exp_x2_until: 0,
        exp_lock_until: 0,
        bag_extra: 0,
        hide_hat: false,
        keep_spot: false,
        duel_wins: 0,
        duel_losses: 0,
        fame: 0,
        title: 0,
        title_until: 0,
        gold_bar: 8650,
        hide_costume: false,
        hide_stats: false,
        pin_lock: None,
    };
    let quests = cat
        .quests
        .iter()
        .take(2)
        .enumerate()
        .map(|(i, q)| QuestProgress {
            quest_id: q.id,
            step: i as u8,
            progress: 1,
            done: false,
        })
        .collect();
    let skills = cat
        .skills
        .iter()
        .filter(|k| k.fits(1))
        .take(1)
        .map(|k| SkillLevel {
            skill_id: k.id,
            level: 2,
        })
        .collect();
    Player {
        character: c,
        bag: vec![
            BagItem {
                slot: 0,
                item_id: 1,
                qty: 5,
                ..BagItem::default()
            },
            BagItem {
                slot: 3,
                item_id: 3,
                qty: 1,
                durability: 40,
                locked: true,
                plus: 2,
                element: 4,
                quality: 1,
                roll: 0,
                term: Default::default(),
                gems: Default::default(),
            },
        ],
        quests,
        equipment: vec![Equipped {
            slot: 0,
            item_id: 3,
            durability: 55,
            locked: true,
            plus: 1,
            element: 2,
            quality: 3,
            roll: 0,
            term: Default::default(),
            gems: Default::default(),
        }],
        skills,
        daily: Default::default(),
        welfare: Default::default(),
        titles: Vec::new(),
        stash: Vec::new(),
        outbox: Vec::new(),
    }
}

fn battle(cat: &Catalog) -> Battle {
    let mob = cat.mob(1).unwrap();
    let f = Fighter {
        hp: 300,
        max_hp: 320,
        mp: 0,
        max_mp: 100,
        rage: 0,
        level: 5,
        attack: 30,
        defense: 4,
        accuracy: 10,
        evasion: 5,
        crit: 3,
        heart: 3.0,
        yin: 2.0,
        peach: 5.0,
        ..Fighter::default()
    };
    Battle::new(1, mob, f, Rng::new(42))
}

#[test]
fn character_info_bag_equipment_skills_quests() {
    let cat = Catalog::sample();
    let p = player(&cat);
    check("CharacterInfo", &info_body(&cat, &p, 0), "000d4b69e1babf6d204b68c3a1636801000c01020304050100000000000004d200000000000002bc000000960000008400000000000181cd0001012c00c800000003000400030002000100000002000000180000000d0000000c000000160000001b00000006000000270000001a0000000600000000000000370000000000000000000000000000000000000000000021ca0000000000002710");
    check("Bag", &bag_body(&cat, 42, &p.bag), "2a020000000001001042c3ac6e68206dc3a175206e68e1bb8f0005000000000000000300000003000b4b69e1babf6d2067e1bb970001010204010000010500000004");
    // Túi vải mở thêm 12 ô: chỉ byte sức chứa đổi (0x36 = 54).
    check("Bag54", &bag_body(&cat, 54, &p.bag), "36020000000001001042c3ac6e68206dc3a175206e68e1bb8f0005000000000000000300000003000b4b69e1babf6d2067e1bb970001010204010000010500000004");
    let slots = vec![(0, Some(p.bag[0])), (1, None)];
    check(
        "BagSlots",
        &bag_slots_body(&cat, &slots),
        "02000100000001001042c3ac6e68206dc3a175206e68e1bb8f0005000000000000000100",
    );
    check(
        "Equipment",
        &equipment_body(&cat, &p),
        "010000000003000b4b69e1babf6d2067e1bb97010102030000010500000003",
    );
    check("Skills", &skills_body(&cat, &p), "len:2381 head:0009000003e8001348e1bb8f612043e1baa77520546875e1baad740000000002 fnv:8634ef1d388a6b19");
    check("Quests", &quests_body(&cat, &p), "00020000000100164e67c3a07920c490e1baa77520e1bb9e204cc3a06e67002b4cc3a06d207175656e2076e1bb9b69206de1bb8d69206e67c6b0e1bb9d692074726f6e67206cc3a06e672e00000000010300234ec3b3692063687579e1bb876e2076e1bb9b69205472c6b0e1bb9f6e67204cc3a06e670000000100104368c3a06f205468e1bba32052c3a86e00000001001f42c3a16f2063c3a16f2076e1bb9b69205472c6b0e1bb9f6e67204cc3a06e67000000010000000200104769c3ba70205468e1bba32052c3a86e00345468e1bba32052c3a86e20c491616e672063e1baa76e2062c3ac6e68206dc3a1752063686f206e67c6b0e1bb9d69206cc3a06d2e0100000001040014c490e1baa1742063e1baa57020c491e1bb99203200000001001e4ec3b3692063687579e1bb876e2076e1bb9b69205468e1bba32052c3a86e000000010027c490c6b06120352042c3ac6e68206dc3a175206e68e1bb8f2063686f205468e1bba32052c3a86e00000005001f42c3a16f2063c3a16f2076e1bb9b69205472c6b0e1bb9f6e67204cc3a06e6700000001");
    check(
        "QuestGoals",
        &quest_goals_body(&cat, &p),
        "000200000001030000000101000000010000000201000000020000000101000000010000000204ffffffff00ffffffff000000020100000002000000020100000002000000010100000001",
    );
    check(
        "Durability",
        &durability_body(&cat, &p),
        "020000000000370000003c0103000000280000003c",
    );
    let mut c = p.character.clone();
    c.exp_x2_until = 1_000_000 + 3_600_000;
    check(
        "Effects",
        &effects_body(&c, 1_000_000),
        "010100c8000000000036ee80",
    );
    check(
        "Effects(none)",
        &effects_body(&p.character, 1_000_000),
        "00",
    );
    check("CharacterOptions", &options_body(), "06000c4769e1bb9b692054c3ad6e680200034e616d0000044ee1bbaf00000c4b6875c3b46e204de1bab7740500084b69e1bb837520310000084b69e1bb837520320000084b69e1bb837520330000084b69e1bb837520340000084b69e1bb8375203500000b4b69e1bb83752054c3b3630300084b69e1bb837520310000084b69e1bb837520320000084b69e1bb837520330000074dc3a07520446105000556c3a06e6705fff2f2f2fffed3baff963903fffb650efffc925500075472e1baaf6e6701ffffe9d40004c490656e01ffa27a4b000454c3a16901ffe2e1e60005c490e1bb8f01ffff925c00094dc3a0752054c3b3630f0004c490656e09ff525252ffbfbfbfffffffffffa8a8a8ffbdc3ffff3a3b59ff262640ff56566cff77778d000542e1baa16301ffd1f9ff000458c3a16d01ff82817e0005c490e1bb8f01ffca1c19000343616d01ffd35616000556c3a06e6701ffd8ce27000648e1bb936e6701ffea278300044ec3a27501ff7d2909000c58616e682064c6b0c6a16e6701ff335aa3000e58616e68206461207472e1bb9d6901ff49d2ff000958616e682078c3a16d01ff355c52000f58616e68206e67e1bb8d63206c616d01ff3bb4b2000858616e68206cc3a101ff278821000958616e68206e656f6e01ff43d540000454c3ad6d01ffb934b7000448e1bb8703000548e1bb8f610000044cc3b4690000065468e1bba77900");
    let account = Account {
        username: "tester".into(),
        full_name: "Nguyễn Văn A".into(),
        birth_date: "2000-01-01".into(),
        email: "nguyenvanan@gmail.com".into(),
        salt: [0; 16],
        hash: [0; 32],
        iterations: 1,
        locked_until: None,
        lock_reason: None,
        clone: false,
        email_verified_at: None,
    };
    check(
        "LoginResult(ok)",
        &auth_body(&Ok(account)),
        "010006746573746572000f4e677579e1bb856e2056c4836e2041",
    );
    check(
        "LoginResult(err)",
        &auth_body(&Err("Sai".into())),
        "000003536169",
    );
    check(
        "CreateResult",
        &character(Writer::new().u8(1), &p.character).into_bytes(),
        "01000d4b69e1babf6d204b68c3a1636801000c010203040501",
    );
}

#[test]
fn map_with_and_without_layout() {
    let cat = Catalog::sample();
    let layouts = Layouts::builtin();
    let p = player(&cat);
    check(
        "Map(layout)",
        &map_body(&cat, &layouts, &p.character),
        "len:10948 head:000100134cc3a06e67204b68e1bb9f6920c490e1baa77506400320012c00c800 fnv:6679b12627dcd70a",
    );
    let mut c = p.character.clone();
    c.map = 999;
    check(
        "Map(no layout)",
        &map_body(&cat, &layouts, &c),
        "03e7000000000000012c00c80000000000",
    );
}

#[test]
fn mobs_and_players() {
    let cat = Catalog::sample();
    let shared = Shared::with_today(Arc::new(game_storage::MemoryStore::default()), || Date {
        year: 2026,
        month: 11,
        day: 30,
    })
    .with_catalog(cat.clone());
    check(
        "Mobs",
        &mobs_body(&shared, 2, 0),
        "00050000000100000001000c4ce1bba36e2052e1bbab6e670001010000000003200190000000000200000001000c4ce1bba36e2052e1bbab6e6700010100000000044c0190000000000300000001000c4ce1bba36e2052e1bbab6e670001010000000005780190000000000400000002000953c3b3692058c3a16d00030400000000076c0190000000000500000002000953c3b3692058c3a16d000304000000000898019000",
    );
    let p = player(&cat);
    let me = PlayerInfo::of(&p.character, false);
    let mut other = PlayerInfo::of(&p.character, true);
    (other.id, other.name, other.state, other.facing) = (9, "Người Khác".into(), 5, 0);
    other.look = game_core::items::Look {
        pet: 9300,
        weapon: 400700,
        weapon_plus: 5,
        weapon_element: 4,
        ..game_core::items::Look::NONE
    };
    other.hp = crate::presence::Hp { now: 250, max: 320 };
    check(
        "Players",
        &players_body(&[me.clone(), other.clone()]),
        "00020000000000000007000d4b69e1babf6d204b68c3a16368000c01010203040501012c00c800000100000000000000000000000000000000000000000000000000000000000000ff0000000000000000000009000e4e67c6b0e1bb9d69204b68c3a163000c01010203040501012c00c8010500000000fa000001402454000000000000000000061d3c00000000000000000504000000",
    );
    check(
        "PlayerEnter",
        &other.write(Writer::new()).into_bytes(),
        "0000000000000009000e4e67c6b0e1bb9d69204b68c3a163000c01010203040501012c00c8010500000000fa000001402454000000000000000000061d3c00000000000000000504000000",
    );
    check(
        "PlayerMove",
        &move_body(9, (310, 205, 1, 0)),
        "0000000000000009013600cd0100",
    );
    check(
        "PlayerUpdate",
        &update_body(9, 13, true),
        "0000000000000009000d01",
    );
    check(
        "PlayerLook",
        &look_body(9, &other.look),
        "00000000000000092454000000000000000000061d3c00000000000000000504000000",
    );
    check(
        "PlayerHp",
        &player_hp_body(9, crate::presence::Hp { now: 300, max: 320 }),
        "00000000000000090000012c00000140",
    );
    check("PlayerLeave", &leave_body(9), "0000000000000009");
    check(
        "Chat",
        &chat_body(game_core::chat::Channel::Map, 9, "Người Khác", "xin chào"),
        "000000000000000009000e4e67c6b0e1bb9d69204b68c3a163000978696e206368c3a06f",
    );
}

#[test]
fn battle_start_turn_cast_end() {
    let cat = Catalog::sample();
    let mob = cat.mob(1).unwrap().clone();
    let mut b = battle(&cat);
    check(
        "BattleStart",
        &start_body(1, &mob, &b, cat.battle.turn_secs, Kind::Normal),
        "0000000100000001000c4ce1bba36e2052e1bbab6e67000101000000000000012c00000140000000000000006400000000000000003200000032000000000000006400000000001e000546050303460246000102010200050004460501460102040005010003040301040301040003034601000001054646040105040146050005000004464605050100",
    );
    b.turn = Side::Player;
    let mv = game_core::match3::legal_moves(&b.board)[0];
    let t = b.play(Side::Player, mv, &cat.battle).unwrap();
    check("BattleTurn", &turn_body(&t, &b, 1), "00020202030003030204000000030000000000000000000000000000000000000000090000000000000000013500000140000000000000006400000000000000003200000032000000000000006400000000000100d0f49a1d00000001");
    b.turn = Side::Mob;
    b.mob.mp = 50;
    b.player.hp = 10_000;
    b.player.max_hp = 10_000;
    let d = cat.skill(2001).unwrap();
    let k = SkillUse::of(d, 1);
    let c = b.cast(Side::Mob, &k, &cat.battle).unwrap();
    b.effects.push(Effect {
        side: Side::Player,
        skill: 2004,
        stat: game_core::data::BuffStat::Defense,
        amount: -35,
        left: 2,
    });
    check(
        "BattleCast",
        &cast_body(Side::Mob, &k, &d.name, 1, &c, &b, 2),
        "01000007d100134b696d2043616e672048e1bb99205468e1bb830100000032000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000000027100000271000000000000000640000000001000007d401010000002302000000320000003200000000000000640000000001000007d101000000000a060000d0f49a1d00000002",
    );
    let rewards = Rewards {
        exp: 11,
        xu: 4,
        lost_exp: 0,
        gold_bar: 6,
    };
    let drops = [
        Drop {
            item_id: 1,
            qty: 2,
            element: 0,
            quality: 0,
            roll: 0,
            unlocked: false,
        },
        Drop {
            item_id: 3,
            qty: 1,
            element: 4,
            quality: 2,
            roll: 0,
            unlocked: false,
        },
    ];
    check(
        "BattleEnd",
        &end_body(&cat, BattleResult::Won, &rewards, &drops),
        "01000000000000000b00000000000000040200000001001042c3ac6e68206dc3a175206e68e1bb8f000200000003000b4b69e1babf6d2067e1bb9700010000000000000006",
    );
    check(
        "BattleEnd(lost)",
        &end_body(&cat, BattleResult::Lost, &Rewards::default(), &[]),
        "0000000000000000000000000000000000000000000000000000",
    );
}

#[test]
fn shop_smith_and_kim() {
    let cat = Catalog::sample();
    check(
        "Shop",
        &shop_body(&cat, 2, &Default::default(), Date::from_days(0)),
        "00000002000a5468e1bba32052c3a86e01ffff000b43e1bbad612068c3a06e670000000000040000000300000003000b4b69e1babf6d2067e1bb97000000000000000064000000000000001900000004000000040009c3816f2076e1baa3690000000000000000640000000000000019000000050000000500084ec3b36e206cc3a100000000000000009600000000000000280000000600000006000c4b69e1babf6d2073e1baaf740000000000000001f400000000000000780000",
    );
    let q = Quote {
        ready: true,
        text: "Phí 1.000 Xu, tỉ lệ 80%".into(),
        rate: 80,
        fee: 1000,
        fee_currency: Currency::Xu,
        kim: 0,
        preview: vec![Grant {
            item_id: 3,
            qty: 1,
            locked: true,
            plus: 3,
            element: 1,
            quality: 2,
            roll: 0,
            term: Default::default(),
            gems: Default::default(),
        }],
        choices: Vec::new(),
    };
    check("SmithQuote", &quote_body(&cat, Job::Upgrade, &q, None), "0001001c5068c3ad20312e3030302058752c2074e1bb89206ce1bb87203830255000000000000003e80000000000000000000100000003000b4b69e1babf6d2067e1bb970001010301020000010500000005");
    let d = Done {
        success: false,
        text: "Thất bại".into(),
        items: vec![BagItem {
            slot: 4,
            item_id: 3,
            qty: 1,
            durability: 60,
            locked: true,
            plus: 1,
            element: 1,
            quality: 2,
            roll: 0,
            term: Default::default(),
            gems: Default::default(),
        }],
        log: game_core::history::Action::new(game_core::history::ActionKind::Upgrade, 0),
    };
    check(
        "SmithResult",
        &smith_result_body(&cat, Job::Fuse, &d),
        "0100000c5468e1baa5742062e1baa169010400000003000b4b69e1babf6d2067e1bb970001010101020000010500000003",
    );
    let menu = [Exchange {
        option: 0,
        label: game_core::shops::ShopsNotice::ExchangeLabel {
            kim: 50,
            amount: "55.000".into(),
            currency: Currency::Xu,
        },
        kim: 50,
        currency: Currency::Xu,
        amount: 55_000,
    }];
    check(
        "KimMenu",
        &kim_menu_body(&cat, 102, &menu),
        "00000066001748c6b0c6a16e67204cc3a36f205472e1baa76e2042c3a10016436f6e206d75e1bb916e20c491e1bb95692067c3ac2e010000173530204b696d206e68e1baad6e2035352e303030205875000000000000003200000000000000d6d8",
    );
}

fn ground_item(id: u64, item_id: u32, qty: u32) -> GroundItem {
    GroundItem {
        id,
        item_id,
        qty,
        x: 400,
        y: 300,
        element: 2,
        quality: 1,
        roll: 0,
        owner: 7,
        dropped_at: 0,
        unlocked: false,
    }
}

#[test]
fn ground_packets() {
    let cat = Catalog::sample();
    let g = gr::Ground::new(cat.ground);
    let items = [ground_item(5, 1, 3), ground_item(6, 40, 1500)];
    check("GroundList", &items_body(&cat, &g, 2, &items), "00020002000000000000000500000001001042c3ac6e68206dc3a175206e68e1bb8f000000030190012c02010000000000000007000000000000000000000000000000000000060000002800025875000005dc0190012c020100000000000000070000000000000000000000");
    check("GroundAdd", &items_body(&cat, &g, 2, &items[..1]), "00020001000000000000000500000001001042c3ac6e68206dc3a175206e68e1bb8f000000030190012c020100000000000000070000000000000000000000");
    check(
        "GroundRemove",
        &remove_body(2, 5, gr::EXPIRED),
        "0002000000000000000501",
    );
}

fn mail() -> Mail {
    Mail {
        id: 12,
        title: "Quà boss".into(),
        body: "Phần thưởng tham gia".into(),
        sender: "Hệ Thống".into(),
        sent_at: 1_000_000,
        expires_at: Some(1_000_000 + 86_400_000),
        read: false,
        claimed: false,
        xu: 500,
        kim: 2,
        items: vec![MailItem {
            item_id: 3,
            qty: 1,
            durability: 60,
            locked: true,
            plus: 0,
            element: 4,
            quality: 1,
            roll: 0,
            term: Default::default(),
            gems: Default::default(),
        }],
    }
}

#[test]
fn mail_packets() {
    let cat = Catalog::sample();
    let m = mail();
    let mut read = mail();
    (read.id, read.read, read.claimed, read.expires_at) = (13, true, true, None);
    let now = 2_000_000;
    check("MailList", &list_body(&[m.clone(), read], now), "02000000000000000c00095175c3a020626f7373000c48e1bb87205468e1bb916e670001000000000000000f42400000000005359e40000000000000000d00095175c3a020626f7373000c48e1bb87205468e1bb916e670101010000000000000f42400000000000000000");
    check("MailNew", &new_body(&m, now), "000000000000000c00095175c3a020626f7373000c48e1bb87205468e1bb916e670001000000000000000f42400000000005359e40");
    check("MailContent", &content_body(&cat, &m, now), "000000000000000c00095175c3a020626f737300195068e1baa76e207468c6b0e1bb9f6e67207468616d20676961000c48e1bb87205468e1bb916e67000000000000000001f400000000000000020100000003000b4b69e1babf6d2067e1bb970001010004010000010500000002");
    check("MailClaimed", &result_body(12, true), "000000000000000c01");
    check("MailUnread", &unread_body(true), "01");
}

#[test]
fn mail_send_packets() {
    use super::mailsend::{result_body as send_result_body, sent_list_body};
    use game_core::mail::send::Sent;
    let cat = Catalog::sample();
    check(
        "MailSendResult",
        &send_result_body(true, "Đã gửi thư cho Lão Ngư"),
        "00001dc490c3a32067e1bbad69207468c6b02063686f204cc3a36f204e67c6b0",
    );
    check(
        "MailSendResult refused",
        &send_result_body(false, "Vật phẩm không thể gửi!"),
        "01002056e1baad74207068e1baa96d206b68c3b46e67207468e1bb832067e1bbad6921",
    );
    let sent = [
        Sent {
            id: 41,
            to: "Lão Ngư".into(),
            title: "Gửi ít đồ".into(),
            body: "Cầm lấy".into(),
            sent_at: 1_000_000,
            claimed: true,
            items: vec![MailItem {
                item_id: 1,
                qty: 5,
                ..Default::default()
            }],
        },
        Sent {
            id: 40,
            to: "Tiểu Muội".into(),
            title: "Kiếm".into(),
            body: String::new(),
            sent_at: 900_000,
            claimed: false,
            items: mail().items,
        },
    ];
    check("MailSentList", &sent_list_body(&cat, &sent), "02000000000000002900094cc3a36f204e67c6b0000f47e1bbad6920c3ad7420c491e1bb93000b43e1baa76d206ce1baa57900000000000f4240020100000001001042c3ac6e68206dc3a175206e68e1bb8f0005000000000000000000000000000028000d5469e1bb8375204d75e1bb996900064b69e1babf6d000000000000000dbba0000100000003000b4b69e1babf6d2067e1bb970001010004010000010500000002");
    check("MailSentList empty", &sent_list_body(&cat, &[]), "00");
}

#[test]
fn market_packets() {
    let cat = Catalog::sample();
    let counts = [3, 0, 1, 0, 0, 2, 0, 0, 7];
    check("MarketInfo", &market_info_body(&cat, &counts), "0900000856c5a9204b68c3ad000000030100044ec3b36e000000000200054769c3a079000000010300054769c3a1700000000004000d44c3a2792043687579e1bb816e000000000500064e68e1baab6e0000000206001256e1baad74205068e1baa96d204b68c3a16300000000070009c490c3a1205175c3bd0000000008000c56e1baad742044e1bba56e670000000700995068c3ad20c491c4836e672062c3a16e20312e3030302058752c2062c3a16e2074726f6e67203234206769e1bb9d2c207068c3ad206368e1bba3203525206b68692062c3a16e20c491c6b0e1bba3632e205469e1bb816e2062c3a16e20c491c6b0e1bba3632076c3a02076e1baad74207068e1baa96d2068e1babf742068e1baa16e2067e1bbad692076e1bb812068e1bb9970207468c6b02e00000000000003e800180500000000000003e80000000005f5e1001401000000000000000100000000000186a005");
    let page = Page {
        category: 0,
        pages: 2,
        page: 1,
        rows: vec![Listing {
            id: 77,
            seller_id: 7,
            seller: "Kiếm Khách".into(),
            category: 0,
            item: MailItem {
                item_id: 3,
                qty: 1,
                durability: 50,
                locked: false,
                plus: 2,
                element: 1,
                quality: 0,
                roll: 0,
                term: Default::default(),
                gems: Default::default(),
            },
            price: 25_000,
            currency: Currency::Xu,
            listed_at: 1_000_000,
            expires_at: 1_000_000 + mk::MarketRules::default().list_ms(),
        }],
    };
    check("MarketPage", &page_body(&cat, &page), "00000856c5a9204b68c3ad0002000101000000000000004d00000003000b4b69e1babf6d2067e1bb97000d4b69e1babf6d204b68c3a163680001020100000000320000003c00000000000061a8000000000005359e400000010500000004");
    // Tin bán bằng Kim (giao thức 17): byte tiền 02 sau giá.
    let mut kim = page.clone();
    kim.rows[0].price = 200;
    kim.rows[0].currency = Currency::Kim;
    check("MarketPage Kim", &page_body(&cat, &kim), "00000856c5a9204b68c3ad0002000101000000000000004d00000003000b4b69e1babf6d2067e1bb97000d4b69e1babf6d204b68c3a163680001020100000000320000003c00000000000000c8020000000005359e400000010500000004");
    check(
        "MarketListed",
        &listed_body(77, 3, 1),
        "000000000000004d030001",
    );
    check("MarketBought", &id_body(77), "000000000000004d");
}

#[test]
fn boss_packets() {
    let s = Snapshot {
        session: 3,
        hp: 1200,
        max_hp: 5000,
        fighting: 2,
        players: 5,
    };
    check(
        "BossHp",
        &hp_body(6, &s),
        "0000000600000003000004b00000138800020005",
    );
    let board = Board {
        spawn: 6,
        state: 1,
        session: 3,
        started: 1_000_000,
        next_open: 90_000_000,
        hp: 0,
        max_hp: 5000,
        killer: Some(Killer {
            id: 7,
            name: "Kiếm Khách".into(),
            tier: 1,
            damage: 900,
        }),
        tiers: vec![TierBoard {
            tier: 1,
            min_level: 30,
            max_level: 59,
            threshold: 100,
            count: 2,
            rows: vec![
                Row {
                    rank: 1,
                    id: 7,
                    name: "Kiếm Khách".into(),
                    level: 40,
                    damage: 900,
                },
                Row {
                    rank: 2,
                    id: 9,
                    name: "Người Khác".into(),
                    level: 35,
                    damage: 50,
                },
            ],
        }],
        me: Some(Mine {
            tier: 1,
            rank: 1,
            damage: 900,
            reached: true,
        }),
    };
    check("BossBoard", &board_body(&board), "00000006010000000300000000000f424000000000055d4a8000000000000013880000000000000007000d4b69e1babf6d204b68c3a163680100000000000003840101001e003b00000000000000640000000202000000010000000000000007000d4b69e1babf6d204b68c3a1636800280000000000000384000000020000000000000009000e4e67c6b0e1bb9d69204b68c3a163002300000000000000320100000001000000000000038401");
    let empty = Board {
        killer: None,
        tiers: Vec::new(),
        me: None,
        ..board
    };
    check("BossBoard(empty)", &board_body(&empty), "00000006010000000300000000000f424000000000055d4a80000000000000138800000000000000000000000000000000000000000000000000000000000000000000");
    check(
        "BossReward",
        &reward_body(
            6,
            "Bạch Hổ",
            &["Top 1".into()],
            &["5000 Xu".into(), "2 Bình máu nhỏ".into()],
        ),
        "00000006000b42e1baa163682048e1bb95010005546f702031020007353030302058750012322042c3ac6e68206dc3a175206e68e1bb8f",
    );
}

#[test]
fn daily_packets() {
    let cat = Catalog::sample();
    let menu = Menu {
        npc: 102,
        taken: 1,
        per_day: 3,
        actions: vec![(dq::ACCEPT, "Nhận nhiệm vụ"), (dq::CANCEL, "Hủy nhiệm vụ")],
    };
    check("DailyMenu", &menu_body(&cat, &menu), "00000066001748c6b0c6a16e67204cc3a36f205472e1baa76e2042c3a1003648c3b46d206e617920636f6e20c491c3a3206e68e1baad6e20312f33206e6869e1bb876d2076e1bba52068c3a06e67206e67c3a0792e0103020000134e68e1baad6e206e6869e1bb876d2076e1bba502001248e1bba779206e6869e1bb876d2076e1bba5");
    let q = cat.daily.quests[0].id;
    let held = DailyQuest {
        quest_id: q,
        level: 12,
        progress: 2,
        target: 10,
    };
    check(
        "DailyQuest(quest)",
        &news_body(&cat, &News::Quest(held)),
        "010000007100094e68e1bab7742078750022546875207468e1baad702025642058752074e1bbab20c491c3a16e68207175c3a169000000020000000a",
    );
    check("DailyQuest(none)", &news_body(&cat, &News::None), "00");
    check(
        "DailyQuest(done)",
        &news_body(
            &cat,
            &News::Done {
                name: "Diệt quái".into(),
                rewards: vec!["100 EXP".into(), "50 Xu".into()],
            },
        ),
        "02000c4469e1bb8774207175c3a1690200073130302045585000053530205875",
    );
    check(
        "DailyQuest(progress)",
        &news_body(
            &cat,
            &News::Progress {
                progress: 3,
                target: 10,
            },
        ),
        "03000000030000000a",
    );
}

#[test]
fn ranking_packets() {
    use super::ranking::{list_body, tabs_body, tabs_of};
    use game_core::ranking::{Mine, Row, TABS};
    // 7 tab của game gốc: từng byte như trước khi có tab Danh vọng.
    let original = "0700000943616f207468e1bba7000b43e1baa57020c491e1bb9901000a53e1bba9207175c3a26e000543e1baa5700200083132206368c3a275000543e1baa57003000d43c6b0e1bb9d6e6720686fc3a1000c54e1bb956e672063e1baa57004000548e1bb8f61000b43e1baa57020c491e1bb990500044cc3b469000b43e1baa57020c491e1bb990600065468e1bba779000b43e1baa57020c491e1bb99";
    check("RankingTabs", &tabs_of(&TABS[..7]), original);
    // Server gửi thêm tab Danh vọng (mã 11) ở cuối danh sách: số tab 8, 7 tab đầu y nguyên, thêm một dòng
    // `0b, "Danh vọng", "Danh vọng"`. Dạng gói không đổi.
    let body = tabs_body();
    assert_eq!(body[0], 8);
    assert_eq!(hex(&body[1..original.len() / 2]), original[2..]);
    check(
        "RankingTabs(danh vọng)",
        &body[original.len() / 2..],
        "0b000b44616e682076e1bb8d6e67000b44616e682076e1bb8d6e67",
    );
    let rows = [
        Row {
            rank: 1,
            id: 7,
            name: "Thủy Tộc".into(),
            value: 118,
            at: 1_795_000_000_000,
        },
        Row {
            rank: 2,
            id: 3,
            name: "An".into(),
            value: 118,
            at: 1_795_000_360_000,
        },
    ];
    let mine = Mine {
        rank: 1094,
        value: 4,
        at: 1_794_000_000_000,
    };
    check("RankingList", &list_body(0, &rows, &mine), "0002000000010000000000000007000c5468e1bba7792054e1bb996300000076000001a1ee565e000000000200000000000000030002416e00000076000001a1ee5bdc400000044600000004000001a1b2bb9400");
    check(
        "RankingList(empty)",
        &list_body(1, &[], &Mine::default()),
        "010000000000000000000000000000000000",
    );
}

#[test]
fn welfare_packets() {
    use super::welfare::{dots_body, info_body, result_body};
    use game_core::welfare as wf;
    // 20/11/2026 10:00 giờ Việt Nam; dữ liệu thật vì bộ mẫu không có [welfare].
    const T: u64 = 1_795_143_600_000;
    let cat = Catalog::measured();
    let mut p = player(&cat);
    p.character.level = 54;
    let done = wf::check_in(&cat, &mut p, T, 0, &mut Outcome::default()).unwrap();
    let v = wf::view(&cat, &p, Some(T), T + 45 * 60_000);
    // Bảng quà chủ game chọn (admin production 12/12, mốc cấp 30/40 thêm Tẩy Tủy/Tẩy Kinh Đan 13/12): 8 quà ngày đều 1
    // Tăng Kinh Nghiệm, mốc có cả Xu và món.
    check("WelfareInfo", &info_body(&cat, &v), "len:1260 head:0007323032362d313101141e00080000000001a1f9e692800800000000000000 fnv:0f942cdbe4afc9a4");
    check("WelfareResult(check-in)", &result_body(&done), "00010033c49069e1bb836d2064616e68206e67c3a0792032303a206e68e1baad6e20312054c4836e67204b696e68204e676869e1bb876d0200");
    let claimed = wf::Done {
        what: wf::ONLINE,
        ok: true,
        text: "Đã nhận 2 phần thưởng".into(),
        pick: wf::NO_PICK,
        claimed: vec![47, 48],
    };
    check(
        "WelfareResult(claim)",
        &result_body(&claimed),
        "0301001ec490c3a3206e68e1baad6e2032207068e1baa76e207468c6b0e1bb9f6e67ff020000002f00000030",
    );
    check(
        "WelfareDots",
        &dots_body(wf::DOT_ONLINE | wf::DOT_CHECK_IN),
        "09",
    );
}

#[test]
fn open_packets() {
    use super::open::{fees_body, result_body};
    use game_core::open::Opened;
    check(
        "OpenFees",
        &fees_body(&Catalog::measured()),
        "00050000271300000000000001f4000000271400000000000007d00000000005000000000000138800\
         000000060000000000003a98000000000c00000000000088b800",
    );
    let o = Opened {
        item: 10003,
        gift: 40,
        qty: 327,
        fee: 500,
        currency: Currency::Xu,
        plus: 0,
        element: 0,
        quality: 0,
        slot: 0,
        unlocked: 0,
        term: Default::default(),
    };
    check(
        "OpenResult",
        &result_body(&o),
        "000027130000002800000147000000000000\
         01f400",
    );
    // Hai Lam Thiết Bảo Rương ra cùng một Nón +12: gộp thành một dòng số lượng 2.
    let gear = Opened {
        item: 720,
        gift: 84,
        qty: 1,
        fee: 0,
        currency: Currency::Xu,
        plus: 12,
        element: 1,
        quality: 1,
        slot: 2,
        unlocked: 0,
        term: Default::default(),
    };
    let b = game_core::open::Batch {
        item: 720,
        asked: 2,
        currency: Currency::Xu,
        slot: 2,
        opened: vec![gear, gear],
    };
    check(
        "OpenBatch",
        &super::open::batch_body(&b),
        "000002d000020002000000000000000000000100000054000000020c",
    );
}

#[test]
fn gear_and_craft_packets() {
    use super::craft::{list_body, result_body};
    use super::gear::detail_body;
    use game_core::craft::Crafted;
    use game_core::gear::{Detail, Line, Stat};
    let cat = Catalog::measured();
    let d = Detail {
        place: 1,
        slot: 7,
        item_id: 306,
        quality: 2,
        plus: 3,
        element: 4,
        tier: 1,
        lines: vec![Line {
            stat: Stat::Attack,
            base: 8,
            plus: 6,
            gem: 0,
        }],
    };
    check("ItemDetail", &detail_body(&cat, &d), "010700000132000c4e68e1baab6e205472c6a16e02030400010105000b54e1baa56e2063c3b46e670000000800000006");
    let one = std::slice::from_ref(game_core::craft::def(&cat, 10).unwrap());
    check("CraftList", &list_body(&cat, one), "0001000a00000e4e68e1baab6e2042e1baad632049001564000000000000085c0200000256000f5175e1bab76e672042e1baad63203100180000026200144c696e68205468e1baa163682042e1baad6320310018000000000400150001");
    let c = Crafted {
        id: 10,
        times: 1,
        successes: 1,
        items: vec![333],
        log: game_core::history::Action::new(game_core::history::ActionKind::Craft, 333),
    };
    check("CraftResult", &result_body(&c), "000a00010001010000014d");
    let b = game_core::gear::Bonus {
        place: 1,
        slot: 7,
        element: 4,
        match_percent: 5,
        match_active: true,
        set_need: 4,
        set_attack_percent: 8,
        set_hp_percent: 8,
        set_count: 3,
        set_active: false,
        tiers: vec![
            game_core::gear::BonusTier {
                need: 4,
                attack_percent: 8,
                hp_percent: 8,
                count: 3,
            },
            game_core::gear::BonusTier {
                need: 6,
                attack_percent: 4,
                hp_percent: 4,
                count: 3,
            },
        ],
        active_need: 0,
    };
    check(
        "GearBonus",
        &super::gear::bonus_body(&b),
        "010704000501040008000803000204000800080306000400040300",
    );
    let row = super::gear::client::read_gear_bonus(&super::gear::bonus_body(&b)).unwrap();
    assert_eq!(row.tiers, vec![(4, 8, 8, 3), (6, 4, 4, 3)]);
}

#[test]
fn friend_packets() {
    use super::friends::{friends_body, whisper_body};
    use game_core::friends::Friend;
    let list = [
        Friend {
            id: 254,
            name: "Binh".into(),
            level: 54,
        },
        Friend {
            id: 7,
            name: "An".into(),
            level: 3,
        },
    ];
    check(
        "Friends",
        &friends_body(&list, |id| id == 254),
        "000200000000000000fe000442696e6800360100000000000000070002416e000300",
    );
    check(
        "Whisper",
        &whisper_body(513, "An", 254, "Binh", "chào"),
        "00000000000002010002416e00000000000000fe000442696e6800056368c3a06f",
    );
}

#[test]
fn gift_code_packets() {
    use super::giftcode::result_body;
    check(
        "GiftCodeResult",
        &result_body(false, "Mã không tồn tại"),
        "0000164dc3a3206b68c3b46e672074e1bb936e2074e1baa169",
    );
}

#[test]
fn zone_packets() {
    use super::zones::{zone_body, zones_body};
    check(
        "Zones",
        &zones_body(&[19, 6, 0, 1]),
        "0400021314010006140200001403000114",
    );
    check("Zone", &zone_body((1, 20)), "00011464");
}

#[test]
fn lucky_packets() {
    use super::lucky::{refused_body, result_body};
    use game_core::lucky::{Card, Flipped};
    let cat = Catalog::measured();
    let c = |item, qty| Card {
        item,
        qty,
        locked: true,
    };
    let f = Flipped {
        mode: 0,
        cell: 2,
        board: vec![c(415, 1); 9],
        rewards: vec![c(415, 1)],
        text: "Bạn nhận được: Đá cấp 5 x1".into(),
        milestones: Vec::new(),
    };
    check("LuckyResult", &result_body(&cat, &f), "010002090000019f000cc490c3a12063e1baa570203500000001010000019f000cc490c3a12063e1baa570203500000001010000019f000cc490c3a12063e1baa570203500000001010000019f000cc490c3a12063e1baa570203500000001010000019f000cc490c3a12063e1baa570203500000001010000019f000cc490c3a12063e1baa570203500000001010000019f000cc490c3a12063e1baa570203500000001010000019f000cc490c3a12063e1baa570203500000001010000019f000cc490c3a12063e1baa57020350000000101010000019f000cc490c3a12063e1baa57020350000000101002642e1baa16e206e68e1baad6e20c491c6b0e1bba3633a20c490c3a12063e1baa5702035207831");
    check(
        "LuckyResult(refused)",
        &refused_body(0, 9, "Vui lòng chọn 1 ô để lật"),
        "00000900000021567569206cc3b26e67206368e1bb8d6e203120c3b420c491e1bb83206ce1baad74",
    );
    // Giao thức 16: thưởng mốc, đợt đang diễn ra, đã lật 12 lượt, mốc 10 lượt (Xu ×500) đã gửi.
    use super::lucky::milestones_body;
    use game_core::lucky::{event_view, LuckyRules, Milestone, MilestoneItem};
    let r = LuckyRules {
        event_start: 1_000,
        event_end: 9_000,
        event_id: 0,
        milestone_seq: 0,
        milestones: vec![Milestone {
            id: 3,
            need: 10,
            item: 0,
            items: vec![MilestoneItem {
                item: 40,
                qty: 500,
                locked: true,
            }],
        }],
        ..Default::default()
    };
    let w = game_core::model::Welfare {
        lucky_event: 1_000,
        lucky_event_flips: 12,
        lucky_sent: vec![3],
        ..Default::default()
    };
    check(
        "LuckyMilestones",
        &milestones_body(&cat, &event_view(&r, &w, 2_000)),
        "0200000000000003e800000000000023280000000c01000000030000000a01010000002800025875000001f400",
    );
}

#[test]
fn snow_packets() {
    use super::snow::client::{build, buy, claim, craft, snow_info};
    use super::snow::{info_body, off_body};
    use game_core::model::Snow;
    let cat = Catalog::measured();
    let day = 86_400_000u64;
    let mut r = cat.snow_event.clone();
    r.enabled = true;
    (r.event_start, r.event_end) = (day, 15 * day);
    let s = Snow {
        event: day,
        boxes: 60,
        opened: vec![(823, 60)],
        built: 5,
        build_claimed: vec![1],
        ..Snow::default()
    };
    let body = info_body(&cat, &r, &s, 2 * day, 2);
    let i = snow_info(&body).unwrap();
    assert_eq!((i.state, i.tab, i.end), (1, 2, 15 * day));
    assert_eq!((i.npc.0, i.npc.1.as_str()), (900, "Cây Thông Noel"));
    assert_eq!(i.mob_gap, 3);
    assert_eq!((i.boxes, i.built), (60, 5));
    // Mốc hộp mặc định: một bảng mỗi hộp, Tuyết Đỏ đã mở 60 (mốc 50 nhận được), Tuyết Xanh chưa mở hộp nào.
    let t = &i.box_tables;
    assert_eq!(
        (t.len(), t[0].item, t[0].opened, t[1].item, t[1].opened),
        (2, 823, 60, 824, 0)
    );
    assert_eq!(
        (
            t[0].rows[0].status,
            t[1].rows[0].status,
            i.build_rows[0].status
        ),
        (1, 0, 2)
    );
    // Những ngày thu dọn: NPC vẫn đứng, gói đổi trạng thái.
    let end = info_body(&cat, &r, &s, 15 * day, 0);
    assert_eq!(snow_info(&end).unwrap().state, 2);
    assert_eq!(off_body(), [0]);
    assert_eq!(snow_info(&off_body()).unwrap().state, 0);
    assert!(snow_info(&body[..body.len() - 1]).is_none(), "gói cụt");
    assert_eq!(craft(823, 2), [1, 0, 0, 3, 55, 0, 2]);
    assert_eq!(buy(3), [3, 0, 3]);
    assert_eq!(build(4), [4, 0, 4]);
    assert_eq!(claim(1, 0), [5, 1, 0, 0, 0, 0]);
}

#[test]
fn spend_packets() {
    use super::spend::client::{spend_claim, spend_info, SpendRow};
    use super::spend::{info_body, off_body};
    use game_core::lucky::{Milestone, MilestoneItem};
    use game_core::model::Spend;
    use game_core::spend::SpendRules;
    let cat = Catalog::measured();
    let item = |item, qty, locked| MilestoneItem { item, qty, locked };
    let r = SpendRules {
        event_start: 1_000,
        event_end: 9_000,
        smith: false,
        open: false,
        craft: false,
        exchange: false,
        snow: false,
        milestones: vec![Milestone {
            id: 3,
            need: 10,
            item: 0,
            items: vec![item(40, 500, true), item(1, 2, true)],
        }],
        ..SpendRules::default()
    };
    let s = Spend {
        event: 1_000,
        total: 12,
        claimed: vec![],
    };
    let body = info_body(&cat, &r, &s, 2_000);
    let i = spend_info(&body).unwrap();
    assert_eq!((i.state, i.start, i.end, i.total), (2, 1_000, 9_000, 12));
    assert_eq!(
        i.rows,
        [SpendRow {
            id: 3,
            need: 10,
            status: 1,
            items: vec![
                (40, "Xu".into(), 500, false),
                (1, cat.item_name(1), 2, true)
            ],
        }]
    );
    check("SpendInfo", &body, "0200000000000003e80000000000002328000000000000000c004454c3ad6e68204b696d207469c3aa7520e1bb9f3a2043e1bbad612068c3a06e672e204d756120e1bb9f204368e1bba3207472e1bb9d69206b68c3b46e672074c3ad6e682e01000000030000000a01020000002800025875000001f40000000001001042c3ac6e68206dc3a175206e68e1bb8f0000000201");
    check("SpendInfo(off)", &off_body(), "00");
    assert_eq!(info_body(&cat, &r, &s, 9_000), off_body(), "hết đợt");
    check("SpendClaim", &spend_claim(3), "00000003");
}

#[test]
fn title_packets() {
    use super::titles::client::{title_wear, titles, Book};
    use super::titles::titles_body;
    use game_core::model::OwnedTitle;
    let mut p = player(&Catalog::measured());
    (p.character.title, p.character.title_until) = (726, 1_800_000_000_000);
    p.titles = vec![
        OwnedTitle {
            title: 723,
            until: 1_700_600_000_000,
        },
        OwnedTitle {
            title: 726,
            until: 1_800_000_000_000,
        },
    ];
    // giờ máy chủ, đang đeo 726, hai dòng theo mã.
    let body = titles_body(&p, 1_700_000_000_000);
    check(
        "Titles",
        &body,
        "0000018bcfe5680002d6000202d30000018bf3a8ae0002d6000001a3185c5000",
    );
    assert_eq!(
        titles(&body),
        Some(Book {
            now: 1_700_000_000_000,
            worn: 726,
            rows: vec![(723, 1_700_600_000_000), (726, 1_800_000_000_000)],
        })
    );
    // 723 hết hạn đúng lúc gửi: không còn trong gói dù chưa bị bỏ khỏi `Player::titles`.
    check(
        "Titles(một dòng hết hạn)",
        &titles_body(&p, 1_700_600_000_000),
        "0000018bf3a8ae0002d6000102d6000001a3185c5000",
    );
    // Danh hiệu đang đeo hết hạn: đang đeo 0, sổ rỗng.
    check(
        "Titles(hết hạn cả)",
        &titles_body(&p, 1_800_000_000_000),
        "000001a3185c500000000000",
    );
    assert_eq!(hex(&title_wear(726)), "02d6");
    assert_eq!(hex(&title_wear(0)), "0000");
}

#[test]
fn profile_packets() {
    use super::profile::client::{done, info, look, rename};
    use super::profile::{done_body, info_body, read, Request};
    use game_core::profile::{Action, ProfileRules};

    let body = info_body(&ProfileRules {
        rename_enabled: true,
        rename_currency: 2,
        rename_price: 100,
        look_enabled: false,
        look_currency: 0,
        look_price: 2_000_000,
    });
    check("ProfileInfo", &body, "0102000000640000001e8480");
    let got = info(&body).unwrap();
    assert_eq!(
        (got.rename_on, got.rename_currency, got.rename_price),
        (true, 2, 100)
    );
    assert_eq!(
        (got.look_on, got.look_currency, got.look_price),
        (false, 0, 2_000_000)
    );
    let body = done_body(Action::Look, "Abcde", &[1, 4, 2, 1, 14, 2]);
    check("ProfileDone", &body, "0200054162636465010402010e02");
    assert_eq!(done(&body), Some((2, "Abcde".into(), [1, 4, 2, 1, 14, 2])));
    assert_eq!(read(&[0]), Some(Request::Info));
    assert_eq!(
        read(&rename("TenMoi01")),
        Some(Request::Rename("TenMoi01".into()))
    );
    assert_eq!(read(&look(2, 1, 3, 5)), Some(Request::Look([2, 1, 3, 5])));
    // Việc lạ, thiếu hay thừa byte: sai bố cục.
    for bad in [
        &[][..],
        &[3],
        &[0, 0],
        &[2, 1, 2, 3],
        &[2, 1, 2, 3, 4, 5],
        &[1, 0],
    ] {
        assert_eq!(read(bad), None, "{bad:?}");
    }
}

/// Đuôi đá (giao thức 21) ngay trước dòng chỉ số: `u8 lỗ, u8 sao, lỗ × {u8 loại, u8 cấp}`; lỗ trống là `0, 0`.
#[test]
fn gem_tail_sits_before_the_stat_lines() {
    use game_core::model::{BagItem, Gems};
    let cat = Catalog::measured();
    let gems = Gems {
        holes: 3,
        stars: 2,
        sockets: [Gems::socket(5, 3), 0, Gems::socket(10, 6), 0, 0, 0],
    };
    let bag = [BagItem {
        slot: 4,
        item_id: 179,
        qty: 1,
        durability: 60,
        plus: 1,
        gems,
        ..Default::default()
    }];
    let body = bag_body(&cat, 42, &bag);
    // u8 sức chứa, u8 n, u8 ô, u32 mã, str tên, u16 số, 4 × u8 thuộc tính, rồi đuôi đá.
    let name = cat.item_name(179);
    let at = 2 + 1 + 4 + 2 + name.len() + 2 + 4;
    assert_eq!(&body[at..at + 8], [3, 2, 5, 3, 0, 0, 10, 6]);
    let (_, rows) = super::character::client::bag(&body).unwrap();
    assert_eq!(rows[0].gems, gems);
    let want: Vec<(u8, u32)> = game_core::gear::item_lines(&cat, 179, 0, 0, 1, &gems)
        .iter()
        .map(|l| (l.stat.code(), l.total()))
        .collect();
    assert_eq!(rows[0].stats, want);
    // Tấn Công cấp 3 (6) và Chính Xác cấp 6 (6) thành dòng mới, 2 sao: +2% làm tròn xuống.
    assert!(
        want.contains(&(5, 6)) && want.contains(&(16, 6)),
        "{want:?}"
    );
    // Món không đá: `0, 0` rồi dòng chỉ số.
    let plain = bag_body(
        &cat,
        42,
        &[BagItem {
            gems: Gems::NONE,
            ..bag[0]
        }],
    );
    assert_eq!(&plain[at..at + 2], [0, 0]);
    assert_eq!(plain.len(), body.len() - 6 - 2 * 5);
}

#[test]
fn gem_rules_carry_the_running_numbers() {
    let mut cat = Catalog::measured();
    let body = super::smith::gem_rules_body(&cat);
    let g = super::smith::client::read_gem_rules(&body).unwrap();
    assert_eq!(
        (g.max_level, g.allow_same_kind, g.max_holes, g.max_stars),
        (6, true, 6, 10)
    );
    assert_eq!(g.items, [900, 910, 911, 912]);
    assert_eq!(g.unsocket_kim, [1, 2, 3, 4, 5, 6]);
    assert_eq!(g.stats.len(), 10);
    assert_eq!(g.stats[0], (1, vec![1, 2, 4, 6, 9, 12]));
    assert_eq!(g.stats[6], (9, vec![20, 40, 70, 110, 160, 220]));
    assert_eq!(g.stats[9].0, 16);
    cat.smith.gem = Some(game_core::smith::GemRules {
        allow_same_kind: false,
        unsocket_kim: vec![9, 9, 9, 9, 9, 9],
        ..Default::default()
    });
    let g = super::smith::client::read_gem_rules(&super::smith::gem_rules_body(&cat)).unwrap();
    assert!(!g.allow_same_kind);
    assert_eq!(g.unsocket_kim, [9; 6]);
}

#[test]
fn gem_stars_carry_each_star_percent() {
    let mut cat = Catalog::measured();
    let body = super::smith::gem_stars_body(&cat);
    check(
        "GemStars",
        &body,
        "0a0001000100010001000100010001000100010001",
    );
    assert_eq!(
        super::smith::client::read_gem_stars(&body),
        Some(vec![1; 10])
    );
    let mut g = cat.smith.gem().clone();
    g.stars.truncate(3);
    g.stars[2].pct = 5;
    cat.smith.gem = Some(g);
    let body = super::smith::gem_stars_body(&cat);
    assert_eq!(
        super::smith::client::read_gem_stars(&body),
        Some(vec![1, 1, 5])
    );
}

#[test]
fn login_notice() {
    let body = login_notice_body("OPEN TEST", "Mở cửa 8h\nngày 27");
    check(
        "LoginNotice",
        &body,
        "00094f50454e205445535400164de1bb9f2063e1bbad612038680a6e67c3a079203237",
    );
    assert_eq!(
        super::auth::client::login_notice(&body),
        Some(("OPEN TEST".into(), "Mở cửa 8h\nngày 27".into()))
    );
    let body = login_notice_body("", "Bảo trì");
    check(
        "LoginNotice(no title)",
        &body,
        "0000000a42e1baa36f207472c3ac",
    );
    assert_eq!(
        super::auth::client::login_notice(&body[..body.len() - 1]),
        None
    );
}
