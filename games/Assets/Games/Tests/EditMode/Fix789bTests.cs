using System;
using System.Linq;
using Games.Core.Art;
using Games.Core.Battle;
using Games.Core.Specs;
using Games.Core.World;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;
using S = Games.Core.Specs.BattleResultSpec;

namespace Games.Tests
{
    public class Fix789bTests
    {
        static string MapsDir() =>
            Environment.GetEnvironmentVariable("CLLT_MAPS_DIR") is string d && d.Length > 0 ? d : System.IO.Path.GetFullPath("../game-server/data/maps");

        static MapLayout Map(string code)
        {
            string f = System.IO.Path.Combine(MapsDir(), code + ".bin");
            if (!System.IO.File.Exists(f)) Assert.Ignore("Không thấy " + f + " (đặt CLLT_MAPS_DIR)");
            return MapLayout.ReadFile(System.IO.File.ReadAllBytes(f));
        }

        [Test]
        public void Spinner_keeps_the_remainder_and_ignores_non_positive_frames()
        {
            var s = new WaitSpinner();
            s.Advance(0.05f);
            Assert.AreEqual(1, s.Index, "sqdf.a 0xa42300: acc −= p, dư 0,01");
            s.Advance(0.03f);
            Assert.AreEqual(2, s.Index, "0,01 + 0,03 = 0,04");
            s.Advance(0);
            s.Advance(-0.5f);
            s.Advance(0.039f);
            Assert.AreEqual(2, s.Index, "dt ≤ 0 bỏ qua");
            s.Advance(0.081f);
            Assert.AreEqual(3, s.Index, "còn ≥ p sau khi trừ thì về 0, chỉ một bước");
            s.Advance(0.039f);
            Assert.AreEqual(3, s.Index);
        }

        [Test]
        public void Spinner_pieces_land_on_the_native_sqbt_draw_rects()
        {
            Assume.That(Bu.Art != null && Bu.Art.Fx(WaitSpinnerSpec.Sheet) != null);
            FxSheet sheet = Bu.Art.Fx(WaitSpinnerSpec.Sheet);
            FxAction act = sheet.Action(WaitSpinnerSpec.Action);
            string[] native =
            {
                "(5,25,10,10) (3,15,10,10) (5,3,16,15) (9,-6,28,27)",
                "(3,15,10,10) (8,6,10,10) (15,0,16,15) (18,-3,28,27)",
                "(8,6,10,10) (18,3,10,10) (24,3,16,15) (23,6,28,27)",
                "(18,3,10,10) (27,6,10,10) (29,12,16,15) (21,16,28,27)",
                "(27,6,10,10) (32,15,10,10) (27,22,16,15) (14,23,28,27)",
                "(32,15,10,10) (30,25,10,10) (20,29,16,15) (3,23,28,27)",
                "(30,25,10,10) (23,32,10,10) (9,29,16,15) (-4,16,28,27)",
                "(23,32,10,10) (12,32,10,10) (2,22,16,15) (-6,6,28,27)",
                "(12,32,10,10) (5,25,10,10) (0,12,16,15) (-1,-3,28,27)",
            };
            var sp = new WaitSpinner();
            for (int d = 0; d < WaitSpinnerSpec.Slots; d++)
            {
                string row = string.Join(" ", Enumerable.Range(0, sp.Count).Select(i =>
                {
                    (int dx, int dy, int step) = sp.Piece(i);
                    (int ox, int oy) = act.Origin(22 + dx, 22 + dy, MapEntitySpec.Npc.SheetDivisor);
                    FxPiece p = act.Steps[step][0];
                    FxFrame f = sheet.Frames[p.Frame];
                    return $"({ox + p.Dx / 2},{oy + p.Dy / 2},{f.Width / 2},{f.Height / 2})";
                }));
                Assert.AreEqual(native[d], row, "a13full.out (sqbt.draw 0x374f92c), d = " + d);
                sp.Advance(WaitSpinnerSpec.Period);
            }
        }

        [Test]
        public void Result_dialog_steps_its_model_once_per_shared_clock_step()
        {
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                var view = new ResultDialogView(host.transform, new BattleReward { Now = new ResultStats { Hp = 1, HpMax = 2, PointsMax = 4 } }, 1068, 500, true);
                float[] dt = { 0.016f, 0.016f, 0.016f, 0.04f, 0.08f, 0.12f, 0.2f, 0.3f, 1.0f, 0f, -0.01f, 0.039f };
                float now = 0;
                int total = 0;
                foreach (float d in dt)
                {
                    now += d;
                    GameTicker.Main.Advance(d, now);
                    total += GameTicker.Main.Steps;
                    Assert.LessOrEqual(GameTicker.Main.Steps, 2, "sqes.a: tối đa 2 bước mỗi khung");
                    Assert.AreEqual(total, view.Model.N, "sqdn.h mỗi bước của sqla.l");
                }
                Assert.Greater(total, 0);
                view.Close();
                GameTicker.Main.Advance(0.08f, now + 0.08f);
                Assert.AreEqual(total, view.Model.N, "đóng hộp thì thôi bước");
            }
            finally
            {
                Object.DestroyImmediate(host);
                MapAttack.ResetFrame();
            }
        }

        [Test]
        public void Per_mille_is_full_when_the_span_is_empty()
        {
            Assert.AreEqual(1000, ResultBars.PerMille(150, 200, 100), "sqh.a(JJJ) 0x1cbe114: span < 1 → 1000");
            Assert.AreEqual(1000, ResultBars.PerMille(0, 0, -1));
            Assert.AreEqual(500, ResultBars.PerMille(150, 100, 199));
            Assert.AreEqual(0, ResultBars.PerMille(99, 100, 100));
            Assert.AreEqual(1000, ResultBars.PerMille(101, 100, 100));
        }

        [TestCase(40, 1000, 8)]
        [TestCase(999, 1000, 201)]
        [TestCase(1000, 1000, 202)]
        [TestCase(2500, 1000, 101)]
        [TestCase(20000000, 30000000, -8)]
        [TestCase(-5, 7, -144)]
        [TestCase(404, 1, 0)]
        [TestCase(2000000000, 2100000000, 0)]
        public void Points_bar_wraps_in_32_bits_then_folds_past_the_trough(int ab, int max, int w)
        {
            Assert.AreEqual(w, ResultBars.Wrap(ResultBars.Width32(ab, max)), "bars-native.out (sqdn.b 0xa8ea10, 0xa8ed34, 0xa8f310)");
            var m = new ResultDialogModel(new BattleReward { Now = new ResultStats { PointsMax = max } }, ResultLayout.At(1068, 500), S.LevelSparkLine);
            m.PointsValue = ab;
            Assert.AreEqual(w, m.PointsWidth);
        }

        [Test]
        public void Bars_scale_by_the_trough_texture_width()
        {
            var m = new ResultDialogModel(new BattleReward { Now = new ResultStats { Hp = 1, HpMax = 2, PointsMax = 4 } }, ResultLayout.At(1068, 500), S.LevelSparkLine);
            m.PointsValue = 3;
            Assert.AreEqual((101, 151), (m.HpWidth, m.PointsWidth));
            m.Trough = 100;
            Assert.AreEqual((50, 75), (m.HpWidth, m.PointsWidth), "M.getWidth() (sqk.M = trough, vẽ ở (443,149))");
        }

        [Test]
        public void Rule_segments_are_delta_long_and_points_draw_nothing()
        {
            Assert.AreEqual((17f, 0f, 100f, 0.5f), ResultRule.Rect(new[] { 0, 117, 0, 17, 0 }, 0.5f), "GL_LINES dài |Δ|");
            Assert.AreEqual((117f, -4f, 0.5f, 4f), ResultRule.Rect(new[] { 0, 117, 0, 117, -4 }, 0.5f));
            Assert.AreEqual(0f, ResultRule.Rect(new[] { 0, 8, 0, 8, 0 }, 0.5f).w, "đoạn dài 0 không có điểm");
        }

        [Test]
        public void Level_sparkle_uses_the_sqbi_line_height()
        {
            var layout = ResultLayout.At(1068, 500);
            Assert.AreEqual(11, S.LevelSparkLine, "sqey.c = new sqbi() (MyGame2D.e7 0x259d4bc), sqdh.h = 11 (b14.out)");
            Assert.AreEqual((layout.X + 42, layout.Y + 18), layout.LevelSpark(S.LevelSparkLine));
        }

        [Test]
        public void Npc_select_hit_covers_cx_minus_17_to_cx_plus_18_inclusive()
        {
            Assert.AreEqual((1013, 447, 36, 39), NpcPlacement.SelectHit(1030, 485), "kv_c.out: x 1013..1048, y 447..485");
            for (int x = 1000; x < 1060; x++)
                Assert.AreEqual(x >= 1013 && x <= 1048, NpcPlacement.SelectHits(1030, 485, x, 470), "x " + x);
            for (int y = 430; y < 500; y++)
                Assert.AreEqual(y >= 447 && y <= 485, NpcPlacement.SelectHits(1030, 485, 1030, y), "y " + y);
        }

        static string Trace(string code, int x, int y, int dir, int ticks)
        {
            var d = new GroundDrop(new GroundDropRecord { Uid = "u", ItemId = 1, Seconds = 100000, X = x, Y = y }, 0, dir);
            var l = Map(code);
            return string.Join(" ", Enumerable.Range(0, ticks).Select(_ => { d.Tick(l, 0); return $"{d.A},{d.B},{d.Phase},{d.Dir}"; }));
        }

        [Test]
        public void Chest_starting_inside_a_ground_row_snaps_up_on_the_first_down_tick()
        {
            Assert.AreEqual("629,224,1,1 629,221,1,1 629,219,1,1 629,218,2,1 629,213,0,1 629,213,0,1", Trace("M12", 629, 255, 1, 6), "a4-edge.out / drop-native.out");
            Assert.AreEqual("4907,613,1,1 4907,610,1,1 4907,608,1,1 4907,607,2,1 4907,597,0,1", Trace("M1", 4907, 644, 1, 5));
        }

        [Test]
        public void Chest_is_clamped_into_the_map_and_snaps_off_walls()
        {
            StringAssert.StartsWith("4272,69,1,0 4272,66,1,0 4272,64,1,0 4272,63,2,0", Trace("M12", 4300, 100, 1, 4), "sqhg.b 0xdba67c: cột 90 ngoài bản đồ → (90 − 1)·48, f = 0");
            StringAssert.StartsWith("4282,69,1,-1", Trace("M12", 4300, 100, -1, 1), "kẹp A ≤ 90·48 − 38");
            StringAssert.StartsWith("0,", Trace("M12", -30, 100, -1, 1));
        }

        [Test]
        public void Chest_has_no_floor_at_the_map_bottom()
        {
            MapLayout l = Map("M1");
            var d = new GroundDrop(new GroundDropRecord { Uid = "u", ItemId = 1, Seconds = 100000, X = 621, Y = 1174 }, 0, 1);
            for (int t = 0; t < 100; t++) d.Tick(l, 0);
            Assert.AreEqual(1511, d.B, "bot.py: tick 100 B = 1511, vẫn rơi");
            Assert.AreEqual(DropSpec.PhaseDown, d.Phase);
        }

        [Test]
        public void Winged_hero_keeps_falling_and_jumping()
        {
            MapLayout l = Map("M7");
            (float fx, float fy) = MapSpawn.Feet(100, 5);
            var wing = PlatformBody.Spawn(l, fx, fy, MoveState.Fall);
            var plain = PlatformBody.Spawn(l, fx, fy, MoveState.Fall);
            wing.Flying = true;
            for (int t = 0; t < 14; t++)
            {
                wing.Step(0, false);
                plain.Step(0, false);
                Assert.AreEqual((plain.State, plain.Y), (wing.State, wing.Y), "wingfall-native.out: cờ cánh không đổi trạng thái 5, 6 (tick " + t + ")");
            }
        }

        [Test]
        public void Map_anchor_puts_the_frame_71_above_the_feet_and_shifts_on_ladders()
        {
            Assert.AreEqual(new Vector2(89, 142), MapViewSpec.Anchor.Left, "fix789c hero_y.out: sqjl.a cộng sqjp.a(7) = 10 vì x() = 10, khung ở chân − 71");
            Assert.AreEqual(new Vector2(97, 142), MapViewSpec.Anchor.Right);
            var go = new GameObject("root", typeof(RectTransform));
            try
            {
                var rig = new CharacterRig((RectTransform)go.transform, null, 1);
                MapView.AnchorRig(rig, (int)MoveState.Stand);
                rig.FacingRight = false;
                Assert.AreEqual((-2.5f, 71f), (rig.FrameCenterX, rig.FrameTopAbove));
                rig.FacingRight = true;
                Assert.AreEqual((6.5f, 71f), (rig.FrameCenterX, rig.FrameTopAbove));
                foreach (MoveState s in new[] { MoveState.Ladder, MoveState.LeaveLadder, MoveState.GrabLadder })
                {
                    MapView.AnchorRig(rig, (int)s);
                    rig.FacingRight = false;
                    Assert.AreEqual(0.5f, rig.FrameCenterX, "sqlp.u() am = −2 ở trạng thái 2/3/8 (am.out)");
                    rig.FacingRight = true;
                    Assert.AreEqual(0.5f, rig.FrameCenterX);
                    Assert.AreEqual(71f, rig.FrameTopAbove);
                }
                Assert.AreEqual(rig.FrameTopAbove, ChatBubbleView.AnchorAbove(rig));
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void Battle_bag_focus_crops_12_of_28_like_the_skill_tab()
        {
            Assert.AreEqual((12f, 28f), (BattleUiSpec.Bag.FocusSrc, BattleUiSpec.Bag.FocusImage), "sqco.draw → sqbv.a(…, 48, …): 24 × 24 px của tệp 56 px (bv48.out)");
        }

        [Test]
        public void Shared_clock_matches_sqes_and_steps_the_body_in_lockstep()
        {
            var c = new FrameTicks();
            float[] dt = { 0.016f, 0.016f, 0.016f, 0.03f, 0.1f, 0.25f, 0.5f, 0.017f, 0f, 0.079f };
            CollectionAssert.AreEqual(new[] { 0, 0, 1, 0, 2, 2, 2, 1, 0, 2 }, dt.Select(c.Advance).ToArray(), "sqes.out (0xbdbbe0)");
            Assert.AreEqual(0.014000058f / PhysicsSpec.Tick, c.Alpha, 1e-5f);
            MapLayout l = Map("M7");
            var body = new PlatformBody(l, 300, 100);
            var t = new GameTicker();
            int frames = 0;
            body.Hold(1, 0, false, false);
            t.Add(TickPhase.Step, body.Step);
            t.Add(TickPhase.Hero, () => frames++);
            float now = 0;
            foreach (float d in new[] { 0.1f, 0.5f, 0.016f, 0.016f, 0.016f })
            {
                now += d;
                t.Advance(d, now);
            }
            Assert.AreEqual((5, t.Tick), (frames, body.Steps), "mỗi bước của đồng hồ chung là một bước nhân vật");
            Assert.AreEqual(5L, t.Tick, "0,1 → 2, 0,5 → 2, rồi 1");
        }

        [Test]
        public void Session_reset_stops_map_auto_and_clears_the_potion_flag()
        {
            int released = -1;
            MapAutoFarm.TargetMob = 7;
            MapAutoFarm.Q = "x";
            MapAutoFarm.Phase = BattleFlowSpec.AutoStop.Idle + 1;
            MapAutoFarm.HoldingKey = true;
            MapAutoFarm.KeyUp = k => released = k;
            AutoPlay.Settings.PotionTaken = true;
            try
            {
                MapAutoFarm.Reset(1234);
                Assert.AreEqual((BattleFlowSpec.AutoStop.NoTarget, (string)null, BattleFlowSpec.AutoStop.Idle, 1234L), (MapAutoFarm.TargetMob, MapAutoFarm.Q, MapAutoFarm.Phase, MapAutoFarm.I), "sqb.reset 0x19bd0a8 → sqb.j()");
                Assert.IsFalse(AutoPlay.Settings.PotionTaken, "→ sqa.a(): j = 0 (sb_reset.out)");
                Assert.AreEqual(BattleFlowSpec.AutoStop.HeldKey, released);
                Assert.IsFalse(MapAutoFarm.HoldingKey);
            }
            finally
            {
                MapAutoFarm.KeyUp = null;
                MapAutoFarm.HoldingKey = false;
                MapAutoFarm.Stop(0);
            }
        }

        [Test]
        public void Session_end_resets_map_auto_and_closes_the_result_dialog()
        {
            var host = new GameObject("Host", typeof(RectTransform));
            try
            {
                ResultDialogView.Open(host.transform, new BattleReward { Now = new ResultStats { Hp = 1, HpMax = 2, PointsMax = 4 } });
                MapAutoFarm.TargetMob = 7;
                AutoPlay.Settings.PotionTaken = true;
                GameApp.EndSession(4321);
                Assert.AreEqual((BattleFlowSpec.AutoStop.NoTarget, 4321L), (MapAutoFarm.TargetMob, MapAutoFarm.I), "com.f.sqa.v() 0x24c25c4 → sqb.reset()");
                Assert.IsFalse(AutoPlay.Settings.PotionTaken);
                Assert.IsNull(ResultDialogView.Shown, "hộp của nhân vật trước không còn");
                Assert.IsNull(host.transform.Find("Result Dialog"));
            }
            finally
            {
                ResultDialogView.CloseShown();
                Object.DestroyImmediate(host);
                MapAutoFarm.Stop(0);
            }
        }
    }
}
