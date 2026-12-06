using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Games.Controls;
using Games.Core.Controls;
using Games.Core.Map;
using Games.Core.Net;
using Games.Core.Quest;
using Games.UI.Screens;
using Games.UI.Specs;
using NUnit.Framework;
using UnityEngine;

namespace Games.Tests
{
    /// <summary>
    /// Dấu hỏi Online và "Ấn để tìm đường" (docs/app/quest-pathfind.md). Số mẫu lấy từ REA 05/12
    /// (<c>captures/evidence-questpath-0512/</c>: <c>algo/succ_78_480.out</c>, <c>map/route.out</c>, <c>map/leg_fit.out</c>,
    /// <c>map/arrive_edge.out</c>, <c>targets/a22_mobbox.out</c>).
    /// </summary>
    public class QuestPathTests
    {
        const uint HuongLao = 102;
        const int QuestId = 5, StepIndex = 1;
        const int M1Id = 1;

        // Hương Lão Trần Bá M1: world.toml (336, 576) → chân (352, 608); bản ghi jn = (480, 840) như Frida 30/11.
        static MapPlace HuongLaoPlace() => new MapPlace { type = MapPlace.Npc, id = HuongLao, name = "Hương Lão Trần Bá", x = 352, y = 608 };

        static MapLayout M1()
        {
            TextAsset offline = Resources.Load<TextAsset>(WorldScreenSpec.OfflineMap);
            Assume.That(offline, Is.Not.Null);
            MapData map = MapPacket.Read(offline.bytes);
            Assume.That(map.layout, Is.Not.Null);
            return map.layout;
        }

        // Đồ thị nhỏ: M1 → M3 qua cổng 101001; M3 cần cấp 130 như world.toml.
        static MapGraph SmallGraph() => new MapGraph(new[] { new MapEdge(M1Id, 101001, 3), new MapEdge(3, 101003, M1Id) }, new[] { (M1Id, 0), (3, 130) });

        static List<QuestInfo> Quest(byte kind, uint target, long place, params int[] maps) => new List<QuestInfo>
        {
            new QuestInfo
            {
                Id = QuestId, Name = "Trở về Thanh Khê", Description = "", Step = StepIndex, Progress = 0,
                Steps =
                {
                    new QuestStepInfo { Text = "Đạt cấp độ 2", Need = 1 },
                    new QuestStepInfo { Text = "Nói chuyện với Hương Lão Trần Bá", Need = 1, Place = place, Kind = kind, Target = target, Maps = maps },
                },
            },
        };

        sealed class Rig
        {
            public PlatformBody Body;
            public KeyFeed Keys;
            public HudState State = new HudState();
            public List<MapPlace> Places = new List<MapPlace> { HuongLaoPlace() };
            public List<PathMob> Mobs = new List<PathMob>();
            public List<PathGate> Gates = new List<PathGate>();
            public uint? NearGate;
            public int MapId = M1Id, Level = 1, Scene;
            public MapGraph Graph = SmallGraph();
            public bool SceneReady = true, GateWaiting, Modal;
            public QuestPathDriver Driver;
            public readonly List<string> Toasts = new List<string>();
            public readonly List<MapPlace> Talked = new List<MapPlace>();
            public readonly List<(PathMob mob, bool right)> Selected = new List<(PathMob, bool)>();
            public int GatePresses;
            public readonly List<bool> Labels = new List<bool>();
            public readonly List<int> Pressed = new List<int>();

            public Rig(MapLayout layout, int serverX, int serverY, byte kind = QuestPathSpec.KindNpc, uint target = HuongLao, int[] maps = null)
            {
                (int px, int py) = MapSpawn.FromServerFeet(serverX, serverY);
                (float fx, float fy) = MapSpawn.Feet(px, py);
                Body = PlatformBody.Spawn(layout, fx, fy, new ReturnPose().StartState);
                Keys = new KeyFeed();
                Keys.Down = code =>
                {
                    Pressed.Add(code);
                    Body.KeyDown(code);
                    return false;
                };
                Keys.Up = code => Body.KeyUp(code);
                Body.KeyTableCleared = Keys.Clear;
                for (int i = 0; i < 60; i++) Body.Step();
                WorldScreen.ApplyQuests(State, Quest(kind, target, HuongLao, maps ?? new[] { M1Id }));
                Driver = new QuestPathDriver
                {
                    Keys = Keys, Body = () => Body, Snapshot = Snapshot,
                    Toast = Toasts.Add, Talk = Talked.Add, SelectMob = (m, right) => Selected.Add((m, right)), PressGate = () => GatePresses++,
                    Label = on =>
                    {
                        State.Quest.PathFinding = on;
                        Labels.Add(on);
                    },
                };
            }

            QuestPathInput Snapshot()
            {
                QuestState.QuestStep st = State.Quest.CurrentStep;
                return new QuestPathInput
                {
                    Body = Body, Feed = Keys, Places = Places, Mobs = Mobs, Gates = Gates, NearGate = NearGate, MapId = MapId, Level = Level,
                    Graph = Graph, QuestId = State.Quest.Id, StepIndex = State.Quest.StepIndex, Kind = st?.Kind ?? 0, Target = st?.Target ?? -1,
                    Maps = st?.Maps ?? Array.Empty<int>(), Scene = Scene, SceneReady = SceneReady, GateWaiting = GateWaiting, Modal = Modal,
                };
            }

            /// <summary>Như WorldScreen: pha Input (Frame) rồi một tick (Tick + bước nhân vật + dò cổng như MapView.FindGate).</summary>
            public bool Run(int maxTicks, Action<int> each = null)
            {
                for (int t = 0; t < maxTicks; t++)
                {
                    if (!Driver.Frame() && !Driver.Path.Active) return true;
                    Driver.Tick();
                    if (!Driver.Path.Active) return true;
                    Body.Step();
                    float left = Body.X - PhysicsSpec.Width / 2, top = Body.Y - PhysicsSpec.Height;
                    NearGate = null;
                    foreach (PathGate g in Gates)
                        if (PortalPlacement.Touches(g.Record, left, top)) NearGate = g.Id;
                    each?.Invoke(t);
                }
                return false;
            }
        }

        /// <summary>Quests kiểu cũ (mỗi bước <c>str nội dung, u32 cần</c>), viết tay như server trước 03/12.</summary>
        static byte[] OldQuestsPayload() => new PacketWriter().U16(1)
            .U32(QuestId).Str("Trở về Thanh Khê").Str("").U8(StepIndex).U32(0).U8(2)
            .Str("Đạt cấp độ 2").U32(1)
            .Str("Nói chuyện với Hương Lão Trần Bá").U32(1)
            .ToArray();

        // ---------- Gói ----------

        [Test]
        public void Quests_keeps_the_old_layout_and_QuestGoals_carries_place_kind_and_target()
        {
            byte[] old = OldQuestsPayload();
            List<QuestInfo> got = WorldMessages.Quests(old);
            CollectionAssert.AreEqual(old, WorldMessages.Quests(got), "Quests giữ nguyên bố cục cũ (client cũ đọc được)");
            Assert.AreEqual((-1L, (byte)0), (got[0].Steps[1].Place, got[0].Steps[1].Kind), "chưa có QuestGoals: không dấu hỏi");

            byte[] goals = WorldMessages.QuestGoals(Quest(QuestPathSpec.KindNpc, HuongLao, HuongLao));
            Dictionary<uint, QuestStepInfo[]> map = WorldMessages.QuestGoals(goals);
            CollectionAssert.AreEqual(goals, WorldMessages.QuestGoals(Quest(QuestPathSpec.KindNpc, HuongLao, HuongLao)));
            WorldMessages.ApplyGoals(got, map);
            QuestStepInfo talk = got[0].Steps[1], level = got[0].Steps[0];
            Assert.AreEqual((102L, (byte)1, 102u), (talk.Place, talk.Kind, talk.Target), "bước nói chuyện");
            Assert.AreEqual((-1L, (byte)0, QuestStepInfo.NoPlace), (level.Place, level.Kind, level.Target), "bước không có NPC: ffffffff như npcId −1 của s2c/39");

            WorldMessages.ApplyGoals(got, new Dictionary<uint, QuestStepInfo[]>());
            Assert.AreEqual((-1L, (byte)0), (talk.Place, talk.Kind), "nhiệm vụ không có trong goals: về −1 / 0");
        }

        [Test]
        public void An_old_client_ignores_QuestGoals_QuestMaps_and_MapGraph_without_breaking_the_quest_panel()
        {
            // Client cũ chỉ đăng ký Quests (bố cục cũ): gói mới vào Unhandled, không lỗi, Quests vẫn đọc tới End().
            var router = new PacketRouter();
            var unhandled = new List<int>();
            var failed = new List<Exception>();
            List<QuestInfo> read = null;
            router.Unhandled += f => unhandled.Add(f.Opcode);
            router.Failed += (f, e) => failed.Add(e);
            router.On(Opcodes.S2C.Quests, f => read = WorldMessages.Quests(f.Payload));
            router.Dispatch(new Frame(Opcodes.S2C.Quests, OldQuestsPayload()));
            router.Dispatch(new Frame(Opcodes.S2C.QuestGoals, WorldMessages.QuestGoals(Quest(QuestPathSpec.KindNpc, HuongLao, HuongLao))));
            router.Dispatch(new Frame(Opcodes.S2C.QuestMaps, WorldMessages.QuestMaps(Quest(QuestPathSpec.KindNpc, HuongLao, HuongLao, M1Id))));
            router.Dispatch(new Frame(Opcodes.S2C.MapGraph, SmallGraph().Write()));
            CollectionAssert.AreEqual(new[] { Opcodes.S2C.QuestGoals, Opcodes.S2C.QuestMaps, Opcodes.S2C.MapGraph }, unhandled);
            CollectionAssert.IsEmpty(failed);
            Assert.AreEqual(2, read[0].Steps.Count);
        }

        [Test]
        public void Remote_world_merges_QuestGoals_sent_after_or_before_Quests()
        {
            byte[] goals = WorldMessages.QuestGoals(Quest(QuestPathSpec.KindNpc, HuongLao, HuongLao));

            // Thứ tự của server: Quests rồi QuestGoals.
            var router = new PacketRouter();
            var world = new RemoteWorld(router, (op, payload) => true);
            int changed = 0;
            world.QuestsChanged += _ => changed++;
            router.Dispatch(new Frame(Opcodes.S2C.Quests, OldQuestsPayload()));
            Assert.AreEqual(-1, world.Quests[0].Steps[1].Place, "chưa có goals");
            router.Dispatch(new Frame(Opcodes.S2C.QuestGoals, goals));
            Assert.AreEqual((102L, (byte)1, 102u), (world.Quests[0].Steps[1].Place, world.Quests[0].Steps[1].Kind, world.Quests[0].Steps[1].Target));
            Assert.AreEqual(2, changed, "goals tới sau thì báo lại để HUD vẽ dấu hỏi");
            var s = new HudState();
            WorldScreen.ApplyQuests(s, world.Quests);
            Assert.AreEqual(102, s.Quest.Target);

            // Quests mới (tiến độ đổi) vẫn giữ goals đã có.
            router.Dispatch(new Frame(Opcodes.S2C.Quests, OldQuestsPayload()));
            Assert.AreEqual(102, world.Quests[0].Steps[1].Place);

            // Goals tới trước Quests.
            var router2 = new PacketRouter();
            var world2 = new RemoteWorld(router2, (op, payload) => true);
            router2.Dispatch(new Frame(Opcodes.S2C.QuestGoals, goals));
            router2.Dispatch(new Frame(Opcodes.S2C.Quests, OldQuestsPayload()));
            Assert.AreEqual(102, world2.Quests[0].Steps[1].Place);

            // Mất kết nối: quên goals.
            world2.Reset();
            router2.Dispatch(new Frame(Opcodes.S2C.Quests, OldQuestsPayload()));
            Assert.AreEqual(-1, world2.Quests[0].Steps[1].Place);
        }

        [Test]
        public void Remote_world_keeps_QuestMaps_and_MapGraph_and_forgets_them_on_reset()
        {
            var router = new PacketRouter();
            var world = new RemoteWorld(router, (op, payload) => true);
            Assert.IsTrue(world.Graph.Empty, "server cũ không gửi MapGraph: đồ thị rỗng (sqf.a)");
            router.Dispatch(new Frame(Opcodes.S2C.QuestMaps, WorldMessages.QuestMaps(Quest(QuestPathSpec.KindNpc, HuongLao, HuongLao, M1Id, 3))));
            router.Dispatch(new Frame(Opcodes.S2C.Quests, OldQuestsPayload()));
            CollectionAssert.AreEqual(new[] { M1Id, 3 }, world.Quests[0].Steps[1].Maps, "bản đồ tới trước Quests vẫn gộp");
            CollectionAssert.IsEmpty(world.Quests[0].Steps[0].Maps);
            var s = new HudState();
            WorldScreen.ApplyQuests(s, world.Quests);
            CollectionAssert.AreEqual(new[] { M1Id, 3 }, s.Quest.CurrentStep.Maps);

            router.Dispatch(new Frame(Opcodes.S2C.MapGraph, SmallGraph().Write()));
            Assert.AreEqual(2, world.Graph.Edges.Count);
            Assert.AreEqual(130, world.Graph.Level(3));
            Assert.AreEqual(0, world.Graph.Level(77), "sqf.d: không có dòng thì 0");
            Assert.AreEqual(3, world.Graph.To(M1Id, 101001));
            Assert.AreEqual(-1, world.Graph.To(M1Id, 5));

            world.Reset();
            Assert.IsTrue(world.Graph.Empty);
            router.Dispatch(new Frame(Opcodes.S2C.Quests, OldQuestsPayload()));
            CollectionAssert.IsEmpty(world.Quests[0].Steps[1].Maps);
        }

        [Test]
        public void Online_quest_step_place_becomes_the_question_mark_target()
        {
            var s = new HudState();
            WorldScreen.ApplyQuests(s, Quest(QuestPathSpec.KindNpc, HuongLao, HuongLao));
            Assert.AreEqual(102, s.Quest.Target, "sqmj.a() = f[h].e = mã chỗ của NPC trong bước đang làm");
            Assert.AreEqual((QuestPathSpec.KindNpc, 102L), (s.Quest.CurrentStep.Kind, s.Quest.CurrentStep.Target));
            WorldScreen.ApplyQuests(s, new List<QuestInfo>());
            Assert.AreEqual(-1, s.Quest.Target, "không có nhiệm vụ");
        }

        // ---------- Qua bản đồ (sqh) ----------

        // s2c/1274 thật của MT1 (captures/evidence-questpath-0512/map/s2c1274.json): 54 cạnh (đi, cổng, đến), 29 cấp; bản đồ là chỉ số
        // từ 0 như game gốc.
        static readonly int[] Mt1Edges =
        {
            0, 1010, 2, 0, 1013, 4, 0, 1015, 1, 1, 1013, 4, 1, 1014, 0, 1, 1017, 5, 1, 1024, 24, 2, 1014, 0, 3, 1020, 9, 3, 1024, 24, 3, 1017, 5,
            3, 1018, 6, 4, 1017, 5, 4, 1011, 7, 4, 1014, 0, 4, 1015, 1, 5, 1013, 4, 5, 1015, 1, 5, 1016, 3, 5, 1018, 6, 6, 1017, 5, 6, 1021, 10,
            6, 1016, 3, 7, 1019, 8, 7, 1020, 9, 7, 1013, 4, 8, 1011, 7, 8, 1012, 12, 9, 1011, 7, 9, 1012, 12, 9, 1016, 3, 9, 1021, 10, 9, 1022, 11,
            10, 1018, 6, 10, 1020, 9, 11, 1020, 9, 11, 1012, 12, 12, 1019, 8, 12, 1023, 13, 12, 1020, 9, 12, 1022, 11, 13, 1012, 12, 14, 1000, 17,
            14, 1001, 18, 14, 1002, 19, 14, 1003, 20, 14, 1006, 23, 17, 17, 14, 18, 18, 14, 19, 19, 14, 20, 20, 14, 23, 23, 14, 24, 1016, 3, 24, 1015, 1,
        };

        static readonly int[] Mt1Levels =
        {
            0, 0, 1, 10, 2, 130, 3, 20, 4, 40, 5, 110, 6, 100, 7, 50, 8, 120, 9, 30, 10, 70, 11, 80, 12, 60, 13, 90, 14, 30, 15, 10000, 16, 10000,
            17, 30, 18, 30, 19, 30, 20, 30, 21, 30, 22, 30, 23, 30, 24, 20, 25, 0, 26, 20, 27, 20, 28, 30,
        };

        static MapGraph Mt1()
        {
            var edges = new List<MapEdge>();
            for (int i = 0; i < Mt1Edges.Length; i += 3) edges.Add(new MapEdge(Mt1Edges[i], (uint)Mt1Edges[i + 1], Mt1Edges[i + 2]));
            var levels = new List<(int, int)>();
            for (int i = 0; i < Mt1Levels.Length; i += 2) levels.Add((Mt1Levels[i], Mt1Levels[i + 1]));
            return new MapGraph(edges, levels);
        }

        // map/route.out (36 ca): cấp, đích, đang đứng → cổng, bản đồ kế, đích tới (−1 = đã ở đích; −2 = không có chặng), b (chỉ bỏ luật cấp mới tới).
        static readonly (int level, int[] targets, int cur, int portal, int next, int target, int blocked)[] RouteCases =
        {
            (50, new[] { 0 }, 0, -1, -1, -1, 0), (50, new[] { 2 }, 0, -2, -2, -2, 1), (50, new[] { 4 }, 0, 1013, 4, 4, 0),
            (50, new[] { 7 }, 0, 1013, 4, 7, 0), (150, new[] { 8 }, 0, 1013, 4, 8, 0), (50, new[] { 8 }, 0, -2, -2, -2, 1),
            (150, new[] { 2 }, 0, 1010, 2, 2, 0), (5, new[] { 1 }, 0, -2, -2, -2, 1), (5, new[] { 4 }, 0, -2, -2, -2, 1),
            (30, new[] { 4 }, 0, -2, -2, -2, 1), (40, new[] { 4 }, 0, 1013, 4, 4, 0), (39, new[] { 4 }, 0, -2, -2, -2, 1),
            (150, new[] { 17 }, 0, -2, -2, -2, 0), (150, new[] { 21 }, 0, -2, -2, -2, 0), (150, new[] { 15 }, 0, -2, -2, -2, 0),
            (150, new[] { 99 }, 0, -2, -2, -2, 0), (150, new[] { 13 }, 0, 1013, 4, 13, 0), (150, new[] { 13 }, 23, -2, -2, -2, 0),
            (150, new[] { 0 }, 17, -2, -2, -2, 0), (150, new[] { 4, 9 }, 0, 1013, 4, 4, 0), (150, new[] { 9, 4 }, 0, 1013, 4, 4, 0),
            (150, new[] { 12, 1 }, 0, 1015, 1, 1, 0), (150, new int[0], 0, -2, -2, -2, 0), (150, new[] { 8 }, 12, 1019, 8, 8, 0),
            (100, new[] { 8 }, 0, -2, -2, -2, 1), (100, new[] { 6 }, 0, 1015, 1, 6, 0), (20, new[] { 3 }, 0, 1015, 1, 3, 0),
            (19, new[] { 3 }, 0, -2, -2, -2, 1), (150, new[] { 3 }, 0, 1013, 4, 3, 0), (150, new[] { 6 }, 0, 1013, 4, 6, 0),
            (150, new[] { 21 }, 21, -1, -1, -1, 0), (150, new[] { 0 }, 21, -2, -2, -2, 0), (150, new[] { 0 }, 99, -2, -2, -2, 0),
            (0, new[] { 24 }, 0, -2, -2, -2, 1), (10, new[] { 24 }, 0, -2, -2, -2, 1), (20, new[] { 24 }, 0, 1015, 1, 24, 0),
        };

        [Test]
        public void Map_route_matches_the_36_emulated_cases_on_the_real_MT1_graph()
        {
            MapGraph g = Mt1();
            Assert.AreEqual((54, 29), (g.Edges.Count, g.Levels.Count));
            foreach ((int level, int[] targets, int cur, int portal, int next, int target, int blocked) in RouteCases)
            {
                string label = $"cấp {level}, đích [{string.Join(",", targets)}], đứng {cur}";
                MapRouteResult r = MapRoute.Find(g, cur, targets, level);
                if (portal == -2)
                {
                    Assert.IsNull(r.Leg, label);
                    Assert.AreEqual(blocked == 1, r.LevelBlocked, label + ": sqj.b");
                    continue;
                }
                Assert.IsNotNull(r.Leg, label);
                MapLeg leg = r.Leg.Value;
                if (portal == -1) Assert.IsTrue(leg.IsOnMap, label + ": đã ở đích (sqi.a)");
                else Assert.AreEqual(((uint)portal, next, target), (leg.Portal, leg.Next, leg.Target), label);
                Assert.IsFalse(r.LevelBlocked, label);
            }
        }

        /// <summary>
        /// Đồ thị cổng của server (game-server/data/world.toml, như gói MapGraph: cổng <c>kind = "map"</c>, cấp của bản đồ đến =
        /// <c>min_level</c> của cổng): chuỗi nhiệm vụ 63–80 tới được M16 Thiên Môn, M17 Mẫu Sơn từ M3 và M25 (Lê Viễn) qua cổng thật
        /// Cổ Phong ↔ Thiên Môn ↔ Mẫu Sơn. Không thấy world.toml (mirror không có <c>GAME_DATA</c>) thì bỏ qua.
        /// </summary>
        [Test]
        public void Map_route_reaches_thien_mon_and_mau_son_on_the_server_graph()
        {
            WorldHints w = WorldHints.Load();
            var edges = w.Portals.Where(p => p.ToMap > 0).Select(p => new MapEdge(p.Map, p.Id, p.ToMap)).ToList();
            var levels = w.Portals.Where(p => p.ToMap > 0).GroupBy(p => p.ToMap).Select(g => (g.Key, g.Max(p => p.MinLevel))).ToList();
            var graph = new MapGraph(edges, levels);

            MapRouteResult fromKoPhong = MapRoute.Find(graph, 3, new[] { 16 }, 150);
            Assert.IsNotNull(fromKoPhong.Leg);
            Assert.AreEqual((102503u, 16, 16), (fromKoPhong.Leg.Value.Portal, fromKoPhong.Leg.Value.Next, fromKoPhong.Leg.Value.Target));
            MapRouteResult fromLeVien = MapRoute.Find(graph, 25, new[] { 16 }, 150);
            Assert.IsNotNull(fromLeVien.Leg, "M25 → … → M3 → M16");
            Assert.IsNotNull(MapRoute.Find(graph, 25, new[] { 17 }, 170).Leg, "M25 → … → M16 → M17");
            MapRouteResult down = MapRoute.Find(graph, 16, new[] { 17 }, 170);
            Assert.AreEqual((102616u, 17), (down.Leg.Value.Portal, down.Leg.Value.Next));
            MapRouteResult low = MapRoute.Find(graph, 3, new[] { 16 }, 149);
            Assert.IsNull(low.Leg);
            Assert.IsTrue(low.LevelBlocked, "Chưa đủ cấp để tới bản đồ này");
        }

        [Test]
        public void Map_graph_round_trips_and_reads_the_first_matching_row()
        {
            var g = new MapGraph(new[] { new MapEdge(1, 7, 2), new MapEdge(1, 7, 3) }, new[] { (2, 10), (2, 99) });
            MapGraph back = MapGraph.Read(g.Write());
            CollectionAssert.AreEqual(g.Edges, back.Edges);
            CollectionAssert.AreEqual(g.Levels, back.Levels);
            Assert.AreEqual(2, back.To(1, 7), "sqf.a(đi, cổng): cạnh đầu khớp");
            Assert.AreEqual(10, back.Level(2), "sqf.d: dòng đầu khớp");
            Assert.IsTrue(MapGraph.Read(MapGraph.None.Write()).Empty);
        }

        // ---------- Hộp đích ----------

        [Test]
        public void Goal_and_arrival_boxes_follow_the_binary()
        {
            var layout = new MapLayout { rows = 40, cols = 40, tiles = new byte[1600], types = new byte[1600], extra = new byte[1600] };
            // Hộp nhân vật 25 × 48: trái = X − 12,5, đỉnh = Y − 48.
            PlatformBody At(float left, float top) => new PlatformBody(layout, left + PhysicsSpec.Width / 2, top + PhysicsSpec.Height);
            Assert.IsTrue(QuestPath.InGoal(At(480, 840), 480, 840));
            Assert.IsTrue(QuestPath.InGoal(At(480 + 48, 840 + 34), 480, 840), "≤ 48 / ≤ 34 (sqe.a(IIIIII))");
            Assert.IsFalse(QuestPath.InGoal(At(480 + 49, 840), 480, 840));
            Assert.IsFalse(QuestPath.InGoal(At(480, 840 + 35), 480, 840));
            Assert.IsTrue(QuestPath.Arrived(At(480 + 59, 840 + 39), 480, 840), "< 60 / < 40 (sqe.b(IIII))");
            Assert.IsFalse(QuestPath.Arrived(At(480 + 60, 840), 480, 840));
            Assert.IsFalse(QuestPath.Arrived(At(480, 840 + 40), 480, 840));
        }

        [Test]
        public void Mob_box_matches_the_device_numbers()
        {
            // targets/a22_mobbox.out, nhánh máy (sqjp.b() = 48, n.c = 39, rộng nhân vật 25).
            Assert.AreEqual(new PathGoal(1020, 840, 59, 24), QuestPath.MobBox(1000, 800, 40, 40));
            Assert.AreEqual(new PathGoal(1028, 860, 67, 24), QuestPath.MobBox(1000, 800, 57, 60));
            PathGoal box = QuestPath.MobBox(1000, 800, 40, 40);
            Assert.IsTrue(box.Contains(1079, 864), "|giữa − a| ≤ c và |đáy − b| ≤ d");
            Assert.IsFalse(box.Contains(1080, 864));
            Assert.IsFalse(box.Contains(1079, 865));
        }

        [Test]
        public void Gate_leg_box_matches_the_emulated_cases()
        {
            // map/leg.out, leg_fit.out (nhân vật 25 × 48).
            Assert.AreEqual(new PathGoal(51, 528, 30, 42), QuestPath.GateBox((27, 480, 48, 48)));
            Assert.AreEqual(new PathGoal(7440, 1008, 30, 42), QuestPath.GateBox((7416, 960, 48, 48)));
            Assert.AreEqual(new PathGoal(0, 1008, 54, 42), QuestPath.GateBox((-48, 960, 96, 48)));
            Assert.AreEqual(new PathGoal(110, 229, 16, 23), QuestPath.GateBox((100, 200, 20, 10)));
            Assert.AreEqual(new PathGoal(105, 264, 11, 58), QuestPath.GateBox((100, 200, 10, 80)));
        }

        [Test]
        public void Nearest_mob_uses_dx2_plus_4dy2_type_and_blacklist()
        {
            // Điểm quái = (trái + rộng/2, đỉnh + cao); nhân vật (100, 500).
            var mobs = new List<PathMob>
            {
                new PathMob(0, 11, 7, 180, 460, 40, 40), // dx 100, dy 0 → 10 000
                new PathMob(1, 12, 7, 80, 400, 40, 60), // dx 0, dy −40 → 6 400
                new PathMob(2, 13, 9, 80, 460, 40, 40), // loại khác, gần nhất
                new PathMob(3, 14, 7, 80, 360, 40, 100), // cùng 6 400 với con 1: giữ con trước
            };
            Assert.AreEqual(1, QuestPath.Nearest(mobs, 7, 100, 500), "dy nhân 4: con lệch dọc 40 vẫn gần hơn con lệch ngang 100");
            Assert.AreEqual(2, QuestPath.Nearest(mobs, 9, 100, 500));
            Assert.AreEqual(-1, QuestPath.Nearest(mobs, 5, 100, 500), "không có loại đó");
            Assert.AreEqual(3, QuestPath.Nearest(mobs, 7, 100, 500, new HashSet<long> { 12 }), "danh sách đen A");
            Assert.AreEqual(0, QuestPath.Nearest(mobs, 7, 100, 500, new HashSet<long> { 12, 14 }));
        }

        // ---------- Tìm đường (sql) ----------

        static PlatformBody StandAt(MapLayout layout, int left, int top) =>
            new PlatformBody(layout, left + PhysicsSpec.Width / 2, top + PhysicsSpec.Height);

        // Thân đứng đã quay phải (cờ hướng = phải, như sqw.f = 8 của giả lập t7_succ.py): bấm phải một tick (đứng → chạy, tick đầu
        // chưa dời) rồi nhả (chạy → đứng), x không đổi.
        static PlatformBody StandFacingRight(MapLayout layout, int left, int top)
        {
            PlatformBody b = StandAt(layout, left, top);
            var keys = new KeyFeed
            {
                Down = code =>
                {
                    b.KeyDown(code);
                    return false;
                },
                Up = b.KeyUp,
            };
            b.KeyTableCleared = keys.Clear;
            keys.Stick(StickSpec.Right);
            b.Step();
            keys.Stick(0);
            b.Step();
            Assert.AreEqual((MoveState.Stand, left), (b.State, PathBody.Left(b)), "quay phải tại chỗ");
            return b;
        }

        [Test]
        public void Successors_from_78_480_on_M1_match_the_emulated_set()
        {
            PlatformBody b = StandFacingRight(M1(), 78, 480);
            Assert.AreEqual((11, 1), (PathBody.Row(PathBody.Key(b)), PathBody.Col(PathBody.Key(b))), "khoá (đáy/48, giữa/48) = (528/48, 90/48)");
            List<PathStep> got = new PathGraphs().Successors(b);
            string dump = string.Join("\n", got.Select(s => $"{s.Action}({s.Dir},{s.Hold}) → ({PathBody.Row(s.LandKey)},{PathBody.Col(s.LandKey)}) c={s.Cost} d={s.TakeoffX}"));
            TestContext.WriteLine(dump);
            // algo/succ_78_480.out: (thao tác, hướng, giữ, hàng, cột, chi phí, chỗ nhún).
            var want = new[]
            {
                (PathAction.Walk, -1, 0, 11, 0, 6, 90), (PathAction.Walk, 1, 0, 11, 2, 3, 90),
                (PathAction.Jump, 1, 5, 11, 3, 41, 90), (PathAction.Jump, 1, 8, 9, 4, 37, 90), (PathAction.Jump, 1, 12, 9, 5, 37, 90),
                (PathAction.Jump, 1, 99, 8, 7, 35, 90), (PathAction.Jump, 1, 99, 8, 6, 40, 51),
            };
            var have = got.Select(s => (s.Action, s.Dir, s.Hold, PathBody.Row(s.LandKey), PathBody.Col(s.LandKey), s.Cost, s.TakeoffX)).ToList();
            CollectionAssert.AreEquivalent(want, have, dump);
        }

        [Test]
        public void Walk_cost_is_ceil_dx_over_run_speed_not_ticks()
        {
            Assert.AreEqual(3, PathBody.WalkCost(90, 120, 13), "dx 30 → 3");
            Assert.AreEqual(6, PathBody.WalkCost(90, 24, 13), "dx 66 → 6");
            Assert.AreEqual(6, PathBody.WalkCost(90, 168, 13), "dx 78 → 6 (đi mất 8 tick)");
            Assert.AreEqual(0, PathBody.WalkCost(90, 90, 13));
        }

        [Test]
        public void Search_cap_runs_the_goal_test_and_the_near_goal_walk_before_counting()
        {
            MapLayout m1 = M1();
            PlatformBody b = StandAt(m1, 78, 480);
            // Đích cách 90 px trên cùng nền: |dx| ≤ 96 + 8 nên lối tắt ĐI thẳng chạy trên nút vừa lấy, cả khi giới hạn là 0.
            var near = new PathGoal(180, 528, 8, 8);
            var info = new PathSearchInfo();
            List<PathStep> path = PathPlanner.Find(new PathGraphs(), b, null, near, info, maxNodes: 0);
            Assert.IsNotNull(path, "cap6002: nút lấy sau giới hạn vẫn được thử ĐI thẳng tới đích");
            Assert.AreEqual(1, path.Count);
            Assert.AreEqual(PathAction.Walk, path[0].Action);
            Assert.AreEqual(0, info.Expanded, "chưa mở rộng nút nào");

            // Xa hơn 96 + 8: không có lối tắt, giới hạn 0 thì trả null.
            var far = new PathGoal(300, 528, 8, 8);
            var cut = new PathSearchInfo();
            Assert.IsNull(PathPlanner.Find(new PathGraphs(), b, null, far, cut, maxNodes: 0));
            StringAssert.Contains("0", cut.Failure);
            Assert.AreEqual(1, cut.Expanded, "bộ đếm so sau khi thử đích của nút vừa lấy");
            // Không giới hạn: các bước ĐI liền nhau gộp làm một (sql.a10).
            List<PathStep> walk = PathPlanner.Find(new PathGraphs(), b, null, far);
            Assert.IsNotNull(walk);
            Assert.IsTrue(walk.All(s => s.Action == PathAction.Walk) ? walk.Count == 1 : walk.Count >= 1, string.Join(", ", walk));
        }

        // docs/app/quest-pathfind.md#bay-khi-đeo-cánh
        [Test]
        public void Winged_hero_finds_and_flies_a_route_down_to_a_goal_on_the_floor()
        {
            const int rows = 8, cols = 30;
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[6 * cols + c] = 27;
            var layout = new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
            PlatformBody b = PlatformBody.Spawn(layout, 200, 2 * MapSpec.ClientTile, MoveState.Stand);
            b.Flying = true;
            var feed = new KeyFeed { Down = code => { b.KeyDown(code); return false; }, Up = b.KeyUp };
            b.KeyTableCleared = feed.Clear;
            for (int i = 0; i < 5; i++) b.Step();
            var goal = new PathGoal(900, 6 * (int)MapSpec.ClientTile, 30, 10);
            List<PathStep> path = PathPlanner.Find(new PathGraphs(), b, feed, goal);
            Assert.IsNotNull(path, "trước 06/12: thân đeo cánh không có bước nào xuống được");
            Assert.IsTrue(path.Any(s => s.Action == PathAction.Fly));
            var follow = new PathFollower(path);
            for (int t = 0; t < 2000; t++)
            {
                PathFollower.Status st = follow.Tick(b, out int mask);
                Assert.AreNotEqual(PathFollower.Status.Failed, st, follow.Failure);
                if (st == PathFollower.Status.Finished) break;
                feed.Stick(mask);
                b.Step();
            }
            feed.Stick(0);
            b.Step();
            Assert.IsTrue(goal.Contains(b), $"tới đích: {b.X},{b.Y}");
        }

        // docs/app/quest-pathfind.md#bay-liền-không-khựng: trước sửa mỗi ô 48 px dời 3–4 tick rồi đứng 2 tick, đường lượn lên xuống.
        [Test]
        public void Winged_hero_flies_a_straight_line_without_stopping_at_each_cell()
        {
            const int rows = 8, cols = 30;
            byte[] types = new byte[rows * cols];
            for (int i = 0; i < types.Length; i++) types[i] = 15;
            for (int c = 0; c < cols; c++) types[6 * cols + c] = 27;
            var layout = new MapLayout { tileset = 1, rows = rows, cols = cols, tiles = new byte[rows * cols], types = types, extra = new byte[rows * cols] };
            PlatformBody b = PlatformBody.Spawn(layout, 200, 3 * MapSpec.ClientTile, MoveState.Stand);
            b.Flying = true;
            var feed = new KeyFeed { Down = code => { b.KeyDown(code); return false; }, Up = b.KeyUp };
            b.KeyTableCleared = feed.Clear;
            for (int i = 0; i < 5; i++) b.Step();
            Assert.AreEqual(3 * MapSpec.ClientTile, b.Y, "lơ lửng giữa trời");
            var goal = new PathGoal(1100, 3 * (int)MapSpec.ClientTile, 30, 10);
            List<PathStep> path = PathPlanner.Find(new PathGraphs(), b, feed, goal);
            Assert.IsNotNull(path, "trước sửa: thân giữ của các khoá gần đích tới bằng đường lượn, lệch hàng, không vào hộp đích");
            string dump = string.Join(", ", path);
            Assert.Greater(path.Count(s => s.Action == PathAction.Fly), 10, dump);
            Assert.IsTrue(path.All(s => s.Action != PathAction.Fly || s.Rise == 0), "cùng số tick thì bay thẳng, không lượn lên xuống: " + dump);

            var follow = new PathFollower(path);
            int moved = 0, pause = 0, stops = 0;
            for (int t = 0; t < 2000; t++)
            {
                PathFollower.Status st = follow.Tick(b, out int mask);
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
                // Tick đứng rồi lại dời là khựng giữa đường; tick thả cần ở cuối đường thì không tính.
                stops += pause;
                pause = 0;
            }
            Assert.AreEqual(0, stops, "trước sửa: đứng 2 tick ở mỗi ô");
            Assert.IsTrue(goal.Contains(b), $"tới đích: {b.X},{b.Y}");
        }

        [Test]
        public void Walks_merge_only_on_one_floor()
        {
            var right = new PathStep { Action = PathAction.Walk, Dir = 1, TakeoffX = 0, TargetX = 48, StartBottom = 96, EndBottom = 96, EndX = 48 };
            var drop = new PathStep { Action = PathAction.Walk, Dir = 1, TakeoffX = 48, TargetX = 96, StartBottom = 96, EndBottom = 144, EndX = 96 };
            var back = new PathStep { Action = PathAction.Walk, Dir = -1, TakeoffX = 96, TargetX = 48, StartBottom = 144, EndBottom = 144, EndX = 48 };
            Assert.AreEqual(3, PathPlanner.Merge(new List<PathStep> { right, drop, back }).Count, "rơi xuống tầng dưới thì không gộp qua chỗ rơi");
            var more = new PathStep { Action = PathAction.Walk, Dir = 1, TakeoffX = 48, TargetX = 96, StartBottom = 96, EndBottom = 96, EndX = 96 };
            var turn = new PathStep { Action = PathAction.Walk, Dir = -1, TakeoffX = 96, TargetX = 72, StartBottom = 96, EndBottom = 96, EndX = 72 };
            List<PathStep> flat = PathPlanner.Merge(new List<PathStep> { right, more, turn });
            Assert.AreEqual(1, flat.Count, "cùng mặt nền (kể cả quay lại) thì gộp như sql.a10");
            Assert.AreEqual(72, flat[0].TargetX);
        }

        [Test]
        public void Step_runner_fail_rules()
        {
            MapLayout m1 = M1();
            // NHẢY: lúc bắt đầu không đứng trên đất (trạng thái ∉ {0, 1, 7}) là hỏng ngay.
            var air = StandAt(m1, 78, 300);
            air.State = MoveState.Fall;
            Assert.AreEqual(StepRunner.Status.Failed, StepRunner.Jump(1, 5).Tick(air, out int mask));
            Assert.AreEqual(0, mask);
            // LEO: 5 tick chưa bám thang là hỏng.
            PlatformBody b = StandAt(m1, 78, 480);
            StepRunner climb = StepRunner.Climb(-1);
            StepRunner.Status s = StepRunner.Status.Running;
            int ticks = 0;
            var feed = new KeyFeed { Down = code => { b.KeyDown(code); return false; }, Up = b.KeyUp };
            while ((s = climb.Tick(b, out int m)) == StepRunner.Status.Running && ticks < 50)
            {
                feed.Stick(m);
                b.Step();
                ticks++;
            }
            Assert.AreEqual(StepRunner.Status.Failed, s);
            Assert.LessOrEqual(ticks, PathPlannerSpec.ClimbGrabTicks + 1);
            // Khoá chạm đất: cùng hàng, lệch cột ≤ 1 (sqy.a(II)).
            int key = PathBody.Key(90, 528);
            Assert.IsTrue(PathBody.LandMatches(key, PathBody.Key(90 + 48, 528)));
            Assert.IsFalse(PathBody.LandMatches(key, PathBody.Key(90 + 96, 528)));
            Assert.IsFalse(PathBody.LandMatches(key, PathBody.Key(90, 528 + 48)));
        }

        [Test]
        public void Follower_fails_on_a_wrong_landing_key()
        {
            PlatformBody b = StandAt(M1(), 78, 480);
            var feed = new KeyFeed { Down = code => { b.KeyDown(code); return false; }, Up = b.KeyUp };
            b.KeyTableCleared = feed.Clear;
            // ĐI tới cột 2 nhưng ghi khoá chạm đất ở hàng 9: hết bước thì so khoá, sai là hỏng.
            var wrong = new PathStep { Action = PathAction.Walk, Dir = 1, TargetX = 120, TakeoffX = 90, StartBottom = 528, LandKey = PathBody.Key(120, 9 * 48) };
            var f = new PathFollower(new[] { wrong });
            PathFollower.Status s;
            int t = 0;
            while ((s = f.Tick(b, out int mask)) == PathFollower.Status.Running && t++ < 100)
            {
                feed.Stick(mask);
                b.Step();
            }
            Assert.AreEqual(PathFollower.Status.Failed, s, f.Failure);

            PlatformBody c = StandAt(M1(), 78, 480);
            var feed2 = new KeyFeed { Down = code => { c.KeyDown(code); return false; }, Up = c.KeyUp };
            var right = new PathStep { Action = PathAction.Walk, Dir = 1, TargetX = 120, TakeoffX = 90, StartBottom = 528, LandKey = PathBody.Key(120, 528) };
            var g = new PathFollower(new[] { right });
            t = 0;
            while ((s = g.Tick(c, out int mask)) == PathFollower.Status.Running && t++ < 100)
            {
                feed2.Stick(mask);
                c.Step();
            }
            Assert.AreEqual(PathFollower.Status.Finished, s, g.Failure);
        }

        // ---------- Bắt đầu, đi, dừng ----------

        [Test]
        public void Walks_from_the_spawn_to_Huong_Lao_on_M1_through_the_key_feed_and_talks()
        {
            var r = new Rig(M1(), 90, 672);
            r.Driver.Toggle();
            Assert.IsTrue(r.Driver.Path.Active);
            Assert.AreEqual(new[] { true }, r.Labels.ToArray(), "\"Đang tìm đường...\"");
            CollectionAssert.IsEmpty(r.Toasts);

            // Server (movement::Budget, gói Move mỗi tick 40 ms): ngang 217 đơn vị/s, dọc max(217, 400), trần 1 s + 32.
            double bx = 32, by = 32;
            int lx = RemoteWorld.ToServer(r.Body.X), ly = RemoteWorld.ToServer(r.Body.Y);
            bool done = r.Run(3000, t =>
            {
                bx = Math.Min(bx + 217 * 0.04, 217 + 32);
                by = Math.Min(by + 400 * 0.04, 400 + 32);
                int x = RemoteWorld.ToServer(r.Body.X), y = RemoteWorld.ToServer(r.Body.Y);
                int dx = Math.Abs(x - lx), dy = Math.Abs(y - ly);
                Assert.LessOrEqual(dx, bx, $"tick {t}: ngang quá nhanh, server sẽ kéo về");
                Assert.LessOrEqual(dy, by, $"tick {t}: dọc quá nhanh, server sẽ kéo về");
                bx -= dx;
                by -= dy;
                lx = x;
                ly = y;
            });
            Assert.IsTrue(done, "tới nơi trong 3000 tick");
            Assert.AreEqual(1, r.Talked.Count, "tới nơi thì chọn NPC và nói chuyện (sqir.R())");
            Assert.AreEqual(HuongLao, r.Talked[0].id);
            Assert.IsTrue(QuestPath.Arrived(r.Body, 480, 840), "|trái − jn.d| < 60, |đỉnh − jn.e| < 40");
            Assert.IsFalse(r.Driver.Path.Active);
            Assert.IsFalse(r.State.Quest.PathFinding, "chữ về \"Ấn để tìm đường\"");
            CollectionAssert.IsNotEmpty(r.Pressed, "phím đi qua KeyFeed như cần ảo");
            Assert.AreEqual(0, r.Keys.Bits, "nhả hết phím ảo khi tới");
            CollectionAssert.IsEmpty(r.Toasts);
            Assert.AreEqual(0, r.Driver.Path.Failures, "không lần đi hỏng nào");
        }

        [Test]
        public void Walks_to_the_nearest_mob_selects_it_and_faces_it()
        {
            var r = new Rig(M1(), 90, 672, QuestPathSpec.KindMob, 7);
            // Quái loại 7 đứng chỗ Hương Lão (đáy 888), một con loại khác gần hơn.
            r.Mobs.Add(new PathMob(0, 31, 9, 200, 800, 40, 40));
            r.Mobs.Add(new PathMob(1, 32, 7, 480, 848, 40, 40));
            r.Driver.Toggle();
            Assert.IsTrue(r.Driver.Path.Active);
            Assert.IsTrue(r.Run(3000), "tới trong 3000 tick");
            Assert.AreEqual(1, r.Selected.Count);
            Assert.AreEqual(1, r.Selected[0].mob.Index);
            PathGoal box = QuestPath.MobBox(480, 848, 40, 40);
            Assert.IsTrue(box.Contains(r.Body), "dừng trong hộp quái (c = 59, d = 24)");
            Assert.AreEqual(!(PathBody.CenterX(r.Body) > box.X), r.Selected[0].right, "sqlp.g(giữa > a ? 4 : 8)");
            CollectionAssert.IsEmpty(r.Toasts);
            Assert.IsFalse(r.State.Quest.PathFinding);
        }

        // docs/app/quest-pathfind.md#đích-dời-khi-đang-chạy
        [Test]
        public void Chases_a_walking_mob_without_dropping_the_path_every_tick()
        {
            var r = new Rig(M1(), 90, 672, QuestPathSpec.KindMob, 7);
            int left = 480;
            r.Mobs.Add(new PathMob(0, 32, 7, left, 848, 40, 40));
            float startX = r.Body.X;
            r.Driver.Toggle();
            Assert.IsTrue(r.Driver.Path.Active);
            bool done = r.Run(3000, t =>
            {
                // Quái đi 1 px mỗi tick, quay đầu sau 120 tick: đích dời ở mọi tick.
                left += t / 120 % 2 == 0 ? 1 : -1;
                r.Mobs[0] = new PathMob(0, 32, 7, left, 848, 40, 40);
                if (t == 40) Assert.AreNotEqual(startX, r.Body.X, "trước 06/12: tìm lại mỗi tick khi đang chạy, bấm/nhả phím luân phiên, đứng im");
            });
            Assert.IsTrue(done, "tới quái đang đi trong 3000 tick");
            Assert.AreEqual(1, r.Selected.Count);
            CollectionAssert.IsEmpty(r.Toasts);
        }

        [Test]
        public void No_mob_or_boss_on_the_map_stops_with_the_kind_message()
        {
            var mob = new Rig(M1(), 90, 672, QuestPathSpec.KindMob, 7);
            mob.Driver.Toggle();
            mob.Run(3);
            Assert.AreEqual(new[] { QuestPathSpec.NoRoute }, mob.Toasts.ToArray(), "loại 2: \"Không tìm được đường tới đích\"");
            var boss = new Rig(M1(), 90, 672, QuestPathSpec.KindBoss, 270);
            boss.Driver.Toggle();
            boss.Run(3);
            Assert.AreEqual(new[] { QuestPathSpec.NoBoss }, boss.Toasts.ToArray(), "loại 3: \"Không thấy boss trên bản đồ\"");
        }

        [Test]
        public void Kind_4_on_the_target_map_stops_silently()
        {
            var r = new Rig(M1(), 90, 672, QuestPathSpec.KindMap, 0);
            r.Driver.Toggle();
            Assert.IsTrue(r.Driver.Path.Active, "sqh: đứng ở bản đồ đích → sqi.a, bắt đầu được");
            r.Run(2);
            Assert.IsFalse(r.Driver.Path.Active, "sqc.a() (f = 1) → e()");
            CollectionAssert.IsEmpty(r.Toasts);
        }

        [Test]
        public void Start_messages_follow_sqe_a_ZZ_sqj()
        {
            var notReady = new Rig(M1(), 90, 672) { Graph = MapGraph.None };
            notReady.Driver.Toggle();
            Assert.AreEqual(new[] { QuestPathErrorText.Of(QuestPathError.NotReady) }, notReady.Toasts.ToArray(), "chưa có đồ thị: sqf.b()");
            Assert.AreEqual("Chức năng đang được cập nhật.", notReady.Toasts[0]);

            var noKind = new Rig(M1(), 90, 672, QuestPathSpec.KindNone, QuestStepInfo.NoPlace);
            noKind.Driver.Toggle();
            Assert.AreEqual(new[] { QuestPathSpec.NotRoutable }, noKind.Toasts.ToArray(), "sqz.a: loại ∉ 1..4");

            var noMaps = new Rig(M1(), 90, 672, maps: new int[0]);
            noMaps.Driver.Toggle();
            Assert.AreEqual(new[] { QuestPathSpec.NotRoutable }, noMaps.Toasts.ToArray(), "sqz.a: h rỗng");

            var low = new Rig(M1(), 90, 672, maps: new[] { 3 });
            low.Driver.Toggle();
            Assert.AreEqual(new[] { "Chưa đủ cấp để tới bản đồ này" }, low.Toasts.ToArray(), "M3 cần 130, cấp 1");

            var nowhere = new Rig(M1(), 90, 672, maps: new[] { 42 });
            nowhere.Driver.Toggle();
            Assert.AreEqual(new[] { QuestPathSpec.NoRoute }, nowhere.Toasts.ToArray());
            foreach (Rig r in new[] { notReady, noKind, noMaps, low, nowhere }) Assert.IsFalse(r.Driver.Path.Active);
        }

        [Test]
        public void Touching_the_stick_stops_the_path()
        {
            var r = new Rig(M1(), 90, 672);
            r.Driver.Toggle();
            r.Run(10);
            Assume.That(r.Driver.Path.Active);
            try
            {
                GameInput.SetStick(new Vector2(-1, 0));
                Assert.IsFalse(r.Driver.Frame(), "com.mh.b.sqd: người chơi chạm thì sqa.g()");
            }
            finally
            {
                GameInput.Release();
            }
            Assert.IsFalse(r.Driver.Path.Active);
            Assert.IsFalse(r.State.Quest.PathFinding);
            Assert.AreEqual(0, r.Keys.Bits, "phím ảo đã nhả");
            CollectionAssert.IsEmpty(r.Toasts, "dừng im");
        }

        [Test]
        public void Tapping_the_panel_again_stops_without_a_message()
        {
            var r = new Rig(M1(), 90, 672);
            r.Driver.Toggle();
            r.Run(5);
            r.Driver.Toggle();
            Assert.IsFalse(r.Driver.Path.Active, "sqeb.j(): đang tìm thì sqa.e()");
            Assert.IsFalse(r.State.Quest.PathFinding);
            CollectionAssert.IsEmpty(r.Toasts);
        }

        [Test]
        public void An_npc_not_on_this_map_has_no_route()
        {
            var r = new Rig(M1(), 90, 672);
            r.Places.Clear();
            r.Driver.Toggle();
            r.Run(3);
            Assert.IsFalse(r.Driver.Path.Active);
            Assert.AreEqual(new[] { QuestPathSpec.NoRoute }, r.Toasts.ToArray());
            Assert.IsFalse(r.State.Quest.PathFinding);
        }

        [Test]
        public void A_new_quest_step_stops_silently()
        {
            var r = new Rig(M1(), 90, 672);
            r.Driver.Toggle();
            r.Run(5);
            r.State.Quest.StepIndex = 0;
            r.Run(2);
            Assert.IsFalse(r.Driver.Path.Active, "sqe.a(l, m, sqmj.a, sqmj.h): bước đổi thì sqa.e()");
            CollectionAssert.IsEmpty(r.Toasts);
        }

        [Test]
        public void Scene_and_gate_wait_come_before_the_modal_check()
        {
            var r = new Rig(M1(), 90, 672);
            r.Driver.Toggle();
            r.Run(5);
            r.Modal = true;
            r.SceneReady = false;
            r.Run(3);
            Assert.IsTrue(r.Driver.Path.Active, "sqir.d() sai: thoát trước bước modal");
            r.SceneReady = true;
            r.GateWaiting = true;
            r.Run(3);
            Assert.IsTrue(r.Driver.Path.Active, "sqir.e() (hộp chờ cổng): s = 1, thoát trước bước modal");
            r.GateWaiting = false;
            r.Run(1);
            Assert.IsFalse(r.Driver.Path.Active, "com.g.e.sqex.a(Stage): có Window modal thì sqa.e()");
            CollectionAssert.IsEmpty(r.Toasts);
        }

        [Test]
        public void Battle_and_foreign_map_changes_drop_the_path_silently_and_corrections_only_replan()
        {
            var battle = new Rig(M1(), 90, 672);
            battle.Driver.Toggle();
            battle.Run(5);
            battle.Driver.BattleStarted();
            Assert.IsFalse(battle.Driver.Path.Active, "sqa.reset(): j = 1, tick sau bỏ đường");
            CollectionAssert.IsEmpty(battle.Toasts);

            var moved = new Rig(M1(), 90, 672);
            moved.Driver.Toggle();
            moved.Run(5);
            moved.Driver.MapLoaded(false, moved.Scene);
            Assert.IsFalse(moved.Driver.Path.Active, "sqa.h(): không qua cổng của mình thì j()");
            CollectionAssert.IsEmpty(moved.Toasts);

            var pulled = new Rig(M1(), 90, 672);
            pulled.Driver.Toggle();
            pulled.Run(5);
            Assume.That(pulled.Driver.Path.HasPath);
            pulled.Driver.Path.Corrected();
            Assert.IsFalse(pulled.Driver.Path.HasPath, "sqa.f(): n = null");
            Assert.AreEqual(0, pulled.Driver.Path.Failures, "không tính lần hỏng");
            Assert.IsTrue(pulled.Driver.Path.Active);
        }

        // Cổng M1 → M3 (101001) đặt chỗ Hương Lão: bản ghi (480, 840, 48, 48), hộp chặng (504, 888) ± (30, 42).
        static Rig GateRig(MapLayout m1, int[] maps)
        {
            var r = new Rig(m1, 90, 672, QuestPathSpec.KindMap, 0, maps) { Level = 150 };
            r.Places.Add(new MapPlace { type = MapPlace.Portal, id = 101001, name = "M3", x = 352, y = 608 });
            r.Gates.Add(new PathGate(101001, MapPlace.Portal, MapEntitySpec.Portal.FacesRight, (480, 840, 48, 48)));
            return r;
        }

        [Test]
        public void Crosses_a_gate_like_the_hud_button_and_continues_only_on_the_next_map()
        {
            Rig r = GateRig(M1(), new[] { 3 });
            r.Driver.Toggle();
            Assert.IsTrue(r.Driver.Path.Active);
            for (int t = 0; t < 3000 && r.GatePresses == 0; t++) r.Run(1);
            Assert.AreEqual(1, r.GatePresses, "đứng trên bản ghi: sqir.g() (lệnh 101), không phải phím");
            Assert.AreEqual(3, r.Driver.Path.NextMap, "u = sqi.c");
            Assert.IsTrue(QuestPath.GateBox((480, 840, 48, 48)).Contains(r.Body));
            // Hộp chờ "Vào" mở: s = 1, chờ, không bấm lại.
            r.GateWaiting = true;
            r.Run(5);
            Assert.AreEqual(1, r.GatePresses);
            // s2c/13: sang M3 (u) → đi tiếp ngay tick đó; loại 4 đã ở bản đồ đích thì dừng im.
            r.Driver.MapLoaded(r.GateWaiting, r.Scene);
            r.GateWaiting = false;
            Assert.IsTrue(r.Driver.Path.Crossing, "t = 1");
            r.Scene++;
            r.MapId = 3;
            r.Run(2);
            Assert.IsFalse(r.Driver.Path.Active);
            CollectionAssert.IsEmpty(r.Toasts);
            Assert.AreEqual(new[] { true, false }, r.Labels.ToArray());
        }

        [Test]
        public void A_gate_leg_stops_silently_on_a_wrong_map_a_refusal_or_after_375_ticks()
        {
            MapLayout m1 = M1();
            Rig Pressed()
            {
                Rig g = GateRig(m1, new[] { 3 });
                g.Driver.Toggle();
                for (int t = 0; t < 3000 && g.GatePresses == 0; t++) g.Run(1);
                Assume.That(g.GatePresses, Is.EqualTo(1));
                return g;
            }

            Rig wrong = Pressed();
            wrong.Driver.MapLoaded(true, wrong.Scene);
            wrong.Scene++;
            wrong.MapId = 7;
            wrong.Run(1);
            Assert.IsFalse(wrong.Driver.Path.Active, "squd.d != u → j()");
            CollectionAssert.IsEmpty(wrong.Toasts);

            Rig refused = Pressed();
            refused.Driver.GateRefused();
            Assert.IsFalse(refused.Driver.Path.Active, "sqir.z() → sqa.i(): i && s → j()");
            CollectionAssert.IsEmpty(refused.Toasts);

            Rig slow = Pressed();
            slow.Driver.MapLoaded(true, slow.Scene);
            int ticks = 0;
            while (slow.Driver.Path.Active && ticks < 1000)
            {
                slow.Run(1);
                ticks++;
            }
            Assert.AreEqual(QuestPathSpec.GateWaitTicks + 1, ticks, "cùng cảnh: x > 375 thì dừng");
            CollectionAssert.IsEmpty(slow.Toasts);
        }

        [Test]
        public void In_the_gate_box_but_off_the_record_nudges_then_counts_a_failure()
        {
            MapLayout m1 = M1();
            int Nudge(int type, int dir, int heroLeft)
            {
                var path = new QuestPath();
                var input = new QuestPathInput
                {
                    Body = StandAt(m1, heroLeft, 480), Places = new[] { new MapPlace { type = type, id = 1010 } },
                    Gates = new[] { new PathGate(1010, type, dir, (27, 480, 48, 48)) }, MapId = 0, Level = 150, Graph = Mt1(),
                    QuestId = 1, StepIndex = 0, Kind = QuestPathSpec.KindMap, Maps = new[] { 2 },
                };
                Assume.That(path.Start(input), Is.EqualTo(QuestPathError.None));
                QuestPathTick t = path.Tick(input);
                Assert.AreEqual(QuestPath.Outcome.Walking, t.Outcome);
                return t.Mask;
            }
            // map/arrive_edge.out: xoáy, a = 51: trái 38 → 8, 39 → 4.
            Assert.AreEqual(StickSpec.Right, Nudge(MapPlace.Vortex, MapEntitySpec.Portal.FacesRight, 38));
            Assert.AreEqual(StickSpec.Left, Nudge(MapPlace.Vortex, MapEntitySpec.Portal.FacesRight, 39));
            // Biển: sqe.b(sqii.d), d = 0 → 4, khác → 8.
            Assert.AreEqual(StickSpec.Left, Nudge(MapPlace.Portal, MapEntitySpec.Portal.FacesLeft, 39));
            Assert.AreEqual(StickSpec.Right, Nudge(MapPlace.Portal, MapEntitySpec.Portal.FacesRight, 39));

            // w = 51: q++ (vẫn trong hộp, không chạm bản ghi).
            var q = new QuestPath();
            var stay = new QuestPathInput
            {
                Body = StandAt(m1, 38, 480), Places = new[] { new MapPlace { type = MapPlace.Vortex, id = 1010 } },
                Gates = new[] { new PathGate(1010, MapPlace.Vortex, MapEntitySpec.Portal.FacesRight, (27, 480, 48, 48)) }, MapId = 0, Level = 150,
                Graph = Mt1(), QuestId = 1, StepIndex = 0, Kind = QuestPathSpec.KindMap, Maps = new[] { 2 },
            };
            q.Start(stay);
            for (int i = 0; i < QuestPathSpec.GateNudgeTicks; i++) q.Tick(stay);
            Assert.AreEqual(0, q.Failures);
            q.Tick(stay);
            Assert.AreEqual(1, q.Failures, "w lên 51: n = null, q++");
            stay.NearGate = 1010;
            Assert.AreEqual(QuestPath.Outcome.EnterGate, q.Tick(stay).Outcome, "chạm bản ghi: bấm \"Vào\"");

            // Project đặt 05/12: hết lượt đẩy thì bắt đầu lại lượt mới, quá 3 lần hỏng là "Bị kẹt" (không đứng im mãi).
            var k = new QuestPath();
            stay.NearGate = null;
            Assume.That(k.Start(stay), Is.EqualTo(QuestPathError.None));
            QuestPathTick last = default;
            for (int i = 0; i < 3 * (QuestPathSpec.GateNudgeTicks + 1); i++)
            {
                last = k.Tick(stay);
                Assert.AreEqual(QuestPath.Outcome.Walking, last.Outcome, $"tick {i + 1}");
            }
            Assert.AreEqual(3, k.Failures);
            for (int i = 0; i < QuestPathSpec.GateNudgeTicks; i++) Assert.AreEqual(QuestPath.Outcome.Walking, k.Tick(stay).Outcome);
            last = k.Tick(stay);
            Assert.AreEqual(QuestPath.Outcome.Stopped, last.Outcome);
            Assert.AreEqual(QuestPathError.Stuck, last.Error);
            Assert.IsFalse(k.Active);
        }

        [Test]
        public void An_unreachable_npc_ends_with_a_message_in_one_tick()
        {
            var r = new Rig(M1(), 90, 672);
            // NPC giả giữa trời (không có chỗ đứng nào tới được hộp đích).
            r.Places[0] = new MapPlace { type = MapPlace.Npc, id = HuongLao, name = "Hương Lão Trần Bá", x = 352, y = -1400 };
            r.Driver.Toggle();
            Assert.IsTrue(r.Driver.Path.Active);
            float x0 = r.Body.X;
            r.Driver.Frame();
            var sw = Stopwatch.StartNew();
            r.Driver.Tick();
            double ms = sw.Elapsed.TotalMilliseconds;
            TestContext.WriteLine($"không tới được: tìm trọn trong một tick, {ms:F1} ms, {r.Driver.Path.LastSearch.Expanded} nút ({r.Driver.Path.LastSearch.Failure})");
            UnityEngine.Debug.Log($"[bench] M1 NPC giữa trời trong QuestPath.Tick: {ms:F1} ms, {r.Driver.Path.LastSearch.Expanded} nút");
            Assert.IsFalse(r.Driver.Path.Active, "sql.a trả null → toast, dừng ngay, không thử lại");
            Assert.AreEqual(new[] { QuestPathSpec.NoRoute }, r.Toasts.ToArray());
            Assert.AreEqual(x0, r.Body.X, 0.01f);
        }
    }
}
