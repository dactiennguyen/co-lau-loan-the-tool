using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Core.World;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    /// <summary>Đo bộ tìm đường của remake (docs/app/quest-pathfind.md#bộ-tìm-đường-của-remake): thời gian và số chỗ nghỉ của
    /// một lần tìm trọn vẹn. Số in ra TestContext (xem &lt;output&gt; trong kết quả).</summary>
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
            PlatformBody body = PlatformBody.Spawn(layout, x, y, MapSpawn.StartState);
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

        [Test]
        public void Bench_clone_cost()
        {
            (PlatformBody body, _) = SpawnServer(M1(), 90, 672);
            const int n = 20000;
            var a = Stopwatch.StartNew();
            for (int i = 0; i < n; i++) OldPlanner.Clone(body);
            double before = a.Elapsed.TotalMilliseconds * 1000 / n;
            var b = Stopwatch.StartNew();
            for (int i = 0; i < n; i++) body.Clone();
            double after = b.Elapsed.TotalMilliseconds * 1000 / n;
            string line = $"Clone(): trước {before:F2} µs, sau {after:F2} µs mỗi bản sao";
            TestContext.WriteLine(line);
            UnityEngine.Debug.Log("[bench] " + line);
        }

        static (PlatformBody, KeyFeed) SpawnServer(MapLayout layout, int sx, int sy)
        {
            MapSpawn.Reset();
            (int px, int py) = MapSpawn.FromServerFeet(sx, sy);
            (float fx, float fy) = MapSpawn.Feet(px, py);
            return Spawn(layout, fx, fy);
        }


        /// <summary>Bộ tìm đường trước khi chia tick (03/12, bản đầu): tìm trọn trong một lần gọi, chép bản sao bằng phản chiếu mọi
        /// trường và chép cả chuỗi phím mỗi thao tác. Giữ trong test để đo "trước/sau".</summary>
        static class OldPlanner
        {
            sealed class Node
            {
                public PlatformBody Body;
                public KeyFeed Feed;
                public List<int> Masks;
            }

            static readonly FieldInfo[] AllFields = typeof(PlatformBody).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            static readonly MethodInfo MemberwiseCloneMethod = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

            public static PlatformBody Clone(PlatformBody b)
            {
                var c = (PlatformBody)MemberwiseCloneMethod.Invoke(b, null);
                foreach (FieldInfo f in AllFields)
                {
                    object v = f.GetValue(b);
                    if (v is Array a) f.SetValue(c, a.Clone());
                    else if (v is FrameTicks t) f.SetValue(c, t.Copy());
                    else if (v is Delegate) f.SetValue(c, null);
                }
                return c;
            }

            public static int Expanded;

            public static List<int> Plan(PlatformBody start, KeyFeed feed, Func<PlatformBody, bool> goal, float targetX, int maxNodes)
            {
                var seen = new Dictionary<(int, int, bool), int>();
                var queue = new MinHeap<Node>();
                queue.Enqueue(Make(start, feed, new List<int>()), 0);
                Expanded = 0;
                while (queue.TryDequeue(out Node node, out int cost))
                {
                    PlatformBody b = node.Body;
                    if (!b.OnLadder && goal(b)) return node.Masks;
                    var key = ((int)(b.X / QuestPathSpec.CellSize), (int)(b.Y / QuestPathSpec.CellSize), b.OnLadder);
                    if (seen.TryGetValue(key, out int c) && c <= cost) continue;
                    seen[key] = cost;
                    if (++Expanded > maxNodes) return null;
                    foreach (int[] macro in Macros(b))
                    {
                        Node n = Make(b, node.Feed, new List<int>(node.Masks));
                        foreach (int mask in macro) Tick(n, mask);
                        int still = 0;
                        for (int i = 0; i < QuestPathSpec.SettleTicks && !Rest(n.Body, still); i++)
                        {
                            float x = n.Body.X, y = n.Body.Y;
                            Tick(n, 0);
                            still = n.Body.X == x && n.Body.Y == y ? still + 1 : 0;
                        }
                        if (!Rest(n.Body, still)) continue;
                        int h = (int)(Math.Abs(n.Body.X - targetX) / QuestPathSpec.HeuristicDiv);
                        queue.Enqueue(n, n.Masks.Count + h);
                    }
                }
                return null;
            }

            static Node Make(PlatformBody b, KeyFeed feed, List<int> masks)
            {
                PlatformBody c = Clone(b);
                KeyFeed f = feed.Copy(code =>
                {
                    c.KeyDown(code);
                    return false;
                }, c.KeyUp);
                c.KeyTableCleared = f.Clear;
                return new Node { Body = c, Feed = f, Masks = masks };
            }

            static void Tick(Node n, int mask)
            {
                n.Feed.Stick(mask);
                n.Body.Step();
                n.Masks.Add(mask);
            }

            static bool Rest(PlatformBody b, int still) => b.State == MoveState.Stand || still >= 3;

            static IEnumerable<int[]> Macros(PlatformBody b)
            {
                foreach (int d in new[] { PathPlanner.Left, PathPlanner.Right })
                {
                    foreach (int n in new[] { 3, 8, 24 }) yield return Repeat(d, n);
                    yield return Join(new[] { d | PathPlanner.Up }, Repeat(d, 40));
                    yield return Join(new[] { PathPlanner.Up }, Repeat(0, 6), Repeat(d, 34));
                }
                yield return new[] { PathPlanner.Up };
                yield return Repeat(PathPlanner.Up, b.OnLadder ? 40 : 1);
                yield return Repeat(PathPlanner.Down, b.OnLadder ? 40 : 2);
            }

            static int[] Repeat(int mask, int n)
            {
                var a = new int[n];
                for (int i = 0; i < n; i++) a[i] = mask;
                return a;
            }

            static int[] Join(params int[][] parts)
            {
                var all = new List<int>();
                foreach (int[] p in parts) all.AddRange(p);
                return all.ToArray();
            }
        }

        static string Run(string label, PlatformBody body, KeyFeed keys, int recordLeft, int recordTop, out bool found, out long ms, out int nodes)
        {
            var search = new PathSearch(body, keys, b => QuestPath.InGoal(b, recordLeft, recordTop), recordLeft + 12, QuestPathSpec.MaxNodes);
            var sw = Stopwatch.StartNew();
            double worst = 0;
            int ticks = 0;
            PathSearch.State s;
            do
            {
                var t = Stopwatch.StartNew();
                s = search.Step(QuestPathSpec.SearchBudgetMs);
                worst = Math.Max(worst, t.Elapsed.TotalMilliseconds);
                ticks++;
            } while (s == PathSearch.State.Running && ticks < 100000);
            ms = sw.ElapsedMilliseconds;
            nodes = search.Expanded;
            found = s == PathSearch.State.Found;
            var old = Stopwatch.StartNew();
            List<int> oldResult = OldPlanner.Plan(body, keys, b => QuestPath.InGoal(b, recordLeft, recordTop), recordLeft + 12, QuestPathSpec.MaxNodes);
            long oldMs = old.ElapsedMilliseconds;
            Assert.AreEqual(found, oldResult != null, "bản chia tick tìm ra cùng kết quả với bản cũ");
            if (found) CollectionAssert.AreEqual(oldResult, search.Result, "cùng chuỗi phím");
            string line = $"{label}: {(found ? "tới" : "không tới: " + search.Failure)}; TRƯỚC (một tick, bản sao phản chiếu): {oldMs} ms, {OldPlanner.Expanded} chỗ nghỉ; " +
                $"SAU: tổng {ms} ms qua {ticks} tick, tick nặng nhất {worst:F2} ms (ngân sách {QuestPathSpec.SearchBudgetMs} ms), {nodes} chỗ nghỉ, {search.Simulated} bước mô phỏng";
            TestContext.WriteLine(line);
            UnityEngine.Debug.Log("[bench] " + line);
            return line;
        }

        [Test]
        public void Bench_M1_spawn_to_Huong_Lao()
        {
            (PlatformBody body, KeyFeed keys) = SpawnServer(M1(), 90, 672);
            Run("M1 (90,672) → Hương Lão", body, keys, NpcPlacement.RecordLeft(352), NpcPlacement.RecordTop(608), out bool found, out _, out _);
            Assert.IsTrue(found);
        }

        [Test]
        public void Bench_M1_unreachable_goal_in_the_sky()
        {
            (PlatformBody body, KeyFeed keys) = SpawnServer(M1(), 90, 672);
            Run("M1 → hộp đích giữa trời", body, keys, 1500, -2000, out bool found, out _, out _);
            Assert.IsFalse(found);
        }

        [Test]
        public void Bench_M9_unreachable_goal_in_the_sky()
        {
            MapLayout m9 = File("M9");
            (PlatformBody body, KeyFeed keys) = Spawn(m9, m9.cols * MapSpec.ClientTile / 2f, 0);
            Run($"M9 ({m9.cols}×{m9.rows} ô) → hộp đích giữa trời", body, keys, 100, -2000, out bool found, out _, out _);
            Assert.IsFalse(found);
        }
    }
}
