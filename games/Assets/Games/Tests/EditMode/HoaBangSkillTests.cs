using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Art;
using Games.Core.Battle.Presentation;
using Games.Core.Common;
using Games.Core.Match3;
using Games.Core.Skills;
using Games.UI;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class HoaBangSkillTests
    {
        GameObject _host;

        [SetUp]
        public void Open()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            _host = new GameObject("Host", typeof(RectTransform));
        }

        [TearDown]
        public void Close() => UnityEngine.Object.DestroyImmediate(_host);

        static SkillStage Stage()
        {
            var s = new SkillStage { BoardX = 342, BoardY = 93, Zoom = 48 / 42f, ScreenWidth = 1068 };
            s.Boxes[0] = new SkillBox(232, 339, 84, 81);
            s.Boxes[1] = new SkillBox(743, 349, 117, 71);
            return s;
        }

        static int Cell(int row, int col) => row * 8 + col;

        static readonly int[] None = new int[0];

        static SkillPlan Plan(int code, int side, IReadOnlyList<int> targets, IReadOnlyList<int> cells, params int[] rolls)
        {
            var queue = new Queue<int>(rolls);
            return SkillScript.Plan(code, side, Stage(), targets, cells, n => queue.Count > 0 ? queue.Dequeue() : 0);
        }

        static (int, int, int, int, int) Args(SkillSpawn s) => (s.X1, s.Y1, s.X2, s.Y2, s.Delay);

        SkillEffect Effect(SkillSpawn s, Func<float, float, int, IBurst> burst = null) => new SkillEffect(_host.transform, s, 1068, burst);

        sealed class FakeBurst : IBurst
        {
            public Action OnRemove;
            public bool Drawing => false;
            public void MoveTo(float x, float y) { }
            public void Remove() => OnRemove?.Invoke();
        }

        sealed class Rolls : System.Random
        {
            readonly Queue<int> _raw = new Queue<int>(), _wait = new Queue<int>();

            public Rolls Wave(params int[] perSlot)
            {
                for (int i = 0; i < perSlot.Length; i += 3)
                {
                    _raw.Enqueue(perSlot[i]);
                    _raw.Enqueue(perSlot[i + 1]);
                    _wait.Enqueue(perSlot[i + 2]);
                }
                return this;
            }

            public override int Next(int minValue, int maxValue) => _raw.Dequeue();

            public override int Next(int maxValue) => _wait.Dequeue();
        }

        static readonly int[] EmuWave = { 7, -13, 2, 21, -4, 5, 3, 18, 1, -9, 6, 4, 12, -27, 0, 8, 33, 3 };

        static int Shown(IBurst b)
        {
            var e = (EffectsLayer.Burst)b;
            return e.Delay > 0 || e.Age >= e.Length ? -1 : e.Age;
        }

        (SkillEffect, EffectsLayer) Palm(int code, int side, Rolls rolls)
        {
            var effects = new EffectsLayer(_host.transform, new System.Random(1));
            int sheet = code == 4005 ? 9203 : 9201;
            SkillEffect e = Effect(Plan(code, side, None, None).Spawns.Single(), (x, y, d) => effects.Explode(sheet, x, y, d));
            e.Rng = rolls;
            return (e, effects);
        }

        static List<int> Run(SkillEffect e, int ticks)
        {
            var shown = new List<int>();
            for (int t = 1; t <= ticks; t++)
            {
                e.Step();
                shown.Add(e.Running ? e.ShownStep : -2);
            }
            return shown;
        }

        static int[] Hidden(int n) => Enumerable.Repeat(-1, n).ToArray();

        [Test]
        public void Fireball_1000_ice_arrow_4000_and_meteor_4008_aim_at_the_centre_of_the_2x2_block()
        {
            SkillPlan p = Plan(1000, 0, new[] { Cell(0, 5), Cell(5, 4) }, None, 8, 1);
            Assert.AreEqual((621, 204, 801, 384, 10), Args(p.Spawns[0]), "a75 0x14788f0");
            Assert.AreEqual((450, -39, 630, 141, 18), Args(p.Spawns[1]), "a75(X(c) + ½, Y(h) + ½) 0x147e12c, sqmx.b 0x13e939c");
            Assert.AreEqual((402, 201, 582, 381, 11), Args(p.Spawns[2]), "0x147e2f8");
            Assert.AreEqual((810, -39, 630, 141, 18), Args(Plan(1000, 1, new[] { Cell(0, 5) }, None, 8).Spawns[1]), "bên 1: x1 = x + 180");
            p = Plan(4000, 0, new[] { Cell(2, 5), Cell(1, 5) }, None, 8, 1);
            Assert.AreEqual((450, 57, 630, 237, 18), Args(p.Spawns[1]));
            Assert.AreEqual((450, 9, 630, 189, 11), Args(p.Spawns[2]));
            p = Plan(4008, 0, new[] { Cell(1, 1), Cell(4, 5), Cell(6, 2) }, None, 8, 1, 12);
            Assert.AreEqual((258, 9, 438, 189, 18), Args(p.Spawns[1]));
            Assert.AreEqual((450, 153, 630, 333, 11), Args(p.Spawns[2]));
            Assert.AreEqual((306, 249, 486, 429, 22), Args(p.Spawns[3]));
        }

        [Test]
        public void Fire_rings_1001_sit_on_the_cell_centres()
        {
            int[] j = { Cell(1, 4), Cell(5, 7), Cell(3, 0), Cell(1, 0), Cell(7, 1), Cell(4, 7) };
            SkillPlan p = Plan(1001, 0, None, j);
            CollectionAssert.AreEqual(new[] { (558, 165, 558, 165, 10), (702, 357, 702, 357, 14), (366, 261, 366, 261, 18), (366, 165, 366, 165, 22),
                (414, 453, 414, 453, 26), (702, 309, 702, 309, 30) }, p.Spawns.Select(Args).ToArray(), "a75(X(c), Y(h)) 0x14704fc");
        }

        [Test]
        public void Columns_1006_and_4006_stand_on_the_centre_of_the_3x3_block()
        {
            SkillPlan p = Plan(1006, 0, new[] { Cell(3, 5) }, None, 3);
            Assert.AreEqual((621, 240, 801, 420, 10), Args(p.Spawns[0]), "0x14799c0");
            Assert.AreEqual((474, 129, 654, 309, 7), Args(p.Spawns[1]), "a75(X(c + 1), Y(h + 1)) 0x1481968");
            Assert.AreEqual((454, 240, 274, 420, 10), Args(Plan(1006, 1, None, None).Spawns[0]));
            p = Plan(4006, 0, new[] { Cell(3, 2) }, None, 3);
            Assert.AreEqual((801, 204, 801, 384, 0), Args(p.Spawns[0]), "0x147945c");
            Assert.AreEqual((510, 129, 510, 309, 13), Args(p.Spawns[1]), "0x14803ec");
        }

        [Test]
        public void Lava_1007_ice_swords_4007_and_phoenix_1008_use_cell_centres_and_board_factor_ends()
        {
            SkillPlan p = Plan(1007, 0, new[] { Cell(1, 2), Cell(4, 4) }, None, 3, 8);
            Assert.AreEqual((801, 420, 801, 420, 10), Args(p.Spawns[0]), "0x1479b6c");
            Assert.AreEqual((534, 333, 534, 333, 13), Args(p.Spawns[1]), "a75(X(c + 1) + ½, Y(h + 3) + ½) 0x1482ca8");
            Assert.AreEqual((630, 477, 630, 477, 18), Args(p.Spawns[2]));
            p = Plan(4007, 0, new[] { Cell(0, 1), Cell(3, 4) }, None, 3, 8);
            Assert.AreEqual((462, 237, 462, 30, 13), Args(p.Spawns[0]), "a75(X(c + 1), Y(h + 2) + ½, y2 = a79(0, y, o)) 0x146eed8");
            Assert.AreEqual((606, 381, 606, 48, 18), Args(p.Spawns[1]));
            SkillHit hit = p.Hits.Single();
            Assert.AreEqual((1, 18, 12), (hit.Side, hit.Count, hit.Ticks), "sqmx.c(t, 18, 12) 0x14732f0");
            foreach (int side in new[] { 0, 1 })
                Assert.AreEqual((582, 477, 582, 60, 10), Args(Plan(1008, side, new[] { Cell(2, 3), Cell(5, 1) }, None).Spawns.Single()),
                    "a75(X(c + 1) + ½, Y(7) + ½, y2 = a79(0, y, o) = 60) 0x147cc58");
        }

        [Test]
        public void Column_1006_burst_uses_the_action_own_anchor_36_without_mirroring()
        {
            FxSheet sheet = BattleArt.Load().Fx(1006 * BattleSkillSpec.Stride + BattleSkillSpec.SheetSuffix);
            Assert.AreEqual(36, sheet.Action(1).Anchor, "sqdv.d của động tác 1 (sqc.a(sql, III) 0x6dd388)");
            SkillEffect e = Effect(Plan(1006, 0, None, None).Spawns[0]);
            List<int> shown = Run(e, 28);
            CollectionAssert.AreEqual(new[] { 0, 1, 1, 2, 2, 3, 3, 3, -2 }, shown.Skip(19).ToArray(), "bin_1006m.json T20–T27, tắt T28");
            e = Effect(Plan(1006, 0, None, None).Spawns[0]);
            for (int t = 1; t <= 20; t++) e.Step();
            e.Present();
            RectTransform view = _host.transform.GetChild(_host.transform.childCount - 1).Find("Sheet").GetComponent<RectTransform>();
            float h = sheet.Action(1).Height / (float)SkillFxSpec.SheetDivisor;
            Assert.AreEqual(new Vector2(0, h) * HudStageSpec.Scale, view.anchoredPosition, "sqnv.a_ 0x16c2578: (801, 420) trái + đáy");
            Assert.Greater(view.localScale.x, 0, "h = 0, không lật");
        }

        [Test]
        public void Lava_1007_and_ice_swords_4007_change_action_the_tick_after_the_wait_ends()
        {
            List<int> lava = Run(Effect(Plan(1007, 0, None, None).Spawns[0]), 22);
            CollectionAssert.AreEqual(Hidden(10), lava.Take(10).ToArray(), "sqnw.b_ 0x16c6b80: T10 chỉ f−−");
            CollectionAssert.AreEqual(new[] { 3, 1, 1, 0, 0, 2, 2, 2, 4, 4, 4, -2 }, lava.Skip(10).ToArray(), "bin_1007m.json T11–T21, tắt T22");
            List<int> cell = Run(Effect(Plan(1007, 0, new[] { Cell(1, 2) }, None, 3).Spawns[1]), 25);
            CollectionAssert.AreEqual(Hidden(13), cell.Take(13).ToArray());
            CollectionAssert.AreEqual(new[] { 3, 1, 1, 0, 0, 2, 2, 2, 4, 4, 4, -2 }, cell.Skip(13).ToArray(), "bin_1007c.json T14–T24, tắt T25");
            List<int> ice = Run(Effect(Plan(4007, 0, new[] { Cell(0, 1) }, None, 3).Spawns[0]), 26);
            CollectionAssert.AreEqual(Hidden(13), ice.Take(13).ToArray());
            CollectionAssert.AreEqual(new[] { 0, 1, 1, 1, 2, 2, 3, 3, 3, 4, 4, 4, -2 }, ice.Skip(13).ToArray(), "bin_4007c.json T14–T25, tắt T26");
        }

        [Test]
        public void Heal_4001_and_ice_blade_4003_start_from_entry_0()
        {
            CollectionAssert.AreEqual(new[] { 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, -2 }, Run(Effect(Plan(4001, 0, None, None).Spawns.Single()), 13),
                "sqof.a 0x170ec1c: o = −1; bin_4001.json T1–T12, tắt T13");
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 1, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 5, -2 }, Run(Effect(Plan(4003, 0, None, None).Spawns.Single()), 17),
                "sqoh.a 0x1712ec0: o = −1; bin_4003_0.json T1–T16, tắt T17");
        }

        [Test]
        public void Poison_4002_flies_from_entry_0_and_bursts_from_entry_1()
        {
            SkillSpawn s = Plan(4002, 0, None, None).Spawns.Single();
            Assert.AreEqual((274, 385, 801, 385), (s.X1, s.Y1, s.X2, s.Y2));
            SkillEffect e = Effect(s);
            var actions = new List<int>();
            var steps = new List<int>();
            for (int t = 1; t <= 14; t++)
            {
                e.Step();
                actions.Add(e.Running ? e.ShownAction : -2);
                steps.Add(e.Running ? e.ShownStep : -2);
            }
            CollectionAssert.AreEqual(new[] { 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1, 1, 1, -2 }, actions, "sqog.b_ 0x17113f4: tới nơi T7");
            CollectionAssert.AreEqual(new[] { 0, 0, 1, 1, 2, 2, 0, 1, 1, 2, 2, 3, 3, -2 }, steps, "sqog.a 0x1710280 o = −1; b_(1) rồi o++; bin_4002_0.json");
        }

        [Test]
        public void Palm_1005_second_stream_three_ticks_after_arrival_and_its_wave_replaces_the_first()
        {
            foreach ((int side, int arrive) in new[] { (0, 15), (1, 14) })
            {
                int tick = 0;
                var placed = new List<int>();
                var removed = new List<int>();
                SkillEffect e = Effect(Plan(1005, side, None, None).Spawns.Single(), (x, y, d) =>
                {
                    placed.Add(tick);
                    return new FakeBurst { OnRemove = () => removed.Add(tick) };
                });
                var actions = new List<int>();
                for (tick = 1; tick <= arrive + 6; tick++)
                {
                    e.Step();
                    actions.Add(e.Running ? e.ShownAction : -2);
                }
                CollectionAssert.AreEqual(Enumerable.Repeat(arrive, 6).Concat(Enumerable.Repeat(arrive + 4, 6)).ToArray(), placed,
                    "sqnu.b_ 0x16bbd64: đợt 1 lúc tới nơi, đợt 2 bốn tick sau (bin_1005_" + side + ".json)");
                CollectionAssert.AreEqual(Enumerable.Repeat(arrive + 4, 6).ToArray(), removed, "e[i].a(x, y, c) đặt lại 6 sqke cũ 0x16bda0c; vụ giả không đang vẽ");
                Assert.AreEqual(1, actions[arrive + 2], "luồng 2 ở T(tới + 3)");
                Assert.IsTrue(actions.Skip(arrive - 1).Take(3).All(a => a != 1), "T(tới)…T(tới + 2) không có luồng");
                Assert.AreEqual(-2, actions[arrive + 3]);
            }
        }

        [Test]
        public void Burst_with_a_wait_shows_entry_1_when_the_wait_ends_and_draws_8_times()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var effects = new EffectsLayer(_host.transform, new System.Random(1));
            effects.Explode(9201, 500, 300, 0);
            effects.Explode(9201, 500, 300, 3);
            effects.Explode(9202, 500, 300, 25);
            var rows = new List<(int delay, int age)[]> { effects.BurstStates.ToArray() };
            for (int t = 1; t <= 34; t++)
            {
                effects.Step();
                rows.Add(effects.BurstStates.ToArray());
            }
            CollectionAssert.AreEqual(Enumerable.Range(0, 9).ToArray(), Enumerable.Range(0, 9).Select(t => rows[t].First().age).ToArray(), "c = 0: o = 0 lúc đặt, T1–T8 ô 1…8 (ke.py)");
            Assert.AreEqual(2, rows[9].Length, "c = 0 hết ở T9");
            CollectionAssert.AreEqual(new[] { (2, 0), (1, 0), (0, 1), (0, 2) }, Enumerable.Range(1, 4).Select(t => rows[t][1]).ToArray(), "c = 3: T3 ô 1 (sqke.b_ 0x104634c → b_(1), sqfa.a_ 0xc31af4 o++)");
            Assert.AreEqual((0, 8), rows[10].First(b => b.delay == 0 && b.age > 0));
            Assert.AreEqual(1, rows[11].Length, "c = 3: 8 lần T3–T10, hết T11");
            Assert.AreEqual((0, 1), rows[25].Single(), "c = 25: T25 ô 1");
            Assert.AreEqual((0, 8), rows[32].Single());
            Assert.AreEqual(0, rows[33].Length, "hết T33");
        }

        [Test]
        public void Sword_bursts_of_2005_show_entry_1_at_the_end_of_the_wait_and_draw_8_times()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var rng = new System.Random(5);
            var effects = new EffectsLayer(_host.transform, rng);
            Transform bursts = UiKit.Node(_host.transform, "Bursts");
            new SwordEffect(_host.transform, bursts, new SkillSword { Side = 0, Burst = 1, X = 801, Y = 384, SlashX = 274, SlashY = 420 }, effects, rng);
            int[] waits = effects.BurstStates.Select(b => b.delay).ToArray();
            Assert.AreEqual(6, waits.Length);
            Assert.IsTrue(waits.All(d => d >= 25 && d <= 30), "25 + rand(6) (sqef 0xb8c740)");
            for (int t = 1; t <= 40; t++)
            {
                effects.Step();
                int[] ages = effects.BurstStates.Where(b => b.delay == 0).Select(b => b.age).OrderBy(a => a).ToArray();
                int[] expected = waits.Where(d => t >= d && t <= d + 7).Select(d => t - d + 1).OrderBy(a => a).ToArray();
                CollectionAssert.AreEqual(expected, ages, "T" + t + ": sqke hết chờ → ô [1], 8 lần (checklist 10 mục 2005-4)");
            }
        }

        [Test]
        public void Palm_wave_2_keeps_a_slot_that_is_still_drawing_and_restarts_the_others()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            int[][] side0 =
            {
                new[] { -1, -1, -1, -1, 1, 2, -1, -1, 1, 2, 3, 4, 5, 6, 7, 8, -1, -1, -1, -1 },
                new[] { -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, 1, 2, 3, 4, 5, 6, 7, 8, -1 },
                new[] { -1, -1, -1, 1, 2, 3, -1, 1, 2, 3, 4, 5, 6, 7, 8, -1, -1, -1, -1, -1 },
                new[] { -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, 1, 2, 3, 4, 5, 6, 7, 8, -1, -1 },
                new[] { -1, -1, 0, 1, 2, 3, 4, 5, 6, 7, 8, -1, -1, -1, -1, -1, -1, -1, -1, -1 },
                new[] { -1, -1, -1, -1, -1, 1, -1, -1, -1, 1, 2, 3, 4, 5, 6, 7, 8, -1, -1, -1 },
            };
            int[][] side1 =
            {
                new[] { -1, -1, -1, 1, 2, -1, -1, 1, 2, 3, 4, 5, 6, 7, 8, -1, -1, -1, -1, -1 },
                new[] { -1, -1, -1, -1, -1, -1, -1, -1, -1, -1, 1, 2, 3, 4, 5, 6, 7, 8, -1, -1 },
                new[] { -1, -1, 1, 2, 3, -1, 1, 2, 3, 4, 5, 6, 7, 8, -1, -1, -1, -1, -1, -1 },
                new[] { -1, -1, -1, -1, -1, -1, -1, -1, -1, 1, 2, 3, 4, 5, 6, 7, 8, -1, -1, -1 },
                new[] { -1, 0, 1, 2, 3, 4, 5, 6, 7, 8, -1, -1, -1, -1, -1, -1, -1, -1, -1, -1 },
                new[] { -1, -1, -1, -1, 1, -1, -1, -1, 1, 2, 3, 4, 5, 6, 7, 8, -1, -1, -1, -1 },
            };
            foreach ((int code, int side, int[][] want) in new[] { (1005, 0, side0), (1005, 1, side1), (4005, 0, side0) })
            {
                (SkillEffect e, EffectsLayer effects) = Palm(code, side, new Rolls().Wave(EmuWave).Wave(EmuWave));
                var got = Enumerable.Range(0, 6).Select(_ => new List<int>()).ToArray();
                for (int t = 1; t <= 32; t++)
                {
                    effects.Step();
                    e.Step();
                    if (t < 13) continue;
                    for (int k = 0; k < 6; k++) got[k].Add(k < e.Placed.Count ? Shown(e.Placed[k]) : -1);
                }
                for (int k = 0; k < 6; k++)
                    CollectionAssert.AreEqual(want[k], got[k], code + " bên " + side + " ô " + k + " T13–T32: claude/run_1005.out (sqke.a 0x10459a4 → sqfa.b_(1) 0xc307d0 giữ o)");
            }
        }

        [Test]
        public void Palm_wave_2_moves_a_drawing_burst_to_the_new_spot_and_keeps_its_counter()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            int[] wave2 = (int[])EmuWave.Clone();
            wave2[12] = 14;
            wave2[13] = -21;
            wave2[15] = 9;
            wave2[16] = 31;
            wave2[17] = 0;
            int[] wave1 = (int[])EmuWave.Clone();
            (SkillEffect e, EffectsLayer effects) = Palm(1005, 0, new Rolls().Wave(wave1).Wave(wave2));
            var four = new List<(int, float, float)>();
            var five = new List<(int, float, float)>();
            IBurst firstFour = null, firstFive = null;
            for (int t = 1; t <= 27; t++)
            {
                effects.Step();
                e.Step();
                if (t == 15)
                {
                    firstFour = e.Placed[4];
                    firstFive = e.Placed[5];
                }
                if (t < 18) continue;
                var b4 = (EffectsLayer.Burst)e.Placed[4];
                var b5 = (EffectsLayer.Burst)e.Placed[5];
                four.Add((Shown(b4), b4.X, b4.Y));
                five.Add((Shown(b5), b5.X, b5.Y));
            }
            Assert.AreSame(firstFour, e.Placed[4], "ô 4: chờ 0 cả hai đợt, cùng một sqke");
            Assert.AreSame(firstFive, e.Placed[5], "ô 5: chờ 3 rồi 0, cùng một sqke");
            CollectionAssert.AreEqual(new[] { 3, 4, 5, 6, 7, 8, -1, -1, -1, -1 }, four.Select(f => f.Item1).ToArray(), "ke_reuse.out c1 = 0, c2 = 0: T19–T23 ô 4…8, tắt T24");
            Assert.AreEqual((793f, 352f), (four[0].Item2, four[0].Item3), "T18 chỗ đợt 1");
            Assert.AreEqual((795f, 358f), (four[1].Item2, four[1].Item3), "T19 dời sang chỗ đợt 2 (801 − 10 + 14 % 5, 379 + 30 − 50 + (−21) % 10)");
            CollectionAssert.AreEqual(new[] { 1, 2, 3, 4, 5, 6, 7, 8, -1, -1 }, five.Select(f => f.Item1).ToArray(), "ke_reuse.out c1 = 3, c2 = 0: T18 ô 1, T19 ô 2 … T25 ô 8, tắt T26");
            Assert.AreEqual((814f, 362f), (five[0].Item2, five[0].Item3), "T18 chỗ đợt 1 (run_1005.out)");
            Assert.AreEqual((815f, 360f), (five[1].Item2, five[1].Item3), "T19 dời sang chỗ đợt 2 (801 + 10 + 9 % 5, 379 + 30 − 50 + 31 % 10)");
        }

        [Test]
        public void Palm_wave_2_restarts_a_slot_that_is_still_waiting_or_gets_a_new_wait()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            int[] wave1 = (int[])EmuWave.Clone();
            wave1[17] = 5;
            int[] wave2 = (int[])EmuWave.Clone();
            wave2[17] = 0;
            wave2[14] = 2;
            (SkillEffect e, EffectsLayer effects) = Palm(1005, 0, new Rolls().Wave(wave1).Wave(wave2));
            var four = new List<int>();
            var five = new List<int>();
            IBurst firstFour = null, firstFive = null;
            for (int t = 1; t <= 29; t++)
            {
                effects.Step();
                e.Step();
                if (t == 15)
                {
                    firstFour = e.Placed[4];
                    firstFive = e.Placed[5];
                }
                if (t < 19) continue;
                four.Add(Shown(e.Placed[4]));
                five.Add(Shown(e.Placed[5]));
            }
            Assert.AreNotSame(firstFour, e.Placed[4]);
            Assert.AreNotSame(firstFive, e.Placed[5]);
            CollectionAssert.AreEqual(new[] { -1, -1, 1, 2, 3, 4, 5, 6, 7, 8, -1 }, four.ToArray(), "ke_reuse.out c1 = 0, c2 = 2: chờ lại, T21 ô 1 … T28 ô 8");
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, -1, -1 }, five.ToArray(), "ke_reuse.out c1 = 5, c2 = 0: vụ cũ còn chờ → ô 0 ở T19 … ô 8 ở T27");
        }

        [Test]
        public void A_burst_handle_draws_only_between_its_wait_and_its_last_frame()
        {
            UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
            var effects = new EffectsLayer(_host.transform, new System.Random(1));
            IBurst now = effects.Explode(9201, 500, 300, 0), later = effects.Explode(9201, 500, 300, 4);
            var states = new List<(bool, bool)>();
            for (int t = 1; t <= 13; t++)
            {
                effects.Step();
                states.Add((now.Drawing, later.Drawing));
            }
            CollectionAssert.AreEqual(Enumerable.Range(1, 13).Select(t => (t <= 8, t >= 4 && t <= 11)).ToArray(), states,
                "ke_reuse.out: c1 = 4 vẫn nối tiếp ở T19 (o 1), c1 = 5 thì không; hết thì đặt mới (gap 10)");
            later.Remove();
            Assert.AreEqual(0, effects.BurstStates.Count());
        }

        [Test]
        public void Every_skill_plays_its_second_sound_like_sqfp_d()
        {
            Assert.AreEqual("skill_slash_fire", SkillScript.SkillSound(1003), "sqfp.d 0xc7bfd8, a74 → sqnj.a(…, 0f) 0x16894ac");
            Assert.AreEqual("skill_slash_lightning", SkillScript.SkillSound(2005));
            Assert.AreEqual("skill_slash_ice", SkillScript.SkillSound(4004));
            foreach (int code in new[] { 1002, 2001, 2002 })
                Assert.IsNull(SkillScript.SkillSound(code), code + ": sqfp.d trả null (fix2/snd_decode.out)");
            int[] named = { 1000, 1001, 1004, 1005, 1006, 1007, 1008, 2000, 2003, 2004, 2006, 2007, 2008, 4000, 4001, 4002, 4003, 4005, 4006, 4007, 4008 };
            foreach (int code in named)
            {
                Assert.AreEqual("skill_" + code, SkillScript.SkillSound(code), code + ": sqfp.h[] 0xc7c3cc, append(I) 0xc7c9dc (fix2/snd_decode.out)");
                Assert.IsNotNull(BattleArt.Load().Sound("skill_" + code), "BattleArt skill_" + code);
            }
            foreach (int code in Enumerable.Range(1000, 9).Concat(Enumerable.Range(2000, 9)).Concat(Enumerable.Range(4000, 9)))
                Assert.AreEqual(Array.IndexOf(named, code) >= 0 || SkillScriptSpec.Sword.Codes.IndexOf(code) >= 0, SkillScript.SkillSound(code) != null, code.ToString());
            Assert.IsNull(SkillScript.SkillSound(3000));
            foreach (string key in SkillScriptSpec.Sword.Sounds) Assert.IsNotNull(BattleArt.Load().Sound(key), key);
        }
    }
}
