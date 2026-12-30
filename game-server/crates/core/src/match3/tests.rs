use super::*;

fn parse(rows: [&str; 8]) -> Board {
    let mut b = Board::empty();
    for (r, row) in rows.iter().enumerate() {
        for (c, ch) in row.chars().enumerate() {
            b.set(
                r,
                c,
                match ch {
                    '.' => piece::EMPTY,
                    'G' => piece::GOLD,
                    'F' => piece::FIRE_SWORD,
                    d => d.to_digit(10).unwrap() as i16,
                },
            );
        }
    }
    b
}

const NO_RUNS: [&str; 8] = [
    "01230123", "12301230", "23012301", "30123012", "01230123", "12301230", "23012301", "30123012",
];

#[test]
fn a_board_without_three_in_a_row_has_no_run() {
    assert!(!has_run(&parse(NO_RUNS)));
}

#[test]
fn a_swap_that_makes_three_clears_them_and_the_column_falls() {
    let mut b = parse([
        "01230123", "12301230", "23012301", "30123012", "01230123", "12301230", "23012301",
        "00123012",
    ]);
    let m = Move::new(6, 2, 7, 2);
    assert!(is_legal(&b, &m));
    b.swap(&m);
    let mut refill = ListRefill {
        list: &[4, 5, 4],
        used: 0,
    };
    let o = settle(&mut b, Some(&mut refill));
    assert_eq!(o.count(piece::SWORD), 3);
    assert_eq!(o.waves, 1);
    assert!(b.is_full());
    assert!(!has_run(&b));
}

#[test]
fn refill_goes_column_by_column_from_the_lowest_empty_cell_up() {
    let mut b = Board::empty();
    for i in 0..64 {
        b.cells[i] = ((i % 2) + 4 * ((i / 8) % 2)) as i16;
    }
    b.set(0, 0, piece::EMPTY);
    b.set(1, 0, piece::EMPTY);
    b.set(0, 1, piece::EMPTY);
    fill(
        &mut b,
        &mut ListRefill {
            list: &[2, 3, 5],
            used: 0,
        },
    );
    assert_eq!((b.get(1, 0), b.get(0, 0), b.get(0, 1)), (2, 3, 5));
}

#[test]
fn four_in_a_row_gives_an_extra_turn() {
    let mut b = parse([
        "00012123", "12301230", "23012301", "30123012", "01230123", "12301230", "23012301",
        "30123012",
    ]);
    b.swap(&Move::new(0, 3, 1, 3));
    let o = settle(&mut b, None);
    assert_eq!(o.extra_turns, 1);
    assert_eq!(o.count(piece::SWORD), 4);
}

fn turns(rows: [&str; 8]) -> u8 {
    bonus_turns(&parse(rows))
}

const E: &str = "........";

// docs/rules/battle.md#thêm-lượt
#[test]
fn straight_four_and_five_give_one_turn_three_gives_none() {
    assert_eq!(turns(["000.....", E, E, E, E, E, E, E]), 0);
    assert_eq!(turns(["0000....", E, E, E, E, E, E, E]), 1);
    assert_eq!(turns(["00000...", E, E, E, E, E, E, E]), 1);
    assert_eq!(
        turns(["1.......", "1.......", "1.......", "1.......", "1.......", E, E, E]),
        1
    );
}

#[test]
fn l_t_and_a_crossing_with_a_four_give_one_turn() {
    let l = ["222.....", "2.......", "2.......", E, E, E, E, E];
    let t = ["333.....", ".3......", ".3......", E, E, E, E, E];
    let three_four = ["5555....", "5.......", "5.......", E, E, E, E, E];
    let three_five = ["..1.....", "..1.....", "11111...", E, E, E, E, E];
    for b in [l, t, three_four, three_five] {
        assert_eq!(turns(b), 1, "{b:?}");
    }
}

#[test]
fn a_plus_crossing_at_both_middles_gives_nothing() {
    assert_eq!(
        turns([".4......", "444.....", ".4......", E, E, E, E, E]),
        0
    );
}

#[test]
fn two_fours_crossing_and_a_u_of_three_threes_give_two() {
    assert_eq!(
        turns(["0000....", "0.......", "0.......", "0.......", E, E, E, E]),
        2
    );
    assert_eq!(
        turns(["3.3.....", "3.3.....", "333.....", E, E, E, E, E]),
        2
    );
}

#[test]
fn runs_that_only_touch_side_by_side_give_nothing() {
    assert_eq!(turns(["000.....", "000.....", E, E, E, E, E, E]), 0);
    assert_eq!(turns(["000.111.", E, E, E, E, E, E, E]), 0);
    assert_eq!(
        turns(["000.....", "...0....", "...0....", "...0....", E, E, E, E]),
        0
    );
}

#[test]
fn every_shape_of_a_wave_counts() {
    assert_eq!(
        turns(["0000.111", ".....1..", ".....1..", E, E, E, E, E]),
        2
    );
    assert_eq!(
        turns(["0000....", E, "1111....", E, "222.....", "2.......", "2.......", E]),
        3
    );
}

/// docs/rules/battle.md#thêm-lượt: bàn trước nước đi của một trận bắt ngày 02/12, chữ L 5 kiếm, server gốc gửi `flags[1] = 1`.
#[test]
fn captured_l_of_five_swords_keeps_the_turn() {
    let mut b = parse([
        "53254151", "04401001", "024G0402", "GG050345", "53G25343", "14G41011", "334G34G0",
        "13055132",
    ]);
    let m = Move::new(1, 3, 1, 4);
    assert!(is_legal(&b, &m));
    b.swap(&m);
    assert_eq!(bonus_turns(&b), 1);
    let o = settle(&mut b, None);
    assert_eq!(o.count(piece::SWORD), 5);
    assert_eq!(o.extra_turns, 1);
}

#[test]
fn a_fire_sword_cleared_in_a_run_blasts_three_by_three() {
    let mut b = parse([
        "F0012345", "12345123", "23451234", "34512345", "45123451", "51234512", "12345123",
        "23451234",
    ]);
    assert_eq!(settle(&mut b, None).total(), 5);
}

#[test]
fn legal_moves_scan_rows_top_down() {
    let moves = legal_moves(&parse(NO_RUNS));
    for w in moves.windows(2) {
        assert!(w[0].r1 * 8 + w[0].c1 <= w[1].r1 * 8 + w[1].c1);
    }
}

#[test]
fn a_random_board_is_full_without_runs() {
    let b = new_board(&mut Rng::new(1));
    assert!(b.is_full());
    assert!(!has_run(&b));
    assert!(!legal_moves(&b).is_empty());
}

#[test]
fn mob_odds_sum_to_one() {
    let b = new_board(&mut Rng::new(2));
    let w = AiWeights {
        piece: [0.38, 0.41, 0.26, 0.16, -0.07, -0.05, -0.03],
        extra_turn: 1.49,
        first_found: 1.02,
        ..Default::default()
    };
    let sum: f64 = mob_options(&b, &w).iter().map(|o| o.1).sum();
    assert!((sum - 1.0).abs() < 1e-9);
    assert!(mob_choose(&b, &w, &mut Rng::new(3)).is_some());
}

#[test]
fn crc_matches_the_csharp_board_hash() {
    // CRC32 IEEE chuẩn của 64 byte 0x00.
    let mut b = Board::empty();
    b.cells = [0; 64];
    assert_eq!(b.crc32(), 0x758D_6336);
    // Giá trị tính bằng zlib.crc32.
    for (i, v) in b.cells.iter_mut().enumerate() {
        *v = [0, 1, 2, 3, 4, 5, 70, 10][i % 8];
    }
    assert_eq!(b.crc32(), 0xDAE3_3F87);
}

#[test]
fn replaying_with_the_drawn_pieces_gives_the_same_board() {
    let mut rng = Rng::new(5);
    let start = new_board(&mut rng);
    let m = legal_moves(&start)[0];
    let mut server = start.clone();
    server.swap(&m);
    let mut refill = RandomRefill {
        rng: &mut rng,
        fire: FIRE_SHARE_OF_SWORDS,
        drawn: Vec::new(),
    };
    let o1 = settle(&mut server, Some(&mut refill));
    let drawn = refill.drawn;
    let mut client = start;
    client.swap(&m);
    let o2 = settle(
        &mut client,
        Some(&mut ListRefill {
            list: &drawn,
            used: 0,
        }),
    );
    assert_eq!(o1, o2);
    assert_eq!(server.crc32(), client.crc32());
}

/// docs/rules/battle.md#thêm-lượt: trận bắt (bộ F3, `battle_data` id 80), đợt 2 thành chữ thập 5 giọt nước chung ô giữa,
/// server gốc gửi `flags[1] = 0`.
#[test]
fn captured_plus_of_five_in_a_cascade_gives_nothing() {
    let mut b = parse([
        "143025G4", "GF34323G", "G4412521", "15525335", "2G4G2030", "344112G5", "5334FG13",
        "514G3210",
    ]);
    let m = Move::new(5, 0, 6, 0);
    assert!(is_legal(&b, &m));
    b.swap(&m);
    let o = settle(&mut b, None);
    assert_eq!(
        (o.waves, o.count(piece::DROP), o.count(piece::PEACH)),
        (2, 5, 3)
    );
    assert_eq!(o.extra_turns, 0);
}

/// Độ khôn (docs/rules/battle.md#độ-khôn): trọng số 0 là chọn bừa; nhân lớn thì khôn hơn; tìm được trọng số cho một %.
#[test]
fn smartness_grows_with_the_weights_and_can_be_dialled() {
    assert!(smartness(&AiWeights::default()).abs() < 1e-9);
    let base = crate::data::Catalog::builtin().ai_tiers[1].ai.clone();
    let mut last = 0.0;
    for k in [0.25, 0.5, 1.0, 2.0, 4.0] {
        let s = smartness(&base.scaled(k));
        assert!(s > last, "×{k}: {s}");
        last = s;
    }
    for target in [0.1, 0.35, 0.6] {
        let w = with_smartness(&base, target);
        assert!(
            (smartness(&w) - target).abs() < 0.01,
            "{target}: {}",
            smartness(&w)
        );
    }
    assert!(
        with_smartness(&AiWeights::default(), 0.5).is_zero(),
        "không có tính cách để nhân"
    );
    assert!(
        smartness(&base.scaled(64.0)) < 0.85,
        "tính cách gốc chỉ tới một mức"
    );
    let w = with_smartness(&base, 0.9);
    assert!(
        (smartness(&w) - 0.9).abs() < 0.01,
        "trên mức đó dùng bộ chấm đúng thước đo: {}",
        smartness(&w)
    );
    assert!(smartness(&with_smartness(&base, 1.0)) > 0.95);
}
