using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    public class GameTickerTests
    {
        static MapLayout Field()
        {
            const int rows = 8, cols = 10;
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[6 * cols + c] = 27;
            for (int c = 5; c < cols; c++) types[3 * cols + c] = 27;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
        }

        static IEnumerable<float> Frames(int seed, int count)
        {
            var rng = new System.Random(seed);
            for (int i = 0; i < count; i++) yield return (float)(0.004 + rng.NextDouble() * 0.09);
        }

        [Test]
        public void Runs_phases_in_fixed_order_whatever_the_registration_order()
        {
            var t = new GameTicker();
            var seen = new List<string>();
            t.Add(TickPhase.Fx, () => seen.Add("fx"));
            t.Add(TickPhase.Mobs, () => seen.Add("mobs"));
            t.Add(TickPhase.Hero, () => seen.Add("hero"));
            t.Add(TickPhase.Input, () => seen.Add("input"));
            t.Advance(0.016f, 1f);
            CollectionAssert.AreEqual(new[] { "input", "hero", "mobs", "fx" }, seen);
        }

        [Test]
        public void Listener_added_in_an_earlier_phase_runs_this_frame_and_a_removed_one_does_not()
        {
            var t = new GameTicker();
            int fx = 0, mobs = 0;
            Action late = () => fx++;
            Action gone = () => mobs++;
            t.Add(TickPhase.Mobs, gone);
            t.Add(TickPhase.Hero, () => { t.Add(TickPhase.Fx, late); t.Remove(TickPhase.Mobs, gone); });
            t.Advance(0.016f, 1f);
            Assert.AreEqual((1, 0), (fx, mobs));
            t.Add(TickPhase.Fx, late);
            Assert.AreEqual(1, t.Count(TickPhase.Fx), "không thêm trùng");
        }

        [Test]
        public void Steps_tick_and_alpha_match_native_sqes()
        {
            float[] dt = { 0.016f, 0.016f, 0.016f, 0.03f, 0.1f, 0.3f, 0.001f, 0.025f, 0f, -0.1f, 1.0f };
            int[] steps = { 0, 0, 1, 0, 2, 2, 0, 1, 0, 0, 2 };
            float[] alpha = { 0.4f, 0.8f, 0.2f, 0.95f, 0.45f, 0.7f, 0.725f, 0.35f, 0.35f, 0.35f, 0.6f };
            var t = new GameTicker();
            int stepped = 0;
            t.Add(TickPhase.Step, () => stepped++);
            float now = 0;
            long total = 0;
            for (int i = 0; i < dt.Length; i++)
            {
                now += dt[i];
                t.Advance(dt[i], now);
                total += steps[i];
                Assert.AreEqual(steps[i], t.Steps, "sqes.a(F)I 0xbdbbe0, frame " + i);
                Assert.AreEqual(total, t.Tick, "sqla.render: n lần l()");
                Assert.AreEqual(alpha[i], t.Alpha, 1e-4f, "sqes.a()F 0xbdcccc → sqla.b (captures/evidence-integ-merge/emu/sqes_alpha.out)");
            }
            Assert.AreEqual(total, stepped);
        }

        [Test]
        public void The_main_clock_takes_no_steps_while_frozen()
        {
            try
            {
                GameClock.Freeze(42.5);
                Assert.AreEqual(0f, GameTicker.FrameSeconds(0.1f));
                Assert.AreEqual(GameTicker.TickAt(42.5f), GameTicker.LogicTick);
            }
            finally { GameClock.Unfreeze(); }
            Assert.AreEqual(0.1f, GameTicker.FrameSeconds(0.1f));
        }

        [Test]
        public void Step_phase_stepping_matches_the_body_own_frame_update()
        {
            var old = new PlatformBody(Field(), 30, 6 * 48);
            var now = new PlatformBody(Field(), 30, 6 * 48);
            var t = new GameTicker();
            var rng = new System.Random(3);
            int dir = 0;
            bool jump = false;
            t.Add(TickPhase.Input, () =>
            {
                dir = rng.Next(3) - 1;
                jump = rng.Next(10) == 0;
                now.Hold(dir, 0, jump, jump);
            });
            t.Add(TickPhase.Step, now.Step);
            var replay = new System.Random(3);
            float clock = 0;
            foreach (float dt in Frames(11, 3000))
            {
                clock += dt;
                t.Advance(dt, clock);
                int d = replay.Next(3) - 1;
                bool j = replay.Next(10) == 0;
                old.Update(dt, d, 0, j, j);
                Assert.AreEqual((old.X, old.Y, old.State, old.StateTicks), (now.X, now.Y, now.State, now.StateTicks));
            }
        }

        [Test]
        public void Freeze_pins_absolute_time_and_unfreeze_restores_it()
        {
            try
            {
                GameClock.Freeze(42.5, 1796018400000);
                Assert.IsTrue(GameClock.Frozen);
                Assert.AreEqual(42.5f, GameClock.Time);
                Assert.AreEqual(42.5f, GameClock.UnscaledTime);
                Assert.AreEqual(42.5, GameClock.UnscaledTimeAsDouble);
                Assert.AreEqual(1796018400000, GameClock.UtcNowMs);
                Assert.AreEqual(1f / 60, GameClock.FpsDeltaTime, 1e-6);
            }
            finally { GameClock.Unfreeze(); }
            Assert.IsFalse(GameClock.Frozen);
            Assert.AreEqual(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), GameClock.UtcNowMs, 5000);
        }

        static string MapsDir() =>
            Environment.GetEnvironmentVariable("CLLT_MAPS_DIR") is string d && d.Length > 0 ? d : System.IO.Path.GetFullPath("../game-server/data/maps");

        static MapLayout Map(string code)
        {
            string f = System.IO.Path.Combine(MapsDir(), code + ".bin");
            if (!System.IO.File.Exists(f)) Assert.Ignore("Không thấy " + f + " (đặt CLLT_MAPS_DIR)");
            return MapLayout.ReadFile(System.IO.File.ReadAllBytes(f));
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
        public void Frame_ticks_cap_at_two_and_keep_the_remainder_like_sqes()
        {
            var t = new FrameTicks();
            Assert.AreEqual(2, t.Advance(1f), "khựng 1 s: chỉ 2 tick");
            Assert.AreEqual(0.01f, t.Pending, 1e-5f, "min(1, 0.25) − 0.08 = 0.17, fmodf 0.04 = 0.01");
            Assert.AreEqual(0, t.Advance(0.02f));
            Assert.AreEqual(1, t.Advance(0.02f));
            Assert.AreEqual(0, t.Advance(-1f));
            var u = new FrameTicks();
            int total = 0;
            for (int i = 0; i < 60; i++) total += u.Advance(1 / 60f);
            Assert.AreEqual(25, total, 1, "60 khung/s: 25 tick mỗi giây");
        }
    }
}
