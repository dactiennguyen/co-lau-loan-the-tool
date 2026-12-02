using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.UI.Screens;
using NUnit.Framework;

namespace Games.Tests
{
    public class BattleAreaCFixTests
    {
        static SkillStage Stage()
        {
            var s = new SkillStage { BoardX = 342, BoardY = 93, Zoom = 1, ScreenWidth = 1068 };
            s.Boxes[0] = new SkillBox(232, 339, 84, 81, 1, 1);
            s.Boxes[1] = new SkillBox(759, 339, 84, 81, 1, 2);
            return s;
        }

        static int A74(int code, IReadOnlyList<int> targets, IReadOnlyList<int> cells, params int[] rolls)
        {
            var queue = new Queue<int>(rolls);
            return SkillScript.Plan(code, 0, Stage(), targets, cells, n => queue.Count > 0 ? queue.Dequeue() : 0).Wait;
        }

        static readonly int[] None = new int[0];
        static readonly int[] Two = { 5, 37 }, Three = { 9, 36, 50 }, One = { 29 }, Six = { 12, 61, 24, 8, 57, 39 };

        [Test]
        public void A74_returns_the_emulated_value_for_every_fixed_code()
        {
            var table = new Dictionary<int, int>
            {
                { 1002, 7 }, { 2001, 7 }, { 2002, 7 }, { 1004, 7 }, { 1005, 7 }, { 1008, 7 }, { 2004, 7 }, { 4005, 7 },
                { 1003, 37 }, { 2005, 37 }, { 4004, 37 }, { 2003, 11 }, { 4001, 11 }, { 4002, 12 }, { 4003, 10 }, { 2006, 2 }, { 2008, -3 },
            };
            foreach (KeyValuePair<int, int> kv in table)
                Assert.AreEqual(kv.Value, A74(kv.Key, Three, Six, 3, 8, 1, 12, 5, 9), "a74 của " + kv.Key);
        }

        [Test]
        public void A74_of_the_delay_skills_is_the_largest_delay_with_its_floor_minus_three()
        {
            Assert.AreEqual(15, A74(1000, Two, None, 8, 1), "1000: max(15, 18, 11) − 3");
            Assert.AreEqual(12, A74(1000, Two, None, 0, 0), "1000: sàn 15");
            Assert.AreEqual(15, A74(4000, Two, None, 8, 1));
            Assert.AreEqual(19, A74(4008, Three, None, 8, 1, 12), "4008 như 1000/4000 (giả lập: 22 − 3)");
            Assert.AreEqual(12, A74(4008, Three, None, 0, 0, 0));
            Assert.AreEqual(27, A74(1001, None, Six), "1001: 10 + 4(n − 1) − 3, n = 6");
            Assert.AreEqual(7, A74(1006, One, None, 3), "1006: max(10, 4 + 3) − 3");
            Assert.AreEqual(13, A74(1007, Two, None, 3, 6), "1007: max(10, 13, 16) − 3");
            Assert.AreEqual(10, A74(4006, One, None, 3), "4006: max(10, 13) − 3");
            Assert.AreEqual(7, A74(4006, One, None, 0));
            Assert.AreEqual(15, A74(4007, Two, None, 3, 8), "4007: M − 3, M = 18");
            Assert.AreEqual(7, A74(4007, Two, None, 0, 0));
            Assert.AreEqual(20, A74(2007, Three, None, 3, 8, 1), "2007: M − 3, M = 23 (bước 2i không tính)");
            Assert.AreEqual(12, A74(2007, Three, None, 0, 0, 0));
            Assert.AreEqual(47, A74(2000, None, Six), "2000: 5n + 12, n = 6 ô + đích");
        }

        [Test]
        public void Skill_wait_is_paced_from_steps_with_the_phoenix_floor()
        {
            Assert.AreEqual((0, -3, 1, 2, 2, 7, 17), (StepPacer.Ticks(0), StepPacer.Ticks(-3), StepPacer.Ticks(1), StepPacer.Ticks(2), StepPacer.Ticks(3),
                StepPacer.Ticks(10), StepPacer.Ticks(25)));
            Assert.AreEqual(18, SkillScript.CastWait(1008, 7), "1008: max(7, 16) + 10 = 26 → 18");
            Assert.AreEqual(12, SkillScript.CastWait(1002, 7), "7 + 10 = 17 → 12");
            Assert.AreEqual(7, SkillScript.CastWait(2008, -3), "max(−3, 0) + 10 = 10 → 7");
            Assert.AreEqual(32, SkillScript.CastWait(1003, 37), "37 + 10 = 47 → 32");
            Assert.AreEqual(17, SkillScript.CastWait(1000, 15));
        }

        [Test]
        public void Fighter_text_lives_twenty_steps_rises_and_keeps_its_spawn_anchor()
        {
            Assert.AreEqual((274, 359), FighterText.Anchor(232, 339, 84), "sqeb.a(ZZ): (G.d_ + G.m/2, G.l + 20)");
            Assert.AreEqual((274, 359), FighterText.Anchor(232, 339, 85), "nửa chia nguyên");
            var t = new FighterText();
            Assert.IsTrue(t.Set(BattleFighterSpec.Fx.Miss, 274, 359, false));
            for (int i = 1; i <= BattleFighterSpec.Fx.TextTicks; i++)
            {
                t.Step();
                Assert.IsTrue(t.Showing, "bước " + i);
                Assert.AreEqual(359 - i, t.DrawY);
                Assert.AreEqual(274, t.X);
            }
            t.Step();
            Assert.IsFalse(t.Showing);
        }

        [Test]
        public void Miss_and_block_text_wait_for_the_old_text_but_revive_replaces_it()
        {
            var t = new FighterText();
            t.Set(BattleFighterSpec.Fx.Miss, 274, 359, false);
            t.Step();
            Assert.IsFalse(t.Set(BattleFighterSpec.Fx.Block, 300, 300, false), "!p.b() mới ghi");
            Assert.AreEqual((BattleFighterSpec.Fx.Miss, 274, 1), (t.Key, t.X, t.Age));
            Assert.IsTrue(t.Set(BattleFighterSpec.Fx.Revive, 280, 360, true), "sqa.a(String) không xét p.b()");
            Assert.AreEqual((BattleFighterSpec.Fx.Revive, 280, 360, 0), (t.Key, t.X, t.Y, t.Age));
        }

        [Test]
        public void Damage_number_follows_the_live_fighter()
        {
            Assert.AreEqual((342, 200), BattleNumbers.Anchor(300, 200, 84, 0), "sqeu.a4: f.d_() + f.m()/2, f.l() − e");
            Assert.AreEqual((342, 197), BattleNumbers.Anchor(300, 200, 84, 3));
            Assert.AreEqual((352, 197), BattleNumbers.Anchor(310, 200, 85, 3), "người dời thì số dời theo, nửa chia nguyên");
        }

        [Test]
        public void Vs_portrait_centres_with_integer_halves()
        {
            Assert.AreEqual(4 + 0 + 4, VsDialogModel.PortraitX(4, 57), "o.a + (58 − 57)/2 + 4");
            Assert.AreEqual(4 + 1 + 4, VsDialogModel.PortraitX(4, 56));
            Assert.AreEqual(4 - 13 + 4, VsDialogModel.PortraitX(4, 85), "(58 − 85)/2 cắt về 0");
            Assert.AreEqual(4 + 5, VsDialogModel.PortraitY(81), "o.b + (92 − 81)/2");
            Assert.AreEqual(4 + 5 + 3, VsDialogModel.PortraitY(81, MobSpec.Label.SpriteDrop), "quái +3 trong sqkf.b");
        }

        [Test]
        public void Sheet_anchor_halves_are_integer()
        {
            var a = new FxAction { Width = 170, Height = 62, Anchor = FxAction.HCenter | FxAction.VCenter };
            Assert.AreEqual((265f - 42, 100f - 15), SheetView.Origin(a, a.Anchor, 265, 100, 2), "85 >> 1 = 42, 31 >> 1 = 15");
            var b = new FxAction { Width = 170, Height = 62, Anchor = FxAction.Right | FxAction.Bottom };
            Assert.AreEqual((265f - 85, 100f - 31), SheetView.Origin(b, b.Anchor, 265, 100, 2));
        }
    }
}
