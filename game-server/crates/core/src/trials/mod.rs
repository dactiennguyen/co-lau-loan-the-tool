//! Thập Nhị Ải: leo từng ải, mỗi ải một sứ quân có tuyệt chiêu, máu giữ qua ải (docs/remake/thap-nhi-ai-plan.md).
//! Thuần: `battle::Battle` mang [`Trial`] (chiêu, thẻ), handler giữ [`Run`] (lượt leo).

mod charge;
mod config;
mod messages;
mod run;

pub use charge::{Charge, Count, Event, Pass, Strike, Trial, PIECE};
pub use config::{problems, BlowDef, Card, CardRules, GateDef, Gem, Swap, TrialRules, GATES_MAX};
pub use messages::TrialError;
pub use run::{Held, Phase, Run, FULL, LEVEL_MAX, OFFER};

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
        .mob(run.gate(), run.level, run.risky)
        .ok_or(TrialError::WrongStep)?;
    player.hp = run.hp_of(player.max_hp);
    player.revived = run.revived;
    let vigor = run.hand.iter().find(|h| h.card == Card::Vigor);
    player.mp = vigor
        .map_or(0, |h| rules.cards.value(h.card, h.level))
        .min(player.max_mp);
    let mut b = Battle::new(0, &mob, player, rng);
    if gate.enraged {
        b.mob.rage = cat.battle.rage_full;
    }
    b.trial = Some(Box::new(Trial::new(rules, &gate.blow, &run.hand)));
    Ok((b, mob))
}

#[cfg(test)]
mod balance;
#[cfg(test)]
mod tests;
