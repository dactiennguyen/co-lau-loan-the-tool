//! Đấu Trường (M29): vào, ra bằng NPC, Luật, Thưởng; Khiêu chiến tự do giữa hai người chơi (lời mời, hạn, chờ mời lại,
//! ai đi trước); xem trận người khác (`watch_check`). Luật: docs/rules/arena.md. Số đo của game gốc: docs/app/events/20-dau-truong.md (DT1–DT3).
//! Hàm thuần: thời gian là tham số (ms), không đổi gì ngoài `Player`, `Outcome` và `Invites` được truyền vào.

mod config;
mod messages;
pub mod ranked;

pub use config::{problems, ArenaRules, LONG_TEXT_MAX};
pub use messages::{ArenaError, ArenaText};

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

/// Ai đi trước trong trận khiêu chiến: bên cấp cao hơn [Đo DT2, DT3: cấp 121 đi trước cấp 105 cả năm trận; chưa tách
/// được cấp với mã nhân vật hay chỉ số]. Bằng cấp thì bốc (`coin`) [Chưa đo]. `Side::Player` là người mời.
pub fn first(inviter_level: u16, invitee_level: u16, coin: bool) -> Side {
    match inviter_level.cmp(&invitee_level) {
        std::cmp::Ordering::Greater => Side::Player,
        std::cmp::Ordering::Less => Side::Mob,
        std::cmp::Ordering::Equal if coin => Side::Player,
        std::cmp::Ordering::Equal => Side::Mob,
    }
}

#[cfg(test)]
mod tests;
