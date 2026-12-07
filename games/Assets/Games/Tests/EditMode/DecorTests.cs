using System.IO;
using Games.Core.Art;
using Games.Core.Battle.Presentation;
using Games.Core.Map;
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
        public void Wing_fx_holds_8_ticks_per_step_folded_and_2_ticks_when_slashing()
        {
            foreach (int meta in new[] { 130099, 130199, 130299, 130399, 130499 })
            {
                FxSheet s = Wing(meta);
                Assert.AreEqual(3, s.Actions.Length);
                Assert.AreEqual(8, s.Action(1).Hold);
                Assert.AreEqual(2, s.Action(2).Hold);
                Assert.AreEqual(2, s.Action(0).Steps[0].Length, "dang hai cánh: hai mảnh");
                CollectionAssert.AreEqual(new short[] { 0, 1, 1, 0 }, s.Action(2).Ticks);
                Assert.AreEqual(SpriteSpec.CanvasWidth, s.Action(0).Width);
            }
        }

        [Test]
        public void Every_wing_flaps_through_3_eased_in_betweens_at_2_ticks_a_step_so_one_flap_stays_16_ticks()
        {
            // Khác game gốc có chủ ý (chủ game 07/12): game gốc 2 bước 0, 1 giữ 8 tick; bản làm lại thêm 3 dáng giữa (design/wing-art/flap_mid.py)
            foreach (int meta in new[] { 130099, 130199, 130299, 130399, 130499 })
            {
                FxAction open = Wing(meta).Action(0);
                Assert.AreEqual(5, open.Steps.Length, $"{meta}: mở, khép, 3 dáng giữa");
                Assert.AreEqual(2, open.Hold, $"{meta}");
                CollectionAssert.AreEqual(new short[] { 0, 2, 3, 4, 1, 4, 3, 2 }, open.Ticks, $"{meta}");
                Assert.AreEqual(16, open.Hold * open.Length, $"{meta}: một vòng vẫn 0,64 s");
                for (int k = 2; k < 5; k++) Assert.AreEqual(2, open.Steps[k].Length, $"{meta}: dáng giữa cũng hai mảnh");
            }
        }

        [Test]
        public void Counter_advances_one_entry_after_hold_ticks_and_loops()
        {
            FxAction folded = Wing(130099).Action(1);
            var c = new FxCounter();
            c.Set(folded);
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

        static UI.CharacterRig WingedRig(UnityEngine.GameObject host)
        {
            var rig = new UI.CharacterRig((UnityEngine.RectTransform)host.transform, UI.CharacterSheets.Load(), 1);
            rig.Show(new CharacterLook { Face = 60100, Hair = 50000, Wing = 130000 }, null, null);
            return rig;
        }

        [Test]
        public void Battle_wing_action_follows_the_battle_state_and_is_never_hidden()
        {
            CollectionAssert.AreEqual(new[] { 0, 2, 1, 0, 0, 1, 0, 0, 0, 1 }, WingSpec.ActionByBattleState, "sqeb.b 0xb499a4: b_(0), rồi n = 1 → b_(2), n = 2, 5, 9 → b_(1)");
            var host = new UnityEngine.GameObject("Host", typeof(UnityEngine.RectTransform));
            try
            {
                UI.CharacterRig rig = WingedRig(host);
                rig.BattleState(BattleFighterSpec.Idle);
                int[] motions = { 0, 1, 2, 7, 8, 9, 6, 9, 7, 2 };
                for (int state = 0; state < 10; state++)
                {
                    rig.BattleState(state);
                    rig.Pose(motions[state], 0);
                    Assert.AreEqual(WingSpec.BattleAction(state), rig.WingAction, "trạng thái " + state);
                    Assert.GreaterOrEqual(rig.WingStep, 0, "sqll.c6 gắn sqew cho cả 6 sqci và sqnm: trạng thái " + state);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void Battle_wing_keeps_its_step_across_body_frames_and_restarts_only_on_a_state_change()
        {
            var host = new UnityEngine.GameObject("Host", typeof(UnityEngine.RectTransform));
            try
            {
                UI.CharacterRig rig = WingedRig(host);
                rig.BattleState(BattleFighterSpec.Idle);
                for (int i = 0; i < 2; i++) rig.DecorStep();
                Assert.AreEqual(1, rig.WingEntry, "dang cánh giữ 2 tick rồi sang ô 1 (vỗ mượt, flap_mid.py)");
                for (int step = 0; step < 4; step++) rig.Pose(BattleFighterSpec.Player.SwingMotion, step);
                Assert.AreEqual(1, rig.WingEntry, "đổi khung thân không đặt lại cánh (#20)");
                rig.BattleState(BattleFighterSpec.Hurt);
                Assert.AreEqual(1, rig.WingEntry, "0 → 0: b_(0) cùng động tác, giữ o (sqfa.b_ 0xc307d0)");
                rig.BattleState(BattleFighterSpec.Swing);
                Assert.AreEqual((2, 0), (rig.WingAction, rig.WingEntry));
                rig.DecorStep();
                rig.DecorStep();
                Assert.AreEqual(1, rig.WingEntry);
                rig.BattleState(BattleFighterSpec.Swing);
                Assert.AreEqual(0, rig.WingEntry, "2 → 2 vẫn chạy lại vì b_(0) chen giữa");
                Assert.IsTrue(WingSpec.Restarts(2, 2));
                Assert.IsTrue(WingSpec.Restarts(1, 0));
                Assert.IsFalse(WingSpec.Restarts(0, 0));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void Map_wing_keeps_its_step_through_stand_jump_stand_and_does_not_tick_in_the_air()
        {
            var host = new UnityEngine.GameObject("Host", typeof(UnityEngine.RectTransform));
            try
            {
                GameClock.Freeze(100);
                UI.CharacterRig rig = WingedRig(host);
                rig.Play(MotionSpec.StandMotion, MotionSpec.Stand);
                rig.Decor.Tick(GameClock.UnscaledTimeAsDouble);
                GameClock.Freeze(100 + 3 * PhysicsSpec.Tick);   // dang cánh giữ 2 tick một ô
                rig.Decor.Tick(GameClock.UnscaledTimeAsDouble);
                Assert.AreEqual(1, rig.WingEntry);
                rig.Play(MotionSpec.JumpMotion, MotionSpec.JumpUp, false);
                Assert.AreEqual(-1, rig.WingStep, "nhảy: không có cánh");
                GameClock.Freeze(100 + 30 * PhysicsSpec.Tick);
                rig.Decor.Tick(GameClock.UnscaledTimeAsDouble);
                rig.Play(MotionSpec.StandMotion, MotionSpec.Stand);
                Assert.AreEqual((0, 1), (rig.WingAction, rig.WingEntry), "đứng → nhảy → đứng: giữ bước, không tick lúc ẩn (#14)");
                rig.Play(MotionSpec.RunMotion, MotionSpec.RunSteps);
                Assert.AreEqual((1, 0), (rig.WingAction, rig.WingEntry));
                GameClock.Freeze(100 + 40 * PhysicsSpec.Tick);
                rig.Decor.Tick(GameClock.UnscaledTimeAsDouble);
                Assert.AreEqual(1, rig.WingEntry);
                rig.Play(MotionSpec.RunMotion, MotionSpec.RunSteps);
                Assert.AreEqual(1, rig.WingEntry, "cùng động tác thân: không đặt lại");
                rig.Play(MotionSpec.JumpMotion, MotionSpec.JumpUp, false);
                rig.Play(MotionSpec.RunMotion, MotionSpec.RunSteps);
                Assert.AreEqual((1, 0), (rig.WingAction, rig.WingEntry), "chạy → nhảy → chạy: sqlp.f gọi b_(0) khi nhảy");
            }
            finally
            {
                GameClock.Unfreeze();
                UnityEngine.Object.DestroyImmediate(host);
            }
        }
    }
}
