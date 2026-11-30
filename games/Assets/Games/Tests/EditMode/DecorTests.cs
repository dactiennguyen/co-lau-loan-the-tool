using System.IO;
using Games.Core.Art;
using Games.Core.Specs;
using NUnit.Framework;

namespace Games.Tests
{
    public class DecorTests
    {
        static string Asset(string path) => Path.Combine(UnityEngine.Application.dataPath, "GameAssets", path);

        static FxSheet Wing(int meta) => FxSheet.Read(File.ReadAllBytes(Asset($"pets-wings/{meta}.fx.bytes")));

        [Test]
        public void Wing_meta_is_item_graphic_plus_99_and_aura_types_pick_parts_9110_to_9112()
        {
            Assert.AreEqual(130099, new CharacterLook { Wing = 130000 }.WingMeta);
            Assert.AreEqual(0, new CharacterLook().WingMeta, "sqew.f(0) = null");
            CollectionAssert.AreEqual(new[] { 9110 }, new CharacterLook { Aura = 1 }.AuraMetas());
            CollectionAssert.AreEqual(new[] { 9112, 9111 }, new CharacterLook { Aura = 4 }.AuraMetas(), "sql(4): g = f(3) rồi f = f(2), vẽ g trước");
            Assert.IsEmpty(new CharacterLook { Aura = 0 }.AuraMetas());
        }

        [Test]
        public void Wing_shows_only_for_stand_run_slash_with_the_action_of_that_motion()
        {
            Assert.AreEqual(0, WingSpec.Action(MotionSpec.StandMotion));
            Assert.AreEqual(1, WingSpec.Action(MotionSpec.RunMotion));
            Assert.AreEqual(2, WingSpec.Action(MotionSpec.SlashMotion));
            Assert.AreEqual(WingSpec.Hidden, WingSpec.Action(MotionSpec.JumpMotion));
            Assert.AreEqual(WingSpec.Hidden, WingSpec.Action(MotionSpec.FallMotion));
            Assert.AreEqual(WingSpec.Hidden, WingSpec.Action(MotionSpec.LadderMotion));
        }

        [Test]
        public void Wing_fx_holds_8_ticks_per_step_open_and_folded_and_2_ticks_when_slashing()
        {
            foreach (int meta in new[] { 130099, 130199 })
            {
                FxSheet s = Wing(meta);
                Assert.AreEqual(3, s.Actions.Length);
                Assert.AreEqual(8, s.Action(0).Hold);
                Assert.AreEqual(8, s.Action(1).Hold);
                Assert.AreEqual(2, s.Action(2).Hold);
                Assert.AreEqual(2, s.Action(0).Steps[0].Length, "dang hai cánh: hai mảnh");
                CollectionAssert.AreEqual(new short[] { 0, 1, 1, 0 }, s.Action(2).Ticks);
                Assert.AreEqual(SpriteSpec.CanvasWidth, s.Action(0).Width);
            }
        }

        [Test]
        public void Counter_advances_one_entry_after_hold_ticks_and_loops()
        {
            FxAction open = Wing(130099).Action(0);
            var c = new FxCounter();
            c.Set(open);
            for (int i = 0; i < 7; i++) c.Tick();
            Assert.AreEqual(0, c.Entry);
            c.Tick();
            Assert.AreEqual(1, c.Entry, "sqfa.a_: b đếm tới a = 8 thì o + 1");
            for (int i = 0; i < 8; i++) c.Tick();
            Assert.AreEqual(0, c.Entry, "lặp");
            c.Set(Wing(130099).Action(2));
            c.Restart();
            int[] seen = new int[6];
            for (int i = 0; i < 6; i++) { seen[i] = c.Step; c.Tick(); }
            CollectionAssert.AreEqual(new[] { 0, 0, 1, 1, 1, 1 }, seen);
        }

        [Test]
        public void Aura_sits_13_or_3_scaled_units_right_of_the_frame_and_a_third_down()
        {
            Assert.AreEqual(19, DecorLayout.Scaled(13));
            Assert.AreEqual(4, DecorLayout.Scaled(3));
            Assert.AreEqual((38, 54), DecorLayout.AuraOffset(false, 2));
            Assert.AreEqual((8, 54), DecorLayout.AuraOffset(true, 2));
        }

        [Test]
        public void Rig_draws_the_wing_behind_the_body_and_the_aura_last_and_hides_the_wing_in_the_air()
        {
            var host = new UnityEngine.GameObject("Host", typeof(UnityEngine.RectTransform));
            try
            {
                var rig = new UI.CharacterRig((UnityEngine.RectTransform)host.transform, UI.CharacterSheets.Load(), 1);
                rig.Show(new CharacterLook { Face = 60100, Hair = 50000, Wing = 130000, Aura = 4 }, null, null);
                UnityEngine.Transform canvas = rig.Root.Find("Canvas");
                UnityEngine.Transform wing = canvas.Find("Wing");
                Assert.IsNotNull(wing, "có cánh");
                Assert.AreEqual(0, wing.GetSiblingIndex(), "cánh vẽ trước thân (sqci.a_ 0x951314: w.a_ rồi sqci.b)");
                Assert.IsTrue(wing.gameObject.activeSelf);
                UnityEngine.Transform aura = canvas.Find("Aura");
                Assert.AreEqual(canvas.childCount - 1, aura.GetSiblingIndex(), "hào quang vẽ sau mọi lớp");
                Assert.AreEqual(2, aura.childCount);
                rig.Play(MotionSpec.JumpMotion, MotionSpec.JumpUp, false);
                Assert.IsFalse(wing.gameObject.activeSelf, "V/h/g không gắn sqew");
                rig.Play(MotionSpec.RunMotion, MotionSpec.RunSteps);
                Assert.IsTrue(wing.gameObject.activeSelf);
                rig.FacingRight = true;
                Assert.AreEqual(-1, aura.localScale.x, "hào quang không lật theo nhân vật");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void Aura_fx_9110_loops_15_steps_two_ticks_each()
        {
            FxSheet s = FxSheet.Read(File.ReadAllBytes(Asset("vfx/battle/9110.fx.bytes")));
            Assert.AreEqual(9101, s.Sheet);
            Assert.AreEqual(2, s.Actions[0].Hold);
            Assert.AreEqual(15, s.Actions[0].Length);
            Assert.IsTrue(s.Actions[0].Loop);
        }
    }
}
