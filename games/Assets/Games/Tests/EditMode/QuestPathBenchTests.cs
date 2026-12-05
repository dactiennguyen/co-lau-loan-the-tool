using System;
using System.Collections.Generic;
using System.Diagnostics;
using Games.Core.Map;
using Games.Core.Quest;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    /// <summary>
    /// Đo bộ tìm đường (docs/app/quest-pathfind.md#bộ-tìm-đường-của-remake): như game gốc, một lần tìm chạy trọn trong một tick
    /// (<c>sql.a(sqw, IIII)</c> gọi thẳng từ bước đi 0x1a50424), nên số đáng xem là thời gian của tick đó. "Lạnh" là lần tìm đầu
    /// trên bản đồ (đồ thị <see cref="PathGraphs"/> rỗng, mọi nút kế phải thử), "ấm" là lần sau với đồ thị đã giữ (<c>sql.d</c>).
    /// Số in ra TestContext và log "[bench]".
    /// </summary>
    public class QuestPathBenchTests
    {
        static MapLayout M1()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            return MapPacket.Read(offline.bytes).layout;
        }

        static MapLayout File(string code)
        {
            string dir = Environment.GetEnvironmentVariable("CLLT_MAPS_DIR") is string d && d.Length > 0 ? d : System.IO.Path.GetFullPath("../game-server/data/maps");
            string f = System.IO.Path.Combine(dir, code + ".bin");
            if (!System.IO.File.Exists(f)) Assert.Ignore("Không thấy " + f + " (đặt CLLT_MAPS_DIR)");
            return MapLayout.ReadFile(System.IO.File.ReadAllBytes(f));
        }

        static (PlatformBody body, KeyFeed keys) Spawn(MapLayout layout, float x, float y)
        {
            PlatformBody body = PlatformBody.Spawn(layout, x, y, new ReturnPose().StartState);
            var keys = new KeyFeed();
            keys.Down = code =>
            {
                body.KeyDown(code);
                return false;
            };
            keys.Up = code => body.KeyUp(code);
            body.KeyTableCleared = keys.Clear;
            for (int i = 0; i < 120; i++) body.Step();
            return (body, keys);
        }

        static (PlatformBody, KeyFeed) SpawnServer(MapLayout layout, int sx, int sy)
        {
            (int px, int py) = MapSpawn.FromServerFeet(sx, sy);
            (float fx, float fy) = MapSpawn.Feet(px, py);
            return Spawn(layout, fx, fy);
        }

        [Test]
        public void Bench_clone_cost()
        {
            (PlatformBody body, _) = SpawnServer(M1(), 90, 672);
            const int n = 20000;
            var a = Stopwatch.StartNew();
            for (int i = 0; i < n; i++) body.Clone();
            string line = $"Clone(): {a.Elapsed.TotalMilliseconds * 1000 / n:F2} µs mỗi bản sao";
            TestContext.WriteLine(line);
            UnityEngine.Debug.Log("[bench] " + line);
        }

        /// <summary>Tìm hai lần (lạnh rồi ấm) từ cùng chỗ, trả thời gian tick nặng nhất (lần lạnh).</summary>
        static double Run(string label, PlatformBody body, KeyFeed keys, PathGoal goal, out bool found)
        {
            var graphs = new PathGraphs();
            var cold = new PathSearchInfo();
            var sw = Stopwatch.StartNew();
            List<PathStep> path = PathPlanner.Find(graphs, body, keys, goal, cold);
            double coldMs = sw.Elapsed.TotalMilliseconds;
            var warm = new PathSearchInfo();
            sw.Restart();
            List<PathStep> again = PathPlanner.Find(graphs, body, keys, goal, warm);
            double warmMs = sw.Elapsed.TotalMilliseconds;
            found = path != null;
            Assert.AreEqual(found, again != null, "đồ thị đã giữ cho cùng kết quả");
            if (found) Assert.AreEqual(path.Count, again.Count, "cùng số bước");
            string line = $"{label}: {(found ? $"tới, {path.Count} bước" : "không tới (" + cold.Failure + ")")}; lạnh {coldMs:F1} ms " +
                $"({cold.Expanded} nút, {cold.Simulated} bước mô phỏng, {graphs.Nodes} khoá có thân); ấm {warmMs:F1} ms ({warm.Simulated} bước mô phỏng)";
            TestContext.WriteLine(line);
            UnityEngine.Debug.Log("[bench] " + line);
            return coldMs;
        }

        [Test]
        public void Bench_M1_spawn_to_Huong_Lao()
        {
            (PlatformBody body, KeyFeed keys) = SpawnServer(M1(), 90, 672);
            Run("M1 (90,672) → Hương Lão", body, keys, QuestPath.NpcBox(NpcPlacement.RecordLeft(352), NpcPlacement.RecordTop(608)), out bool found);
            Assert.IsTrue(found);
        }

        [Test]
        public void Bench_M1_unreachable_goal_in_the_sky()
        {
            (PlatformBody body, KeyFeed keys) = SpawnServer(M1(), 90, 672);
            Run("M1 → hộp đích giữa trời", body, keys, QuestPath.NpcBox(1500, -2000), out bool found);
            Assert.IsFalse(found);
        }

        [Test]
        public void Bench_M9_unreachable_goal_in_the_sky()
        {
            MapLayout m9 = File("M9");
            (PlatformBody body, KeyFeed keys) = Spawn(m9, m9.cols * MapSpec.ClientTile / 2f, 0);
            Run($"M9 ({m9.cols}×{m9.rows} ô) → hộp đích giữa trời", body, keys, QuestPath.NpcBox(100, -2000), out bool found);
            Assert.IsFalse(found);
        }

        [Test]
        public void Bench_M9_far_corner()
        {
            MapLayout m9 = File("M9");
            (PlatformBody body, KeyFeed keys) = Spawn(m9, m9.cols * MapSpec.ClientTile / 2f, 0);
            // Đích là chỗ đứng xa nhất về bên trái mà bộ tìm đường tới được (lấy từ lần tìm không tới: thân của khoá cột nhỏ nhất).
            var graphs = new PathGraphs();
            PathPlanner.Find(graphs, body, keys, QuestPath.NpcBox(100, -2000));
            PathGoal far = FarLeft(graphs, body);
            Run($"M9 giữa → chỗ đứng xa nhất bên trái ({far})", body, keys, far, out bool found);
            Assert.IsTrue(found);
        }

        static PathGoal FarLeft(PathGraphs graphs, PlatformBody body)
        {
            PlatformBody best = null;
            foreach (PlatformBody b in graphs.Bodies(body))
                if (best == null || b.X < best.X) best = b;
            Assume.That(best, Is.Not.Null);
            return new PathGoal(PathBody.CenterX(best), PathBody.Bottom(best), 8, 8);
        }
    }
}
