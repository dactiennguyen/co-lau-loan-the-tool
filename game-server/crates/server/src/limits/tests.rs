use super::*;

fn ip(n: u8) -> IpAddr {
    IpAddr::from([10, 0, 0, n])
}

#[test]
fn connections_per_ip_are_counted_and_given_back() {
    let g = Arc::new(Guard::new(Limits {
        conns_per_ip: 2,
        ..Limits::none()
    }));
    let a = g.connect(ip(1)).unwrap();
    let _b = g.connect(ip(1)).unwrap();
    assert!(g.connect(ip(1)).is_none(), "IP thứ nhất đã đủ 2");
    assert!(g.connect(ip(2)).is_some(), "IP khác không bị tính chung");
    drop(a);
    assert_eq!(g.conns(ip(1)), 1);
    assert!(
        g.connect(ip(1)).is_some(),
        "đóng một kết nối thì có chỗ lại"
    );
}

#[test]
fn registrations_per_ip_slide_with_the_window() {
    let g = Guard::new(Limits {
        registers_per_ip: 2,
        register_window: Duration::from_secs(60),
        ..Limits::none()
    });
    let t = Instant::now();
    let first = g.reserve_register(ip(1), t).unwrap();
    let second = g
        .reserve_register(ip(1), t + Duration::from_secs(10))
        .unwrap();
    assert!(g
        .reserve_register(ip(1), t + Duration::from_secs(20))
        .is_none());
    assert!(g
        .reserve_register(ip(2), t + Duration::from_secs(20))
        .is_some());
    g.release_register(second);
    let _third = g
        .reserve_register(ip(1), t + Duration::from_secs(30))
        .unwrap();
    assert!(g
        .reserve_register(ip(1), t + Duration::from_secs(40))
        .is_none());
    drop(first);
    assert!(g
        .reserve_register(ip(1), t + Duration::from_secs(60))
        .is_some());
}

#[test]
fn loopback_is_not_limited_unless_asked() {
    let local = IpAddr::from([127, 0, 0, 1]);
    let mapped: IpAddr = "::ffff:10.0.0.1".parse().unwrap();
    let l = Limits {
        conns_per_ip: 1,
        registers_per_ip: 1,
        register_window: Duration::from_secs(60),
        ..Limits::none()
    };
    let g = Arc::new(Guard::new(l));
    let t = Instant::now();
    let _slots: Vec<_> = (0..5).map(|_| g.connect(local).unwrap()).collect();
    assert!((0..5).all(|_| g.reserve_register(local, t).is_some()));
    let _a = g.connect(ip(1)).unwrap();
    assert!(g.connect(mapped).is_none());
    let g = Arc::new(Guard::new(Limits {
        limit_loopback: true,
        ..l
    }));
    let _a = g.connect(local).unwrap();
    assert!(g.connect(local).is_none());
}

#[test]
fn idle_ips_are_forgotten() {
    let g = Arc::new(Guard::new(Limits {
        conns_per_ip: 5,
        registers_per_ip: 5,
        register_window: Duration::from_millis(1),
        ..Limits::none()
    }));
    for n in 0..=PRUNE_AT as u32 + 10 {
        let ip = IpAddr::from(n.to_be_bytes());
        let _ = g.reserve_register(ip, Instant::now() - Duration::from_secs(1));
    }
    std::thread::sleep(Duration::from_millis(5));
    let _s = g.connect(ip(1)).unwrap();
    assert_eq!(g.ips.lock().unwrap().len(), 1);
}

#[test]
fn the_bucket_allows_a_burst_then_the_rate() {
    let l = Limits {
        packets_per_sec: 10,
        packet_burst: 5,
        ..Limits::none()
    };
    let t = Instant::now();
    let mut b = Bucket::new(&l, t);
    assert!((0..5).all(|_| b.take(t)));
    assert!(!b.take(t), "dồn quá 5 gói");
    assert!(b.take(t + Duration::from_millis(100)));
    assert!(!b.take(t + Duration::from_millis(100)));
    let mut b = Bucket::new(&l, t);
    assert!((1..1000).all(|i| b.take(t + Duration::from_millis(100 * i))));
    let mut free = Bucket::new(&Limits::none(), t);
    assert!((0..10_000).all(|_| free.take(t)));
}

#[test]
fn env_overrides_the_defaults() {
    let l = Limits::from_vars(|k| match k {
        "GAME_CONNS_PER_IP" => Some("4".into()),
        "GAME_PACKETS_PER_SEC" => Some("0".into()),
        _ => None,
    })
    .unwrap();
    assert_eq!(l.conns_per_ip, 4);
    assert_eq!(l.packets_per_sec, 0);
    assert_eq!(l.registers_per_ip, Limits::default().registers_per_ip);
    let e = Limits::from_vars(|k| (k == "GAME_PACKET_BURST").then(|| "nhiều".into()));
    assert!(e.unwrap_err().contains("GAME_PACKET_BURST"));
}

#[test]
fn late_moves_are_skipped_without_spending_the_other_packets() {
    let t = Instant::now();
    let mut p = Packets::new(
        &Limits {
            packets_per_sec: 10,
            packet_burst: 3,
            ..Limits::none()
        },
        t,
    );
    let moves: Vec<Gate> = (0..3 + MOVE_BACKLOG + 1)
        .map(|_| p.check(c2s::MOVE, t))
        .collect();
    assert_eq!(moves[..3], [Gate::Take; 3]);
    assert!(moves[3..moves.len() - 1].iter().all(|&g| g == Gate::Skip));
    assert_eq!(moves.last(), Some(&Gate::Close));
    assert_eq!([(); 3].map(|()| p.check(c2s::PING, t)), [Gate::Take; 3]);
    assert_eq!(p.check(c2s::PING, t), Gate::Close);
    assert_eq!(
        p.check(c2s::MOVE, t + Duration::from_millis(150)),
        Gate::Take,
        "hết dồn thì nhận lại"
    );

    let mut free = Packets::new(&Limits::none(), t);
    assert!((0..5000).all(|_| free.check(c2s::MOVE, t) == Gate::Take));
}

#[test]
fn sending_too_many_moves_for_long_is_closed() {
    // Client gửi 20 Move mỗi giây (gấp đôi client thật, thùng `moves` chỉ hồi 10): thùng Move dồn hồi 1 mỗi giây nên
    // cạn sau chừng 1200 / 9 giây, kết nối bị đóng thay vì nhận mãi.
    let t = Instant::now();
    let mut p = Packets::new(
        &Limits {
            packets_per_sec: 10,
            packet_burst: 3,
            ..Limits::none()
        },
        t,
    );
    let step = Duration::from_millis(50);
    let closed = (0..20 * 300u32).position(|i| p.check(c2s::MOVE, t + step * i) == Gate::Close);
    let at = closed.expect("gửi thừa mãi phải bị đóng") as u32;
    assert!((20 * 120..20 * 150).contains(&at), "đóng ở gói {at}");
}
