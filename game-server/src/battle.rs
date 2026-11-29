//! Trận đấu match-3 với quái, do server tính. Server giữ bàn và bộ sinh số; client chỉ gửi nước đi.
//!
//! Mỗi lượt: kiểm nước đi hợp lệ, đổi chỗ, chạy hết chuỗi (`match3::settle`) với viên mới ngẫu nhiên, rồi tính
//! hiệu quả cho bên vừa đi theo số viên đã ăn (kể cả viên bị nổ):
//!
//! | Viên | Hiệu quả |
//! |---|---|
//! | kiếm (cả kiếm lửa) | sát thương = số viên × (`attack` − phòng thủ đối thủ, ít nhất 1); nộ đầy thì gấp đôi rồi nộ về 0 |
//! | tim | hồi `heal_per_heart` HP mỗi viên |
//! | âm dương | thêm `mana_per_yin_yang` nội lực mỗi viên |
//! | đào | thêm `rage_per_peach` nộ mỗi viên (tối đa `rage_full`), tính sau sát thương của chính lượt đó |
//! | giọt nước, sao, vàng | chỉ người chơi: EXP, Xu, nhận khi thắng |
//!
//! Có đoạn ≥ 4 thì bên đó đi tiếp. Hết nước thì server xếp lại bàn. HP đối thủ về 0 là hết trận.
//! Gói gửi xuống mang danh sách viên mới đã rơi và CRC của bàn: client chạy lại bằng `ListRefill` và tự kiểm.

use crate::match3::{self, piece, Board, Move, RandomRefill};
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

#[derive(Debug, Clone, Copy, PartialEq, Eq)]
pub struct Fighter {
    pub hp: u32,
    pub max_hp: u32,
    pub mp: u32,
    pub max_mp: u32,
    pub rage: u32,
    /// Sát thương mỗi viên kiếm (trước khi trừ phòng thủ của đối thủ).
    pub attack: u32,
    /// Bớt bấy nhiêu sát thương mỗi viên kiếm đối thủ ăn (còn ít nhất 1).
    pub defense: u32,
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
    /// Trận mới, người chơi đi trước.
    pub fn new(spawn_id: u32, mob: &MobDef, player: Fighter, mut rng: Rng) -> Battle {
        let board = match3::new_board(&mut rng);
        Battle {
            spawn_id,
            mob_id: mob.id,
            board,
            rng,
            player,
            mob: Fighter {
                hp: mob.hp,
                max_hp: mob.hp,
                mp: 0,
                max_mp: mob.mp,
                rage: 0,
                attack: mob.attack,
                defense: mob.defense,
            },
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
        let per_sword = if me.attack == 0 {
            0
        } else {
            me.attack.saturating_sub(foe.defense).max(1)
        };
        let mut damage = o.count(piece::SWORD).saturating_mul(per_sword);
        let mut doubled = false;
        if damage > 0 && me.rage >= rules.rage_full {
            damage = damage.saturating_mul(2);
            doubled = true;
            me.rage = 0;
        }
        foe.hp = foe.hp.saturating_sub(damage);
        let heal = o
            .count(piece::HEART)
            .saturating_mul(rules.heal_per_heart)
            .min(me.max_hp.saturating_sub(me.hp));
        me.hp += heal;
        let mana = o
            .count(piece::YIN_YANG)
            .saturating_mul(rules.mana_per_yin_yang)
            .min(me.max_mp.saturating_sub(me.mp));
        me.mp += mana;
        me.rage = me
            .rage
            .saturating_add(o.count(piece::PEACH).saturating_mul(rules.rage_per_peach))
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
            doubled,
            heal,
            mana,
            extra_turn: o.extra_turn && !foe_dead,
            reshuffled,
            crc: self.board.crc32(),
        })
    }

    /// Lượt của quái: chọn nước theo trọng số `mob.ai` rồi đi. `None` khi không phải lượt quái.
    pub fn mob_turn(&mut self, mob: &MobDef, rules: &BattleRules) -> Option<Turn> {
        if self.result.is_some() || self.turn != Side::Mob {
            return None;
        }
        let mv = match3::mob_choose(&self.board, &mob.ai, &mut self.rng)?;
        self.play(Side::Mob, mv, rules).ok()
    }

    /// Bên `side` dùng kỹ năng: tốn `mp` nội lực, gây `damage` (không trừ phòng thủ), hồi `heal`, rồi mất lượt.
    /// Trả `(sát thương, hồi máu)` thật sự.
    pub fn cast(
        &mut self,
        side: Side,
        mp: u32,
        damage: u32,
        heal: u32,
    ) -> Result<(u32, u32), String> {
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
        let dealt = damage.min(foe.hp);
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
        Ok((dealt, healed))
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

    fn player() -> Fighter {
        Fighter {
            hp: 100,
            max_hp: 100,
            mp: 0,
            max_mp: 50,
            rage: 0,
            attack: 5,
            defense: 0,
        }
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
        assert_eq!(t.damage, t.cleared[0] * 5);
        assert_eq!(b.mob.hp, 60 - t.damage);
        assert_eq!(t.crc, b.board.crc32());
        assert!(b.board.is_full());
        if !t.extra_turn {
            assert_eq!(b.turn, Side::Mob);
            let m = b.mob_turn(mob, &rules).unwrap();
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
        assert_eq!(t.damage, t.cleared[0] * 5 * 2);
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
                        b.mob_turn(mob, &rules).unwrap();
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
    fn a_skill_costs_mana_and_the_turn() {
        let cat = Catalog::builtin();
        let mut b = Battle::new(1, cat.mob(1).unwrap(), player(), Rng::new(1));
        assert_eq!(
            b.cast(Side::Player, 10, 15, 0).unwrap_err(),
            "Không đủ nội lực: cần 10, có 0"
        );
        b.player.mp = 30;
        b.player.hp = 90;
        assert_eq!(b.cast(Side::Player, 10, 15, 20).unwrap(), (15, 10));
        assert_eq!(
            (b.mob.hp, b.player.mp, b.player.hp, b.turn),
            (45, 20, 100, Side::Mob)
        );
        assert_eq!(
            b.cast(Side::Player, 10, 15, 0).unwrap_err(),
            "Chưa tới lượt"
        );
        b.turn = Side::Player;
        assert_eq!(b.cast(Side::Player, 10, 999, 0).unwrap(), (45, 0));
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
