using Games.Core.Battle.Net;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Character;
using Games.Core.Common;
using Games.Core.Match3;
using Games.Core.Skills;
using NUnit.Framework;

namespace Games.Tests
{
    public class BattleWireMapperTests
    {
        static BattleSideInfo Side(uint hp, uint mp, uint rage) => new BattleSideInfo { Hp = hp, MaxHp = hp * 2, Mp = mp, MaxMp = mp * 2, Rage = rage };

        static short[] Cells()
        {
            var cells = new short[BattleMessages.Cells];
            for (int i = 0; i < cells.Length; i++) cells[i] = (short)(i % 7);
            return cells;
        }

        [Test]
        public void Battle_start_maps_both_sides_and_the_board()
        {
            var s = new BattleStartInfo
            {
                Spawn = 77, Name = "Sói", Level = 12, Element = (int)Element.Thunder, Sprite = 5,
                Player = Side(300, 40, 10), Mob = Side(500, 60, 20), TurnSeconds = 25, First = 1, Board = Cells(), Kind = BattleFlowSpec.TimedKind,
            };
            BattleStart b = BattleWireMapper.ToStart(s);
            Assert.AreEqual("77", b.Uuid);
            Assert.AreEqual(s.Board, b.Board);
            Assert.AreNotSame(s.Board, b.Board);
            Assert.AreEqual((25, false, BattleFlowSpec.TimedKind), (b.TurnSeconds, b.PlayerFirst, b.Kind));
            Assert.AreEqual((BattleWireMapper.PlayerId, 300, 600, 40, 80, 10, RemoteBattleSpec.RageFull),
                (b.Player.Id, b.Player.Hp, b.Player.HpMax, b.Player.Mana, b.Player.ManaMax, b.Player.Power, b.Player.PowerMax));
            Assert.AreEqual((BattleWireMapper.MobId, "Sói", 12, Element.Thunder, 5, true, 500, 20),
                (b.Opponent.Id, b.Opponent.Name, b.Opponent.Level, b.Opponent.Element, b.Opponent.Sprite, b.Opponent.IsMob, b.Opponent.Hp, b.Opponent.Power));
            Assert.AreEqual(SkillTreeSpec.Slots, b.Opponent.Skills.Length);
            for (int i = 0; i < SkillTreeSpec.Slots; i++)
            {
                Assert.AreEqual((int)Element.Thunder * BattleSkillSpec.Stride + i, b.Opponent.Skills[i].Id);
                Assert.AreEqual(RemoteBattleSpec.MobSkillLevel, b.Opponent.Skills[i].Level);
            }
        }

        [Test]
        public void A_mob_without_element_gets_no_skills()
        {
            BattleStart b = BattleWireMapper.ToStart(new BattleStartInfo { Board = Cells(), Element = 0 });
            Assert.AreEqual(0, b.Opponent.Skills.Length);
            Assert.IsTrue(b.PlayerFirst);
        }

        [Test]
        public void A_turn_maps_actor_first_and_the_next_side()
        {
            var t = new BattleTurnInfo
            {
                Side = 1, Spawns = new short[] { 1, 2, 3 }, ExtraTurns = 1, Damage = 42, Blocked = true,
                Player = Side(100, 10, 5), Mob = Side(200, 20, 15), Next = 0, Crc = 1234, Move = new Move(1, 1, 1, 2),
            };
            MoveResult r = BattleWireMapper.Result(t);
            Assert.AreEqual((1, 1, false, 0, BattleFighterSpec.Flags.Block, (uint?)1234u), (r.Side, r.ExtraTurns, r.End, r.NextSide, r.ColorFlag, r.Crc));
            Assert.AreEqual(t.Spawns, r.Refill);
            Assert.AreNotSame(t.Spawns, r.Refill);
            Assert.IsNull(r.Reshuffle);
            Assert.AreEqual(new Move(1, 1, 1, 2), r.Move);
            Assert.AreEqual(2, r.Units.Count);
            Assert.AreEqual((BattleWireMapper.MobId, 42, 200, 20, 15), (r.Units[0].Id, r.Units[0].Damage, r.Units[0].Hp, r.Units[0].Mana, r.Units[0].Power));
            Assert.AreEqual((BattleWireMapper.PlayerId, UnitChange.Same, 100, 10, 5), (r.Units[1].Id, r.Units[1].Damage, r.Units[1].Hp, r.Units[1].Mana, r.Units[1].Power));
        }

        [Test]
        public void The_last_turn_ends_the_battle_and_a_reshuffle_is_copied()
        {
            var t = new BattleTurnInfo { Next = BattleOutcomeInfo.Over, Missed = true, Crit = true, Reshuffled = Cells() };
            MoveResult r = BattleWireMapper.Result(t);
            Assert.IsTrue(r.End);
            Assert.AreEqual(-1, r.NextSide);
            Assert.AreEqual(BattleFighterSpec.Flags.Miss, r.ColorFlag, "hụt trước chặn, nặng");
            Assert.AreEqual(t.Reshuffled, r.Reshuffle);
            Assert.AreNotSame(t.Reshuffled, r.Reshuffle);
        }

        [Test]
        public void A_cast_carries_skill_cells_and_weakening()
        {
            var c = new BattleCastInfo { Skill = 1002, Mode = BattleCastInfo.FireSwords, Cells = new[] { 3, 4 }, Weakened = true, Crit = true, Next = 1 };
            MoveResult r = BattleWireMapper.Result(c);
            Assert.AreEqual((1002, true, 0, BattleFighterSpec.Flags.Heavy), (r.Skill, r.Fire, r.SkillArg, r.ColorFlag));
            CollectionAssert.AreEqual(new[] { 3, 4 }, r.Cells);
            CollectionAssert.AreEqual(SkillTargets.Anchors(1002, c.Cells), r.Targets);

            MoveResult none = BattleWireMapper.Result(new BattleCastInfo { Skill = 1000, Mode = BattleCastInfo.NoBoard, Cells = new[] { 9 } });
            Assert.AreEqual(0, none.Cells.Count, "không đụng bàn thì không có ô");
            Assert.AreEqual(MoveResult.NoArg, none.SkillArg);
        }

        [Test]
        public void A_potion_maps_the_bag_slot_only_for_the_player()
        {
            var it = new BattleItemInfo { Side = 0, Player = Side(150, 30, 7) };
            MoveResult mine = BattleWireMapper.ItemResult(it, 5);
            Assert.AreEqual((0, 5, 0), (mine.Side, mine.Item, mine.Skill));
            Assert.AreEqual((BattleWireMapper.PlayerId, UnitChange.Same, 150, 30, 7),
                (mine.Units[0].Id, mine.Units[0].Damage, mine.Units[0].Hp, mine.Units[0].Mana, mine.Units[0].Power));

            MoveResult mob = BattleWireMapper.ItemResult(new BattleItemInfo { Side = 1 }, 5);
            Assert.AreEqual((1, -1, BattleWireMapper.MobId), (mob.Side, mob.Item, mob.Units[0].Id));
        }

        // docs/app/battle-screen.md#dùng-bình-trong-trận
        [Test]
        public void A_potion_result_names_the_bar_it_refills()
        {
            Assert.AreEqual((true, PotionBar.Hp), Bar(new BattleItemInfo { Hp = 36 }));
            Assert.AreEqual((true, PotionBar.Mana), Bar(new BattleItemInfo { Mp = 25 }));
            Assert.AreEqual((true, PotionBar.Hp), Bar(new BattleItemInfo { Hp = 1, Mp = 25 }));
            Assert.AreEqual((true, PotionBar.None), Bar(new BattleItemInfo { Side = 1 }));
        }

        static (bool, PotionBar) Bar(BattleItemInfo it)
        {
            MoveResult r = BattleWireMapper.ItemResult(it, 0);
            return (r.ItemUsed, r.ItemBar);
        }

        [Test]
        public void A_blow_is_a_mob_result_with_the_next_delay()
        {
            var b = new BattleBlowInfo { Damage = 9, Player = Side(90, 1, 2), Mob = Side(400, 3, 4), Next = 0, NextSeconds = 27 };
            MoveResult r = BattleWireMapper.BlowResult(b);
            Assert.AreEqual((1, true, false, 0, 27 * BattleFlowSpec.SecondMs), (r.Side, r.Blow, r.End, r.NextSide, r.NextMs));
            Assert.AreEqual((BattleWireMapper.MobId, 9), (r.Units[0].Id, r.Units[0].Damage));
            Assert.AreEqual((BattleWireMapper.PlayerId, 90), (r.Units[1].Id, r.Units[1].Hp));

            MoveResult end = BattleWireMapper.BlowResult(new BattleBlowInfo { Next = BattleOutcomeInfo.Over, Missed = true });
            Assert.AreEqual((true, -1, BattleFighterSpec.Flags.Miss), (end.End, end.NextSide, end.ColorFlag));
        }

        [Test]
        public void The_reward_takes_exp_and_xu_and_the_stats_before_the_battle()
        {
            var before = new CharacterInfo { Exp = 123, ExpNext = 900, Hp = 50, MaxHp = 80 };
            before.Character.Level = 7;
            BattleReward w = BattleWireMapper.Reward(new BattleEndInfo { Result = BattleEndInfo.Won, Exp = 40, Xu = ulong.MaxValue }, before);
            Assert.AreEqual((true, 40, int.MaxValue), (w.Won, w.Exp, w.Money));
            CollectionAssert.AreEqual(new[] { 0 }, w.From);
            CollectionAssert.AreEqual(new[] { 900 }, w.To);
            Assert.AreEqual((7, 123L, RemoteBattleSpec.Stamina, 50L, 80L), (w.Before.Level, w.Before.Exp, w.Before.Points, w.Before.Hp, w.Before.HpMax));
            Assert.AreEqual(w.Before, w.Now);

            BattleReward lost = BattleWireMapper.Reward(new BattleEndInfo { Result = BattleEndInfo.Lost }, null);
            Assert.IsFalse(lost.Won);
            CollectionAssert.AreEqual(new[] { 0 }, lost.To);
            Assert.AreEqual(default(ResultStats), lost.Before);
        }
    }
}
