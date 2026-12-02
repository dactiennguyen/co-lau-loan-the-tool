//! Vector byte dùng chung với client Unity: `tests/vectors/protocol.txt` (giá trị mẫu → byte, mã hoá bằng đúng hàm
//! server dùng). Test C# `NetVectorTests` đọc cùng file, giải mã rồi mã hoá lại phải ra đúng byte, nên đổi gói ở đây
//! mà quên client thì test C# đỏ. Đổi gói có chủ ý: `WRITE_VECTORS=1 cargo test -p game-server vectors` rồi sửa C#.

use std::fmt::Write as _;
use std::path::PathBuf;

use super::auth::client as auth;
use super::auth::{auth_body, options_body, pong_body, reason_body, welcome_body};
use super::battle::client as battle_client;
use super::battle::{cast_body, end_body, item_body, mobs_body, skip_body, start_body, turn_body};
use super::character::client as character_client;
use super::character::{
    bag_body, bag_slots_body, character, durability_body, effects_body, equipment_body, info_body,
    skills_body,
};
use super::giftcode::client as gift_client;
use super::giftcode::result_body as gift_result_body;
use super::ground::client as ground_client;
use super::ground::{items_body, remove_body};
use super::map::client as map;
use super::map::{map_body, position_body};
use super::players::client as players_client;
use super::players::{chat_body, leave_body, look_body, move_body, players_body, update_body};
use super::quests::client as quests_client;
use super::quests::{notice_body, npc_say_body, quest_done_body, quests_body};
use super::snapshots::player;
use super::zones::client as zones_client;
use super::zones::{zone_body, zones_body};
use crate::prelude::*;
use crate::presence::PlayerInfo;
use game_core::chat::Channel;
use game_core::ground::{Ground, GroundItem, GroundRules};
use game_core::items::Look;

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
    let mut hidden = p.clone();
    hidden.character.hide_hat = true;
    let layouts = Layouts::builtin();
    let mut x2 = p.character.clone();
    x2.exp_x2_until = 1_000_000 + 3_600_000;
    let mut no_layout = p.character.clone();
    no_layout.map = 999;
    let shared = Shared::with_today(
        std::sync::Arc::new(game_storage::MemoryStore::default()),
        || Date {
            year: 2026,
            month: 11,
            day: 30,
        },
    )
    .with_catalog(cat.clone());
    let other = PlayerInfo {
        id: 1001,
        name: CHAR_NAME.into(),
        level: 12,
        element: 2,
        appearance: APPEARANCE,
        map: 2,
        zone: 3,
        x: 1234,
        y: 608,
        battle: false,
        state: 5,
        facing: 1,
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
    vec![
        // Bắt tay, Ping, đóng kết nối (bước 0).
        ("c2s", "Hello", c2s::HELLO, auth::hello()),
        ("s2c", "Welcome", s2c::WELCOME, welcome_body()),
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
            info_body(&cat, &p),
        ),
        (
            "s2c",
            "CharacterInfo(hide hat)",
            s2c::CHARACTER_INFO,
            info_body(&cat, &hidden),
        ),
        // Bản đồ (bước 2).
        ("c2s", "Move", c2s::MOVE, map::move_as(1234, 608, 5, 1)),
        ("c2s", "UsePortal", c2s::USE_PORTAL, map::portal(1015)),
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
        ("s2c", "Mobs", s2c::MOBS, mobs_body(&shared, 2, 0)),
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
            players_body(&[other.clone(), other_battle]),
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
            items_body(&cat, &ground, 2, &[old_item(41, 137), old_item(3, 1)]),
        ),
        (
            "s2c",
            "GroundAdd",
            s2c::GROUND_ADD,
            items_body(&cat, &ground, 2, &[old_item(41, 137)]),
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
    ]
    .into_iter()
    .chain(battle_vectors(&cat))
    .collect()
}

/// Trận đấu (bước 4 của client): một chuỗi lượt liên tiếp trên cùng một bàn, để client chạy lại viên rơi và so CRC từng lượt.
/// Lượt được ép (đổi `turn`) cho đủ các loại gói; bàn vẫn liền mạch.
fn battle_vectors(cat: &Catalog) -> Vec<(&'static str, &'static str, u16, Vec<u8>)> {
    use game_core::battle::rewards::Rewards;
    use game_core::battle::{BattleResult, Fighter, Side, SkillUse};
    use game_core::match3::legal_moves;
    use game_core::rng::Rng;
    let rules = &cat.battle;
    // Tấm hình khác 0 để client kiểm đúng chỗ của trường sprite trong BattleStart.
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
    };
    let mut b = game_core::battle::Battle::new(1, mob, fighter, Rng::new(7));
    let start = start_body(1, mob, &b, 30);
    let mv = legal_moves(&b.board)[0];
    let first = b.play(Side::Player, mv, rules).unwrap();
    let turn = turn_body(&first, &b);
    b.turn = Side::Mob;
    let mob_mv = legal_moves(&b.board)[0];
    let t = b.play(Side::Mob, mob_mv, rules).unwrap();
    let mob_turn = turn_body(&t, &b);
    b.turn = Side::Player;
    b.player.mp = 100;
    let d = cat.skill(1000).unwrap();
    let k = SkillUse::of(d, 1);
    let c = b.cast(Side::Player, &k, rules).unwrap();
    let cast = cast_body(Side::Player, &k, &d.name, 1, &c, &b);
    let item = item_body(1, "Bình máu nhỏ", 50, 0, &b);
    b.turn = Side::Player;
    let last = b
        .play(Side::Player, legal_moves(&b.board)[0], rules)
        .unwrap();
    b.result = Some(BattleResult::Won);
    let end_turn = turn_body(&last, &b);
    let mut shuffled = last.clone();
    shuffled.reshuffled = Some(b.board.clone());
    let reshuffle = turn_body(&shuffled, &b);
    let rewards = Rewards {
        exp: 12,
        xu: 7,
        lost_exp: 0,
    };
    let drops = [
        game_core::ground::Drop {
            item_id: 41,
            qty: 5,
            element: 0,
            quality: 0,
            roll: 0,
        },
        game_core::ground::Drop {
            item_id: 1,
            qty: 1,
            element: 0,
            quality: 0,
            roll: 0,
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
            battle_client::battle_move(&mv),
        ),
        (
            "c2s",
            "BattleSkill",
            c2s::BATTLE_SKILL,
            1000u32.to_be_bytes().to_vec(),
        ),
        ("c2s", "Flee", c2s::FLEE, Vec::new()),
        ("s2c", "BattleStart", s2c::BATTLE_START, start),
        ("s2c", "BattleTurn", s2c::BATTLE_TURN, turn),
        ("s2c", "BattleTurn(mob)", s2c::BATTLE_TURN, mob_turn),
        ("s2c", "BattleCast", s2c::BATTLE_CAST, cast),
        ("s2c", "BattleItem", s2c::BATTLE_ITEM, item),
        ("s2c", "BattleTurn(end)", s2c::BATTLE_TURN, end_turn),
        ("s2c", "BattleTurn(reshuffle)", s2c::BATTLE_TURN, reshuffle),
        (
            "s2c",
            "BattleSkip",
            s2c::BATTLE_SKIP,
            skip_body(Side::Player),
        ),
        (
            "s2c",
            "BattleEnd",
            s2c::BATTLE_END,
            end_body(cat, BattleResult::Won, &rewards, &drops),
        ),
        (
            "s2c",
            "BattleEnd(fled)",
            s2c::BATTLE_END,
            end_body(cat, BattleResult::Fled, &Rewards::default(), &[]),
        ),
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
