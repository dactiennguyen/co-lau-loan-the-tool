using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    public class MobWalkerTests
    {
        static MapLayout Floor(int rows = 8, int cols = 20, int ground = 6)
        {
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[ground * cols + c] = 27;
            return new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
        }

        [Test]
        public void Mob_walk_frames_start_at_zero_and_restart_on_every_turn()
        {
            MapLayout l = Floor(8, 10, 6);
            for (int r = 0; r < l.rows; r++) l.extra[r * l.cols + 6] = MobLanes.Closed;
            var lanes = new MobLanes(l);
            MobWalker a = MobWalker.AtTile(2, 5, 30, 40, 6, MobSpec.Walker.DirRight, 0);
            MobWalker c = MobWalker.AtTile(3, 5, 30, 40, 6, MobSpec.Walker.DirRight, 5);
            Assert.AreEqual((0, 0), (a.Frame, c.Frame), "mọi con sinh ra ở bước 0, không lệch theo chỉ số");
            a.Tick(lanes);
            c.Tick(lanes);
            Assert.AreEqual((1, 1), (a.Frame, c.Frame), "cùng nhịp");
            int guard = 0;
            while (a.Dir == MobSpec.Walker.DirRight && guard++ < 100) a.Tick(lanes);
            Assert.AreEqual(0, a.Frame, "kf.c(0, h) → b(0): quay đầu về bước 0");
            a.Tick(lanes);
            Assert.AreEqual(1, a.Frame);
        }
    }
}
