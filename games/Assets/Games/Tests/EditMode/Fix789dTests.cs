using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    public class Fix789dTests
    {
        static string MapsDir() =>
            Environment.GetEnvironmentVariable("CLLT_MAPS_DIR") is string d && d.Length > 0 ? d : System.IO.Path.GetFullPath("../game-server/data/maps");

        static MapLayout Map(string code)
        {
            string f = System.IO.Path.Combine(MapsDir(), code + ".bin");
            if (!System.IO.File.Exists(f)) Assert.Ignore("Không thấy " + f + " (đặt CLLT_MAPS_DIR)");
            return MapLayout.ReadFile(System.IO.File.ReadAllBytes(f));
        }

        sealed class Rig
        {
            public PlatformBody Body;
            public KeyFeed Feed;
            public readonly List<string> Sent = new List<string>();
            public int Cleared;
            public readonly List<(int state, float x, float y)> Ticks = new List<(int, float, float)>();
            public readonly List<string> Flags = new List<string>();
        }

        static Rig Make(string map, int left, int top, MoveState state = MoveState.Stand)
        {
            var r = new Rig();
            var b = PlatformBody.Spawn(Map(map), left + PhysicsSpec.Width / 2, top + PhysicsSpec.Height, state);
            b.SetLevel(33);
            r.Body = b;
            r.Feed = new KeyFeed
            {
                Down = code => { r.Sent.Add("+" + code); b.KeyDown(code); return false; },
                Up = code => { r.Sent.Add("-" + code); b.KeyUp(code); },
            };
            b.KeyTableCleared = () => { r.Cleared++; r.Feed.Clear(); };
            return r;
        }

        static int Bits(string k) =>
            (k.Contains("U") ? StickSpec.Up : 0) | (k.Contains("D") ? StickSpec.Down : 0) | (k.Contains("L") ? StickSpec.Left : 0) | (k.Contains("R") ? StickSpec.Right : 0);

        static Rig Run(Rig r, IEnumerable<string> keys)
        {
            foreach (string k in keys)
            {
                r.Feed.Stick(Bits(k));
                r.Feed.Jump(k.Contains("J"));
                if (k.Contains("A")) r.Body.StartAttack();
                r.Body.Step();
                r.Ticks.Add(((int)r.Body.State, r.Body.X - PhysicsSpec.Width / 2, r.Body.Y - PhysicsSpec.Height));
                r.Flags.Add(string.Concat(new[] { 99, 98, 97, 96 }.Select(c => r.Body.KeyFlag(c) ? "1" : "0")));
            }
            return r;
        }

        static IEnumerable<string> Keys(int n, Func<int, string> f) => Enumerable.Range(0, n).Select(f);

        static int[] Shape(Rig r) => r.Ticks.Select(t => t.state).Where((s, i) => i == 0 || r.Ticks[i - 1].state != s).ToArray();

        static (int, float, float) At(Rig r, int t) => r.Ticks[t];

        [Test]
        public void Ladder_top_exit_clears_the_flags_both_buffers_and_the_key_table()
        {
            Rig r = Run(Make("M7", 2411, 576), Keys(45, t => t >= 1 ? "U" : ""));
            CollectionAssert.AreEqual(new[] { 0, 8, 2, 3, 0 }, Shape(r), "native d_lad_top_u_hold 0-8-2-3-0: giữ lên vẫn đứng ở đỉnh (sqcf.b() 0x8ed47c, sqfr.d() 0x8eecc8)");
            int exit = Enumerable.Range(1, r.Ticks.Count - 1).First(t => r.Ticks[t - 1].state == (int)MoveState.LeaveLadder && r.Ticks[t].state == 0);
            for (int t = exit; t < r.Ticks.Count; t++) Assert.AreEqual((0, 2411f, 240f), At(r, t), "t" + t);
            Assert.AreEqual(("0000", 0, 0, 1), (r.Flags[exit], r.Body.JumpBuffer, r.Body.AttackBuffer, r.Cleared), "e[] = 0, sqmi.clear 0x9403f0 / 0x9406e4, sqfr.d() một lần");
            int sent = r.Sent.Count;
            r.Feed.Stick(0);
            Assert.AreEqual(sent, r.Sent.Count, "nhả sau lần xoá bảng bị bỏ: sqla.f đọc d[99] = 0 < 2");
        }

        [Test]
        public void Jump_button_after_the_top_exit_is_taken_as_a_new_press()
        {
            Rig r = Run(Make("M7", 2411, 576), Keys(50, t => (t >= 1 ? "U" : "") + (t >= 36 && t < 38 ? "J" : "")));
            float[] rise = { 240, 216, 194, 173, 153, 135, 119, 104, 90, 78, 68, 59, 51, 45 };
            for (int t = 32; t < 36; t++) Assert.AreEqual((0, 2411f, 240f), At(r, t), "native d_lad_top_u_then_j t" + t);
            for (int i = 0; i < rise.Length; i++) Assert.AreEqual((5, 2411f, rise[i]), At(r, 36 + i), "native d_lad_top_u_then_j t" + (36 + i) + ": sqla.e thấy d[99] = 0 nên nút nhảy được nhận");
        }

        [Test]
        public void Ladder_foot_exit_clears_too()
        {
            Rig r = Run(Make("M7", 2411, 240), Keys(40, t => t >= 1 ? "D" : ""));
            CollectionAssert.AreEqual(new[] { 0, 8, 2, 3, 0 }, Shape(r), "native lad_exit_down: 3 → 0 ở chân thang");
            Assert.AreEqual(((0, 2411f, 576f), "0000", 1), (At(r, 39), r.Flags[39], r.Cleared), "native t29: e = 0, sqfr.d[98] = 0 (0x8ed47c, 0x8eecc8)");
            int sent = r.Sent.Count;
            r.Feed.Stick(0);
            Assert.AreEqual(sent, r.Sent.Count);
        }

        [Test]
        public void Step_off_right_clears_up_and_down_and_moves_on_the_first_fall_tick()
        {
            Rig r = Run(Make("M7", 2411, 576), Keys(45, t => t < 1 ? "" : t < 20 ? "U" : "UR"));
            Assert.AreEqual("0001", r.Flags[20], "native t20: e[1] = 0 0x901acc, e[0] = 0 0x9025fc, k = 8");
            for (int t = 20; t < 32; t++) Assert.AreEqual((6, 2427f + 13 * (t - 20)), (At(r, t).Item1, At(r, t).Item2), "native d_lad_top_ur_hold t" + t + " (x +16 rồi +13 mỗi tick)");
            Assert.IsFalse(r.Ticks.Skip(20).Any(t => t.state == (int)MoveState.Jump), "chạm đất còn giữ lên mà không nhảy");
            Assert.AreEqual((1, 2713f, 576f), At(r, 44), "native t44");
        }

        [Test]
        public void Step_off_left_sets_the_left_bit()
        {
            Rig r = Run(Make("M7", 2411, 576), Keys(24, t => t < 1 ? "" : t < 20 ? "U" : "UL"));
            Assert.AreEqual("0010", r.Flags[20], "native t20: e[1] = 0 0x8fedb0, e[0] = 0 0x8ffc18, k = 4");
            float[] x = { 2395, 2382, 2369, 2356 };
            for (int i = 0; i < x.Length; i++) Assert.AreEqual((6, x[i]), (At(r, 20 + i).Item1, At(r, 20 + i).Item2), "native side_ul t" + (20 + i));
        }

        [Test]
        public void Step_off_while_climbing_down_clears_down()
        {
            Rig r = Run(Make("M7", 2411, 240), Keys(18, t => t < 1 ? "" : t < 14 ? "D" : "DR"));
            Assert.AreEqual("0001", r.Flags[14], "native side_dr t14: e[1] = 0 0x901acc");
            float[] x = { 2427, 2440, 2453, 2466 };
            for (int i = 0; i < x.Length; i++) Assert.AreEqual((6, x[i]), (At(r, 14 + i).Item1, At(r, 14 + i).Item2), "native side_dr t" + (14 + i));
        }

        static IEnumerable<string> AirAttack(int at, int rightFrom) =>
            Keys(26, t => (t == 0 ? "U" : "") + (t >= rightFrom ? "R" : "") + (t == at ? "A" : ""));

        [Test]
        public void Buffered_attack_starts_on_the_tick_after_land_ends()
        {
            Rig r = Run(Make("M7", 3000, 576), AirAttack(21, 99));
            Assert.AreEqual((7, 0, 4), (At(r, 23).Item1, At(r, 24).Item1, At(r, 25).Item1), "native batk 21: chạm đất t23, đứng t24 (0x8ddcc0), chém t25 (m.b() 0x8daf14 → a14 0x9424b0)");

            r = Run(Make("M7", 3000, 576), AirAttack(20, 99));
            Assert.AreEqual((7, 0, 0), (At(r, 23).Item1, At(r, 24).Item1, At(r, 25).Item1), "native batk 20: đệm hết ở t25, không chém");

            r = Run(Make("M7", 3000, 576), AirAttack(22, 21));
            Assert.AreEqual((7, 1, 4), (At(r, 23).Item1, At(r, 24).Item1, At(r, 25).Item1), "native batk 22 21: chạy t24, chém t25");
        }

        [Test]
        public void Gated_stick_press_still_sends_the_other_changed_bits()
        {
            var sent = new List<string>();
            var feed = new KeyFeed { Down = code => { sent.Add("+" + code); return code == AttackSpec.Key.Left; }, Up = code => sent.Add("-" + code) };
            feed.Stick(StickSpec.Right);
            Assert.IsTrue(feed.Stick(StickSpec.Left));
            CollectionAssert.AreEqual(new[] { "+96", "+97", "-96" }, sent, "sqct.f() 0x37b981c đi hết 4 bit: nhấn trái rồi nhả phải");
            feed.Stick(StickSpec.Right);
            CollectionAssert.AreEqual(new[] { "+96", "+97", "-96", "-97", "+96" }, sent, "bảng không kẹt: phải bấm lại được nhận");
        }

        [Test]
        public void Key_table_clear_drops_the_held_release_and_takes_a_new_press()
        {
            var sent = new List<string>();
            var feed = new KeyFeed { Down = code => { sent.Add("+" + code); return false; }, Up = code => sent.Add("-" + code) };
            feed.Stick(StickSpec.Up | StickSpec.Right);
            feed.Clear();
            feed.Stick(0);
            CollectionAssert.AreEqual(new[] { "+99", "+96" }, sent, "sqfr.d() 0xc8b954 đưa d[] về 0: nhả đang giữ bị bỏ (sqla.f cần d ≥ 2)");
            feed.Jump(true);
            feed.Jump(false);
            CollectionAssert.AreEqual(new[] { "+99", "+96", "+99", "-99" }, sent, "nút 99 bấm sau đó được nhận (sqla.e cần d = 0)");
        }

        static string Trace(Rig r, int from = 0) => string.Join(" ", r.Ticks.Skip(from).Select(t => $"{t.state}/{t.x},{t.y}"));

        [Test]
        public void Side_key_on_the_exit_tick_steps_off_instead_of_leaving()
        {
            Rig r = Run(Make("M7", 2411, 300, MoveState.Ladder), Keys(10, t => t < 2 ? "U" : "UR"));
            Assert.AreEqual("2/2411,287 2/2411,274 6/2427,261 7/2427,240 1/2427,240 1/2440,240 1/2453,240 1/2466,240 1/2479,240 1/2492,240", Trace(r),
                "native b_top_ur_t2 (đi phím thật 0x9407cc): sqlp.f(3) 0x8f5978 rồi sqlp.d(6, 8) 0x9049a4, y 261 giữ nguyên");
            Assert.AreEqual("0001", r.Flags[2]);

            r = Run(Make("M7", 2411, 300, MoveState.Ladder), Keys(8, t => t < 2 ? "U" : "UL"));
            Assert.AreEqual("2/2411,287 2/2411,274 6/2395,261 7/2395,240 1/2395,240 1/2382,240 1/2369,240 1/2356,240", Trace(r), "native b_top_ul_t2: sqlp.d(6, 4) 0x902784");

            r = Run(Make("M7", 3323, 900, MoveState.Ladder), Keys(9, t => t < 4 ? "D" : "DR"));
            Assert.AreEqual("2/3323,913 2/3323,926 2/3323,939 2/3323,952 6/3339,960 7/3339,960 1/3339,960 1/3352,960 1/3365,960", Trace(r),
                "native b_foot_dr_t4: sqlp.f(3) 0x8f5324 rồi bước ngang, y gióng 960");
        }

        [Test]
        public void Attack_with_a_side_key_held_reasserts_it_and_runs_on()
        {
            Rig r = Run(Make("M7", 2600, 576), Keys(16, t => (t >= 1 ? "R" : "") + (t == 4 ? "A" : "")));
            Assert.AreEqual("0/2600,576 1/2600,576 1/2613,576 1/2626,576 4/2626,576 4/2626,576 4/2626,576 4/2626,576 4/2626,576 4/2626,576 4/2626,576 4/2626,576 1/2626,576 1/2639,576 1/2652,576 1/2665,576",
                Trace(r), "native r_hold: a14 0x9424b0 = f(4), sqcf.b(), sqcf.e() đặt lại e[3] (ô sqfw 96, sqfr.d[96] = 4)");
            Assert.AreEqual("0001", r.Flags[4]);

            r = Run(Make("M7", 2600, 576), Keys(16, t => (t >= 1 && t < 3 ? "R" : "") + (t == 4 ? "A" : "")));
            Assert.AreEqual("0/2613,576", Trace(r, 12).Split(' ')[0], "native r_released: nhả rồi thì ô trống, không đặt lại");

            r = Run(Make("M7", 2600, 576), Keys(16, t => (t == 1 ? "R" : t >= 2 ? "L" : "") + (t == 4 ? "A" : "")));
            Assert.AreEqual("1/2587,576 1/2574,576 1/2561,576 1/2548,576", Trace(r, 12), "native r_then_l: đặt lại trái");

            r = Run(Make("M7", 2600, 576), Keys(16, t => (t >= 1 && t < 7 ? "R" : "") + (t == 4 ? "A" : "")));
            Assert.AreEqual("0/2626,576 0/2626,576 0/2626,576 0/2626,576", Trace(r, 12), "native r_hold_rel_in_atk: nhả trong lúc chém thì chém xong đứng");
        }

        [Test]
        public void Buffered_attack_with_a_side_key_held_reasserts_it()
        {
            Rig r = Run(Make("M7", 3000, 576), Keys(36, t => (t == 0 ? "U" : "") + (t >= 21 ? "R" : "") + (t == 22 ? "A" : "")));
            Assert.AreEqual("4/3013,432", Trace(r, 25).Split(' ')[0]);
            Assert.AreEqual("0001", r.Flags[25], "native atk_reassert_b_R_outer t25: e[3] vẫn 1");
            Assert.AreEqual("4/3013,432 1/3013,432 1/3026,432", Trace(r, 33), "native t33–t35: chém xong chạy tiếp");
        }

        [Test]
        public void Releasing_one_side_key_reasserts_the_other_held_side()
        {
            Rig r = Make("M7", 2600, 576);
            var seq = new List<string>();
            for (int t = 0; t < 10; t++)
            {
                if (t == 1) r.Body.KeyDown(AttackSpec.Key.Left);
                if (t == 2) r.Body.KeyDown(AttackSpec.Key.Right);
                if (t == 5) r.Body.KeyUp(AttackSpec.Key.Right);
                r.Body.Step();
                seq.Add($"{(int)r.Body.State}/{r.Body.X - PhysicsSpec.Width / 2}");
            }
            Assert.AreEqual("0/2600 1/2600 1/2600 1/2613 1/2626 1/2626 1/2613 1/2600 1/2587 1/2574", string.Join(" ", seq),
                "native keyup_l_r_rel_r: sqcf.c(I) 0x9415bc nhả phải rồi sqcf.e() đặt lại trái");
        }

        [Test]
        public void Ladder_exit_forgets_the_held_side_so_an_attack_does_not_reassert_it()
        {
            Rig r = Make("M7", 2411, 576);
            Run(r, Keys(32, t => t >= 1 ? "U" : ""));
            int leave = r.Ticks.FindIndex(t => t.state == (int)MoveState.LeaveLadder);
            r = Run(Make("M7", 2411, 576), Keys(leave + 16, t => (t >= 1 ? "U" : "") + (t == leave + 1 ? "R" : "") + (t == leave + 4 ? "A" : "")));
            Assert.AreEqual(MoveState.LeaveLadder, (MoveState)r.Ticks[leave + 1].state, "3 không xét phím ngang");
            Assert.AreEqual("0000", r.Flags[leave + 4], "native exit_then_attack: sqfr.d() xoá bảng, sqcf.e() thấy d[96] = 0 nên xoá ô, không đặt lại");
            Assert.AreEqual(0, r.Ticks.Last().state);
        }
    }
}
