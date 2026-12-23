//! Đấu Trường (M29): vào, ra bằng NPC, Luật, Thưởng; Khiêu chiến tự do giữa hai người chơi (lời mời, hạn, chờ mời lại,
//! ai đi trước); xem trận người khác (`watch_check`). Luật: docs/rules/arena.md. Số đo của game gốc: docs/app/events/20-dau-truong.md (DT1–DT3).
//! Hàm thuần: thời gian là tham số (ms), không đổi gì ngoài `Player`, `Outcome` và `Invites` được truyền vào.

mod config;
mod messages;
pub mod prize;
pub mod ranked;

pub use config::{
    problems, ArenaRules, FirstBy, FirstRules, FIRST_CAP_MAX, FIRST_CAP_MIN, LONG_TEXT_MAX,
};
pub use messages::{ArenaError, ArenaText};
pub use prize::{Prize, PrizeEnd, PrizeRules};

use std::collections::HashMap;

use crate::action::{GameError, Outcome};
use crate::battle::Side;
use crate::data::Catalog;
use crate::events::{self, GameEvent};
use crate::model::Player;

/// Vào Đấu Trường (dòng `enter_label` của `enter_npc`): không mất phí [Đo DT1], tới chỗ `enter_x`, `enter_y`.
pub fn enter(cat: &Catalog, p: &mut Player, out: &mut Outcome) -> Result<(), GameError> {
    let r = &cat.arena;
    if !r.enabled() {
        return Err(ArenaError::Closed.into());
    }
    let entered = GameEvent::MapEntered {
        map: r.map,
        x: r.enter_x,
        y: r.enter_y,
    };
    events::apply(cat, p, &entered, out);
    Ok(())
}

/// Rời Đấu Trường (dòng `leave_label` của `leave_npc`): về `leave_map` [Đo DT1: M1 cạnh Vệ Binh].
pub fn leave(cat: &Catalog, p: &mut Player, out: &mut Outcome) -> Result<(), GameError> {
    let r = &cat.arena;
    if !r.enabled() {
        return Err(ArenaError::Closed.into());
    }
    let left = GameEvent::MapEntered {
        map: r.leave_map,
        x: r.leave_x,
        y: r.leave_y,
    };
    events::apply(cat, p, &left, out);
    Ok(())
}

/// Một bên của lời mời: chỗ đứng và cấp lúc mời.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Who {
    pub id: i64,
    pub level: u16,
    pub map: u16,
    pub zone: u8,
}

/// Hai ô của hộp "Khiêu chiến" (`c2s/16`: `u8 choXem`, `u8 khôngKỹNăng`).
#[derive(Debug, Clone, Copy, PartialEq, Eq, Default)]
pub struct Flags {
    /// "Cho xem": trận được báo khắp nơi và hiện ở "Danh sách trận đấu", người khác xem được (DT1).
    pub watch: bool,
    /// "Không dùng kỹ năng": hộp Kỹ năng trống, server từ chối kỹ năng [Đo DT2].
    pub no_skills: bool,
}

/// Lời mời đang chờ trả lời.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Invite {
    pub id: u64,
    pub from: i64,
    pub to: i64,
    pub flags: Flags,
    /// Phần thưởng (`None`: khiêu chiến thường), chốt lúc mời.
    pub prize: Option<Prize>,
    /// ms lúc mời.
    pub at: u64,
}

/// Kiểm hai bên của một lời mời (chưa xét trận đang đánh và chờ mời lại): Đấu Trường mở, không tự mời, đủ cấp, cả hai
/// đứng ở Đấu Trường cùng khu. Thứ tự như client gốc kiểm trước khi gửi (chính mình, cấp mình, cấp người kia) rồi server
/// (bản đồ của người mời, DT3).
pub fn check(r: &ArenaRules, me: Who, target: Who) -> Result<(), ArenaError> {
    if !r.enabled() {
        return Err(ArenaError::Closed);
    }
    if me.id == target.id {
        return Err(ArenaError::SelfTarget);
    }
    if me.level < r.duel_level {
        return Err(ArenaError::LowLevel {
            level: r.duel_level,
        });
    }
    if target.level < r.duel_level {
        return Err(ArenaError::TargetLowLevel {
            level: r.duel_level,
        });
    }
    if me.map != r.map {
        return Err(ArenaError::NotHere);
    }
    // [Chưa đo] người được mời ở bản đồ khác: client gốc chỉ mời được người đang thấy, nên server bản này coi như đã đi.
    if target.map != r.map || target.zone != me.zone {
        return Err(ArenaError::TargetGone);
    }
    Ok(())
}

/// Phần của người mời trong `check` (Đấu Trường mở, đủ cấp, đứng ở Đấu Trường), khi không tìm thấy người được mời.
pub fn check_me(r: &ArenaRules, me: Who) -> Result<(), ArenaError> {
    if !r.enabled() {
        return Err(ArenaError::Closed);
    }
    if me.level < r.duel_level {
        return Err(ArenaError::LowLevel {
            level: r.duel_level,
        });
    }
    if me.map != r.map {
        return Err(ArenaError::NotHere);
    }
    Ok(())
}

/// Người xem trận (`watch_check`): chỗ đứng và việc đang làm lúc bấm xem.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Viewer {
    pub map: u16,
    /// Đang đánh, đang xem hay đang vào một trận khiêu chiến.
    pub busy: bool,
}

/// Kiểm một lần bấm xem trận: Đấu Trường mở, người xem đứng ở Đấu Trường (game gốc: danh sách chỉ mở được từ Lôi Đài Quan
/// trong M29), không đang trong trận; trận còn đánh và có "Cho xem" (`watch` là `None` khi trận không còn).
pub fn watch_check(r: &ArenaRules, me: Viewer, watch: Option<Flags>) -> Result<(), GameError> {
    if !r.enabled() {
        return Err(ArenaError::Closed.into());
    }
    if me.map != r.map {
        return Err(ArenaError::WatchNotHere.into());
    }
    if me.busy {
        return Err(crate::action::CommonError::InBattle.into());
    }
    match watch {
        Some(f) if f.watch => Ok(()),
        _ => Err(ArenaError::MatchGone.into()),
    }
}

/// Từ chối muộn hơn `invite_secs` tối đa bấy nhiêu giây vẫn tính là từ chối (client tự từ chối lúc hết giờ, đếm từ lúc gói
/// mời tới, cộng đường mạng hai chiều) [project đặt].
pub const REFUSE_GRACE_SECS: u64 = 5;

/// Lời mời đang chờ và lần mời gần nhất của từng cặp (người mời, người được mời), cho cả server.
#[derive(Debug, Default)]
pub struct Invites {
    pending: Vec<Invite>,
    last: HashMap<(i64, i64), u64>,
    next: u64,
}

impl Invites {
    /// Ghi lời mời mới; mời lại cùng người trong `cooldown_secs` kể từ lời mời trước thì báo số giây còn phải chờ (làm tròn
    /// lên; DT3 đo 6 sau 24 giây), dù lời mời trước đã bị từ chối, hết hạn hay đã đánh xong [Đo DT3].
    pub fn invite(
        &mut self,
        r: &ArenaRules,
        from: i64,
        to: i64,
        flags: Flags,
        now: u64,
    ) -> Result<Invite, ArenaError> {
        self.invite_with(r, from, to, flags, None, now)
    }

    /// `invite` có phần thưởng (`PrizeRules::prize` đã kiểm).
    pub fn invite_with(
        &mut self,
        r: &ArenaRules,
        from: i64,
        to: i64,
        flags: Flags,
        prize: Option<Prize>,
        now: u64,
    ) -> Result<Invite, ArenaError> {
        self.prune(r, now);
        let gap = r.cooldown_secs as u64 * 1000;
        if let Some(&at) = self.last.get(&(from, to)) {
            let passed = now.saturating_sub(at);
            if passed < gap {
                return Err(ArenaError::Wait {
                    secs: (gap - passed).div_ceil(1000) as u32,
                });
            }
        }
        self.next += 1;
        let inv = Invite {
            id: self.next,
            from,
            to,
            flags,
            prize,
            at: now,
        };
        // Lời mời cũ của cùng cặp (đã quá hạn chờ mời lại) thì thay.
        self.pending.retain(|i| (i.from, i.to) != (from, to));
        self.pending.push(inv);
        self.last.insert((from, to), now);
        Ok(inv)
    }

    /// Người `to` trả lời lời mời `id`: bỏ lời mời khỏi danh sách. Không còn thì Expired [Đo DT3]. Đồng ý quá
    /// `invite_secs` thì Expired; từ chối thì được tới `invite_secs` + `REFUSE_GRACE_SECS`, vì lúc hết giờ chính client
    /// tự gửi từ chối và người mời nhận "từ chối" như bấm nút [Đo DT3], mà client đếm từ lúc gói mời tới (trễ hơn `at`).
    pub fn answer(
        &mut self,
        r: &ArenaRules,
        id: u64,
        to: i64,
        accept: bool,
        now: u64,
    ) -> Result<Invite, ArenaError> {
        let i = self
            .pending
            .iter()
            .position(|i| i.id == id && i.to == to)
            .ok_or(ArenaError::Expired)?;
        let inv = self.pending.swap_remove(i);
        let life = r.invite_secs as u64 * 1000;
        let limit = if accept {
            life
        } else {
            life + REFUSE_GRACE_SECS * 1000
        };
        if now.saturating_sub(inv.at) >= limit {
            return Err(ArenaError::Expired);
        }
        Ok(inv)
    }

    /// Bỏ mọi lời mời có `who` (rời game, vào trận khác).
    pub fn drop_all(&mut self, who: i64) {
        self.pending.retain(|i| i.from != who && i.to != who);
    }

    pub fn pending(&self) -> &[Invite] {
        &self.pending
    }

    /// Bỏ lời mời đã quá hạn từ chối (`answer`) và mốc chờ mời lại đã qua (giữ bộ nhớ không lớn dần).
    fn prune(&mut self, r: &ArenaRules, now: u64) {
        let life = (r.invite_secs as u64 + REFUSE_GRACE_SECS) * 1000;
        let gap = r.cooldown_secs as u64 * 1000;
        self.pending.retain(|i| now.saturating_sub(i.at) < life);
        self.last.retain(|_, at| now.saturating_sub(*at) < gap);
    }
}

/// Một bên của trận hai người chơi, đủ để chọn ai đi trước.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Contender {
    pub level: u16,
    /// Thân Pháp đã gồm đồ (`Stats::potentials[1]`).
    pub agility: u32,
}

/// Tỉ lệ (0..1) bên `a` (người mời, `Side::Player`) đi trước theo cách `by` (docs/rules/arena.md#ai-đi-trước):
/// - `Agility`: Thân Pháp A / (A + B), chặn trong `100 − cap`..`cap` %; cả hai 0 thì 50 %.
/// - `Level`: cấp cao hơn luôn đi trước [Đo DT2, DT3: cấp 121 đi trước cấp 105 cả năm trận], bằng cấp 50 %.
/// - `Coin`: 50 %.
pub fn first_chance(by: FirstBy, cap: u8, a: Contender, b: Contender) -> f64 {
    match by {
        FirstBy::Coin => 0.5,
        FirstBy::Challenger => 1.0,
        FirstBy::Level => match a.level.cmp(&b.level) {
            std::cmp::Ordering::Greater => 1.0,
            std::cmp::Ordering::Less => 0.0,
            std::cmp::Ordering::Equal => 0.5,
        },
        FirstBy::Agility => {
            let sum = a.agility as f64 + b.agility as f64;
            let p = if sum == 0.0 {
                0.5
            } else {
                a.agility as f64 / sum
            };
            let hi = cap.clamp(FIRST_CAP_MIN, FIRST_CAP_MAX) as f64 / 100.0;
            p.clamp(1.0 - hi, hi)
        }
    }
}

/// Ai đi trước: `roll` là số bốc 0..1 (`Rng::next_f64`), nhỏ hơn tỉ lệ của `a` thì `a` (`Side::Player`, người mời / bên 0) đi
/// trước. Khiêu chiến dùng `r.first.duel`, xếp hạng `r.first.ranked`.
pub fn first(r: &FirstRules, ranked: bool, a: Contender, b: Contender, roll: f64) -> Side {
    let by = if ranked { r.ranked } else { r.duel };
    if roll < first_chance(by, r.cap, a, b) {
        Side::Player
    } else {
        Side::Mob
    }
}

#[cfg(test)]
mod tests;
