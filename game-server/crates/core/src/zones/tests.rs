use super::*;

#[test]
fn crowd_levels_match_the_screens_measured() {
    for n in 0..=7 {
        assert_eq!(crowd(n), 0, "{n} người");
    }
    for n in 10..=13 {
        assert_eq!(crowd(n), 1, "{n} người");
    }
    for n in 15..=20 {
        assert_eq!(crowd(n), 2, "{n} người");
    }
}

#[test]
fn a_new_arrival_goes_to_the_first_zone_with_room() {
    let mut counts = [0u8; ZONES as usize];
    assert_eq!(pick(&counts), 0);
    counts[0] = ZONE_MAX;
    counts[1] = 19;
    assert_eq!(pick(&counts), 1);
    counts[1] = ZONE_MAX;
    assert_eq!(pick(&counts), 2);
    let full = [ZONE_MAX; ZONES as usize];
    let mut almost = full;
    almost[57] = ZONE_MAX + 1;
    assert_eq!(
        pick(&full),
        0,
        "đầy hết thì khu ít người nhất, khu đầu khi hoà"
    );
    almost[0] = ZONE_MAX + 2;
    assert_eq!(pick(&almost), 1);
}
