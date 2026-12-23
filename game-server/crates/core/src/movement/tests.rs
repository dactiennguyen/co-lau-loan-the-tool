use super::*;

const MS: fn(u64) -> Duration = Duration::from_millis;

fn step(b: &mut Budget, from: (u16, u16), to: (u16, u16), ms: u64) -> bool {
    b.step(from, to, MS(ms), WALK_SPEED)
}

#[test]
fn running_at_speed_is_fine() {
    assert!(step(&mut Budget::default(), (200, 400), (340, 400), 500));
    assert!(!step(&mut Budget::default(), (200, 400), (341, 400), 500));
    assert!(step(&mut Budget::default(), (200, 400), (200, 400), 0));
    assert!(step(&mut Budget::default(), (200, 400), (200, 632), 500));
    assert!(!step(&mut Budget::default(), (200, 400), (200, 633), 500));
}

#[test]
fn standing_still_does_not_bank_distance() {
    assert!(!step(
        &mut Budget::default(),
        (200, 400),
        (1400, 400),
        10_000
    ));
    assert!(step(&mut Budget::default(), (200, 400), (449, 400), 10_000));
}

#[test]
fn bunched_packets_after_a_stall_are_fine() {
    let mut b = Budget::default();
    assert!(step(&mut b, (200, 400), (200, 400), 100));
    assert!(step(&mut b, (200, 400), (221, 440), 400));
    assert!(step(&mut b, (221, 440), (242, 480), 0));
    assert!(step(&mut b, (242, 480), (263, 520), 0));
    assert!(step(&mut b, (263, 520), (284, 560), 0));
    assert!(!step(&mut b, (284, 560), (350, 560), 0));
}

fn grid() -> MapLayout {
    let (rows, cols) = (6u16, 6u16);
    let mut types = vec![15u8; rows as usize * cols as usize];
    let mut set = |r: usize, c: usize, v: u8| types[r * cols as usize + c] = v;
    for c in 0..4 {
        set(4, c, 27);
    }
    for c in 4..6 {
        set(2, c, 27);
    }
    for r in 1..4 {
        set(r, 3, 47);
    }
    set(1, 0, 0x10);
    set(1, 1, 0x10);
    set(4, 4, 89);
    MapLayout {
        tileset: 1,
        far: 0,
        near: 0,
        rows,
        cols,
        tiles: vec![0; types.len()],
        extra: vec![0; types.len()],
        types,
    }
}

fn at(x: u16, y: u16, state: u8) -> Spot {
    Spot { x, y, state }
}

#[test]
fn standing_needs_ground_under_the_feet() {
    let g = grid();
    assert_eq!(check(&g, at(40, 128, 0), 128, at(60, 128, 1)), Ok(()));
    assert_eq!(
        check(&g, at(40, 128, 0), 128, at(60, 125, 0)),
        Ok(()),
        "lệch làm tròn"
    );
    assert!(
        check(&g, at(40, 128, 0), 128, at(60, 100, 0)).is_err(),
        "đứng trên không"
    );
    assert_eq!(check(&g, at(170, 64, 0), 64, at(180, 64, 0)), Ok(()));
    assert_eq!(check(&g, at(170, 192, 6), 64, at(170, 192, 7)), Ok(()));
    assert_eq!(check(&g, at(130, 158, 1), 158, at(140, 148, 1)), Ok(()));
}

#[test]
fn the_first_tick_past_a_ledge_still_runs() {
    // Bục hàng 1 hết ở x = 64 (mặt 32). Client xét đất rồi mới bước nên tick đầu qua mép vẫn chạy, thả phím thì đứng.
    let g = grid();
    assert_eq!(check(&g, at(60, 32, 1), 32, at(76, 32, 1)), Ok(()));
    assert_eq!(check(&g, at(76, 32, 1), 32, at(76, 32, 0)), Ok(()));
    assert!(
        check(&g, at(60, 32, 1), 32, at(77, 32, 1)).is_err(),
        "quá một bước"
    );
    assert!(
        check(&g, at(60, 32, 1), 32, at(76, 40, 1)).is_err(),
        "thấp hơn mép bục"
    );
    assert!(
        !standing(&g, 76, 32),
        "chỗ đứng gần nhất vẫn tính theo hitbox"
    );
}

#[test]
fn falling_does_not_pass_through_ground() {
    let g = grid();
    assert_eq!(check(&g, at(40, 70, 6), 64, at(40, 128, 7)), Ok(()));
    assert_eq!(
        check(&g, at(40, 120, 6), 64, at(40, 160, 6)),
        Err("rơi xuyên nền")
    );
    assert_eq!(check(&g, at(104, 100, 2), 100, at(104, 120, 2)), Ok(()));
}

#[test]
fn jumps_are_limited_by_strength_and_ceilings() {
    let g = grid();
    assert_eq!(check(&g, at(80, 128, 0), 128, at(80, 60, 5)), Ok(()));
    assert_eq!(check(&g, at(80, 30, 5), 128, at(80, 20, 6)), Ok(()));
    let high = check(&g, at(170, 150, 5), 300, at(170, 100, 5));
    assert_eq!(high, Err("nhảy cao quá lực nhảy"));
    assert_eq!(check(&g, at(16, 128, 5), 128, at(16, 100, 5)), Ok(()));
    assert!(
        check(&g, at(16, 60, 6), 128, at(16, 70, 6)).is_ok(),
        "đi xuống không xét trần"
    );
    assert_eq!(
        check(&g, at(16, 100, 5), 128, at(16, 60, 5)),
        Err("nhảy xuyên trần")
    );
}

#[test]
fn ladders_only_where_there_is_a_ladder() {
    let g = grid();
    assert_eq!(check(&g, at(104, 128, 0), 128, at(104, 110, 8)), Ok(()));
    assert_eq!(check(&g, at(104, 110, 8), 110, at(104, 80, 2)), Ok(()));
    assert!(check(&g, at(40, 128, 0), 128, at(40, 110, 8)).is_err());
}

#[test]
fn entering_a_map_drops_to_the_first_ground() {
    let g = grid();
    assert_eq!(
        drop_to_ground(&g, 40, 10),
        32,
        "trần cột 0–1 ở hàng 1 có bit 0x10"
    );
    assert_eq!(drop_to_ground(&g, 80, 10), 128);
    assert_eq!(drop_to_ground(&g, 170, 10), 64);
    assert_eq!(
        drop_to_ground(&g, 170, 100),
        191,
        "dưới sàn mỏng không có gì: đáy bản đồ (cao − 1)"
    );
    assert_eq!(drop_to_ground(&g, 80, 128), 128, "đang đứng thì giữ nguyên");
}

#[test]
fn a_second_jump_from_a_platform_is_fine() {
    let g = grid();
    assert_eq!(check(&g, at(170, 50, 6), 200, at(170, 0, 5)), Ok(()));
    assert_eq!(
        check(&g, at(80, 128, 5), 400, at(80, 20, 5)),
        Ok(()),
        "nền y 128 cách 108: trong tầm"
    );
    assert_eq!(
        check(&g, at(170, 100, 6), 300, at(170, 100, 5)),
        Err("nhảy cao quá lực nhảy")
    );
}

#[test]
fn falling_past_a_platform_corner_is_fine() {
    let g = grid();
    assert_eq!(check(&g, at(126, 50, 6), 128, at(132, 80, 6)), Ok(()));
    assert_eq!(
        check(&g, at(170, 50, 6), 128, at(172, 80, 6)),
        Err("rơi xuyên nền")
    );
}

#[test]
fn falling_states_cannot_go_up() {
    let g = grid();
    assert_eq!(
        check(&g, at(80, 100, 6), 128, at(80, 80, 6)),
        Err("đang rơi mà đi lên")
    );
    assert_eq!(
        check(&g, at(16, 100, 5), 128, at(16, 60, 6)),
        Err("nhảy xuyên trần")
    );
}

// Đo trên lưới thật của M1: nền hàng 21 y 672; cột 38 nền hàng 22 y 704; bục cột 43–44 hàng 19 y 608.
#[test]
fn real_cases_on_m1() {
    let all = crate::layout::Layouts::builtin();
    let m1 = all.get(1).unwrap();
    assert_eq!(drop_to_ground(m1, 1260, 690), 735);
    assert_eq!(check(m1, at(1255, 700, 6), 704, at(1260, 735, 7)), Ok(()));
    assert_eq!(check(m1, at(1390, 560, 6), 672, at(1390, 488, 5)), Ok(()));
    assert_eq!(check(m1, at(1354, 590, 6), 672, at(1380, 638, 6)), Ok(()));
    assert_eq!(
        check(m1, at(1390, 590, 6), 672, at(1392, 638, 6)),
        Err("rơi xuyên nền")
    );
}

/// Cú rơi lúc đăng nhập như game gốc: đứng ở chân 37 (góc trên-trái y 5), tick 1 chưa nhích, rồi rơi ⌊1,5·l⌋ đơn vị client
/// mỗi tick, `l` từ 1 tăng 2 tới lực nhảy 16 (docs/app/events/06-map-mobs.md#vào-bản-đồ-và-cú-rơi); client gửi vị trí mỗi
/// 3 tick (khoảng 100–145 ms). Server nhận mọi gói tới mặt đứng đầu tiên của cột, ở mọi cột của mọi bản đồ có lưới.
#[test]
fn falling_from_the_login_top_is_accepted_everywhere() {
    assert_eq!(ENTER_FEET_Y, 37, "5 + 32: chân của khung 25 × 48 đặt ở y 5");
    let all = crate::layout::Layouts::builtin();
    for map in all.maps() {
        let g = all.get(map).unwrap();
        let (width, _) = g.size();
        for x in (HALF as u32..width - HALF as u32).step_by(4) {
            let x = x as u16;
            let land = drop_to_ground(g, x, ENTER_FEET_Y);
            let mut from = at(x, ENTER_FEET_Y, state::STAND);
            let (mut feet, mut l, mut tick) = (ENTER_FEET_Y as f64 * 1.5, 1.0f64, 1);
            loop {
                tick += 1;
                feet += (1.5 * l).floor();
                l = (l + 2.0).min(16.0);
                let y = (feet / 1.5).round() as u16;
                if y >= land {
                    break;
                }
                if tick % 3 == 0 {
                    let to = at(x, y, state::FALL);
                    assert_eq!(
                        check(g, from, ENTER_FEET_Y, to),
                        Ok(()),
                        "M{map} x {x} rơi tới {y}"
                    );
                    from = to;
                }
            }
            let to = at(x, land, state::LAND);
            assert_eq!(
                check(g, from, ENTER_FEET_Y, to),
                Ok(()),
                "M{map} x {x} chạm {land}"
            );
        }
    }
}

/// Ảnh kẹt 03/12: chân ở đáy M1 (735) dưới nền hàng 21; thả xuống không đưa lên được, chỉ rơi lại từ mép trên mới ra.
#[test]
fn a_spot_saved_under_the_floor_stays_there_unless_dropped_from_the_top() {
    let all = crate::layout::Layouts::builtin();
    let m1 = all.get(1).unwrap();
    for x in [90, 135, 190, 400] {
        assert_eq!(drop_to_ground(m1, x, 735), 735, "x {x}");
        assert!(standing(m1, x, 735), "đáy bản đồ tính là đứng");
        assert!(
            drop_to_ground(m1, x, ENTER_FEET_Y) <= 672,
            "x {x}: rơi từ trên đứng trên nền hàng 21 hay cao hơn"
        );
    }
}

/// Mặc cánh: client bay ở trạng thái đứng/chạy giữa trời (lơ lửng ở y = 5 lúc vào bản đồ, lên, xuống, ngang), server
/// không được kéo về; trạng thái khác vẫn theo lưới.
#[test]
fn wings_fly_in_the_stand_and_run_states() {
    let g = grid();
    let air = at(170, 20, state::STAND);
    assert!(
        check(&g, air, 20, at(180, 20, state::RUN)).is_err(),
        "không cánh: đứng trên không"
    );
    assert_eq!(check_winged(&g, air, 20, at(180, 20, state::RUN)), Ok(()));
    assert_eq!(check_winged(&g, air, 20, at(180, 5, state::RUN)), Ok(()));
    assert_eq!(check_winged(&g, air, 20, at(170, 20, state::STAND)), Ok(()));
    assert_eq!(
        check_winged(&g, at(40, 120, state::RUN), 120, at(40, 135, state::RUN)),
        Ok(()),
        "bay xuống tới nền: chân lún tối đa một bước"
    );
    assert!(
        check_winged(&g, at(40, 120, state::FALL), 64, at(40, 160, state::FALL)).is_err(),
        "cánh không đổi Rơi: vẫn không rơi xuyên nền"
    );
    assert!(
        check_winged(
            &g,
            at(40, 128, state::STAND),
            128,
            at(40, 110, state::LADDER)
        )
        .is_err(),
        "thang vẫn cần ô thang"
    );
}

#[test]
fn rejects_flush_every_twenty_and_reset() {
    let mut r = Rejects::default();
    assert_eq!(r.take(), None);
    for i in 1..Rejects::FLUSH {
        assert!(!r.add(Reject::Speed, i <= 4, 3), "{i}");
    }
    assert!(r.add(Reject::Physics, false, 4));
    let t = r.take().unwrap();
    assert_eq!((t.speed, t.physics, t.total(), t.map), (19, 1, 20, 4));
    assert_eq!(r, Rejects::default());
}
