//! Trạng thái các con quái trên bản đồ (theo `SpawnDef`), dùng chung cho mọi kết nối: một con chỉ một người đánh
//! được một lúc; bị đánh thắng thì biến mất tới khi hồi sinh.

use std::collections::HashMap;
use std::sync::Mutex;
use std::time::{Duration, Instant};

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum MobState {
    Ready,
    Fighting,
    Dead,
}

impl MobState {
    /// Mã trong gói Mobs: 0 sẵn sàng, 1 đang bị đánh, 2 chưa hồi sinh.
    pub fn code(self) -> u8 {
        match self {
            MobState::Ready => 0,
            MobState::Fighting => 1,
            MobState::Dead => 2,
        }
    }
}

#[derive(Default)]
pub struct Mobs {
    inner: Mutex<HashMap<u32, Slot>>,
}

#[derive(Default, Clone, Copy)]
struct Slot {
    /// Kết nối đang đánh con này.
    fighter: Option<u64>,
    dead_until: Option<Instant>,
}

impl Mobs {
    pub fn state(&self, spawn: u32, now: Instant) -> MobState {
        let m = self.inner.lock().unwrap();
        let slot = m.get(&spawn).copied().unwrap_or_default();
        if slot.fighter.is_some() {
            MobState::Fighting
        } else if slot.dead_until.is_some_and(|t| now < t) {
            MobState::Dead
        } else {
            MobState::Ready
        }
    }

    /// Giữ con quái cho kết nối `conn`. Lỗi là câu báo cho người chơi.
    pub fn reserve(&self, spawn: u32, conn: u64, now: Instant) -> Result<(), &'static str> {
        let mut m = self.inner.lock().unwrap();
        let slot = m.entry(spawn).or_default();
        if slot.fighter.is_some() {
            return Err("Quái đang bị người khác đánh");
        }
        if slot.dead_until.is_some_and(|t| now < t) {
            return Err("Quái chưa hồi sinh");
        }
        *slot = Slot {
            fighter: Some(conn),
            dead_until: None,
        };
        Ok(())
    }

    /// Thả con quái sau trận. `killed` là thời gian hồi sinh nếu người chơi thắng.
    pub fn release(&self, spawn: u32, conn: u64, killed: Option<Duration>, now: Instant) {
        let mut m = self.inner.lock().unwrap();
        if let Some(slot) = m.get_mut(&spawn) {
            if slot.fighter == Some(conn) {
                slot.fighter = None;
                slot.dead_until = killed.map(|d| now + d);
            }
        }
    }
}

#[cfg(test)]
mod tests {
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
}
