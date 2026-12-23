use std::collections::BinaryHeap;

use super::super::{Budget, WALK_SPEED};
use super::*;

/// Client chạy liền `secs` giây với đồng hồ nhanh `rate` lần, mạng trễ `rtt`, đứng từ mỗi mốc của `stalls` trong `stall`
/// ms rồi gói dồn về một lúc. Trả (bước bị từ chối, trong đó do lag).
fn run(secs: u64, rate: f64, rtt: u64, stalls: &[u64], stall: u64) -> (u32, u32) {
    #[derive(PartialEq, Eq, PartialOrd, Ord)]
    enum Event {
        Back(u16),
        Move(u16),
        Tick(u64),
    }
    let arrive = |t: u64| {
        let a = t + rtt / 2;
        stalls
            .iter()
            .find(|&&s| (s..s + stall).contains(&a))
            .map_or(a, |s| s + stall)
    };
    let start = Instant::now();
    let mut queue = BinaryHeap::new();
    let mut n = 0u64;
    let mut push = |q: &mut BinaryHeap<_>, at: u64, e: Event| {
        n += 1;
        q.push(std::cmp::Reverse((at, n, e)));
    };
    // Tick 20 ms của client; mỗi 5 tick báo vị trí một lần.
    for i in 0..secs * 50 {
        push(&mut queue, i * 20, Event::Tick(i));
    }
    let (mut client, mut held) = (1_000f64, 1_000u16);
    let (mut budget, mut meter, mut lag) =
        (Budget::default(), RunMeter::default(), LagRun::default());
    let (mut at, mut rejected, mut lagged) = (start, 0, 0);
    while let Some(std::cmp::Reverse((t, _, event))) = queue.pop() {
        match event {
            Event::Tick(i) => {
                // Chạy qua lại 20 giây một chiều để không ra khỏi bản đồ.
                let way = if (i / 1_000) % 2 == 0 { 1.0 } else { -1.0 };
                client = (client + way * WALK_SPEED as f64 * 0.02 * rate).clamp(0.0, 60_000.0);
                if i % 5 == 0 {
                    push(&mut queue, arrive(t), Event::Move(client.round() as u16));
                }
            }
            Event::Move(x) => {
                let now = start + Duration::from_millis(t);
                let gap = now - at;
                at = now;
                let pace = meter.claim(now, x, held, WALK_SPEED);
                if budget.step((held, 0), (x, 0), gap, WALK_SPEED) {
                    held = x;
                    lag.accepted();
                } else {
                    rejected += 1;
                    lagged += lag.rejected(now, Reject::Speed, pace, gap) as u32;
                    push(&mut queue, arrive(t), Event::Back(held));
                }
            }
            Event::Back(x) => client = x as f64,
        }
    }
    (rejected, lagged)
}

#[test]
fn a_bad_network_is_never_taken_for_speeding() {
    assert_eq!(run(600, 1.0, 250, &[], 0), (0, 0));
    for stall in [1_500, 3_000, 5_000, 8_000] {
        for rtt in [40, 250, 800] {
            // Cứ 12 giây mạng đứng một lần, suốt 10 phút chạy không nghỉ.
            let stalls: Vec<u64> = (1..50).map(|i| i * 12_000).collect();
            let (rejected, lagged) = run(600, 1.0, rtt, &stalls, stall);
            assert!(rejected > 0, "{stall} ms, trễ {rtt}");
            assert_eq!(rejected, lagged, "{stall} ms, trễ {rtt}");
        }
    }
}

#[test]
fn speeding_shows_once_the_lag_allowance_is_spent() {
    for (rate, secs, least) in [
        (1.2, 120, 30),
        (1.5, 60, 60),
        (2.0, 60, 100),
        (3.0, 60, 150),
    ] {
        for rtt in [40, 250] {
            let (rejected, lagged) = run(secs, rate, rtt, &[], 0);
            assert!(rejected - lagged >= least, "×{rate}: {rejected}, {lagged}");
        }
    }
}

#[test]
fn a_leap_is_not_a_run_and_not_lag() {
    let now = Instant::now();
    let mut meter = RunMeter::default();
    assert_eq!(meter.claim(now, 1_000, 1_000, WALK_SPEED), Pace::Steady);
    assert_eq!(meter.claim(now, 3_000, 1_000, WALK_SPEED), Pace::Leap);
    // Về lại chỗ server giữ thì không tính quãng.
    assert_eq!(meter.claim(now, 1_010, 1_000, WALK_SPEED), Pace::Steady);
    let mut lag = LagRun::default();
    assert!(!lag.rejected(now, Reject::Speed, Pace::Leap, Duration::ZERO));
}

#[test]
fn a_lag_run_ends_when_a_step_is_accepted_or_after_ten_seconds() {
    let now = Instant::now();
    let ms = Duration::from_millis;
    let mut lag = LagRun::default();
    assert!(!lag.rejected(now, Reject::Physics, Pace::Steady, ms(100)));
    assert!(lag.rejected(now, Reject::Speed, Pace::Steady, ms(100)));
    assert!(lag.rejected(now + ms(100), Reject::Physics, Pace::Steady, ms(100)));
    assert!(!lag.rejected(now + ms(100), Reject::Speed, Pace::Fast, ms(100)));
    assert!(!lag.rejected(now + ms(10_100), Reject::Speed, Pace::Steady, ms(100)));
    lag.accepted();
    assert!(!lag.rejected(now + ms(200), Reject::Outside, Pace::Steady, ms(100)));
    // Lơ lửng: gói trước mới tới thì là thật, gói kẹt lâu thì là lag.
    assert!(!lag.rejected(now, Reject::JumpTime, Pace::Steady, ms(100)));
    assert!(lag.rejected(now, Reject::JumpTime, Pace::Steady, ms(1_500)));
    // Gói của bản đồ cũ còn trên đường lúc vừa qua cổng.
    let mut lag = LagRun::arrived(now);
    assert!(lag.rejected(now + ms(300), Reject::Outside, Pace::Leap, ms(100)));
}

/// Các lần đồng hồ chạy nhanh từ những khoảng cách Ping (ms).
fn clock(gaps: impl IntoIterator<Item = u64>) -> Vec<f64> {
    let mut meter = ClockMeter::default();
    let mut now = Instant::now();
    assert_eq!(meter.ping(now), None);
    gaps.into_iter()
        .filter_map(|g| {
            now += Duration::from_millis(g);
            meter.ping(now)
        })
        .collect()
}

#[test]
fn a_fast_device_clock_shows_in_the_ping_rhythm() {
    assert_eq!(clock([15_000; 12]), vec![2.0, 2.0]);
    assert_eq!(clock([1_000; 80]), vec![2.0, 2.0]);
    // Trận xen giữa thì đếm lại nhịp 30 s.
    let broken = [15_000; 5].into_iter().chain([2_050]).chain([15_000; 5]);
    assert!(clock(broken).is_empty());
    assert!(
        clock([5; 200]).is_empty(),
        "công cụ gửi Ping liền tay không phải là nhịp của game"
    );
}

#[test]
fn lag_and_reopening_the_app_do_not_look_like_a_fast_clock() {
    assert!(clock([30_000; 40]).is_empty());
    assert!(clock([2_000; 200]).is_empty());
    // Một Ping trễ 9 giây rồi mạng hết đứng.
    assert!(clock((0..60).map(|i| if i % 2 == 0 { 39_000 } else { 21_000 })).is_empty());
    assert!(clock((0..120).map(|i| if i % 40 == 0 { 0 } else { 2_050 })).is_empty());
    // Mở lại app liên tục: khoảng ngắn nhưng không đều.
    assert!(clock([9_000, 22_000, 12_000, 28_000, 8_000, 17_000, 25_000, 11_000]).is_empty());
}
