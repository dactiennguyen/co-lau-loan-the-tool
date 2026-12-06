using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Games.Core.Map;
using Games.Core.Quest;
using Games.UI.Screens;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// "Ấn để tìm đường" cho mọi bước nhiệm vụ của game-server/data/world.toml trên bản đồ thật (game-server/data/maps), đi bộ và đeo
    /// cánh (docs/app/quest-pathfind.md#thử-mọi-bước-nhiệm-vụ). Mỗi nhiệm vụ bắt đầu ở NPC giao, mỗi bước đi tiếp từ chỗ bước trước dừng
    /// (bước hỏng thì đặt lại ở chỗ của bước). Quái đi như Online (<c>MapEntities.SetServerMobs</c>: hạt giống spawn, tốc độ × 0,75); qua cổng
    /// thì mở bản đồ đích ở to_x, to_y của cổng. Không thấy world.toml hay bản đồ thì bỏ qua.
    /// </summary>
    public class QuestJourneyTests
    {
        const int MaxTicks = 12000;
        const int Level = 200;
        const int MobSize = 40;

        [TestCase(false)]
        [TestCase(true)]
        public void Every_quest_step_reaches_its_goal(bool flying)
        {
            QuestWorld world = QuestWorld.Load();
            var report = new StringBuilder();
            int ok = 0, all = 0;
            foreach (QuestWorld.Quest q in world.Quests)
            {
                QuestWorld.Rec giver = world.Npcs.FirstOrDefault(n => n.I("id") == q.Giver);
                if (giver == null) continue;
                var sim = new Sim(world, flying);
                if (!sim.Enter(giver.I("map"), giver.I("x") + 16, giver.I("y") + 32, true)) continue;
                for (int i = 0; i < q.Steps.Count; i++)
                {
                    QuestWorld.Step s = q.Steps[i];
                    StepGoal g = world.Goal(s);
                    if (g.Kind == 0) continue;
                    all++;
                    int from = sim.MapId;
                    string outcome = Run(world, sim, q.Id, i, g, out int ticks);
                    bool good = outcome == "npc" || outcome == "mob" || outcome == "map";
                    if (good)
                    {
                        ok++;
                        continue;
                    }
                    report.AppendLine($"NV {q.Id} bước {i} {s.Kind} {s.Target} từ M{from}: {outcome} sau {ticks} tick ở M{sim.MapId} ({sim.Body.X:F0},{sim.Body.Y:F0})");
                    (int map, int x, int y)? place = world.Place(s);
                    if (place == null || !sim.Enter(place.Value.map, place.Value.x, place.Value.y, true)) break;
                }
            }
            Assert.Greater(all, 200, "đọc được các bước nhiệm vụ");
            Assert.AreEqual(all, ok, (flying ? "đeo cánh" : "đi bộ") + ":\n" + report);
        }

        readonly struct StepGoal
        {
            public readonly int Kind;
            public readonly long Target;
            public readonly int[] Maps;

            public StepGoal(int kind, long target, int[] maps)
            {
                Kind = kind;
                Target = target;
                Maps = maps;
            }
        }

        static string Run(QuestWorld world, Sim sim, int questId, int stepIndex, StepGoal g, out int ticks)
        {
            string outcome = "hết giờ";
            bool pressGate = false;
            var driver = new QuestPathDriver
            {
                Keys = sim.Keys,
                Body = () => sim.Body,
                Toast = t => outcome = "dừng: " + t,
                Talk = n => outcome = n != null && n.id == g.Target ? "npc" : "sai NPC",
                SelectMob = (m, _) => outcome = m.Type == g.Target ? "mob" : "sai quái",
                PressGate = () => pressGate = true,
            };
            driver.Snapshot = () => new QuestPathInput
            {
                Body = sim.Body, Feed = sim.Keys, Places = sim.Places, Mobs = sim.PathMobs(), Gates = sim.Gates, NearGate = sim.NearGate,
                MapId = sim.MapId, Level = Level, Graph = world.Graph, QuestId = questId, StepIndex = stepIndex, Kind = g.Kind, Target = g.Target,
                Maps = g.Maps, Scene = sim.Scene, SceneReady = true,
            };
            driver.Toggle();
            ticks = 0;
            if (!driver.Path.Active) return outcome == "hết giờ" ? "không bắt đầu" : outcome;
            for (int t = 0; t < MaxTicks; t++)
            {
                ticks = t;
                driver.Keys = sim.Keys;
                driver.Tick();
                if (pressGate)
                {
                    pressGate = false;
                    QuestWorld.Rec p = world.Portals.FirstOrDefault(x => (uint)x.I("id") == (sim.NearGate ?? 0));
                    if (p == null || p.I("to_map") <= 0) return "cổng sai";
                    driver.MapLoaded(false, sim.Scene);
                    if (!sim.Enter(p.I("to_map"), p.I("to_x"), p.I("to_y"), false)) return "thiếu M" + p.I("to_map");
                    sim.Scene++;
                    continue;
                }
                if (!driver.Path.Active)
                {
                    if (outcome == "hết giờ") outcome = g.Kind == QuestPathSpec.KindMap && g.Maps.Contains(sim.MapId) ? "map" : "dừng";
                    return outcome;
                }
                sim.Step();
            }
            driver.Stop(null);
            return outcome;
        }

        /// <summary>Một nhân vật trên một bản đồ: thân, phím ảo, NPC/cổng, quái đi như Online.</summary>
        sealed class Sim
        {
            readonly QuestWorld _world;
            readonly bool _flying;
            public int MapId, Scene;
            public PlatformBody Body = null!;
            public KeyFeed Keys = new KeyFeed();
            public List<MapPlace> Places = new List<MapPlace>();
            public List<PathGate> Gates = new List<PathGate>();
            public uint? NearGate;
            readonly List<(MobWalker walker, uint spawn, int type)> _mobs = new List<(MobWalker, uint, int)>();
            MobLanes _lanes = null!;

            public Sim(QuestWorld world, bool flying)
            {
                _world = world;
                _flying = flying;
            }

            public bool Enter(int map, int serverX, int serverY, bool settle)
            {
                MapLayout l = _world.Layout(map);
                if (l == null) return false;
                MapId = map;
                _lanes = new MobLanes(l);
                (int px, int py) = MapSpawn.FromServerFeet(serverX, serverY);
                (float fx, float fy) = MapSpawn.Feet(px, py);
                PlatformBody b = PlatformBody.Spawn(l, fx, fy, MoveState.Stand);
                b.Flying = _flying;
                var k = new KeyFeed { Down = code => { b.KeyDown(code); return false; }, Up = b.KeyUp };
                b.KeyTableCleared = k.Clear;
                Body = b;
                Keys = k;
                if (settle)
                    for (int i = 0; i < 60; i++) b.Step();
                Places = new List<MapPlace>();
                Gates = new List<PathGate>();
                foreach (QuestWorld.Rec n in _world.Npcs.Where(x => x.I("map") == map))
                    Places.Add(new MapPlace { type = MapPlace.Npc, id = (uint)n.I("id"), name = n.S("name"), x = n.I("x") + 16, y = n.I("y") + 32 });
                foreach (QuestWorld.Rec p in _world.Portals.Where(x => x.I("map") == map))
                {
                    var mp = new MapPlace { type = p.S("look") == "vortex" ? MapPlace.Vortex : MapPlace.Portal, id = (uint)p.I("id"), name = p.S("name"), x = p.I("x") + 16, y = p.I("y") + 32 };
                    Places.Add(mp);
                    int dir = mp.type == MapPlace.Vortex ? MapEntitySpec.Portal.FacesRight : PortalPlacement.Dir(mp, l.cols);
                    Gates.Add(new PathGate(mp.id, mp.type, dir, PortalPlacement.Record(mp)));
                }
                _mobs.Clear();
                int index = 0;
                foreach (QuestWorld.Rec s in _world.Spawns.Where(x => x.I("map") == map))
                {
                    int col = (int)Math.Floor(s.I("x") * MapSpec.ClientPerServer / MapSpec.ClientTile);
                    int row = (int)Math.Floor(s.I("y") * MapSpec.ClientPerServer / MapSpec.ClientTile) - 1;
                    var rng = new Random(unchecked(s.I("id") * 7919 + col * 131 + row));
                    MobWalker w = MobWalker.AtTile(col, row, MobSize, MobSize, MobWalker.RollSpeed(rng), MobWalker.RollDir(rng), index++);
                    w.SpeedScale = 0.75f;
                    _mobs.Add((w, (uint)s.I("id"), s.I("mob")));
                }
                NearGate = null;
                return true;
            }

            public List<PathMob> PathMobs()
            {
                var list = new List<PathMob>(_mobs.Count);
                for (int i = 0; i < _mobs.Count; i++)
                {
                    MobWalker w = _mobs[i].walker;
                    list.Add(new PathMob(i, _mobs[i].spawn, _mobs[i].type, w.X, w.Y, w.Width, w.Height));
                }
                return list;
            }

            public void Step()
            {
                Body.Step();
                foreach ((MobWalker walker, uint _, int _) in _mobs)
                {
                    walker.Record();
                    walker.Tick(_lanes);
                }
                float left = Body.X - PhysicsSpec.Width / 2, top = Body.Y - PhysicsSpec.Height;
                NearGate = null;
                foreach (PathGate g in Gates)
                    if (PortalPlacement.Touches(g.Record, left, top)) NearGate = g.Id;
            }
        }

        /// <summary>Các mục <c>[[npc]]</c>, <c>[[portal]]</c>, <c>[[spawn]]</c>, <c>[[mob]]</c>, <c>[[quest]]</c> (bước viết một dòng) của world.toml.</summary>
        sealed class QuestWorld
        {
            public sealed class Rec : Dictionary<string, string>
            {
                public int I(string k) => TryGetValue(k, out string v) && int.TryParse(v, out int n) ? n : 0;
                public string S(string k) => TryGetValue(k, out string v) ? v : "";
            }

            public sealed class Step
            {
                public string Kind = "";
                public int Mob = -1, Npc = -1, Map = -1;
                public string Target => Npc >= 0 ? "NPC " + Npc : Mob >= 0 ? "quái " + Mob : "M" + Map;
            }

            public sealed class Quest
            {
                public int Id, Giver;
                public readonly List<Step> Steps = new List<Step>();
            }

            public readonly List<Rec> Npcs = new List<Rec>(), Portals = new List<Rec>(), Spawns = new List<Rec>(), Mobs = new List<Rec>();
            public readonly List<Quest> Quests = new List<Quest>();
            public MapGraph Graph = MapGraph.None;
            readonly Dictionary<int, MapLayout> _layouts = new Dictionary<int, MapLayout>();
            string _maps = "";

            static readonly Regex Head = new Regex(@"^\[\[([a-z_.]+)\]\]");
            static readonly Regex Kv = new Regex(@"^([a-z_]+)\s*=\s*(.+)$");
            static readonly Regex StepLine = new Regex(@"^\s*\{\s*kind\s*=\s*""(\w+)""(.*)\}");

            public static QuestWorld Load()
            {
                string root = FindRoot();
                if (root == null) Assert.Ignore("Không thấy game-server/data/world.toml");
                var w = new QuestWorld { _maps = Path.Combine(root, "game-server", "data", "maps") };
                if (!Directory.Exists(w._maps)) Assert.Ignore("Không thấy game-server/data/maps");
                Rec cur = null;
                Quest q = null;
                foreach (string raw in File.ReadLines(Path.Combine(root, "game-server", "data", "world.toml")))
                {
                    Match h = Head.Match(raw);
                    if (h.Success)
                    {
                        string n = h.Groups[1].Value;
                        q = null;
                        cur = n == "npc" ? Add(w.Npcs) : n == "portal" ? Add(w.Portals) : n == "spawn" ? Add(w.Spawns) : n == "mob" ? Add(w.Mobs) : null;
                        if (n == "quest")
                        {
                            w.Quests.Add(q = new Quest());
                            cur = new Rec();
                        }
                        continue;
                    }
                    if (q != null)
                    {
                        Match s = StepLine.Match(raw);
                        if (s.Success)
                        {
                            string rest = s.Groups[2].Value;
                            int Num(string k)
                            {
                                Match m = Regex.Match(rest, @"\b" + k + @"\s*=\s*(\d+)");
                                return m.Success ? int.Parse(m.Groups[1].Value) : -1;
                            }
                            q.Steps.Add(new Step { Kind = s.Groups[1].Value, Mob = Num("mob"), Npc = Num("npc"), Map = Num("map") });
                            continue;
                        }
                    }
                    if (cur == null) continue;
                    Match kv = Kv.Match(raw.Trim());
                    if (!kv.Success) continue;
                    string v = kv.Groups[2].Value.Trim();
                    Match str = Regex.Match(v, @"^""([^""]*)""");
                    Match num = Regex.Match(v, @"^-?\d+");
                    string val = str.Success ? str.Groups[1].Value : num.Success ? num.Value : v.Split('#')[0].Trim();
                    string key = kv.Groups[1].Value;
                    if (!cur.ContainsKey(key)) cur[key] = val;
                    if (q != null && key == "id" && q.Id == 0) q.Id = int.Parse(val);
                    if (q != null && key == "giver") q.Giver = int.Parse(val);
                }
                w.Graph = w.BuildGraph();
                return w;
            }

            static Rec Add(List<Rec> list)
            {
                var r = new Rec();
                list.Add(r);
                return r;
            }

            static string FindRoot()
            {
                foreach (string start in new[] { Environment.CurrentDirectory, AppContext.BaseDirectory, TestContext.CurrentContext.TestDirectory })
                    for (DirectoryInfo d = string.IsNullOrEmpty(start) ? null : new DirectoryInfo(start); d != null; d = d.Parent)
                        if (File.Exists(Path.Combine(d.FullName, "game-server", "data", "world.toml"))) return d.FullName;
                return null;
            }

            // Như server: cổng loại map (không ghi kind hay "map") có to_map; cấp của bản đồ = min_level lớn nhất của cổng vào nó.
            MapGraph BuildGraph()
            {
                var edges = new List<MapEdge>();
                var levels = new Dictionary<int, int>();
                foreach (Rec p in Portals)
                {
                    string kind = p.S("kind");
                    if ((kind != "" && kind != "map") || p.I("to_map") <= 0) continue;
                    edges.Add(new MapEdge(p.I("map"), (uint)p.I("id"), p.I("to_map")));
                    levels[p.I("to_map")] = Math.Max(levels.TryGetValue(p.I("to_map"), out int o) ? o : 0, p.I("min_level"));
                }
                return new MapGraph(edges, levels.Select(x => (x.Key, x.Value)).ToList());
            }

            public MapLayout Layout(int map)
            {
                if (_layouts.TryGetValue(map, out MapLayout l)) return l;
                string f = Path.Combine(_maps, "M" + map + ".bin");
                l = File.Exists(f) ? MapLayout.ReadFile(File.ReadAllBytes(f)) : null;
                _layouts[map] = l;
                return l;
            }

            bool IsBoss(int mob) => Mobs.Any(m => m.I("id") == mob && m.S("boss") == "true");

            // Như server quests.rs goal() / step_maps(): NPC → bản đồ của NPC; quái → mọi bản đồ có spawn của nó; tới bản đồ → bản đồ đó.
            public StepGoal Goal(Step s)
            {
                switch (s.Kind)
                {
                    case "talk":
                    case "give":
                    case "duel":
                        Rec n = Npcs.FirstOrDefault(x => x.I("id") == s.Npc);
                        return new StepGoal(QuestPathSpec.KindNpc, s.Npc, n != null ? new[] { n.I("map") } : Array.Empty<int>());
                    case "kill":
                    case "damage":
                        var maps = new List<int>();
                        foreach (Rec sp in Spawns)
                            if (sp.I("mob") == s.Mob && !maps.Contains(sp.I("map"))) maps.Add(sp.I("map"));
                        int kind = s.Kind == "damage" || IsBoss(s.Mob) ? QuestPathSpec.KindBoss : QuestPathSpec.KindMob;
                        return new StepGoal(kind, s.Mob, maps.ToArray());
                    case "reach":
                        return new StepGoal(QuestPathSpec.KindMap, s.Map, new[] { s.Map });
                    default:
                        return new StepGoal(0, -1, Array.Empty<int>());
                }
            }

            /// <summary>Chỗ của bước (bản đồ, chân server) để đặt lại nhân vật sau một bước hỏng.</summary>
            public (int map, int x, int y)? Place(Step s)
            {
                Rec n = s.Npc >= 0 ? Npcs.FirstOrDefault(x => x.I("id") == s.Npc) : null;
                if (n != null) return (n.I("map"), n.I("x") + 16, n.I("y") + 32);
                Rec sp = s.Mob >= 0 ? Spawns.FirstOrDefault(x => x.I("mob") == s.Mob) : null;
                if (sp != null) return (sp.I("map"), sp.I("x") + 16, sp.I("y"));
                return null;
            }
        }
    }
}
