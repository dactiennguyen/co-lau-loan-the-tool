using System;
using System.Collections.Generic;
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
        public void Tick_matches_the_old_per_system_floor_of_time()
        {
            var t = new GameTicker();
            float now = 0;
            foreach (float dt in Frames(7, 5000))
            {
                now += dt;
                t.Advance(dt, now);
                Assert.AreEqual((long)Mathf.Floor(now / PhysicsSpec.Tick), t.Tick);
                Assert.AreEqual(t.Tick, GameTicker.TickAt(now), "Layout gọi lại trong cùng khung không bước thêm");
            }
        }

        [Test]
        public void Hero_phase_steps_the_body_exactly_like_the_old_per_frame_update()
        {
            var old = new PlatformBody(Field(), 30, 6 * 48);
            var now = new PlatformBody(Field(), 30, 6 * 48);
            var t = new GameTicker();
            var rng = new System.Random(3);
            int dir = 0;
            bool jump = false;
            t.Add(TickPhase.Input, () => { dir = rng.Next(3) - 1; jump = rng.Next(10) == 0; });
            t.Add(TickPhase.Hero, () => now.Update(t.Delta, dir, 0, jump, jump));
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
    }
}
