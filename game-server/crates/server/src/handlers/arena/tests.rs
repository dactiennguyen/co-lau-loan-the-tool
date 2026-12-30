use super::*;
use game_core::common::Date;
use game_core::model::Character;
use game_storage::MemoryStore;

/// `Catalog::builtin()` với Đấu Trường xếp hạng theo số đo game gốc (`RankedRules::default()`: 3 trận một phiên, 15 trận
/// một tuần): world.toml mang số chủ game chọn (admin production 12/12), test cơ chế không đổi theo cấu hình.
fn measured() -> Catalog {
    let mut cat = Catalog::builtin();
    cat.arena.ranked = rk::RankedRules::default();
    cat
}

fn shared() -> Shared {
    Shared::with_today(Arc::new(MemoryStore::default()), || Date {
        year: 2026,
        month: 12,
        day: 5,
    })
    .with_catalog(measured())
}

fn peer() -> SocketAddr {
    "127.0.0.1:1".parse().unwrap()
}

/// Một người đứng ở Đấu Trường, có phiên trong `presence`.
async fn here(shared: &Shared, id: i64, name: &str, level: u16) -> (Conn, Player, PlayerInfo) {
    here_on(shared, id, name, level, 29).await
}

/// Một người đứng ở bản đồ `map`, có phiên trong `presence`.
async fn here_on(
    shared: &Shared,
    id: i64,
    name: &str,
    level: u16,
    map: u16,
) -> (Conn, Player, PlayerInfo) {
    let p = Player {
        character: Character {
            id,
            name: name.into(),
            level,
            map,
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
    presence::join(
        shared,
        &mut conn,
        &p.character,
        None,
        None,
        presence::Pick::Auto,
    )
    .unwrap();
    let info = shared.presence.info(id).unwrap();
    (conn, p, info)
}

/// Tài khoản và nhân vật `id` trong store (`store.player` đọc được), cấp `level`; mã phải đúng thứ tự tạo.
async fn stored(shared: &Shared, id: i64, name: &str, level: u16) {
    let user = format!("u{id}");
    shared
        .store
        .insert_account(game_core::model::Account {
            username: user.clone(),
            full_name: "Thử Đấu Trường".into(),
            birth_date: "2000-01-01".into(),
            email: format!("{user}@example.com"),
            salt: [1; 16],
            hash: [2; 32],
            iterations: 1,
            locked_until: None,
            lock_reason: None,
            clone: false,
            email_verified_at: None,
        })
        .await
        .unwrap();
    let c = Character {
        username: user,
        name: name.into(),
        element: 1,
        level,
        hp: 100,
        map: 29,
        ..Character::default()
    };
    assert_eq!(
        shared.store.insert_character(c, vec![]).await.unwrap().id,
        id
    );
}

/// Những người này đã báo danh (muốn được ghép).
fn want(shared: &Shared, ids: &[i64]) {
    let mut st = shared.duels.ranked.state();
    for id in ids {
        st.wish(*id);
    }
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
    assert!(start(&sh, Some(&mut cb), &cat, (&a, &ai), (&b, &bi), f, None).is_ok());
    let first = duel_id(&cb).unwrap();
    // Cùng lúc A đồng ý lời mời của B (chéo nhau): B đã trong trận.
    let r = start(&sh, Some(&mut ca), &cat, (&b, &bi), (&a, &ai), f, None);
    assert!(matches!(r, Err(Clash::InviterBusy)));
    assert_eq!(duel_id(&ca), None);
    // A cũng mời C, C đồng ý sau B: A đã trong trận.
    let r = start(&sh, Some(&mut cc), &cat, (&a, &ai), (&c, &ci), f, None);
    assert!(matches!(r, Err(Clash::InviterBusy)));
    assert_eq!(duel_id(&cc), None);
    // C mời B, B đồng ý khi đã ở trận với A: người đồng ý bận, trận cũ của B giữ nguyên.
    let r = start(&sh, Some(&mut cb), &cat, (&c, &ci), (&b, &bi), f, None);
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
    let r = start(&sh, Some(&mut cb), &cat, (&a, &ai), (&b, &bi), f, None);
    assert!(matches!(r, Err(Clash::InviterGone)));
    // Phiên đã bỏ.
    ca.session = None;
    left(&sh, 1);
    let r = start(&sh, Some(&mut cb), &cat, (&a, &ai), (&b, &bi), f, None);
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

    assert!(start(
        &sh,
        Some(&mut cb),
        &cat,
        (&a, &ai),
        (&b, &bi),
        Flags::default(),
        None
    )
    .is_ok());
    // A rớt mạng trước khi vòng của kết nối A nhận trận (`adopt`).
    abandon(&sh, &mut ca, peer()).await;
    let l = cb.duel.as_ref().unwrap();
    assert!(*l.rx.borrow());
    assert!(l.duel.live().over);
    assert_eq!(l.duel.live().battle.result, Some(BattleResult::Fled));
    let st = sh.duels.state();
    assert!(st.fighting.is_empty() && st.joining.is_empty());
}

/// Đồng hồ của `a_match_ending_just_before_close_pays_the_daily_mail_once`.
static CLOSE_CLOCK: std::sync::atomic::AtomicU64 = std::sync::atomic::AtomicU64::new(0);

fn close_clock() -> u64 {
    CLOSE_CLOCK.load(std::sync::atomic::Ordering::SeqCst)
}

/// Trận xếp hạng thứ 3 hết 10 ms trước lúc đóng, nhịp đóng phiên (`pay_session`) chạy lúc trận còn đang ghi điểm: thư thưởng
/// ngày vẫn tới, đúng một thư, dù `settle` hay `pay_session` lấy khoá ghi điểm trước.
#[tokio::test]
async fn a_match_ending_just_before_close_pays_the_daily_mail_once() {
    use std::sync::atomic::Ordering::SeqCst;
    // Thứ Hai 07/12/2026 20:00 giờ Việt Nam (phiên mặc định 20:00–20:45).
    const MON_20: u64 = 1_796_648_400_000;
    for settle_first in [true, false] {
        let sh = shared().with_clock(close_clock);
        let cat = sh.cat();
        let session = rk::window_at(&cat.arena.ranked, MON_20).unwrap();
        CLOSE_CLOCK.store(session.close - 10, SeqCst);
        let (mut ca, a, ai) = here(&sh, 1, "An", 40).await;
        let (_cb, b, bi) = here(&sh, 2, "Bình", 40).await;
        // Hai trận đã tính trong phiên: trận này là trận thứ 3.
        for (id, name) in [(1, "An"), (2, "Bình")] {
            let c = Character {
                username: format!("u{id}"),
                name: name.into(),
                level: 40,
                ..Character::default()
            };
            assert_eq!(sh.store.insert_character(c, vec![]).await.unwrap().id, id);
            let s = rk::Standing {
                week: rk::week_of(session.open),
                bracket: rk::Bracket::From30,
                points: 1000,
                best: 1000,
                best_at: session.open,
                day: session.day(),
                matches_day: 2,
                matches_week: 2,
                opponents: vec![],
            };
            sh.store.arena_save(id, s).await.unwrap();
        }
        let m = ranked::RankedMatch {
            bracket: rk::Bracket::From30,
            session,
            points: [1000, 1000],
            since: [session.open; 2],
        };
        want(&sh, &[1, 2]);
        // `run` đã mở phiên này: chỉ giờ quyết định "đã đóng".
        sh.duels.ranked.state().session = Some(session);
        let f = Flags::default();
        assert!(start(&sh, Some(&mut ca), &cat, (&a, &ai), (&b, &bi), f, Some(m)).is_ok());
        let duel = ca.duel.as_ref().unwrap().duel.clone();
        // Một trận khác đang ghi điểm: cả hai việc dưới đây xếp hàng chờ khoá, theo thứ tự gọi.
        let hold = sh.duels.ranked.results.lock().await;
        let settle = {
            let (sh, duel) = (sh.clone(), duel.clone());
            async move { ranked::settle(&sh, &duel, m, ranked::Outcome::Won(Side::Player), None).await }
        };
        let pay = {
            let (sh, cat) = (sh.clone(), cat.clone());
            async move { ranked::pay_session(&sh, &cat, session).await }
        };
        let wait = || tokio::time::sleep(std::time::Duration::from_millis(50));
        let (s, p) = if settle_first {
            // `settle` đọc giờ (trước lúc đóng) rồi chờ khoá; nhịp lúc đóng tới sau.
            let s = tokio::spawn(settle);
            wait().await;
            CLOSE_CLOCK.store(session.close, SeqCst);
            let p = tokio::spawn(pay);
            wait().await;
            (s, p)
        } else {
            CLOSE_CLOCK.store(session.close, SeqCst);
            let p = tokio::spawn(pay);
            wait().await;
            let s = tokio::spawn(settle);
            wait().await;
            (s, p)
        };
        drop(hold);
        s.await.unwrap();
        p.await.unwrap();
        for id in [1, 2] {
            let gifts = sh
                .store
                .mails(id, 50)
                .await
                .unwrap()
                .into_iter()
                .filter(|m| m.title == "Quà Đấu trường")
                .count();
            assert_eq!(gifts, 1, "settle_first={settle_first}, {id}");
        }
    }
}

/// Cặp không mở được trận (`start` từ chối: rời hàng, rời Đấu Trường, rời game): chỉ người còn online, còn ở Đấu Trường, còn
/// muốn được ghép (`wants`) và chưa đứng lại trong hàng mới về hàng.
#[tokio::test]
async fn a_failed_match_requeues_only_players_still_waiting_in_the_arena() {
    const MON_20: u64 = 1_796_648_400_000;
    let sh = shared();
    let cat = sh.cat();
    let session = rk::window_at(&cat.arena.ranked, MON_20).unwrap();
    for (id, name) in [(1, "An"), (2, "Bình"), (3, "Cường"), (4, "Dũng"), (5, "Em")] {
        stored(&sh, id, name, 40).await;
    }
    let _stay = here(&sh, 1, "An", 40).await;
    let _left = here(&sh, 2, "Bình", 40).await;
    let _away = here_on(&sh, 3, "Cường", 40, 1).await;
    let _again = here(&sh, 5, "Em", 40).await;
    let w = |id| rk::Waiting {
        id,
        bracket: rk::Bracket::From30,
        points: 1000,
        since: MON_20 + id as u64,
    };
    // Cả năm vừa được ghép (`matchmake`); Bình rời hàng giữa lúc đó; Em đã báo danh lại; Dũng (4) rời game.
    want(&sh, &[1, 2, 3, 4, 5]);
    ranked::forget(&sh, 2);
    ranked::forget(&sh, 4);
    sh.duels.ranked.state().queue.join(w(5));
    // Bình không còn muốn, Dũng không online, Bình lại một lần nữa: không cặp nào mở được.
    ranked::start_match(&sh, &cat, session, w(1), w(2)).await;
    ranked::start_match(&sh, &cat, session, w(3), w(4)).await;
    ranked::start_match(&sh, &cat, session, w(5), w(2)).await;
    let ids: Vec<i64> = sh
        .duels
        .ranked
        .state()
        .queue
        .waiting()
        .iter()
        .map(|w| w.id)
        .collect();
    assert_eq!(ids, [5, 1], "Em đứng sẵn, An về lại; không ai hai lần");
    assert!(sh.duels.state().running.is_empty());
    let st = sh.duels.ranked.state();
    assert!(!st.wants(3), "Cường đã rời Đấu Trường: thôi muốn được ghép");
    assert!(st.wants(1) && st.wants(5));
}

/// Nhân vật không còn trong database lúc mở trận: người đó thôi muốn được ghép, người kia về hàng ngay (giữ lúc vào hàng).
#[tokio::test]
async fn a_missing_character_stops_wanting_and_the_other_returns() {
    const MON_20: u64 = 1_796_648_400_000;
    let sh = shared();
    let cat = sh.cat();
    let session = rk::window_at(&cat.arena.ranked, MON_20).unwrap();
    stored(&sh, 1, "An", 40).await;
    let _a = here(&sh, 1, "An", 40).await;
    let _b = here(&sh, 6, "Mất", 40).await;
    want(&sh, &[1, 6]);
    let w = |id| rk::Waiting {
        id,
        bracket: rk::Bracket::From30,
        points: 1000,
        since: MON_20 + id as u64,
    };
    ranked::start_match(&sh, &cat, session, w(1), w(6)).await;
    {
        let st = sh.duels.ranked.state();
        let ids: Vec<(i64, u64)> = st.queue.waiting().iter().map(|w| (w.id, w.since)).collect();
        assert_eq!(ids, [(1, MON_20 + 1)]);
        assert!(!st.wants(6) && st.requeue.is_empty());
    }
    // Người còn lại đã rời Đấu Trường: không về hàng, thôi muốn được ghép.
    stored(&sh, 2, "Bình", 40).await;
    let _c = here_on(&sh, 2, "Bình", 40, 1).await;
    want(&sh, &[2, 6]);
    ranked::start_match(&sh, &cat, session, w(2), w(6)).await;
    let st = sh.duels.ranked.state();
    assert!(
        !st.wants(2) && !st.queue.contains(2),
        "Bình không còn ở Đấu Trường"
    );
}

/// Lên cấp sang bậc khác lúc đang chờ: nhịp ghép chuyển người đó sang hàng bậc mới (giữ lúc vào hàng, điểm bậc mới), và cặp đã
/// ghép theo bậc cũ thì không mở trận.
#[tokio::test]
async fn levelling_into_a_new_bracket_moves_the_queued_player() {
    let sh = shared().with_clock(cancel_clock);
    let cat = sh.cat();
    let now = cancel_clock();
    let session = rk::window_at(&cat.arena.ranked, now).unwrap();
    stored(&sh, 1, "An", 55).await;
    stored(&sh, 2, "Bình", 40).await;
    let _a = here(&sh, 1, "An", 55).await;
    let _b = here(&sh, 2, "Bình", 40).await;
    want(&sh, &[1, 2]);
    let w = |id, since| rk::Waiting {
        id,
        bracket: rk::Bracket::From30,
        points: 1000,
        since,
    };
    // Cặp ghép theo bậc cũ: không mở, cả hai về hàng.
    ranked::start_match(&sh, &cat, session, w(1, now - 5), w(2, now - 3)).await;
    assert!(sh.duels.state().running.is_empty());
    // Nhịp kế: An sang bậc 51-100, Bình ở lại; không ai ghép được với ai.
    ranked::tick(&sh, now).await;
    assert!(sh.duels.state().running.is_empty());
    let mut got: Vec<(i64, rk::Bracket, u64)> = sh
        .duels
        .ranked
        .state()
        .queue
        .waiting()
        .iter()
        .map(|w| (w.id, w.bracket, w.since))
        .collect();
    got.sort();
    assert_eq!(
        got,
        [
            (1, rk::Bracket::From51, now - 5),
            (2, rk::Bracket::From30, now - 3)
        ]
    );
}

/// Bên đã lên bậc khác từ lúc ghép: trận vẫn tính cho bên kia, còn dòng điểm bậc thật của bên đã lên không bị ghi đè bằng điểm
/// của bậc trận.
#[tokio::test]
async fn a_match_never_overwrites_a_standing_of_another_bracket() {
    let sh = shared().with_clock(cancel_clock);
    let cat = sh.cat();
    let session = rk::window_at(&cat.arena.ranked, cancel_clock()).unwrap();
    stored(&sh, 1, "An", 40).await;
    stored(&sh, 2, "Bình", 55).await;
    let real = rk::Standing {
        week: rk::week_of(session.open),
        bracket: rk::Bracket::From51,
        points: 1234,
        best: 1234,
        best_at: session.open,
        day: session.day(),
        matches_day: 1,
        matches_week: 4,
        opponents: vec![9],
    };
    sh.store.arena_save(2, real.clone()).await.unwrap();
    let (mut ca, a, ai) = here(&sh, 1, "An", 40).await;
    let (_cb, b, bi) = here(&sh, 2, "Bình", 55).await;
    want(&sh, &[1, 2]);
    let m = ranked::RankedMatch {
        bracket: rk::Bracket::From30,
        session,
        points: [1000, 1000],
        since: [session.open; 2],
    };
    assert!(start(
        &sh,
        Some(&mut ca),
        &cat,
        (&a, &ai),
        (&b, &bi),
        Flags::default(),
        Some(m)
    )
    .is_ok());
    let duel = ca.duel.as_ref().unwrap().duel.clone();
    duel.live().battle.result = Some(BattleResult::Won);
    finish(&sh, &duel, None).await;
    let s1 = sh.store.arena_standing(1).await.unwrap().unwrap();
    assert_eq!(
        (s1.bracket, s1.points, s1.matches_week),
        (rk::Bracket::From30, 1010, 1)
    );
    assert_eq!(sh.store.arena_standing(2).await.unwrap(), Some(real));
}

/// Xếp hạng tắt (hay đổi lịch) giữa phiên: `run` đã đóng phiên và trả thư; trận hết sau đó (giờ vẫn trước lúc đóng cũ) vẫn tự trả
/// thư thưởng ngày vì phiên của trận không còn là phiên đang mở.
#[tokio::test]
async fn a_match_ending_after_a_forced_close_pays_its_daily_mail() {
    let sh = shared().with_clock(cancel_clock);
    let cat = sh.cat();
    let session = rk::window_at(&cat.arena.ranked, cancel_clock()).unwrap();
    for (id, name) in [(1, "An"), (2, "Bình")] {
        stored(&sh, id, name, 40).await;
        let s = rk::Standing {
            week: rk::week_of(session.open),
            bracket: rk::Bracket::From30,
            points: 1000,
            best: 1000,
            best_at: session.open,
            day: session.day(),
            matches_day: 2,
            matches_week: 2,
            opponents: vec![],
        };
        sh.store.arena_save(id, s).await.unwrap();
    }
    let (mut ca, a, ai) = here(&sh, 1, "An", 40).await;
    let (_cb, b, bi) = here(&sh, 2, "Bình", 40).await;
    want(&sh, &[1, 2]);
    let m = ranked::RankedMatch {
        bracket: rk::Bracket::From30,
        session,
        points: [1000, 1000],
        since: [session.open; 2],
    };
    assert!(start(
        &sh,
        Some(&mut ca),
        &cat,
        (&a, &ai),
        (&b, &bi),
        Flags::default(),
        Some(m)
    )
    .is_ok());
    let duel = ca.duel.as_ref().unwrap().duel.clone();
    // `run` đã thấy phiên này (đang mở), rồi đóng nó sớm.
    sh.duels.ranked.state().session = Some(session);
    sh.duels.ranked.state().session = None;
    duel.live().battle.result = Some(BattleResult::Won);
    finish(&sh, &duel, None).await;
    for id in [1, 2] {
        let gifts = sh
            .store
            .mails(id, 50)
            .await
            .unwrap()
            .into_iter()
            .filter(|m| m.title == "Quà Đấu trường")
            .count();
        assert_eq!(gifts, 1, "{id}");
    }
}

/// Đồng hồ của `a_ranked_match_adopted_during_a_mob_fight_is_cancelled_without_points` (trong phiên thứ Hai).
static CANCEL_CLOCK: std::sync::atomic::AtomicU64 =
    std::sync::atomic::AtomicU64::new(1_796_648_400_000 + 60_000);

fn cancel_clock() -> u64 {
    CANCEL_CLOCK.load(std::sync::atomic::Ordering::SeqCst)
}

/// Trận xếp hạng server vừa ghép, một bên đã vào trận quái trước khi nhận (`adopt`): trận huỷ, không ai bị trừ hay được điểm,
/// không ghi trận; bên kia về lại hàng, bên bận thì không [Suy luận, project đặt].
#[tokio::test]
async fn a_ranked_match_adopted_during_a_mob_fight_is_cancelled_without_points() {
    let sh = shared().with_clock(cancel_clock);
    let cat = sh.cat();
    let session = rk::window_at(&cat.arena.ranked, cancel_clock()).unwrap();
    for (id, name) in [(1, "An"), (2, "Bình")] {
        let c = Character {
            username: format!("u{id}"),
            name: name.into(),
            level: 40,
            ..Character::default()
        };
        assert_eq!(sh.store.insert_character(c, vec![]).await.unwrap().id, id);
    }
    let (mut ca, a, ai) = here(&sh, 1, "An", 40).await;
    let (mut cb, b, bi) = here(&sh, 2, "Bình", 40).await;
    let m = ranked::RankedMatch {
        bracket: rk::Bracket::From30,
        session,
        points: [1000, 1000],
        since: [session.open + 5, session.open + 9],
    };
    want(&sh, &[1, 2]);
    let f = Flags {
        watch: true,
        no_skills: false,
    };
    assert!(start(&sh, None, &cat, (&a, &ai), (&b, &bi), f, Some(m)).is_ok());
    let duel = sh.duels.state().joining.get(&2).unwrap().duel.clone();
    // Bình vừa vào trận quái giữa lúc ghép và lúc kết nối nhận trận.
    cb.fight = Some(crate::session::Fight {
        battle: duel.live().battle.clone(),
        deadline: None,
        turn: Duration::from_secs(30),
        seq: 0,
        boss: None,
        map_boss: None,
        zone: 0,
        started: Instant::now(),
        ready: None,
        reacts: Vec::new(),
        floors: Vec::new(),
        shown: 0,
        floor: 0,
        raid: None,
        trial: None,
    });
    adopt(&sh, &mut ca).await;
    adopt(&sh, &mut cb).await;
    assert!(duel.live().over);
    assert!(cb.duel.is_none());
    assert!(
        *ca.duel.as_ref().unwrap().rx.borrow(),
        "kết nối của An thấy trận hết"
    );
    {
        let st = sh.duels.state();
        assert!(st.fighting.is_empty() && st.joining.is_empty() && st.running.is_empty());
    }
    // Không điểm, không trận: không ai có dòng điểm tuần.
    for id in [1, 2] {
        assert_eq!(sh.store.arena_standing(id).await.unwrap(), None);
    }
    let st = sh.duels.ranked.state();
    let ids: Vec<(i64, u64)> = st.queue.waiting().iter().map(|w| (w.id, w.since)).collect();
    assert_eq!(
        ids,
        [(1, session.open + 5)],
        "An về hàng giữ lúc vào hàng cũ, Bình (đang đánh quái) thì không"
    );
    assert!(!st.wants(2), "Bình ra khỏi hàng");
}

/// Gói ArenaSignup khi Đấu Trường tắt (`arena.map` = 0) mà lịch xếp hạng vẫn có, đang trong giờ phiên: báo "chưa mở", không
/// vào hàng [project đặt].
#[tokio::test]
async fn signup_is_refused_while_the_arena_is_off() {
    let mut off = measured();
    off.arena.map = 0;
    let sh = shared().with_catalog(off).with_clock(cancel_clock);
    let (mut ca, _, _) = here(&sh, 1, "An", 40).await;
    let mut out: Vec<u8> = Vec::new();
    ranked::signup(&mut out, &sh, &mut ca, peer())
        .await
        .unwrap();
    let text = String::from_utf8_lossy(&out);
    assert!(text.contains("chức năng này chưa mở"), "{text}");
    assert!(sh.duels.ranked.state().queue.waiting().is_empty());
    // Gói ArenaSignup: "chưa mở" trước cả điều kiện đứng ở Đấu Trường (đứng ở M29, Đấu Trường tắt là bản đồ 0).
    ca.pos = Some(crate::session::Pos::arrive(29, 392, 544));
    let mut out: Vec<u8> = Vec::new();
    ranked::packet(&mut out, &sh, &mut ca, peer(), c2s::ARENA_SIGNUP, &[])
        .await
        .unwrap();
    let text = String::from_utf8_lossy(&out);
    assert!(text.contains("chức năng này chưa mở"), "{text}");
}

/// Đồng hồ của `catch_up_waits_for_ranked_to_be_on`: sau lúc đóng phiên thứ Hai.
static CATCH_CLOCK: std::sync::atomic::AtomicU64 =
    std::sync::atomic::AtomicU64::new(1_796_648_400_000 + 50 * 60_000);

fn catch_clock() -> u64 {
    CATCH_CLOCK.load(std::sync::atomic::Ordering::SeqCst)
}

/// Server lên lúc xếp hạng tắt: nhịp đầu không trả bù và không đánh dấu đã trả; bật lại thì nhịp kế trả thư còn sót.
#[tokio::test]
async fn catch_up_waits_for_ranked_to_be_on() {
    const MON_20: u64 = 1_796_648_400_000;
    let mut off = measured();
    off.arena.ranked.days.clear();
    let sh = shared().with_catalog(off).with_clock(catch_clock);
    let c = Character {
        username: "u1".into(),
        name: "An".into(),
        level: 40,
        ..Character::default()
    };
    assert_eq!(sh.store.insert_character(c, vec![]).await.unwrap().id, 1);
    let s = rk::Standing {
        week: rk::week_of(MON_20),
        bracket: rk::Bracket::From30,
        points: 1010,
        best: 1010,
        best_at: MON_20 + 60_000,
        day: rk::vn_day(MON_20),
        matches_day: 3,
        matches_week: 3,
        opponents: vec![],
    };
    sh.store.arena_save(1, s).await.unwrap();
    let gifts = |sh: Shared| async move {
        sh.store
            .mails(1, 50)
            .await
            .unwrap()
            .iter()
            .filter(|m| m.title == "Quà Đấu trường")
            .count()
    };
    ranked::tick(&sh, catch_clock()).await;
    assert_eq!(gifts(sh.clone()).await, 0);
    sh.catalog.replace(measured(), "arena");
    ranked::tick(&sh, catch_clock()).await;
    assert_eq!(gifts(sh.clone()).await, 1, "bật lại: trả bù phiên thứ Hai");
    ranked::tick(&sh, catch_clock()).await;
    assert_eq!(gifts(sh.clone()).await, 1, "chỉ một lần");
}

/// Trận xếp hạng không mở cho người vừa vào trận quái giữa lúc ghép và lúc mở (kiểm `presence.battle` ngay trước khi gửi
/// DuelStart): không ai nhận gì, `start_match` đưa hai người về hàng.
#[tokio::test]
async fn a_ranked_match_is_not_opened_for_a_player_in_a_mob_fight() {
    const MON_20: u64 = 1_796_648_400_000;
    let sh = shared();
    let cat = sh.cat();
    let session = rk::window_at(&cat.arena.ranked, MON_20).unwrap();
    let (_ca, a, ai) = here(&sh, 1, "An", 40).await;
    let (mut cb, b, bi) = here(&sh, 2, "Bình", 40).await;
    // Một trận khiêu chiến tự do khác chỉ để có `Battle` cho trận quái giả của Bình.
    let (_cc, c, ci) = here(&sh, 3, "Cường", 40).await;
    let (_cd, d, di) = here(&sh, 4, "Dũng", 40).await;
    let f = Flags::default();
    assert!(start(&sh, None, &cat, (&c, &ci), (&d, &di), f, None).is_ok());
    let battle = sh
        .duels
        .state()
        .joining
        .get(&3)
        .unwrap()
        .duel
        .live()
        .battle
        .clone();
    cb.fight = Some(crate::session::Fight {
        battle,
        deadline: None,
        turn: Duration::from_secs(30),
        seq: 0,
        boss: None,
        map_boss: None,
        zone: 0,
        started: Instant::now(),
        ready: None,
        reacts: Vec::new(),
        floors: Vec::new(),
        shown: 0,
        floor: 0,
        raid: None,
        trial: None,
    });
    presence::update(&sh, &mut cb, None, None, None);
    let m = ranked::RankedMatch {
        bracket: rk::Bracket::From30,
        session,
        points: [1000, 1000],
        since: [session.open; 2],
    };
    want(&sh, &[1, 2]);
    let r = start(&sh, None, &cat, (&a, &ai), (&b, &bi), f, Some(m));
    assert!(matches!(r, Err(Clash::InviteeBusy)));
    let st = sh.duels.state();
    assert!(!st.fighting.contains(&1) && !st.fighting.contains(&2));
    assert!(!st.joining.contains_key(&1));
}

/// Rời game (`forget`) bỏ người khỏi `wants` dù họ đang ở đâu; đăng xuất thường không có gì để bỏ.
#[tokio::test]
async fn logout_clears_the_wish_to_be_matched() {
    let sh = shared();
    let _ = here(&sh, 1, "An", 40).await;
    assert!(!ranked::forget(&sh, 1));
    want(&sh, &[1]);
    sh.duels.ranked.state().requeue.push(ranked::Rejoin {
        id: 1,
        at: 0,
        since: None,
    });
    assert!(ranked::forget(&sh, 1));
    let st = sh.duels.ranked.state();
    assert!(st.nobody_wants() && st.requeue.is_empty() && st.queue.waiting().is_empty());
}

/// Rời hàng ngay sau khi được ghép (cặp đã ra khỏi hàng, trận chưa mở): `start` kiểm `wants` dưới khoá trận và không mở; người
/// kia về hàng với lúc vào hàng cũ (`back`).
#[tokio::test]
async fn leaving_right_after_pairing_opens_no_match() {
    const MON_20: u64 = 1_796_648_400_000;
    let sh = shared();
    let cat = sh.cat();
    let session = rk::window_at(&cat.arena.ranked, MON_20).unwrap();
    let (_ca, a, ai) = here(&sh, 1, "An", 40).await;
    let (_cb, b, bi) = here(&sh, 2, "Bình", 40).await;
    want(&sh, &[1, 2]);
    ranked::forget(&sh, 2);
    let m = ranked::RankedMatch {
        bracket: rk::Bracket::From30,
        session,
        points: [1000, 1000],
        since: [MON_20 + 1, MON_20 + 2],
    };
    let r = start(
        &sh,
        None,
        &cat,
        (&a, &ai),
        (&b, &bi),
        Flags::default(),
        Some(m),
    );
    assert!(matches!(r, Err(Clash::InviteeGone)));
    {
        let st = sh.duels.state();
        assert!(st.fighting.is_empty() && st.joining.is_empty() && st.running.is_empty());
    }
    let w = |id, since| rk::Waiting {
        id,
        bracket: rk::Bracket::From30,
        points: 1000,
        since,
    };
    ranked::back(&sh, &cat, &[w(1, MON_20 + 1), w(2, MON_20 + 2)]);
    let ids: Vec<(i64, u64)> = sh
        .duels
        .ranked
        .state()
        .queue
        .waiting()
        .iter()
        .map(|w| (w.id, w.since))
        .collect();
    assert_eq!(ids, [(1, MON_20 + 1)]);
    // Người rời Đấu Trường sau khi được ghép cũng không được mở trận.
    want(&sh, &[2]);
    let (_cc, c, ci) = here_on(&sh, 3, "Cường", 40, 1).await;
    want(&sh, &[3]);
    let r = start(
        &sh,
        None,
        &cat,
        (&b, &bi),
        (&c, &ci),
        Flags::default(),
        Some(m),
    );
    assert!(matches!(r, Err(Clash::InviteeGone)));
}

/// Rời hàng giữa lúc trận đã nhả hai người (`release`) và lúc ghi điểm (`settle`): hết trận không tự vào lại hàng; người kia
/// vẫn vào lại.
#[tokio::test]
async fn leaving_before_settle_is_not_requeued() {
    let sh = shared().with_clock(cancel_clock);
    let cat = sh.cat();
    let session = rk::window_at(&cat.arena.ranked, cancel_clock()).unwrap();
    let (mut ca, a, ai) = here(&sh, 1, "An", 40).await;
    let (_cb, b, bi) = here(&sh, 2, "Bình", 40).await;
    want(&sh, &[1, 2]);
    let m = ranked::RankedMatch {
        bracket: rk::Bracket::From30,
        session,
        points: [1000, 1000],
        since: [session.open; 2],
    };
    let f = Flags::default();
    assert!(start(&sh, Some(&mut ca), &cat, (&a, &ai), (&b, &bi), f, Some(m)).is_ok());
    let duel = ca.duel.as_ref().unwrap().duel.clone();
    release(&sh, &duel, &[]);
    assert!(ranked::forget(&sh, 1));
    ranked::settle(&sh, &duel, m, ranked::Outcome::Won(Side::Player), None).await;
    let st = sh.duels.ranked.state();
    let ids: Vec<i64> = st.requeue.iter().map(|r| r.id).collect();
    assert_eq!(ids, [2]);
}

/// RankingTab của tab Đấu Trường (7–10) khi Đấu Trường tắt: như tab không có ("Không thể thực hiện"), không gửi RankingList.
#[tokio::test]
async fn arena_ranking_tabs_are_refused_while_the_arena_is_off() {
    let mut off = measured();
    off.arena.map = 0;
    let sh = shared().with_catalog(off).with_clock(cancel_clock);
    let (mut ca, _, _) = here(&sh, 1, "An", 40).await;
    for tab in 7..=10u8 {
        let mut out: Vec<u8> = Vec::new();
        crate::handlers::ranking::packet(&mut out, &sh, &mut ca, peer(), c2s::RANKING_TAB, &[tab])
            .await
            .unwrap();
        let text = String::from_utf8_lossy(&out);
        assert!(text.contains("Không thể thực hiện"), "tab {tab}: {text}");
    }
}

/// Nước cuối vừa cho bàn cờ kết quả (thắng thường) thì hết giờ lượt không bỏ lượt, không đếm lượt lỡ; dù `Live::forfeit` đã
/// có (lượt lỡ thứ 3 tới cùng lúc), `finish` chốt kết quả bàn cờ: thắng thường, cả hai tính trận, Elo ±10.
#[tokio::test]
async fn a_board_win_racing_the_third_missed_turn_is_scored_as_a_normal_win() {
    let sh = shared().with_clock(cancel_clock);
    let cat = sh.cat();
    let session = rk::window_at(&cat.arena.ranked, cancel_clock()).unwrap();
    for (id, name) in [(1, "An"), (2, "Bình")] {
        let c = Character {
            username: format!("u{id}"),
            name: name.into(),
            level: 40,
            ..Character::default()
        };
        assert_eq!(sh.store.insert_character(c, vec![]).await.unwrap().id, id);
    }
    let (mut ca, a, ai) = here(&sh, 1, "An", 40).await;
    let (_cb, b, bi) = here(&sh, 2, "Bình", 40).await;
    want(&sh, &[1, 2]);
    let m = ranked::RankedMatch {
        bracket: rk::Bracket::From30,
        session,
        points: [1000, 1000],
        since: [session.open; 2],
    };
    assert!(start(
        &sh,
        Some(&mut ca),
        &cat,
        (&a, &ai),
        (&b, &bi),
        Flags::default(),
        Some(m)
    )
    .is_ok());
    let duel = ca.duel.as_ref().unwrap().duel.clone();
    {
        let mut live = duel.live();
        live.battle.result = Some(BattleResult::Won);
        live.deadline = Instant::now().checked_sub(Duration::from_secs(1));
    }
    timeout(&sh, &ca).await;
    {
        let live = duel.live();
        assert_eq!(
            (live.seq, live.missed),
            (0, [0, 0]),
            "không bỏ lượt sau khi đã có kết quả"
        );
        assert!(!live.over);
    }
    // Lượt lỡ thứ 3 của bên thắng đã ghi trước đó (cùng lúc với nước cuối).
    duel.live().forfeit = Some(Side::Player);
    finish(&sh, &duel, None).await;
    let s1 = sh.store.arena_standing(1).await.unwrap().unwrap();
    let s2 = sh.store.arena_standing(2).await.unwrap().unwrap();
    assert_eq!((s1.points, s1.matches_week), (1010, 1));
    assert_eq!((s2.points, s2.matches_week), (990, 1));
}

/// Sửa lịch giữa phiên (phiên mới vẫn phủ lúc này, chồng lên phiên cũ, cùng ngày): nhận làm phiên hiện tại, không đóng, không trả
/// thư sớm; đóng thật lúc hết phiên mới, đúng một thư (khoá theo ngày của phiên, nên trả lại cho phiên cũ cũng không gửi thêm).
#[tokio::test]
async fn a_schedule_edit_mid_session_does_not_close_or_pay_twice() {
    const MON_20: u64 = 1_796_648_400_000;
    const MIN: u64 = 60_000;
    let sh = shared();
    let old = rk::window_at(&sh.cat().arena.ranked, MON_20 + MIN).unwrap();
    stored(&sh, 1, "An", 40).await;
    let s = rk::Standing {
        week: rk::week_of(old.open),
        bracket: rk::Bracket::From30,
        points: 1010,
        best: 1010,
        best_at: old.open,
        day: old.day(),
        matches_day: 3,
        matches_week: 3,
        opponents: vec![],
    };
    sh.store.arena_save(1, s).await.unwrap();
    let gifts = |sh: Shared| async move {
        sh.store
            .mails(1, 50)
            .await
            .unwrap()
            .iter()
            .filter(|m| m.title == "Quà Đấu trường")
            .count()
    };
    ranked::tick(&sh, MON_20 + MIN).await;
    assert_eq!(sh.duels.ranked.state().session, Some(old));
    // Phiên dài thêm 15 phút, sửa lúc 20:30.
    let mut longer = measured();
    longer.arena.ranked.minutes += 15;
    sh.catalog.replace(longer, "arena");
    let new = rk::window_at(&sh.cat().arena.ranked, MON_20 + 30 * MIN).unwrap();
    assert_ne!(new, old);
    ranked::tick(&sh, MON_20 + 30 * MIN).await;
    assert_eq!(sh.duels.ranked.state().session, Some(new), "nhận phiên mới");
    assert_eq!(gifts(sh.clone()).await, 0, "không đóng, không trả sớm");
    // 20:50: phiên cũ đã qua giờ đóng nhưng phiên mới chưa.
    ranked::tick(&sh, MON_20 + 50 * MIN).await;
    assert_eq!(gifts(sh.clone()).await, 0);
    ranked::tick(&sh, new.close).await;
    assert_eq!(sh.duels.ranked.state().session, None);
    assert_eq!(gifts(sh.clone()).await, 1);
    ranked::pay_session(&sh, &sh.cat(), old).await;
    assert_eq!(
        gifts(sh.clone()).await,
        1,
        "khoá thư theo ngày: không gửi lần hai"
    );
}

/// Bên bỏ trận báo danh lại trong lúc ghi điểm (sau lúc trận hết): lần báo danh mới được giữ, vẫn trong hàng. Không báo danh lại
/// thì ra khỏi `wants`, hàng chờ và chỗ chờ tự vào lại cùng lúc.
#[tokio::test]
async fn a_leaver_signing_up_again_during_settle_stays_queued() {
    for again in [true, false] {
        let sh = shared().with_clock(cancel_clock);
        let cat = sh.cat();
        let session = rk::window_at(&cat.arena.ranked, cancel_clock()).unwrap();
        let (mut ca, a, ai) = here(&sh, 1, "An", 40).await;
        let (_cb, b, bi) = here(&sh, 2, "Bình", 40).await;
        want(&sh, &[1, 2]);
        let m = ranked::RankedMatch {
            bracket: rk::Bracket::From30,
            session,
            points: [1000, 1000],
            since: [session.open; 2],
        };
        let f = Flags::default();
        assert!(start(&sh, Some(&mut ca), &cat, (&a, &ai), (&b, &bi), f, Some(m)).is_ok());
        let duel = ca.duel.as_ref().unwrap().duel.clone();
        release(&sh, &duel, &[]);
        // Lúc trận hết (`finish`): lần báo danh của bên bỏ.
        let wish = sh.duels.ranked.state().wish_of(1);
        let joined = rk::Waiting {
            id: 1,
            bracket: rk::Bracket::From30,
            points: 990,
            since: cancel_clock(),
        };
        {
            let mut st = sh.duels.ranked.state();
            if again {
                // Báo danh lại (như `signup`) trong lúc `settle` còn chờ ghi điểm.
                st.wish(1);
            }
            // Chỗ trong hàng và chỗ chờ tự vào lại của bên bỏ (lần báo danh mới, hay còn sót của lần cũ).
            st.queue.join(joined);
            st.requeue.push(ranked::Rejoin {
                id: 1,
                at: cancel_clock(),
                since: None,
            });
        }
        let out = ranked::Outcome::Quit(Side::Player);
        ranked::settle(&sh, &duel, m, out, wish).await;
        let st = sh.duels.ranked.state();
        assert_eq!(st.wants(1), again, "báo danh lại: {again}");
        assert_eq!(st.queue.contains(1), again);
        assert_eq!(st.requeue.iter().any(|r| r.id == 1), again);
        assert!(st.wants(2), "bên ở lại vẫn muốn được ghép");
    }
}

/// Lỗi database lúc đóng phiên (đọc điểm để trả thư): phiên vào danh sách thử lại, nhịp sau `RETRY_MS` trả đủ thư; quá
/// `rk::CATCH_UP_DAYS` ngày thì bỏ. Trả bù lúc server lên cũng vậy.
#[tokio::test]
async fn daily_mails_are_retried_after_a_database_error() {
    use std::sync::atomic::Ordering::SeqCst;
    const MON_20: u64 = 1_796_648_400_000;
    const MIN: u64 = 60_000;
    const DAY: u64 = 24 * 60 * MIN;
    for case in ["close", "catch_up", "too_old"] {
        let store = Arc::new(MemoryStore::default());
        let sh = Shared::with_today(store.clone(), || Date {
            year: 2026,
            month: 12,
            day: 7,
        })
        .with_catalog(measured());
        let session = rk::window_at(&sh.cat().arena.ranked, MON_20 + MIN).unwrap();
        stored(&sh, 1, "An", 40).await;
        let s = rk::Standing {
            week: rk::week_of(session.open),
            bracket: rk::Bracket::From30,
            points: 1010,
            best: 1010,
            best_at: session.open,
            day: session.day(),
            matches_day: 3,
            matches_week: 3,
            opponents: vec![],
        };
        sh.store.arena_save(1, s).await.unwrap();
        let gifts = |sh: Shared| async move {
            sh.store
                .mails(1, 50)
                .await
                .unwrap()
                .iter()
                .filter(|m| m.title == "Quà Đấu trường")
                .count()
        };
        if case != "catch_up" {
            ranked::tick(&sh, MON_20 + MIN).await;
        }
        store.fail_arena_entries.store(true, SeqCst);
        // Đóng phiên (hay nhịp đầu sau khi server lên lại, phiên đã đóng): không đọc được điểm.
        ranked::tick(&sh, session.close).await;
        assert_eq!(gifts(sh.clone()).await, 0, "{case}");
        let owed: Vec<rk::Window> = sh
            .duels
            .ranked
            .state()
            .unpaid
            .iter()
            .map(|u| u.session)
            .collect();
        // Trả bù: mọi phiên đóng trong 7 ngày đều chưa trả được, phiên này là phiên cuối.
        assert_eq!(owed.last(), Some(&session), "{case}: phiên chờ trả lại");
        assert_eq!(owed.len() == 1, case != "catch_up", "{case}");
        store.fail_arena_entries.store(false, SeqCst);
        if case == "too_old" {
            ranked::tick(&sh, session.close + 7 * DAY).await;
            assert_eq!(gifts(sh.clone()).await, 0, "quá 7 ngày: bỏ");
            assert!(sh.duels.ranked.state().unpaid.is_empty());
            continue;
        }
        // Chưa tới lúc thử lại.
        ranked::tick(&sh, session.close + 1).await;
        assert_eq!(gifts(sh.clone()).await, 0, "{case}");
        ranked::tick(&sh, session.close + ranked::RETRY_MS).await;
        assert_eq!(gifts(sh.clone()).await, 1, "{case}: trả lại được");
        assert!(sh.duels.ranked.state().unpaid.is_empty(), "{case}");
        ranked::tick(&sh, session.close + 2 * ranked::RETRY_MS).await;
        assert_eq!(gifts(sh.clone()).await, 1, "{case}: không gửi hai lần");
    }
}

/// Thưởng tuần: phiên cuối tuần (thứ Bảy theo lịch mặc định) đóng mà còn trận xếp hạng của phiên đó đang đánh thì chờ trận hết
/// mới trả; lỗi database lúc đọc điểm thì thử lại sau `RETRY_MS`; trả xong ghi tuần đã trả, nhịp sau không gửi lại.
#[tokio::test]
async fn weekly_mails_wait_for_running_matches_and_retry_after_a_database_error() {
    use std::sync::atomic::Ordering::SeqCst;
    const MIN: u64 = 60_000;
    // Thứ Bảy 12/12/2026 20:00 giờ Việt Nam.
    const SAT_20: u64 = 1_796_648_400_000 + 5 * 24 * 60 * MIN;
    let store = Arc::new(MemoryStore::default());
    let sh = Shared::with_today(store.clone(), || Date {
        year: 2026,
        month: 12,
        day: 12,
    })
    .with_catalog(measured());
    let cat = sh.cat();
    let session = rk::window_at(&cat.arena.ranked, SAT_20 + MIN).unwrap();
    assert!(rk::last_of_week(&cat.arena.ranked, session));
    stored(&sh, 1, "An", 40).await;
    stored(&sh, 2, "Bình", 40).await;
    for (id, best) in [(1, 1100), (2, 1050)] {
        let s = rk::Standing {
            week: rk::week_of(session.open),
            bracket: rk::Bracket::From30,
            points: best,
            best,
            best_at: session.open,
            day: 0,
            matches_day: 0,
            matches_week: 15,
            opponents: vec![10, 11, 12, 13, 14],
        };
        sh.store.arena_save(id, s).await.unwrap();
    }
    let weekly = |id: i64| {
        let sh = sh.clone();
        async move {
            sh.store
                .mails(id, 50)
                .await
                .unwrap()
                .into_iter()
                .filter(|m| m.title == "Thưởng tuần Đấu trường")
                .collect::<Vec<_>>()
        }
    };
    // Một trận xếp hạng của phiên thứ Bảy còn đang đánh lúc đóng.
    let (mut ca, a, ai) = here(&sh, 3, "Cường", 40).await;
    let (_cb, b, bi) = here(&sh, 4, "Dũng", 40).await;
    want(&sh, &[3, 4]);
    let m = ranked::RankedMatch {
        bracket: rk::Bracket::From30,
        session,
        points: [1000, 1000],
        since: [session.open; 2],
    };
    assert!(start(
        &sh,
        Some(&mut ca),
        &cat,
        (&a, &ai),
        (&b, &bi),
        Flags::default(),
        Some(m)
    )
    .is_ok());
    let duel = ca.duel.as_ref().unwrap().duel.clone();
    ranked::tick(&sh, SAT_20 + MIN).await;
    ranked::tick(&sh, session.close).await;
    ranked::tick(&sh, session.close + ranked::RETRY_MS).await;
    assert!(weekly(1).await.is_empty(), "trận của phiên còn đánh: chờ");
    release(&sh, &duel, &[]);
    store.fail_arena_entries.store(true, SeqCst);
    ranked::tick(&sh, session.close + 2 * ranked::RETRY_MS).await;
    assert!(weekly(1).await.is_empty(), "lỗi database: chưa trả");
    store.fail_arena_entries.store(false, SeqCst);
    ranked::tick(&sh, session.close + 2 * ranked::RETRY_MS + 1).await;
    assert!(weekly(1).await.is_empty(), "chưa tới lúc thử lại");
    ranked::tick(&sh, session.close + 3 * ranked::RETRY_MS).await;
    let m1 = weekly(1).await;
    assert_eq!(m1.len(), 1, "trả lại được");
    // Hai người được xếp hạng: hạng 1, 2 đều nhận Xu (bậc ít người vẫn là Xu).
    assert_eq!(m1[0].xu, 30_000);
    let m2 = weekly(2).await;
    assert_eq!(m2[0].xu, 25_000);
    assert!(sh
        .store
        .arena_week_paid(rk::week_of(session.open))
        .await
        .unwrap());
    assert!(sh.duels.ranked.state().unpaid_weeks.is_empty());
    ranked::tick(&sh, session.close + 4 * ranked::RETRY_MS).await;
    assert_eq!(weekly(1).await.len(), 1, "không gửi hai lần");
}

/// Hai người được xếp hạng tuần của phiên `session` (15 trận, 5 đối thủ), bậc 30-50.
async fn weekly_pair(sh: &Shared, session: rk::Window) {
    stored(sh, 1, "An", 40).await;
    stored(sh, 2, "Bình", 40).await;
    for (id, best) in [(1, 1100), (2, 1050)] {
        let s = rk::Standing {
            week: rk::week_of(session.open),
            bracket: rk::Bracket::From30,
            points: best,
            best,
            best_at: session.open,
            day: 0,
            matches_day: 0,
            matches_week: 15,
            opponents: vec![10, 11, 12, 13, 14],
        };
        sh.store.arena_save(id, s).await.unwrap();
    }
}

async fn weekly_mails(sh: &Shared, id: i64) -> usize {
    sh.store
        .mails(id, 50)
        .await
        .unwrap()
        .iter()
        .filter(|m| m.title == "Thưởng tuần Đấu trường")
        .count()
}

/// Trận cuối của tuần đã ra khỏi `running` (`release`) mà chưa ghi điểm (`settle` còn đọc bậc, chờ khoá `results`): thưởng
/// tuần chưa trả, trả ngay sau khi trận ghi xong.
#[tokio::test]
async fn weekly_mails_wait_for_a_match_released_but_not_yet_saved() {
    const MIN: u64 = 60_000;
    const SAT_20: u64 = 1_796_648_400_000 + 5 * 24 * 60 * MIN;
    let sh = Shared::with_today(Arc::new(MemoryStore::default()), || Date {
        year: 2026,
        month: 12,
        day: 12,
    })
    .with_catalog(measured());
    let cat = sh.cat();
    let session = rk::window_at(&cat.arena.ranked, SAT_20 + MIN).unwrap();
    let week = rk::week_of(session.open);
    weekly_pair(&sh, session).await;
    let (mut ca, a, ai) = here(&sh, 3, "Cường", 40).await;
    let (_cb, b, bi) = here(&sh, 4, "Dũng", 40).await;
    want(&sh, &[3, 4]);
    let m = ranked::RankedMatch {
        bracket: rk::Bracket::From30,
        session,
        points: [1000, 1000],
        since: [session.open; 2],
    };
    assert!(start(
        &sh,
        Some(&mut ca),
        &cat,
        (&a, &ai),
        (&b, &bi),
        Flags::default(),
        Some(m)
    )
    .is_ok());
    let duel = ca.duel.as_ref().unwrap().duel.clone();
    // Phiên còn mở: chưa trả.
    ranked::tick(&sh, SAT_20 + MIN).await;
    assert_eq!(
        ranked::pay_week(&sh, &cat, week).await,
        (0, false),
        "phiên đang mở"
    );
    ranked::tick(&sh, session.close).await;
    // Như `finish`: đánh dấu đang ghi điểm rồi mới bỏ khỏi `running`.
    let settling = ranked::Settling::start(&sh, m);
    release(&sh, &duel, &[]);
    assert_eq!(
        ranked::pay_week(&sh, &cat, week).await,
        (0, false),
        "trận chưa ghi điểm"
    );
    assert_eq!(weekly_mails(&sh, 1).await, 0);
    assert!(!sh.store.arena_week_paid(week).await.unwrap());
    drop(settling);
    assert_eq!(ranked::pay_week(&sh, &cat, week).await, (2, true));
    assert_eq!(weekly_mails(&sh, 1).await, 1);
    // Gọi lại (thử lại, tuần hết): dấu tuần đã trả, không gửi lần hai.
    assert_eq!(ranked::pay_week(&sh, &cat, week).await, (0, true));
    assert_eq!(weekly_mails(&sh, 1).await, 1);
}

/// Lịch sửa giữa tuần làm phiên cuối không còn đóng lần nào (server không thấy phiên thứ Bảy): tuần vẫn được trả lúc hết tuần
/// (00:00 thứ Hai), một lần.
#[tokio::test]
async fn a_week_whose_last_session_never_closes_is_paid_when_the_week_ends() {
    const MIN: u64 = 60_000;
    const DAY: u64 = 24 * 60 * MIN;
    const MON_20: u64 = 1_796_648_400_000;
    let sh = Shared::with_today(Arc::new(MemoryStore::default()), || Date {
        year: 2026,
        month: 12,
        day: 11,
    })
    .with_catalog(measured());
    let cat = sh.cat();
    let fri = rk::window_at(&cat.arena.ranked, MON_20 + 4 * DAY + MIN).unwrap();
    assert!(!rk::last_of_week(&cat.arena.ranked, fri));
    weekly_pair(&sh, fri).await;
    ranked::tick(&sh, fri.open + MIN).await;
    ranked::tick(&sh, fri.close).await;
    ranked::tick(&sh, fri.close + DAY - 30 * MIN).await;
    assert_eq!(weekly_mails(&sh, 1).await, 0, "chưa hết tuần");
    let end = rk::week_end(rk::week_of(fri.open));
    ranked::tick(&sh, end).await;
    assert_eq!(weekly_mails(&sh, 1).await, 1);
    assert_eq!(weekly_mails(&sh, 2).await, 1);
    ranked::tick(&sh, end + ranked::RETRY_MS).await;
    assert_eq!(weekly_mails(&sh, 1).await, 1, "một lần");
}

/// Hai nhân vật cấp 40 có trong store (thắng thua, điểm tuần ghi được), đang đứng ở bản đồ `map`.
async fn pair(sh: &Shared, map: u16) -> [(Conn, Player, PlayerInfo); 2] {
    for (id, name) in [(1, "An"), (2, "Bình")] {
        let c = Character {
            username: format!("u{id}"),
            name: name.into(),
            level: 40,
            ..Character::default()
        };
        assert_eq!(sh.store.insert_character(c, vec![]).await.unwrap().id, id);
    }
    [
        here_on(sh, 1, "An", 40, map).await,
        here_on(sh, 2, "Bình", 40, map).await,
    ]
}

/// Thắng, thua khiêu chiến đã lưu của nhân vật `id`.
async fn duel_record(sh: &Shared, id: i64) -> (u32, u32) {
    let mut got = (0, 0);
    let read = Box::new(|p: &mut Player| got = (p.character.duel_wins, p.character.duel_losses));
    sh.store.update_player(id, read).await.unwrap();
    got
}

/// Server đang dừng thì mọi kết nối bị đẩy ra cùng lúc: trận xếp hạng dở dang huỷ, không bên nào bị coi là bỏ trận dù kết nối
/// nào rời trước (hai bên rời cùng lúc chỉ một bên khép trận). Không điểm tuần, không thắng thua.
#[tokio::test]
async fn stopping_the_server_voids_an_unfinished_ranked_match() {
    let sh = shared().with_clock(cancel_clock);
    let cat = sh.cat();
    let session = rk::window_at(&cat.arena.ranked, cancel_clock()).unwrap();
    let [(mut ca, a, ai), (mut cb, b, bi)] = pair(&sh, cat.arena.map).await;
    want(&sh, &[1, 2]);
    let m = ranked::RankedMatch {
        bracket: rk::Bracket::From30,
        session,
        points: [1000, 1000],
        since: [session.open; 2],
    };
    let f = Flags {
        watch: true,
        no_skills: false,
    };
    assert!(start(&sh, None, &cat, (&a, &ai), (&b, &bi), f, Some(m)).is_ok());
    adopt(&sh, &mut ca).await;
    adopt(&sh, &mut cb).await;
    let duel = ca.duel.as_ref().unwrap().duel.clone();

    assert!(sh.shutdown.stop(crate::shutdown::Stop::Asked));
    tokio::join!(abandon(&sh, &mut ca, peer()), abandon(&sh, &mut cb, peer()));
    {
        let live = duel.live();
        assert!(live.over);
        assert_eq!(live.battle.result, None, "không ai đầu hàng");
    }
    for id in [1, 2] {
        assert_eq!(sh.store.arena_standing(id).await.unwrap(), None);
        assert_eq!(duel_record(&sh, id).await, (0, 0));
    }
    let st = sh.duels.state();
    assert!(st.fighting.is_empty() && st.joining.is_empty() && st.running.is_empty());
}

/// Trận Tàn Sát dở dang lúc server dừng cũng huỷ: sổ Tranh Bá không nhận trận nào, bộ đếm trận đang đánh về 0. Trận người
/// kia vừa đồng ý mà kết nối chưa nhận (`joining`) cũng vậy.
#[tokio::test]
async fn stopping_the_server_voids_a_war_duel_not_yet_adopted() {
    let sh = shared();
    let cat = sh.cat();
    let [(mut ca, a, ai), (mut cb, b, bi)] = pair(&sh, cat.clan_war.map).await;
    assert!(open_war(&sh, &cat, (&a, &ai), (&b, &bi), false).is_ok());
    let duel = sh.duels.state().joining.get(&1).unwrap().duel.clone();
    adopt(&sh, &mut cb).await;
    assert_eq!(sh.clan_war.duels.load(Ordering::Relaxed), 1);

    assert!(sh.shutdown.stop(crate::shutdown::Stop::Asked));
    abandon(&sh, &mut ca, peer()).await;
    assert!(duel.live().over);
    assert_eq!(duel.live().battle.result, None);
    assert_eq!(sh.clan_war.duels.load(Ordering::Relaxed), 0);
    abandon(&sh, &mut cb, peer()).await;
    assert_eq!(sh.clan_war.duels.load(Ordering::Relaxed), 0);
    let st = sh.duels.state();
    assert!(st.fighting.is_empty() && st.joining.is_empty() && st.running.is_empty());
}

/// Trận đã có kết quả trên bàn cờ ngay trước lúc dừng (nước cuối đã đi, `finish` chưa kịp chạy) thì giữ kết quả đó: người
/// thắng vẫn thắng, không huỷ.
#[tokio::test]
async fn stopping_the_server_keeps_a_result_already_decided() {
    let sh = shared();
    let cat = sh.cat();
    let [(mut ca, a, ai), (mut cb, b, bi)] = pair(&sh, cat.arena.map).await;
    let f = Flags::default();
    assert!(start(&sh, Some(&mut cb), &cat, (&a, &ai), (&b, &bi), f, None).is_ok());
    adopt(&sh, &mut ca).await;
    let duel = ca.duel.as_ref().unwrap().duel.clone();
    duel.live().battle.result = Some(BattleResult::Won);

    assert!(sh.shutdown.stop(crate::shutdown::Stop::Asked));
    // Bên thắng rời trước: không bị xử thua.
    abandon(&sh, &mut ca, peer()).await;
    abandon(&sh, &mut cb, peer()).await;
    assert!(duel.live().over);
    assert_eq!(duel_record(&sh, 1).await, (1, 0));
    assert_eq!(duel_record(&sh, 2).await, (0, 1));
}

/// Không phải lúc dừng server thì rời game giữa trận vẫn là đầu hàng (đối chứng của ba test trên).
#[tokio::test]
async fn leaving_mid_duel_is_still_a_surrender_while_the_server_runs() {
    let sh = shared();
    let cat = sh.cat();
    let [(mut ca, a, ai), (mut cb, b, bi)] = pair(&sh, cat.arena.map).await;
    let f = Flags::default();
    assert!(start(&sh, Some(&mut cb), &cat, (&a, &ai), (&b, &bi), f, None).is_ok());
    adopt(&sh, &mut ca).await;
    abandon(&sh, &mut ca, peer()).await;
    abandon(&sh, &mut cb, peer()).await;
    assert_eq!(duel_record(&sh, 1).await, (0, 1));
    assert_eq!(duel_record(&sh, 2).await, (1, 0));
}
