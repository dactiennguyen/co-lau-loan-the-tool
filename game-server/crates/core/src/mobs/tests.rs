use super::*;

#[test]
fn one_fighter_at_a_time_then_respawn() {
    let mobs = Mobs::default();
    let t0 = Instant::now();
    assert_eq!(mobs.state(1, t0), MobState::Ready);
    mobs.reserve(1, 7, t0).unwrap();
    assert_eq!(mobs.state(1, t0), MobState::Fighting);
    assert_eq!(mobs.reserve(1, 8, t0), Err("Quái đang bị người khác đánh"));
    mobs.release(1, 8, None, t0); // không phải người đang đánh: không làm gì
    assert_eq!(mobs.state(1, t0), MobState::Fighting);
    mobs.release(1, 7, Some(Duration::from_secs(10)), t0);
    assert_eq!(mobs.state(1, t0), MobState::Dead);
    assert_eq!(mobs.reserve(1, 8, t0), Err("Quái chưa hồi sinh"));
    let later = t0 + Duration::from_secs(10);
    assert_eq!(mobs.state(1, later), MobState::Ready);
    mobs.reserve(1, 8, later).unwrap();
    mobs.release(1, 8, None, later); // thua/bỏ chạy: quái sẵn sàng ngay
    assert_eq!(mobs.state(1, later), MobState::Ready);
}
