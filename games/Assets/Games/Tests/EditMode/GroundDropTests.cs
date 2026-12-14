using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Map;
using NUnit.Framework;

namespace Games.Tests
{
    public class GroundDropTests
    {
        static string MapsDir() =>
            Environment.GetEnvironmentVariable("CLLT_MAPS_DIR") is string d && d.Length > 0 ? d : System.IO.Path.GetFullPath("../game-server/data/maps");

        static MapLayout Map(string code)
        {
            string f = System.IO.Path.Combine(MapsDir(), code + ".bin");
            if (!System.IO.File.Exists(f)) Assert.Ignore("Không thấy " + f + " (đặt CLLT_MAPS_DIR)");
            return MapLayout.ReadFile(System.IO.File.ReadAllBytes(f));
        }

        [TestCase("M12", 2047, 79, 507)]
        [TestCase("M12", 2074, 67, 480)]
        [TestCase("M12", 2089, 67, 465)]
        [TestCase("M12", 3295, 55, 415)]
        [TestCase("M12", 3313, 67, 433)]
        [TestCase("M12", 3337, 67, 457)]
        [TestCase("M1", 2767, 7, 219)]
        [TestCase("M1", 2803, 7, 192)]
        [TestCase("M1", 4207, 31, 288)]
        [TestCase("M1", 4243, 31, 307)]
        [TestCase("M7", 200, 115, 624)]
        public void Chest_rests_on_slopes_on_the_native_tick(string code, int a, int tick, int bottom)
        {
            MapLayout map = Map(code);
            var d = new GroundDrop(new GroundDropRecord { Uid = "u", ItemId = 1, Seconds = 600, X = a, Y = 200 }, 0, 1);
            int rest = -1;
            for (int t = 1; t < 400 && rest < 0; t++)
            {
                d.Tick(map, 0);
                if (d.Phase == DropPhase.Rest) rest = t;
            }
            Assert.AreEqual((tick, bottom), (rest, d.Y + d.Height), "droptick.py / dropslope.py (sqhg.a3 0xdb3b9c)");
        }

        static string Trace(string code, int x, int y, int dir, int ticks)
        {
            var d = new GroundDrop(new GroundDropRecord { Uid = "u", ItemId = 1, Seconds = 100000, X = x, Y = y }, 0, dir);
            var l = Map(code);
            return string.Join(" ", Enumerable.Range(0, ticks).Select(_ => { d.Tick(l, 0); return $"{d.X},{d.Y},{(int)d.Phase},{d.Dir}"; }));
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
            Assert.AreEqual(1511, d.Y, "bot.py: tick 100 B = 1511, vẫn rơi");
            Assert.AreEqual(DropPhase.Down, d.Phase);
        }

        [Test]
        public void Chest_rising_next_to_a_blocked_edge_is_clamped_on_the_first_tick()
        {
            MapLayout l = Map("M24");
            var right = new GroundDrop(new GroundDropRecord { Uid = "a", ItemId = 1, Seconds = 600, X = 8, Y = 620 }, 0, 1);
            right.Tick(l, 0);
            Assert.AreEqual((0, 589, 0), (right.X, right.Y, right.Dir), "edge-native.out M24 8 620 hướng +1: tick 1 A = 0 (sqhg.b 0xdb7094 + 0xdb7204)");
            var left = new GroundDrop(new GroundDropRecord { Uid = "b", ItemId = 1, Seconds = 600, X = 2112, Y = 620 }, 0, -1);
            left.Tick(l, 0);
            Assert.AreEqual((2122, 589, 0), (left.X, left.Y, left.Dir), "edge-native.out M24 2112 620 hướng −1: tick 1 A = 2122");
        }

        static MapLayout Floor()
        {
            const int rows = 20, cols = 40;
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[13 * cols + c] = 27;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
        }

        static GroundDrop Drop(int y, int seconds = 600, long born = 0) =>
            new GroundDrop(new GroundDropRecord { Uid = "u1", ItemId = 415, Seconds = seconds, X = 1000, Y = y }, born, 1);

        [Test]
        public void Chest_sits_with_its_bottom_on_y_and_bounces_like_sqhg()
        {
            GroundDrop d = Drop(618);
            Assert.AreEqual((1000, 591, 38, 27), (d.X, d.Y, d.Width, d.Height), "a_(x, y − D), itemchest bậc 2: 76 × 55 / 2 = 38 × 27 (qje2t.py)");
            var ys = new List<int>();
            for (int t = 0; t < 9; t++)
            {
                d.Tick(null, 0);
                ys.Add(d.Y);
            }
            CollectionAssert.AreEqual(new[] { 587, 584, 582, 581, 581, 582, 584, 587, 591 }, ys, "giả lập hg.py tick 0–8");
            d.Tick(null, 0);
            Assert.AreEqual(595, d.Y, "rơi +4 mỗi tick (trần 4)");
        }

        [Test]
        public void Chest_comes_back_to_the_ground_it_dropped_on()
        {
            GroundDrop d = Drop(13 * 48);
            for (int t = 0; t < 30; t++) d.Tick(Floor(), 0);
            Assert.AreEqual((DropPhase.Rest, 13 * 48 - 27), (d.Phase, d.Y));
        }

        [Test]
        public void Chest_blinks_every_tick_in_its_last_second_and_goes_at_u_plus_1()
        {
            GroundDrop d = Drop(618, 600, 0);
            d.Tick(null, 599_999);
            Assert.IsTrue(d.Visible, "h 599 < u: hiện");
            d.Tick(null, 600_000);
            Assert.IsFalse(d.Visible, "h 600 = u: đảo");
            d.Tick(null, 600_040);
            Assert.IsTrue(d.Visible, "đảo mỗi tick");
            d.Tick(null, 600_999);
            Assert.IsFalse(d.Visible);
            Assert.IsFalse(d.Gone);
            Assert.IsFalse(d.Expired);
            d.Tick(null, 601_000);
            Assert.IsTrue(d.Gone, "h 601 = u + 1: xoá (hft.py)");
            Assert.IsTrue(d.Expired, "mất vì hết giờ: WorldGround nhớ mã, không vẽ lại trước GroundRemove");
        }

        [Test]
        public void Removed_chest_is_gone_but_not_expired()
        {
            GroundDrop d = Drop(618);
            d.Remove();
            Assert.IsTrue(d.Gone);
            Assert.IsFalse(d.Expired, "nhặt hay server xoá không phải hết giờ");
        }

        [Test]
        public void Focus_mark_is_bottom_centre_six_above_the_chest()
        {
            GroundDrop d = Drop(618);
            Assert.AreEqual((1019, 585), d.Focus, "(A + C/2, B − sqjp.a(4))");
        }
    }
}
