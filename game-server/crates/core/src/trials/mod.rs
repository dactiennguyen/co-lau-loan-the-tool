//! Thập Nhị Ải: leo từng ải, mỗi ải một sứ quân có tuyệt chiêu, máu giữ qua ải (docs/rules/trials.md, kế hoạch: docs/remake/thap-nhi-ai-plan.md).
//! Thuần: `battle::Battle` mang [`Trial`] (chiêu, thẻ), nhân vật mang [`Run`] (lượt leo của ngày, `Welfare::trial`).

mod charge;
mod config;
mod day;
mod messages;
mod run;

pub use charge::{Charge, Count, Event, Pass, Strike, Trial, PIECE};
pub use config::{
    problems, warnings, BlowDef, Card, CardRules, GateDef, Gem, GiftBand, GiftRow, Swap,
    TrialRules, Trick, ANY_IN_ZONE, BRICKS, GATES_MAX, HALF_BOARD, OUT_OF_ZONE,
};
pub use day::{
    active, claim, cut, enter, fought, give_up, leave, resume, start, sync, today, Fought,
};
pub use messages::{TrialError, TrialNotice};
pub use run::{Cut, End, Got, Held, Phase, Run, Spin, FULL, LEVEL_MAX, OFFER};

use crate::battle::{Battle, Fighter};
use crate::data::{Catalog, MobDef};
use crate::rng::Rng;

/// Trận của ải kế; `player` là chỉ số đầy máu như trận thường.
pub fn battle(
    cat: &Catalog,
    run: &Run,
    mut player: Fighter,
    rng: Rng,
) -> Result<(Battle, MobDef), TrialError> {
    let rules = &cat.trials;
    let gate = rules.gates.get(run.gate()).ok_or(TrialError::WrongStep)?;
    let mob = rules
        .mob(run.gate(), run.risky)
        .ok_or(TrialError::WrongStep)?;
    player.hp = run.hp_of(player.max_hp);
    player.revived = run.revived;
    let vigor = run.hand.iter().find(|h| h.card == Card::Vigor);
    player.mp = vigor
        .map_or(0, |h| rules.cards.value(h.card, h.level))
        .min(player.max_mp);
    let mut b = Battle::new(0, &mob, player, rng);
    if let Some(hp) = run.mob_hp {
        b.mob.hp = hp.clamp(1, b.mob.max_hp);
    }
    if gate.enraged {
        b.mob.rage = cat.battle.rage_full;
    }
    let mut trial = Trial::new(rules, run.gate(), &run.hand, player.max_hp);
    let fires = run.hand.iter().find(|h| h.card == Card::FireBoard);
    let fires = fires.map_or(0, |h| rules.cards.value(h.card, h.level));
    b.light_swords(fires as usize);
    trial.meet(b.mob.hp, b.mob.max_hp);
    b.trial = Some(Box::new(trial));
    Ok((b, mob))
}

#[cfg(test)]
mod balance;
#[cfg(test)]
mod tests;
