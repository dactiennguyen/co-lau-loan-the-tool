use super::*;
use crate::action::GameError;
use crate::battle::BattleError;

#[test]
fn one_fighter_at_a_time_then_respawn() {
    let mobs = Mobs::default();
    let t0 = Instant::now();
    assert_eq!(mobs.state(1, 0, t0), MobState::Ready);
    mobs.reserve(1, 0, 7, t0).unwrap();
    assert_eq!(mobs.state(1, 0, t0), MobState::Fighting);
    assert_eq!(
        mobs.reserve(1, 0, 8, t0),
        Err(GameError::from(BattleError::MobBusy))
    );
    assert!(!mobs.release(1, 0, 8, None, t0)); // không phải người đang đánh: không làm gì
    assert_eq!(mobs.state(1, 0, t0), MobState::Fighting);
    assert!(mobs.release(1, 0, 7, Some(Duration::from_secs(10)), t0));
    assert_eq!(mobs.state(1, 0, t0), MobState::Dead);
    assert_eq!(
        mobs.reserve(1, 0, 8, t0),
        Err(GameError::from(BattleError::MobDead))
    );
    let later = t0 + Duration::from_secs(10);
    assert_eq!(mobs.state(1, 0, later), MobState::Ready);
    mobs.reserve(1, 0, 8, later).unwrap();
    mobs.release(1, 0, 8, None, later); // thua/bỏ chạy: quái sẵn sàng ngay
    assert_eq!(mobs.state(1, 0, later), MobState::Ready);
}

#[test]
fn each_zone_has_its_own_copy_of_a_mob() {
    let mobs = Mobs::default();
    let t0 = Instant::now();
    mobs.reserve(1, 0, 7, t0).unwrap();
    assert_eq!(mobs.state(1, 3, t0), MobState::Ready);
    mobs.reserve(1, 3, 8, t0).unwrap();
    mobs.release(1, 3, 8, Some(Duration::from_secs(10)), t0);
    assert_eq!(
        (mobs.state(1, 0, t0), mobs.state(1, 3, t0)),
        (MobState::Fighting, MobState::Dead)
    );
    // Thả bằng khu khác không thả con của khu 0.
    mobs.release(1, 5, 7, None, t0);
    assert_eq!(mobs.state(1, 0, t0), MobState::Fighting);
}
