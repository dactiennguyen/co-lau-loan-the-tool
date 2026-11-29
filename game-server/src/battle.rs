//! Trận đấu match-3 với quái, do server tính. Server giữ bàn và bộ sinh số; client chỉ gửi nước đi.
//!
//! Mỗi lượt: kiểm nước đi hợp lệ, đổi chỗ, chạy hết chuỗi (`match3::settle`) với viên mới ngẫu nhiên, rồi tính
//! hiệu quả cho bên vừa đi theo số viên đã ăn (kể cả viên bị nổ). Công thức đo trên game gốc (F2,
//! docs/app/events/07-auto-battle.md#công-thức-sát-thương):
//!
//! | Viên | Hiệu quả |
//! |---|---|
//! | kiếm (cả kiếm lửa) | `n` kiếm gây `n × H / 3`, `H` là đòn 3 kiếm (`hit3`); có thể hụt (gây 0) hay chí mạng; nộ đầy thì gấp đôi rồi nộ về 0 |
//! | tim | hồi `heart` HP mỗi viên (người chơi: theo Thể Lực) |
//! | âm dương | thêm `yin` nội lực mỗi viên (theo Nội Lực), tới `max_mp` |
//! | đào | thêm `peach` nộ mỗi viên (theo Cường Lực), tối đa `rage_full`, tính sau sát thương của chính lượt đó |
//! | giọt nước, sao, vàng | chỉ người chơi: EXP, Xu, nhận khi thắng |
//!
//! Có đoạn ≥ 4 thì bên đó đi tiếp. Hết nước thì server xếp lại bàn. HP đối thủ về 0 là hết trận.
//! Kỹ năng (`cast`): tốn nội lực, phá quân hay biến quân thành kiếm lửa, bàn rơi như sau một nước đi; viên bị phá tính
//! như viên ăn được; kỹ năng có K đánh `W × (3 + số kiếm ăn được) + K`, không hụt. Hiệu ứng nhiều lượt (`Effect`):
//! tăng chỉ số của người dùng, giảm P.Thủ của đối phương, kéo dài một số nước của cả hai bên; hút máu, trừ nội lực
//! tính ngay (docs/app/events/07-auto-battle.md#hiệu-ứng-nhiều-lượt-của-kỹ-năng-2911).
//! Gói gửi xuống mang danh sách viên mới đã rơi và CRC của bàn: client chạy lại bằng `ListRefill` và tự kiểm.

use crate::match3::{self, piece, AiWeights, Board, Move, RandomRefill, SIZE};
use crate::rng::Rng;
use crate::world::{BattleRules, BuffStat, Catalog, MobDef, SkillDef};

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

/// Một bên trong trận.
#[derive(Debug, Clone, Copy, PartialEq)]
pub struct Fighter {
    pub hp: u32,
    pub max_hp: u32,
    /// Nội lực: vào trận là 0, hết trận là mất.
    pub mp: u32,
    pub max_mp: u32,
    pub rage: u32,
    pub level: u16,
    pub attack: u32,
    pub defense: u32,
    pub accuracy: i32,
    pub evasion: i32,
    /// Chí mạng (%).
    pub crit: u32,
    /// HP mỗi viên tim, nội lực mỗi viên âm dương, nộ mỗi viên đào.
    pub heart: f64,
    pub yin: f64,
    pub peach: f64,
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
        }
    }
}

/// Đòn 3 kiếm của `a` đánh `d`, chưa tính hụt, chí mạng, nộ:
/// `Tấn công × (1 + level_gap × chênh cấp) × defense_k / (defense_k + P.Thủ)`. Hệ số cấp không dưới 0,1.
pub fn hit3(a: &Fighter, d: &Fighter, r: &BattleRules) -> f64 {
    let gap = a.level as f64 - d.level as f64;
    a.attack as f64 * (1.0 + r.level_gap * gap).max(0.1) * r.defense_k
        / (r.defense_k + d.defense as f64)
}

/// Xác suất đòn kiếm của `a` hụt `d`: `1 / (1 + e^(−(Né tránh của d − Chính xác của a) / miss_scale))`.
pub fn miss_chance(a: &Fighter, d: &Fighter, r: &BattleRules) -> f64 {
    let z = (d.evasion as f64 - a.accuracy as f64) / r.miss_scale;
    1.0 / (1.0 + (-z).exp())
}

/// Số thực sang u32, làm tròn (âm, NaN thành 0; quá lớn thành u32::MAX).
fn round(v: f64) -> u32 {
    v.round() as u32
}

/// Một lượt đã đi, đủ để client chạy lại.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Turn {
    pub side: Side,
    pub mv: Move,
    /// Viên mới rơi xuống, theo thứ tự lấp.
    pub spawns: Vec<i16>,
    pub cleared: [u32; 7],
    pub damage: u32,
    /// Đòn kiếm hụt (sát thương 0 dù có ăn kiếm).
    pub missed: bool,
    /// Chí mạng.
    pub crit: bool,
    /// Sát thương được nhân đôi nhờ nộ đầy.
    pub doubled: bool,
    pub heal: u32,
    pub mana: u32,
    pub extra_turn: bool,
    /// Bàn sau khi xếp lại (khi hết nước).
    pub reshuffled: Option<Board>,
    /// CRC của bàn cuối lượt (sau khi xếp lại nếu có).
    pub crc: u32,
}

/// Cách một kỹ năng tác động lên bàn, ở một cấp. Cách chọn ô đo trên game gốc (bộ F3, docs/app/events/
/// 07-auto-battle.md#kỹ-năng-phá-quân-2911): số vùng, số quân bốc đều trong `min..=max`; mỗi vùng tính từ góc trên
/// trái, các góc khác nhau bốc đều trên cả bàn (vùng có thể chồng nhau); hàng, cột khác nhau bốc đều.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub enum BoardEffect {
    /// Phá vùng `width × height` (cột × hàng).
    Areas {
        width: u8,
        height: u8,
        min: u8,
        max: u8,
    },
    /// Phá quân ngẫu nhiên.
    Random {
        min: u8,
        max: u8,
    },
    Rows(u8),
    Cols(u8),
    /// Biến quân thường thành kiếm lửa (không phá).
    Fire {
        min: u8,
        max: u8,
    },
}

/// Đổi một chỉ số trong `turns` nước, với xác suất `chance`% (tăng chỉ số của người dùng: 100).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct StatChange {
    pub stat: BuffStat,
    pub amount: u32,
    pub turns: u8,
    pub chance: u8,
}

/// Một kỹ năng ở một cấp, như trận dùng (`SkillUse::of`).
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct SkillUse {
    pub id: u32,
    pub mp: u32,
    /// K. Kỹ năng có K > 0 đánh `W × (3 + số kiếm ăn được) + K`, không hụt, không chí mạng.
    pub damage: u32,
    pub heal: u32,
    pub heal_percent: u32,
    pub board: Option<BoardEffect>,
    /// Phần trăm cơ hội được đi tiếp.
    pub keep_turn: u8,
    /// Tăng chỉ số của người dùng (Đại Lực Công, Kim Cang Hộ Thể, Lôi Thần Nhập Thể).
    pub buff: Option<StatChange>,
    /// Có tỉ lệ giảm P.Thủ của đối phương (Chấn Lôi Ma Công).
    pub weaken: Option<StatChange>,
    /// `(phần trăm cơ hội, HP)`: hút tối đa bấy nhiêu HP trong phần sát thương vừa gây (Hỏa Long Chưởng…).
    pub drain: Option<(u8, u32)>,
    /// Trừ bấy nhiêu phần trăm nội lực tối đa của đối phương (Độc Thủy Ám Thuật).
    pub sap: u8,
}

impl SkillUse {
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
            }),
            weaken: k.weaken.as_ref().map(|w| StatChange {
                stat: BuffStat::Defense,
                amount: w.amount.at(level),
                turns: w.turns.at(level),
                chance: w.chance.at(level),
            }),
            drain: k
                .drain
                .as_ref()
                .map(|d| (d.chance.at(level), d.hp.at(level))),
            sap: k.sap.as_ref().map_or(0, |x| x.at(level)),
        }
    }
}

/// Hiệu ứng nhiều lượt đang có trên một bên: kỹ năng tăng chỉ số của chính bên đó, hay giảm P.Thủ do đối phương gây.
///
/// Như game gốc (bộ F3, Kim Cang Hộ Thể của quái): hiệu ứng kéo dài `turns` nước kể từ nước ngay sau nước dùng kỹ
/// năng, đếm mọi nước của cả hai bên, cả nước được đi tiếp. Mất lượt vì hết giờ hay dùng bình cũng tính là một
/// nước. Dùng lại cùng kỹ năng khi hiệu ứng còn thì làm mới (lượng và số nước của lần sau), không cộng dồn.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Effect {
    /// Bên mang hiệu ứng.
    pub side: Side,
    /// Kỹ năng gây ra.
    pub skill: u32,
    pub stat: BuffStat,
    /// Lượng tăng (dương) hay giảm (âm).
    pub amount: i64,
    /// Số nước còn tác dụng, kể cả nước sắp tới.
    pub left: u8,
}

/// Kết quả một lần dùng kỹ năng, đủ để client chạy lại.
#[derive(Debug, Clone, PartialEq, Eq)]
pub struct Cast {
    /// Ô bị phá, hoặc ô biến thành kiếm lửa (`fire`), theo chỉ số hàng × 8 + cột.
    pub cells: Vec<u8>,
    pub fire: bool,
    /// Viên mới rơi xuống, theo thứ tự lấp.
    pub spawns: Vec<i16>,
    /// Số viên mỗi loại đã ăn: bị phá và rơi theo chuỗi.
    pub cleared: [u32; 7],
    pub damage: u32,
    /// Kiếm rơi theo chuỗi của kỹ năng không có K đánh như nước đi: có thể hụt hay chí mạng.
    pub missed: bool,
    pub crit: bool,
    /// Phần kiếm được nhân đôi nhờ nộ đầy.
    pub doubled: bool,
    pub heal: u32,
    pub mana: u32,
    pub extra_turn: bool,
    /// HP hút được (`drain` trúng), đã cộng vào HP người dùng, không gồm trong `heal`.
    pub drained: u32,
    /// Nội lực đối phương bị trừ (`sap`).
    pub sapped: u32,
    /// `weaken` trúng: đối phương bị giảm P.Thủ.
    pub weakened: bool,
    pub reshuffled: Option<Board>,
    pub crc: u32,
}

/// Kỹ năng quái dùng được (`Catalog::mob_skills`, kỹ năng không có hiệu ứng nào thì bỏ) ở cấp `mob_skill_level`.
pub fn mob_skills(cat: &Catalog, m: &MobDef) -> Vec<SkillUse> {
    cat.mob_skills(m)
        .into_iter()
        .filter(|k| k.usable())
        .map(|k| SkillUse::of(k, cat.battle.mob_skill_level))
        .collect()
}

/// Việc quái làm trong một lượt.
#[derive(Debug, Clone, PartialEq, Eq)]
pub enum MobAction {
    Move(Box<Turn>),
    Cast(SkillUse, Box<Cast>),
}

/// Đòn của một lượt: nước đi (kiếm có thể hụt, chí mạng) hay kỹ năng có K (`W × (3 + kiếm) + K`).
#[derive(Debug, Clone, Copy)]
enum Strike {
    Swords,
    Skill(u32),
}

/// Hiệu quả của các viên đã ăn cho bên vừa đi.
struct Gains {
    damage: u32,
    missed: bool,
    crit: bool,
    doubled: bool,
    heal: u32,
    mana: u32,
}

/// `n` phần tử khác nhau bốc đều trong `from` (giữ thứ tự bốc).
fn pick(rng: &mut Rng, mut from: Vec<usize>, n: usize) -> Vec<usize> {
    let n = n.min(from.len());
    for i in 0..n {
        let j = i + rng.below(from.len() - i);
        from.swap(i, j);
    }
    from.truncate(n);
    from
}

/// Số bốc đều trong `min..=max`.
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
    /// EXP, Xu người chơi gom được từ giọt nước, sao, vàng (chỉ nhận khi thắng).
    pub exp: u64,
    pub xu: u64,
    /// Tổng sát thương người chơi đã gây (bước nhiệm vụ "Gây N sát thương").
    pub dealt: u64,
    /// Hiệu ứng nhiều lượt đang có, của cả hai bên.
    pub effects: Vec<Effect>,
    /// Số lần người chơi dùng kỹ năng và số lượt đi của quái, để tính hao độ bền (`roll_wear`).
    pub casts: u32,
    pub mob_actions: u32,
    pub result: Option<BattleResult>,
}

impl Battle {
    /// Trận mới, người chơi đi trước. Nội lực hai bên bắt đầu từ 0, tối đa `player.max_mp`.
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
            xu: 0,
            dealt: 0,
            effects: Vec::new(),
            casts: 0,
            mob_actions: 0,
            result: None,
        }
    }

    /// Bên `side` như đang đánh: chỉ số gốc cộng các hiệu ứng đang có (Tấn công, P.Thủ không dưới 0).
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

    /// Hết một nước (của bên nào cũng vậy): mọi hiệu ứng bớt một nước, hết thì bỏ.
    fn tick(&mut self) {
        for e in &mut self.effects {
            e.left = e.left.saturating_sub(1);
        }
        self.effects.retain(|e| e.left > 0);
    }

    /// Thêm hiệu ứng `amount` lên chỉ số `stat` của bên `side` do kỹ năng `skill`, trong `turns` nước; cùng kỹ năng
    /// đang có trên bên đó thì làm mới.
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

    /// Các viên `o` đã ăn tính cho bên `side`: sát thương (`strike`), tim, âm dương, đào; giọt nước, sao, vàng của
    /// người chơi. `extra_heal` cộng vào phần hồi máu. Hết trận thì ghi kết quả.
    fn gain(
        &mut self,
        side: Side,
        o: &match3::Outcome,
        strike: Strike,
        extra_heal: u32,
        rules: &BattleRules,
    ) -> Gains {
        let swords = o.count(piece::SWORD);
        // Đòn tính theo chỉ số đang có (cả tăng, giảm của hiệu ứng).
        let (atk, def) = (self.stats(side), self.stats(side.other()));
        let (me, foe) = match side {
            Side::Player => (&mut self.player, &mut self.mob),
            Side::Mob => (&mut self.mob, &mut self.player),
        };
        let (mut damage, mut missed, mut crit, mut doubled) = (0, false, false, false);
        match strike {
            Strike::Skill(k) => {
                let mut h = hit3(&atk, &def, rules);
                if me.rage >= rules.rage_full {
                    h *= 2.0;
                    doubled = true;
                    me.rage = 0;
                }
                damage = round(h * (3 + swords) as f64 / 3.0).saturating_add(k);
            }
            Strike::Swords if swords > 0 && me.attack > 0 => {
                if self.rng.next_f64() < miss_chance(&atk, &def, rules) {
                    missed = true;
                } else {
                    let mut d = swords as f64 * hit3(&atk, &def, rules) / 3.0;
                    if self.rng.next_f64() * 100.0 < me.crit as f64 {
                        d *= rules.crit_multiplier;
                        crit = true;
                    }
                    if me.rage >= rules.rage_full {
                        d *= 2.0;
                        doubled = true;
                        me.rage = 0;
                    }
                    damage = round(d).max(1);
                }
            }
            Strike::Swords => {}
        }
        damage = damage.min(foe.hp);
        foe.hp -= damage;
        let heal = round(o.count(piece::HEART) as f64 * me.heart)
            .saturating_add(extra_heal)
            .min(me.max_hp.saturating_sub(me.hp));
        me.hp += heal;
        let mana =
            round(o.count(piece::YIN_YANG) as f64 * me.yin).min(me.max_mp.saturating_sub(me.mp));
        me.mp += mana;
        me.rage = me
            .rage
            .saturating_add(round(o.count(piece::PEACH) as f64 * me.peach))
            .min(rules.rage_full);
        if foe.hp == 0 {
            self.result = Some(if side == Side::Player {
                BattleResult::Won
            } else {
                BattleResult::Lost
            });
        }
        if side == Side::Player {
            self.dealt += damage as u64;
            self.exp += o.count(piece::DROP) as u64 * rules.exp_per_drop
                + o.count(piece::STAR) as u64 * rules.exp_per_star;
            self.xu += o.count(piece::GOLD) as u64 * rules.xu_per_gold;
        }
        Gains {
            damage,
            missed,
            crit,
            doubled,
            heal,
            mana,
        }
    }

    /// Hết một nước của `side`: hiệu ứng bớt một nước, hết lượt (trừ khi được đi tiếp), xếp lại bàn khi hết nước.
    /// Trả bàn mới nếu có xếp lại.
    fn end_turn(&mut self, side: Side, extra_turn: bool) -> Option<Board> {
        self.tick();
        if self.result.is_none() && !extra_turn {
            self.turn = side.other();
        }
        if self.result.is_none() && match3::legal_moves(&self.board).is_empty() {
            match3::reshuffle(&mut self.board, &mut self.rng);
            Some(self.board.clone())
        } else {
            None
        }
    }

    /// Bên `side` đi nước `mv`. Lỗi: hết trận, chưa tới lượt, nước không hợp lệ.
    pub fn play(
        &mut self,
        side: Side,
        mv: Move,
        rules: &BattleRules,
    ) -> Result<Turn, &'static str> {
        if self.result.is_some() {
            return Err("Trận đã kết thúc");
        }
        if self.turn != side {
            return Err("Chưa tới lượt");
        }
        if !match3::is_legal(&self.board, &mv) {
            return Err("Nước đi không hợp lệ");
        }
        self.board.swap(&mv);
        let mut refill = RandomRefill {
            rng: &mut self.rng,
            drawn: Vec::new(),
        };
        let o = match3::settle(&mut self.board, Some(&mut refill));
        let spawns = refill.drawn;
        let g = self.gain(side, &o, Strike::Swords, 0, rules);
        let extra_turn = o.extra_turn && self.result.is_none();
        let reshuffled = self.end_turn(side, extra_turn);
        Ok(Turn {
            side,
            mv,
            spawns,
            cleared: o.cleared,
            damage: g.damage,
            missed: g.missed,
            crit: g.crit,
            doubled: g.doubled,
            heal: g.heal,
            mana: g.mana,
            extra_turn,
            reshuffled,
            crc: self.board.crc32(),
        })
    }

    /// Lượt của quái, như game gốc: có kỹ năng đủ nội lực thì với xác suất `mob_skill_chance` dùng một kỹ năng bốc
    /// đều trong số đủ nội lực; không thì chọn nước theo trọng số `ai` (`Catalog::mob_ai`) rồi đi.
    /// `None` khi không phải lượt quái.
    pub fn mob_turn(
        &mut self,
        ai: &AiWeights,
        skills: &[SkillUse],
        rules: &BattleRules,
    ) -> Option<MobAction> {
        if self.result.is_some() || self.turn != Side::Mob {
            return None;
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

    /// Các ô kỹ năng `e` chọn trên bàn hiện tại.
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

    /// Bên `side` dùng kỹ năng `k`: tốn nội lực, tác động lên bàn (phá quân hay biến thành kiếm lửa) rồi bàn rơi
    /// như sau một nước đi; mọi viên bị phá hay rơi theo chuỗi tính như viên ăn được (`gain`). Kỹ năng có K đánh
    /// `W × (3 + kiếm) + K`. Rồi hút máu (trúng `drain`%: tối đa HP của kỹ năng, không quá sát thương vừa gây), trừ
    /// nội lực đối phương (`sap`% nội lực tối đa), giảm P.Thủ đối phương (trúng `weaken`%), tăng chỉ số của mình
    /// (`buff`); hai hiệu ứng sau bắt đầu từ nước kế tiếp. Được đi tiếp khi chuỗi có đoạn ≥ 4 hoặc trúng `keep_turn`%.
    pub fn cast(&mut self, side: Side, k: &SkillUse, rules: &BattleRules) -> Result<Cast, String> {
        if self.result.is_some() {
            return Err("Trận đã kết thúc".into());
        }
        if self.turn != side {
            return Err("Chưa tới lượt".into());
        }
        let me = match side {
            Side::Player => &mut self.player,
            Side::Mob => &mut self.mob,
        };
        if me.mp < k.mp {
            return Err(format!("Không đủ nội lực: cần {}, có {}", k.mp, me.mp));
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
        let mut refill = RandomRefill {
            rng: &mut self.rng,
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
        let g = self.gain(side, &o, strike, extra_heal, rules);
        let mut drained = 0;
        if let Some((chance, hp)) = k.drain {
            if self.roll(chance) {
                let me = match side {
                    Side::Player => &mut self.player,
                    Side::Mob => &mut self.mob,
                };
                drained = hp.min(g.damage).min(me.max_hp.saturating_sub(me.hp));
                me.hp += drained;
            }
        }
        let foe = match side {
            Side::Player => &mut self.mob,
            Side::Mob => &mut self.player,
        };
        let sapped = round(foe.max_mp as f64 * k.sap as f64 / 100.0).min(foe.mp);
        foe.mp -= sapped;
        let weakened = match k.weaken {
            Some(w) => self.result.is_none() && self.roll(w.chance),
            None => false,
        };
        let lucky = k.keep_turn > 0 && self.rng.next_f64() * 100.0 < k.keep_turn as f64;
        let extra_turn = (o.extra_turn || lucky) && self.result.is_none();
        let reshuffled = self.end_turn(side, extra_turn);
        // Hiệu ứng mới thêm sau `end_turn`: chưa bớt nước nào, tác dụng từ nước kế tiếp.
        if let (true, Some(w)) = (weakened, k.weaken) {
            self.apply(side.other(), k.id, w.stat, -(w.amount as i64), w.turns);
        }
        if let (None, Some(b)) = (self.result, k.buff) {
            self.apply(side, k.id, b.stat, b.amount as i64, b.turns);
        }
        Ok(Cast {
            cells: cells.into_iter().map(|i| i as u8).collect(),
            fire,
            spawns,
            cleared: o.cleared,
            damage: g.damage,
            missed: g.missed,
            crit: g.crit,
            doubled: g.doubled,
            heal: g.heal,
            mana: g.mana,
            extra_turn,
            drained,
            sapped,
            weakened,
            reshuffled,
            crc: self.board.crc32(),
        })
    }

    /// Trúng `chance`% (100: luôn, 0: không bao giờ; hai trường hợp này không bốc số).
    fn roll(&mut self, chance: u8) -> bool {
        match chance {
            0 => false,
            100.. => true,
            c => self.rng.next_f64() * 100.0 < c as f64,
        }
    }

    /// Bên đang đi mất lượt (hết giờ, hay đã dùng bình): tính là một nước, hiệu ứng bớt một nước.
    pub fn skip(&mut self) -> Side {
        let side = self.turn;
        if self.result.is_none() {
            self.turn = side.other();
            self.tick();
        }
        side
    }

    pub fn flee(&mut self) {
        if self.result.is_none() {
            self.result = Some(BattleResult::Fled);
        }
    }

    /// Độ bền mỗi ô trang bị mất thêm (ngoài 1 của mỗi trận, `items::wear`), như game gốc: vũ khí (ô 0) bốc
    /// `wear_skill_chance` cho mỗi lần dùng kỹ năng, các ô khác bốc riêng `wear_hit_chance` cho mỗi lượt của quái.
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

    /// Đồ rơi khi thắng: mỗi loại trong `drops` bốc thăm theo `chance`.
    pub fn roll_drops(&mut self, mob: &MobDef) -> Vec<(u32, u16)> {
        mob.drops
            .iter()
            .filter(|d| self.rng.next_f64() < d.chance)
            .map(|d| (d.item, d.qty))
            .collect()
    }
}

#[cfg(test)]
mod tests {
    use super::*;
    use crate::world::Catalog;

    /// Người chơi không bao giờ hụt, không chí mạng.
    fn player() -> Fighter {
        Fighter {
            hp: 100,
            max_hp: 100,
            mp: 0,
            max_mp: 100,
            rage: 0,
            level: 1,
            attack: 20,
            defense: 0,
            accuracy: 1_000_000,
            evasion: 0,
            crit: 0,
            heart: 3.0,
            yin: 2.0,
            peach: 5.0,
        }
    }

    /// Sát thương `n` kiếm theo công thức, như `play`.
    fn swords(n: u32, b: &Battle, double: bool) -> u32 {
        let h = hit3(&b.player, &b.mob, &BattleRules::default());
        round(n as f64 * h / 3.0 * if double { 2.0 } else { 1.0 }).max(1)
    }

    #[test]
    fn hit3_matches_the_measured_hits() {
        let r = BattleRules::default();
        let f = |level, attack, defense| Fighter {
            level,
            attack,
            defense,
            ..player()
        };
        // Ttuananh, Tấn công 160, cấp 34, đánh Cá Sấu cấp 31 (P.Thủ 24): đòn 3 kiếm 150.
        assert_eq!(round(hit3(&f(34, 160, 0), &f(31, 0, 24), &r)), 150);
        // Cá Sấu (Tấn công 109) đánh manina cấp 29, P.Thủ 24: 100–101 (đo 100).
        let h = hit3(&f(31, 109, 0), &f(29, 0, 24), &r);
        assert!((100.0..101.5).contains(&h), "{h}");
        // Né tránh bằng chính xác: hụt một nửa; chênh 130 về phía người đánh: hụt 27%.
        let (mut a, mut d) = (player(), player());
        a.accuracy = 200;
        d.evasion = 200;
        assert_eq!(miss_chance(&a, &d, &r), 0.5);
        a.accuracy = 330;
        assert!((miss_chance(&a, &d, &r) - 0.2689).abs() < 0.001);
    }

    fn sword_board() -> Board {
        // Hàng 7 "00123012": đổi (6,2)=0 với (7,2)=1 thành ba kiếm.
        let rows = [
            "01230123", "12301230", "23012301", "30123012", "01230123", "12301230", "23012301",
            "00123012",
        ];
        let mut b = Board::empty();
        for (r, row) in rows.iter().enumerate() {
            for (c, ch) in row.chars().enumerate() {
                b.set(r, c, ch.to_digit(10).unwrap() as i16);
            }
        }
        b
    }

    #[test]
    fn three_swords_hit_and_the_turn_passes() {
        let cat = Catalog::sample();
        let mob = cat.mob(1).unwrap();
        let mut b = Battle::new(1, mob, player(), Rng::new(1));
        b.board = sword_board();
        let rules = BattleRules::default();
        assert_eq!(
            b.play(Side::Mob, Move::new(6, 2, 7, 2), &rules)
                .unwrap_err(),
            "Chưa tới lượt"
        );
        assert_eq!(
            b.play(Side::Player, Move::new(0, 0, 0, 1), &rules)
                .unwrap_err(),
            "Nước đi không hợp lệ"
        );
        let t = b.play(Side::Player, Move::new(6, 2, 7, 2), &rules).unwrap();
        assert!(t.cleared[0] >= 3);
        assert!(!t.missed && !t.crit);
        assert_eq!(t.damage, swords(t.cleared[0], &b, false));
        assert_eq!(b.mob.hp, mob.hp - t.damage);
        assert_eq!(t.crc, b.board.crc32());
        assert!(b.board.is_full());
        if !t.extra_turn {
            assert_eq!(b.turn, Side::Mob);
            let Some(MobAction::Move(m)) = b.mob_turn(cat.mob_ai(mob), &[], &rules) else {
                panic!("không có kỹ năng thì quái đổi viên");
            };
            assert_eq!(m.side, Side::Mob);
            assert_eq!(b.player.hp, 100 - m.damage + m.heal);
        }
    }

    #[test]
    fn full_rage_doubles_the_next_sword_hit() {
        let cat = Catalog::sample();
        let mut b = Battle::new(1, cat.mob(1).unwrap(), player(), Rng::new(1));
        b.board = sword_board();
        b.player.rage = 100;
        let t = b
            .play(Side::Player, Move::new(6, 2, 7, 2), &BattleRules::default())
            .unwrap();
        assert!(t.doubled);
        assert_eq!(t.damage, swords(t.cleared[0], &b, true));
        assert!(b.player.rage < 100);
    }

    #[test]
    fn a_whole_battle_ends_with_a_winner() {
        let cat = Catalog::sample();
        let mob = cat.mob(1).unwrap();
        let rules = BattleRules::default();
        let skills = mob_skills(&cat, mob);
        let mut casts = 0;
        for seed in 0..20 {
            let mut b = Battle::new(1, mob, player(), Rng::new(seed));
            let mut turns = 0;
            while b.result.is_none() {
                turns += 1;
                assert!(turns < 2000, "trận không kết thúc (seed {seed})");
                match b.turn {
                    Side::Player => {
                        let mv = match3::legal_moves(&b.board)[0];
                        b.play(Side::Player, mv, &rules).unwrap();
                    }
                    Side::Mob => {
                        let a = b.mob_turn(cat.mob_ai(mob), &skills, &rules).unwrap();
                        casts += matches!(a, MobAction::Cast(..)) as u32;
                    }
                }
                assert!(!match3::legal_moves(&b.board).is_empty() || b.result.is_some());
            }
            match b.result.unwrap() {
                BattleResult::Won => assert_eq!(b.mob.hp, 0),
                BattleResult::Lost => assert_eq!(b.player.hp, 0),
                BattleResult::Fled => unreachable!(),
            }
        }
        assert!(casts > 0, "quái có nội lực thì có lúc dùng kỹ năng");
    }

    /// Kỹ năng không đụng bàn (để kiểm phần sát thương, hồi máu).
    fn plain(mp: u32, damage: u32, heal: u32) -> SkillUse {
        SkillUse {
            id: 1,
            mp,
            damage,
            heal,
            heal_percent: 0,
            board: None,
            keep_turn: 0,
            buff: None,
            weaken: None,
            drain: None,
            sap: 0,
        }
    }

    /// Game gốc (F3, 45 135 lượt quái đủ nội lực): đủ nội lực thì quái dùng kỹ năng ở 50% số lượt, bốc đều trong
    /// các kỹ năng đủ nội lực.
    #[test]
    fn mobs_cast_half_the_time_when_they_have_the_mana() {
        let cat = Catalog::sample();
        let mob = cat.mob(1).unwrap();
        let rules = BattleRules::default();
        let skills = mob_skills(&cat, mob);
        // Lợn Rừng (Hỏa): cả cây Hỏa ở cấp 1, kể cả Đại Lực Công (tăng tấn công).
        assert_eq!(
            skills.iter().map(|k| (k.id, k.mp)).collect::<Vec<_>>(),
            [
                (1000, 25),
                (1001, 50),
                (1002, 75),
                (1003, 50),
                (1004, 75),
                (1005, 100),
                (1006, 50),
                (1007, 75),
                (1008, 100)
            ]
        );
        let (mut casts, mut big, n) = (0, 0, 4000);
        for seed in 0..n {
            let mut b = Battle::new(1, mob, player(), Rng::new(seed));
            b.player.hp = 10_000;
            b.player.max_hp = 10_000;
            b.turn = Side::Mob;
            b.mob.mp = if seed % 2 == 0 { 30 } else { 60 };
            let mp = b.mob.mp;
            let h = hit3(&b.mob, &b.player, &rules);
            match b.mob_turn(cat.mob_ai(mob), &skills, &rules).unwrap() {
                MobAction::Cast(k, c) => {
                    casts += 1;
                    assert!(k.mp <= mp, "chỉ dùng kỹ năng đủ nội lực");
                    big += (k.mp == 50) as u32;
                    if k.damage > 0 {
                        let want = round(h * (3 + c.cleared[0]) as f64 / 3.0) + k.damage;
                        assert_eq!(c.damage, want, "{k:?} {c:?}");
                    }
                    assert_eq!(b.player.hp, 10_000 - c.damage);
                    assert_eq!(b.mob.mp, mp - k.mp + c.mana);
                }
                MobAction::Move(t) => assert_eq!(t.side, Side::Mob),
            }
        }
        let rate = casts as f64 / n as f64;
        assert!((0.46..0.54).contains(&rate), "{rate}");
        // Có 60 nội lực (nửa số trận): Hỏa Cầu Thuật và ba kỹ năng 50 nội lực, mỗi cái một phần tư.
        let share = big as f64 / casts as f64;
        assert!((0.32..0.43).contains(&share), "{share}");
        // Hết nội lực: luôn đổi viên.
        let mut b = Battle::new(1, mob, player(), Rng::new(1));
        b.turn = Side::Mob;
        b.mob.mp = 24;
        assert!(matches!(
            b.mob_turn(cat.mob_ai(mob), &skills, &rules),
            Some(MobAction::Move(_))
        ));
    }

    #[test]
    fn a_skill_hits_like_three_swords_plus_its_damage() {
        let cat = Catalog::sample();
        let r = BattleRules::default();
        let mut b = Battle::new(1, cat.mob(1).unwrap(), player(), Rng::new(1));
        b.mob.hp = 1000;
        b.mob.max_hp = 1000;
        assert_eq!(
            b.cast(Side::Player, &plain(25, 11, 0), &r).unwrap_err(),
            "Không đủ nội lực: cần 25, có 0"
        );
        b.player.mp = 60;
        b.player.hp = 90;
        let h3 = swords(3, &b, false);
        // Không phá ô nào: W × 3 + K.
        let c = b.cast(Side::Player, &plain(25, 11, 20), &r).unwrap();
        assert_eq!((c.damage, c.heal, c.doubled), (h3 + 11, 10, false));
        assert!(c.cells.is_empty() && c.spawns.is_empty());
        assert_eq!(
            (b.mob.hp, b.player.mp, b.player.hp, b.turn),
            (1000 - h3 - 11, 35, 100, Side::Mob)
        );
        assert_eq!(
            b.cast(Side::Player, &plain(25, 11, 0), &r).unwrap_err(),
            "Chưa tới lượt"
        );
        // Nộ đầy: phần kiếm gấp đôi, K không.
        b.turn = Side::Player;
        b.player.rage = 100;
        let c = b.cast(Side::Player, &plain(25, 11, 0), &r).unwrap();
        assert_eq!(
            (c.damage, c.doubled, b.player.rage),
            (swords(3, &b, true) + 11, true, 0)
        );
        // Hàn Lưu Thánh Thủy: hồi 11% HP tối đa, không đánh.
        b.turn = Side::Player;
        b.player.mp = 50;
        b.player.hp = 50;
        let heal = SkillUse::of(cat.skill(4001).unwrap(), 1);
        let c = b.cast(Side::Player, &heal, &r).unwrap();
        assert_eq!((c.damage, c.heal, b.player.hp), (0, 11, 61));
        b.turn = Side::Player;
        b.player.mp = 25;
        b.mob.hp = 5;
        assert_eq!(
            b.cast(Side::Player, &plain(25, 11, 0), &r).unwrap().damage,
            5
        );
        assert_eq!(b.result, Some(BattleResult::Won));
    }

    /// Chạy lại `c` trên `before` như client: phải ra đúng bàn của server.
    fn replays(before: &Board, c: &Cast, after: &Board) {
        let mut t = before.clone();
        let mut refill = match3::ListRefill {
            list: &c.spawns,
            used: 0,
        };
        let cells: Vec<usize> = c.cells.iter().map(|&i| i as usize).collect();
        if c.fire {
            for &i in &cells {
                t.cells[i] = piece::FIRE_SWORD;
            }
            match3::settle(&mut t, Some(&mut refill));
        } else {
            match3::destroy(&mut t, &cells, Some(&mut refill));
        }
        assert_eq!(refill.used, c.spawns.len(), "dùng hết viên mới");
        if let Some(nb) = &c.reshuffled {
            t = nb.clone();
        }
        assert_eq!(&t, after);
        assert!(after.is_full() && !match3::has_run(after));
    }

    /// Kỹ năng phá quân như game gốc (F3): số vùng, số quân bốc đều trong khoảng; vùng tính từ góc trên trái, nằm
    /// trong bàn; hàng, cột khác nhau. Mọi viên bị phá hay rơi theo chuỗi tính như viên ăn được: kiếm vào sát thương
    /// (`W × (3 + kiếm) + K`), âm dương ra nội lực.
    #[test]
    fn breaking_skills_follow_the_measured_rules() {
        let cat = Catalog::sample();
        let r = BattleRules::default();
        let mob = cat.mob(1).unwrap();
        let skill = |id, level| SkillUse::of(cat.skill(id).unwrap(), level);
        let mut seen = std::collections::HashMap::<(u32, usize), u32>::new();
        for (k, check) in [
            // Hỏa Cầu Thuật cấp 1: 1–2 vùng 2×2.
            (
                skill(1000, 1),
                &(|n: usize, _: &[u8]| [4, 6, 7, 8].contains(&n)) as &dyn Fn(usize, &[u8]) -> bool,
            ),
            // Xích Lôi Công cấp 10: 6–8 quân.
            (skill(2000, 10), &|n: usize, _: &[u8]| (6..=8).contains(&n)),
            // Bách Lôi Uy Vũ cấp 4: 2 hàng ngang.
            (skill(2006, 4), &|n: usize, c: &[u8]| {
                n == 16
                    && c.chunks(8)
                        .all(|row| row.iter().all(|&i| i / 8 == row[0] / 8))
            }),
            // Hỏa Phụng Liêu Nguyên cấp 1: 2 hàng dọc.
            (skill(1008, 1), &|n: usize, c: &[u8]| {
                let cols: std::collections::BTreeSet<u8> = c.iter().map(|&i| i % 8).collect();
                n == 16 && cols.len() == 2
            }),
            // Thiên Lôi Oanh Kích cấp 1: 1–2 vùng 3 cột × 4 hàng.
            (skill(2007, 1), &|n: usize, _: &[u8]| (12..=24).contains(&n)),
            // Thiên Hỏa Kích cấp 1: đúng 1 vùng 3×3.
            (skill(1006, 1), &|n: usize, c: &[u8]| {
                let (r0, c0) = (c[0] / 8, c[0] % 8);
                n == 9 && r0 <= 5 && c0 <= 5 && c.iter().all(|&i| i / 8 - r0 < 3 && i % 8 - c0 < 3)
            }),
        ] {
            for seed in 0..300 {
                let mut b = Battle::new(1, mob, player(), Rng::new(seed));
                b.mob.hp = 100_000;
                b.mob.max_hp = 100_000;
                b.player.mp = 100;
                let before = b.board.clone();
                let h = hit3(&b.player, &b.mob, &r);
                let c = b.cast(Side::Player, &k, &r).unwrap();
                // Kiếm lửa bị phá nổ 3×3, nên chỉ đếm ô kỹ năng chọn (`cells`).
                assert!(check(c.cells.len(), &c.cells), "{} {:?}", k.id, c.cells);
                *seen.entry((k.id, c.cells.len())).or_default() += 1;
                replays(&before, &c, &b.board);
                assert_eq!(
                    c.damage,
                    round(h * (3 + c.cleared[0]) as f64 / 3.0) + k.damage
                );
                assert_eq!(c.mana, round(c.cleared[2] as f64 * b.player.yin).min(k.mp));
                assert!(c.cleared.iter().sum::<u32>() as usize >= c.cells.len());
            }
        }
        // Số vùng, số quân bốc đều: Xích Lôi Công cấp 10 ra đủ 6, 7, 8 quân, mỗi số khoảng một phần ba.
        for n in 6..=8 {
            let got = seen[&(2000, n)];
            assert!((70..130).contains(&got), "{n}: {got}");
        }
    }

    /// Hỏa Kiếm Thuật: biến 5–7 quân thường thành kiếm lửa (không phá, không tự gây sát thương), rồi bàn rơi nếu
    /// thành hàng; 51% cơ hội đi tiếp (game gốc, cấp 10: 56% trên 405 lần).
    #[test]
    fn fire_swords_and_keeping_the_turn() {
        let cat = Catalog::sample();
        let r = BattleRules::default();
        let mob = cat.mob(1).unwrap();
        let k = SkillUse::of(cat.skill(1001).unwrap(), 1);
        let (mut kept, mut quiet) = (0, 0);
        for seed in 0..1000 {
            let mut b = Battle::new(1, mob, player(), Rng::new(seed));
            b.mob.hp = 100_000;
            b.player.mp = 50;
            let before = b.board.clone();
            let c = b.cast(Side::Player, &k, &r).unwrap();
            assert!(c.fire && (5..=7).contains(&c.cells.len()));
            assert!(c
                .cells
                .iter()
                .all(|&i| !piece::is_special(before.cells[i as usize])));
            replays(&before, &c, &b.board);
            if c.spawns.is_empty() {
                assert_eq!(c.damage, 0, "không thành hàng thì không đánh");
                assert!(c
                    .cells
                    .iter()
                    .all(|&i| b.board.cells[i as usize] == piece::FIRE_SWORD));
            }
            if !c.cleared.iter().any(|&n| n > 0) {
                quiet += 1;
                kept += c.extra_turn as u32;
            }
            assert_eq!(b.turn == Side::Player, c.extra_turn);
        }
        let rate = kept as f64 / quiet as f64;
        assert!((0.43..0.59).contains(&rate), "{rate} trên {quiet}");
    }

    /// Trận với quái 1 (Lợn Rừng, P.Thủ 5) và người chơi Tấn công 200 (để chênh P.Thủ thấy rõ trong sát thương).
    fn strong(seed: u64) -> (Catalog, Battle) {
        let cat = Catalog::sample();
        let p = Fighter {
            attack: 200,
            ..player()
        };
        let mut b = Battle::new(1, cat.mob(1).unwrap(), p, Rng::new(seed));
        b.mob.hp = 100_000;
        b.mob.max_hp = 100_000;
        b.player.hp = 100_000;
        b.player.max_hp = 100_000;
        (cat, b)
    }

    /// Kim Cang Hộ Thể của quái (cấp 1: +10 P.Thủ trong 6 nước): như game gốc (F3), hiệu ứng có ở 6 nước ngay sau
    /// nước dùng, đếm nước của cả hai bên, và hết ở nước thứ 7. Đòn kiếm trong lúc đó đánh vào P.Thủ đã cộng.
    #[test]
    fn a_buff_lasts_its_turns_counting_both_sides() {
        let (cat, mut b) = strong(1);
        let r = BattleRules::default();
        let k = SkillUse::of(cat.skill(2001).unwrap(), 1);
        assert_eq!(
            k.buff,
            Some(StatChange {
                stat: BuffStat::Defense,
                amount: 10,
                turns: 6,
                chance: 100
            })
        );
        b.turn = Side::Mob;
        b.mob.mp = 50;
        let c = b.cast(Side::Mob, &k, &r).unwrap();
        assert_eq!((c.damage, c.heal, b.mob.mp), (0, 0, 0));
        assert!(c.cells.is_empty() && !c.extra_turn);
        assert_eq!(
            b.effects,
            [Effect {
                side: Side::Mob,
                skill: 2001,
                stat: BuffStat::Defense,
                amount: 10,
                left: 6
            }]
        );
        assert_eq!(b.stats(Side::Mob).defense, b.mob.defense + 10);
        assert_eq!(b.stats(Side::Player), b.player, "bên kia không đổi");
        // Nước 1: người chơi đánh 3 kiếm vào P.Thủ 15 thay vì 5.
        b.board = sword_board();
        let buffed = hit3(&b.player, &b.stats(Side::Mob), &r);
        assert!(buffed < hit3(&b.player, &b.mob, &r));
        let t = b.play(Side::Player, Move::new(6, 2, 7, 2), &r).unwrap();
        assert!(!t.missed);
        assert_eq!(t.damage, round(t.cleared[0] as f64 * buffed / 3.0).max(1));
        let moves = 1 + t.extra_turn as u8;
        if t.extra_turn {
            b.skip();
        }
        // Nước 2–6 (mất lượt cũng là một nước): hiệu ứng còn trước mỗi nước, hết sau nước thứ 6.
        for n in moves + 1..=6 {
            assert_eq!(b.effects.len(), 1, "nước {n}");
            assert_eq!(b.effects[0].left, 7 - n);
            b.skip();
        }
        assert!(b.effects.is_empty(), "nước thứ 7 không còn");
        assert_eq!(b.stats(Side::Mob).defense, b.mob.defense);
    }

    /// Đại Lực Công cấp 1: +7 Tấn công trong 5 nước và luôn được đi tiếp, nên đòn ngay sau đó đã mạnh hơn (game gốc:
    /// Tấn công 564 đánh 3 kiếm 461, sau Đại Lực Công cấp 1 là 467 = 461 × 571 / 564). Dùng lại thì làm mới.
    #[test]
    fn an_attack_buff_keeps_the_turn_and_hits_harder() {
        let (cat, mut b) = strong(2);
        let r = BattleRules::default();
        let k = SkillUse::of(cat.skill(1002).unwrap(), 1);
        b.player.mp = 100;
        let c = b.cast(Side::Player, &k, &r).unwrap();
        assert!(c.extra_turn && b.turn == Side::Player);
        assert_eq!(b.stats(Side::Player).attack, 207);
        b.board = sword_board();
        let t = b.play(Side::Player, Move::new(6, 2, 7, 2), &r).unwrap();
        let h = hit3(
            &Fighter {
                attack: 207,
                ..b.player
            },
            &b.mob,
            &r,
        );
        assert_eq!(t.damage, round(t.cleared[0] as f64 * h / 3.0).max(1));
        // Dùng lại khi còn hiệu ứng: một hiệu ứng, đủ 5 nước, không cộng dồn.
        b.turn = Side::Player;
        b.player.mp = 75;
        b.cast(Side::Player, &k, &r).unwrap();
        assert_eq!(b.effects.len(), 1);
        assert_eq!((b.effects[0].left, b.stats(Side::Player).attack), (5, 207));
        // Cấp cao hơn: lượng của lần dùng sau.
        b.player.mp = 75;
        b.cast(
            Side::Player,
            &SkillUse::of(cat.skill(1002).unwrap(), 20),
            &r,
        )
        .unwrap();
        assert_eq!(b.stats(Side::Player).attack, 345);
    }

    /// Chấn Lôi Ma Công cấp 1: 35% làm đối phương giảm 35 P.Thủ trong 6 nước, sau phần sát thương của chính nó.
    #[test]
    fn weaken_lands_at_its_chance() {
        let cat = Catalog::sample();
        let r = BattleRules::default();
        let k = SkillUse::of(cat.skill(2004).unwrap(), 1);
        let (mut hits, n) = (0, 3000);
        for seed in 0..n {
            let (_, mut b) = strong(seed);
            b.mob.defense = 20;
            b.player.mp = 75;
            let h = hit3(&b.player, &b.mob, &r);
            let c = b.cast(Side::Player, &k, &r).unwrap();
            assert_eq!(
                c.damage,
                round(h * (3 + c.cleared[0]) as f64 / 3.0) + k.damage,
                "sát thương của chính nó chưa bị giảm P.Thủ"
            );
            if c.weakened {
                hits += 1;
                assert_eq!(b.effects.len(), 1);
                let e = b.effects[0];
                assert_eq!(
                    (e.side, e.stat, e.amount, e.left),
                    (Side::Mob, BuffStat::Defense, -35, 6)
                );
                assert_eq!(b.stats(Side::Mob).defense, 0, "P.Thủ không dưới 0");
            } else {
                assert!(b.effects.is_empty());
            }
        }
        let rate = hits as f64 / n as f64;
        assert!((0.32..0.38).contains(&rate), "{rate}");
    }

    /// Hỏa Long Chưởng cấp 1: 10% hút tối đa 70 HP, không quá sát thương vừa gây, không quá HP đã mất.
    #[test]
    fn drain_heals_part_of_the_damage_at_its_chance() {
        let cat = Catalog::sample();
        let r = BattleRules::default();
        let k = SkillUse::of(cat.skill(1005).unwrap(), 1);
        assert_eq!(k.drain, Some((10, 70)));
        let (mut hits, n) = (0, 4000);
        for seed in 0..n {
            let (_, mut b) = strong(seed);
            b.player.mp = 100;
            b.player.hp = b.player.max_hp - 50;
            let c = b.cast(Side::Player, &k, &r).unwrap();
            assert_eq!(c.heal, 0);
            if c.drained > 0 {
                hits += 1;
                assert_eq!(c.drained, 50, "chỉ hồi phần HP đã mất");
            }
            assert_eq!(b.player.hp, b.player.max_hp - 50 + c.drained);
        }
        let rate = hits as f64 / n as f64;
        assert!((0.085..0.115).contains(&rate), "{rate}");
        // Sát thương nhỏ hơn 70: hút tối đa bằng sát thương.
        for seed in 0..200 {
            let (_, mut b) = strong(seed);
            b.player.mp = 100;
            b.player.hp = 1;
            b.mob.hp = 30;
            let c = b.cast(Side::Player, &k, &r).unwrap();
            assert_eq!(c.damage, 30);
            assert!(c.drained == 0 || c.drained == 30, "{}", c.drained);
        }
    }

    /// Độc Thủy Ám Thuật cấp 1: trừ 23% nội lực tối đa (23 điểm) của đối phương, như game gốc (68 → 45, 18 → 0);
    /// nộ không đổi.
    #[test]
    fn sap_drains_mana_not_rage() {
        let cat = Catalog::sample();
        let r = BattleRules::default();
        let k = SkillUse::of(cat.skill(4002).unwrap(), 1);
        for (mp, left) in [(68, 45), (18, 0), (0, 0)] {
            let (_, mut b) = strong(1);
            b.turn = Side::Mob;
            b.mob.mp = 75;
            b.player.mp = mp;
            b.player.rage = 64;
            let c = b.cast(Side::Mob, &k, &r).unwrap();
            assert_eq!(
                (c.sapped, b.player.mp, b.player.rage),
                (mp - left, left, 64)
            );
            assert_eq!((c.damage, b.mob.mp), (0, 0));
            assert!(b.effects.is_empty());
        }
    }

    /// Quái dùng được cả 4 kỹ năng chỉ có hiệu ứng (bốc đều trong số đủ nội lực, như mọi kỹ năng khác).
    #[test]
    fn mobs_use_the_effect_only_skills() {
        let cat = Catalog::sample();
        let r = BattleRules::default();
        for (element, want) in [(1, vec![1002]), (2, vec![2001, 2002]), (4, vec![4002])] {
            let mob = MobDef {
                element,
                ..cat.mob(1).unwrap().clone()
            };
            let skills = mob_skills(&cat, &mob);
            let mut seen = std::collections::BTreeSet::new();
            for seed in 0..600 {
                let mut b = Battle::new(1, &mob, player(), Rng::new(seed));
                b.player.hp = 100_000;
                b.player.max_hp = 100_000;
                b.turn = Side::Mob;
                b.mob.mp = 75;
                b.player.mp = 50;
                if let Some(MobAction::Cast(k, c)) = b.mob_turn(cat.mob_ai(&mob), &skills, &r) {
                    seen.insert(k.id);
                    if let Some(s) = k.buff {
                        assert!(b
                            .effects
                            .iter()
                            .any(|e| e.side == Side::Mob && e.stat == s.stat && e.left == s.turns));
                    }
                    if k.sap > 0 {
                        assert_eq!((c.sapped, b.player.mp), (23, 27));
                    }
                }
            }
            for id in want {
                assert!(seen.contains(&id), "hệ {element}: quái chưa dùng {id}");
            }
        }
    }

    #[test]
    fn skip_and_flee() {
        let cat = Catalog::sample();
        let mut b = Battle::new(1, cat.mob(1).unwrap(), player(), Rng::new(1));
        assert_eq!(b.skip(), Side::Player);
        assert_eq!(b.turn, Side::Mob);
        b.flee();
        assert_eq!(b.result, Some(BattleResult::Fled));
        assert!(b
            .play(Side::Mob, Move::new(0, 0, 0, 1), &BattleRules::default())
            .is_err());
    }
}
