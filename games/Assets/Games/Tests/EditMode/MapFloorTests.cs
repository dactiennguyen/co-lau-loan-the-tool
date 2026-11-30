using System;
using System.Collections.Generic;
using System.Linq;
using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    public class MapFloorTests
    {
        static string MapsDir() =>
            Environment.GetEnvironmentVariable("CLLT_MAPS_DIR") is string d && d.Length > 0 ? d : System.IO.Path.GetFullPath("../game-server/data/maps");

        [Test]
        public void Walking_every_floor_never_leaves_the_map()
        {
            string dir = MapsDir();
            if (!System.IO.Directory.Exists(dir)) Assert.Ignore("Không thấy " + dir + " (đặt CLLT_MAPS_DIR)");
            var cliffs = new System.Collections.Generic.HashSet<string>();
            int maps = 0;
            foreach (string f in System.IO.Directory.GetFiles(dir, "*.bin"))
            {
                maps++;
                MapLayout l = MapLayout.ReadFile(System.IO.File.ReadAllBytes(f));
                float h = l.rows * 48f, w = l.cols * 48f;
                foreach (int dirX in new[] { 1, -1 })
                    for (int start = 0; start < l.cols; start += 3)
                    {
                        var b = new PlatformBody(l, start * 48 + 24, 48);
                        for (int i = 0; i < 400 && !b.Grounded; i++) b.Step(0, false);
                        for (int i = 0; i < 3000; i++)
                        {
                            b.Step(dirX, false);
                            Assert.LessOrEqual(b.Y, h, System.IO.Path.GetFileName(f) + ": chân dưới đáy bản đồ");
                            Assert.GreaterOrEqual(b.Y, PhysicsSpec.Height);
                            if (b.Y >= h) { cliffs.Add(System.IO.Path.GetFileNameWithoutExtension(f) + ":" + (int)(b.X / 48)); break; }
                            if (b.X <= 13 || b.X >= w - 13) break;
                        }
                    }
            }
            Assert.Greater(maps, 10);
            CollectionAssert.IsEmpty(cliffs, "ô mép 25/26 là tường khi đi ngang: không còn chỗ rơi xuống đáy");
        }

        [Test]
        public void Diagonal_jumps_work_on_every_map_floor_and_in_caves()
        {
            string dir = MapsDir();
            if (!System.IO.Directory.Exists(dir)) Assert.Ignore("Không thấy " + dir + " (đặt CLLT_MAPS_DIR)");
            foreach (string name in new[] { "M1", "M15", "M24", "M7" })
            {
                MapLayout l = MapLayout.ReadFile(System.IO.File.ReadAllBytes(System.IO.Path.Combine(dir, name + ".bin")));
                int ok = 0, tried = 0;
                for (int start = 3; start < l.cols - 3; start += 7)
                {
                    var b = new PlatformBody(l, start * 48 + 24, 48);
                    for (int i = 0; i < 400 && !b.Grounded; i++) b.Step(0, false);
                    if (!b.Grounded) continue;
                    tried++;
                    float x0 = b.X, y0 = b.Y, top = b.Y;
                    b.Update(1 / 60f, 1, -1, true, true);
                    for (int i = 0; i < 30; i++) { b.Update(1 / 60f, 1, -1, false, true); top = Math.Min(top, b.Y); }
                    if (top < y0 - 40 && b.X > x0 + 20) ok++;
                }
                Assert.Greater(tried, 0, name);
                Assert.GreaterOrEqual(ok, tried - 2, name + ": nhảy chéo được ở gần hết các chỗ (trừ chỗ có trần hoặc tường)");
            }
        }

        [Test]
        public void M1_one_tile_ledge_with_edge_tile_26_is_a_wall_and_can_be_jumped_onto()
        {
            string file = System.IO.Path.Combine(MapsDir(), "M1.bin");
            if (!System.IO.File.Exists(file)) Assert.Ignore("Không thấy " + file + " (đặt CLLT_MAPS_DIR)");
            MapLayout l = MapLayout.ReadFile(System.IO.File.ReadAllBytes(file));
            Assert.AreEqual((27, 26, 15), (l.Type(22, 38), l.Type(21, 39), l.Type(22, 39)), "đáy thung lũng, ô mép bậc, khoảng trống dưới bậc");
            var b = new PlatformBody(l, 36 * 48 + 24, 22 * 48);
            Assert.AreEqual(MoveState.Stand, b.State);
            for (int i = 0; i < 20; i++) b.Step(1, false);
            Assert.AreEqual((22 * 48f, 39 * 48 - PhysicsSpec.Width / 2), (b.Y, b.X), "sqcf.b: ô 26 ở giữa thân chặn, m.a = 39·48 − m.c");
            Assert.IsTrue(b.Grounded);
            b.Step(1, true);
            for (int i = 0; i < 60 && b.State != MoveState.Stand && b.State != MoveState.Run; i++) b.Step(1, false);
            Assert.LessOrEqual(b.Y, 21 * 48, "nhảy chéo lên bậc (hoặc nền cao hơn)");
            Assert.Greater(b.X, 39 * 48);
        }
    }
}
