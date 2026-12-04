use super::*;
use game_core::common::Date;
use game_core::model::Character;
use game_storage::MemoryStore;

fn shared() -> Shared {
    Shared::with_today(Arc::new(MemoryStore::default()), || Date {
        year: 2026,
        month: 12,
        day: 5,
    })
    .with_catalog(Catalog::builtin())
}

fn peer() -> SocketAddr {
    "127.0.0.1:1".parse().unwrap()
}

/// Một người đứng ở Đấu Trường, có phiên trong `presence`.
async fn here(shared: &Shared, id: i64, name: &str, level: u16) -> (Conn, Player, PlayerInfo) {
    let p = Player {
        character: Character {
            id,
            name: name.into(),
            level,
            map: 29,
            x: 392,
            y: 544,
            ..Character::default()
        },
        ..Player::default()
    };
    let mut conn = Conn {
        character_id: Some(id),
        ..Conn::default()
    };
    assert!(presence::claim(shared, &mut conn, id).await);
    presence::join(shared, &mut conn, &p.character, None, None).unwrap();
    let info = shared.presence.info(id).unwrap();
    (conn, p, info)
}

fn duel_id(conn: &Conn) -> Option<u64> {
    conn.duel.as_ref().map(|l| l.duel.id)
}

#[tokio::test]
async fn crossing_invites_and_two_accepts_open_only_one_duel() {
    let sh = shared();
    let cat = sh.cat();
    let (mut ca, a, ai) = here(&sh, 1, "An", 30).await;
    let (mut cb, b, bi) = here(&sh, 2, "Bình", 20).await;
    let (mut cc, c, ci) = here(&sh, 3, "Cường", 25).await;
    let f = Flags::default();

    // B đồng ý lời mời của A.
    assert!(start(&sh, &mut cb, &cat, (&a, &ai), (&b, &bi), f).is_ok());
    let first = duel_id(&cb).unwrap();
    // Cùng lúc A đồng ý lời mời của B (chéo nhau): B đã trong trận.
    let r = start(&sh, &mut ca, &cat, (&b, &bi), (&a, &ai), f);
    assert!(matches!(r, Err(Clash::InviterBusy)));
    assert_eq!(duel_id(&ca), None);
    // A cũng mời C, C đồng ý sau B: A đã trong trận.
    let r = start(&sh, &mut cc, &cat, (&a, &ai), (&c, &ci), f);
    assert!(matches!(r, Err(Clash::InviterBusy)));
    assert_eq!(duel_id(&cc), None);
    // C mời B, B đồng ý khi đã ở trận với A: người đồng ý bận, trận cũ của B giữ nguyên.
    let r = start(&sh, &mut cb, &cat, (&c, &ci), (&b, &bi), f);
    assert!(matches!(r, Err(Clash::InviteeBusy)));
    assert_eq!(duel_id(&cb), Some(first));
    // A nhận đúng trận đó; C không có trận nào chờ.
    adopt(&sh, &mut ca).await;
    adopt(&sh, &mut cc).await;
    assert_eq!(duel_id(&ca), Some(first));
    assert_eq!(duel_id(&cc), None);
    let st = sh.duels.state();
    assert_eq!(st.fighting, HashSet::from([1, 2]));
    assert!(st.joining.is_empty());
}

#[tokio::test]
async fn an_inviter_leaving_the_game_gets_no_duel() {
    let sh = shared();
    let cat = sh.cat();
    let (mut ca, a, ai) = here(&sh, 1, "An", 30).await;
    let (mut cb, b, bi) = here(&sh, 2, "Bình", 20).await;
    let f = Flags::default();

    // A đang rời game (`abandon` xong, phiên còn trong `presence`): B đồng ý muộn thì không mở trận.
    abandon(&sh, &mut ca, peer()).await;
    let r = start(&sh, &mut cb, &cat, (&a, &ai), (&b, &bi), f);
    assert!(matches!(r, Err(Clash::InviterGone)));
    // Phiên đã bỏ.
    ca.session = None;
    left(&sh, 1);
    let r = start(&sh, &mut cb, &cat, (&a, &ai), (&b, &bi), f);
    assert!(matches!(r, Err(Clash::InviterGone)));
    assert_eq!(duel_id(&cb), None);
    let st = sh.duels.state();
    assert!(st.fighting.is_empty() && st.joining.is_empty() && st.leaving.is_empty());
}

#[tokio::test]
async fn leaving_before_adopting_surrenders_the_duel() {
    let sh = shared();
    let cat = sh.cat();
    let (mut ca, a, ai) = here(&sh, 1, "An", 30).await;
    let (mut cb, b, bi) = here(&sh, 2, "Bình", 20).await;

    assert!(start(&sh, &mut cb, &cat, (&a, &ai), (&b, &bi), Flags::default()).is_ok());
    // A rớt mạng trước khi vòng của kết nối A nhận trận (`adopt`).
    abandon(&sh, &mut ca, peer()).await;
    let l = cb.duel.as_ref().unwrap();
    assert!(*l.rx.borrow());
    assert!(l.duel.live().over);
    assert_eq!(l.duel.live().battle.result, Some(BattleResult::Fled));
    let st = sh.duels.state();
    assert!(st.fighting.is_empty() && st.joining.is_empty());
}
