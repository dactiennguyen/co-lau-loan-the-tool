//! Mỗi ngày một lượt leo: lượt nằm trong `Welfare::trial`, đổi cùng transaction với nhân vật; quà nhận
//! ở cửa sổ trong ngày đó (docs/rules/trials.md). Hàm thuần: giờ truyền vào.

use super::messages::{TrialError, TrialNotice};
use super::run::{Cut, End, Phase, Run};
use super::Count;
use crate::action::{CommonError, GameError, Outcome};
use crate::data::Catalog;
use crate::items::{self, Grant};
use crate::model::Player;
use crate::rng::Rng;
use crate::wallet::{self, Currency};
use crate::welfare::day_of;

/// Trận ải vừa xong, phần lượt leo cần.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Fought {
    /// [`Run::started`] lúc vào ải: lượt đã bị đặt lại thì trận không tính.
    pub started: u64,
    pub won: bool,
    pub hp: u32,
    pub max_hp: u32,
    /// Máu còn lại của sứ quân.
    pub mob_hp: u32,
    pub revived: bool,
    pub count: Count,
}

/// Lượt leo của hôm nay, kể cả đã xong.
pub fn today(p: &Player, now: u64) -> Option<&Run> {
    p.welfare.trial.as_ref().filter(|r| r.day == day_of(now))
}

/// Đưa lượt leo về đúng lúc này: trận bị bỏ dở, sang ngày mới, bớt ải.
/// `live`: trận ải còn đang chạy trên kết nối này, để yên.
pub fn sync(cat: &Catalog, p: &mut Player, now: u64, live: bool, out: &mut Outcome) {
    let rules = &cat.trials;
    let Some(run) = p.welfare.trial.as_mut().filter(|r| !r.over() && !live) else {
        return;
    };
    if run.fighting {
        run.dropped(rules);
        out.notices
            .push(if matches!(run.phase, Phase::Fallen | Phase::Lost) {
                TrialNotice::Dropped
            } else {
                TrialNotice::Replay {
                    left: rules.replays.saturating_sub(run.replays) as u32,
                }
            });
    }
    if !run.over() {
        if run.at_top(rules) {
            run.finish(End::Won);
        } else if run.day != day_of(now) {
            run.finish(End::Day);
        }
    }
}

/// Lượt đang leo dở của hôm nay.
pub fn active(p: &mut Player) -> Result<&mut Run, GameError> {
    p.welfare
        .trial
        .as_mut()
        .filter(|r| !r.over())
        .ok_or_else(|| TrialError::NoRun.into())
}

/// Lượt đang leo dở, chắc chắn của hôm nay: 0:00 có thể vừa qua sau lần [`sync`] cuối.
fn active_today(p: &mut Player, now: u64) -> Result<&mut Run, GameError> {
    active(p).and_then(|r| {
        if r.day == day_of(now) {
            Ok(r)
        } else {
            Err(TrialError::NoRun.into())
        }
    })
}

/// Vào ải kế: từ đây tới [`fought`] mà lượt được đọc lại ([`sync`]) thì trận coi như đã mất.
pub fn enter(p: &mut Player, now: u64) -> Result<&mut Run, GameError> {
    let run = active_today(p, now)?;
    run.check_enter()?;
    (run.fighting, run.cut, run.spin) = (true, None, None);
    Ok(run)
}

/// Người chơi rời trận đang đánh, chưa phân thắng bại; [`sync`] tính sau. Server đang tắt thì đừng gọi: không phải lỗi của họ.
pub fn cut(p: &mut Player, started: u64, cut: Cut) {
    let run = p.welfare.trial.as_mut();
    if let Some(run) = run.filter(|r| r.fighting && r.started == started) {
        run.cut = Some(cut);
    }
}

/// Xuất trận. Gọi sau [`sync`].
pub fn start(p: &mut Player, now: u64) -> Result<(), GameError> {
    if let Some(r) = today(p, now) {
        return Err(if r.over() {
            TrialError::DoneToday
        } else {
            TrialError::AlreadyRunning
        }
        .into());
    }
    p.welfare.trial = Some(Run::new(p.character.level, day_of(now), now));
    Ok(())
}

/// Trả Kim đánh tiếp ải vừa thua, đúng giá `agreed` đã đồng ý. Gọi [`enter`] ngay sau đó.
pub fn resume(cat: &Catalog, p: &mut Player, agreed: u32, now: u64) -> Result<(), GameError> {
    let price = active_today(p, now)?.resume(&cat.trials, agreed)?;
    wallet::pay(&mut p.character, Currency::Kim, price)?;
    Ok(())
}

/// Dừng leo: giữ quà mọi ải đã qua; đang chờ đánh tiếp hay trận vừa bỏ dở chưa đánh lại thì là chịu thua. Quản trị vừa tắt chế độ hay
/// nâng cấp vào thì họ không còn cách đánh tiếp, nên không tính là thua.
pub fn give_up(cat: &Catalog, p: &mut Player) -> Result<(), GameError> {
    let open = cat.trials.on() && p.character.level >= cat.trials.min_level;
    let run = active(p)?;
    run.finish(if !open {
        End::Quit
    } else if run.phase == Phase::Fallen {
        End::Lost
    } else if run.broken_off {
        End::Dropped
    } else {
        End::Quit
    });
    Ok(())
}

/// Dừng leo và nhận luôn quà vào túi. Túi đầy thì lỗi, lượt leo còn nguyên (nơi gọi bỏ nhân vật đã sửa dở).
pub fn leave(cat: &Catalog, p: &mut Player, now: u64, out: &mut Outcome) -> Result<(), GameError> {
    give_up(cat, p)?;
    if today(p, now).is_some_and(|r| !r.gifts.is_empty()) {
        claim(cat, p, now, out)?;
    }
    Ok(())
}

/// Nhận hết quà của lượt hôm nay vào túi, cả hoặc không gì. Sang ngày khác thì không nhận được nữa.
pub fn claim(cat: &Catalog, p: &mut Player, now: u64, out: &mut Outcome) -> Result<(), GameError> {
    let grants: Vec<Grant> = today(p, now)
        .filter(|r| r.over() && !r.claimed)
        .map(|r| r.gifts.iter().map(|g| g.item.grant()).collect())
        .unwrap_or_default();
    if grants.is_empty() {
        return Err(TrialError::NoGifts.into());
    }
    if !items::give(cat, p, &grants) {
        return Err(CommonError::FullBag.into());
    }
    if let Some(run) = &mut p.welfare.trial {
        run.claimed = true;
    }
    out.bag_changed = true;
    Ok(())
}

/// Ghi kết quả một trận ải. Trả `false` khi trận không còn thuộc lượt nào (quản trị vừa đặt lại lượt).
pub fn fought(cat: &Catalog, p: &mut Player, f: Fought, rng: &mut Rng, now: u64) -> bool {
    let Some(run) = p
        .welfare
        .trial
        .as_mut()
        .filter(|r| r.fighting && r.started == f.started)
    else {
        return false;
    };
    run.fighting = false;
    run.count.add(f.count);
    if f.won {
        run.won(&cat.trials, f.hp, f.max_hp, f.revived, rng);
    } else {
        run.revived |= f.revived;
        run.mob_hp = Some(f.mob_hp.max(1));
        run.fall(&cat.trials, End::Lost);
    }
    // Trận qua 0 giờ được đánh xong và tính cho ngày cũ, rồi lượt đó hết.
    if !run.over() && run.day != day_of(now) {
        run.finish(End::Day);
    }
    true
}
