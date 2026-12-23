use super::*;
use crate::common::time::{HOUR_MS, MINUTE_MS};

const NOW: u64 = 1_800_000_000_000;
const HOME: &str = "may-nha";

/// Băm giả: đủ để phân biệt mã và muối.
fn hash(pin: &str, salt: &[u8; 16]) -> [u8; 32] {
    let mut h = [0; 32];
    h[..pin.len()].copy_from_slice(pin.as_bytes());
    h[16..].copy_from_slice(salt);
    h
}

fn at(now: u64) -> At<'static> {
    on(HOME, now)
}

fn on(device: &'static str, now: u64) -> At<'static> {
    At { now, device, hash }
}

/// Nhân vật đã đặt mã 2580 lúc `NOW`.
fn guarded(cat: &Catalog) -> Player {
    let mut p = Player::default();
    set(cat, &mut p, "2580", [7; 16], &at(NOW)).unwrap();
    p
}

fn look(p: &Player, at: &At) -> LockState {
    state(p.character.pin_lock.as_ref(), at.now, at.device)
}

#[test]
fn without_a_pin_nothing_is_locked() {
    let cat = Catalog::builtin();
    let mut p = Player::default();
    assert_eq!(look(&p, &at(NOW)), LockState::Unset);
    assert_ne!(look(&p, &at(NOW)), LockState::Locked);
    for r in [
        unlock(&cat, &mut p, "2580", &at(NOW)),
        close(&mut p),
        remove(&mut p, "2580", &at(NOW)),
        change(&cat, &mut p, "2580", "1357", [1; 16], &at(NOW)),
        reset(&cat, &mut p, "1357", [1; 16], &at(NOW), Some(1)),
    ] {
        assert_eq!(r, Err(PinLockError::NoPin));
    }
}

#[test]
fn it_locks_itself_after_the_configured_hours() {
    let mut cat = Catalog::builtin();
    assert_eq!(cat.pin_lock.open_hours, 8);
    let mut p = guarded(&cat);
    let end = NOW + 8 * HOUR_MS;
    assert_eq!(
        look(&p, &at(NOW)),
        LockState::Open {
            secs: Some(8 * 3600)
        }
    );
    assert_eq!(look(&p, &at(end - 1)), LockState::Open { secs: Some(1) });
    assert_eq!(look(&p, &at(end)), LockState::Locked);
    assert_eq!(look(&p, &at(end)), LockState::Locked);
    cat.pin_lock.open_hours = 2;
    unlock(&cat, &mut p, "2580", &at(end)).unwrap();
    assert_eq!(
        look(&p, &at(end)),
        LockState::Open {
            secs: Some(2 * 3600)
        }
    );
    close(&mut p).unwrap();
    assert_eq!(look(&p, &at(end)), LockState::Locked);
}

#[test]
fn players_choose_when_it_locks_itself() {
    let mut cat = Catalog::builtin();
    let mut p = guarded(&cat);
    // Luôn hỏi mã, kể cả khi đang mở; số lạ thì không trừ lượt nhập.
    let wrong = set_auto(&cat, &mut p, "1111", 0, &at(NOW));
    assert_eq!(wrong, Err(PinLockError::PinWrong { left: 4 }));
    for odd in [1, 4, 7 * 24 * 60 + 1] {
        let r = set_auto(&cat, &mut p, "1111", odd, &at(NOW));
        assert_eq!(r, Err(PinLockError::AutoRange));
    }
    let lock = p.character.pin_lock.as_ref();
    assert_eq!((auto_minutes(&cat, lock), lock.unwrap().fails), (480, 1));

    set_auto(&cat, &mut p, "2580", 15, &at(NOW)).unwrap();
    let end = NOW + 15 * MINUTE_MS;
    assert_eq!(look(&p, &at(NOW)), LockState::Open { secs: Some(900) });
    assert_eq!(look(&p, &at(end)), LockState::Locked);
    // Đã chọn thì không theo số của admin nữa; đổi và đặt lại mã cũng giữ.
    cat.pin_lock.open_hours = 2;
    unlock(&cat, &mut p, "2580", &at(end)).unwrap();
    assert_eq!(look(&p, &at(end)), LockState::Open { secs: Some(900) });
    change(&cat, &mut p, "2580", "1357", [1; 16], &at(end)).unwrap();
    assert_eq!(look(&p, &at(end)), LockState::Open { secs: Some(900) });
    reset(&cat, &mut p, "2580", [2; 16], &at(end), Some(1)).unwrap();
    assert_eq!(look(&p, &at(end)), LockState::Open { secs: Some(900) });
}

#[test]
fn with_auto_lock_off_it_stays_open_on_that_device_until_closed() {
    let cat = Catalog::builtin();
    let mut p = guarded(&cat);
    set_auto(&cat, &mut p, "2580", 0, &at(NOW)).unwrap();
    let late = NOW + 365 * 24 * HOUR_MS;
    assert_eq!(look(&p, &at(late)), LockState::Open { secs: None });
    assert_eq!(look(&p, &on("may-khac", late)), LockState::Locked);
    close(&mut p).unwrap();
    assert_eq!(look(&p, &at(late)), LockState::Locked);
    unlock(&cat, &mut p, "2580", &at(late)).unwrap();
    assert_eq!(look(&p, &at(late)), LockState::Open { secs: None });
    set_auto(&cat, &mut p, "2580", 60, &at(late)).unwrap();
    assert_eq!(look(&p, &at(late)), LockState::Open { secs: Some(3600) });
}

#[test]
fn another_device_finds_it_locked_at_once() {
    let cat = Catalog::builtin();
    let mut p = guarded(&cat);
    for other in ["may-khac", ""] {
        assert_eq!(look(&p, &on(other, NOW + 1)), LockState::Locked);
    }
    // Máy khác nhập sai không đóng kho của máy đang mở; nhập đúng thì kho theo sang máy đó.
    assert!(unlock(&cat, &mut p, "0000", &on("may-khac", NOW)).is_err());
    assert_ne!(look(&p, &at(NOW)), LockState::Locked);
    unlock(&cat, &mut p, "2580", &on("may-khac", NOW)).unwrap();
    assert_ne!(look(&p, &on("may-khac", NOW)), LockState::Locked);
    assert_eq!(look(&p, &at(NOW)), LockState::Locked);
}

#[test]
fn wrong_pins_block_longer_each_time() {
    let cat = Catalog::builtin();
    let mut p = guarded(&cat);
    let mut now = NOW;
    for wait in [15 * MINUTE_MS, HOUR_MS, 24 * HOUR_MS, 24 * HOUR_MS] {
        for left in (1..TRIES).rev() {
            assert_eq!(
                unlock(&cat, &mut p, "9999", &at(now)),
                Err(PinLockError::PinWrong { left })
            );
        }
        assert!(matches!(
            unlock(&cat, &mut p, "9999", &at(now)),
            Err(PinLockError::BlockedMinutes { .. } | PinLockError::BlockedHours { .. })
        ));
        let lock = p.character.pin_lock.clone();
        assert_eq!(tries(lock.as_ref(), now), (TRIES, wait / 1000));
        // Đang chặn thì mã đúng cũng không nhận, bỏ mã hay đổi mã cũng vậy, và không đếm thêm.
        let late = at(now + wait - 1);
        assert!(unlock(&cat, &mut p, "2580", &late).is_err());
        assert!(remove(&mut p, "2580", &late).is_err());
        assert!(change(&cat, &mut p, "2580", "1357", [1; 16], &late).is_err());
        assert_eq!(p.character.pin_lock, lock);
        now += wait;
    }
    unlock(&cat, &mut p, "2580", &at(now)).unwrap();
    let lock = p.character.pin_lock.as_ref().unwrap();
    assert_eq!((lock.fails, lock.blocked_until), (0, 0));
    assert_eq!(
        unlock(&cat, &mut p, "9999", &at(now)),
        Err(PinLockError::PinWrong { left: TRIES - 1 })
    );
}

#[test]
fn the_block_text_uses_minutes_up_to_an_hour() {
    let cat = Catalog::builtin();
    let mut p = guarded(&cat);
    let mut block = |fails, until| {
        let l = p.character.pin_lock.as_mut().unwrap();
        (l.fails, l.blocked_until) = (fails, until);
        unlock(&cat, &mut p, "2580", &at(NOW)).unwrap_err()
    };
    let minutes = |minutes| PinLockError::BlockedMinutes { minutes };
    assert_eq!(block(5, NOW + 1), minutes(1));
    assert_eq!(block(10, NOW + HOUR_MS), minutes(60));
    assert_eq!(
        block(15, NOW + HOUR_MS + 1),
        PinLockError::BlockedHours { hours: 2 }
    );
}

#[test]
fn a_new_pin_is_four_digits_and_not_obvious() {
    for bad in ["", "123", "12345", "12a4", "１２３４", " 258"] {
        assert_eq!(check_new(bad), Err(PinLockError::PinForm), "{bad}");
    }
    for weak in ["0000", "9999", "0123", "1234", "6789", "3210", "9876"] {
        assert_eq!(check_new(weak), Err(PinLockError::PinWeak), "{weak}");
    }
    for ok in ["2580", "1235", "1122", "7890", "0007"] {
        assert_eq!(check_new(ok), Ok(()), "{ok}");
    }
}

#[test]
fn changing_or_removing_needs_the_old_pin_even_while_open() {
    let cat = Catalog::builtin();
    let mut p = guarded(&cat);
    let again = set(&cat, &mut p, "1357", [1; 16], &at(NOW));
    assert_eq!(again, Err(PinLockError::HasPin));
    let wrong = change(&cat, &mut p, "1111", "1357", [1; 16], &at(NOW));
    assert_eq!(wrong, Err(PinLockError::PinWrong { left: 4 }));
    let wrong = remove(&mut p, "1111", &at(NOW));
    assert_eq!(wrong, Err(PinLockError::PinWrong { left: 3 }));
    // Mã mới hỏng thì chưa xét mã cũ, không trừ lượt.
    let weak = change(&cat, &mut p, "1111", "1234", [1; 16], &at(NOW));
    assert_eq!(weak, Err(PinLockError::PinWeak));
    assert_eq!(p.character.pin_lock.as_ref().unwrap().fails, 2);
    change(&cat, &mut p, "2580", "1357", [1; 16], &at(NOW)).unwrap();
    assert!(unlock(&cat, &mut p, "2580", &at(NOW)).is_err());
    remove(&mut p, "1357", &at(NOW)).unwrap();
    assert_eq!(look(&p, &at(NOW)), LockState::Unset);
}

#[test]
fn a_gmail_reset_clears_the_block() {
    let cat = Catalog::builtin();
    let mut p = guarded(&cat);
    for _ in 0..TRIES {
        unlock(&cat, &mut p, "9999", &at(NOW)).unwrap_err();
    }
    let weak = reset(&cat, &mut p, "1234", [3; 16], &at(NOW), Some(1));
    assert_eq!(weak, Err(PinLockError::PinWeak));
    reset(&cat, &mut p, "1357", [3; 16], &at(NOW), Some(1)).unwrap();
    assert_ne!(look(&p, &at(NOW)), LockState::Locked);
    unlock(&cat, &mut p, "1357", &at(NOW)).unwrap();
}

#[test]
fn a_gmail_verified_after_the_pin_cannot_reset_it() {
    let cat = Catalog::builtin();
    let mut p = guarded(&cat);
    let before = p.character.pin_lock.clone();
    for (verified, e) in [
        (None, PinLockError::NoGmail),
        (Some(NOW + 1), PinLockError::GmailNewer),
    ] {
        assert_eq!(can_reset(&p, verified), Err(e.clone()));
        let r = reset(&cat, &mut p, "1357", [3; 16], &at(NOW + 2), verified);
        assert_eq!(r, Err(e));
    }
    assert_eq!(p.character.pin_lock, before);
    can_reset(&p, Some(NOW)).unwrap();
    // Đổi mã (biết mã cũ) sau khi xác minh thì Gmail mới dùng được.
    change(&cat, &mut p, "2580", "1357", [4; 16], &at(NOW + 5)).unwrap();
    can_reset(&p, Some(NOW + 1)).unwrap();
}

#[test]
fn the_hash_never_shows_in_debug() {
    let p = guarded(&Catalog::builtin());
    let text = format!("{:?}", p.character);
    assert!(text.contains("open_until") && !text.contains("hash") && !text.contains("salt"));
}
