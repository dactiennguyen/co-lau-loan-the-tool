#nullable enable
using System;
using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Smith;
using NUnit.Framework;

namespace Games.Tests
{
    public class RingBatchTests
    {
        const int Max = 60;

        static readonly Func<int, ItemDef?> NoDef = _ => null;

        static ItemStack Ring(int tier, bool locked = false, int durability = Max) =>
            new ItemStack { ItemId = RingBatch.ItemOf(tier), Quantity = 1, Locked = locked, Durability = durability, MaxDurability = Max };

        static List<ItemStack?> Bag(params ItemStack?[] items) => new List<ItemStack?>(items);

        static List<ItemStack?> Rings(int tier, int unlocked, int locked = 0)
        {
            var bag = new List<ItemStack?>();
            for (int i = 0; i < locked; i++) bag.Add(Ring(tier, true));
            for (int i = 0; i < unlocked; i++) bag.Add(Ring(tier));
            return bag;
        }

        static RingStock Stock(List<ItemStack?> bag) => RingBatch.Count(bag, bag.Count, NoDef);

        [Test]
        public void Gem_loss_warning_follows_the_lock_mode()
        {
            ItemStack gemmed = Ring(1, locked: true);
            gemmed.Stars = 1;
            List<ItemStack?> bag = Bag(Ring(1), Ring(1), gemmed);
            var plan = new RingQuickPlan { From = 1, To = 2 };
            Assert.IsTrue(RingBatch.MayEatGems(bag, bag.Count, NoDef, plan), "cả hai loại: nhẫn khoá có sao có thể bị dùng");
            plan.Mode = RingLockMode.Unlocked;
            Assert.IsFalse(RingBatch.MayEatGems(bag, bag.Count, NoDef, plan), "chỉ không khoá: nhẫn khoá không bị dùng");
            plan.Mode = RingLockMode.Locked;
            Assert.IsTrue(RingBatch.MayEatGems(bag, bag.Count, NoDef, plan));
        }

        [Test]
        public void The_lock_mode_asked_in_the_confirm_box_is_the_one_the_run_uses()
        {
            ItemStack starred = Ring(2, locked: true);
            starred.Stars = 1;
            List<ItemStack?> bag = Bag(Ring(1, true), Ring(1, true), Ring(1), Ring(1), starred, Ring(2, true));
            var plan = new RingQuickPlan { From = 1, To = 3, Want = 0, Mode = RingLockMode.Unlocked };
            RingLockMode asked = RingBatch.EffectiveMode(Stock(bag), plan);
            Assert.AreEqual(RingLockMode.Unlocked, asked);
            Assert.IsFalse(RingBatch.MayEatGems(bag, bag.Count, NoDef, plan, asked), "chỉ không khoá: hộp không cảnh báo");
            // Lần ghép trước (hai nhẫn khoá tầng 1) xong trong lúc hộp mở: tầng 1 chỉ còn nhẫn không khoá.
            bag[0] = null;
            bag[1] = null;
            Assert.AreEqual(RingLockMode.Both, RingBatch.EffectiveMode(Stock(bag), plan), "theo túi mới thì thành Cả hai");
            Assert.IsTrue(RingBatch.MayEatGems(bag, bag.Count, NoDef, plan), "Cả hai sẽ dùng nhẫn tầng 2 đã nâng sao");
            Assert.IsFalse(RingBatch.MayEatGems(bag, bag.Count, NoDef, plan, asked));
            var batch = new RingBatch(plan, Stock(bag), asked);
            Assert.AreEqual(RingLockMode.Unlocked, batch.Plan.Mode, "đợt chạy đúng chế độ hộp đã hỏi");
            SmithRequest q = batch.NextRequest(bag, bag.Count, NoDef)!;
            CollectionAssert.AreEquivalent(new[] { 2, 3 }, q.Slots, "chỉ ghép cặp không khoá, không đụng nhẫn tầng 2 khoá");
        }

        /// <summary>Server như game-server <c>smith::pair::ring_merge</c>: thành công mất cả hai, nhẫn mới vào ô trống thấp nhất (khoá nếu có nhẫn khoá); thất bại mất nhẫn khoá trước.</summary>
        static bool Apply(List<ItemStack?> bag, SmithRequest q, bool success)
        {
            ItemStack a = bag[q.Slots[0]]!, b = bag[q.Slots[1]]!;
            if (success)
            {
                bool locked = a.Locked || b.Locked;
                bag[q.Slots[0]] = null;
                bag[q.Slots[1]] = null;
                int free = bag.IndexOf(null);
                bag[free] = Ring(RingBatch.TierOf(a.ItemId) + 1, locked);
            }
            else bag[b.Locked && !a.Locked ? q.Slots[1] : q.Slots[0]] = null;
            return success;
        }

        /// <summary>Chạy cả đợt với chuỗi kết quả <paramref name="results"/> (lặp lại), mỗi lần chờ đủ thời gian giữa hai lần.</summary>
        static RingBatch Run(List<ItemStack?> bag, RingQuickPlan plan, params bool[] results)
        {
            var batch = new RingBatch(plan, Stock(bag));
            for (int i = 0; i < 500; i++)
            {
                SmithRequest? q = batch.NextRequest(bag, bag.Count, NoDef);
                if (q == null) break;
                batch.Finished(Apply(bag, q, results[i % results.Length]));
                Assert.IsTrue(batch.BagCaughtUp(bag, bag.Count, NoDef));
                batch.Advance(SmithSpec.RingQuick.StepDelaySeconds);
                Assert.IsTrue(batch.Due);
            }
            return batch;
        }

        [Test]
        public void Six_tiers_follow_the_smith_ring_list()
        {
            Assert.AreEqual(6, RingBatch.TopTier);
            Assert.AreEqual(375, RingBatch.ItemOf(1));
            Assert.AreEqual(749, RingBatch.ItemOf(6));
            Assert.AreEqual(5, RingBatch.TierOf(748));
            Assert.AreEqual(0, RingBatch.TierOf(35));
        }

        [Test]
        public void Only_full_durability_rings_are_counted_split_by_lock()
        {
            List<ItemStack?> bag = Bag(Ring(1), Ring(1, true), Ring(1, durability: 59), null, Ring(2, true),
                new ItemStack { ItemId = 375, Durability = -1 }, new ItemStack { ItemId = 35, Quantity = 3 });
            RingStock s = Stock(bag);
            Assert.AreEqual(2, s.Unlocked[1], "nhẫn chưa có độ bền (gói Durability chưa tới) coi là nguyên");
            Assert.AreEqual(1, s.Locked[1]);
            Assert.AreEqual(1, s.Locked[2]);
            Assert.AreEqual(3, s.Usable(1, RingLockMode.Both));
            Assert.AreEqual(2, s.Usable(1, RingLockMode.Unlocked));
            Assert.AreEqual(1, s.Usable(1, RingLockMode.Locked));
            Assert.AreEqual(2, RingBatch.Count(bag, 2, NoDef).Total(1), "chỉ ô mở của túi");
        }

        [Test]
        public void Ghep_needs_two_usable_rings_beyond_keep_and_a_higher_target()
        {
            // Như sqa.h(): K = 2, Q = 1 → tắt; K = 3, Q = 1 → bật.
            Assert.IsFalse(RingBatch.CanStart(Stock(Rings(1, 2)), new RingQuickPlan { From = 1, To = 2, Keep = 1 }));
            Assert.IsTrue(RingBatch.CanStart(Stock(Rings(1, 3)), new RingQuickPlan { From = 1, To = 2, Keep = 1 }));
            Assert.IsFalse(RingBatch.CanStart(Stock(Rings(1, 3)), new RingQuickPlan { From = 2, To = 2 }));
            Assert.IsFalse(RingBatch.CanStart(Stock(Rings(1, 1, 1)), new RingQuickPlan { From = 1, To = 2, Mode = RingLockMode.Unlocked }));
            Assert.IsTrue(RingBatch.CanStart(Stock(Rings(1, 1, 1)), new RingQuickPlan { From = 1, To = 2, Mode = RingLockMode.Both }));
        }

        [Test]
        public void Lock_row_shows_only_when_the_from_tier_has_both_kinds()
        {
            RingStock both = Stock(Rings(1, 2, 1)), unlockedOnly = Stock(Rings(1, 3));
            Assert.IsTrue(RingBatch.ShowsLockRow(both, 1));
            Assert.IsFalse(RingBatch.ShowsLockRow(unlockedOnly, 1));
            Assert.IsFalse(RingBatch.ShowsLockRow(both, 2));
            var plan = new RingQuickPlan { From = 1, To = 2, Mode = RingLockMode.Locked };
            Assert.AreEqual(RingLockMode.Locked, RingBatch.EffectiveMode(both, plan));
            Assert.AreEqual(RingLockMode.Both, RingBatch.EffectiveMode(unlockedOnly, plan), "hàng ẩn: dùng cả hai");
        }

        [TestCase(50, 1, 2, 1, 0, 0, 3)]
        [TestCase(50, 1, 2, 3, 0, 0, 9)]
        [TestCase(50, 1, 3, 1, 0, 0, 9)]
        [TestCase(50, 1, 3, 1, 1, 0, 6)]
        [TestCase(50, 1, 3, 1, 2, 0, 3)]
        [TestCase(50, 1, 3, 1, 3, 0, 0)]
        [TestCase(50, 1, 3, 2, 1, 0, 15)]
        [TestCase(50, 1, 4, 1, 0, 0, 27)]
        [TestCase(40, 1, 4, 2, 1, 1, 70)]
        [TestCase(50, 1, 3, 1, 0, 1, 9)] // LN3 là tầng đích: không trừ
        public void Estimate_matches_the_original_table(int rate, int from, int to, int want, int ln2, int ln3, int expected)
        {
            // captures/apk-1.2.1-vc11/notes/rings-chests-storage.md §1.4 (giả lập sqc.a 0x22f0d8c).
            int[] held = { 0, 0, ln2, ln3, 0, 0, 0 };
            Assert.AreEqual((long)expected, RingBatch.Estimate(rate, from, to, want, t => held[t]));
        }

        [Test]
        public void Estimate_for_until_empty_is_the_cost_of_one_ring()
        {
            Assert.AreEqual(9, RingBatch.Estimate(50, 1, 3, 0, _ => 5), "P = 0: c^(O−N), không trừ nhẫn đang có");
            Assert.AreEqual(4, RingBatch.Estimate(30, 1, 2, 0, _ => 0));
            Assert.AreEqual(3, RingBatch.CostPerRing(50), 1e-9);
            Assert.AreEqual(2, RingBatch.CostPerRing(100), 1e-9);
        }

        [Test]
        public void Estimate_from_the_bag_counts_held_rings_by_mode()
        {
            List<ItemStack?> bag = Rings(1, 6);
            bag.Add(Ring(2, true));
            bag.Add(Ring(2));
            RingStock s = Stock(bag);
            Assert.AreEqual(3, RingBatch.Estimate(50, s, new RingQuickPlan { From = 1, To = 3, Want = 1 }), "9 − 2·3");
            Assert.AreEqual(9, RingBatch.Estimate(50, Stock(Rings(1, 6)), new RingQuickPlan { From = 1, To = 3, Want = 1 }));
        }

        [Test]
        public void Each_step_merges_the_highest_tier_below_the_target_first()
        {
            List<ItemStack?> bag = Rings(1, 4);
            bag.Add(Ring(2));
            bag.Add(Ring(2));
            bag.Add(Ring(3));
            bag.Add(Ring(3));
            RingStep? step = RingBatch.NextStep(bag, bag.Count, NoDef, new RingQuickPlan { From = 1, To = 3 });
            Assert.AreEqual(2, step!.Tier, "LN3 là tầng đích: không ghép");
            Assert.AreEqual(4, step.SlotA);
            Assert.AreEqual(5, step.SlotB);
            step = RingBatch.NextStep(bag, bag.Count, NoDef, new RingQuickPlan { From = 1, To = 4 });
            Assert.AreEqual(3, step!.Tier);
        }

        [Test]
        public void Waiting_for_the_server_too_long_times_out_and_resets_each_step()
        {
            List<ItemStack?> bag = Rings(1, 4);
            var batch = new RingBatch(new RingQuickPlan { From = 1, To = 2, Want = 0 }, Stock(bag));
            float limit = SmithSpec.RingQuick.ReplyTimeoutSeconds;
            SmithRequest? q = batch.NextRequest(bag, bag.Count, NoDef);
            batch.Advance(limit - 1);
            Assert.IsFalse(batch.TimedOut, "chưa quá hạn");
            batch.Finished(Apply(bag, q!, true));
            batch.Advance(0.5f);
            Assert.IsFalse(batch.TimedOut, "chờ kết quả + chờ túi tính chung một hạn");
            batch.Advance(0.5f);
            Assert.IsTrue(batch.TimedOut, "quá hạn khi còn chờ gói túi");
            Assert.IsTrue(batch.BagCaughtUp(bag, bag.Count, NoDef));
            Assert.IsFalse(batch.TimedOut, "rảnh thì không quá hạn");
            batch.Advance(limit * 3);
            Assert.IsFalse(batch.TimedOut, "đếm thời gian chờ giữa hai lần không phải chờ server");
            batch.NextRequest(bag, bag.Count, NoDef);
            batch.Advance(limit - 0.1f);
            Assert.IsFalse(batch.TimedOut, "lần mới đếm lại từ 0");
        }

        [Test]
        public void Keep_holds_back_rings_of_the_from_tier_only()
        {
            var plan = new RingQuickPlan { From = 1, To = 2, Keep = 2, Want = 0 };
            Assert.IsNull(RingBatch.NextStep(Rings(1, 3), 3, NoDef, plan));
            Assert.IsNotNull(RingBatch.NextStep(Rings(1, 4), 4, NoDef, plan));
            // 6 nhẫn, giữ 2, thành công hết → 2 lần ghép (notes §1.6).
            List<ItemStack?> bag = Rings(1, 6);
            RingBatch b = Run(bag, plan, true);
            Assert.AreEqual(2, b.Steps);
            Assert.AreEqual(2, Stock(bag).Total(1));
            Assert.AreEqual(RingStopReason.NoPair, b.Reason);
        }

        [Test]
        public void Lock_modes_pick_only_their_rings()
        {
            List<ItemStack?> bag = Bag(Ring(1), Ring(1, true), Ring(1), Ring(1, true));
            RingStep? unlocked = RingBatch.NextStep(bag, 4, NoDef, new RingQuickPlan { Mode = RingLockMode.Unlocked });
            Assert.AreEqual((0, 2), (unlocked!.SlotA, unlocked.SlotB));
            RingStep? locked = RingBatch.NextStep(bag, 4, NoDef, new RingQuickPlan { Mode = RingLockMode.Locked });
            Assert.AreEqual((1, 3), (locked!.SlotA, locked.SlotB));
            Assert.IsNull(RingBatch.NextStep(Bag(Ring(1), Ring(1, true), Ring(1, true)), 3, NoDef, new RingQuickPlan { Mode = RingLockMode.Unlocked }));
        }

        [Test]
        public void Both_mode_pairs_same_lock_before_mixing()
        {
            var plan = new RingQuickPlan { Mode = RingLockMode.Both };
            RingStep? s = RingBatch.NextStep(Bag(Ring(1), Ring(1, true), Ring(1), Ring(1, true)), 4, NoDef, plan);
            Assert.AreEqual((1, 3), (s!.SlotA, s.SlotB), "khoá + khoá trước");
            s = RingBatch.NextStep(Bag(Ring(1), Ring(1, true), Ring(1)), 3, NoDef, plan);
            Assert.AreEqual((0, 2), (s!.SlotA, s.SlotB), "rồi không khoá + không khoá");
            s = RingBatch.NextStep(Bag(Ring(1), Ring(1, true)), 2, NoDef, plan);
            Assert.AreEqual((0, 1), (s!.SlotA, s.SlotB), "cuối cùng mới trộn");
        }

        [Test]
        public void Request_is_the_plain_two_slot_ring_merge()
        {
            List<ItemStack?> bag = Rings(1, 2);
            SmithRequest? q = new RingBatch(new RingQuickPlan(), Stock(bag)).NextRequest(bag, 2, NoDef);
            Assert.AreEqual(SmithJob.RingMerge, q!.Job);
            Assert.IsTrue(q.Start);
            CollectionAssert.AreEqual(new[] { 0, 1 }, q.Slots);
            Assert.AreEqual(new byte[] { 1, 2, 0, 1 }, SmithMessages.Request(q));
        }

        [Test]
        public void Stops_when_the_wanted_count_of_target_rings_is_made()
        {
            List<ItemStack?> bag = Rings(1, 10);
            bag.AddRange(new ItemStack?[10]);
            RingBatch b = Run(bag, new RingQuickPlan { From = 1, To = 3, Want = 1 }, true);
            Assert.AreEqual(RingStopReason.Target, b.Reason);
            Assert.AreEqual(1, b.Made);
            Assert.AreEqual(3, b.Steps, "LN1+LN1, LN1+LN1, LN2+LN2");
            Assert.AreEqual(1, Stock(bag).Total(3));
            Assert.AreEqual(6, Stock(bag).Total(1));
        }

        [Test]
        public void Want_zero_merges_until_no_pair_is_left()
        {
            List<ItemStack?> bag = Rings(1, 8);
            RingBatch b = Run(bag, new RingQuickPlan { From = 1, To = 4, Want = 0 }, true);
            Assert.AreEqual(RingStopReason.NoPair, b.Reason);
            Assert.AreEqual(7, b.Steps);
            Assert.AreEqual(1, Stock(bag).Total(4));
            Assert.AreEqual(1, b.Made);
        }

        [Test]
        public void Failures_lose_one_ring_and_are_tallied_per_tier()
        {
            List<ItemStack?> bag = Rings(1, 5);
            RingBatch b = Run(bag, new RingQuickPlan { From = 1, To = 2, Want = 0 }, false, true);
            // 5 → thất bại (4) → thành công (2 + LN2) → thất bại (1): hết cặp.
            Assert.AreEqual(3, b.Steps);
            Assert.AreEqual(1, b.Successes);
            Assert.AreEqual(2, b.Failures);
            Assert.AreEqual(2, b.Lost[1]);
            Assert.AreEqual(1, b.Received[2]);
            Assert.AreEqual(RingStopReason.NoPair, b.Reason);
        }

        [Test]
        public void Lock_mode_is_fixed_at_start_even_when_the_row_would_hide()
        {
            // Khoá ở tầng Từ hết sau 2 lần: chế độ vẫn là Khóa, không chuyển sang Cả hai giữa đợt.
            List<ItemStack?> bag = Rings(1, 3, 4);
            RingBatch b = Run(bag, new RingQuickPlan { From = 1, To = 3, Want = 0, Mode = RingLockMode.Locked }, true);
            Assert.AreEqual(RingLockMode.Locked, b.Plan.Mode);
            Assert.AreEqual(3, b.Steps);
            Assert.AreEqual(1, Stock(bag).Locked[3]);

            var hidden = new RingBatch(new RingQuickPlan { Mode = RingLockMode.Unlocked }, Stock(Rings(1, 0, 3)));
            Assert.AreEqual(RingLockMode.Both, hidden.Plan.Mode, "hàng Dùng nhẫn ẩn lúc bắt đầu: Cả hai");
        }

        [Test]
        public void Locked_mode_keeps_unlocked_rings_untouched()
        {
            List<ItemStack?> bag = Rings(1, 3, 4);
            Run(bag, new RingQuickPlan { From = 1, To = 2, Want = 0, Mode = RingLockMode.Locked }, true);
            RingStock s = Stock(bag);
            Assert.AreEqual(3, s.Unlocked[1]);
            Assert.AreEqual(0, s.Locked[1]);
            Assert.AreEqual(2, s.Locked[2]);
        }

        [Test]
        public void Next_merge_waits_for_the_bag_then_one_second()
        {
            List<ItemStack?> bag = Rings(1, 6);
            var b = new RingBatch(new RingQuickPlan { From = 1, To = 2, Want = 0 }, Stock(bag));
            SmithRequest? q = b.NextRequest(bag, bag.Count, NoDef);
            Assert.IsFalse(b.Due, "đang chờ kết quả");
            b.Finished(true);
            Assert.IsTrue(b.WaitingBag);
            Assert.IsFalse(b.BagCaughtUp(bag, bag.Count, NoDef), "túi chưa đổi");
            Assert.IsFalse(b.Due);
            Apply(bag, q!, true);
            Assert.IsTrue(b.BagCaughtUp(bag, bag.Count, NoDef));
            Assert.IsFalse(b.Due, "chờ 1 s");
            b.Advance(0.6f);
            Assert.IsFalse(b.Due);
            b.Advance(0.5f);
            Assert.IsTrue(b.Due);
            Assert.AreEqual(1f, SmithSpec.RingQuick.StepDelaySeconds);
        }

        [Test]
        public void Stop_lets_the_pending_merge_finish_and_abort_does_not()
        {
            List<ItemStack?> bag = Rings(1, 6);
            var b = new RingBatch(new RingQuickPlan { Want = 0 }, Stock(bag));
            SmithRequest? q = b.NextRequest(bag, bag.Count, NoDef);
            b.Stop();
            Assert.AreEqual(RingStopReason.Stopped, b.Reason);
            Assert.IsFalse(b.Idle);
            b.Finished(false);
            Apply(bag, q!, false);
            Assert.IsTrue(b.BagCaughtUp(bag, bag.Count, NoDef));
            Assert.IsTrue(b.Idle);
            Assert.AreEqual(1, b.Steps);
            Assert.IsFalse(b.Due);
            Assert.IsNull(b.NextRequest(bag, bag.Count, NoDef));

            var c = new RingBatch(new RingQuickPlan { Want = 0 }, Stock(bag));
            c.NextRequest(bag, bag.Count, NoDef);
            c.Abort();
            Assert.AreEqual(RingStopReason.Refused, c.Reason);
            Assert.IsTrue(c.Idle);
            c.Finished(true);
            Assert.AreEqual(0, c.Steps, "kết quả tới sau khi bỏ không được đếm");
        }

        [Test]
        public void Default_from_is_the_lowest_tier_with_a_pair()
        {
            Assert.AreEqual(2, RingBatch.DefaultFrom(Stock(Bag(Ring(1), Ring(2), Ring(2, true)))));
            Assert.AreEqual(1, RingBatch.DefaultFrom(Stock(Bag(Ring(1), Ring(6), Ring(6)))));
            Assert.IsFalse(RingBatch.AnyPair(Stock(Bag(Ring(1), Ring(6), Ring(6)))), "tầng cao nhất không ghép tiếp");
        }
    }
}
