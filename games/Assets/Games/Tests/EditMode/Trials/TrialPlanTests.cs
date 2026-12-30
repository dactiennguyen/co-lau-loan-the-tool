using Games.Core.Ai;
using Games.Core.Match3;
using Games.Core.Trials;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Tự leo chọn Đỡ hay Phản (docs/remake/thap-nhi-ai-plan.md mục 6).</summary>
    public class TrialPlanTests
    {
        const int Guard = 2, Counter = 5; // âm dương, sao

        static AiSide Me(double hp) => new AiSide { Hp = hp, HpMax = 1000, Sword = 10 };

        static TrialCharge Charge(int left, int guard, int counter) => new TrialCharge
        {
            Charging = true, Left = left, Total = 4, GuardKind = Guard, GuardHave = guard, GuardNeed = 7,
            CounterKind = Counter, CounterHave = counter * TrialCharge.Piece, CounterNeed = 6 * TrialCharge.Piece,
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
        public void The_move_that_breaks_the_blow_is_worth_more_and_the_breaker_card_counts()
        {
            TrialCharge t = Charge(2, 0, 2);
            Assert.IsFalse(TrialPlan.Breaks(Eats(Counter, 3), t));
            Assert.IsTrue(TrialPlan.Breaks(Eats(Counter, 4), t));
            Assert.Greater(TrialPlan.Worth(Eats(Counter, 4), Me(1000), t), 2 * TrialPlan.Worth(Eats(Counter, 3), Me(1000), t));
            t.Hand = new[] { new TrialCard(TrialCards.Breaker, 1) };
            Assert.IsTrue(TrialPlan.Breaks(Eats(Counter, 3), t), "ba viên tính bốn rưỡi");
        }

        [Test]
        public void Skills_wait_for_the_double_damage_and_normal_battles_are_untouched()
        {
            Assert.IsTrue(TrialPlan.SavesSkill(Me(1000), Charge(3, 0, 3)));
            Assert.IsFalse(TrialPlan.SavesSkill(Me(400), Charge(3, 0, 3)), "cạn máu thì đang nhắm Đỡ, không có lúc gấp đôi để chờ");
            Assert.IsFalse(TrialPlan.SavesSkill(Me(1000), Charge(3, 0, 1)));
            var open = new TrialCharge { Double = true, Stunned = true };
            Assert.IsFalse(TrialPlan.SavesSkill(Me(1000), open));
            Assert.AreEqual((2.0, 1.0), (TrialPlan.Factor(open), TrialPlan.Factor(null)));
            Assert.AreEqual(0, TrialPlan.Worth(Eats(1, 5), Me(100), null));
            Assert.IsFalse(TrialPlan.SavesSkill(Me(1000), null));
        }
    }
}
