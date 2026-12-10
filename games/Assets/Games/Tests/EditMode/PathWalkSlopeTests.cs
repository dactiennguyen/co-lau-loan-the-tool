using System.Collections.Generic;
using System.Linq;
using Games.Core.Map;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>Tìm đường đi bộ lên dốc chạy liền, không đứng ở mỗi ô (docs/app/quest-pathfind.md#đi-dốc-không-khựng).</summary>
    public class PathWalkSlopeTests
    {
        const byte Air = 15, Ground = 27, SlopeUp = TileSpec.SlopeUp;
        const int Rows = 10, Cols = 30;

        // Nền hàng 8 tới cột 7, dốc lên mỗi cột một hàng (cột 8–11) tới nền hàng 4 từ cột 12.
        static MapLayout SlopeMap()
        {
            byte[] types = new byte[Rows * Cols];
            for (int i = 0; i < types.Length; i++) types[i] = Air;
            for (int c = 0; c < 8; c++) types[8 * Cols + c] = Ground;
            for (int k = 0; k < 4; k++)
            {
                types[(7 - k) * Cols + 8 + k] = SlopeUp;
                types[(8 - k) * Cols + 8 + k] = Ground;
            }
            for (int c = 12; c < Cols; c++) types[4 * Cols + c] = Ground;
            return new MapLayout { tileset = 1, rows = Rows, cols = Cols, tiles = new byte[Rows * Cols], types = types, extra = new byte[Rows * Cols] };
        }

        [Test]
        public void Walking_up_a_slope_runs_without_stopping_at_each_cell()
        {
            PlatformBody b = PlatformBody.Spawn(SlopeMap(), 100, 8 * MapSpec.ClientTile, MoveState.Stand);
            var feed = new KeyFeed { Down = code => { b.KeyDown(code); return false; }, Up = b.KeyUp };
            b.KeyTableCleared = feed.Clear;
            for (int i = 0; i < 30; i++) b.Step();
            var goal = new PathGoal(1100, 4 * (int)MapSpec.ClientTile, 30, 10);
            List<PathStep> path = PathPlanner.Find(new PathGraphs(), b, feed, goal);
            Assert.IsNotNull(path);
            string dump = string.Join(", ", path);
            Assert.IsTrue(path.All(s => s.Action == PathAction.Walk), dump);
            Assert.Greater(path.Count, 3, "đáy đổi theo từng ô dốc nên các bước ĐI không gộp được: " + dump);

            var follow = new PathFollower(path);
            int moved = 0, pause = 0, stops = 0, ticks = 0;
            for (; ticks < 500; ticks++)
            {
                PathFollower.Status st = follow.Tick(b, out int mask, feed);
                Assert.AreNotEqual(PathFollower.Status.Failed, st, follow.Failure);
                if (st == PathFollower.Status.Finished) break;
                feed.Stick(mask);
                float x = b.X, y = b.Y;
                b.Step();
                if (b.X == x && b.Y == y)
                {
                    if (moved > 0) pause++;
                    continue;
                }
                moved++;
                stops += pause;
                pause = 0;
            }
            Assert.AreEqual(0, stops, "trước sửa: thả cần chờ đứng ở cuối mỗi bước ĐI, 12 tick đứng trên dốc này");
            Assert.IsTrue(goal.Contains(b), $"tới đích: {b.X},{b.Y}");
            Assert.Less(ticks, 85, "trước sửa 91 tick");
        }
    }
}
