use super::*;
use crate::packets::players::client as players_client;

fn character(id: i64, name: &str, map: u16, x: u16) -> Character {
    Character {
        id,
        name: name.into(),
        level: 5,
        element: 1,
        map,
        x,
        y: 400,
        appearance: [1, 2, 3, 4, 5, 1],
        ..Default::default()
    }
}

fn info(id: i64, name: &str, map: u16, x: u16) -> PlayerInfo {
    PlayerInfo::of(&character(id, name, map, x), false)
}

fn show(p: &Presence, s: &mut Session, me: PlayerInfo, now: Instant) -> Vec<PlayerInfo> {
    p.show(s, me, Pick::Auto, now).unwrap().1
}

fn drain(s: &mut Session) -> Vec<(u16, Vec<u8>)> {
    let mut v = Vec::new();
    while let Ok(p) = s.rx.as_mut().unwrap().try_recv() {
        if p.epoch.is_none_or(|e| e == s.epoch) {
            v.push((p.opcode, p.body.to_vec()));
        }
    }
    v
}

#[tokio::test]
async fn players_on_a_map_see_each_other_come_and_go() {
    let p = Arc::new(Presence::default());
    let now = Instant::now();
    let mut a = p.claim(1).await.unwrap();
    assert!(show(&p, &mut a, info(1, "An", 1, 100), now).is_empty());
    let mut b = p.claim(2).await.unwrap();
    let seen = show(&p, &mut b, info(2, "Bình", 1, 200), now);
    assert_eq!(seen, [info(1, "An", 1, 100)]);
    let got = drain(&mut a);
    assert_eq!(got.len(), 1);
    assert_eq!(got[0].0, s2c::PLAYER_ENTER);
    assert_eq!(got[0].1, info(2, "Bình", 1, 200).write(Writer::new()).0);

    let mut c = p.claim(3).await.unwrap();
    assert!(show(&p, &mut c, info(3, "Cường", 2, 50), now).is_empty());
    assert!(drain(&mut a).is_empty());

    show(&p, &mut b, info(2, "Bình", 2, 60), now);
    assert_eq!(
        drain(&mut a),
        [(s2c::PLAYER_LEAVE, 2u64.to_be_bytes().to_vec())]
    );
    assert_eq!(drain(&mut c)[0].0, s2c::PLAYER_ENTER);
    assert_eq!(p.on_map(2).len(), 2);

    drop(b);
    assert_eq!(
        drain(&mut c),
        [(s2c::PLAYER_LEAVE, 2u64.to_be_bytes().to_vec())]
    );
    assert_eq!(p.online(), 2);
}

#[tokio::test]
async fn moves_are_sent_at_most_once_per_interval() {
    let p = Arc::new(Presence::default());
    let t0 = Instant::now();
    let mut a = p.claim(1).await.unwrap();
    show(&p, &mut a, info(1, "An", 1, 100), t0);
    let mut b = p.claim(2).await.unwrap();
    show(&p, &mut b, info(2, "Bình", 1, 200), t0);
    drain(&mut a);

    assert_eq!(
        p.step(&b, Some((210, 400, 1, 1)), t0),
        Some(t0 + MOVE_EVERY)
    );
    assert_eq!(
        p.step(&b, Some((220, 400, 1, 1)), t0 + MOVE_EVERY / 2),
        Some(t0 + MOVE_EVERY)
    );
    assert!(drain(&mut a).is_empty());
    assert_eq!(p.step(&b, None, t0 + MOVE_EVERY), None);
    let mut want = 2u64.to_be_bytes().to_vec();
    want.extend([0, 220, 1, 144, 1, 1]);
    assert_eq!(drain(&mut a), [(s2c::PLAYER_MOVE, want)]);
    assert_eq!(p.step(&b, None, t0 + MOVE_EVERY * 5), None);
    assert!(drain(&mut a).is_empty());
}

#[tokio::test]
async fn old_map_packets_are_dropped_after_a_portal() {
    let p = Arc::new(Presence::default());
    let now = Instant::now();
    let mut a = p.claim(1).await.unwrap();
    show(&p, &mut a, info(1, "An", 1, 100), now);
    let mut b = p.claim(2).await.unwrap();
    show(&p, &mut b, info(2, "Bình", 1, 200), now);
    show(&p, &mut a, info(1, "An", 2, 100), now);
    assert!(drain(&mut a).is_empty(), "gói của bản đồ 1 bị bỏ");
    p.say(&b, Channel::World, "chào");
    let got = drain(&mut a);
    assert_eq!(got[0].0, s2c::CHAT);
}

#[tokio::test]
async fn chat_only_notices_carry_the_marker_name_and_plain_ones_none() {
    let p = Arc::new(Presence::default());
    let mut a = p.claim(1).await.unwrap();
    show(&p, &mut a, info(1, "An", 1, 100), Instant::now());
    drain(&mut a);
    p.announce("Bạch Hổ đã xuất hiện");
    p.announce_chat_only("BOSS Hổ Tinh đang ở Bạch Nham: khu 0");
    let got: Vec<_> = drain(&mut a)
        .iter()
        .map(|(_, b)| players_client::chat_message(b).unwrap())
        .collect();
    assert_eq!(got[0], (2, 0, String::new(), "Bạch Hổ đã xuất hiện".into()));
    assert_eq!(
        got[1],
        (
            2,
            0,
            CHAT_ONLY.into(),
            "BOSS Hổ Tinh đang ở Bạch Nham: khu 0".into()
        )
    );
}

#[tokio::test]
async fn a_second_claim_kicks_the_first_and_waits_for_it() {
    let p = Arc::new(Presence::default());
    let mut a = p.claim(7).await.unwrap();
    show(&p, &mut a, info(7, "An", 1, 100), Instant::now());
    let p2 = p.clone();
    let second = tokio::spawn(async move { p2.claim(7).await });
    let mut slot = Some(a);
    match next(&mut slot).await {
        Event::Kick(reason) => assert_eq!(reason, KICK_OTHER),
        Event::Push(_) | Event::Refresh | Event::RaidOver | Event::Wake => panic!("phải là Kick"),
    }
    tokio::time::sleep(Duration::from_millis(20)).await;
    assert!(!second.is_finished());
    drop(slot);
    let b = second.await.unwrap();
    assert!(b.is_some());
    assert_eq!(p.online(), 1);
    drop(b);
    assert_eq!(p.online(), 0);
}

#[tokio::test]
async fn a_full_queue_kicks_the_slow_reader() {
    let p = Arc::new(Presence::default());
    let mut a = p.claim(1).await.unwrap();
    show(&p, &mut a, info(1, "An", 1, 100), Instant::now());
    let mut b = p.claim(2).await.unwrap();
    show(&p, &mut b, info(2, "Bình", 1, 100), Instant::now());
    for _ in 0..QUEUE + 1 {
        p.announce("bảo trì lúc 22 giờ");
    }
    assert_eq!(
        b.kick.as_mut().unwrap().try_recv().as_deref(),
        Ok(KICK_SLOW)
    );
    drain(&mut a);
}

#[tokio::test]
async fn zones_split_a_map_and_fill_in_order() {
    let p = Arc::new(Presence::default());
    let now = Instant::now();
    let mut sessions = Vec::new();
    for id in 1..=21 {
        let mut s = p.claim(id).await.unwrap();
        show(&p, &mut s, info(id, "Người", 1, 100), now);
        sessions.push(s);
    }
    // 20 người đầu vào khu 0, người thứ 21 vào khu 1 và không thấy ai.
    let counts = p.zone_counts(1);
    assert_eq!((counts[0], counts[1]), (20, 1));
    assert_eq!(sessions[20].zone(), 1);
    // Khu 0 đầy: đổi vào bị từ chối; khu 2 trống thì vào được, khu cũ còn 0 người.
    let me = info(21, "Người", 1, 100);
    assert_eq!(
        p.show(&mut sessions[20], me.clone(), Pick::Zone(0), now)
            .unwrap_err(),
        ZonesError::Full
    );
    let (zone, seen) = p
        .show(&mut sessions[20], me.clone(), Pick::Zone(2), now)
        .unwrap();
    assert_eq!((zone, seen.len()), (2, 0));
    assert_eq!(p.zone_counts(1)[1], 0);
    assert_eq!(
        p.show(&mut sessions[20], me, Pick::Zone(zones::ZONES), now)
            .unwrap_err(),
        ZonesError::NoSuchZone
    );
    // Người ở khu 0 không nhận tin di chuyển của người ở khu 2.
    drain(&mut sessions[0]);
    p.step(&sessions[20], Some((300, 100, 0, 1)), now + MOVE_EVERY);
    assert!(drain(&mut sessions[0]).is_empty());
}

#[tokio::test]
async fn a_camp_with_every_zone_taken_by_other_clans_has_no_room() {
    const CAMP: u16 = 26;
    let p = Arc::new(Presence::default());
    let now = Instant::now();
    let mut sessions = Vec::new();
    // Mỗi khu một sứ quân khác: hết khu trống.
    for z in 0..zones::ZONES {
        let id = i64::from(z) + 1;
        let clan = u32::from(z) + 1;
        let mut s = p.claim(id).await.unwrap();
        let (zone, _) = p
            .show(&mut s, info(id, "Lính", CAMP, 100), Pick::Camp(clan), now)
            .unwrap();
        assert_eq!(zone, z);
        sessions.push(s);
    }
    let late = i64::from(zones::ZONES) + 1;
    let (old, new) = (1, u32::from(zones::ZONES) + 1);
    // Sứ quân đã có khu vẫn vào được; sứ quân mới thì không, và không bị đẩy vào khu của người khác.
    assert!(p.camp_has_room(late, CAMP, old));
    assert!(!p.camp_has_room(late, CAMP, new));
    let mut s = p.claim(late).await.unwrap();
    assert_eq!(
        p.show(&mut s, info(late, "Lính", CAMP, 100), Pick::Camp(new), now)
            .unwrap_err(),
        ZonesError::CampFull
    );
    // Bản đồ khác không tính.
    assert!(p.camp_has_room(late, CAMP + 1, new));
    drop(sessions);
}

#[tokio::test]
async fn others_see_the_pet_on_entry_and_when_it_changes() {
    let p = Arc::new(Presence::default());
    let now = Instant::now();
    let mut a = p.claim(1).await.unwrap();
    show(&p, &mut a, info(1, "An", 1, 100), now);
    let mut b = p.claim(2).await.unwrap();
    let with_pet = PlayerInfo {
        look: Look {
            pet: 9300,
            ..Look::NONE
        },
        ..info(2, "Bình", 1, 200)
    };
    show(&p, &mut b, with_pet.clone(), now);
    let got = drain(&mut a);
    assert_eq!(got[0].1, with_pet.write(Writer::new()).0);
    assert_eq!(
        players_client::read_player(&mut Reader::new(&got[0].1)),
        Some(PlayerInfo { map: 0, ..with_pet })
    );

    let pet = Look {
        pet: 9302,
        ..Look::NONE
    };
    p.restyle(&b, pet);
    let got = drain(&mut a);
    assert_eq!(got.len(), 1);
    assert_eq!(got[0].0, s2c::PLAYER_LOOK);
    assert_eq!(players_client::player_look(&got[0].1), Some((2, pet)));
    assert_eq!(
        p.on_map(1).iter().find(|o| o.id == 2).map(|o| o.look.pet),
        Some(9302)
    );
}

#[tokio::test]
async fn others_see_the_gear_on_entry_and_when_it_changes() {
    let p = Arc::new(Presence::default());
    let now = Instant::now();
    let mut a = p.claim(1).await.unwrap();
    show(&p, &mut a, info(1, "An", 1, 100), now);
    let mut c = p.claim(3).await.unwrap();
    show(&p, &mut c, info(3, "Cường", 2, 100), now);
    let mut b = p.claim(2).await.unwrap();
    let dressed = Look {
        hat: 91100,
        clothing: 71300,
        weapon: 400700,
        wing: 130000,
        aura: 1,
        weapon_plus: 12,
        weapon_element: 4,
        hide_hat: true,
        pet: 9301,
        title: 723,
    };
    let me = PlayerInfo {
        look: dressed,
        ..info(2, "Bình", 1, 200)
    };
    show(&p, &mut b, me.clone(), now);
    let got = drain(&mut a);
    assert_eq!(
        players_client::player_enter(&got[0].1),
        Some(PlayerInfo { map: 0, ..me })
    );
    let tail = &got[0].1[got[0].1.len() - 27..];
    assert_eq!(
        tail,
        [
            0x24, 0x55, 0, 1, 0x63, 0xdc, 0, 1, 0x16, 0x84, 0, 6, 0x1d, 0x3c, 0, 1, 0xfb, 0xd0, 0,
            0, 0, 1, 12, 4, 1, 0x02, 0xd3
        ],
        "đuôi đồ: … ẩn nón, danh hiệu 723 (giao thức 13)"
    );

    let bare = Look {
        weapon: 0,
        weapon_plus: 0,
        weapon_element: -1,
        ..dressed
    };
    p.restyle(&b, bare);
    let got = drain(&mut a);
    assert_eq!(got.len(), 1);
    assert_eq!(got[0].0, s2c::PLAYER_LOOK);
    assert_eq!(players_client::player_look(&got[0].1), Some((2, bare)));
    assert_eq!(&got[0].1[got[0].1.len() - 5..], [0, 0xff, 1, 0x02, 0xd3]);
    assert!(drain(&mut c).is_empty());
    assert_eq!(
        p.on_map(1).iter().find(|o| o.id == 2).map(|o| o.look),
        Some(bare)
    );
}

#[tokio::test]
async fn others_see_the_hp_on_entry_and_when_it_changes() {
    let p = Arc::new(Presence::default());
    let now = Instant::now();
    let mut a = p.claim(1).await.unwrap();
    show(&p, &mut a, info(1, "An", 1, 100), now);
    let mut c = p.claim(3).await.unwrap();
    show(&p, &mut c, info(3, "Cường", 2, 100), now);
    let mut b = p.claim(2).await.unwrap();
    let me = PlayerInfo {
        hp: Hp {
            now: 12_345,
            max: 15_020,
        },
        ..info(2, "Bình", 1, 200)
    };
    show(&p, &mut b, me.clone(), now);
    let got = drain(&mut a);
    let seen = players_client::player_enter(&got[0].1).unwrap();
    assert_eq!(seen.hp, me.hp);

    let hurt = Hp {
        now: 9_876,
        max: 15_020,
    };
    p.tell_hp(&b, hurt);
    let got = drain(&mut a);
    assert_eq!(got.len(), 1);
    assert_eq!(got[0].0, s2c::PLAYER_HP);
    assert_eq!(players_client::player_hp(&got[0].1), Some((2, hurt)));
    assert!(drain(&mut c).is_empty(), "khu khác không nhận");
    assert!(drain(&mut b).is_empty(), "chính mình không nhận");

    // Người tới sau thấy máu mới trong danh sách.
    let mut d = p.claim(4).await.unwrap();
    let seen = show(&p, &mut d, info(4, "Dũng", 1, 300), now);
    assert_eq!(seen.iter().find(|o| o.id == 2).map(|o| o.hp), Some(hurt));
}

#[test]
fn hp_others_see_is_the_character_info_max_and_never_above_it() {
    let cat = Catalog::sample();
    let mut p = Player {
        character: character(1, "An", 1, 100),
        ..Default::default()
    };
    let max = stats::of(&cat, &p).max_hp;
    assert!(max > 0);
    p.character.hp = max / 2;
    assert_eq!(Hp::of(&cat, &p), Hp { now: max / 2, max });
    p.character.hp = max + 100;
    assert_eq!(Hp::of(&cat, &p), Hp { now: max, max });
}
