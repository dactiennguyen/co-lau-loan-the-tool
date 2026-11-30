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
    assert!(o.extra_turn);
    assert_eq!(o.count(piece::SWORD), 4);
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
