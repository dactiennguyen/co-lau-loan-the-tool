//! Trận match-3 với quái do server tính; client chạy lại lượt từ viên mới và CRC. Luật: docs/rules/battle.md

mod messages;
pub mod pvp;
pub mod rewards;

pub use messages::{BattleError, BattleNotice};

use crate::action::GameError;
use crate::data::{BattleRules, BuffStat, Catalog, CritMode, MissMode, MobDef, SkillDef};
use crate::match3::{self, piece, AiWeights, Board, Move, RandomRefill, SIZE};
use crate::rng::Rng;
use crate::trials::{Pass, Trial};

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum Side {
    Player,
    Mob,
}

impl Side {
    pub fn other(self) -> Side {
        match self {
            Side::Player => Side::Mob,
            Side::Mob => Side::Player,
        }
    }
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum BattleResult {
    Won,
    Lost,
    Fled,
}

#[derive(Debug, Clone, Copy, PartialEq, Default)]
pub struct Fighter {
    pub hp: u32,
    pub max_hp: u32,
    pub mp: u32,
    pub max_mp: u32,
    pub rage: u32,
    pub level: u16,
    pub attack: u32,
    pub defense: u32,
    pub accuracy: i32,
    pub evasion: i32,
    /// %.
    pub crit: u32,
    /// Mỗi viên: tim cho HP, âm dương cho nội lực, đào cho nộ.
    pub heart: f64,
    pub yin: f64,
    pub peach: f64,
    /// % từ thú cưng (quái: 0). Hấp thu: giảm sát thương phải nhận; xuyên giáp: bỏ qua % phòng thủ đối thủ; cản đòn:
    /// cơ hội chặn hết một đòn đánh thường; hai chỉ số cuối nhân sát thương lên quái (luật project đặt,
    /// docs/rules/battle.md#chỉ-số-của-thú-cưng).
    pub absorb: u32,
    pub pierce: u32,
    pub block: u32,
    pub normal_vs_mob: u32,
    pub skill_vs_mob: u32,
    /// % hồi sinh (cánh; quái: 0): HP về 0 thì có bấy nhiêu % cơ hội sống lại với `revive_hp_percent`% HP tối đa, một
    /// lần mỗi trận (docs/rules/battle.md#hồi-sinh).
    pub revive: u32,
    /// Đã hồi sinh trong trận này.
    pub revived: bool,
}

impl Fighter {
    pub fn mob(m: &MobDef, max_mp: u32) -> Fighter {
        Fighter {
            hp: m.hp,
            max_hp: m.hp,
            mp: 0,
            max_mp,
            rage: 0,
            level: m.level,
            attack: m.attack,
            defense: m.defense,
            accuracy: m.accuracy,
            evasion: m.evasion,
            crit: m.crit,
            heart: m.heart,
            yin: m.yin,
            peach: m.peach,
            ..Fighter::default()
        }
    }
}

/// Chưa tính hụt, chí mạng, nộ.
pub fn hit3(a: &Fighter, d: &Fighter, r: &BattleRules) -> f64 {
    let gap = a.level as f64 - d.level as f64;
    let defense = d.defense as f64 * (100 - a.pierce.min(100)) as f64 / 100.0;
    a.attack as f64 * (1.0 + r.level_gap * gap).max(0.1) * r.defense_k / (r.defense_k + defense)
}

/// Sát thương sau `pct`% thêm (`pct` 0 trả đúng `v`, để trận cũ phát lại y hệt).
fn more(v: f64, pct: u32) -> f64 {
    if pct == 0 {
        return v;
    }
    v * (100 + pct) as f64 / 100.0
}

/// Xác suất (0..1) đòn kiếm của `a` vào `d` hụt, theo `[battle] miss_mode` rồi chặn trong `miss_min`..`miss_max`%
/// (docs/rules/battle.md#công-thức-hụt). Mặc định (`logistic`, 0–100%) đúng như game gốc.
pub fn miss_chance(a: &Fighter, d: &Fighter, r: &BattleRules) -> f64 {
    miss_rate(a.accuracy, d.evasion, r)
}

/// [`miss_chance`] theo Chính xác bên đánh và Né tránh bên bị đánh.
pub fn miss_rate(accuracy: i32, evasion: i32, r: &BattleRules) -> f64 {
    let max = r.miss_max.min(100) as f64 / 100.0;
    let min = (r.miss_min as f64 / 100.0).min(max);
    let p = match r.miss_mode {
        MissMode::Logistic => {
            let z = (evasion as f64 - accuracy as f64) / r.miss_scale;
            1.0 / (1.0 + (-z).exp())
        }
        MissMode::Ratio => {
            let e = evasion.max(0) as f64;
            let a = accuracy.max(0) as f64;
            if e <= 0.0 {
                0.0
            } else {
                max * e / (e + r.miss_k * a)
            }
        }
    };
    p.clamp(min, max)
}

/// Âm, NaN thành 0; quá lớn thành u32::MAX.
fn round(v: f64) -> u32 {
    v.round() as u32
}

struct SwordHit {
    damage: u32,
    missed: bool,
    blocked: bool,
    crit: bool,
    doubled: bool,
}

/// Đòn 3 kiếm chưa tính hụt, chí mạng, nộ: [`hit3`] khi đánh quái, [`pvp::pvp_hit3`] khi hai người chơi đánh nhau.
fn base_hit(pvp: bool, a: &Fighter, d: &Fighter, r: &BattleRules) -> f64 {
    if pvp {
        pvp::pvp_hit3(a, d)
    } else {
        hit3(a, d, r)
    }
}

/// Xác suất (0..1) đòn kỹ năng có K của `a` vào `d` bị né: `skill_miss_rate`% tỉ lệ hụt của đòn kiếm (0 = luôn trúng, như
/// game gốc).
pub(crate) fn skill_miss_chance(a: &Fighter, d: &Fighter, r: &BattleRules) -> f64 {
    if r.skill_miss_rate == 0 {
        return 0.0;
    }
    miss_chance(a, d, r) * r.skill_miss_rate.min(100) as f64 / 100.0
}

/// % chí mạng đòn kiếm của `atk` vào `def`, không quá `crit_cap` (docs/rules/battle.md#công-thức-chí-mạng).
pub fn crit_chance(atk: &Fighter, def: &Fighter, rules: &BattleRules) -> f64 {
    crit_rate(atk.crit, def.crit, rules)
}

/// [`crit_chance`] theo Chí mạng bên đánh và bên bị đánh. `flat` (mặc định): đúng Chí mạng bên đánh như game gốc;
/// `ratio`: nhân `crit_k` / (`crit_k` + Chí mạng bên bị đánh).
pub fn crit_rate(atk_crit: u32, def_crit: u32, rules: &BattleRules) -> f64 {
    match rules.crit_mode {
        CritMode::Flat => atk_crit.min(rules.crit_cap) as f64,
        CritMode::Ratio => (atk_crit as f64 * resist(def_crit, rules)).min(rules.crit_cap as f64),
    }
}

/// Phần Chí mạng bên đánh còn lại sau Chí mạng bên bị đánh (`ratio`).
fn resist(def_crit: u32, rules: &BattleRules) -> f64 {
    rules.crit_k / (rules.crit_k + def_crit as f64)
}

/// % chí mạng đòn kỹ năng có K của `atk` vào `def`: `skill_crit_rate`% của [`crit_rate`] trước trần, không quá
/// `crit_cap` (0 = như game gốc).
pub(crate) fn skill_crit_chance(atk: &Fighter, def: &Fighter, rules: &BattleRules) -> f64 {
    let base = match rules.crit_mode {
        CritMode::Flat => atk.crit as f64,
        CritMode::Ratio => atk.crit as f64 * resist(def.crit, rules),
    };
    (base * rules.skill_crit_rate as f64 / 100.0).min(rules.crit_cap as f64)
}

/// Sát thương đòn kỹ năng có K trước hấp thụ: phần kiếm `kiem` (đã tính nộ) cộng `k`, chí mạng thì nhân
/// `skill_crit_multiplier` lên cả hai (`skill_crit_on_k`) hay chỉ phần kiếm.
fn skill_damage(kiem: f64, k: u32, crit: bool, rules: &BattleRules) -> u32 {
    match (crit, rules.skill_crit_on_k) {
        (false, _) => round(kiem).saturating_add(k),
        (true, true) => round((kiem + k as f64) * rules.skill_crit_multiplier),
        (true, false) => round(kiem * rules.skill_crit_multiplier).saturating_add(k),
    }
}

/// Đòn `swords` kiếm của `atk` vào `def` (chưa trừ hấp thụ): hụt, cản đòn, chí mạng, nộ đầy thì gấp đôi rồi về 0. Đòn hụt
/// cũng tốn nộ đầy như game gốc (docs/rules/battle.md#nộ-đầy); đòn bị cản thì không.
#[allow(clippy::too_many_arguments)]
fn sword_hit(
    rng: &mut Rng,
    rage: &mut u32,
    atk: &Fighter,
    def: &Fighter,
    swords: u32,
    vs_mob: u32,
    pvp: bool,
    rules: &BattleRules,
) -> SwordHit {
    let mut h = SwordHit {
        damage: 0,
        missed: false,
        blocked: false,
        crit: false,
        doubled: false,
    };
    if rng.next_f64() < miss_chance(atk, def, rules) {
        h.missed = true;
        if *rage >= rules.rage_full {
            *rage = 0;
        }
    } else if def.block > 0 && rng.next_f64() * 100.0 < def.block as f64 {
        // Chỉ bốc số khi có cản đòn: trận không có thú giữ nguyên dãy số cũ.
        h.blocked = true;
    } else {
        let mut d = more(swords as f64 * base_hit(pvp, atk, def, rules) / 3.0, vs_mob);
        if rng.next_f64() * 100.0 < crit_chance(atk, def, rules) {
            d *= rules.crit_multiplier;
            h.crit = true;
        }
        if *rage >= rules.rage_full {
            d *= 2.0;
            h.doubled = true;
            *rage = 0;
        }
        h.damage = round(d).max(1);
    }
    h
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Turn {
    pub side: Side,
    pub mv: Move,
    /// Theo thứ tự lấp.
    pub spawns: Vec<i16>,
    pub cleared: [u32; 7],
    pub damage: u32,
    /// Sát thương của đòn trước khi chặn bằng máu còn lại của bên bị đánh: số nổi trên client. Game gốc hiện số này cả
    /// ở nhát kết liễu (máu còn 50, đòn 300 → "-300"; docs/rules/battle.md#số-sát-thương-hiện). `damage` là máu thật bị trừ.
    pub hit: u32,
    pub missed: bool,
    /// Đòn đánh thường bị cản đòn chặn hết (thú cưng).
    pub blocked: bool,
    pub crit: bool,
    pub doubled: bool,
    pub heal: u32,
    pub mana: u32,
    /// Số lượt thêm của nước này (`flags[1]` của game gốc): docs/rules/battle.md#thêm-lượt
    pub extra_turns: u8,
    /// Đối thủ của bên đi vừa hồi sinh trong nước này (docs/rules/battle.md#hồi-sinh).
    pub revived: bool,
    pub reshuffled: Option<Board>,
    pub crc: u32,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum BoardEffect {
    /// Cột × hàng.
    Areas {
        width: u8,
        height: u8,
        min: u8,
        max: u8,
    },
    Random {
        min: u8,
        max: u8,
    },
    Rows(u8),
    Cols(u8),
    Fire {
        min: u8,
        max: u8,
    },
}

/// `chance` tính %; tăng chỉ số của người dùng: 100.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct StatChange {
    pub stat: BuffStat,
    pub amount: u32,
    pub turns: u8,
    pub chance: u8,
    /// `amount` là % chỉ số gốc của bên được tăng (`Buff::percent`).
    pub percent: bool,
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct SkillUse {
    pub id: u32,
    pub mp: u32,
    /// K: kỹ năng có K > 0 đánh `W × (3 + số kiếm ăn được) + K`; né theo `[battle] skill_miss_rate`, chí mạng theo
    /// `[battle] skill_crit_*` (mặc định không né, không chí mạng, như game gốc).
    pub damage: u32,
    pub heal: u32,
    pub heal_percent: u32,
    pub board: Option<BoardEffect>,
    /// %.
    pub keep_turn: u8,
    pub buff: Option<StatChange>,
    pub weaken: Option<StatChange>,
    /// `(% cơ hội, HP)`: hút tối đa bấy nhiêu HP trong phần sát thương vừa gây.
    pub drain: Option<(u8, u32)>,
    /// % nội lực tối đa của đối phương.
    pub sap: u8,
}

impl SkillUse {
    /// Kỹ năng quái dùng: như [`SkillUse::of`], riêng tăng chỉ số có `mob_amount` thì cộng thẳng số đó.
    pub fn of_mob(k: &SkillDef, level: u8) -> SkillUse {
        let mut u = Self::of(k, level);
        if let (Some(c), Some(m)) = (
            u.buff.as_mut(),
            k.buff.as_ref().and_then(|b| b.mob_amount.as_ref()),
        ) {
            c.amount = m.at(level);
            c.percent = false;
        }
        u
    }

    pub fn of(k: &SkillDef, level: u8) -> SkillUse {
        let board = if let Some(a) = &k.areas {
            let (min, max) = a.range(level);
            Some(BoardEffect::Areas {
                width: a.width,
                height: a.height,
                min,
                max,
            })
        } else if let Some(r) = &k.random {
            Some(BoardEffect::Random {
                min: r.min.at(level),
                max: r.max.at(level),
            })
        } else if let Some(n) = &k.rows {
            Some(BoardEffect::Rows(n.at(level)))
        } else if let Some(n) = &k.cols {
            Some(BoardEffect::Cols(n.at(level)))
        } else {
            k.fire.as_ref().map(|r| BoardEffect::Fire {
                min: r.min.at(level),
                max: r.max.at(level),
            })
        };
        SkillUse {
            id: k.id,
            mp: k.mp.at(level),
            damage: k.damage.at(level),
            heal: k.heal.at(level),
            heal_percent: k.heal_percent.at(level),
            board,
            keep_turn: k.keep_turn.at(level),
            buff: k.buff.as_ref().map(|b| StatChange {
                stat: b.stat,
                amount: b.amount.at(level),
                turns: b.turns.at(level),
                chance: 100,
                percent: b.percent,
            }),
            weaken: k.weaken.as_ref().map(|w| StatChange {
                stat: BuffStat::Defense,
                amount: w.amount.at(level),
                turns: w.turns.at(level),
                chance: w.chance.at(level),
                percent: false,
            }),
            drain: k
                .drain
                .as_ref()
                .map(|d| (d.chance.at(level), d.hp.at(level))),
            sap: k.sap.as_ref().map_or(0, |x| x.at(level)),
        }
    }
}

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Effect {
    pub side: Side,
    pub skill: u32,
    pub stat: BuffStat,
    pub amount: i64,
    /// Kể cả nước sắp tới.
    pub left: u8,
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Cast {
    /// Chỉ số hàng × 8 + cột; ô biến thành kiếm lửa khi `fire`.
    pub cells: Vec<u8>,
    pub fire: bool,
    pub spawns: Vec<i16>,
    pub cleared: [u32; 7],
    pub damage: u32,
    /// Sát thương của đòn trước khi chặn bằng máu còn lại của bên bị đánh: số nổi trên client. Game gốc hiện số này cả
    /// ở nhát kết liễu (máu còn 50, đòn 300 → "-300"; docs/rules/battle.md#số-sát-thương-hiện). `damage` là máu thật bị trừ.
    pub hit: u32,
    /// Kỹ năng có K bị né (`skill_miss_rate`), hay kiếm rơi theo chuỗi của kỹ năng không có K hụt như nước đi.
    pub missed: bool,
    pub crit: bool,
    pub doubled: bool,
    pub heal: u32,
    pub mana: u32,
    /// Số lượt thêm của nước này (`flags[1]` của game gốc): docs/rules/battle.md#thêm-lượt
    pub extra_turns: u8,
    /// Đã cộng vào HP người dùng, không gồm trong `heal`.
    pub drained: u32,
    pub sapped: u32,
    pub weakened: bool,
    /// Đối thủ của bên dùng kỹ năng vừa hồi sinh (docs/rules/battle.md#hồi-sinh).
    pub revived: bool,
    pub reshuffled: Option<Board>,
    pub crc: u32,
}

pub fn mob_skills(cat: &Catalog, m: &MobDef) -> Vec<SkillUse> {
    cat.mob_skills(m)
        .into_iter()
        .filter(|k| k.usable())
        .map(|k| SkillUse::of_mob(k, cat.battle.mob_skill_level))
        .collect()
}

#[derive(Debug, Clone, PartialEq, Eq)]
pub enum MobAction {
    Move(Box<Turn>),
    Cast(SkillUse, Box<Cast>),
}

#[derive(Debug, Clone, Copy)]
enum Strike {
    Swords,
    Skill(u32),
}

struct Gains {
    damage: u32,
    /// Trước khi chặn bằng máu còn lại (`Turn::hit`).
    hit: u32,
    missed: bool,
    blocked: bool,
    crit: bool,
    doubled: bool,
    heal: u32,
    mana: u32,
    /// Đối thủ vừa hồi sinh.
    revived: bool,
}

/// Giữ thứ tự bốc.
fn pick(rng: &mut Rng, mut from: Vec<usize>, n: usize) -> Vec<usize> {
    let n = n.min(from.len());
    for i in 0..n {
        let j = i + rng.below(from.len() - i);
        from.swap(i, j);
    }
    from.truncate(n);
    from
}

fn between(rng: &mut Rng, min: u8, max: u8) -> usize {
    let (lo, hi) = (min.min(max) as usize, max.max(min) as usize);
    lo + rng.below(hi - lo + 1)
}

#[derive(Debug, Clone)]
pub struct Battle {
    pub spawn_id: u32,
    pub mob_id: u32,
    pub board: Board,
    pub rng: Rng,
    pub player: Fighter,
    pub mob: Fighter,
    pub turn: Side,
    /// Chỉ nhận khi thắng.
    pub exp: u64,
    /// Số thỏi vàng người chơi đã ăn: thắng thì thành điểm thanh vàng (docs/rules/gold-bar.md).
    pub gold: u64,
    pub dealt: u64,
    pub effects: Vec<Effect>,
    pub casts: u32,
    pub mob_actions: u32,
    pub result: Option<BattleResult>,
    /// Thắng mà không có thưởng của trận (boss bản đồ máu chung bị người khác hạ): vẫn tính nhiệm vụ.
    pub no_reward: bool,
    /// docs/rules/battle.md#đầu-hàng
    pub surrendered: bool,
    /// Lượt thêm còn lại của bên đang đi: docs/rules/battle.md#thêm-lượt
    pub bonus: u8,
    /// Trận tính giờ (Bạch Hổ, Luyện Ngục): người chơi đi liên tục, quái không đi viên mà đánh theo đồng hồ
    /// ([`Battle::timed_blow`]); docs/rules/battle.md#trận-tính-giờ
    pub timed: bool,
    /// Trận hai người chơi (Khiêu chiến, [`Battle::pvp`]): `player` là người mời, `mob` là người được mời; sát thương theo
    /// [`pvp::pvp_hit3`], không % lên quái, không EXP, Xu (docs/rules/arena.md#trận).
    pub pvp: bool,
    /// Trận với boss lang thang: mọi đòn của quái (theo đồng hồ ở trận tính giờ; ăn kiếm, kỹ năng gây sát thương ở trận
    /// theo lượt) trừ theo % máu tối đa của người chơi thay vì Tấn công (docs/rules/boss.md#boss-lang-thang).
    pub pct_blow: Option<PctBlow>,
    /// Trận của Thập Nhị Ải: tuyệt chiêu của sứ quân và thẻ của người chơi. `None`: trận như thường, không bốc thêm số nào.
    pub trial: Option<Box<Trial>>,
}

/// Đòn của boss lang thang: mỗi đòn trừ `lo`–`hi`% máu tối đa của người chơi, `kill`% đòn trừ hết máu. Không hụt, không
/// cản, không hấp thụ, không theo P.Thủ (chủ game 18/12: người chơi mạnh không đứng mãi được).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct PctBlow {
    pub lo: u8,
    pub hi: u8,
    pub kill: u8,
}

impl PctBlow {
    /// Bốc một đòn vào `def`: sát thương (chưa chặn bằng máu còn lại) và có phải đòn trừ hết máu không.
    fn strike(self, rng: &mut Rng, def: &Fighter) -> (u32, bool) {
        let kill = rng.next_f64() * 100.0 < self.kill.min(100) as f64;
        let pct = between(rng, self.lo, self.hi) as u64;
        let hit = if kill {
            def.hp
        } else {
            ((def.max_hp as u64 * pct).div_ceil(100)).max(1) as u32
        };
        (hit, kill)
    }
}

/// Một đòn theo đồng hồ của quái trong trận tính giờ.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Blow {
    pub damage: u32,
    /// Sát thương của đòn trước khi chặn bằng máu còn lại của bên bị đánh: số nổi trên client. Game gốc hiện số này cả
    /// ở nhát kết liễu (máu còn 50, đòn 300 → "-300"; docs/rules/battle.md#số-sát-thương-hiện). `damage` là máu thật bị trừ.
    pub hit: u32,
    pub missed: bool,
    /// Cản đòn (thú cưng) chặn hết.
    pub blocked: bool,
    pub crit: bool,
    /// Người chơi vừa hồi sinh (docs/rules/battle.md#hồi-sinh).
    pub revived: bool,
}

impl Battle {
    pub fn new(spawn_id: u32, mob: &MobDef, player: Fighter, mut rng: Rng) -> Battle {
        let board = match3::new_board(&mut rng);
        Battle {
            spawn_id,
            mob_id: mob.id,
            board,
            rng,
            mob: Fighter::mob(mob, player.max_mp),
            player,
            turn: Side::Player,
            exp: 0,
            gold: 0,
            dealt: 0,
            effects: Vec::new(),
            casts: 0,
            mob_actions: 0,
            result: None,
            no_reward: false,
            surrendered: false,
            bonus: 0,
            timed: false,
            pvp: false,
            pct_blow: None,
            trial: None,
        }
    }

    /// Trận khiêu chiến: `a` (người mời) ở chỗ `player`, `b` ở chỗ `mob`, mã spawn và quái 0, `first` đi trước.
    pub fn pvp(a: Fighter, b: Fighter, first: Side, mut rng: Rng) -> Battle {
        let board = match3::new_board(&mut rng);
        Battle {
            spawn_id: 0,
            mob_id: 0,
            board,
            rng,
            player: a,
            mob: b,
            turn: first,
            exp: 0,
            gold: 0,
            dealt: 0,
            effects: Vec::new(),
            casts: 0,
            mob_actions: 0,
            result: None,
            no_reward: false,
            surrendered: false,
            bonus: 0,
            timed: false,
            pvp: true,
            pct_blow: None,
            trial: None,
        }
    }

    /// Boss thế giới (Bạch Hổ): máu trong trận là máu chung, tim không hồi máu chung, đánh như cùng cấp với người
    /// chơi (không hệ số chênh cấp hai chiều) vì người cấp 30–155 cùng đánh một con cấp 155, và Tấn công, P.Thủ theo
    /// bậc của người chơi (`Joined`, docs/rules/boss.md#luật).
    pub fn world_boss(&mut self, j: &crate::boss::Joined) {
        self.mob.hp = j.hp;
        self.mob.max_hp = j.max_hp;
        self.mob.heart = 0.0;
        self.mob.level = self.player.level;
        self.mob.attack = j.attack;
        self.mob.defense = j.defense;
    }

    /// Cùng trận nhìn từ bên kia: đổi chỗ hai bên, hiệu ứng, lượt và thắng thua. Server gửi gói trận cho người được mời
    /// theo bản này để client nào cũng thấy mình là bên 0 (docs/rules/arena.md#gói).
    pub fn mirrored(&self) -> Battle {
        let mut b = self.clone();
        std::mem::swap(&mut b.player, &mut b.mob);
        b.turn = b.turn.other();
        for e in &mut b.effects {
            e.side = e.side.other();
        }
        b.result = b.result.map(|r| match r {
            BattleResult::Won => BattleResult::Lost,
            BattleResult::Lost => BattleResult::Won,
            BattleResult::Fled => BattleResult::Fled,
        });
        b
    }

    /// Tấn công, P.Thủ không dưới 0.
    pub fn stats(&self, side: Side) -> Fighter {
        let mut f = match side {
            Side::Player => self.player,
            Side::Mob => self.mob,
        };
        for e in self.effects.iter().filter(|e| e.side == side) {
            let add = |v: i64| (v + e.amount).clamp(0, u32::MAX as i64) as u32;
            match e.stat {
                BuffStat::Attack => f.attack = add(f.attack as i64),
                BuffStat::Defense => f.defense = add(f.defense as i64),
                BuffStat::Evasion => {
                    f.evasion =
                        (f.evasion as i64 + e.amount).clamp(i32::MIN as i64, i32::MAX as i64) as i32
                }
            }
        }
        f
    }

    /// Chỉ số gốc của một bên, chưa tính hiệu ứng: tăng theo % (`Buff::percent`) tính trên số này nên không cộng dồn với
    /// tăng của kỹ năng khác.
    fn base(&self, side: Side, stat: BuffStat) -> i64 {
        let f = match side {
            Side::Player => &self.player,
            Side::Mob => &self.mob,
        };
        match stat {
            BuffStat::Attack => f.attack as i64,
            BuffStat::Defense => f.defense as i64,
            BuffStat::Evasion => f.evasion as i64,
        }
    }

    fn tick(&mut self) {
        for e in &mut self.effects {
            e.left = e.left.saturating_sub(1);
        }
        self.effects.retain(|e| e.left > 0);
    }

    /// Cùng kỹ năng đang có trên bên đó thì làm mới.
    fn apply(&mut self, side: Side, skill: u32, stat: BuffStat, amount: i64, turns: u8) {
        self.effects
            .retain(|e| !(e.side == side && e.skill == skill));
        if turns > 0 {
            self.effects.push(Effect {
                side,
                skill,
                stat,
                amount,
                left: turns,
            });
        }
    }

    fn gain(
        &mut self,
        side: Side,
        o: &match3::Outcome,
        strike: Strike,
        cast: bool,
        extra_heal: u32,
        rules: &BattleRules,
    ) -> Gains {
        let swords = o.count(piece::SWORD);
        let (atk, def) = (self.stats(side), self.stats(side.other()));
        let (me, foe) = match side {
            Side::Player => (&mut self.player, &mut self.mob),
            Side::Mob => (&mut self.mob, &mut self.player),
        };
        let (mut damage, mut missed, mut crit, mut doubled) = (0, false, false, false);
        let mut blocked = false;
        let rage_before = me.rage;
        let pvp = self.pvp;
        // % sát thương từ thẻ và lúc sứ quân choáng, tính trước khi máu đổi trong nước này.
        let mut trial = match (&self.trial, side) {
            (Some(t), Side::Player) => t.damage_percent(me.hp, me.max_hp, o.extra_turn(), cast),
            _ => 100,
        };
        // Người chơi đánh quái: % lên quái của người chơi; trận hai người chơi thì không có.
        let vs_mob = |skill: bool| match side {
            _ if pvp => 0,
            Side::Player if skill => atk.skill_vs_mob,
            Side::Player => atk.normal_vs_mob,
            Side::Mob => 0,
        };
        // Boss lang thang: đòn nào cũng trừ theo % máu, không hụt, không cản, không hấp thụ, không gấp đôi theo nộ.
        let pct = self.pct_blow.filter(|_| side == Side::Mob);
        match strike {
            Strike::Swords if swords == 0 => {}
            _ if pct.is_some() => {
                (damage, crit) = pct.map_or((0, false), |p| p.strike(&mut self.rng, foe));
            }
            Strike::Skill(k) => {
                // Né trước mọi thứ như đòn kiếm: hụt thì 0, nộ giữ nguyên. Chỉ bốc số khi có thể né: mặc định (0%) giữ
                // nguyên dãy số cũ.
                let miss = skill_miss_chance(&atk, &def, rules);
                if miss > 0.0 && self.rng.next_f64() < miss {
                    missed = true;
                } else {
                    let mut h = more(base_hit(pvp, &atk, &def, rules), vs_mob(true));
                    if me.rage >= rules.rage_full {
                        h *= 2.0;
                        doubled = true;
                        me.rage = 0;
                    }
                    // Chỉ bốc số khi có thể chí mạng: mặc định (0%) và quái không chí mạng giữ nguyên dãy số cũ.
                    let chance = skill_crit_chance(&atk, &def, rules);
                    crit = chance > 0.0 && self.rng.next_f64() * 100.0 < chance;
                    damage = skill_damage(h * (3 + swords) as f64 / 3.0, k, crit, rules);
                }
            }
            Strike::Swords if me.attack > 0 => {
                let h = sword_hit(
                    &mut self.rng,
                    &mut me.rage,
                    &atk,
                    &def,
                    swords,
                    vs_mob(false),
                    pvp,
                    rules,
                );
                (damage, missed, blocked, crit, doubled) =
                    (h.damage, h.missed, h.blocked, h.crit, h.doubled);
            }
            Strike::Swords => {}
        }
        if damage > 0 && def.absorb > 0 && pct.is_none() {
            damage = round(damage as f64 * (100 - def.absorb.min(100)) as f64 / 100.0).max(1);
        }
        if side == Side::Mob {
            trial = self.trial.as_ref().map_or(100, |t| t.mob_percent());
        }
        if damage > 0 && trial != 100 {
            damage = round(damage as f64 * trial as f64 / 100.0).max(1);
        }
        // Khiên của người chơi trong trận ải đỡ trước cho máu.
        let mut riposte = 0;
        if let (Side::Mob, Some(t)) = (side, self.trial.as_deref_mut()) {
            let whole = damage;
            (damage, riposte) = t.absorb(damage);
            blocked |= whole > 0 && damage == 0;
        }
        let hit = damage;
        damage = damage.min(foe.hp);
        foe.hp -= damage;
        let wanted = round(o.count(piece::HEART) as f64 * me.heart).saturating_add(extra_heal);
        let heal = wanted.min(me.max_hp.saturating_sub(me.hp));
        me.hp += heal;
        let mana =
            round(o.count(piece::YIN_YANG) as f64 * me.yin).min(me.max_mp.saturating_sub(me.mp));
        me.mp += mana;
        // Nước vừa tốn nộ đầy thì đào của chính nước đó không cộng (docs/rules/battle.md#nộ-đầy).
        let mut blaze = 0;
        if let (Side::Player, Some(t)) = (side, self.trial.as_deref_mut()) {
            t.overheal(wanted - heal);
            blaze = o.fires.iter().sum::<u32>() * t.blaze;
        }
        if me.rage >= rage_before {
            me.rage = me
                .rage
                .saturating_add(round(o.count(piece::PEACH) as f64 * me.peach))
                .saturating_add(blaze)
                .min(rules.rage_full);
        }
        let down = foe.hp == 0;
        self.riposte(riposte);
        let revived = down && self.revive(side.other(), rules);
        if self.side_hp(side.other()) == 0 {
            self.result = Some(if side == Side::Player {
                BattleResult::Won
            } else {
                BattleResult::Lost
            });
        }
        if side == Side::Player && !pvp {
            self.dealt += damage as u64;
            self.exp += o.count(piece::DROP) as u64 * rules.exp_per_drop
                + o.count(piece::STAR) as u64 * rules.exp_per_star;
            self.gold += o.count(piece::GOLD) as u64;
        }
        Gains {
            damage,
            hit,
            missed,
            blocked,
            crit,
            doubled,
            heal,
            mana,
            revived,
        }
    }

    /// Khiên vỡ, thẻ Phản Kích đánh trả `percent`% máu tối đa của sứ quân. Như mũi tên, không bao giờ hạ gục: trận chỉ thắng ở lượt
    /// của người chơi.
    fn riposte(&mut self, percent: u32) {
        let hit = (self.mob.max_hp as u64 * percent as u64).div_ceil(100) as u32;
        let damage = hit.min(self.mob.hp.saturating_sub(1));
        self.mob.hp -= damage;
        self.dealt += damage as u64;
    }

    /// Biến nhiều nhất `n` viên kiếm trên bàn thành kiếm lửa (thẻ Hỏa Trận). Cùng loại viên nên không sinh hàng mới.
    pub fn light_swords(&mut self, n: usize) {
        if n == 0 {
            return;
        }
        let swords = (0..SIZE * SIZE)
            .filter(|&i| self.board.cells[i] == piece::SWORD)
            .collect();
        for i in pick(&mut self.rng, swords, n) {
            self.board.cells[i] = piece::FIRE_SWORD;
        }
    }

    /// Kỹ năng của người chơi với giá nội lực trong trận này (thẻ Tiết Khí).
    pub fn priced(&self, k: SkillUse) -> SkillUse {
        let off = self.trial.as_ref().map_or(0, |t| t.thrift);
        SkillUse {
            mp: (k.mp * (100 - off)).div_ceil(100),
            ..k
        }
    }

    fn fire_share(&self) -> f64 {
        self.trial
            .as_ref()
            .map_or(match3::FIRE_SHARE_OF_SWORDS, |t| t.fire_share())
    }

    /// Phần của nước đi có tính cho bên đi: trong trận ải, viên người chơi phá dưới nước thì không.
    fn seen(&self, side: Side, o: &match3::Outcome) -> match3::Outcome {
        match &self.trial {
            Some(t) if side == Side::Player => t.seen(o),
            _ => o.clone(),
        }
    }

    /// Viên người chơi vừa phá tính vào hai thanh của tuyệt chiêu; Phản làm sứ quân mất máu thì cộng vào sát thương của nước này.
    fn tally(&mut self, side: Side, o: &match3::Outcome, g: &mut Gains) {
        if side != Side::Player || self.result.is_some() {
            return;
        }
        let (percent, refund) = self
            .trial
            .as_deref_mut()
            .map_or((0, 0), |t| (t.tally(o), t.take_refund()));
        self.player.mp = (self.player.mp + refund).min(self.player.max_mp);
        if percent == 0 {
            return;
        }
        let hit = ((self.mob.max_hp as u64 * percent as u64).div_ceil(100)) as u32;
        let damage = hit.min(self.mob.hp);
        self.mob.hp -= damage;
        self.dealt += damage as u64;
        g.damage = g.damage.saturating_add(damage);
        g.hit = g.hit.saturating_add(hit);
        (g.missed, g.blocked) = (false, false);
        if self.mob.hp == 0 {
            self.result = Some(BattleResult::Won);
        }
    }

    fn trial_pass(&mut self) -> Pass {
        let (hp, max_hp) = (self.mob.hp, self.mob.max_hp);
        let pass = self.trial.as_deref_mut().map_or(Pass::Normal, |t| {
            t.watch(hp, max_hp);
            t.pass_turn()
        });
        self.trial_toll();
        pass
    }

    /// Một lượt tụ chiêu vừa qua: sứ quân bắn tên, hồi máu, hút nội lực. Tên không bao giờ hạ gục, để thua hay hồi sinh chỉ xảy ra
    /// ở lượt của sứ quân.
    fn trial_toll(&mut self) {
        let Some(toll) = self.trial.as_deref_mut().map(Trial::take_toll) else {
            return;
        };
        let part = |max: u32, percent: u32| (max as u64 * percent as u64).div_ceil(100) as u32;
        let (damage, riposte) = self.shielded(part(self.player.max_hp, toll.arrow));
        self.player.hp -= damage.min(self.player.hp.saturating_sub(1));
        self.riposte(riposte);
        let mended =
            part(self.mob.max_hp, toll.mend).min(self.mob.max_hp.saturating_sub(self.mob.hp));
        self.mob.hp += mended;
        let drained = part(self.player.max_mp, toll.drain).min(self.player.mp);
        self.player.mp -= drained;
        if let Some(t) = self.trial.as_deref_mut() {
            t.paid(mended, drained);
        }
    }

    /// [`Trial::absorb`]; trận thường thì sát thương giữ nguyên.
    fn shielded(&mut self, damage: u32) -> (u32, u32) {
        self.trial
            .as_deref_mut()
            .map_or((damage, 0), |t| t.absorb(damage))
    }

    /// Tuyệt chiêu của sứ quân thay cho lượt của nó: trừ `percent`% máu tối đa, không hụt, không cản, không hấp thụ.
    /// Gửi đi như một kỹ năng không đụng bàn.
    fn trial_blow(&mut self, b: crate::trials::Strike, rules: &BattleRules) -> (SkillUse, Cast) {
        self.mob_actions += 1;
        let hit = ((self.player.max_hp as u64 * b.per_10k as u64).div_ceil(10_000)) as u32;
        let (hit, riposte) = self.shielded(hit);
        let damage = hit.min(self.player.hp);
        self.player.hp -= damage;
        self.riposte(riposte);
        let revived = self.player.hp == 0 && self.revive(Side::Player, rules);
        if self.player.hp == 0 {
            self.result = Some(BattleResult::Lost);
        }
        let reshuffled = self.end_turn(Side::Mob, 0);
        let k = SkillUse {
            id: b.skill,
            mp: 0,
            damage: 0,
            heal: 0,
            heal_percent: 0,
            board: None,
            keep_turn: 0,
            buff: None,
            weaken: None,
            drain: None,
            sap: 0,
        };
        let c = Cast {
            cells: Vec::new(),
            fire: false,
            spawns: Vec::new(),
            cleared: [0; 7],
            damage,
            hit,
            missed: false,
            crit: false,
            doubled: false,
            heal: 0,
            mana: 0,
            extra_turns: 0,
            drained: 0,
            sapped: 0,
            weakened: false,
            revived,
            reshuffled,
            crc: self.board.crc32(),
        };
        (k, c)
    }

    fn side_hp(&self, side: Side) -> u32 {
        match side {
            Side::Player => self.player.hp,
            Side::Mob => self.mob.hp,
        }
    }

    fn end_turn(&mut self, side: Side, extra_turns: u8) -> Option<Board> {
        self.tick();
        if self.result.is_none() {
            self.bonus = self.bonus.saturating_add(extra_turns);
            if self.timed && side == Side::Player {
                // Trận tính giờ: lượt luôn là của người chơi, lượt thêm không có nghĩa.
                self.bonus = 0;
            } else if self.bonus > 0 {
                self.bonus -= 1;
            } else if side == Side::Player && self.trial_pass() == Pass::Stunned {
                // Sứ quân mất lượt: người chơi đi tiếp, hiệu ứng vẫn bớt như quái vừa đi một nước.
                self.tick();
            } else {
                self.turn = side.other();
            }
        }
        if self.result.is_none() && match3::legal_moves(&self.board).is_empty() {
            match3::reshuffle(&mut self.board, &mut self.rng);
            Some(self.board.clone())
        } else {
            None
        }
    }

    pub fn play(&mut self, side: Side, mv: Move, rules: &BattleRules) -> Result<Turn, GameError> {
        if self.result.is_some() {
            return Err(BattleError::Over.into());
        }
        if self.turn != side {
            return Err(BattleError::NotYourTurn.into());
        }
        if !match3::is_legal(&self.board, &mv) {
            return Err(BattleError::BadMove.into());
        }
        self.board.swap(&mv);
        let fire = self.fire_share();
        let mut refill = RandomRefill {
            rng: &mut self.rng,
            fire,
            drawn: Vec::new(),
        };
        let o = match3::settle(&mut self.board, Some(&mut refill));
        let spawns = refill.drawn;
        let seen = self.seen(side, &o);
        let mut g = self.gain(side, &seen, Strike::Swords, false, 0, rules);
        self.tally(side, &seen, &mut g);
        let extra_turns = if self.result.is_none() {
            o.extra_turns
        } else {
            0
        };
        let reshuffled = self.end_turn(side, extra_turns);
        Ok(Turn {
            side,
            mv,
            spawns,
            cleared: o.cleared,
            damage: g.damage,
            hit: g.hit,
            missed: g.missed,
            blocked: g.blocked,
            crit: g.crit,
            doubled: g.doubled,
            heal: g.heal,
            mana: g.mana,
            extra_turns,
            revived: g.revived,
            reshuffled,
            crc: self.board.crc32(),
        })
    }

    pub fn mob_turn(
        &mut self,
        ai: &AiWeights,
        skills: &[SkillUse],
        rules: &BattleRules,
    ) -> Option<MobAction> {
        if self.result.is_some() || self.turn != Side::Mob {
            return None;
        }
        if let Some(blow) = self.trial.as_deref_mut().and_then(Trial::strike) {
            let (k, c) = self.trial_blow(blow, rules);
            return Some(MobAction::Cast(k, Box::new(c)));
        }
        let ready: Vec<SkillUse> = skills
            .iter()
            .filter(|k| k.mp <= self.mob.mp)
            .copied()
            .collect();
        self.mob_actions += 1;
        if !ready.is_empty() && self.rng.next_f64() < rules.mob_skill_chance {
            let k = ready[self.rng.below(ready.len())];
            let c = self.cast(Side::Mob, &k, rules).ok()?;
            return Some(MobAction::Cast(k, Box::new(c)));
        }
        let mv = match3::mob_choose(&self.board, ai, &mut self.rng)?;
        self.play(Side::Mob, mv, rules)
            .ok()
            .map(|t| MobAction::Move(Box::new(t)))
    }

    fn targets(&mut self, e: BoardEffect) -> Vec<usize> {
        let n = SIZE;
        let rng = &mut self.rng;
        let mut cells = match e {
            BoardEffect::Areas {
                width,
                height,
                min,
                max,
            } => {
                let (w, h) = (width as usize, height as usize);
                let spots: Vec<usize> = (0..=n - h)
                    .flat_map(|r| (0..=n - w).map(move |c| r * n + c))
                    .collect();
                let count = between(rng, min, max);
                let mut out = Vec::new();
                for a in pick(rng, spots, count) {
                    for r in a / n..a / n + h {
                        for c in a % n..a % n + w {
                            if !out.contains(&(r * n + c)) {
                                out.push(r * n + c);
                            }
                        }
                    }
                }
                out
            }
            BoardEffect::Random { min, max } => {
                let count = between(rng, min, max);
                pick(rng, (0..n * n).collect(), count)
            }
            BoardEffect::Rows(k) => pick(rng, (0..n).collect(), k as usize)
                .into_iter()
                .flat_map(|r| (0..n).map(move |c| r * n + c))
                .collect(),
            BoardEffect::Cols(k) => pick(rng, (0..n).collect(), k as usize)
                .into_iter()
                .flat_map(|c| (0..n).map(move |r| r * n + c))
                .collect(),
            BoardEffect::Fire { min, max } => {
                let count = between(rng, min, max);
                let plain = (0..n * n)
                    .filter(|&i| {
                        self.board.cells[i] >= 0 && !piece::is_special(self.board.cells[i])
                    })
                    .collect();
                pick(rng, plain, count)
            }
        };
        cells.sort_unstable();
        cells
    }

    pub fn cast(
        &mut self,
        side: Side,
        k: &SkillUse,
        rules: &BattleRules,
    ) -> Result<Cast, GameError> {
        if self.result.is_some() {
            return Err(BattleError::Over.into());
        }
        if self.turn != side {
            return Err(BattleError::NotYourTurn.into());
        }
        let me = match side {
            Side::Player => &mut self.player,
            Side::Mob => &mut self.mob,
        };
        if me.mp < k.mp {
            return Err(BattleError::NoMana {
                need: k.mp,
                have: me.mp,
            }
            .into());
        }
        me.mp -= k.mp;
        if side == Side::Player {
            self.casts += 1;
        }
        let extra_heal = k
            .heal
            .saturating_add(round(me.max_hp as f64 * k.heal_percent as f64 / 100.0));
        let cells = match k.board {
            Some(e) => self.targets(e),
            None => Vec::new(),
        };
        let fire = matches!(k.board, Some(BoardEffect::Fire { .. }));
        let share = self.fire_share();
        let mut refill = RandomRefill {
            rng: &mut self.rng,
            fire: share,
            drawn: Vec::new(),
        };
        let o = if fire {
            for &i in &cells {
                self.board.cells[i] = piece::FIRE_SWORD;
            }
            match3::settle(&mut self.board, Some(&mut refill))
        } else if cells.is_empty() {
            match3::Outcome::default()
        } else {
            match3::destroy(&mut self.board, &cells, Some(&mut refill))
        };
        let spawns = refill.drawn;
        let strike = if k.damage > 0 {
            Strike::Skill(k.damage)
        } else {
            Strike::Swords
        };
        let seen = self.seen(side, &o);
        let mut g = self.gain(side, &seen, strike, true, extra_heal, rules);
        let missed = g.missed;
        self.tally(side, &seen, &mut g);
        // Kỹ năng có K bị né (`skill_miss_rate`): không gây gì lên đối thủ (hút máu, hút nội lực, làm yếu); hồi máu, tăng
        // chỉ số, bàn cờ và nội lực đã tốn vẫn như thường.
        let dodged = k.damage > 0 && missed;
        let mut drained = 0;
        if let (false, Some((chance, hp))) = (dodged, k.drain) {
            if self.roll(chance) {
                let me = match side {
                    Side::Player => &mut self.player,
                    Side::Mob => &mut self.mob,
                };
                let wanted = hp.min(g.damage);
                drained = wanted.min(me.max_hp.saturating_sub(me.hp));
                me.hp += drained;
                if let (Side::Player, Some(t)) = (side, self.trial.as_deref_mut()) {
                    t.overheal(wanted - drained);
                }
            }
        }
        let foe = match side {
            Side::Player => &mut self.mob,
            Side::Mob => &mut self.player,
        };
        let sapped = if dodged {
            0
        } else {
            round(foe.max_mp as f64 * k.sap as f64 / 100.0).min(foe.mp)
        };
        foe.mp -= sapped;
        let weakened = match k.weaken {
            Some(w) => !dodged && self.result.is_none() && self.roll(w.chance),
            None => false,
        };
        let lucky = k.keep_turn > 0 && self.rng.next_f64() * 100.0 < k.keep_turn as f64;
        let extra_turns = if self.result.is_none() {
            o.extra_turns.saturating_add(lucky as u8)
        } else {
            0
        };
        let reshuffled = self.end_turn(side, extra_turns);
        // Hiệu ứng mới thêm sau `end_turn`: chưa bớt nước nào, tác dụng từ nước kế tiếp.
        if let (true, Some(w)) = (weakened, k.weaken) {
            self.apply(side.other(), k.id, w.stat, -(w.amount as i64), w.turns);
        }
        if let (None, Some(b)) = (self.result, k.buff) {
            let amount = if b.percent {
                self.base(side, b.stat) * b.amount as i64 / 100
            } else {
                b.amount as i64
            };
            self.apply(side, k.id, b.stat, amount, b.turns);
        }
        Ok(Cast {
            cells: cells.into_iter().map(|i| i as u8).collect(),
            fire,
            spawns,
            cleared: o.cleared,
            damage: g.damage,
            hit: g.hit,
            missed: g.missed,
            crit: g.crit,
            doubled: g.doubled,
            heal: g.heal,
            mana: g.mana,
            extra_turns,
            drained,
            sapped,
            weakened,
            revived: g.revived,
            reshuffled,
            crc: self.board.crc32(),
        })
    }

    /// HP của `side` vừa về 0: còn lượt hồi sinh (cánh) thì bốc `revive`%, trúng thì sống lại với `revive_hp_percent`% HP
    /// tối đa, một lần mỗi trận (docs/rules/battle.md#hồi-sinh). Không có % hồi sinh thì không bốc số: trận cũ phát lại
    /// y hệt.
    fn revive(&mut self, side: Side, rules: &BattleRules) -> bool {
        let f = match side {
            Side::Player => self.player,
            Side::Mob => self.mob,
        };
        if f.hp > 0 || f.revive == 0 || f.revived {
            return false;
        }
        if self.rng.next_f64() * 100.0 >= f.revive.min(100) as f64 {
            return false;
        }
        let f = match side {
            Side::Player => &mut self.player,
            Side::Mob => &mut self.mob,
        };
        f.revived = true;
        f.hp = ((f.max_hp as u64 * rules.revive_hp_percent as u64 / 100) as u32).max(1);
        true
    }

    /// 100 và 0 không bốc số.
    fn roll(&mut self, chance: u8) -> bool {
        match chance {
            0 => false,
            100.. => true,
            c => self.rng.next_f64() * 100.0 < c as f64,
        }
    }

    /// Dùng bình: tốn một lượt như một nước (hiệu ứng bớt một nước). Còn lượt thêm thì bớt một và bên đó đi tiếp, hết thì chuyển
    /// lượt như [`Battle::skip`] (`docs/rules/battle.md#thêm-lượt`). Trả bên vừa dùng.
    pub fn spend_turn(&mut self) -> Side {
        let side = self.turn;
        if self.result.is_none() && !self.timed && self.bonus > 0 {
            self.bonus -= 1;
            self.tick();
            return side;
        }
        self.skip()
    }

    pub fn skip(&mut self) -> Side {
        let side = self.turn;
        if self.result.is_none() {
            self.bonus = 0;
            if !self.timed {
                self.turn = side.other();
                if side == Side::Player {
                    if let Some(t) = self.trial.as_deref_mut() {
                        t.skipped();
                    }
                    self.trial_toll();
                }
            }
            self.tick();
        }
        side
    }

    /// Trận tính giờ: số giây tới đòn kế của quái, bốc đều trong `timed_blow_secs`.
    pub fn next_blow_secs(&mut self, rules: &BattleRules) -> u32 {
        let (lo, hi) = rules.timed_blow_secs;
        between(&mut self.rng, lo, hi) as u32
    }

    /// Trận tính giờ: quái đánh một đòn theo đồng hồ, bằng một nước ăn 3 kiếm của nó (hụt, cản đòn, chí mạng, hấp thụ như
    /// đòn kiếm; quái không ăn viên nên không có nộ). `None` khi trận đã xong hay không phải trận tính giờ.
    pub fn timed_blow(&mut self, rules: &BattleRules) -> Option<Blow> {
        if !self.timed || self.result.is_some() {
            return None;
        }
        self.mob_actions += 1;
        if let Some(p) = self.pct_blow {
            return Some(self.pct_hit(p, rules));
        }
        let (atk, def) = (self.stats(Side::Mob), self.stats(Side::Player));
        let mut h = SwordHit {
            damage: 0,
            missed: false,
            blocked: false,
            crit: false,
            doubled: false,
        };
        if self.mob.attack > 0 {
            h = sword_hit(
                &mut self.rng,
                &mut self.mob.rage,
                &atk,
                &def,
                3,
                0,
                false,
                rules,
            );
        }
        let mut damage = h.damage;
        if damage > 0 && def.absorb > 0 {
            damage = round(damage as f64 * (100 - def.absorb.min(100)) as f64 / 100.0).max(1);
        }
        let hit = damage;
        damage = damage.min(self.player.hp);
        self.player.hp -= damage;
        let revived = self.player.hp == 0 && self.revive(Side::Player, rules);
        if self.player.hp == 0 {
            self.result = Some(BattleResult::Lost);
        }
        Some(Blow {
            damage,
            hit,
            missed: h.missed,
            blocked: h.blocked,
            crit: h.crit,
            revived,
        })
    }

    /// Đòn theo % máu tối đa ([`PctBlow`]); `crit` khi là đòn trừ hết máu.
    fn pct_hit(&mut self, p: PctBlow, rules: &BattleRules) -> Blow {
        let (hit, kill) = p.strike(&mut self.rng, &self.player);
        let damage = hit.min(self.player.hp);
        self.player.hp -= damage;
        let revived = self.player.hp == 0 && self.revive(Side::Player, rules);
        if self.player.hp == 0 {
            self.result = Some(BattleResult::Lost);
        }
        Blow {
            damage,
            hit,
            missed: false,
            blocked: false,
            crit: kill,
            revived,
        }
    }

    pub fn flee(&mut self) {
        if self.result.is_none() {
            self.result = Some(BattleResult::Fled);
        }
    }

    pub fn surrender(&mut self) {
        if self.result.is_none() {
            self.surrendered = true;
        }
        self.flee();
    }

    /// Ngoài 1 của mỗi trận (`items::wear`; docs/rules/items.md#độ-bền).
    pub fn roll_wear(&mut self, rules: &BattleRules) -> [u32; 6] {
        let mut extra = [0u32; 6];
        for (slot, e) in extra.iter_mut().enumerate() {
            let (n, chance) = if slot == 0 {
                (self.casts, rules.wear_skill_chance)
            } else {
                (self.mob_actions, rules.wear_hit_chance)
            };
            *e = (0..n).filter(|_| self.rng.next_f64() < chance).count() as u32;
        }
        extra
    }

    pub fn roll_drops(&mut self, mob: &MobDef) -> Vec<(u32, u16)> {
        mob.drops
            .iter()
            .filter(|d| self.rng.next_f64() < d.chance)
            .map(|d| (d.item, d.qty))
            .collect()
    }
}

#[cfg(test)]
mod tests;
