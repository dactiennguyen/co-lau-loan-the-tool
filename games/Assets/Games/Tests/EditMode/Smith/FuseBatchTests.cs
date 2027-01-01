using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Smith;
using NUnit.Framework;

namespace Games.Tests
{
    public class FuseBatchTests
    {
        static ItemStack Stone(int level, int qty, bool locked = true) =>
            new ItemStack { ItemId = ItemSpec.StoneFirst + level - 1, Quantity = qty, Locked = locked };

        static int[] Counts(params (int level, int n)[] stones)
        {
            var c = new int[FuseBatch.MaxLevel + 1];
            foreach ((int level, int n) in stones) c[level] += n;
            return c;
        }

        [Test]
        public void Fees_follow_the_server_formula()
        {
            Assert.AreEqual(2, FuseBatch.FeeFor(2));
            Assert.AreEqual(7, FuseBatch.FeeFor(3));
            Assert.AreEqual(410, FuseBatch.FeeFor(6));
            Assert.AreEqual(1639, FuseBatch.FeeFor(7));
        }

        [Test]
        public void Four_stones_of_one_level_make_one_of_the_next()
        {
            int[] take = FuseBatch.NextTake(Counts((1, 5)), 2, out int level);
            Assert.AreEqual(2, level);
            Assert.AreEqual(4, take[1]);
        }

        [Test]
        public void Sixteen_low_stones_jump_two_levels_in_one_fuse()
        {
            int[] take = FuseBatch.NextTake(Counts((1, 16)), 3, out int level);
            Assert.AreEqual(3, level);
            Assert.AreEqual(16, take[1]);
        }

        [Test]
        public void Higher_stones_are_taken_first_so_the_fuse_uses_the_fewest()
        {
            // Đá 3 cần giá trị 16: 3 Đá 2 (12) + 4 Đá 1.
            int[] take = FuseBatch.NextTake(Counts((1, 10), (2, 3)), 3, out int level);
            Assert.AreEqual(3, level);
            Assert.AreEqual(3, take[2]);
            Assert.AreEqual(4, take[1]);
        }

        [Test]
        public void A_fuse_never_needs_more_than_24_stones()
        {
            // Đá 4 cần 64 Đá 1: quá 24 viên, nên lần đầu chỉ lên Đá 3.
            FuseBatch.NextTake(Counts((1, 64)), 4, out int level);
            Assert.AreEqual(3, level);
        }

        [Test]
        public void Stones_at_or_above_the_target_are_never_used()
        {
            Assert.IsNull(FuseBatch.NextTake(Counts((3, 8)), 3, out _));
            Assert.IsNull(FuseBatch.NextTake(Counts((1, 3)), 12, out _));
        }

        [Test]
        public void The_plan_cascades_up_to_the_target()
        {
            // 64 Đá 1 → 3 lần 16 viên ra Đá 3 (phí 7) → 3 Đá 3 + 16 Đá 1 (19 viên) ra Đá 4 (phí 26).
            FusePlan plan = FuseBatch.Plan(Counts((1, 64)), 4);
            Assert.AreEqual(4, plan.Steps);
            Assert.AreEqual(3 * 7 + 26, plan.Fee);
            Assert.AreEqual(1, plan.After[4]);
            Assert.AreEqual(0, plan.After[1]);
            Assert.AreEqual(4, plan.Highest);
        }

        [Test]
        public void Leftovers_that_cannot_reach_a_full_fuse_stay()
        {
            FusePlan plan = FuseBatch.Plan(Counts((1, 7)), 12);
            Assert.AreEqual(1, plan.Steps);
            Assert.AreEqual(3, plan.After[1]);
            Assert.AreEqual(1, plan.After[2]);
        }

        [Test]
        public void The_default_target_is_the_highest_level_reachable()
        {
            Assert.AreEqual(4, FuseBatch.DefaultTarget(Counts((1, 64))));
            Assert.AreEqual(FuseBatch.MinLevel, FuseBatch.DefaultTarget(Counts((1, 1))));
        }

        [Test]
        public void Only_stones_of_the_window_lock_kind_in_open_slots_count()
        {
            var bag = new List<ItemStack> { Stone(1, 5), Stone(1, 9, locked: false), null, Stone(2, 3), Stone(1, 50) };
            int[] locked = FuseBatch.Count(bag, 4, unlocked: false);
            Assert.AreEqual(5, locked[1]);
            Assert.AreEqual(3, locked[2]);
            int[] unlocked = FuseBatch.Count(bag, 4, unlocked: true);
            Assert.AreEqual(9, unlocked[1]);
            Assert.AreEqual(0, unlocked[2]);
        }

        [Test]
        public void The_next_step_picks_slots_across_stacks()
        {
            var bag = new List<ItemStack> { Stone(1, 2), Stone(1, 9, locked: false), Stone(1, 3) };
            FuseStep step = FuseBatch.Next(bag, bag.Count, false, 2);
            Assert.AreEqual(2, step.Level);
            Assert.AreEqual(2, step.Fee);
            CollectionAssert.AreEqual(new[] { (0, 2), (2, 2) }, step.Stones);
        }

        [Test]
        public void Waiting_for_the_server_too_long_times_out_and_resets_each_step()
        {
            var bag = new List<ItemStack> { Stone(1, 8) };
            var batch = new FuseBatch(false, 2, FuseBatch.Count(bag, 1, false));
            float limit = SmithSpec.Batch.ReplyTimeoutSeconds;
            batch.Advance(limit * 2);
            Assert.IsFalse(batch.TimedOut, "chưa gửi gì: không chờ server");
            batch.NextRequest(bag, 1);
            batch.Advance(limit - 1);
            Assert.IsFalse(batch.TimedOut);
            batch.Finished(true);
            batch.Advance(1);
            Assert.IsTrue(batch.TimedOut, "chờ kết quả + chờ túi tính chung một hạn");
            bag[0] = Stone(1, 4);
            bag.Add(Stone(2, 1));
            Assert.IsTrue(batch.BagCaughtUp(bag, 2));
            Assert.IsFalse(batch.TimedOut, "rảnh thì không quá hạn");
            batch.NextRequest(bag, 2);
            batch.Advance(limit - 0.1f);
            Assert.IsFalse(batch.TimedOut, "lần mới đếm lại từ 0");
            batch.Abort();
            Assert.IsFalse(batch.TimedOut);
        }

        [Test]
        public void The_run_waits_for_the_bag_before_sending_again()
        {
            var bag = new List<ItemStack> { Stone(1, 8) };
            var batch = new FuseBatch(false, 2, FuseBatch.Count(bag, 1, false));
            SmithRequest q = batch.NextRequest(bag, 1);
            Assert.AreEqual(SmithJob.Fuse, q.Job);
            Assert.IsTrue(q.Start);
            CollectionAssert.AreEqual(new[] { (0, 4) }, q.Stones);

            batch.Finished(true);
            Assert.AreEqual(1, batch.Done);
            Assert.AreEqual(2, batch.Fee);
            Assert.IsFalse(batch.BagCaughtUp(bag, 1), "bag not updated yet");

            bag[0] = Stone(1, 4);
            bag.Add(Stone(2, 1));
            Assert.IsTrue(batch.BagCaughtUp(bag, 2));
            Assert.IsNotNull(batch.NextRequest(bag, 2));
            batch.Finished(true);
            bag[0] = null;
            bag[1] = Stone(2, 2);
            Assert.IsTrue(batch.BagCaughtUp(bag, 2));
            Assert.IsNull(batch.NextRequest(bag, 2), "no full fuse left below level 2");
            Assert.AreEqual(2, batch.Done);
            int[] net = batch.Net(FuseBatch.Count(bag, 2, false));
            Assert.AreEqual(-8, net[1]);
            Assert.AreEqual(2, net[2]);
        }

        [Test]
        public void The_next_fuse_is_due_only_after_the_bag_and_the_gap_from_the_last_send()
        {
            var bag = new List<ItemStack> { Stone(1, 12) };
            var batch = new FuseBatch(false, 2, FuseBatch.Count(bag, 1, false));
            float gap = SmithSpec.Batch.StepSeconds;
            batch.NextRequest(bag, 1);
            batch.Finished(true);
            bag[0] = Stone(1, 8);
            batch.BagCaughtUp(bag, 1);
            Assert.IsFalse(batch.Due, "trả lời tức thì: vẫn phải nghỉ");
            batch.Advance(gap);
            Assert.IsTrue(batch.Due);

            batch.NextRequest(bag, 1);
            batch.Advance(gap * 3);
            Assert.IsFalse(batch.Due, "chưa có kết quả");
            batch.Finished(true);
            Assert.IsFalse(batch.Due, "chưa có gói túi");
            bag[0] = Stone(1, 4);
            batch.BagCaughtUp(bag, 1);
            Assert.IsTrue(batch.Due, "mạng chậm hơn khoảng nghỉ: không chờ thêm");
        }

        [Test]
        public void Stop_lets_the_pending_fuse_finish_then_sends_nothing()
        {
            var bag = new List<ItemStack> { Stone(1, 12) };
            var batch = new FuseBatch(false, 2, FuseBatch.Count(bag, 1, false));
            batch.NextRequest(bag, 1);
            batch.Stop();
            Assert.IsFalse(batch.Idle);
            batch.Finished(true);
            bag[0] = Stone(1, 8);
            Assert.IsTrue(batch.BagCaughtUp(bag, 1));
            Assert.IsTrue(batch.Idle);
            Assert.IsNull(batch.NextRequest(bag, 1));
            Assert.AreEqual(1, batch.Done);
        }

        [Test]
        public void A_refusal_aborts_without_waiting()
        {
            var bag = new List<ItemStack> { Stone(1, 12) };
            var batch = new FuseBatch(false, 2, FuseBatch.Count(bag, 1, false));
            batch.NextRequest(bag, 1);
            batch.Abort();
            Assert.IsTrue(batch.Idle);
            Assert.IsTrue(batch.Stopped);
            Assert.AreEqual(0, batch.Done);
        }
    }
}
