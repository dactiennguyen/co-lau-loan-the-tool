using Games.Core.Ai;
using Games.Core.Match3;
using Games.Core.Trials;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Máy đánh hộ chọn Đỡ hay Phản (game-server/docs/rules/trials.md).</summary>
    public class TrialPlanTests
    {
        const int Guard = 2, Counter = 5; // âm dương, sao

        static AiSide Me(double hp) => new AiSide { Hp = hp, HpMax = 1000, Sword = 10 };

        static TrialCharge Charge(int left, int guard, int counter) => new TrialCharge
        {
            Charging = true, Left = left, Total = 4, GuardKind = Guard, GuardHave = guard, GuardNeed = 7,
            CounterKind = Counter, CounterHave = counter, CounterNeed = 6,
        };

        static Outcome Eats(int kind, int n)
        {
            var o = new Outcome();
            o.Cleared[kind] = n;
            return o;
        }

        [Test]
        public void Healthy_goes_for_the_counter_and_hurt_or_late_goes_for_the_guard()
        {
            Assert.IsFalse(TrialPlan.Guards(Me(1000), Charge(4, 0, 0)));
            Assert.IsTrue(TrialPlan.Guards(Me(400), Charge(4, 0, 0)), "cạn máu");
            Assert.IsTrue(TrialPlan.Guards(Me(1000), Charge(2, 0, 1)), "sắp ra đòn, Phản còn thiếu nhiều");
            Assert.IsFalse(TrialPlan.Guards(Me(1000), Charge(1, 0, 4)), "sắp ra đòn, Phản gần đủ");

            TrialCharge early = Charge(4, 0, 0);
            Assert.Greater(TrialPlan.Worth(Eats(Counter, 3), Me(1000), early), 0);
            Assert.AreEqual(0, TrialPlan.Worth(Eats(Guard, 3), Me(1000), early));
            Assert.Greater(TrialPlan.Worth(Eats(Guard, 3), Me(400), early), 0);
        }

        [Test]
        public void On_the_last_turn_only_a_finished_counter_or_guard_pieces_count()
        {
            TrialCharge t = Charge(1, 0, 4);
            Assert.AreEqual(0, TrialPlan.Worth(Eats(Counter, 1), Me(1000), t), "Phản dở dang không được gì");
            Assert.Greater(TrialPlan.Worth(Eats(Counter, 2), Me(1000), t), 0);
            Assert.Greater(TrialPlan.Worth(Eats(Guard, 1), Me(1000), t), 0, "không Phản được thì đỡ được viên nào hay viên đó");
        }

        [Test]
        public void The_move_that_breaks_the_blow_is_worth_more()
        {
            TrialCharge t = Charge(2, 0, 2);
            Assert.IsFalse(TrialPlan.Breaks(Eats(Counter, 3), t));
            Assert.IsTrue(TrialPlan.Breaks(Eats(Counter, 4), t));
            Assert.Greater(TrialPlan.Worth(Eats(Counter, 4), Me(1000), t), 2 * TrialPlan.Worth(Eats(Counter, 3), Me(1000), t));
        }

        [Test]
        public void Skills_wait_for_the_double_damage_and_normal_battles_are_untouched()
        {
            Assert.IsTrue(TrialPlan.SavesSkill(Me(1000), Charge(3, 0, 3)));
            Assert.IsFalse(TrialPlan.SavesSkill(Me(400), Charge(3, 0, 3)), "cạn máu thì đang nhắm Đỡ, không có lúc gấp đôi để chờ");
            Assert.IsFalse(TrialPlan.SavesSkill(Me(1000), Charge(3, 0, 1)));
            var open = new TrialCharge { Double = true, Stunned = true, OpenPercent = 100 };
            Assert.IsFalse(TrialPlan.SavesSkill(Me(1000), open));
            Assert.AreEqual((2.0, 1.0), (TrialPlan.Factor(open), TrialPlan.Factor(null)));
            var walled = new TrialCharge { Charging = true, Trick = TrialTrick.Wall, Value = 40, Stolen = 20 };
            Assert.AreEqual(0.48, TrialPlan.Factor(walled), 1e-9, "thành chặn và bị cướp sức đánh");
            Assert.AreEqual(0, TrialPlan.Worth(Eats(1, 5), Me(100), null));
            Assert.IsFalse(TrialPlan.SavesSkill(Me(1000), null));
        }

        [Test]
        public void A_cannon_counts_the_aimed_columns_a_shift_counts_both_halves_and_a_wall_counts_bricks()
        {
            TrialCharge aimed = Charge(4, 0, 0);
            (aimed.Trick, aimed.GuardKind, aimed.Zone) = (TrialTrick.Cannon, TrialGem.Zone, 0x0303030303030303);
            Outcome Column(int c)
            {
                var o = new Outcome();
                o.Cols[c] = 3;
                return o;
            }
            Assert.Greater(TrialPlan.Worth(Column(1), Me(400), aimed), TrialPlan.Worth(Column(2), Me(400), aimed));

            TrialCharge wall = Charge(4, 0, 0);
            (wall.Trick, wall.CounterKind, wall.CounterNeed, wall.Zone) = (TrialTrick.Wall, TrialGem.Bricks, 2, 0b1010);
            Assert.AreEqual(0, TrialPlan.Worth(new Outcome { Cells = 0b0101 }, Me(1000), wall));
            Assert.Greater(TrialPlan.Worth(new Outcome { Cells = 0b0010 }, Me(1000), wall), 0);
            Assert.IsTrue(TrialPlan.Breaks(new Outcome { Cells = 0b1111 }, wall));
            Assert.IsFalse(TrialPlan.Breaks(new Outcome { Cells = 0b0010 }, wall));
            Assert.IsFalse(TrialPlan.SavesSkill(Me(1000), wall));
            wall.CounterHave = 1;
            Assert.IsTrue(TrialPlan.SavesSkill(Me(1000), wall), "còn một viên thì để dành chưởng cho lúc thành sập");

            TrialCharge shift = Charge(4, 0, 0);
            (shift.Trick, shift.GuardKind, shift.CounterKind, shift.Zone) = (TrialTrick.Shift, TrialGem.Half, TrialGem.Outside, 0x0f0f0f0f0f0f0f0f);
            shift.CounterHave = 2;
            Assert.Greater(TrialPlan.Worth(Column(7), Me(400), shift), 0, "giằng co: theo bên Phản tới cùng");
            Assert.Less(TrialPlan.Worth(Column(1), Me(400), shift), 0, "phá nửa kia thì Phản tụt");
            (shift.Left, shift.GuardHave) = (2, 3);
            Assert.Greater(TrialPlan.Worth(Column(1), Me(1000), shift), 0, "sắp ra đòn thì theo bên đang hơn");
            Assert.Less(TrialPlan.Worth(Column(7), Me(1000), shift), 0);
            (shift.GuardHave, shift.CounterHave) = (shift.GuardNeed, 0);
            Assert.Less(TrialPlan.Worth(Column(7), Me(1000), shift), 0, "Đỡ đầy thì giữ, đừng phá cho tụt");
        }

        [Test]
        public void Thrift_lowers_the_price_of_a_skill_rounded_up()
        {
            Assert.AreEqual((25, 25), (TrialCharge.Cost(25, null), TrialCharge.Cost(25, new TrialCharge())));
            Assert.AreEqual((22, 53), (TrialCharge.Cost(25, new TrialCharge { Thrift = 15 }), TrialCharge.Cost(75, new TrialCharge { Thrift = 30 })));
        }

        [Test]
        public void Pieces_under_water_are_worth_nothing()
        {
            TrialCharge tide = Charge(4, 0, 0);
            (tide.Trick, tide.Zone) = (TrialTrick.Tide, 0xffff000000000000);
            Board b = Rules.NewBoard(new RandomRefill(new System.Random(3)));
            foreach (Move m in Rules.LegalMoves(b))
            {
                Board t = b.Clone();
                t.Swap(m);
                Outcome o = Rules.Settle(t, null);
                int all = o.Total, wet = 0;
                foreach (Wave w in o.Waves)
                    foreach (int cell in w.Cleared)
                        if (tide.InZone(cell)) wet++;
                TrialPlan.Drown(o, null);
                Assert.AreEqual(all, o.Total);
                TrialPlan.Drown(o, tide);
                Assert.AreEqual(all - wet, o.Total);
            }
        }

        [Test]
        public void A_mending_boss_makes_every_turn_want_a_counter_piece()
        {
            TrialCharge heal = Charge(4, 0, 0), plain = Charge(4, 0, 0);
            heal.Trick = TrialTrick.Heal;
            Assert.Greater(TrialPlan.Worth(Eats(Counter, 1), Me(1000), heal), TrialPlan.Worth(Eats(Counter, 1), Me(1000), plain));
            Assert.Greater(TrialPlan.Worth(Eats(Counter, 1), Me(400), heal), 0, "cạn máu đang lo Đỡ, một viên Phản vẫn chặn được lượt hồi máu");
        }

        [Test]
        public void Swords_feed_a_decree_arrows_ask_for_a_guard_piece_and_a_claw_asks_to_be_hit()
        {
            TrialCharge t = Charge(4, 0, 0);
            t.Trick = TrialTrick.Decree;
            Assert.Less(TrialPlan.Worth(Eats(0, 3), Me(1000), t), 0);
            t.Trick = TrialTrick.Volley;
            Assert.Greater(TrialPlan.Worth(Eats(Guard, 1), Me(1000), t), 0);
            t.GuardHave = t.GuardNeed;
            Assert.AreEqual(0, TrialPlan.Worth(Eats(Guard, 1), Me(1000), t));
            Assert.IsFalse(TrialPlan.Guards(Me(400), t), "thanh Đỡ đầy rồi");
            t.Trick = TrialTrick.Decree;
            Assert.AreEqual(0, TrialPlan.Worth(Eats(0, 3), Me(1000), t), "Đỡ đủ thì đòn mạnh thêm cũng không sao");
            (t.Trick, t.Zone) = (TrialTrick.Steal, 0b11);
            Assert.Greater(TrialPlan.Worth(new Outcome { Cells = 0b10 }, Me(1000), t), 0);
            Assert.AreEqual(0, TrialPlan.Worth(new Outcome { Cells = 0b100 }, Me(1000), t));
        }
    }
}
