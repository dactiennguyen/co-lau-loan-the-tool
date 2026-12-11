using System.Collections.Generic;
using System.Linq;
using Games.Core.Art;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using Games.Core.Skills;
using Games.Dev;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;

namespace Games.Tests
{
    public class LoiSkillTests
    {
        GameObject _host;

        [SetUp]
        public void Open()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            _host = new GameObject("Host", typeof(RectTransform));
        }

        [TearDown]
        public void Close() => Object.DestroyImmediate(_host);

        static SkillStage Stage()
        {
            var s = new SkillStage { BoardX = 342, BoardY = 93, Zoom = 48 / 42f, ScreenWidth = 1068 };
            s.Boxes[0] = new SkillBox(232, 339, 84, 81);
            s.Boxes[1] = new SkillBox(743, 349, 117, 71);
            return s;
        }

        static int Cell(int row, int col) => row * 8 + col;

        static readonly int[] None = new int[0];

        static readonly int[] Broken = { Cell(7, 2), Cell(2, 7), Cell(3, 5), Cell(1, 7) };

        static SkillPlan Plan(int code, int side, IReadOnlyList<int> targets, IReadOnlyList<int> cells, params int[] rolls)
        {
            var queue = new Queue<int>(rolls);
            return SkillScript.Plan(code, side, Stage(), targets, cells, n => queue.Count > 0 ? queue.Dequeue() : 0);
        }

        static int Screen(int v, int pivot, float scale) => SkillStage.Round(pivot + (v - pivot) * scale);

        [Test]
        public void Board_cells_are_screen_centres_like_sqmx_b()
        {
            SkillStage s = Stage();
            Assert.AreEqual((462, 453), (s.CellX(2), s.CellY(7)), "sqmx.b(viên.A) 0x13e939c, A = mép bàn + 21 + 42·cột (sqbl.a_ 0x807a88)");
            Assert.AreEqual(24, s.Half, "sqmx.x() = m >> 1, m = u = 48 (sqmx.w 0x13e7b30)");
        }

        [Test]
        public void Chain_2000_points_are_cell_centres_pulled_in_by_the_board_factor()
        {
            SkillSpawn c = Plan(2000, 0, None, Broken).Spawns.Single();
            CollectionAssert.AreEqual(new[] { 504, 714, 630, 714, 801 }, c.Xs, "xs = a79(sqmx.b(A), Tx, o) 0x1484494");
            CollectionAssert.AreEqual(new[] { 444, 234, 276, 192, 384 }, c.Ys, "ys = a79(sqmx.c(B), Ty, o) 0x1484970");
            Assert.AreEqual(48 / 42f, c.Scale, 1e-6, "a76(o, Tx, Ty) 0x148c47c");
            CollectionAssert.AreEqual(new[] { 462, 702, 606, 702 }, c.Xs.Take(4).Select(x => Screen(x, 801, c.Scale)).ToArray(), "trên màn: tâm ô");
            CollectionAssert.AreEqual(new[] { 453, 213, 261, 165 }, c.Ys.Take(4).Select(y => Screen(y, 384, c.Scale)).ToArray());
        }

        [Test]
        public void Chain_sparks_show_frame_tick_minus_one()
        {
            var clock = new ChainClock(5, 40);
            var sparks = new List<int>();
            for (int k = 0; k < 4; k++)
            {
                clock.Step();
                sparks.Add(clock.SparkTick);
            }
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, sparks, "sqny o bắt đầu −1 (0x16d3c7c): T k vẽ ô [(k − 1) mod 4]");
            FxSheet sheet = BattleArt.Load().Fx(2000 * BattleSkillSpec.Stride + BattleSkillSpec.SheetSuffix);
            CollectionAssert.AreEqual(new[] { 0, 0, 1, 1, 0, 0 }, Enumerable.Range(1, 6).Select(k => sheet.Action(0).StepAt(k - 1)).ToArray());
        }

        [Test]
        public void Chain_2000_with_many_broken_cells_lasts_like_four_points()
        {
            int[] many = Enumerable.Range(0, 14).Select(i => Cell(i / 8, i % 8)).ToArray();
            SkillPlan p = Plan(2000, 0, None, many);
            SkillSpawn c = p.Spawns.Single();
            Assert.AreEqual(15, c.Xs.Length, "14 ô + đích");
            Assert.AreEqual(15 + 5 * 4, c.Delay, "chủ game 11/12: đời chuỗi tính tối đa 4 điểm (gốc 15 + 5·15 = 90)");
            Assert.AreEqual((1, 35, 9 + 5 * 4), (p.Hits[0].Side, p.Hits[0].Count, p.Hits[0].Ticks));
            Assert.AreEqual(35 - 3, p.Wait);
            Assert.AreEqual(15 + 5 * 3, Plan(2000, 0, None, new[] { Cell(0, 0), Cell(1, 1) }).Spawns.Single().Delay, "≤ 4 điểm: như gốc");
        }

        [Test]
        public void Chain_reveal_spreads_many_points_over_the_four_point_span()
        {
            Assert.AreEqual(5, SkillChain.RevealWait(4), "≤ 4 điểm: u = 5 như gốc");
            Assert.AreEqual(3, SkillChain.RevealWait(5), "18 bước / 4 tia = 4 bước một tia");
            Assert.AreEqual(0, SkillChain.RevealWait(15), "18 / 14 → mỗi bước một tia");

            var clock = new ChainClock(15, 35);
            int allShownAt = -1;
            for (int k = 1; k <= 35; k++)
            {
                clock.Step();
                if (allShownAt < 0 && clock.Shown == 15) allShownAt = k;
            }
            Assert.AreEqual(14, allShownAt);
            Assert.IsFalse(clock.Running);

            var five = new ChainClock(5, 35);
            var shown = new List<int>();
            for (int k = 0; k < 16; k++)
            {
                five.Step();
                shown.Add(five.Shown);
            }
            CollectionAssert.AreEqual(new[] { 1, 1, 1, 2, 2, 2, 2, 3 }, shown.Take(8).ToArray());
            Assert.AreEqual(5, shown[15]);
        }

        [Test]
        public void Vertical_chain_piece_anchors_on_the_unturned_size_then_moves_right_by_w_minus_h()
        {
            Assert.AreEqual((421f, 228f), LegacyImages.VisibleTopLeft(420, 228, 27, 13, 17, true),
                "sql.a47 0x25886d0: x += w, neo theo w, h chưa xoay, xoay −90; SpriteBatch.draw(434, D − 241, 0, 13, 27, 13, 1, 1, −90) → x 421…434");
            Assert.AreEqual((420f, 222f), LegacyImages.VisibleTopLeft(420, 228, 27, 13, 6, false), "mảnh ngang neo 6: top = y − (13 >> 1)");
            Assert.AreEqual((227f, 412f), LegacyImages.VisibleTopLeft(227, 412, 95, 11, 0, false), "vết chém phép 0 neo 0: không đổi (2005-6)");
        }

        [Test]
        public void Vertical_chain_piece_renders_at_x_421_to_434()
        {
            var images = new LegacyImages(_host.transform, "Bolt");
            images.Begin();
            images.Draw(SkillFxSpec.Chain.Straight, new Rect(0, 0, 27, 13), SkillFxSpec.Chain.TransRot90, 420, 228, SkillFxSpec.Chain.AnchorCenterTop);
            images.End();
            RectTransform rt = images.Root.GetChild(0).GetComponent<RectTransform>();
            Assert.AreEqual(new Vector2(421 + 13 / 2f, -(228 + 27 / 2f)) * HudStageSpec.Scale, rt.anchoredPosition, "tâm hộp thấy được (421…434, 228…255)");
            Assert.AreEqual(-90f, Mathf.DeltaAngle(0, rt.localEulerAngles.z), 0.01f);
        }

        [Test]
        public void Row_bolts_2006_run_through_the_row_centre_to_the_factor_scaled_end()
        {
            SkillSpawn row = Plan(2006, 0, new[] { Cell(1, 0) }, None, 100, 37, 120, 90).Spawns[1];
            Assert.AreEqual((274, 165, 719, 165), (row.X1, row.Y1, row.X2, row.Y2), "a75(0, 2006, 274, 165, 719, 165, 6) 0x148a7d8");
            Assert.AreEqual(782.6f, 274 + (719 - 274) * row.Scale, 0.1f, "trên màn tới 782,6");
            SkillSpawn left = Plan(2006, 1, new[] { Cell(4, 0) }, None).Spawns[1];
            Assert.AreEqual((738, 309, 294), (left.X1, left.Y1, left.X2), "bên 1 hàng 4: y 309, a79(230, 738, o) = 294");
        }

        [Test]
        public void Pillars_2007_stand_on_the_next_column_centre_with_their_foot_at_row_h_plus_1()
        {
            SkillPlan p = Plan(2007, 0, new[] { Cell(2, 2), Cell(5, 4) }, None, 3, 8);
            Assert.AreEqual((510, 237, 18), (p.Spawns[0].X1, p.Spawns[0].Y1, p.Spawns[0].Delay), "(sqmx.b(viên(h, c+1).A), sqmx.c(viên(h+1, c).B) − sqmx.x()) 0x1472b90");
            Assert.AreEqual((606, 381, 25), (p.Spawns[1].X1, p.Spawns[1].Y1, p.Spawns[1].Delay));
            Assert.AreEqual(SkillStage.Toward(0, 237, 48 / 42f), p.Spawns[0].Y2, "y2 = a79(0, y, o)");
            SkillSpawn body = p.Spawns[2];
            Assert.AreEqual((801, 410, 8), (body.X1, body.Y1, body.Delay), "M = max(10, 15 + rand) = 23 → trễ thân M − 15 (0x147bba0)");
            SkillHit hit = p.Hits.Single();
            Assert.AreEqual((1, 23, 17), (hit.Side, hit.Count, hit.Ticks), "sqmx.c(1, M, M − 6) 0x1483964");
        }

        [Test]
        public void Orbs_2008_start_on_the_cell_centres()
        {
            SkillSpawn orb = Plan(2008, 0, None, Broken).Spawns.Single();
            CollectionAssert.AreEqual(new[] { 462, 702, 606, 702 }, orb.Xs, "a79(sqmx.b(A), Tx, sT) 0x1488210");
            CollectionAssert.AreEqual(new[] { 453, 213, 261, 165 }, orb.Ys);
        }

        [Test]
        public void Shock_2004_shows_the_skull_only_when_the_s2c_20_value_plus_one_is_positive()
        {
            Assert.AreEqual(MoveResult.NoArg, new MoveResult().SkillArg);
            Assert.IsEmpty(SkillScript.Plan(2004, 0, Stage(), None, None, n => 0).Icons, "t = −1 → sqce.g = 0, không đầu lâu");
            SkillIcon skull = SkillScript.Plan(2004, 0, Stage(), None, None, n => 0, 0).Icons.Single();
            Assert.AreEqual((1, SkillScriptSpec.Icons.Debuff, false), (skull.Side, skull.Type, skull.Up), "sqnc.a46 0x1531148: sqce.e(t + 1); a74 0x148c638: a69(t, 1, 0, 0)");
            Assert.IsEmpty(SkillScript.Plan(2003, 0, Stage(), None, None, n => 0, 3).Icons, "chỉ nhánh 2004");
        }

        [Test]
        public void Offline_mock_casts_send_no_skull_value()
        {
            Assert.AreEqual(MoveResult.NoArg, OfflineBattleSpec.SkillArg);
        }

        static readonly int[] Reach0 = ShockBolt.Reach(316, 861);

        static List<(int, int, int, int)> Shock(int step, int a, int b, int reach, bool flip)
        {
            var into = new List<ShockPiece>();
            ShockBolt.Build(step, a, b, reach, flip, into);
            return into.Select(p => (p.Frame, p.X, p.Y, p.Clip)).ToList();
        }

        [Test]
        public void Shock_reach_table_is_zero_four_times_then_a_third_then_the_end()
        {
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 497, 861, 861, 861, 861, 861 }, Reach0, "sqoa.a 0x16dd908");
            Assert.AreEqual(743 + (214 - 743) / 3, ShockBolt.Reach(743, 214)[4]);
        }

        [Test]
        public void Shock_steps_0_and_1_draw_one_frame_anchored_by_its_own_size()
        {
            CollectionAssert.AreEqual(new[] { (0, 316, 385, 0) }, Shock(0, 316, 385, 0, false), "sqoa.a5 0x16e0f00: sqdx.b(sql, khung, A, B, h, 6, 0)");
            CollectionAssert.AreEqual(new[] { (1, 743, 390, 0) }, Shock(1, 743, 390, 0, true));
            FxSheet sheet = BattleArt.Load().Fx(2004 * BattleSkillSpec.Stride + BattleSkillSpec.SheetSuffix);
            Assert.AreEqual((316f, 357.5f, 66f, 55f), FxFrames.Box(sheet.Frames[0], 316, 385, 0, SkillFxSpec.AnchorLeftMiddle, SkillFxSpec.SheetDivisor), "sqdx.b12 0xb165b8: y 357,5…412,5");
            (float _, float top, float _, float h) = FxFrames.Box(sheet.Frames[1], 316, 385, 0, SkillFxSpec.AnchorLeftMiddle, SkillFxSpec.SheetDivisor);
            Assert.AreEqual((342.5f, 427.5f), (top, top + h));
            (float x, float _, float w, float _) = FxFrames.Box(sheet.Frames[3], 357, 393, 47, SkillFxSpec.AnchorRightMiddle, SkillFxSpec.SheetDivisor);
            Assert.AreEqual((310f, 47f), (x, w), "khúc cắt: neo theo bề rộng đã cắt");
        }

        [Test]
        public void Shock_bolt_side_0_matches_the_emulated_draw_list()
        {
            CollectionAssert.AreEqual(new[] { (4, 316, 385, 0), (3, 402, 388, 52), (3, 452, 388, 52), (3, 502, 388, 34), (2, 534, 387, 0) },
                Shock(2, 316, 385, Reach0[3], false), "T4 o = 3: H = 0 (sqoa.a8 0x16ea970)");
            CollectionAssert.AreEqual(new[] { (4, 316, 385, 0), (2, 402, 387, 0) }, Shock(2, 316, 385, Reach0[4], false), "T5: 1/3 đường");
            var t6 = new List<(int, int, int, int)> { (4, 316, 385, 0) };
            for (int x = 402; x <= 702; x += 50) t6.Add((3, x, 388, 52));
            t6.Add((3, 752, 388, 13));
            t6.Add((2, 763, 387, 0));
            CollectionAssert.AreEqual(t6, Shock(2, 316, 385, Reach0[5], false), "T6–T9: đuôi chạm x2 = 861");
        }

        [Test]
        public void Shock_bolt_side_1_matches_the_emulated_draw_list()
        {
            int[] reach = ShockBolt.Reach(743, 214);
            var t4 = new List<(int, int, int, int)> { (4, 743, 390, 0) };
            for (int x = 657; x >= 157; x -= 50) t4.Add((3, x, 393, 52));
            t4.Add((3, 107, 393, 11));
            t4.Add((2, 98, 392, 0));
            CollectionAssert.AreEqual(t4, Shock(2, 743, 390, reach[3], true), "T4: tia dài tới x = 0");
            CollectionAssert.AreEqual(new[] { (4, 743, 390, 0), (2, 657, 392, 0) }, Shock(2, 743, 390, reach[4], true));
            var t6 = new List<(int, int, int, int)> { (4, 743, 390, 0) };
            for (int x = 657; x >= 407; x -= 50) t6.Add((3, x, 393, 52));
            t6.Add((3, 357, 393, 47));
            t6.Add((2, 312, 392, 0));
            CollectionAssert.AreEqual(t6, Shock(2, 743, 390, reach[5], true));
        }

        SkillEffect Effect(SkillSpawn s) => new SkillEffect(_host.transform, s, 1068, null);

        static int Pieces(Transform root) =>
            root == null || !root.gameObject.activeInHierarchy ? 0 : root.GetComponentsInChildren<RawImage>().Count(r => r.enabled);

        [Test]
        public void Shock_effect_draws_frames_0_0_1_then_the_bolt_and_stops_at_T10()
        {
            SkillSpawn s = Plan(2004, 0, None, None).Spawns.Single();
            Assert.AreEqual((316, 385, 861, 390), (s.X1, s.Y1, s.X2, s.Y2));
            SkillEffect e = Effect(s);
            var steps = new List<int>();
            var counts = new List<int>();
            for (int t = 1; t <= 10; t++)
            {
                e.Step();
                e.Present();
                steps.Add(e.ShownStep);
                counts.Add(Pieces(_host.transform.Find("Skill 2004/Shock")));
            }
            CollectionAssert.AreEqual(new[] { 0, 0, 1, 2, 2, 2, 2, 2, 2, -1 }, steps, "o 0…8, F = 0 ở T10 (0x16dfa54)");
            CollectionAssert.AreEqual(new[] { 1, 1, 1, 5, 2, 10, 10, 10, 10, 0 }, counts);
            Assert.IsFalse(e.Running);
            Assert.IsFalse(_host.transform.Find("Skill 2004/Sheet").gameObject.activeSelf, "không vẽ bước của tấm");
        }

        List<int> Run(SkillEffect e, int ticks)
        {
            var shown = new List<int>();
            for (int t = 1; t <= ticks; t++)
            {
                e.Step();
                shown.Add(e.Running ? e.ShownStep : -2);
            }
            return shown;
        }

        [Test]
        public void Arrow_2003_burst_counts_the_action_change_tick()
        {
            SkillSpawn s = Plan(2003, 0, None, None).Spawns.Single();
            Assert.AreEqual((621, 204, 801, 384, 10), (s.X1, s.Y1, s.X2, s.Y2, s.Delay));
            List<int> shown = Run(Effect(s), 28);
            CollectionAssert.AreEqual(Enumerable.Repeat(-1, 9).ToArray(), shown.Take(9).ToArray(), "trễ 10: ẩn T1–T9");
            CollectionAssert.AreEqual(new[] { 0, 1, 1, 2, 2, 3, 3, 3, -2 }, shown.Skip(19).ToArray(), "sqfa.a_ 0xc31af4: b_ đổi động tác rồi o++ → T20 ô [1] … T27, tắt T28");
        }

        [Test]
        public void Pillar_2007_with_a_delay_draws_12_times_from_entry_1_and_without_one_13_times_from_entry_0()
        {
            SkillPlan p = Plan(2007, 0, new[] { Cell(2, 2) }, None, 3);
            List<int> late = Run(Effect(p.Spawns[0]), 30);
            FxSheet sheet = BattleArt.Load().Fx(2007 * BattleSkillSpec.Stride + BattleSkillSpec.SheetSuffix);
            int[] ticks = Enumerable.Range(1, 12).Select(k => sheet.Action(0).StepAt(k)).ToArray();
            Assert.IsTrue(late.Take(17).All(v => v < 0), "chờ tới T18");
            CollectionAssert.AreEqual(ticks, late.Skip(17).Take(12).ToArray(), "sqoc.b_ 0x16fdb20: T18 o = 1, 12 lần T18–T29");
            Assert.AreEqual(-2, late[29]);
            SkillSpawn body = Plan(2007, 0, None, None).Spawns.Single();
            Assert.AreEqual(-5, body.Delay);
            List<int> now = Run(Effect(body), 14);
            CollectionAssert.AreEqual(Enumerable.Range(0, 13).Select(k => sheet.Action(0).StepAt(k)).ToArray(), now.Take(13).ToArray(), "sqoc.a 0x16fb900: o = −1, 13 lần T1–T13");
            Assert.AreEqual(-2, now[13]);
        }

        [Test]
        public void Bolt_2006_counts_the_tick_it_starts_flying()
        {
            SkillSpawn first = Plan(2006, 0, new[] { Cell(1, 0) }, None, 100, 37, 120, 90).Spawns[0];
            SkillEffect e = Effect(first);
            for (int t = 1; t <= 5; t++) e.Step();
            Assert.AreEqual(SkillFxSpec.BoltWaitAction, e.ShownAction);
            e.Step();
            FxSheet sheet = BattleArt.Load().Fx(2006 * BattleSkillSpec.Stride + BattleSkillSpec.SheetSuffix);
            Assert.AreEqual((0, sheet.Action(0).StepAt(1)), (e.ShownAction, e.ShownStep), "sqob.b_ 0x16f5508: T6 o = 1");
        }

        [Test]
        public void Sword_slash_draws_nine_frames_T1_to_T9_and_bursts_wait_25_to_30_from_the_cast()
        {
            var rng = new System.Random(3);
            var effects = new EffectsLayer(_host.transform, rng);
            Transform bursts = UiKit.Node(_host.transform, "Bursts");
            var sword = new SwordEffect(_host.transform, bursts, new SkillSword { Side = 0, Burst = 0, X = 801, Y = 384, SlashX = 274, SlashY = 420 }, effects, rng);
            var heights = new List<float>();
            var lit = new List<int>();
            for (int t = 1; t <= 31; t++)
            {
                sword.Step();
                effects.Step();
                sword.Present();
                effects.Present();
                Image slash = _host.transform.GetComponentsInChildren<Image>().FirstOrDefault(i => i.transform.parent.name.StartsWith("Slash"));
                if (t <= 10) heights.Add(sword.Running && slash != null ? slash.rectTransform.sizeDelta.y / HudStageSpec.Scale : 0);
                lit.Add(bursts.Cast<Transform>().Count(c => c.gameObject.activeSelf));
            }
            CollectionAssert.AreEqual(new float[] { 11, 11, 19, 19, 43, 43, 34, 34, 34, 0 }, heights, "sqei o = −1 (0xb915d4): T1 ô [0] … T9 ô [8], tắt T10");
            Assert.AreEqual(0, lit[23], "sqke chờ 25 + rand(6) từ lúc dùng (sqef.a_ 0xb8ec8c): chưa nổ ở T24");
            Assert.AreEqual(6, lit[29], "đủ 6 vụ ở T30");
        }
    }
}
