using Games.Core.Art;
using Games.Core.Common;
using Games.Core.Items;
using NUnit.Framework;

namespace Games.Tests
{
    public class ItemSlotTests
    {
        [Test]
        public void Tier_and_comet_count_follow_the_level_tables()
        {
            int[] tiers = { 0, 1, 1, 1, 1, 2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 5, 5 };
            int[] comets = { 0, 1, 2, 3, 4, 1, 2, 3, 4, 1, 2, 3, 4, 3, 4, 3, 4 };
            for (int plus = 0; plus <= 16; plus++)
            {
                Assert.AreEqual(tiers[plus], SlotFx.Tier(plus), "tier +" + plus);
                Assert.AreEqual(comets[plus], SlotFx.Comets(plus), "comets +" + plus);
            }
            Assert.AreEqual(0, SlotFx.Tier(-1));
            Assert.AreEqual(SlotFx.Tier(16), SlotFx.Tier(20), "thiếu tấm viền riêng thì giữ viền +16");
            Assert.AreEqual(SlotFx.Comets(16), SlotFx.Comets(17));
        }

        [Test]
        public void Levels_above_16_have_their_own_border()
        {
            foreach (int plus in new[] { -1, 0, 1, 16 }) Assert.AreEqual(0, SlotFx.Blaze(plus), "+" + plus);
            for (int plus = 17; plus <= 20; plus++) Assert.AreEqual(plus, SlotFx.Blaze(plus));
            Assert.AreEqual(20, SlotFx.Blaze(21));
            Assert.AreEqual(SlotFxSpec.Steps, SlotFxSpec.BlazeColumns * SlotFxSpec.BlazeRows);
        }

        [Test]
        public void The_level_up_flash_is_stronger_when_the_border_changes()
        {
            Assert.IsFalse(SlotFx.ChangesLook(15, 16));
            Assert.IsTrue(SlotFx.ChangesLook(14, 15));
            for (int plus = 16; plus < 20; plus++) Assert.IsTrue(SlotFx.ChangesLook(plus, plus + 1), "+" + plus);
            Assert.IsTrue(SlotFx.ChangesLook(20, 16), "tụt về +16");
            Assert.IsFalse(SlotFx.ChangesLook(20, 20));
        }

        [Test]
        public void Every_animation_table_has_48_steps()
        {
            Assert.AreEqual(SlotFxSpec.Steps, SlotFxSpec.GlowPulse.Count);
            Assert.AreEqual(SlotFxSpec.Steps, SlotFxSpec.GlintPulse.Count);
            Assert.AreEqual(SlotFxSpec.Steps, SlotFxSpec.GlintX.Count);
            Assert.AreEqual(SlotFxSpec.Steps, SlotFxSpec.GlintY.Count);
            Assert.AreEqual(SlotFxSpec.MaxTier + 1, SlotFxSpec.CometTint.Count);
            Assert.AreEqual(SlotFxSpec.MaxTier + 1, SlotFxSpec.GlintTint.Count);
        }

        [Test]
        public void Step_wraps_the_tick_plus_phase_at_48()
        {
            Assert.AreEqual(0, SlotFx.Step(0, 0));
            Assert.AreEqual(47, SlotFx.Step(47, 0));
            Assert.AreEqual(0, SlotFx.Step(47, 1));
            Assert.AreEqual((2500 + 30) % 48, SlotFx.Step(2500, 30));
            Assert.AreEqual(47, SlotFx.Step(-1, 0));
        }

        [Test]
        public void Comets_are_spread_evenly_and_turn_a_quarter_every_12_steps()
        {
            Assert.AreEqual(0, SlotFx.CometStep(0, 0, 2));
            Assert.AreEqual(24, SlotFx.CometStep(0, 1, 2));
            Assert.AreEqual(new[] { 5, 21, 37 }, new[] { SlotFx.CometStep(5, 0, 3), SlotFx.CometStep(5, 1, 3), SlotFx.CometStep(5, 2, 3) });
            Assert.AreEqual(4, SlotFx.CometStep(40, 1, 4));
            Assert.AreEqual(0f, SlotFx.CometAngle(0));
            Assert.AreEqual(0f, SlotFx.CometAngle(11));
            Assert.AreEqual(-90f, SlotFx.CometAngle(12));
            Assert.AreEqual(-180f, SlotFx.CometAngle(24));
            Assert.AreEqual(-270f, SlotFx.CometAngle(47));
            Assert.AreEqual(3, SlotFx.CometFrame(27));
        }

        [Test]
        public void Only_tiers_4_and_5_pulse_the_glow()
        {
            for (int tier = 1; tier <= 3; tier++) Assert.AreEqual(1f, SlotFx.GlowAlpha(tier, 30));
            Assert.AreEqual(0.731f, SlotFx.GlowAlpha(4, 31), 1e-6);
            Assert.AreEqual(1f, SlotFx.GlowAlpha(5, 12), 1e-6);
            Assert.AreEqual(0.7f, SlotFx.GlowAlpha(5, 36), 1e-6);
        }

        [Test]
        public void Glint_runs_round_the_cell_with_the_frida_sample()
        {
            Assert.AreEqual(0.6271f, SlotFx.GlintX(7), 1e-6);
            Assert.AreEqual(0.081f, SlotFx.GlintY(7), 1e-6);
            Assert.AreEqual(0.6853f, SlotFx.GlintAlpha(7), 1e-6);
            Assert.AreEqual(0.919f, SlotFx.GlintX(12), 1e-6);
            Assert.AreEqual(0.919f, SlotFx.GlintY(24), 1e-6);
            Assert.AreEqual(0.081f, SlotFx.GlintX(36), 1e-6);
            Assert.AreEqual(0.5f, SlotFx.GlintAlpha(36), 1e-6);
            Assert.AreEqual(1f, SlotFx.GlintAlpha(24), 1e-6);
        }

        [Test]
        public void Phase_is_the_uuid_java_hash_or_the_object_identity_hash_mod_48()
        {
            Assert.AreEqual(96354, SlotFx.JavaHash("abc"));
            Assert.AreEqual(0, SlotFx.JavaHash(""));
            Assert.AreEqual(96354 % 48, SlotFx.Phase("abc", null));
            var it = new ItemStack { ItemId = 286, Uid = "u-1" };
            Assert.AreEqual((SlotFx.JavaHash("u-1") & 0x7fffffff) % 48, SlotFx.Phase(it.Uid, it));
            var bare = new ItemStack { ItemId = 286 };
            int identity = (System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(bare) & 0x7fffffff) % 48;
            Assert.AreEqual(identity, SlotFx.Phase(bare.Uid, bare));
            Assert.AreEqual(identity, SlotFx.Phase(null, bare));
            Assert.AreEqual(SlotFx.Phase(bare.Uid, bare), SlotFx.Phase(bare.Uid, bare));
            for (int i = 0; i < 200; i++) Assert.That(SlotFx.Phase("item-uuid-" + i, null), Is.InRange(0, SlotFxSpec.Steps - 1));
            Assert.That(SlotFx.Phase(int.MinValue), Is.InRange(0, SlotFxSpec.Steps - 1));
        }

        [Test]
        public void Comet_frames_are_cut_top_down()
        {
            Assert.AreEqual(1188f, SlotFx.CometFrameBottom(0, 1296), 1e-3);
            Assert.AreEqual(0f, SlotFx.CometFrameBottom(11, 1296), 1e-3);
            Assert.AreEqual(1296f - 108f * 8, SlotFx.CometFrameBottom(7, 1296), 1e-3);
        }

        static readonly float[][] LiveDraws =
        {
            new[] { 132f, 379, 30, 189817, 0, 0, 156.8634f, 419.626f, 0.6853f },
            new[] { 132f, 379, 30, 189817, 1, -180, 143.1366f, 374.374f, 0.6853f },
            new[] { 132f, 329, 8, 189817, 0, -180, 135.8898f, 324.374f, 0.5732f },
            new[] { 132f, 329, 8, 189817, 1, 0, 164.1102f, 369.626f, 0.5732f },
            new[] { 132f, 279, 15, 189817, 0, -270, 127.374f, 292.9932f, 0.625f },
            new[] { 132f, 279, 15, 189817, 1, -90, 172.626f, 301.0068f, 0.625f },
            new[] { 314f, 279, 38, 189819, 0, -90, 354.626f, 297.3834f, 0.6853f },
            new[] { 314f, 279, 38, 189819, 1, -270, 309.374f, 296.6166f, 0.6853f },
            new[] { 314f, 329, 16, 189823, 0, -270, 310.3244f, 368.1356f, 0.9915f },
            new[] { 314f, 329, 16, 189823, 1, -90, 353.6756f, 325.8644f, 0.9915f },
            new[] { 132f, 279, 15, 189825, 0, 0, 131.4996f, 319.626f, 1f },
            new[] { 132f, 279, 15, 189825, 1, -180, 168.5004f, 274.374f, 1f },
        };

        [Test]
        public void Comets_and_glints_match_the_live_draw_calls_of_30_11()
        {
            const float size = 54, glint = 12;
            foreach (float[] d in LiveDraws)
            {
                float gx = d[0] - 3, gy = d[1] - 3;
                int t = SlotFx.Step((long)d[3], (int)d[2]), s = SlotFx.CometStep(t, (int)d[4], 2);
                Assert.AreEqual(d[5], SlotFx.CometAngle(s), 1e-4, "angle");
                Assert.AreEqual(d[6], gx + SlotFx.GlintX(s) * size - glint / 2, 2e-3, "glint x");
                Assert.AreEqual(d[7], gy + (1 - SlotFx.GlintY(s)) * size - glint / 2, 2e-3, "glint y");
                Assert.AreEqual(d[8], SlotFx.GlintAlpha(s), 1e-4, "glint alpha");
            }
        }

        [Test]
        public void Bag_rows_are_open_over_10_plus_one_and_the_rest_is_locked()
        {
            Assert.AreEqual(5, ItemSlotRules.Rows(42, 10));
            Assert.AreEqual(5, ItemSlotRules.Rows(40, 10));
            Assert.AreEqual(6, ItemSlotRules.Rows(50, 10));
            Assert.AreEqual(1, ItemSlotRules.Rows(0, 10));
            Assert.AreEqual(1, ItemSlotRules.Rows(-3, 10));
            Assert.IsFalse(ItemSlotRules.Locked(41, 42));
            Assert.IsTrue(ItemSlotRules.Locked(42, 42));
            Assert.IsTrue(ItemSlotRules.Locked(49, 42));
            int locked = 0;
            for (int i = 0; i < ItemSlotRules.Rows(42, 10) * 10; i++) if (ItemSlotRules.Locked(i, 42)) locked++;
            Assert.AreEqual(8, locked);
        }

        [Test]
        public void Corner_texts_and_broken_heart_are_independent()
        {
            Assert.IsFalse(ItemSlotRules.ShowPlus(0));
            Assert.IsTrue(ItemSlotRules.ShowPlus(1));
            Assert.IsTrue(ItemSlotRules.ShowPlus(16));
            Assert.IsTrue(ItemSlotRules.ShowQuantity(999, 1));
            Assert.IsFalse(ItemSlotRules.ShowQuantity(999, 0));
            Assert.IsFalse(ItemSlotRules.ShowQuantity(1, 5));
            Assert.IsTrue(ItemSlotRules.ShowPlus(3) && ItemSlotRules.ShowQuantity(10, 2));
            Assert.IsTrue(ItemSlotRules.Broken(0, 60));
            Assert.IsFalse(ItemSlotRules.Broken(0, 0));
            Assert.IsFalse(ItemSlotRules.Broken(-1, 60));
            Assert.IsFalse(ItemSlotRules.Broken(1, 60));
        }

        [Test]
        public void Quality_shows_only_for_wearables_with_a_quality_from_0_to_3()
        {
            foreach (int type in new[] { 0, 1, 2, 3, 8, 9 })
            {
                for (int q = 0; q <= 3; q++) Assert.IsTrue(ItemSlotRules.HasQuality(type, (Quality)q), "type " + type + " q " + q);
                Assert.IsFalse(ItemSlotRules.HasQuality(type, Quality.None), "type " + type + " q -1");
                Assert.IsFalse(ItemSlotRules.HasQuality(type, (Quality)4), "type " + type + " q 4");
            }
            foreach (int type in new[] { 4, 5, 7, 10, 20, 22, 29 })
                Assert.IsFalse(ItemSlotRules.HasQuality(type, Quality.Epic), "type " + type);
            Assert.AreEqual((int)ItemSpec.Quality.Max + 1, ItemSpec.Quality.Names.Count);
            Assert.AreEqual(Quality.None, new ItemStack().Quality);
        }

        [Test]
        public void Title_appends_the_plus_level_from_1()
        {
            Assert.AreEqual("Kiếm Anh Hùng", ItemSlotRules.Title("Kiếm Anh Hùng", 0));
            Assert.AreEqual("Kiếm Anh Hùng +6", ItemSlotRules.Title("Kiếm Anh Hùng", 6));
        }
    }
}
