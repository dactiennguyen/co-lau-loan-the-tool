//! Vector byte dùng chung với client Unity: `tests/vectors/protocol.txt` (giá trị mẫu → byte, mã hoá bằng đúng hàm
//! server dùng). Test C# `NetVectorTests` đọc cùng file, giải mã rồi mã hoá lại phải ra đúng byte, nên đổi gói ở đây
//! mà quên client thì test C# đỏ. Đổi gói có chủ ý: `WRITE_VECTORS=1 cargo test -p game-server vectors` rồi sửa C#.

use std::fmt::Write as _;
use std::path::PathBuf;

use super::arena::client as arena_client;
use super::arena::{
    battle_chat_body, invited_body, match_found_body, prize_invited_body, prize_rules_body,
    refused_body, start_body as duel_start_body, status_body as arena_status_body, watch_list_body,
    watch_remove_body, watch_start_body, watch_upsert_body, MatchRow,
};
use super::auth::client as auth;
use super::auth::{
    auth_body, login_notice_body, options_body, pong_body, reason_body, token_body, welcome_body,
};
use super::auto::client as auto_client;
use super::auto::status_body as auto_status_body;
use super::battle::client as battle_client;
use super::battle::{
    blow_body, cast_body, end_body, item_body, mob_bosses_body, mobs_body, skip_body, start_body,
    turn_body, Kind,
};
use super::boss::client as boss_client;
use super::boss::{
    board_body as boss_board_body, history_body as boss_history_body, hp_body as boss_hp_body,
    session_body as boss_session_body,
};
use super::character::client as character_client;
use super::character::{
    bag_body, bag_slots_body, character, costume_body, durability_body, effects_body,
    equipment_body, info_body, self_id_body, skills_body, stats_hidden_body,
};
use super::daily::news_body as daily_news_body;
use super::device::check_body as device_check_body;
use super::device::client as device_client;
use super::donate::{button_body as donate_button_body, info_body as donate_info_body};
use super::friends::client as friends_client;
use super::friends::{friends_body, whisper_body};
use super::gear::detail_body;
use super::giftcode::client as gift_client;
use super::giftcode::result_body as gift_result_body;
use super::ground::client as ground_client;
use super::ground::{items_body, remove_body};
use super::lucky::client as lucky_client;
use super::lucky::{
    milestones_body as lucky_milestones_body, refused_body as lucky_refused_body,
    result_body as lucky_result_body,
};
use super::mail::client as mail_client;
use super::mail::{
    content_body, list_body, new_body, result_body as mail_result_body, unread_body,
};
use super::mailsend::client as mailsend_client;
use super::mailsend::{result_body as send_result_body, sent_list_body};
use super::map::client as map;
use super::map::{map_body, map_graph_body, position_body, world_map_body};
use super::market::client as market_client;
use super::market::{id_body, info_body as market_info_body, listed_body, page_body};
use super::open::client as open_client;
use super::open::{
    batch_body as open_batch_body, choosers_body as open_choosers_body,
    fees_body as open_fees_body, pickers_body as open_pickers_body,
    result_body as open_result_body,
};
use super::pin_lock::{client as pin_client, state_body as lock_body};
use super::players::client as players_client;
use super::players::{
    chat_body, leave_body, look_body, move_body, player_hp_body, players_body, update_body,
};
use super::quests::client as quests_client;
use super::quests::{
    notice_body, npc_say_body, quest_done_body, quest_goals_body, quest_maps_body, quests_body,
    request_refused_body,
};
use super::ranking::client as ranking_client;
use super::ranking::{
    arena_tabs_body, list_body as ranking_list_body, tabs_body as ranking_tabs_body,
    tabs_of as ranking_tabs_of,
};
use super::security::client as security_client;
use super::security::{state_body as security_body, Gmail};
use super::smith::client as smith_client;
use super::smith::shop_body;
use super::smith::{
    auto_stones_body, charm_limits_body, features_body as smith_features_body, quote_body,
    result_body as smith_result_body,
};
use super::snapshots::player;
use super::snow::client as snow_client;
use super::snow::{
    info_body as snow_info_body, limits_body as snow_limits_body, off_body as snow_off_body,
    ranking_body as snow_ranking_body,
};
use super::social::client as social_client;
use super::social::{blocks_body, info_body as player_info_body, info_missing_body, report_body};
use super::spend::client as spend_client;
use super::spend::{info_body as spend_info_body, off_body as spend_off_body};
use super::stash::client as stash_client;
use super::stash::stash_body;
use super::titles::client as titles_client;
use super::titles::titles_body;
use super::topup::client as topup_client;
use super::topup::info_body as topup_info_body;
use super::verify::client as verify_client;
use super::verify::{ask_body as verify_ask_body, result_body as verify_result_body, VerifyStep};
use super::zones::client as zones_client;
use super::zones::{zone_body, zones_body};
use crate::prelude::*;
use crate::presence::{Hp, PlayerInfo};
use game_core::arena::Flags;
use game_core::chat::Channel;
use game_core::daily::News as DailyNews;
use game_core::friends::Friend;
use game_core::gear::{Detail, Line, Stat};
use game_core::ground::{Ground, GroundItem, GroundRules};
use game_core::items::Grant;
use game_core::items::Look;
use game_core::mail::send::Sent;
use game_core::mail::{Mail, MailItem};
use game_core::market::{Listing, Page, MINE};
use game_core::model::{DailyQuest, PinLock};
use game_core::open::{Batch, GearGift, GearPool, OpenDef, OpenGift, Opened};
use game_core::smith::{Done, Job, Quote};
use game_core::social::{BlockOp, Blocked};
use game_core::wallet::Currency;

/// Giá trị mẫu; bên C# dùng đúng các giá trị này (`NetVectorTests`).
const USER: &str = "tester01";
const PASS: &str = "matkhau-12345";
const FULL_NAME: &str = "Nguyễn Văn An";
const BIRTH: &str = "2000-01-31";
const EMAIL: &str = "nguyenvanan@gmail.com";
const CHAR_NAME: &str = "Kiếm Khách";
const APPEARANCE: [u8; 6] = [1, 4, 2, 3, 14, 2];

fn hex(b: &[u8]) -> String {
    b.iter().map(|v| format!("{v:02x}")).collect()
}

fn frame(opcode: u16, payload: &[u8]) -> Vec<u8> {
    let mut out = ((2 + payload.len()) as u32).to_be_bytes().to_vec();
    out.extend_from_slice(&opcode.to_be_bytes());
    out.extend_from_slice(payload);
    out
}

fn vectors() -> Vec<(&'static str, &'static str, u16, Vec<u8>)> {
    let cat = Catalog::sample();
    let p = player(&cat);
    // Danh vọng, danh hiệu (giao thức 13): CharacterInfo lúc giờ cố định trước hạn.
    let mut titled = p.clone();
    titled.character.fame = 1234;
    titled.character.title = 726;
    titled.character.title_until = 1_800_000_000_000;
    // Sổ danh hiệu (giao thức 14): hai danh hiệu, đang đeo 726; `titled` giữ nguyên byte của CharacterInfo(title).
    let mut booked = titled.clone();
    booked.titles = vec![
        game_core::model::OwnedTitle {
            title: 723,
            until: 1_700_600_000_000,
        },
        game_core::model::OwnedTitle {
            title: 726,
            until: 1_800_000_000_000,
        },
    ];
    let mut hidden = p.clone();
    hidden.character.hide_hat = true;
    let layouts = Layouts::builtin();
    let mut x2 = p.character.clone();
    x2.exp_x2_until = 1_000_000 + 3_600_000;
    x2.exp_lock_until = 1_000_000 + 604_800_000;
    let mut no_layout = p.character.clone();
    no_layout.map = 999;
    // Cổng Luyện Ngục của dữ liệu thật: năm vòng xoáy và hai biển (hình 1 và 0 trong gói Map).
    let mut luyen_nguc = p.character.clone();
    luyen_nguc.map = 15;
    let shared = Shared::with_today(
        std::sync::Arc::new(game_storage::MemoryStore::default()),
        || Date {
            year: 2026,
            month: 11,
            day: 30,
        },
    )
    .with_catalog(cat.clone());
    // MobBosses có một mã: con đầu tiên của bản đồ 2 khai boss (dữ liệu mẫu không có boss ở đó).
    let mut boss_cat = cat.clone();
    if let Some(id) = boss_cat.spawns.iter().find(|s| s.map == 2).map(|s| s.mob) {
        if let Some(m) = boss_cat.mobs.iter_mut().find(|m| m.id == id) {
            m.boss = true;
        }
    }
    let boss_shared = Shared::with_today(
        std::sync::Arc::new(game_storage::MemoryStore::default()),
        || Date {
            year: 2026,
            month: 11,
            day: 30,
        },
    )
    .with_catalog(boss_cat);
    let other = PlayerInfo {
        id: 1001,
        name: CHAR_NAME.into(),
        level: 12,
        element: 2,
        appearance: APPEARANCE,
        map: 2,
        zone: 3,
        camp: 0,
        x: 1234,
        y: 608,
        battle: false,
        state: 5,
        facing: 1,
        // Máu (giao thức 16): thẻ mục tiêu "Tên lv12: 12.345/15.020".
        hp: Hp {
            now: 12_345,
            max: 15_020,
        },
        look: Look {
            pet: 9301,
            hat: 91100,
            clothing: 71300,
            weapon: 400700,
            wing: 130000,
            aura: 1,
            weapon_plus: 12,
            weapon_element: 4,
            hide_hat: false,
            title: 726,
        },
    };
    let other_battle = PlayerInfo {
        id: 1002,
        name: "Bạn Đồng Hành".into(),
        battle: true,
        state: 0,
        facing: 0,
        ..other.clone()
    };
    let ground = Ground::new(GroundRules::default());
    let account = |name: &str| Account {
        username: name.into(),
        full_name: FULL_NAME.into(),
        birth_date: BIRTH.into(),
        email: EMAIL.into(),
        salt: [0; 16],
        hash: [0; 32],
        iterations: 1,
        locked_until: None,
        lock_reason: None,
        clone: false,
        email_verified_at: None,
    };
    let created = Character {
        name: CHAR_NAME.into(),
        element: 4,
        level: 1,
        appearance: APPEARANCE,
        ..Default::default()
    };
    let form = RegisterForm {
        username: USER.into(),
        password: PASS.into(),
        confirm: PASS.into(),
        full_name: FULL_NAME.into(),
        birth_date: BIRTH.into(),
        email: EMAIL.into(),
    };
    let mut v = vec![
        // Bắt tay, Ping, đóng kết nối (bước 0).
        ("c2s", "Hello", c2s::HELLO, auth::hello()),
        (
            "c2s",
            "Hello(machine)",
            c2s::HELLO,
            auth::hello_with_machine(
                1,
                "Pixel 7",
                "Android OS 14 / API-34",
                "0123456789abcdef0123456789abcdef",
            ),
        ),
        ("s2c", "Welcome", s2c::WELCOME, welcome_body(PROTOCOL_VERSION)),
        (
            "c2s",
            "Ping",
            c2s::PING,
            0xDEAD_BEEFu32.to_be_bytes().to_vec(),
        ),
        ("s2c", "Pong", s2c::PONG, pong_body(0xDEAD_BEEF)),
        (
            "s2c",
            "Error",
            s2c::ERROR,
            reason_body("Gói Login sai bố cục"),
        ),
        (
            "s2c",
            "Kicked",
            s2c::KICKED,
            reason_body("Nhân vật vào game ở nơi khác"),
        ),
        (
            "frame",
            "Login",
            c2s::LOGIN,
            frame(c2s::LOGIN, &auth::login(USER, PASS)),
        ),
        // Tài khoản và nhân vật (bước 1).
        ("c2s", "Register", c2s::REGISTER, auth::register(&form)),
        ("c2s", "Login", c2s::LOGIN, auth::login(USER, PASS)),
        ("c2s", "EnterGame", c2s::ENTER_GAME, Vec::new()),
        (
            "c2s",
            "CharacterOptions",
            c2s::CHARACTER_OPTIONS,
            Vec::new(),
        ),
        (
            "c2s",
            "CreateCharacter",
            c2s::CREATE_CHARACTER,
            auth::create(CHAR_NAME, APPEARANCE),
        ),
        (
            "s2c",
            "RegisterResult(ok)",
            s2c::REGISTER_RESULT,
            auth_body(&Ok(account(USER))),
        ),
        (
            "s2c",
            "LoginResult(fail)",
            s2c::LOGIN_RESULT,
            auth_body(&Err("Sai tên tài khoản hoặc mật khẩu".into())),
        ),
        ("s2c", "EnterResult(none)", s2c::ENTER_RESULT, vec![0]),
        ("s2c", "EnterResult(yes)", s2c::ENTER_RESULT, vec![1]),
        (
            "s2c",
            "CharacterOptions",
            s2c::CHARACTER_OPTIONS,
            options_body(),
        ),
        (
            "s2c",
            "CreateResult(ok)",
            s2c::CREATE_RESULT,
            character(Writer::new().u8(1), &created).into_bytes(),
        ),
        (
            "s2c",
            "CreateResult(fail)",
            s2c::CREATE_RESULT,
            auth_body(&Err("Tên nhân vật đã có người dùng".into())),
        ),
        (
            "s2c",
            "CharacterInfo",
            s2c::CHARACTER_INFO,
            info_body(&cat, &p, 1_700_000_000_000),
        ),
        (
            "s2c",
            "CharacterInfo(hide hat)",
            s2c::CHARACTER_INFO,
            info_body(&cat, &hidden, 1_700_000_000_000),
        ),
        (
            "s2c",
            "CharacterInfo(title)",
            s2c::CHARACTER_INFO,
            info_body(&cat, &titled, 1_700_000_000_000),
        ),
        ("s2c", "SelfId", s2c::SELF_ID, self_id_body(5131)),
        (
            "s2c",
            "StatsHidden",
            s2c::STATS_HIDDEN,
            stats_hidden_body(1002, true),
        ),
        // Bản đồ (bước 2).
        ("c2s", "Move", c2s::MOVE, map::move_as(1234, 608, 5, 1)),
        ("c2s", "UsePortal", c2s::USE_PORTAL, map::portal(1015)),
        ("c2s", "WorldMap", c2s::WORLD_MAP, Vec::new()),
        ("c2s", "EnterRegion", c2s::ENTER_REGION, map::enter_region(14)),
        (
            "s2c",
            "WorldMap",
            s2c::WORLD_MAP,
            world_map_body(&Catalog::builtin(), &p, true),
        ),
        ("c2s", "TalkNpc", c2s::TALK_NPC, map::talk(2001)),
        ("c2s", "NpcChoose", c2s::NPC_CHOOSE, map::choose(161, 2)),
        ("s2c", "Position", s2c::POSITION, position_body(300, 200)),
        (
            "s2c",
            "Map(layout)",
            s2c::MAP,
            map_body(&cat, &layouts, &p.character),
        ),
        (
            "s2c",
            "Map(no layout)",
            s2c::MAP,
            map_body(&cat, &layouts, &no_layout),
        ),
        (
            "s2c",
            "Map(M15)",
            s2c::MAP,
            map_body(&Catalog::builtin(), &Layouts::default(), &luyen_nguc),
        ),
        ("s2c", "Mobs", s2c::MOBS, mobs_body(&shared, 2, 0)),
        ("s2c", "MobBosses", s2c::MOB_BOSSES, mob_bosses_body(&boss_shared, 2, 0)),
        (
            "s2c",
            "NpcSay",
            s2c::NPC_SAY,
            npc_say_body(
                2001,
                "Trưởng Làng",
                "Chào con.\nHãy giúp ta.",
                &[(0, "Nón Nam\n[Xu]".into()), (1, "OK".into())],
            ),
        ),
        ("s2c", "NpcClose", s2c::NPC_CLOSE, Vec::new()),
        ("s2c", "Quests", s2c::QUESTS, quests_body(&cat, &p)),
        (
            "s2c",
            "QuestGoals",
            s2c::QUEST_GOALS,
            quest_goals_body(&cat, &p),
        ),
        ("s2c", "QuestMaps", s2c::QUEST_MAPS, quest_maps_body(&cat, &p)),
        ("s2c", "MapGraph", s2c::MAP_GRAPH, map_graph_body(&cat, &p)),
        (
            "s2c",
            "QuestDone",
            s2c::QUEST_DONE,
            quest_done_body(7, "Ngày Đầu", &["100 kinh nghiệm".into(), "500 Xu".into()]),
        ),
        (
            "s2c",
            "Notice",
            s2c::NOTICE,
            notice_body("Chưa lại gần NPC"),
        ),
        // Từ chối có gói riêng (giao thức 19): Refused đi ngay sau Notice, mang opcode của gói bị từ chối.
        (
            "s2c",
            "Refused",
            s2c::REFUSED,
            request_refused_body(c2s::SMITH_UPGRADE),
        ),
        // Nhân vật, túi đồ (bước 3).
        ("c2s", "Equip", c2s::EQUIP, vec![3]),
        ("c2s", "Unequip", c2s::UNEQUIP, vec![0]),
        (
            "c2s",
            "UseItem",
            c2s::USE_ITEM,
            character_client::use_item(5),
        ),
        (
            "c2s",
            "UseMany",
            c2s::USE_MANY,
            character_client::use_many(5, 300),
        ),
        (
            "c2s",
            "AddPoints",
            c2s::ADD_POINTS,
            character_client::add_points(2, 7),
        ),
        ("c2s", "Repair", c2s::REPAIR, character_client::repair(1, 3)),
        (
            "c2s",
            "DropItem",
            c2s::DROP_ITEM,
            character_client::drop_item(4),
        ),
        ("c2s", "SortBag", c2s::SORT_BAG, Vec::new()),
        (
            "c2s",
            "HideHat",
            c2s::HIDE_HAT,
            character_client::hide_hat(true),
        ),
        (
            "c2s",
            "HideCostume",
            c2s::HIDE_COSTUME,
            character_client::hide_costume(true),
        ),
        (
            "c2s",
            "HideStats",
            c2s::HIDE_STATS,
            character_client::hide_stats(true),
        ),
        (
            "c2s",
            "EndEffect",
            c2s::END_EFFECT,
            character_client::end_effect(2),
        ),
        (
            "s2c",
            "Costume",
            s2c::COSTUME,
            costume_body(&costume_sample(&cat)),
        ),
        ("s2c", "Bag", s2c::BAG, bag_body(&cat, 42, &p.bag)),
        (
            "s2c",
            "BagSlots",
            s2c::BAG_SLOTS,
            bag_slots_body(&cat, &[(0, Some(p.bag[0])), (1, None)]),
        ),
        ("s2c", "Equipment", s2c::EQUIPMENT, equipment_body(&cat, &p)),
        (
            "s2c",
            "Durability",
            s2c::DURABILITY,
            durability_body(&cat, &p),
        ),
        ("s2c", "Effects", s2c::EFFECTS, effects_body(&x2, 1_000_000)),
        (
            "c2s",
            "LearnSkill",
            c2s::LEARN_SKILL,
            character_client::learn_skill(1001),
        ),
        ("s2c", "Skills", s2c::SKILLS, skills_body(&cat, &p)),
        (
            "c2s",
            "OpenPanel",
            c2s::OPEN_PANEL,
            quests_client::open_panel(1),
        ),
        // Bước 5: nhiều người, chat, khu, đồ trên đất.
        (
            "s2c",
            "Players",
            s2c::PLAYERS,
            players_body(&[other.clone(), other_battle.clone()]),
        ),
        (
            "s2c",
            "PlayerEnter",
            s2c::PLAYER_ENTER,
            other.write(Writer::new()).into_bytes(),
        ),
        (
            "s2c",
            "PlayerLeave",
            s2c::PLAYER_LEAVE,
            leave_body(other.id).to_vec(),
        ),
        (
            "s2c",
            "PlayerMove",
            s2c::PLAYER_MOVE,
            move_body(other.id, (1300, 600, 1, 1)).to_vec(),
        ),
        (
            "s2c",
            "PlayerUpdate",
            s2c::PLAYER_UPDATE,
            update_body(other.id, 13, true).to_vec(),
        ),
        (
            "s2c",
            "PlayerLook",
            s2c::PLAYER_LOOK,
            look_body(other.id, &other.look).to_vec(),
        ),
        (
            "s2c",
            "PlayerHp",
            s2c::PLAYER_HP,
            player_hp_body(
                other.id,
                Hp {
                    now: 9_876,
                    max: 15_020,
                },
            )
            .to_vec(),
        ),
        ("c2s", "Chat", c2s::CHAT, players_client::chat(1, CHAT_TEXT)),
        (
            "s2c",
            "Chat",
            s2c::CHAT,
            chat_body(Channel::World, other.id, &other.name, CHAT_TEXT).to_vec(),
        ),
        (
            "s2c",
            "Chat(server)",
            s2c::CHAT,
            chat_body(Channel::Server, 0, "", "Bảo trì lúc 23:00").to_vec(),
        ),
        ("c2s", "ZoneList", c2s::ZONE_LIST, Vec::new()),
        (
            "c2s",
            "ZoneSwitch",
            c2s::ZONE_SWITCH,
            zones_client::switch(3),
        ),
        ("s2c", "Zones", s2c::ZONES, zones_body(&[5, 9, 20])),
        ("s2c", "Zone", s2c::ZONE, zone_body((2, 3))),
        ("c2s", "PickUp", c2s::PICK_UP, ground_client::pick_up(77)),
        (
            "s2c",
            "GroundList",
            s2c::GROUND_LIST,
            items_body(&cat, &ground, 2, &[old_item(40, 137), old_item(3, 1)]),
        ),
        (
            "s2c",
            "GroundAdd",
            s2c::GROUND_ADD,
            items_body(&cat, &ground, 2, &[old_item(40, 137)]),
        ),
        (
            "s2c",
            "GroundRemove",
            s2c::GROUND_REMOVE,
            remove_body(2, 77, 1),
        ),
        (
            "c2s",
            "GiftCode",
            c2s::GIFT_CODE,
            gift_client::gift_code("TANTHU"),
        ),
        (
            "s2c",
            "GiftCodeResult",
            s2c::GIFT_CODE_RESULT,
            gift_result_body(
                true,
                "Nhập mã thành công, phần thưởng đã được gửi vào hộp thư",
            ),
        ),
        (
            "s2c",
            "GiftCodeResult(error)",
            s2c::GIFT_CODE_RESULT,
            gift_result_body(false, "Mã không tồn tại"),
        ),
        // Hương Lão → Mã quà tặng (như `s2c/1224`): mở tab Giftcode.
        ("s2c", "GiftCodeOpen", s2c::GIFT_CODE_OPEN, Vec::new()),
        // Nhiệm vụ ngày (như `s2c/1195`): không giữ, đang giữ, vừa trả, tiến độ (G1, NP1).
        (
            "s2c",
            "DailyQuest(none)",
            s2c::DAILY_QUEST,
            daily_news_body(&cat, &DailyNews::None),
        ),
        (
            "s2c",
            "DailyQuest",
            s2c::DAILY_QUEST,
            daily_news_body(
                &cat,
                &DailyNews::Quest(DailyQuest {
                    quest_id: 116,
                    level: 31,
                    progress: 1,
                    target: 3,
                }),
            ),
        ),
        (
            "s2c",
            "DailyQuest(done)",
            s2c::DAILY_QUEST,
            daily_news_body(
                &cat,
                &DailyNews::Done {
                    name: "Nhặt xu".into(),
                    rewards: vec!["727 kinh nghiệm".into(), "590 xu".into()],
                },
            ),
        ),
        (
            "s2c",
            "DailyQuest(progress)",
            s2c::DAILY_QUEST,
            daily_news_body(
                &cat,
                &DailyNews::Progress {
                    progress: 218,
                    target: 2100,
                },
            ),
        ),
        // Pháp sư (bước 6, docs/rules/smith.md): hỏi giá / bắt đầu, báo giá, kết quả, chỉ số cấp sau.
        (
            "c2s",
            "SmithUpgrade",
            c2s::SMITH_UPGRADE,
            smith_client::smith_upgrade(false, true, 7, Some(9), &[(12, 2), (15, 1)]),
        ),
        (
            "c2s",
            "SmithUpgrade(start)",
            c2s::SMITH_UPGRADE,
            smith_client::smith_upgrade(true, false, 7, None, &[(12, 3)]),
        ),
        // Tự chọn đá (docs/rules/smith.md#tự-chọn-đá): yêu cầu, các viên server chọn, cờ việc làm thêm.
        (
            "c2s",
            "SmithAutoStones",
            c2s::SMITH_AUTO_STONES,
            smith_client::smith_auto_stones(7, true),
        ),
        (
            "s2c",
            "SmithAutoStones",
            s2c::SMITH_AUTO_STONES,
            auto_stones_body(
                7,
                &game_core::smith::AutoStones {
                    picks: vec![(15, 2), (12, 300)],
                    rate: 65,
                    best: true,
                },
            ),
        ),
        (
            "s2c",
            "SmithFeatures",
            s2c::SMITH_FEATURES,
            smith_features_body(),
        ),
        (
            "c2s",
            "SmithFuse",
            c2s::SMITH_FUSE,
            smith_client::smith_fuse(true, &[(20, 4), (21, 1)]),
        ),
        (
            "c2s",
            "SmithSplit",
            c2s::SMITH_SPLIT,
            smith_client::smith_split(false, 7),
        ),
        (
            "c2s",
            "SmithTransmute",
            c2s::SMITH_TRANSMUTE,
            smith_client::smith_transmute(true, 7, 8, 26),
        ),
        (
            "c2s",
            "SmithReelement",
            c2s::SMITH_REELEMENT,
            smith_client::smith_slots(false, &[7, 26]),
        ),
        (
            "c2s",
            "SmithRingMerge",
            c2s::SMITH_RING_MERGE,
            smith_client::smith_slots(true, &[4, 5]),
        ),
        (
            "c2s",
            "SmithCharm",
            c2s::SMITH_CHARM,
            smith_client::smith_charm(true, &[(4, 3), (9, 1)]),
        ),
        (
            "c2s",
            "SmithSpirit",
            c2s::SMITH_SPIRIT,
            smith_client::smith_spirit(false, 1, &[3, 9], None),
        ),
        (
            "c2s",
            "SmithSpirit(keep)",
            c2s::SMITH_SPIRIT,
            smith_client::smith_spirit(true, 1, &[0, 2, 3], Some(1)),
        ),
        (
            "c2s",
            "SmithGearWash",
            c2s::SMITH_GEAR_WASH,
            smith_client::smith_slots(true, &[6, 12]),
        ),
        (
            "c2s",
            "SmithGem(inlay)",
            c2s::SMITH_GEM,
            smith_client::smith_gem(None, 13, 7, Some(4), Some(9), None, (0, false), &[]),
        ),
        (
            "c2s",
            "SmithGem(drill)",
            c2s::SMITH_GEM,
            smith_client::smith_gem(Some((10_000, 0, 100, vec![(910, 0, 1)])), 11, 8, Some(4), None, None, (0, false), &[(10, 2), (11, 1)]),
        ),
        (
            "c2s",
            "SmithGem(craft)",
            c2s::SMITH_GEM,
            smith_client::smith_gem(Some((30_000, 0, 100, vec![(406, 0, 4600), (413, 0, 2300)])), 15, 9, None, None, None, (3, true), &[]),
        ),
        (
            "s2c",
            "GemRules",
            s2c::GEM_RULES,
            super::smith::gem_rules_body(&cat),
        ),
        (
            "s2c",
            "GemStars",
            s2c::GEM_STARS,
            super::smith::gem_stars_body(&cat),
        ),
        (
            "s2c",
            "SmithQuote(gem)",
            s2c::SMITH_QUOTE,
            quote_body(
                &cat,
                Job::Inlay,
                &Quote {
                    ready: true,
                    text: "Khảm Bảo Thạch Tấn Công cấp 3 vào lỗ 1".into(),
                    rate: 100,
                    fee: 15_000,
                    fee_currency: Currency::Xu,
                    kim: 0,
                    preview: vec![Grant {
                        plus: 3,
                        locked: true,
                        gems: game_core::model::Gems {
                            holes: 2,
                            stars: 1,
                            sockets: [0x53, 0, 0, 0, 0, 0],
                        },
                        ..Grant::new(6, 1)
                    }],
                    choices: Vec::new(),
                },
                Some((7, &[(0x0102_0304, 3, 1)])),
            ),
        ),
        (
            "s2c",
            "SmithCharmLimits",
            s2c::SMITH_CHARM_LIMITS,
            charm_limits_body(&[(35, 5), (616, 20)]),
        ),
        (
            "s2c",
            "SmithQuote",
            s2c::SMITH_QUOTE,
            quote_body(&cat, Job::Upgrade, &smith_quote(), None),
        ),
        (
            "s2c",
            "SmithQuote(choices)",
            s2c::SMITH_QUOTE,
            quote_body(
                &cat,
                Job::SpiritWash,
                &Quote {
                    ready: false,
                    text: "Tẩy Linh: Thú cưng Slime +5\nChọn dòng Khai Linh giữ lại bằng Định Linh Phù".into(),
                    rate: 100,
                    fee: 0,
                    fee_currency: Currency::Xu,
                    kim: 0,
                    preview: Vec::new(),
                    choices: vec!["9% sức tấn công (về +3)".into(), "6% kinh nghiệm (về +2)".into()],
                },
                None,
            ),
        ),
        (
            "s2c",
            "SmithQuote(fuse)",
            s2c::SMITH_QUOTE,
            quote_body(
                &cat,
                Job::Fuse,
                &Quote {
                    ready: true,
                    text: "Luyện thành Đá cấp 3 Khóa\nCần: 7 Xu\nTỉ lệ thành công: 100%".into(),
                    rate: 100,
                    fee: 7,
                    fee_currency: Currency::Xu,
                    kim: 0,
                    preview: vec![Grant {
                        locked: true,
                        ..Grant::new(413, 1)
                    }],
                    choices: Vec::new(),
                },
                None,
            ),
        ),
        (
            "s2c",
            "SmithResult",
            s2c::SMITH_RESULT,
            smith_result_body(
                &cat,
                Job::Upgrade,
                &Done {
                    success: true,
                    text: "Nâng cấp thành công! Kiếm sắt +3".into(),
                    items: vec![BagItem {
                        slot: 7,
                        item_id: 6,
                        qty: 1,
                        durability: 40,
                        locked: true,
                        plus: 3,
                        element: 1,
                        quality: 2,
                        roll: 0, term: Default::default(),
                        gems: Default::default(), }],
                    log: game_core::history::Action::new(game_core::history::ActionKind::Upgrade, 0),
                },
            ),
        ),
        (
            "s2c",
            "SmithResult(fail)",
            s2c::SMITH_RESULT,
            smith_result_body(
                &cat,
                Job::Fuse,
                &Done {
                    success: false,
                    text: "Luyện đá thất bại! Mất 1 viên đá, còn lại 1 Đá cấp 5".into(),
                    items: vec![BagItem {
                        slot: 20,
                        item_id: 415,
                        qty: 3,
                        locked: true,
                        ..Default::default()
                    }],
                    log: game_core::history::Action::new(game_core::history::ActionKind::Upgrade, 0),
                },
            ),
        ),
        (
            "s2c",
            "UpgradePreview",
            s2c::UPGRADE_PREVIEW,
            detail_body(
                &cat,
                &Detail {
                    place: 1,
                    slot: 7,
                    item_id: 6,
                    quality: 2,
                    plus: 4,
                    element: 1,
                    tier: 21,
                    lines: vec![
                        Line {
                            stat: Stat::Attack,
                            base: 25,
                            plus: 12,
                            gem: 0,
                        },
                        Line {
                            stat: Stat::Crit,
                            base: 2,
                            plus: 1,
                            gem: 0,
                        },
                    ],
                },
            ),
        ),
        (
            "c2s",
            "LuckyFlip",
            c2s::LUCKY_FLIP,
            lucky_client::lucky_flip(0, 4),
        ),
        (
            "s2c",
            "LuckyResult",
            s2c::LUCKY_RESULT,
            lucky_result_body(&cat, &lucky_sample()),
        ),
        (
            "s2c",
            "LuckyResult(refused)",
            s2c::LUCKY_RESULT,
            lucky_refused_body(1, 8, "Cần ít nhất 10 Vé may mắn để lật x10"),
        ),
        (
            "s2c",
            "LuckyResult(milestone)",
            s2c::LUCKY_RESULT,
            lucky_result_body(&cat, &lucky_milestone_sample()),
        ),
        ("c2s", "LuckyMilestones", c2s::LUCKY_MILESTONES, Vec::new()),
        (
            "s2c",
            "LuckyMilestones",
            s2c::LUCKY_MILESTONES,
            lucky_milestones_sample(&cat, true),
        ),
        (
            "s2c",
            "LuckyMilestones(off)",
            s2c::LUCKY_MILESTONES,
            lucky_milestones_sample(&cat, false),
        ),
        // Mốc tiêu Kim (docs/rules/spend.md).
        (
            "c2s",
            "SpendClaim",
            c2s::SPEND_CLAIM,
            spend_client::spend_claim(3),
        ),
        ("s2c", "SpendInfo", s2c::SPEND_INFO, spend_sample(&cat, 1)),
        (
            "s2c",
            "SpendInfo(upcoming)",
            s2c::SPEND_INFO,
            spend_sample(&cat, -1),
        ),
        ("s2c", "SpendInfo(off)", s2c::SPEND_INFO, spend_off_body()),
        // Mốc nạp (docs/rules/topup.md): cùng khuôn SpendInfo, số là tiền đồng.
        (
            "c2s",
            "TopupClaim",
            c2s::TOPUP_CLAIM,
            topup_client::topup_claim(2),
        ),
        ("s2c", "TopupInfo", s2c::TOPUP_INFO, topup_sample(&cat, 1)),
        (
            "s2c",
            "TopupInfo(upcoming)",
            s2c::TOPUP_INFO,
            topup_sample(&cat, -1),
        ),
        ("s2c", "TopupInfo(off)", s2c::TOPUP_INFO, spend_off_body()),
        // Kiểm tra thiết bị (docs/rules/device.md).
        (
            "s2c",
            "DeviceCheck",
            s2c::DEVICE_CHECK,
            device_check_body(true, game_core::device::RECHECK_SECS),
        ),
        (
            "s2c",
            "DeviceCheck(off)",
            s2c::DEVICE_CHECK,
            device_check_body(false, game_core::device::RECHECK_SECS),
        ),
        // Nút Nạp Kim trên HUD (docs/rules/donate.md#nút-nạp-kim-trong-game).
        (
            "s2c",
            "DonateButton",
            s2c::DONATE_BUTTON,
            donate_button_body(&donate_button_sample()),
        ),
        ("c2s", "DonateInfo", c2s::DONATE_INFO, Vec::new()),
        (
            "s2c",
            "DonateInfo",
            s2c::DONATE_INFO,
            donate_info_body(&donate_button_sample(), "tester_01", Some(&donate_promo_sample())),
        ),
        (
            "s2c",
            "DonateInfo(closed)",
            s2c::DONATE_INFO,
            donate_info_body(&game_core::donate::DonateRules::default(), "tester_01", None),
        ),
        // Mã giới thiệu (docs/rules/referral.md#gói).
        (
            "c2s",
            "Referral",
            c2s::REFERRAL,
            super::referral::client::ask(),
        ),
        (
            "c2s",
            "Referral(enter)",
            c2s::REFERRAL,
            super::referral::client::enter("KTRMQB"),
        ),
        (
            "s2c",
            "ReferralState",
            s2c::REFERRAL_STATE,
            super::referral::state_body(&referral_sample(true).rules),
        ),
        (
            "s2c",
            "ReferralInfo",
            s2c::REFERRAL_INFO,
            super::referral::info_body(&referral_sample(true)),
        ),
        (
            "s2c",
            "ReferralInfo(off)",
            s2c::REFERRAL_INFO,
            super::referral::info_body(&referral_sample(false)),
        ),
        // Đổi tên, Ngoại hình (docs/rules/profile.md#gói).
        (
            "c2s",
            "Profile(info)",
            c2s::PROFILE,
            super::profile::client::ask(),
        ),
        (
            "c2s",
            "Profile(rename)",
            c2s::PROFILE,
            super::profile::client::rename("TenMoi01"),
        ),
        (
            "c2s",
            "Profile(look)",
            c2s::PROFILE,
            super::profile::client::look(2, 1, 3, 5),
        ),
        (
            "s2c",
            "ProfileInfo",
            s2c::PROFILE_INFO,
            super::profile::info_body(&game_core::profile::ProfileRules {
                rename_enabled: true,
                rename_currency: real_currency(2),
                rename_price: 100,
                look_enabled: true,
                look_currency: real_currency(2),
                look_price: 50,
            }),
        ),
        (
            "s2c",
            "ProfileDone",
            s2c::PROFILE_DONE,
            super::profile::done_body(
                game_core::profile::Action::Rename,
                "TenMoi01",
                &[0, 2, 1, 3, 5, 1],
            ),
        ),
        // Tranh Bá Sứ Quân (docs/rules/clan.md#gói-tranh-bá).
        (
            "c2s",
            "ClanWar(state)",
            c2s::CLAN_WAR,
            super::clan_war::client::ask_state(),
        ),
        (
            "c2s",
            "ClanWar(board)",
            c2s::CLAN_WAR,
            super::clan_war::client::ask_board(),
        ),
        (
            "s2c",
            "ClanWarClock",
            s2c::CLAN_WAR_CLOCK,
            super::clan_war::clock_body(clan_war_state_sample().now),
        ),
        (
            "s2c",
            "ClanWarState",
            s2c::CLAN_WAR_STATE,
            super::clan_war::state_body(&clan_war_state_sample()),
        ),
        (
            "s2c",
            "ClanWarState(closed)",
            s2c::CLAN_WAR_STATE,
            super::clan_war::state_body(&super::clan_war::StateView::closed()),
        ),
        clan_war_board_vector(true),
        clan_war_board_vector(false),
        // Xác minh Gmail lúc đăng nhập (docs/rules/verify.md#giao-thức).
        (
            "s2c",
            "EmailVerify",
            s2c::EMAIL_VERIFY,
            verify_ask_body(true, "ng•••@gmail.com", true, 42),
        ),
        (
            "c2s",
            "EmailVerifySend",
            c2s::EMAIL_VERIFY_SEND,
            Vec::new(),
        ),
        (
            "c2s",
            "EmailVerifyCode",
            c2s::EMAIL_VERIFY_CODE,
            verify_client::code("012345"),
        ),
        (
            "s2c",
            "EmailVerifyResult",
            s2c::EMAIL_VERIFY_RESULT,
            verify_result_body(VerifyStep::Code, false, "Mã không đúng", 17),
        ),
        // Bảo mật tài khoản (docs/rules/security.md#gói).
        ("c2s", "Security", c2s::SECURITY, security_client::op(0, &[])),
        (
            "c2s",
            "Security(password)",
            c2s::SECURITY,
            security_client::op(1, &["matkhau1", "matkhau2", "matkhau2"]),
        ),
        ("c2s", "Security(send code)", c2s::SECURITY, security_client::op(2, &[])),
        (
            "c2s",
            "Security(code)",
            c2s::SECURITY,
            security_client::op(3, &["012345"]),
        ),
        (
            "s2c",
            "Security",
            s2c::SECURITY,
            security_body(
                None,
                &Gmail {
                    email: "ng•••@gmail.com".into(),
                    open: true,
                    has_code: true,
                    wait: 42,
                    ..Gmail::default()
                },
            ),
        ),
        (
            "s2c",
            "Security(wrong password)",
            s2c::SECURITY,
            security_body(
                Some((1, false, "Mật khẩu hiện tại không đúng")),
                &Gmail {
                    email: "ng•••@gmail.com".into(),
                    verified: true,
                    ..Gmail::default()
                },
            ),
        ),
        (
            "c2s",
            "DeviceReport",
            c2s::DEVICE_REPORT,
            device_client::device_report(
                1,
                0b1001,
                0x7ff,
                "0.1.118",
                device_client::Machine {
                    model: "Pixel 7",
                    os: "Android OS 14 / API-34",
                    id: "0123456789abcdef0123456789abcdef",
                },
                &["su:/system/xbin/su", "maps:frida-agent"],
            ),
        ),
        ("c2s", "AutoOpen", c2s::AUTO, auto_client::open()),
        (
            "c2s",
            "AutoStart",
            c2s::AUTO,
            auto_client::start(&[101, 102], 3),
        ),
        ("c2s", "AutoStop", c2s::AUTO, auto_client::stop(1)),
        (
            "s2c",
            "AutoStatus",
            s2c::AUTO_STATUS,
            auto_status_body(
                1,
                0,
                "",
                &game_core::auto::Status {
                    running: true,
                    left_ms: 3_723_000,
                    free_used_ms: 1_800_000,
                    free_max_ms: 3_600_000,
                    level: 10,
                },
            ),
        ),
        (
            "s2c",
            "AutoStatus(refused)",
            s2c::AUTO_STATUS,
            auto_status_body(
                1,
                2,
                "Đạt cấp 10 để dùng tự động.",
                &game_core::auto::Status {
                    running: false,
                    left_ms: 0,
                    free_used_ms: 0,
                    free_max_ms: 0,
                    level: 10,
                },
            ),
        ),
        (
            "c2s",
            "DuelInvite",
            c2s::DUEL_INVITE,
            arena_client::invite(
                CHAR_NAME,
                Flags {
                    watch: true,
                    no_skills: false,
                },
            ),
        ),
        (
            "c2s",
            "DuelAnswer",
            c2s::DUEL_ANSWER,
            arena_client::answer(42, true),
        ),
        (
            "s2c",
            "DuelInvited",
            s2c::DUEL_INVITED,
            invited_body(
                42,
                other.id,
                CHAR_NAME,
                105,
                2,
                1,
                Flags {
                    watch: true,
                    no_skills: true,
                },
                20,
            ),
        ),
        ("s2c", "DuelRefused", s2c::DUEL_REFUSED, refused_body(CHAR_NAME)),
        // Phần thưởng khiêu chiến (docs/rules/arena.md#phần-thưởng-khiêu-chiến).
        (
            "c2s",
            "DuelInvite(prize)",
            c2s::DUEL_INVITE,
            arena_client::invite_prize(
                CHAR_NAME,
                Flags {
                    watch: true,
                    no_skills: false,
                },
                2,
                50,
            ),
        ),
        (
            "s2c",
            "DuelPrizeInvited",
            s2c::DUEL_PRIZE_INVITED,
            prize_invited_body(
                invited_body(42, other.id, CHAR_NAME, 105, 2, 1, Flags::default(), 20),
                &game_core::arena::Prize {
                    currency: game_core::wallet::Currency::Xu,
                    stake: 10_000,
                    fee_percent: 10,
                },
            ),
        ),
        (
            "s2c",
            "DuelPrizeRules",
            s2c::DUEL_PRIZE_RULES,
            prize_rules_body(&game_core::arena::PrizeRules {
                enabled: true,
                ..Default::default()
            }),
        ),
        (
            "s2c",
            "DuelStart",
            s2c::DUEL_START,
            duel_start_body(
                7,
                &other,
                Flags {
                    watch: false,
                    no_skills: true,
                },
                &duel_sample(),
                30,
            ),
        ),
        (
            "c2s",
            "BattleChat",
            c2s::BATTLE_CHAT,
            arena_client::battle_chat(CHAT_TEXT),
        ),
        (
            "s2c",
            "BattleChat",
            s2c::BATTLE_CHAT,
            battle_chat_body(other.id, game_core::battle::Side::Mob, CHAT_TEXT),
        ),
        ("c2s", "WatchList", c2s::WATCH_LIST, arena_client::watch_list(true)),
        ("c2s", "WatchStart", c2s::WATCH_START, arena_client::watch(7)),
        ("c2s", "WatchLeave", c2s::WATCH_LEAVE, Vec::new()),
        (
            "s2c",
            "WatchList",
            s2c::WATCH_LIST,
            watch_list_body(true, &[match_sample(), MatchRow { id: 8, viewers: 0, no_skills: false, ranked: true, bracket: 3, ..match_sample() }]),
        ),
        ("s2c", "WatchMatch", s2c::WATCH_MATCH, watch_upsert_body(&match_sample())),
        ("s2c", "WatchMatchRemove", s2c::WATCH_MATCH, watch_remove_body(7)),
        (
            "s2c",
            "WatchStart",
            s2c::WATCH_START,
            watch_start_body(7, &other_battle, &other, true, 75, 12, &duel_sample(), 30),
        ),
        ("c2s", "ArenaStatus", c2s::ARENA_STATUS, Vec::new()),
        ("c2s", "ArenaLeaveQueue", c2s::ARENA_LEAVE_QUEUE, Vec::new()),
        ("c2s", "ArenaSignup", c2s::ARENA_SIGNUP, Vec::new()),
        (
            "s2c",
            "ArenaStatus",
            s2c::ARENA_STATUS,
            arena_status_body(&game_core::arena::ranked::Status {
                in_queue: true,
                queued_secs: 14,
                bracket: Some(game_core::arena::ranked::Bracket::From101),
                points: 995,
                rank: 12,
                today: 1,
                daily: 3,
                week: 8,
                weekly: 15,
                open: 1_796_475_600_000,
                close: 1_796_478_300_000,
                open_now: true,
            }),
        ),
        (
            "s2c",
            "ArenaStatus(closed)",
            s2c::ARENA_STATUS,
            arena_status_body(&game_core::arena::ranked::Status {
                daily: 3,
                weekly: 15,
                open: 1_796_648_400_000,
                close: 1_796_651_100_000,
                ..Default::default()
            }),
        ),
        (
            "s2c",
            "ArenaMatchFound",
            s2c::ARENA_MATCH_FOUND,
            match_found_body(3, &other, 1274, 995),
        ),
        // ---- Kho đồ ----
        ("c2s", "Stash(deposit)", c2s::STASH, stash_client::deposit(5, 6, 1)),
        ("c2s", "Stash(withdraw)", c2s::STASH, stash_client::withdraw(29, 0, 999)),
        ("c2s", "Stash(sort)", c2s::STASH, stash_client::sort()),
        ("s2c", "Stash(open)", s2c::STASH, stash_body(&cat, true, &stored())),
        ("s2c", "Stash(empty)", s2c::STASH, stash_body(&cat, false, &[])),
        ("c2s", "PinLock(unlock)", c2s::PIN_LOCK, pin_client::op(1, &["2580"])),
        ("c2s", "PinLock(close)", c2s::PIN_LOCK, pin_client::op(2, &[])),
        ("c2s", "PinLock(set)", c2s::PIN_LOCK, pin_client::op(3, &["2580"])),
        (
            "c2s",
            "PinLock(change)",
            c2s::PIN_LOCK,
            pin_client::op(4, &["2580", "7391"]),
        ),
        ("c2s", "PinLock(remove)", c2s::PIN_LOCK, pin_client::op(5, &["2580"])),
        ("c2s", "PinLock(send code)", c2s::PIN_LOCK, pin_client::op(6, &[])),
        (
            "c2s",
            "PinLock(reset)",
            c2s::PIN_LOCK,
            pin_client::op(7, &["482913", "7391"]),
        ),
        ("c2s", "PinLock(auto)", c2s::PIN_LOCK, pin_client::auto("2580", 480)),
        (
            "s2c",
            "PinLock(unset)",
            s2c::PIN_LOCK,
            lock_body(&cat, None, (1_000, ""), None, ("", 0)),
        ),
        (
            "s2c",
            "PinLock(wrong)",
            s2c::PIN_LOCK,
            lock_body(
                &cat,
                Some(&pin_lock(0, 7, 901_000)),
                (1_000, "máy a"),
                Some((1, false, "Sai mã, còn 3 lần thử")),
                ("te•••@gmail.com", 42),
            ),
        ),
        (
            "s2c",
            "PinLock(refused)",
            s2c::PIN_LOCK,
            lock_body(
                &cat,
                Some(&pin_lock(0, 0, 0)),
                (1_000, "máy a"),
                Some((0, false, "")),
                ("te•••@gmail.com", 0),
            ),
        ),
        (
            "s2c",
            "PinLock(open)",
            s2c::PIN_LOCK,
            lock_body(
                &cat,
                Some(&pin_lock(28_801_000, 0, 0)),
                (1_000, "máy a"),
                Some((1, true, "Đã mở khoá đồ, 8 giờ nữa tự khoá lại")),
                ("te•••@gmail.com", 0),
            ),
        ),
        (
            "s2c",
            "PinLock(kept open)",
            s2c::PIN_LOCK,
            lock_body(
                &cat,
                Some(&PinLock {
                    auto_minutes: Some(0),
                    ..pin_lock(i64::MAX as u64, 0, 0)
                }),
                (1_000, "máy a"),
                Some((8, true, "Đã tắt tự động khoá đồ")),
                ("", 0),
            ),
        ),
        // ---- Kho đồ: hết ----
        // ---- Sự kiện Noel ----
        ("c2s", "Snow(info)", c2s::SNOW, snow_client::ask()),
        ("c2s", "Snow(craft)", c2s::SNOW, snow_client::craft(823, 12)),
        ("c2s", "Snow(free)", c2s::SNOW, snow_client::free()),
        ("c2s", "Snow(buy)", c2s::SNOW, snow_client::buy(4)),
        ("c2s", "Snow(build)", c2s::SNOW, snow_client::build(9)),
        ("c2s", "Snow(claim)", c2s::SNOW, snow_client::claim(1, 2)),
        ("c2s", "Snow(ranking)", c2s::SNOW, snow_client::ranking()),
        ("s2c", "SnowInfo", s2c::SNOW_INFO, snow_sample(1, 2)),
        (
            "s2c",
            "SnowInfo(cleanup)",
            s2c::SNOW_INFO,
            snow_sample(15 * 24, 0),
        ),
        ("s2c", "SnowInfo(off)", s2c::SNOW_INFO, snow_off_body()),
        (
            "s2c",
            "SnowLimits",
            s2c::SNOW_LIMITS,
            snow_limits_body(&[
                game_core::snow::CraftLimit {
                    item: 823,
                    crafted: 99,
                    max: 1000,
                },
                game_core::snow::CraftLimit {
                    item: 824,
                    crafted: 0,
                    max: 500,
                },
            ]),
        ),
        ("s2c", "SnowLimits(none)", s2c::SNOW_LIMITS, snow_limits_body(&[])),
        (
            "s2c",
            "SnowRanking",
            s2c::SNOW_RANKING,
            snow_ranking_body(
                &[
                    game_core::ranking::Row {
                        rank: 1,
                        id: 100_000_007,
                        name: "Tuyết".into(),
                        value: 30,
                        at: 1_798_000_000_000,
                    },
                    game_core::ranking::Row {
                        rank: 2,
                        id: 12,
                        name: "An".into(),
                        value: 30,
                        at: 1_798_000_500_000,
                    },
                ],
                &game_core::ranking::Mine {
                    rank: 2,
                    value: 30,
                    at: 1_798_000_500_000,
                },
            ),
        ),
        (
            "s2c",
            "SnowRanking(unranked)",
            s2c::SNOW_RANKING,
            snow_ranking_body(&[], &game_core::ranking::Mine::default()),
        ),
        // ---- Sự kiện Noel: hết ----
        // ---- 14: Sổ danh hiệu ----
        ("c2s", "Titles", c2s::TITLES, Vec::new()),
        (
            "c2s",
            "TitleWear",
            c2s::TITLE_WEAR,
            titles_client::title_wear(726),
        ),
        (
            "c2s",
            "TitleWear(off)",
            c2s::TITLE_WEAR,
            titles_client::title_wear(0),
        ),
        (
            "s2c",
            "Titles",
            s2c::TITLES,
            titles_body(&booked, 1_700_000_000_000),
        ),
        (
            "s2c",
            "Titles(empty)",
            s2c::TITLES,
            titles_body(&p, 1_700_000_000_000),
        ),
        // ---- 14: Sổ danh hiệu: hết ----
        (
            "s2c",
            "WatchMatch(ranked)",
            s2c::WATCH_MATCH,
            watch_upsert_body(&MatchRow {
                ranked: true,
                bracket: 4,
                no_skills: false,
                ..match_sample()
            }),
        ),
        ("c2s", "FriendList", c2s::FRIEND_LIST, Vec::new()),
        (
            "c2s",
            "FriendAdd",
            c2s::FRIEND_ADD,
            friends_client::friend_id(other.id),
        ),
        (
            "c2s",
            "FriendRemove",
            c2s::FRIEND_REMOVE,
            friends_client::friend_id(other.id),
        ),
        (
            "c2s",
            "Whisper",
            c2s::WHISPER,
            friends_client::whisper(other.id, CHAT_TEXT),
        ),
        (
            "s2c",
            "Friends",
            s2c::FRIENDS,
            friends_body(
                &[
                    Friend {
                        id: other.id,
                        name: CHAR_NAME.into(),
                        level: 12,
                    },
                    Friend {
                        id: 1002,
                        name: "Tiểu Long".into(),
                        level: 7,
                    },
                ],
                |id| id == other.id,
            ),
        ),
        (
            "s2c",
            "Friends(empty)",
            s2c::FRIENDS,
            friends_body(&[], |_| false),
        ),
        (
            "s2c",
            "Whisper",
            s2c::WHISPER,
            whisper_body(1002, "Tiểu Long", other.id, CHAR_NAME, CHAT_TEXT).to_vec(),
        ),
        (
            "c2s",
            "PlayerInfo",
            c2s::PLAYER_INFO,
            social_client::player_info(other.id),
        ),
        (
            "c2s",
            "PlayerInfo(ranking)",
            c2s::PLAYER_INFO,
            social_client::player_info_from(other.id, game_core::social::InfoFrom::Ranking),
        ),
        (
            "s2c",
            "PlayerInfo",
            s2c::PLAYER_INFO,
            player_info_body(&cat, &p, 1_700_000_000_000),
        ),
        (
            "s2c",
            "PlayerInfo(missing)",
            s2c::PLAYER_INFO,
            info_missing_body(other.id),
        ),
        (
            "c2s",
            "ChatBlock(list)",
            c2s::CHAT_BLOCK,
            social_client::block_list(),
        ),
        (
            "c2s",
            "ChatBlock",
            c2s::CHAT_BLOCK,
            social_client::block(other.id),
        ),
        (
            "c2s",
            "ChatBlock(unblock)",
            c2s::CHAT_BLOCK,
            social_client::unblock(other.id),
        ),
        (
            "s2c",
            "ChatBlocks",
            s2c::CHAT_BLOCKS,
            blocks_body(
                BlockOp::Block,
                true,
                "",
                &[Blocked {
                    id: other.id,
                    name: CHAR_NAME.into(),
                }],
            ),
        ),
        (
            "s2c",
            "ChatBlocks(refused)",
            s2c::CHAT_BLOCKS,
            blocks_body(BlockOp::Block, false, "Không thể chặn chính mình", &[]),
        ),
        (
            "c2s",
            "Report",
            c2s::REPORT,
            social_client::report(other.id, 2),
        ),
        ("s2c", "ReportResult", s2c::REPORT_RESULT, report_body(true, "")),
        (
            "s2c",
            "ReportResult(refused)",
            s2c::REPORT_RESULT,
            report_body(false, "Không tìm thấy nhân vật này"),
        ),
        ("c2s", "OpenItem", c2s::OPEN_ITEM, open_client::open_item(5)),
        ("c2s", "OpenFees", c2s::OPEN_FEES, Vec::new()),
        (
            "s2c",
            "OpenFees",
            s2c::OPEN_FEES,
            open_fees_body(&open_cat()),
        ),
        (
            "s2c",
            "OpenResult",
            s2c::OPEN_RESULT,
            open_result_body(&Opened {
                item: 10003,
                gift: 40,
                qty: 326,
                fee: 500,
                currency: Currency::Xu,
                plus: 0,
                element: 0,
                quality: 0,
                slot: 0,
                unlocked: 0, term: Default::default(), }),
        ),
        (
            "s2c",
            "OpenResult(item)",
            s2c::OPEN_RESULT,
            open_result_body(&Opened {
                item: 5,
                gift: 10002,
                qty: 1,
                fee: 5000,
                currency: Currency::Xu,
                plus: 0,
                element: 0,
                quality: 0,
                slot: 0,
                unlocked: 0, term: Default::default(), }),
        ),
        (
            "c2s",
            "OpenItem(many)",
            c2s::OPEN_ITEM,
            open_client::open_many(5, 30),
        ),
        (
            "s2c",
            "OpenBatch",
            s2c::OPEN_BATCH,
            open_batch_body(&open_batch_sample()),
        ),
        (
            "s2c",
            "OpenChoosers",
            s2c::OPEN_CHOOSERS,
            open_choosers_body(&open_cat()),
        ),
        (
            "c2s",
            "OpenChoose",
            c2s::OPEN_CHOOSE,
            open_client::choose(5, 837, 1),
        ),
        (
            "s2c",
            "OpenPickers",
            s2c::OPEN_PICKERS,
            open_pickers_body(&open_cat()),
        ),
        (
            "c2s",
            "OpenPick",
            c2s::OPEN_PICK,
            open_client::pick(5, 915, 424),
        ),
        (
            "c2s",
            "OpenShop",
            c2s::OPEN_SHOP,
            smith_client::open_shop(4),
        ),
        ("c2s", "Buy", c2s::BUY, smith_client::buy(4, 65535, 2, 3)),
        ("c2s", "Sell", c2s::SELL, character_client::sell(4, 1, 2)),
        (
            "s2c",
            "Shop",
            s2c::SHOP,
            shop_body(&cat, 4, &Default::default(), Date::from_days(0)),
        ),
        weekly_shop_vector(&cat),
    ];
    v.extend(mail_market_vectors(&cat));
    v.extend(battle_vectors(&cat));
    v.extend(craft_vectors(&cat));
    v.extend(welfare_vectors(&cat));
    v.extend(ranking_vectors());
    v.extend(boss_vectors());
    v.extend(clan_vectors());
    v.extend(clan_info_vectors());
    v.extend(clan_siege_vectors(&cat));
    v.extend(remember_vectors());
    v
}

/// Ghi nhớ máy (giao thức 19, docs/rules/remember.md): đăng nhập bằng mã, xin mã, bỏ ghi nhớ, và mã server trả (có, không).
fn remember_vectors() -> Vec<(&'static str, &'static str, u16, Vec<u8>)> {
    const TOKEN: &str = "000102030405060708090a0b0c0d0e0f101112131415161718191a1b1c1d1e1f";
    const DEVICE: &str = "0123456789abcdef0123456789abcdef";
    vec![
        (
            "c2s",
            "LoginToken",
            c2s::LOGIN_TOKEN,
            auth::login_token(USER, TOKEN),
        ),
        (
            "c2s",
            "RememberDevice",
            c2s::REMEMBER_DEVICE,
            auth::remember_device(DEVICE),
        ),
        (
            "c2s",
            "ForgetDevice",
            c2s::FORGET_DEVICE,
            auth::forget_device(USER, TOKEN),
        ),
        ("s2c", "LoginToken", s2c::LOGIN_TOKEN, token_body(TOKEN)),
        ("s2c", "LoginToken(none)", s2c::LOGIN_TOKEN, token_body("")),
        // Thông báo ở màn Đăng nhập (docs/rules/login-notice.md#gói).
        (
            "s2c",
            "LoginNotice",
            s2c::LOGIN_NOTICE,
            login_notice_body("OPEN TEST", "Mở cửa 8h\nngày 27"),
        ),
        (
            "s2c",
            "LoginNotice(no title)",
            s2c::LOGIN_NOTICE,
            login_notice_body("", "Bảo trì"),
        ),
        // Thập Nhị Ải (docs/rules/trials.md).
        (
            "c2s",
            "Trials(pick)",
            c2s::TRIALS,
            super::trials::client::op(4, 2, 255),
        ),
        (
            "c2s",
            "Trials(continue)",
            c2s::TRIALS,
            super::trials::client::resume(15),
        ),
        (
            "s2c",
            "TrialInfo(none)",
            s2c::TRIAL_INFO,
            super::trials::info_body(&trial_cat(), None, 100, true, TRIAL_NOW),
        ),
        (
            "s2c",
            "TrialInfo(cards)",
            s2c::TRIAL_INFO,
            super::trials::info_body(&trial_cat(), Some(&trial_run()), 100, false, TRIAL_NOW),
        ),
        (
            "s2c",
            "TrialInfo(fallen)",
            s2c::TRIAL_INFO,
            super::trials::info_body(&trial_cat(), Some(&trial_fallen()), 100, true, TRIAL_NOW),
        ),
        (
            "s2c",
            "TrialCharge(charging)",
            s2c::TRIAL_CHARGE,
            trial_charge(false),
        ),
        (
            "s2c",
            "TrialCharge(countered)",
            s2c::TRIAL_CHARGE,
            trial_charge(true),
        ),
        // App nguy hiểm (docs/rules/package-guard.md#gói).
        (
            "s2c",
            "PackageCheck",
            s2c::PACKAGE_CHECK,
            super::package_guard::check_body(&package_check_sample()),
        ),
        (
            "c2s",
            "PackageReport",
            c2s::PACKAGE_REPORT,
            super::package_guard::client::package_report(&["com.lbe.parallel.intl"]),
        ),
        (
            "c2s",
            "PackageReport(none)",
            c2s::PACKAGE_REPORT,
            super::package_guard::client::package_report(&[]),
        ),
    ]
}

/// Hai ải mẫu, ải sau đổi loại viên giữa chừng; số cố định để byte không theo cân bằng trong world.toml.
fn trial_rules() -> game_core::trials::TrialRules {
    use game_core::boss::PrizePick;
    use game_core::trials::{BlowDef, GateDef, Gem, GiftBand, GiftRow, Swap, TrialRules, Trick};
    let gift = |gate, picks| GiftRow { gate, picks };
    let pick = |item, max, weight, locked| PrizePick {
        item,
        min: 1,
        max,
        weight,
        locked,
        lock_rate: None,
    };
    let gate = |name: &str, sprite, level, turns, swap, more| GateDef {
        name: name.into(),
        sprite,
        level,
        plus: 16,
        element: 1,
        hp: 9000,
        attack: 500,
        defense: 60,
        accuracy: 100,
        evasion: 50,
        crit: 0,
        enraged: false,
        peach: None,
        blow: BlowDef {
            name: "Loạn Tiễn".into(),
            skill: 1004,
            percent: 55,
            guard: Gem::Peach,
            counter: Gem::Star,
            swap,
            trick: Trick::Ward,
            trick_value: 40,
        },
        more,
        fury: 30,
        continues: 2,
        continue_kim: 300,
        charge_turns: turns,
        rest_turns: None,
        guard_need: None,
        counter_need: None,
    };
    let swap = Swap {
        left: 2,
        guard: Gem::Heart,
        counter: Gem::Drop,
    };
    let second = BlowDef {
        name: "Biến Trận".into(),
        skill: 4003,
        percent: 60,
        guard: Gem::YinYang,
        counter: Gem::Gold,
        swap: None,
        trick: Trick::Crush,
        trick_value: 0,
    };
    TrialRules {
        enabled: true,
        npc: 111,
        camps: vec![1],
        gates: vec![
            gate("Kiều Công Hãn", 101_060, 51, None, None, Vec::new()),
            gate("Lữ Đường", 101_070, 90, Some(3), Some(swap), vec![second]),
        ],
        gifts: vec![GiftBand {
            from: 30,
            to: 150,
            rows: vec![
                gift(1, vec![pick(414, 1, 1, true)]),
                gift(2, vec![pick(415, 1, 3, true), pick(5, 3, 1, false)]),
            ],
        }],
        ..Default::default()
    }
}

/// 23:00 giờ Việt Nam: còn 3600 giây tới 0:00.
const TRIAL_NOW: u64 = (24 + 16) * 3_600_000;

fn trial_cat() -> Catalog {
    Catalog {
        trials: trial_rules(),
        ..Catalog::builtin()
    }
}

fn trial_run() -> game_core::trials::Run {
    use game_core::trials::{Card, Held, Phase, Run};
    let held = |card, level| Held { card, level };
    Run {
        hp: 640,
        cleared: 1,
        hand: vec![held(Card::FireAttack, 1), held(Card::Riposte, 3)],
        offer: vec![
            held(Card::FireAttack, 2),
            held(Card::Vigor, 1),
            held(Card::LastStand, 1),
        ],
        spin: Some(game_core::trials::Spin {
            card: Card::Riposte,
            level: 3,
            hit: true,
        }),
        phase: Phase::Cards,
        gifts: vec![game_core::trials::Got {
            gate: 1,
            item: game_core::items::RewardItem::locked(414, 1),
        }],
        ..Run::new(100, game_core::common::Date::from_days(0), 0)
    }
}

/// Vừa thua ải 2, đã đánh tiếp một lần, sứ quân còn một nửa máu.
fn trial_fallen() -> game_core::trials::Run {
    let rules = trial_rules();
    let full = rules.mob(1, false).unwrap().hp;
    game_core::trials::Run {
        hp: 0,
        offer: Vec::new(),
        spin: None,
        phase: game_core::trials::Phase::Fallen,
        mob_hp: Some(full / 2),
        continues: 1,
        ..trial_run()
    }
}

fn trial_charge(countered: bool) -> Vec<u8> {
    let r = trial_rules();
    let mut t = game_core::trials::Trial::new(&r, 1, &trial_run().hand, 100_000);
    t.tally(&game_core::match3::Outcome {
        cleared: [0, 0, 0, 4, 0, if countered { 9 } else { 2 }, 0],
        ..Default::default()
    });
    super::trials::charge_body(&mut t)
}

/// PackageCheck mẫu: một nhóm không cho vào (hai gói, lời hai dòng), một nhóm cho vào.
pub(super) fn package_check_sample() -> Vec<game_core::package_guard::CheckGroup> {
    use game_core::package_guard::CheckGroup;
    vec![
        CheckGroup {
            message: "Gỡ app hack\nrồi vào lại".into(),
            allow: false,
            packages: vec!["catch_.me_.if_.you_.can_".into(), "com.cih.game_cih".into()],
        },
        CheckGroup {
            message: "Không nên dùng app nhân bản".into(),
            allow: true,
            packages: vec!["com.lbe.parallel.intl".into()],
        },
    ]
}

// ---- 12 châu (giao thức 13) ----

/// 12 châu (giao thức 13, docs/rules/clan.md#12-châu): lệnh 30, 31 và bảng (loại 31) đang Khởi binh, đủ dòng có chủ, chưa
/// có chủ, đang khởi binh.
/// ClanWarState: đang Tàn Sát ở khu 3, chuỗi 5, đang được bảo vệ.
fn clan_war_state_sample() -> super::clan_war::StateView {
    super::clan_war::StateView {
        phase: 3,
        phase_end: 1_797_170_400_000,
        open_at: 1_797_166_500_000,
        start_at: 1_797_166_800_000,
        switch_at: 1_797_168_600_000,
        end_at: 1_797_170_400_000,
        inside: true,
        zone: Some(3),
        points: 62,
        streak: 5,
        damage: 1_234_567,
        wins: 6,
        losses: 1,
        protect_until: 1_797_169_000_000,
        clan: 7,
        clan_points: 140,
        clan_damage: 9_876_543,
        boss_rank: 2,
        pk_rank: 1,
        now: 1_797_168_900_000,
    }
}

/// ClanWarBoard: buổi đang chạy (hai dòng mỗi bảng, sứ quân mình hạng 2 bảng boss) hay chưa có gì (hai bảng rỗng).
fn clan_war_board_vector(rows: bool) -> (&'static str, &'static str, u16, Vec<u8>) {
    use super::clan_war::{board_body, BoardView};
    use game_core::clan::war::BoardRow;
    let row = |rank: u16, clan: u32, name: &str, value: u64| BoardRow {
        rank,
        clan,
        name: name.into(),
        flag: 2,
        value,
        at: 1_797_168_000_000,
    };
    if !rows {
        let empty = BoardView { rows: &[], mine: 0 };
        return (
            "s2c",
            "ClanWarBoard(empty)",
            s2c::CLAN_WAR_BOARD,
            board_body(false, 0, &empty, &empty),
        );
    }
    let boss = [
        row(1, 4, "Long Hổ", 9_999_999),
        row(2, 7, "Thanh Phong", 9_876_543),
    ];
    let pk = [row(1, 7, "Thanh Phong", 140), row(2, 4, "Long Hổ", 96)];
    (
        "s2c",
        "ClanWarBoard",
        s2c::CLAN_WAR_BOARD,
        board_body(
            true,
            0,
            &BoardView {
                rows: &boss,
                mine: 7,
            },
            &BoardView { rows: &pk, mine: 7 },
        ),
    )
}

fn clan_siege_vectors(cat: &Catalog) -> Vec<(&'static str, &'static str, u16, Vec<u8>)> {
    use super::clan::board_body;
    use super::clan::client as cc;
    use game_core::clan::{ChauDef, SiegeBoard, SiegeBoardRow, SiegePhase};
    let mut cat = cat.clone();
    let gift = cat.items.first().map_or(0, |i| i.id);
    let r = &mut cat.clan_siege;
    r.leader_reward = vec![(gift, 1).into()];
    r.chaus = vec![ChauDef {
        id: 4,
        name: "Bạch Nham".into(),
        map: 8,
        npc: 134,
        level: 50,
        xu_percent: 0,
        stone_percent: 25,
        raid_turns: 0,
        warlord_turns: 0,
    }];
    let row = |id: u8, name: &str, level: u16, map: u16| SiegeBoardRow {
        id,
        name: name.into(),
        level,
        map,
        holder: 0,
        holder_name: String::new(),
        holder_flag: 0,
        declared: 0,
        best: 0,
        xu_percent: 0,
        stone_percent: 0,
        raid_turns: 0,
        warlord_turns: 0,
    };
    let board = SiegeBoard {
        phase: SiegePhase::Declare,
        start_at: 1_700_000_000_000,
        end_at: 1_700_007_200_000,
        rows: vec![
            SiegeBoardRow {
                xu_percent: 4,
                ..row(1, "Hồng Giang", 20, 4)
            },
            SiegeBoardRow {
                holder: 7,
                holder_name: "Hắc Long".into(),
                holder_flag: 3,
                declared: 2,
                best: 0,
                stone_percent: 25,
                ..row(4, "Bạch Nham", 50, 8)
            },
            SiegeBoardRow {
                declared: 1,
                raid_turns: 1,
                warlord_turns: 1,
                ..row(11, "Lam Lĩnh", 120, 9)
            },
        ],
        mine: 4,
        clan_points: 12,
        my_points: 5,
        in_clan: true,
        leader: true,
    };
    vec![
        (
            "c2s",
            "Clan(siege board)",
            c2s::CLAN,
            cc::cmd(cc::SIEGE_BOARD),
        ),
        (
            "c2s",
            "Clan(siege declare)",
            c2s::CLAN,
            cc::siege_declare(4),
        ),
        ("c2s", "Clan(siege cancel)", c2s::CLAN, cc::siege_declare(0)),
        (
            "s2c",
            "Clan(siege board)",
            s2c::CLAN,
            board_body(&board, &cat),
        ),
        (
            "s2c",
            "Clan(siege board empty)",
            s2c::CLAN,
            board_body(
                &SiegeBoard {
                    phase: SiegePhase::Running,
                    start_at: 0,
                    end_at: 0,
                    rows: Vec::new(),
                    mine: 0,
                    clan_points: 0,
                    my_points: 0,
                    in_clan: false,
                    leader: false,
                },
                &cat,
            ),
        ),
    ]
}

/// `[clan_camp]` mẫu của vector: hai Binh pháp (chữ của game gốc, DT4), Doanh Trại M26, ải M27, M28.
/// Cửa hàng trả bằng vật phẩm, có giới hạn tuần (như Cửa hàng Lôi Đài): ô 1000000003 đã mua 1 trong tuần.
fn weekly_shop_vector(cat: &Catalog) -> (&'static str, &'static str, u16, Vec<u8>) {
    use game_core::model::ShopWeek;
    use game_core::shops::{ShopDef, ShopRowDef};
    let mut cat = cat.clone();
    let row = |slot, item, price, week| ShopRowDef {
        slot,
        item,
        price,
        currency: None,
        week,
        lock_rate: None,
    };
    cat.shops.push(ShopDef {
        id: 14,
        npc: 4,
        name: "Cửa hàng Lôi Đài".into(),
        currency: 0,
        pay_item: 4,
        sort_price: false,
        rows: vec![row(1_000_000_003, 3, 3, 3), row(1_000_000_008, 5, 36, 1)],
    });
    let today = Date::from_days(20_000);
    let week = ShopWeek {
        week: Some(game_core::shops::week_of(today)),
        bought: vec![(14, 1_000_000_003, 1)],
    };
    (
        "s2c",
        "ShopWeekly",
        s2c::SHOP,
        shop_body(&cat, 4, &week, today),
    )
}

fn clan_camp_sample() -> game_core::clan::CampRules {
    use game_core::clan::{CampRules, TacticDef, TacticEffect};
    CampRules {
        map: 26,
        fixed_maps: vec![27, 28],
        tactics: vec![
            TacticDef {
                id: 1,
                name: "Luyện binh".into(),
                desc: "Tăng EXP nhận được khi đánh quái cho mọi thành viên.".into(),
                clan_level: 2,
                costs: vec![50_000, 100_000],
                effects: vec!["+2% EXP đánh quái".into(), "+4% EXP đánh quái".into()],
                effect: TacticEffect::MobExp,
                bonus: vec![2, 4],
                warlord_turns: Vec::new(),
            },
            TacticDef {
                id: 7,
                name: "Uy danh".into(),
                desc: String::new(),
                clan_level: 10,
                costs: vec![500_000],
                effects: vec!["Chưa có tác dụng, phần hình sắp có".into()],
                effect: TacticEffect::None,
                bonus: Vec::new(),
                warlord_turns: Vec::new(),
            },
        ],
        ..CampRules::default()
    }
}

/// Sứ quân mẫu của vector (tên giữ chỗ, không phải người chơi thật).
fn clan_sample() -> game_core::clan::Clan {
    use game_core::clan::{Admission, Application, Clan, ClanLog, LogLine, Member, Role};
    let member = |id: i64, name: &str, role: Role, week: u32| Member {
        id,
        name: name.into(),
        level: 121,
        role,
        joined_at: 1_795_000_000_000,
        merit_week: week,
        merit_total: week as u64 * 3,
        donated_week: 20,
        prestige_week: 12,
        wins_week: 40,
        activity_week: 26,
        merit_spent: 0,
        bought_week: Default::default(),
        raid_week: 0,
        war_week: 0,
    };
    Clan {
        id: 7,
        name: "Hắc Long".into(),
        flag: 3,
        level: 5,
        level_at: 1_795_400_000_000,
        prestige: 29_812,
        fund: 412_000,
        notice: "Tối nay 21h đánh Bạch Hổ".into(),
        admission: Admission::Review,
        min_level: 50,
        created_at: 1_794_000_000_000,
        disband_at: 0,
        unpaid_weeks: 0,
        week: 2_970,
        wins_week: 120,
        goal_done: false,
        activity_week: 830,
        activity_done: false,
        members: vec![
            member(1001, CHAR_NAME, Role::Leader, 176),
            member(1002, "Hà", Role::Elite, 31),
        ],
        applications: vec![Application {
            id: 1003,
            name: "Lan".into(),
            level: 88,
            at: 1_795_440_000_000,
        }],
        logs: vec![LogLine {
            at: 1_795_440_780_000,
            line: ClanLog::Donated {
                name: "Hà".into(),
                xu: 10_000,
            },
        }],
        chat: Vec::new(),
        tactics: [(1, 1), (2, 2)].into_iter().collect(),
        raid: Default::default(),
        siege: Default::default(),
    }
}

/// Sứ quân (giao thức 9, docs/rules/clan.md): các lệnh c2s 250 client dùng nhiều, mọi loại của s2c 250, ClanTags, chat kênh 3.
fn clan_vectors() -> Vec<(&'static str, &'static str, u16, Vec<u8>)> {
    use super::clan::client as cc;
    use super::clan::*;
    use game_core::clan::{
        Admission, ListPage, ListRow, RaidKind, RaidStatus, RaidTurns, Role, Tag,
    };
    let c = clan_sample();
    let online = |id: i64| id == 1001;
    let camp = clan_camp_sample();
    let core = game_core::clan::ClanCore::default();
    // Lượt DP1 sau trận 1 của người xem: ải 1 còn 19 / 20, hết lúc 03:41:23 UTC, đã đánh 1 / 12 [Đo gói].
    let raid = RaidStatus {
        kind: RaidKind::Bandits,
        stage: 1,
        left: 19,
        total: 20,
        ends_at: 1_796_614_883_110,
        fought: 1,
        max: 12,
        stages: 3,
        starter: CHAR_NAME.into(),
    };
    let tactic_rows = [
        game_core::clan::TacticRow {
            id: 1,
            level: 1,
            max: 2,
            need: 2,
            cost: 100_000,
            active: true,
        },
        game_core::clan::TacticRow {
            id: 7,
            level: 0,
            max: 1,
            need: 10,
            cost: 500_000,
            active: false,
        },
    ];
    let supplies = game_core::clan::Supplies {
        merit: 216,
        rows: vec![
            game_core::clan::SupplyRow {
                row: 1,
                item: 10_003,
                price: 7,
                bought: 2,
                week: 7,
                need: 1,
                open: true,
            },
            game_core::clan::SupplyRow {
                row: 6,
                item: 6,
                price: 230,
                bought: 0,
                week: 1,
                need: 8,
                open: false,
            },
        ],
    };
    vec![
        ("c2s", "Clan(mine)", c2s::CLAN, cc::cmd(cc::MINE)),
        ("c2s", "Clan(list)", c2s::CLAN, cc::list("long", 2)),
        ("c2s", "Clan(create)", c2s::CLAN, cc::create("Hắc Long", 3)),
        ("c2s", "Clan(apply)", c2s::CLAN, cc::with_clan(cc::APPLY, 7)),
        (
            "c2s",
            "Clan(approve)",
            c2s::CLAN,
            cc::with_character(cc::APPROVE, 1003),
        ),
        ("c2s", "Clan(set role)", c2s::CLAN, cc::set_role(1002, 2)),
        (
            "c2s",
            "Clan(disband)",
            c2s::CLAN,
            cc::with_text(cc::DISBAND, "Hắc Long"),
        ),
        ("c2s", "Clan(admission)", c2s::CLAN, cc::admission(1, 50)),
        ("c2s", "Clan(donate)", c2s::CLAN, cc::donate(10_000)),
        ("c2s", "Clan(invite answer)", c2s::CLAN, cc::answer(7, true)),
        (
            "c2s",
            "Chat(clan)",
            c2s::CHAT,
            players_client::chat(3, "Tối nay đánh boss"),
        ),
        (
            "s2c",
            "Clan(mine none)",
            s2c::CLAN,
            mine_none_body(1_795_500_000_000, &[7, 9]),
        ),
        ("s2c", "Clan(mine)", s2c::CLAN, mine_body(&core, &c, 1001)),
        (
            "s2c",
            "Clan(list)",
            s2c::CLAN,
            list_body(&ListPage {
                page: 1,
                pages: 3,
                rows: vec![ListRow {
                    id: 7,
                    name: c.name.clone(),
                    flag: 3,
                    level: 5,
                    members: 2,
                    capacity: 40,
                    admission: Admission::Review,
                    min_level: 50,
                    leader: CHAR_NAME.into(),
                    applied: true,
                }],
            }),
        ),
        (
            "s2c",
            "Clan(applications)",
            s2c::CLAN,
            applications_body(&c),
        ),
        ("s2c", "Clan(members)", s2c::CLAN, members_body(&c, online)),
        ("s2c", "Clan(logs)", s2c::CLAN, logs_body(&c)),
        (
            "s2c",
            "Clan(activity)",
            s2c::CLAN,
            activity_body(
                &[(1, 120, 500, 40), (2, 830, 1_000, 26), (3, 0, 1, 0)],
                RaidTurns {
                    left: 1,
                    total: 2,
                    warlord_left: 1,
                    warlord_total: 1,
                },
                Some(&raid),
            ),
        ),
        (
            "s2c",
            "Clan(activity no raid)",
            s2c::CLAN,
            activity_body(
                &[(1, 120, 500, 40), (2, 830, 1_000, 26), (3, 0, 1, 0)],
                RaidTurns {
                    left: 2,
                    total: 2,
                    warlord_left: 0,
                    warlord_total: 0,
                },
                None,
            ),
        ),
        ("s2c", "Clan(raid)", s2c::CLAN, raid_body(Some(&raid))),
        ("s2c", "Clan(raid none)", s2c::CLAN, raid_body(None)),
        (
            "c2s",
            "Clan(raid enter)",
            c2s::CLAN,
            cc::cmd(cc::RAID_ENTER),
        ),
        (
            "s2c",
            "Clan(config)",
            s2c::CLAN,
            config_body(&core, &camp, 0),
        ),
        ("c2s", "Clan(tactics)", c2s::CLAN, cc::cmd(cc::TACTICS)),
        ("c2s", "Clan(research)", c2s::CLAN, cc::research(2)),
        ("c2s", "Clan(supplies)", c2s::CLAN, cc::cmd(cc::SUPPLIES)),
        ("c2s", "Clan(buy)", c2s::CLAN, cc::buy(4, 1)),
        (
            "s2c",
            "Clan(tactics)",
            s2c::CLAN,
            tactics_body(26, &tactic_rows, &camp),
        ),
        (
            "s2c",
            "Clan(research)",
            s2c::CLAN,
            tactics_body(27, &tactic_rows, &camp),
        ),
        (
            "s2c",
            "Clan(supplies)",
            s2c::CLAN,
            supplies_body(28, &supplies, &camp),
        ),
        (
            "s2c",
            "Clan(open logistics)",
            s2c::CLAN,
            open_logistics_body(1),
        ),
        (
            "s2c",
            "Clan(invite)",
            s2c::CLAN,
            invite_body(&core, &c, CHAR_NAME, 60),
        ),
        (
            "s2c",
            "ClanTags",
            s2c::CLAN_TAGS,
            tags_body(&[
                (
                    1001,
                    Some(Tag {
                        clan: 7,
                        name: c.name.clone(),
                        flag: 3,
                        role: Role::Leader,
                        renown: true,
                    }),
                ),
                (1002, None),
            ]),
        ),
    ]
}

/// Sứ quân đợt 2b (giao thức 10): lệnh 2 và Detail, ClanChat có dòng người chơi và dòng hệ thống.
fn clan_info_vectors() -> Vec<(&'static str, &'static str, u16, Vec<u8>)> {
    use super::clan_info::client as ci;
    use super::clan_info::*;
    use game_core::clan::{Admission, ChatLine, ChatText, ClanSay, Detail, Role};
    let c = clan_sample();
    let detail = |applied: bool, rank: u16| Detail {
        id: c.id,
        name: c.name.clone(),
        flag: c.flag,
        level: c.level,
        prestige: c.prestige,
        members: 2,
        capacity: 40,
        admission: Admission::Review,
        min_level: 50,
        leader: CHAR_NAME.into(),
        notice: c.notice.clone(),
        applied,
        rank,
    };
    let lines = vec![
        ChatLine {
            at: 1_795_440_700_000,
            from: 1002,
            name: "Hà".into(),
            role: Role::Elite,
            text: ChatText::Said("Tối nay đánh boss".into()),
        },
        ChatLine {
            at: 1_795_440_780_000,
            from: 0,
            name: String::new(),
            role: Role::Soldier,
            text: ChatText::System(ClanSay::Donated {
                name: "Hà".into(),
                xu: 10_000,
            }),
        },
    ];
    vec![
        ("c2s", "Clan(detail)", c2s::CLAN, ci::detail(7)),
        (
            "s2c",
            "Clan(detail)",
            s2c::CLAN,
            detail_body(&detail(true, 3)),
        ),
        (
            "s2c",
            "Clan(detail, ngoài top)",
            s2c::CLAN,
            detail_body(&detail(false, 0)),
        ),
        (
            "s2c",
            "ClanChat",
            s2c::CLAN_CHAT,
            chat_history_body(true, &lines),
        ),
        (
            "s2c",
            "ClanChat(rỗng)",
            s2c::CLAN_CHAT,
            chat_history_body(true, &[]),
        ),
    ]
}

/// Phúc lợi (bước 6, docs/rules/welfare.md): bảng nhỏ dựng tay trên bộ mẫu (bộ mẫu không có `[welfare]`), kết quả điểm danh và
/// nhận, chấm đỏ.
/// Bảng xếp hạng 130–131: danh sách tab, một tab có hai dòng và hạng của mình ngoài top, một tab mình chưa có tên (hạng 0).
fn ranking_vectors() -> Vec<(&'static str, &'static str, u16, Vec<u8>)> {
    use game_core::ranking::{Mine, Row};
    let rows = [
        Row {
            rank: 1,
            id: 1001,
            name: CHAR_NAME.into(),
            value: 121,
            at: 1_795_440_780_000,
        },
        Row {
            rank: 2,
            id: 1002,
            name: "Hà".into(),
            value: 121,
            at: 1_795_440_790_000,
        },
    ];
    vec![
        ("c2s", "RankingOpen", c2s::RANKING_OPEN, Vec::new()),
        (
            "c2s",
            "RankingTab",
            c2s::RANKING_TAB,
            ranking_client::ranking_tab(game_core::ranking::PLUS),
        ),
        // Mẫu là 7 tab của game gốc: dạng gói không đổi khi server thêm tab Danh vọng (mã 11) vào danh sách, nên vector
        // (và test C# đọc nó) giữ nguyên từng byte.
        (
            "s2c",
            "RankingTabs",
            s2c::RANKING_TABS,
            ranking_tabs_of(&game_core::ranking::TABS[..7]),
        ),
        (
            "s2c",
            "RankingList",
            s2c::RANKING_LIST,
            ranking_list_body(
                game_core::ranking::MASTERS,
                &rows,
                &Mine {
                    rank: 1094,
                    value: 4,
                    at: 1_795_000_000_000,
                },
            ),
        ),
        (
            "s2c",
            "RankingList(unranked)",
            s2c::RANKING_LIST,
            ranking_list_body(game_core::ranking::PLUS, &[], &Mine::default()),
        ),
        (
            "c2s",
            "RankingTab(arena)",
            c2s::RANKING_TAB,
            ranking_client::ranking_tab(9),
        ),
        // Đúng gói server gửi cho BXH chung từ 09/12: 8 tab, tab cuối là Danh vọng (mã 11).
        (
            "s2c",
            "RankingTabs(fame)",
            s2c::RANKING_TABS,
            ranking_tabs_body(),
        ),
        (
            "s2c",
            "RankingTabs(arena)",
            s2c::RANKING_TABS,
            arena_tabs_body(),
        ),
        (
            "s2c",
            "RankingList(arena)",
            s2c::RANKING_LIST,
            ranking_list_body(
                9,
                &rows,
                &Mine {
                    rank: 15,
                    value: 983,
                    at: 1_795_440_790_000,
                },
            ),
        ),
    ]
}

fn boss_vectors() -> Vec<(&'static str, &'static str, u16, Vec<u8>)> {
    use game_core::boss::{Board, End, Killer, Mine, Record, Row, Snapshot, TierBoard};
    let tier =
        |tier: u8, min_level: u16, max_level: u16, threshold: u64, rows: Vec<Row>| TierBoard {
            tier,
            min_level,
            max_level,
            threshold,
            count: rows.len() as u32,
            rows,
        };
    let row = |rank: u32, id: i64, name: &str, level: u16, damage: u64| Row {
        rank,
        id,
        name: name.into(),
        level,
        damage,
    };
    let open = Board {
        spawn: 6,
        state: 0,
        session: 3,
        started: 1_795_440_780_000,
        next_open: 0,
        hp: 4_050_000,
        max_hp: 5_400_000,
        killer: None,
        tiers: vec![
            tier(1, 30, 50, 3_000, vec![]),
            tier(
                2,
                51,
                100,
                12_000,
                vec![
                    row(1, 1001, CHAR_NAME, 68, 15_261),
                    row(2, 1002, "Hà", 70, 9_800),
                ],
            ),
            tier(3, 101, 150, 30_000, vec![]),
            tier(4, 151, 0, 30_000, vec![]),
        ],
        me: Some(Mine {
            tier: 2,
            rank: 1,
            damage: 15_261,
            reached: true,
        }),
    };
    let killed = Board {
        state: 1,
        hp: 0,
        next_open: 1_795_527_180_000,
        killer: Some(Killer {
            id: 1002,
            name: "Hà".into(),
            tier: 2,
            damage: 9_800,
        }),
        me: None,
        ..open.clone()
    };
    let none = Board {
        spawn: 6,
        state: 3,
        session: 0,
        started: 0,
        next_open: 1_795_440_780_000,
        hp: 5_400_000,
        max_hp: 5_400_000,
        killer: None,
        tiers: vec![tier(1, 30, 0, 3_000, vec![])],
        me: None,
    };
    // Lịch sử: phiên bị tiêu diệt (người xem 1002 là người kết liễu, hạng 2 bậc 2) và phiên tẩu thoát không ai đánh.
    let killed_rec = Record {
        id: 42,
        spawn: 6,
        session: 3,
        started: 1_795_440_780_000,
        ended: 1_795_441_500_000,
        end: End::Killed,
        hp: 0,
        max_hp: 5_400_000,
        participants: 5,
        killer: killed.killer.clone(),
        tiers: open.tiers.clone(),
    };
    let escaped_rec = Record {
        id: 41,
        session: 2,
        started: 1_795_354_380_000,
        ended: 1_795_357_980_000,
        end: End::Escaped,
        hp: 5_400_000,
        participants: 0,
        killer: None,
        tiers: vec![
            tier(1, 30, 50, 3_000, vec![]),
            tier(4, 151, 0, 30_000, vec![]),
        ],
        ..killed_rec.clone()
    };
    let hp = Snapshot {
        session: 3,
        hp: 4_050_000,
        max_hp: 5_400_000,
        fighting: 4,
        players: 26,
    };
    vec![
        (
            "c2s",
            "BossBoard",
            c2s::BOSS_BOARD,
            boss_client::ask_board(6),
        ),
        (
            "c2s",
            "BossBoard(any)",
            c2s::BOSS_BOARD,
            boss_client::ask_board(0),
        ),
        ("s2c", "BossHp", s2c::BOSS_HP, boss_hp_body(6, &hp)),
        ("s2c", "BossBoard", s2c::BOSS_BOARD, boss_board_body(&open)),
        (
            "s2c",
            "BossBoard(killed)",
            s2c::BOSS_BOARD,
            boss_board_body(&killed),
        ),
        (
            "s2c",
            "BossBoard(none)",
            s2c::BOSS_BOARD,
            boss_board_body(&none),
        ),
        (
            "c2s",
            "BossHistory",
            c2s::BOSS_HISTORY,
            boss_client::ask_history(6, 2),
        ),
        (
            "c2s",
            "BossSession",
            c2s::BOSS_SESSION,
            boss_client::ask_session(42),
        ),
        (
            "s2c",
            "BossHistory",
            s2c::BOSS_HISTORY,
            boss_history_body(6, 1, 3, 41, &[killed_rec.summary(), escaped_rec.summary()]),
        ),
        (
            "s2c",
            "BossHistory(empty)",
            s2c::BOSS_HISTORY,
            boss_history_body(6, 1, 0, 0, &[]),
        ),
        (
            "s2c",
            "BossSession",
            s2c::BOSS_SESSION,
            boss_session_body(42, killed_rec.ended, &killed_rec.board(1002)),
        ),
        (
            "s2c",
            "BossSession(escaped)",
            s2c::BOSS_SESSION,
            boss_session_body(41, escaped_rec.ended, &escaped_rec.board(7)),
        ),
    ]
}

fn welfare_vectors(cat: &Catalog) -> Vec<(&'static str, &'static str, u16, Vec<u8>)> {
    use super::welfare::client as welfare_client;
    use super::welfare::{dots_body, info_body, result_body};
    use game_core::welfare::{self as wf, Done, Gift, Part, Row, View};
    let gift = |xu: u64, items: Vec<(u32, u16)>| Gift {
        xu,
        items: items.into_iter().map(Into::into).collect(),
    };
    let row = |id: u32, need: u32, status: u8, g: Gift| Row {
        id,
        need,
        status,
        gift: g,
    };
    let view = View {
        month: "2026-11".into(),
        checked_today: true,
        day: 20,
        month_days: 30,
        days: 0x0008_0000,
        reset_at: 1_795_194_000_000,
        gifts: vec![gift(1500, vec![]), gift(0, vec![(1, 5)])],
        parts: vec![
            Part {
                part: wf::MONTH,
                name: wf::PartName::Month,
                period: "2026-11".into(),
                progress: 1,
                rows: vec![row(299, 7, wf::NOT_YET, gift(0, vec![(2, 1)]))],
            },
            Part {
                part: wf::LEVEL,
                name: wf::PartName::Level,
                period: "-".into(),
                progress: 12,
                rows: vec![
                    row(303, 10, wf::CLAIMED, gift(25_000, vec![])),
                    row(304, 21, wf::NOT_YET, gift(0, vec![(1, 10), (2, 10)])),
                ],
            },
            Part {
                part: wf::ONLINE,
                name: wf::PartName::Online,
                period: "2026-11-20".into(),
                progress: 45,
                rows: vec![row(47, 30, wf::READY, gift(5000, vec![]))],
            },
        ],
    };
    vec![
        ("c2s", "WelfareOpen", c2s::WELFARE_OPEN, Vec::new()),
        ("c2s", "WelfareCheckIn", c2s::WELFARE_CHECK_IN, Vec::new()),
        (
            "c2s",
            "WelfareClaim",
            c2s::WELFARE_CLAIM,
            welfare_client::claim(wf::ONLINE, 47),
        ),
        (
            "c2s",
            "WelfareClaim(all)",
            c2s::WELFARE_CLAIM,
            welfare_client::claim(wf::LEVEL, wf::ALL),
        ),
        (
            "s2c",
            "WelfareInfo",
            s2c::WELFARE_INFO,
            info_body(cat, &view),
        ),
        (
            "s2c",
            "WelfareResult(check-in)",
            s2c::WELFARE_RESULT,
            result_body(&Done {
                what: wf::CHECK_IN,
                ok: true,
                text: "Điểm danh ngày 20: nhận 5 Bình máu nhỏ".into(),
                pick: 1,
                claimed: Vec::new(),
            }),
        ),
        (
            "s2c",
            "WelfareResult(claim)",
            s2c::WELFARE_RESULT,
            result_body(&Done {
                what: wf::ONLINE,
                ok: true,
                text: "Đã nhận 1 phần thưởng".into(),
                pick: wf::NO_PICK,
                claimed: vec![47],
            }),
        ),
        (
            "s2c",
            "WelfareResult(refused)",
            s2c::WELFARE_RESULT,
            result_body(&Done {
                what: wf::CHECK_IN,
                ok: false,
                text: wf::WelfareNotice::Checked.into(),
                pick: wf::NO_PICK,
                claimed: Vec::new(),
            }),
        ),
        (
            "s2c",
            "WelfareDots",
            s2c::WELFARE_DOTS,
            dots_body(wf::DOT_ONLINE | wf::DOT_CHECK_IN),
        ),
    ]
}

/// Chế tạo ở Pháp sư (bước 6, docs/rules/craft.md): bảng công thức (một trang bị ngẫu nhiên, một món cố định),
/// chế, kết quả.
fn craft_vectors(cat: &Catalog) -> Vec<(&'static str, &'static str, u16, Vec<u8>)> {
    use super::craft::client as craft_client;
    use super::craft::{list_body as craft_list_body, result_body as craft_result_body};
    use game_core::craft::{CraftDef, CraftOutput, Crafted};
    use game_core::data::EquipSlot;
    let gear = CraftDef {
        id: 10,
        group: 0,
        name: "Nhẫn Bậc I".into(),
        inputs: vec![(1, 24), (3, 24)],
        xu: 2140,
        level: 21,
        rate: 100,
        output: CraftOutput {
            item: 0,
            slot: Some(EquipSlot::Ring),
            level: 21,
            qty: 1,
            roll: false,
            items: Vec::new(),
            own_element: false,
            lines: Vec::new(),
            element_lines: Vec::new(),
            slots: Vec::new(),
        },
        fail_lose: Vec::new(),
        quality: 2,
        epic_rate: 0,
        quality_weights: [0; 4],
        lock_rate: None,
        locked: false,
        lock_from: Vec::new(),
    };
    let wing = CraftDef {
        id: 13,
        group: 1,
        name: "Cánh Tiên".into(),
        inputs: vec![(2, 1), (1, 100)],
        xu: 0,
        level: 0,
        rate: 50,
        output: CraftOutput {
            item: 4,
            slot: None,
            level: 0,
            qty: 1,
            roll: false,
            items: Vec::new(),
            own_element: false,
            lines: Vec::new(),
            element_lines: Vec::new(),
            slots: Vec::new(),
        },
        fail_lose: vec![(2, 1), (1, 50)],
        quality: 0,
        epic_rate: 0,
        quality_weights: [0; 4],
        lock_rate: None,
        locked: false,
        lock_from: vec![1],
    };
    vec![
        ("c2s", "CraftList", c2s::CRAFT_LIST, Vec::new()),
        ("c2s", "Craft", c2s::CRAFT, craft_client::craft(10, 1)),
        (
            "s2c",
            "CraftList",
            s2c::CRAFT_LIST,
            craft_list_body(cat, &[gear, wing]),
        ),
        (
            "s2c",
            "CraftResult",
            s2c::CRAFT_RESULT,
            craft_result_body(&Crafted {
                id: 13,
                times: 1,
                successes: 1,
                items: vec![4],
                log: game_core::history::Action::new(game_core::history::ActionKind::Craft, 4),
            }),
        ),
    ]
}

/// Giờ mẫu (ms Unix) của thư và Chợ trời: byte không phụ thuộc đồng hồ.
const MAIL_NOW: u64 = 1_764_000_100_000;

fn mail_items() -> Vec<MailItem> {
    vec![
        MailItem {
            item_id: 1,
            qty: 5,
            locked: true,
            ..Default::default()
        },
        MailItem {
            item_id: 3,
            qty: 1,
            durability: 55,
            plus: 2,
            element: 1,
            quality: 1,
            ..Default::default()
        },
    ]
}

/// Một trận trong cửa sổ "Trận đang diễn ra": tên có dấu, cấp hai byte, số người xem và cờ khác 0.
fn match_sample() -> MatchRow {
    MatchRow {
        id: 7,
        a_id: 1002,
        a_name: "Bạn Đồng Hành".into(),
        a_level: 121,
        b_id: 1001,
        b_name: CHAR_NAME.into(),
        b_level: 105,
        secs: 75,
        viewers: 3,
        no_skills: true,
        ranked: false,
        bracket: 0,
    }
}

/// Trận khiêu chiến mẫu: người mời cấp 105 đi sau người được mời cấp 121 (DT2), bàn cố định theo seed.
fn duel_sample() -> game_core::battle::Battle {
    use game_core::battle::{Battle, Fighter, Side};
    let f = |level, hp| Fighter {
        hp,
        max_hp: hp,
        max_mp: 100,
        level,
        attack: 600,
        defense: 200,
        heart: 3.0,
        yin: 2.0,
        peach: 5.0,
        ..Fighter::default()
    };
    Battle::pvp(
        f(105, 1662),
        f(121, 1003),
        Side::Mob,
        game_core::rng::Rng::new(11),
    )
}

/// Trận đấu (bước 4 của client): một chuỗi lượt liên tiếp trên cùng một bàn, để client chạy lại viên rơi và so CRC từng lượt.
/// Lượt được ép (đổi `turn`) cho đủ các loại gói; bàn vẫn liền mạch.
fn battle_vectors(cat: &Catalog) -> Vec<(&'static str, &'static str, u16, Vec<u8>)> {
    use game_core::battle::rewards::Rewards;
    use game_core::battle::{BattleResult, Fighter, Side, SkillUse};
    use game_core::match3::legal_moves;
    use game_core::rng::Rng;
    let rules = &cat.battle;
    // Tấm hình và kiểu trận khác 0 để client kiểm đúng chỗ của trường sprite và kind trong BattleStart.
    let mob = &game_core::data::MobDef {
        sprite: 1234,
        ..cat.mob(1).unwrap().clone()
    };
    let fighter = Fighter {
        hp: 60,
        max_hp: 80,
        mp: 0,
        max_mp: 100,
        rage: 0,
        level: 1,
        attack: 20,
        defense: 0,
        accuracy: 0,
        evasion: 0,
        crit: 0,
        heart: 3.0,
        yin: 2.0,
        peach: 5.0,
        ..Fighter::default()
    };
    let mut b = game_core::battle::Battle::new(1, mob, fighter, Rng::new(7));
    let start = start_body(1, mob, &b, 30, Kind::Timed);
    let mv = legal_moves(&b.board)[0];
    let first = b.play(Side::Player, mv, rules).unwrap();
    let turn = turn_body(&first, &b, 1);
    b.turn = Side::Mob;
    let mob_mv = legal_moves(&b.board)[0];
    let t = b.play(Side::Mob, mob_mv, rules).unwrap();
    let mob_turn = turn_body(&t, &b, 2);
    b.turn = Side::Player;
    b.player.mp = 100;
    let d = cat.skill(1000).unwrap();
    let k = SkillUse::of(d, 1);
    let c = b.cast(Side::Player, &k, rules).unwrap();
    let cast = cast_body(Side::Player, &k, &d.name, 1, &c, &b, 3);
    let item = item_body(1, "Bình máu nhỏ", 50, 0, &b, 4);
    b.turn = Side::Player;
    let last = b
        .play(Side::Player, legal_moves(&b.board)[0], rules)
        .unwrap();
    b.result = Some(BattleResult::Won);
    let end_turn = turn_body(&last, &b, 5);
    let mut shuffled = last.clone();
    shuffled.reshuffled = Some(b.board.clone());
    let reshuffle = turn_body(&shuffled, &b, 5);
    // Trận tính giờ: một đòn theo giờ (còn trận, đòn kế sau 27 s), rồi đòn hết HP.
    let mut tb = game_core::battle::Battle::new(1, mob, fighter, Rng::new(9));
    tb.timed = true;
    tb.mob.accuracy = 1_000_000;
    let hit = tb.timed_blow(rules).unwrap();
    let blow = blow_body(&hit, &tb, 27);
    tb.player.hp = 1;
    let last_hit = tb.timed_blow(rules).unwrap();
    let blow_end = blow_body(&last_hit, &tb, 0);
    // Hồi sinh (cánh 100%): đòn hết HP nhưng người chơi sống lại, trận còn; nước đi làm đối thủ sống lại.
    let mut rb = game_core::battle::Battle::new(1, mob, fighter, Rng::new(9));
    rb.timed = true;
    rb.mob.accuracy = 1_000_000;
    rb.player.revive = 100;
    rb.player.hp = 1;
    let revive_hit = rb.timed_blow(rules).unwrap();
    assert!(revive_hit.revived && rb.result.is_none());
    let blow_revive = blow_body(&revive_hit, &rb, 27);
    let revive_turn = turn_body(
        &game_core::battle::Turn {
            revived: true,
            ..first.clone()
        },
        &b,
        1,
    );
    let rewards = Rewards {
        exp: 12,
        xu: 7,
        lost_exp: 0,
        gold_bar: 9,
    };
    let drops = [
        game_core::ground::Drop {
            item_id: 40,
            qty: 5,
            element: 0,
            quality: 0,
            roll: 0,
            unlocked: false,
        },
        game_core::ground::Drop {
            item_id: 1,
            qty: 1,
            element: 0,
            quality: 0,
            roll: 0,
            unlocked: false,
        },
    ];
    vec![
        (
            "c2s",
            "Challenge",
            c2s::CHALLENGE,
            battle_client::challenge(1),
        ),
        (
            "c2s",
            "BattleMove",
            c2s::BATTLE_MOVE,
            battle_client::battle_move(&mv, 0),
        ),
        (
            "c2s",
            "BattleSkill",
            c2s::BATTLE_SKILL,
            battle_client::battle_skill(1000, 2),
        ),
        (
            "c2s",
            "UseItem(battle)",
            c2s::USE_ITEM,
            battle_client::battle_use_item(0, 3),
        ),
        ("c2s", "Flee", c2s::FLEE, Vec::new()),
        ("s2c", "BattleStart", s2c::BATTLE_START, start),
        ("s2c", "BattleTurn", s2c::BATTLE_TURN, turn),
        ("s2c", "BattleTurn(mob)", s2c::BATTLE_TURN, mob_turn),
        ("s2c", "BattleCast", s2c::BATTLE_CAST, cast),
        ("s2c", "BattleItem", s2c::BATTLE_ITEM, item),
        ("s2c", "BattleTurn(end)", s2c::BATTLE_TURN, end_turn),
        ("s2c", "BattleTurn(reshuffle)", s2c::BATTLE_TURN, reshuffle),
        ("s2c", "BattleTurn(revive)", s2c::BATTLE_TURN, revive_turn),
        (
            "s2c",
            "BattleSkip",
            s2c::BATTLE_SKIP,
            skip_body(Side::Player, 6),
        ),
        (
            "s2c",
            "BattleEnd",
            s2c::BATTLE_END,
            end_body(cat, BattleResult::Won, &rewards, &drops),
        ),
        ("s2c", "BattleBlow", s2c::BATTLE_BLOW, blow),
        ("s2c", "BattleBlow(end)", s2c::BATTLE_BLOW, blow_end),
        ("s2c", "BattleBlow(revive)", s2c::BATTLE_BLOW, blow_revive),
        (
            "s2c",
            "BattleEnd(fled)",
            s2c::BATTLE_END,
            end_body(cat, BattleResult::Fled, &Rewards::default(), &[]),
        ),
    ]
}

fn sample_mail() -> Mail {
    Mail {
        id: 6280,
        title: "Quà tham gia Bạch Hổ".into(),
        body: "Cảm ơn bạn đã tham gia.".into(),
        sender: "Hệ Thống".into(),
        sent_at: 1_764_000_000_000,
        expires_at: None,
        read: false,
        claimed: false,
        xu: 5_000,
        kim: 0,
        items: mail_items(),
    }
}

/// Hòm thư (gói 80–87) và Chợ trời (90–95), bước 6 của client.
fn mail_market_vectors(cat: &Catalog) -> Vec<(&'static str, &'static str, u16, Vec<u8>)> {
    let mail = sample_mail();
    let old = Mail {
        id: 6273,
        title: "Bảo trì".into(),
        body: String::new(),
        read: true,
        claimed: true,
        expires_at: Some(1_000),
        xu: 0,
        items: Vec::new(),
        ..sample_mail()
    };
    let sent = Sent {
        id: 6290,
        to: CHAR_NAME.into(),
        title: "Gửi đá".into(),
        body: "Tặng bạn".into(),
        sent_at: 1_764_000_050_000,
        claimed: true,
        items: mail_items(),
    };
    let listing = Listing {
        id: 501,
        seller_id: 1001,
        seller: CHAR_NAME.into(),
        category: 0,
        item: mail_items()[1],
        price: 240_000,
        currency: Currency::Xu,
        listed_at: 1_764_000_000_000,
        expires_at: 1_764_086_400_000,
    };
    // Tin bán bằng Kim (giao thức 17): Đang bán có một dòng Kim.
    let kim = Listing {
        id: 502,
        price: 200,
        currency: Currency::Kim,
        ..listing.clone()
    };
    let page = Page {
        category: 0,
        pages: 9,
        page: 2,
        rows: vec![listing],
    };
    let mine = Page {
        category: MINE,
        pages: 1,
        page: 1,
        rows: vec![kim],
    };
    vec![
        ("c2s", "MailList", c2s::MAIL_LIST, Vec::new()),
        (
            "c2s",
            "MailOpen",
            c2s::MAIL_OPEN,
            mail_client::mail_id(6280),
        ),
        (
            "c2s",
            "MailClaim",
            c2s::MAIL_CLAIM,
            mail_client::mail_id(6280),
        ),
        ("c2s", "MailClaimAll", c2s::MAIL_CLAIM_ALL, Vec::new()),
        (
            "c2s",
            "MailDelete",
            c2s::MAIL_DELETE,
            mail_client::mail_id(6273),
        ),
        ("c2s", "MailDeleteSpent", c2s::MAIL_DELETE_SPENT, Vec::new()),
        (
            "c2s",
            "MailSend",
            c2s::MAIL_SEND,
            mailsend_client::mail_send(CHAR_NAME, "Gửi đá", "Tặng bạn", &[(4, 5), (7, 1)]),
        ),
        ("c2s", "MailSentList", c2s::MAIL_SENT_LIST, Vec::new()),
        (
            "s2c",
            "MailList",
            s2c::MAIL_LIST,
            list_body(&[mail.clone(), old.clone()], MAIL_NOW),
        ),
        (
            "s2c",
            "MailContent",
            s2c::MAIL_CONTENT,
            content_body(cat, &mail, MAIL_NOW),
        ),
        (
            "s2c",
            "MailClaimed",
            s2c::MAIL_CLAIMED,
            mail_result_body(6280, true),
        ),
        ("s2c", "MailNew", s2c::MAIL_NEW, new_body(&mail, MAIL_NOW)),
        (
            "s2c",
            "MailDeleted(no)",
            s2c::MAIL_DELETED,
            mail_result_body(6280, false),
        ),
        ("s2c", "MailUnread", s2c::MAIL_UNREAD, unread_body(true)),
        (
            "s2c",
            "MailSendResult",
            s2c::MAIL_SEND_RESULT,
            send_result_body(true, "Đã gửi thư cho Kiếm Khách"),
        ),
        (
            "s2c",
            "MailSendResult(error)",
            s2c::MAIL_SEND_RESULT,
            send_result_body(false, "Không đủ Xu để thực hiện"),
        ),
        (
            "s2c",
            "MailSentList",
            s2c::MAIL_SENT_LIST,
            sent_list_body(cat, &[sent]),
        ),
        ("c2s", "MarketOpen", c2s::MARKET_OPEN, Vec::new()),
        (
            "c2s",
            "MarketPage",
            c2s::MARKET_PAGE,
            market_client::market_page_of(0, 2),
        ),
        (
            "c2s",
            "MarketSearch",
            c2s::MARKET_SEARCH,
            market_client::market_search_of(0, 2, 1, "kiếm gỗ"),
        ),
        (
            "c2s",
            "MarketSearch(kim)",
            c2s::MARKET_SEARCH,
            market_client::market_search_in(0, 2, 1, "kiếm gỗ", Currency::Kim as u8),
        ),
        (
            "c2s",
            "MarketSell",
            c2s::MARKET_SELL,
            market_client::market_sell(4, 3, 240_000, Currency::Kim as u8),
        ),
        (
            "c2s",
            "MarketBuy",
            c2s::MARKET_BUY,
            market_client::listing_id(501),
        ),
        (
            "c2s",
            "MarketCancel",
            c2s::MARKET_CANCEL,
            market_client::listing_id(501),
        ),
        (
            "c2s",
            "MarketExtend",
            c2s::MARKET_EXTEND,
            market_client::listing_id(501),
        ),
        (
            "s2c",
            "MarketInfo",
            s2c::MARKET_INFO,
            market_info_body(cat, &[169, 102, 9, 50, 9, 77, 139, 16, 23]),
        ),
        ("s2c", "MarketPage", s2c::MARKET_PAGE, page_body(cat, &page)),
        (
            "s2c",
            "MarketPage(mine)",
            s2c::MARKET_PAGE,
            page_body(cat, &mine),
        ),
        (
            "s2c",
            "MarketListed",
            s2c::MARKET_LISTED,
            listed_body(501, 4, 3),
        ),
        ("s2c", "MarketBought", s2c::MARKET_BOUGHT, id_body(501)),
        (
            "s2c",
            "MarketCancelled",
            s2c::MARKET_CANCELLED,
            id_body(501),
        ),
    ]
}

/// Bảng phí mẫu (như `docs/rules/open.md`): Trứng Gà 500 Xu, Trứng Thần Ưng 5.000 Xu; hộp 837 cho chọn vũ khí, áo, nón
/// (món 3, 4, 5 của bảng mẫu); hộp 915 cho chọn Slime, Chồn nhỏ hay 2–3 Huyết Thạch, cải trang 799 dùng 7 ngày.
/// Mã tiền thô (`u8`) của dữ liệu mẫu phải là mã của `Currency` (0 Xu, 2 Kim): số 1 của loại tiền đã bỏ thì biên dịch
/// vẫn qua, nên các mẫu dựng tay đi qua đây.
fn real_currency(code: u8) -> u8 {
    assert!(
        Currency::from_u8(code).is_some(),
        "mã tiền mẫu {code} không có, phải là {}",
        Currency::CODES
    );
    code
}

fn open_cat() -> Catalog {
    let fee = |item, fee, currency| OpenDef {
        item,
        fee,
        currency: real_currency(currency),
        level: 0,
        choose: item == 837,
        pick: item == 915,
        gifts: Vec::new(),
    };
    let mut cat = Catalog::sample();
    let mut boxed = fee(837, 0, 0);
    let gear = GearGift {
        plus: 14,
        quality: 1,
        pools: vec![GearPool {
            min_level: 1,
            items: vec![3, 4, 5],
        }],
    };
    boxed.gifts = vec![OpenGift {
        item: None,
        gear: Some(gear),
        ..OpenGift::item(1, 0, 1, 1)
    }];
    let mut picker = fee(915, 0, 0);
    picker.gifts = vec![
        OpenGift::item(1, 423, 1, 1),
        OpenGift::item(1, 424, 1, 1),
        OpenGift::item(1, 220, 2, 3),
        OpenGift::item(1, 799, 1, 1).for_days(7),
    ];
    cat.opens = vec![fee(10003, 500, 0), fee(5, 5000, 0), boxed, picker];
    cat
}

/// Một lần Chọn ô 4: lưới 9 thẻ (Bình máu nhỏ, Bình nội lực nhỏ, Xu), nhận thẻ ô 4.
/// Mở 3 Trứng Gà (xin 30, túi đầy sau quả thứ ba): 326 + 300 Xu, 1 Búa Sửa Chữa.
/// Ẩn Cải Trang đang bật; đang mặc một bộ đếm ngày, trong túi một bộ chưa mặc lần nào, một bộ đã hết hạn và một bộ vĩnh viễn.
fn costume_sample(cat: &Catalog) -> Player {
    use game_core::model::{Equipped, Term};
    let item = |slot, item_id, term| BagItem {
        slot,
        item_id,
        qty: 1,
        term,
        ..Default::default()
    };
    let mut p = player(cat);
    p.character.hide_costume = true;
    p.equipment = vec![Equipped::worn(
        8,
        &item(0, 799, Term::Until(1_800_000_000_000)),
    )];
    p.bag = vec![
        item(3, 800, Term::Days(7)),
        item(4, 801, Term::Ended),
        item(5, 799, Term::Forever),
    ];
    p
}

fn open_batch_sample() -> Batch {
    let egg = |gift, qty| Opened {
        item: 10003,
        gift,
        qty,
        fee: 500,
        currency: Currency::Xu,
        plus: 0,
        element: 0,
        quality: 0,
        slot: 0,
        unlocked: 0,
        term: Default::default(),
    };
    Batch {
        item: 10003,
        asked: 30,
        currency: Currency::Xu,
        slot: 0,
        opened: vec![egg(40, 326), egg(10002, 1), egg(40, 300)],
    }
}

fn lucky_sample() -> game_core::lucky::Flipped {
    use game_core::lucky::{Card, Flipped};
    let card = |item, qty, locked| Card { item, qty, locked };
    let board: Vec<Card> = (0..9u32)
        .map(|i| match i % 3 {
            0 => card(1, 2 + i, true),
            1 => card(2, 1, false),
            _ => card(40, 1500, true),
        })
        .collect();
    Flipped {
        mode: 0,
        cell: 4,
        rewards: vec![board[4]],
        board,
        text: "Bạn nhận được: Bình nội lực nhỏ x1".into(),
        milestones: Vec::new(),
    }
}

/// Lật x10 vượt mốc 20 lượt: chữ kết quả có thêm một dòng.
fn lucky_milestone_sample() -> game_core::lucky::Flipped {
    use game_core::lucky::LuckyNotice;
    game_core::lucky::Flipped {
        milestones: vec![LuckyNotice::Milestone { need: 20 }.into()],
        ..lucky_sample()
    }
}

/// Donate đang mở, nút trong game bật cho Android và máy tính.
fn referral_sample(enabled: bool) -> crate::referral::View {
    use game_core::referral::{ReferralError, ReferralRules};
    use game_storage::{Invited, InvitedList};
    let person = |name: &str, level, kim| Invited {
        name: name.into(),
        level,
        kim,
    };
    crate::referral::View {
        rules: ReferralRules {
            enabled,
            percent: 10,
            days: 30,
            ..ReferralRules::default()
        },
        code: "KTRMQB".into(),
        inviter: None,
        days_left: 12,
        entry: Err(ReferralError::TooLate { days: 7 }),
        invited: InvitedList {
            total: 2,
            kim: 120,
            rows: vec![person("Lữ Bố", 151, 120), person("tester", 3, 0)],
        },
    }
}

fn donate_button_sample() -> game_core::donate::DonateRules {
    use game_core::donate::{BankInfo, BonusTier, DonateRules, GameButton};
    DonateRules {
        enabled: true,
        bank: BankInfo {
            name: "MB Bank".into(),
            bin: "970422".into(),
            account_number: "0123456789".into(),
            account_name: "NGUYEN VAN A".into(),
        },
        game_button: GameButton {
            android: true,
            ios: false,
            pc: true,
        },
        bonus: vec![BonusTier {
            min_amount: 500_000,
            percent: 10,
        }],
        ..DonateRules::default()
    }
}

/// Đợt khuyến mại mẫu của DonateInfo: 30%.
fn donate_promo_sample() -> game_core::donate::Promo {
    game_core::donate::Promo {
        name: "Mừng khai mở".into(),
        start: 1,
        end: 2,
        percent: 30,
        first_only: false,
    }
}

/// Thưởng mốc mẫu: đợt đang diễn ra, đã lật 23 lượt, mốc 20 (Xu ×5.000, Đá cấp 5 ×2 khoá) đã gửi, mốc 50 (Bình
/// nội lực nhỏ ×3 không khoá, Kim ×10) chưa; `on = false`: tắt.
fn lucky_milestones_sample(cat: &Catalog, on: bool) -> Vec<u8> {
    use game_core::lucky::{event_view, Milestone, MilestoneItem};
    let start = 1_796_180_400_000;
    let mut r = cat.lucky_flip.clone();
    r.event_start = start;
    r.event_end = start + 7 * 86_400_000;
    let item = |item, qty, locked| MilestoneItem { item, qty, locked };
    r.milestones = if on {
        vec![
            Milestone {
                id: 2,
                need: 50,
                item: 0,
                items: vec![item(2, 3, false), item(42, 10, true)],
            },
            Milestone {
                id: 1,
                need: 20,
                item: 0,
                items: vec![item(40, 5000, true), item(415, 2, true)],
            },
        ]
    } else {
        Vec::new()
    };
    let w = game_core::model::Welfare {
        lucky_event: start,
        lucky_event_flips: 23,
        lucky_sent: vec![1],
        ..Default::default()
    };
    lucky_milestones_body(cat, &event_view(&r, &w, start + 3_600_000))
}

/// Sự kiện Noel mẫu: đợt 14 ngày cộng 3 ngày thu dọn, `hours` giờ sau lúc bắt đầu. Đã mở 120 hộp (mốc 50 đã nhận, mốc 100 nhận
/// được, mốc 200 chưa đủ), đã đắp 7 (mốc 5 nhận được), đã nhận Hoa Tuyết hôm nay và mua 4 bông. Luật đặt riêng ở đây: chủ game
/// đổi số trong `world.toml` thì vector giữ nguyên.
fn snow_sample(hours: u64, tab: u8) -> Vec<u8> {
    use game_core::data::NpcDef;
    use game_core::lucky::{Milestone, MilestoneItem};
    use game_core::snow::{Material, Recipe, SnowRules, TokenRule};
    let cat = Catalog::builtin();
    let start = 1_797_872_400_000u64;
    let gift = |item, qty, locked| MilestoneItem { item, qty, locked };
    let mile = |id, need, items| Milestone {
        id,
        need,
        item: 0,
        items,
    };
    let boxed = |id, need, item, items| Milestone {
        id,
        need,
        item,
        items,
    };
    let mat = |item, qty| Material { item, qty };
    let r = SnowRules {
        name: "Sự kiện Noel".into(),
        enabled: true,
        event_start: start,
        event_end: start + 14 * 86_400_000,
        cleanup_days: 3,
        snow_item: 822,
        npc: NpcDef {
            id: 900,
            name: "Cây Thông Noel".into(),
            map: 1,
            x: 1040,
            y: 672,
            ..cat.snow_event.npc.clone()
        },
        token: TokenRule {
            item: 821,
            free: 5,
            price: 1,
            currency: real_currency(2),
            buy_per_day: 12,
            ..cat.snow_event.token.clone()
        },
        recipes: vec![
            Recipe {
                item: 823,
                fee: 10_000,
                currency: real_currency(0),
                snow_percent: 5.0,
                limit: 1000,
                materials: vec![mat(819, 1), mat(818, 1), mat(817, 1)],
                gifts: Vec::new(),
            },
            Recipe {
                item: 824,
                fee: 0,
                currency: real_currency(0),
                snow_percent: 20.0,
                limit: 1000,
                materials: vec![mat(820, 2), mat(821, 1)],
                gifts: Vec::new(),
            },
        ],
        box_milestones: vec![
            boxed(1, 50, 823, vec![gift(40, 100_000, true)]),
            boxed(2, 100, 823, vec![gift(744, 1, true), gift(39, 5, true)]),
            boxed(3, 50, 824, vec![gift(417, 5, false)]),
        ],
        build_milestones: vec![
            mile(1, 5, vec![gift(39, 3, true)]),
            mile(2, 15, vec![gift(746, 1, true)]),
        ],
        mob_gap: 3,
        ..SnowRules::default()
    };
    let now = start + hours * 3_600_000;
    let s = game_core::model::Snow {
        event: r.event_key(),
        boxes: 120,
        opened: vec![(823, 100), (824, 20)],
        built: 7,
        box_claimed: vec![1],
        day: Some(game_core::welfare::day_of(now)),
        free_taken: true,
        bought: 4,
        ..Default::default()
    };
    snow_info_body(&cat, &r, &s, now, tab)
}

/// Mốc tiêu Kim mẫu: đợt 7 ngày, `hours` giờ sau lúc bắt đầu (âm: sắp mở). Đang diễn ra thì đã tiêu 130 Kim: mốc 40 (Xu
/// ×10.000) đã nhận, mốc 120 (Xu ×35.000, Đá cấp 7 ×3 khoá) nhận được, mốc 400 (Bình máu nhỏ ×2 không khoá) chưa đủ.
fn spend_sample(cat: &Catalog, hours: i64) -> Vec<u8> {
    use game_core::lucky::{Milestone, MilestoneItem};
    use game_core::model::Spend;
    use game_core::spend::SpendRules;
    let start = 1_796_180_400_000u64;
    let item = |item, qty, locked| MilestoneItem { item, qty, locked };
    let mile = |id, need, items| Milestone {
        id,
        need,
        item: 0,
        items,
    };
    let r = SpendRules {
        event_start: start,
        event_end: start + 7 * 86_400_000,
        craft: false,
        milestones: vec![
            mile(3, 400, vec![item(1, 2, false)]),
            mile(1, 40, vec![item(40, 10_000, true)]),
            mile(2, 120, vec![item(40, 35_000, true), item(417, 3, true)]),
        ],
        ..SpendRules::default()
    };
    let s = match hours {
        ..0 => Spend::default(),
        _ => Spend {
            event: start,
            total: 130,
            claimed: vec![1],
        },
    };
    spend_info_body(cat, &r, &s, start.saturating_add_signed(hours * 3_600_000))
}

/// TopupInfo mẫu lúc `hours` giờ sau giờ bắt đầu (âm: sắp mở): đã nạp 600.000 đ, nhận mốc 100.000 đ, mốc 500.000 đ nhận
/// được, mốc 1.000.000 đ chưa đủ.
fn topup_sample(cat: &Catalog, hours: i64) -> Vec<u8> {
    use game_core::lucky::{Milestone, MilestoneItem};
    use game_core::model::Topup;
    use game_core::topup::TopupRules;
    let start = 1_796_180_400_000u64;
    let item = |item, qty, locked| MilestoneItem { item, qty, locked };
    let mile = |id, need, items| Milestone {
        id,
        need,
        item: 0,
        items,
    };
    let r = TopupRules {
        event_start: start,
        event_end: start + 7 * 86_400_000,
        milestones: vec![
            mile(3, 1_000_000, vec![item(1, 2, false)]),
            mile(1, 100_000, vec![item(40, 10_000, true)]),
            mile(2, 500_000, vec![item(40, 35_000, true), item(417, 3, true)]),
        ],
        ..TopupRules::default()
    };
    let t = Topup {
        claimed: vec![(start, 1)],
    };
    topup_info_body(
        cat,
        &r,
        &t,
        600_000,
        start.saturating_add_signed(hours * 3_600_000),
    )
}

/// Báo giá mẫu của Nâng cấp [Cẩn thận]: không có món xem trước (server chỉ gửi món sẽ ra ở Luyện đá, Tách đá).
fn smith_quote() -> Quote<String> {
    Quote {
        ready: true,
        text: "Cần: 83 Xu\nCần: 5 Kim\nTỉ lệ thành công: 96%".into(),
        rate: 96,
        fee: 83,
        fee_currency: Currency::Xu,
        kim: 5,
        preview: Vec::new(),
        choices: Vec::new(),
    }
}

fn pin_lock(open_until: u64, fails: u32, blocked_until: u64) -> PinLock {
    PinLock {
        salt: [1; 16],
        hash: [2; 32],
        set_at: 0,
        auto_minutes: None,
        open_until,
        device: "máy a".into(),
        fails,
        blocked_until,
    }
}

/// Kho mẫu: bình xếp chồng, vũ khí khoá sắp hỏng, hai món có hạn.
fn stored() -> Vec<BagItem> {
    let it = |slot: u8, item_id: u32, qty: u16| BagItem {
        slot,
        item_id,
        qty,
        ..Default::default()
    };
    vec![
        it(0, 0, 250),
        BagItem {
            durability: 7,
            locked: true,
            plus: 9,
            element: 2,
            quality: 3,
            ..it(1, 6, 1)
        },
        BagItem {
            term: game_core::model::Term::Days(7),
            ..it(8, 6, 1)
        },
        BagItem {
            term: game_core::model::Term::Until(1_900_000_000_000),
            ..it(29, 6, 1)
        },
    ]
}

const CHAT_TEXT: &str = "Chào cả nhà";

/// Món đã rơi từ lâu (`dropped_at` 0): còn giữ riêng và còn hạn đều là 0, nên byte không phụ thuộc đồng hồ.
fn old_item(item_id: u32, qty: u32) -> GroundItem {
    GroundItem {
        id: 77,
        item_id,
        qty,
        x: 320,
        y: 576,
        element: 2,
        quality: 1,
        roll: 0,
        owner: 1001,
        dropped_at: 0,
        unlocked: false,
    }
}

fn render() -> String {
    let mut out = String::from(
        "# Vector byte của giao thức, sinh bởi game-server/crates/server/src/packets/vectors.rs; đừng sửa tay.\n\
         # Mỗi dòng: hướng (c2s, s2c, frame = cả khung trên dây) | tên | opcode | dữ liệu hex (- là rỗng).\n",
    );
    for (dir, name, op, bytes) in vectors() {
        let data = if bytes.is_empty() {
            "-".to_string()
        } else {
            hex(&bytes)
        };
        writeln!(out, "{dir} {name} {op} {data}").unwrap();
    }
    out
}

#[test]
fn vectors_match_the_shared_file() {
    let path = PathBuf::from(env!("CARGO_MANIFEST_DIR")).join("../../tests/vectors/protocol.txt");
    let want = render();
    if std::env::var_os("WRITE_VECTORS").is_some() {
        std::fs::create_dir_all(path.parent().unwrap()).unwrap();
        std::fs::write(&path, &want).unwrap();
        return;
    }
    let got = std::fs::read_to_string(&path).unwrap_or_default();
    assert!(
        got == want,
        "{} khác gói server đang gửi: chạy WRITE_VECTORS=1 cargo test -p game-server vectors rồi sửa client C#",
        path.display()
    );
}

#[test]
fn the_sample_appearance_is_valid() {
    assert_eq!(game_core::characters::check_appearance(&APPEARANCE), None);
}
