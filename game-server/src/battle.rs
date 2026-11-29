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
//! Gói gửi xuống mang danh sách viên mới đã rơi và CRC của bàn: client chạy lại bằng `ListRefill` và tự kiểm.

use crate::match3::{self, piece, AiWeights, Board, Move, RandomRefill};
use crate::rng::Rng;
use crate::world::{BattleRules, MobDef};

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

/// Kết quả một lần dùng kỹ năng.
#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Cast {
    pub damage: u32,
    pub heal: u32,
    /// Phần kiếm của kỹ năng được nhân đôi nhờ nộ đầy.
    pub doubled: bool,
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
            result: None,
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

        let (me, foe) = match side {
            Side::Player => (&mut self.player, &mut self.mob),
            Side::Mob => (&mut self.mob, &mut self.player),
        };
        let swords = o.count(piece::SWORD);
        let (mut damage, mut missed, mut crit, mut doubled) = (0, false, false, false);
        if swords > 0 && me.attack > 0 {
            if self.rng.next_f64() < miss_chance(me, foe, rules) {
                missed = true;
            } else {
                let mut d = swords as f64 * hit3(me, foe, rules) / 3.0;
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
        foe.hp = foe.hp.saturating_sub(damage);
        let heal =
            round(o.count(piece::HEART) as f64 * me.heart).min(me.max_hp.saturating_sub(me.hp));
        me.hp += heal;
        let mana =
            round(o.count(piece::YIN_YANG) as f64 * me.yin).min(me.max_mp.saturating_sub(me.mp));
        me.mp += mana;
        me.rage = me
            .rage
            .saturating_add(round(o.count(piece::PEACH) as f64 * me.peach))
            .min(rules.rage_full);
        let foe_dead = foe.hp == 0;
        if side == Side::Player {
            self.exp += o.count(piece::DROP) as u64 * rules.exp_per_drop
                + o.count(piece::STAR) as u64 * rules.exp_per_star;
            self.xu += o.count(piece::GOLD) as u64 * rules.xu_per_gold;
        }

        if foe_dead {
            self.result = Some(if side == Side::Player {
                BattleResult::Won
            } else {
                BattleResult::Lost
            });
        } else if !o.extra_turn {
            self.turn = side.other();
        }
        let reshuffled = if self.result.is_none() && match3::legal_moves(&self.board).is_empty() {
            match3::reshuffle(&mut self.board, &mut self.rng);
            Some(self.board.clone())
        } else {
            None
        };
        Ok(Turn {
            side,
            mv,
            spawns,
            cleared: o.cleared,
            damage,
            missed,
            crit,
            doubled,
            heal,
            mana,
            extra_turn: o.extra_turn && !foe_dead,
            reshuffled,
            crc: self.board.crc32(),
        })
    }

    /// Lượt của quái: chọn nước theo trọng số `ai` (`Catalog::mob_ai`) rồi đi. `None` khi không phải lượt quái.
    pub fn mob_turn(&mut self, ai: &AiWeights, rules: &BattleRules) -> Option<Turn> {
        if self.result.is_some() || self.turn != Side::Mob {
            return None;
        }
        let mv = match3::mob_choose(&self.board, ai, &mut self.rng)?;
        self.play(Side::Mob, mv, rules).ok()
    }

    /// Bên `side` dùng kỹ năng: tốn `mp` nội lực, rồi mất lượt. Kỹ năng gây sát thương (`damage` > 0) đánh
    /// `H + damage` với `H` là đòn 3 kiếm (`hit3`; nộ đầy thì `H` gấp đôi rồi nộ về 0), không hụt. Hồi `heal`.
    pub fn cast(
        &mut self,
        side: Side,
        mp: u32,
        damage: u32,
        heal: u32,
        rules: &BattleRules,
    ) -> Result<Cast, String> {
        if self.result.is_some() {
            return Err("Trận đã kết thúc".into());
        }
        if self.turn != side {
            return Err("Chưa tới lượt".into());
        }
        let (me, foe) = match side {
            Side::Player => (&mut self.player, &mut self.mob),
            Side::Mob => (&mut self.mob, &mut self.player),
        };
        if me.mp < mp {
            return Err(format!("Không đủ nội lực: cần {mp}, có {}", me.mp));
        }
        me.mp -= mp;
        let mut doubled = false;
        let mut hit = 0;
        if damage > 0 {
            let mut h = hit3(me, foe, rules);
            if me.rage >= rules.rage_full {
                h *= 2.0;
                doubled = true;
                me.rage = 0;
            }
            hit = round(h).saturating_add(damage);
        }
        let dealt = hit.min(foe.hp);
        foe.hp -= dealt;
        let healed = heal.min(me.max_hp.saturating_sub(me.hp));
        me.hp += healed;
        if foe.hp == 0 {
            self.result = Some(if side == Side::Player {
                BattleResult::Won
            } else {
                BattleResult::Lost
            });
        } else {
            self.turn = side.other();
        }
        Ok(Cast {
            damage: dealt,
            heal: healed,
            doubled,
        })
    }

    /// Hết giờ lượt: bên đang đi mất lượt.
    pub fn skip(&mut self) -> Side {
        let side = self.turn;
        if self.result.is_none() {
            self.turn = side.other();
        }
        side
    }

    pub fn flee(&mut self) {
        if self.result.is_none() {
            self.result = Some(BattleResult::Fled);
        }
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
        let cat = Catalog::builtin();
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
            let m = b.mob_turn(cat.mob_ai(mob), &rules).unwrap();
            assert_eq!(m.side, Side::Mob);
            assert_eq!(b.player.hp, 100 - m.damage + m.heal);
        }
    }

    #[test]
    fn full_rage_doubles_the_next_sword_hit() {
        let cat = Catalog::builtin();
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
        let cat = Catalog::builtin();
        let mob = cat.mob(1).unwrap();
        let rules = BattleRules::default();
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
                        b.mob_turn(cat.mob_ai(mob), &rules).unwrap();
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
    }

    #[test]
    fn a_skill_hits_like_three_swords_plus_its_damage() {
        let cat = Catalog::builtin();
        let r = BattleRules::default();
        let mut b = Battle::new(1, cat.mob(1).unwrap(), player(), Rng::new(1));
        b.mob.hp = 1000;
        b.mob.max_hp = 1000;
        assert_eq!(
            b.cast(Side::Player, 25, 11, 0, &r).unwrap_err(),
            "Không đủ nội lực: cần 25, có 0"
        );
        b.player.mp = 60;
        b.player.hp = 90;
        let h3 = swords(3, &b, false);
        // Như Hỏa Cầu Thuật: W × 3 + K.
        let c = b.cast(Side::Player, 25, 11, 20, &r).unwrap();
        assert_eq!((c.damage, c.heal, c.doubled), (h3 + 11, 10, false));
        assert_eq!(
            (b.mob.hp, b.player.mp, b.player.hp, b.turn),
            (1000 - h3 - 11, 35, 100, Side::Mob)
        );
        assert_eq!(
            b.cast(Side::Player, 25, 11, 0, &r).unwrap_err(),
            "Chưa tới lượt"
        );
        // Nộ đầy: phần kiếm gấp đôi, K không.
        b.turn = Side::Player;
        b.player.rage = 100;
        let c = b.cast(Side::Player, 25, 11, 0, &r).unwrap();
        assert_eq!(
            (c.damage, c.doubled, b.player.rage),
            (swords(3, &b, true) + 11, true, 0)
        );
        // Kỹ năng chỉ hồi máu không đánh.
        b.turn = Side::Player;
        b.player.mp = 50;
        assert_eq!(b.cast(Side::Player, 50, 0, 5, &r).unwrap().damage, 0);
        b.turn = Side::Player;
        b.player.mp = 25;
        b.mob.hp = 5;
        assert_eq!(b.cast(Side::Player, 25, 11, 0, &r).unwrap().damage, 5);
        assert_eq!(b.result, Some(BattleResult::Won));
    }

    #[test]
    fn skip_and_flee() {
        let cat = Catalog::builtin();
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
