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

        static CharacterInfo Info(ulong goldBar, ulong goldBarCap = 10_000)
        {
            var c = new CharacterInfo { Exp = 123, ExpNext = 900, Hp = 50, MaxHp = 80, GoldBar = goldBar, GoldBarCap = goldBarCap };
            c.Character.Level = 7;
            return c;
        }

        static ResultDialogModel Dialog(BattleReward w) => new ResultDialogModel(w, ResultLayout.At(1068, 500), BattleResultSpec.LevelSparkLine);

        /// <summary>Hộp kết quả chạy hết phần đếm; trả số nhỏ nhất và lớn nhất thanh thứ ba từng hiện.</summary>
        static (long min, long max) Run(ResultDialogModel m)
        {
            long min = m.PointsValue, max = m.PointsValue;
            for (int i = 0; i < BattleResultSpec.Delay + BattleResultSpec.EaseTicks + 10; i++)
            {
                m.Step();
                min = System.Math.Min(min, m.PointsValue);
                max = System.Math.Max(max, m.PointsValue);
                Assert.That(m.PointsWidth, Is.InRange(0, m.Trough), "tick " + m.StepCount);
            }
            return (min, max);
        }

        [Test]
        public void The_reward_takes_exp_and_gold_points_and_the_stats_before_the_battle()
        {
            CharacterInfo before = Info(8650);
            BattleReward w = BattleWireMapper.Reward(new BattleEndInfo { Result = BattleEndInfo.Won, Exp = 40, Xu = 7, GoldBar = 9 }, before);
            Assert.AreEqual((true, 40, 9), (w.Won, w.Exp, w.Money), "dòng hạt đậu là điểm thanh vàng; Xu riêng của quái không có dòng");
            CollectionAssert.AreEqual(new[] { 0 }, w.From);
            CollectionAssert.AreEqual(new[] { 900 }, w.To);
            Assert.AreEqual((7, 123L, 50L, 80L), (w.Before.Level, w.Before.Exp, w.Before.Hp, w.Before.HpMax));
            Assert.AreEqual((8650L, 10_000L), (w.Before.Points, w.Before.PointsMax), "thanh thứ ba là thanh vàng của CharacterInfo");
            Assert.AreEqual(w.Before, w.Now);
            Assert.IsNull(w.PointsEnd, "chưa có CharacterInfo sau trận");
            Assert.AreEqual(int.MaxValue, BattleWireMapper.Reward(new BattleEndInfo { Result = BattleEndInfo.Won, GoldBar = ulong.MaxValue }, before).Money);

            BattleReward lost = BattleWireMapper.Reward(new BattleEndInfo { Result = BattleEndInfo.Lost }, null);
            Assert.IsFalse(lost.Won);
            Assert.AreEqual(0, lost.Money);
            CollectionAssert.AreEqual(new[] { 0 }, lost.To);
            Assert.AreEqual(default(ResultStats), lost.Before);
        }

        [Test]
        public void The_stats_take_the_gold_bar_and_its_cap()
        {
            ResultStats s = BattleWireMapper.Stats(Info(8650, 12_000));
            Assert.AreEqual((7, 123L, 8650L, 12_000L, 50L, 80L), (s.Level, s.Exp, s.Points, s.PointsMax, s.Hp, s.HpMax));
            ResultStats huge = BattleWireMapper.Stats(Info(ulong.MaxValue, ulong.MaxValue));
            Assert.AreEqual((long.MaxValue, long.MaxValue), (huge.Points, huge.PointsMax));
        }

        [Test]
        public void The_character_info_after_the_battle_settles_the_gold_bar()
        {
            BattleReward w = BattleWireMapper.Reward(new BattleEndInfo { Result = BattleEndInfo.Won, Exp = 40, GoldBar = 9 }, Info(8650));
            BattleWireMapper.Settle(w, Info(8659));
            Assert.AreEqual((8650L, 8659L, (long?)8659L), (w.Before.Points, w.Now.Points, w.PointsEnd));

            ResultDialogModel m = Dialog(w);
            Assert.AreEqual((9, 8650L, "8.650/10.000"), (m.MoneyGain, m.PointsValue, m.PointsText));
            (long min, long max) = Run(m);
            Assert.AreEqual((8650L, 8659L, 8659L), (min, max, m.PointsValue));
            Assert.AreEqual((0, "8.659/10.000"), (m.MoneyShown, m.PointsText));
            Assert.IsNull(m.PointsSpark, "chưa đầy: không lấp lánh");
        }

        [Test]
        public void A_bar_the_server_traded_in_wraps_once_and_ends_at_the_server_value()
        {
            // 9.950 + 120 = 10.070: server đổi một lần (trừ 10.000), còn 70.
            BattleReward w = BattleWireMapper.Reward(new BattleEndInfo { Result = BattleEndInfo.Won, GoldBar = 120 }, Info(9950));
            BattleWireMapper.Settle(w, Info(70));
            ResultDialogModel m = Dialog(w);
            (long min, long max) = Run(m);
            Assert.AreEqual(70L, m.PointsValue, "dừng ở số của server");
            Assert.That(min, Is.GreaterThanOrEqualTo(0L));
            Assert.That(max, Is.LessThan(10_000L), "thanh không vượt mức đầy");
            Assert.IsNotNull(m.PointsSpark, "lấp lánh lúc thanh đầy rồi quấn");
            Assert.AreEqual("70/10.000", m.PointsText);
        }

        [Test]
        public void A_bar_traded_in_several_times_still_ends_at_the_server_value()
        {
            // 9.000 + 25.500 = 34.500: server đổi ba lần, còn 4.500.
            BattleReward w = BattleWireMapper.Reward(new BattleEndInfo { Result = BattleEndInfo.Won, GoldBar = 25_500 }, Info(9000));
            BattleWireMapper.Settle(w, Info(4500));
            ResultDialogModel m = Dialog(w);
            (long min, long max) = Run(m);
            Assert.AreEqual((4500L, true, true), (m.PointsValue, min >= 0, max < 10_000));
        }

        [Test]
        public void A_bar_the_server_could_not_trade_in_stays_above_its_cap_and_draws_full()
        {
            // Ví tiền đã chạm trần: server giữ nguyên điểm, thanh lớn hơn mức đầy.
            BattleReward w = BattleWireMapper.Reward(new BattleEndInfo { Result = BattleEndInfo.Won, GoldBar = 150 }, Info(9900));
            BattleWireMapper.Settle(w, Info(10_050));
            ResultDialogModel m = Dialog(w);
            (long min, long max) = Run(m);
            Assert.AreEqual((9900L, 10_050L, 10_050L), (min, max, m.PointsValue), "không quấn: server chưa đổi");
            Assert.AreEqual((m.Trough, "10.050/10.000"), (m.PointsWidth, m.PointsText), "thanh đầy, chữ vẫn là số thật");
            Assert.IsNull(m.PointsSpark);

            // Trận sau vẫn chưa đổi được: bắt đầu đã vượt mức đầy.
            BattleReward next = BattleWireMapper.Reward(new BattleEndInfo { Result = BattleEndInfo.Won, GoldBar = 30 }, Info(10_050));
            BattleWireMapper.Settle(next, Info(10_080));
            ResultDialogModel still = Dialog(next);
            Assert.AreEqual((still.Trough, "10.050/10.000"), (still.PointsWidth, still.PointsText));
            Run(still);
            Assert.AreEqual((10_080L, still.Trough), (still.PointsValue, still.PointsWidth));

            // Trận sau nữa đổi được (ví có chỗ): 10.080 + 20 − 10.000 = 100.
            BattleReward freed = BattleWireMapper.Reward(new BattleEndInfo { Result = BattleEndInfo.Won, GoldBar = 20 }, Info(10_080));
            BattleWireMapper.Settle(freed, Info(100));
            ResultDialogModel after = Dialog(freed);
            (long low, _) = Run(after);
            Assert.AreEqual((100L, true), (after.PointsValue, low >= 0));
        }

        [Test]
        public void A_lost_battle_or_a_changed_cap_still_ends_at_the_server_value()
        {
            // Thua: không cộng điểm, thanh đứng yên.
            BattleReward lost = BattleWireMapper.Reward(new BattleEndInfo { Result = BattleEndInfo.Lost }, Info(8650));
            BattleWireMapper.Settle(lost, Info(8650));
            ResultDialogModel still = Dialog(lost);
            Assert.AreEqual((8650L, 8650L), Run(still));

            // Mức đầy đổi giữa chừng (admin): số server trừ không còn là bội của mức đầy mới, tick cuối vẫn về số thật.
            BattleReward changed = BattleWireMapper.Reward(new BattleEndInfo { Result = BattleEndInfo.Won, GoldBar = 500 }, Info(9800));
            BattleWireMapper.Settle(changed, Info(300, 4000));
            ResultDialogModel m = Dialog(changed);
            (long min, _) = Run(m);
            Assert.AreEqual((300L, true, "300/4.000"), (m.PointsValue, min >= 0, m.PointsText));

            // Số trước trận đã cũ (server báo nhiều hơn trước + điểm): không quấn, tick cuối lên đúng số server.
            BattleReward stale = BattleWireMapper.Reward(new BattleEndInfo { Result = BattleEndInfo.Won, GoldBar = 10 }, Info(100));
            BattleWireMapper.Settle(stale, Info(500));
            ResultDialogModel late = Dialog(stale);
            Run(late);
            Assert.AreEqual(500L, late.PointsValue);
        }
    }
}
