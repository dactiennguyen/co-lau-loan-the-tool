using Games.Core.Map;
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

        // docs/app/mob-paths.md#chừa-chỗ-cho-npc-sự-kiện
        [Test]
        public void Mobs_keep_clear_of_the_event_npc()
        {
            const int tile = (int)MapSpec.ClientTile;
            var lanes = new MobLanes(Floor());
            MobWalker inside = MobWalker.AtTile(9, 5, 70, 40, 6, MobSpec.Walker.DirRight);
            MobWalker right = MobWalker.AtTile(14, 5, 70, 40, 6, MobSpec.Walker.DirLeft);
            MobWalker below = MobWalker.AtTile(9, 4, 70, 40, 6, MobSpec.Walker.DirRight);
            lanes.Shut(5, 8, 12);
            foreach (MobWalker m in new[] { inside, right, below }) m.StepAside(lanes);
            Assert.AreEqual(8 * tile, inside.X + inside.Width, "dời ra mép trái, bên gần hơn");
            Assert.AreEqual(7, inside.SpawnCol);
            Assert.AreEqual((15 * tile - 70, 10 * tile - 70), (right.X, below.X), "ngoài khoảng chặn, hay ở hàng khác, thì đứng nguyên");
            for (int i = 0; i < 1000; i++)
            {
                inside.Tick(lanes);
                right.Tick(lanes);
                int was = inside.X;
                inside.StepAside(lanes);
                Assert.AreEqual(was, inside.X, "đi sát mép không bị dời lại");
                Assert.LessOrEqual(inside.X + inside.HitboxWidth, 8 * tile + inside.Speed);
                Assert.GreaterOrEqual(right.X, 13 * tile - right.Speed);
            }
            lanes.Reopen();
            int far = 0;
            for (int i = 0; i < 1000; i++)
            {
                inside.Tick(lanes);
                far = System.Math.Max(far, inside.X);
            }
            Assert.Greater(far, 13 * tile, "hết sự kiện thì đi hết đường như cũ");
        }

        [Test]
        public void Short_ends_beside_the_event_npc_are_shut_and_a_short_lane_is_left_alone()
        {
            MapLayout l = Floor();
            foreach (int c in new[] { 6, 14 }) l.extra[5 * l.cols + c] = MobLanes.Closed;
            var lanes = new MobLanes(l);
            lanes.Shut(5, 8, 11); // đường 7…13: trái còn 1 ô, phải còn 2 ô
            Assert.AreEqual((false, true), (lanes.Open(5, 7), lanes.Open(5, 12)), "một ô thì quái không đi qua lại được");
            Assert.AreEqual(12, lanes.Aside(5, 7));
            lanes.Shut(5, 8, 12);
            Assert.AreEqual((true, true), (lanes.Open(5, 7), lanes.Open(5, 10)), "hai bên đều hết chỗ thì không chặn");
            Assert.IsNull(lanes.Aside(5, 10));
        }
    }
}
