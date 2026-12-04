//! Quái to trên bản đồ (`boss = true` không qua bể boss), dùng chung mọi kết nối: một con chỉ một người đánh được một lúc.
//! Quái nhỏ không vào đây: mỗi người đánh một bản riêng (docs/rules/battle.md#quái-trên-bản-đồ).

use std::collections::HashMap;
use std::sync::Mutex;
use std::time::{Duration, Instant};

use crate::action::GameError;
use crate::battle::BattleError;

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum MobState {
    Ready,
    Fighting,
    Dead,
}

impl MobState {
    /// 0 sẵn sàng, 1 đang bị đánh, 2 chưa hồi sinh.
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
    /// Theo `(spawn, khu)`: mỗi khu có một bản của mọi con quái.
    inner: Mutex<HashMap<(u32, u8), Slot>>,
}

#[derive(Default, Clone, Copy)]
struct Slot {
    fighter: Option<u64>,
    dead_until: Option<Instant>,
}

impl Mobs {
    pub fn state(&self, spawn: u32, zone: u8, now: Instant) -> MobState {
        let m = self.inner.lock().unwrap();
        let slot = m.get(&(spawn, zone)).copied().unwrap_or_default();
        if slot.fighter.is_some() {
            MobState::Fighting
        } else if slot.dead_until.is_some_and(|t| now < t) {
            MobState::Dead
        } else {
            MobState::Ready
        }
    }

    pub fn reserve(&self, spawn: u32, zone: u8, conn: u64, now: Instant) -> Result<(), GameError> {
        let mut m = self.inner.lock().unwrap();
        let slot = m.entry((spawn, zone)).or_default();
        if slot.fighter.is_some() {
            return Err(BattleError::MobBusy.into());
        }
        if slot.dead_until.is_some_and(|t| now < t) {
            return Err(BattleError::MobDead.into());
        }
        *slot = Slot {
            fighter: Some(conn),
            dead_until: None,
        };
        Ok(())
    }

    /// `killed` là thời gian hồi sinh nếu người chơi thắng. `true` khi con quái đúng là `conn` đang giữ (trạng thái đổi).
    pub fn release(
        &self,
        spawn: u32,
        zone: u8,
        conn: u64,
        killed: Option<Duration>,
        now: Instant,
    ) -> bool {
        let mut m = self.inner.lock().unwrap();
        match m.get_mut(&(spawn, zone)) {
            Some(slot) if slot.fighter == Some(conn) => {
                slot.fighter = None;
                slot.dead_until = killed.map(|d| now + d);
                true
            }
            _ => false,
        }
    }
}

#[cfg(test)]
mod tests;
