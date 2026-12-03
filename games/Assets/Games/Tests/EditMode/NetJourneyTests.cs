using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using Games.Core.Ai;
using Games.Core.Auth;
using Games.Core.Battle;
using Games.Core.Match3;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Core.World;
using NUnit.Framework;

namespace Games.Tests
{
    /// <summary>
    /// Chơi thử từ đầu trên server thật (<c>GAME_SERVER_URI</c>): đăng ký, tạo nhân vật, vào game rồi làm các nhiệm vụ chính đầu tiên như
    /// người chơi — đi bằng đúng vật lý client (<see cref="PlatformBody"/>, tìm đường đi/nhảy/leo thang), nói chuyện NPC, mở bảng, cộng
    /// điểm, học kỹ năng, đánh quái bằng <see cref="BattleFlow"/> của client tới khi đủ cấp. <c>JOURNEY_QUESTS</c> = nhiệm vụ cuối (mặc định 5).
    /// </summary>
    public class NetJourneyTests
    {
        [Test]
        public void New_character_plays_the_first_quests()
        {
            ServerUri uri = NetKit.LiveUri();
            int last = int.TryParse(Environment.GetEnvironmentVariable("JOURNEY_QUESTS"), out int q) ? q : 5;
            using (var net = new NetClient(uri))
            {
                var j = new Journey(net);
                j.Run(last);
            }
        }
    }

    sealed class Journey
    {
        readonly NetClient _net;
        readonly RemoteWorld _world;
        readonly RemoteCharacter _char;
        readonly RemoteBattle _battle;
        readonly RemoteAuthService _auth;
        readonly Walker _walk;
        readonly Stopwatch _clock = Stopwatch.StartNew();
        readonly List<string> _notices = new List<string>();
        readonly List<string> _issues = new List<string>();
        readonly HashSet<uint> _done = new HashSet<uint>();
        bool _statDone, _skillDone;
        int _wins, _losses, _fights;

        public Journey(NetClient net)
        {
            _net = net;
            _world = new RemoteWorld(net);
            _char = new RemoteCharacter(net);
            _battle = new RemoteBattle(net, () => _char.Info);
            _auth = new RemoteAuthService(net, "s1");
            _walk = new Walker(net, _world);
            _world.Noticed += t =>
            {
                _notices.Add(t);
                Log("Notice: " + t);
            };
            _world.QuestCompleted += (id, name, rewards) =>
            {
                _done.Add(id);
                Log($"XONG nhiệm vụ {id} {name}: {string.Join(", ", rewards)}");
            };
            _world.NpcSaid += (npc, name, text, rows) => Log($"NPC {name}: {text.Replace("\n", " / ")} [{string.Join(" | ", rows.Select(r => r.Label))}]");
            _world.MapEntered += p =>
            {
                MapData m = MapPacket.Read(p);
                Log($"Vào bản đồ {m.id} {m.name} ở ({m.x}, {m.y})");
                _walk.Enter(m, Level);
            };
            _world.PositionCorrected += (x, y) => Log($"Server kéo về ({x}, {y}); client ở ({S(_walk.Body?.X ?? 0)}, {S(_walk.Body?.Y ?? 0)}) trạng thái {_walk.Body?.State}");
        }

        int Level => _char.Info?.Character.Level ?? 1;
        static int S(float client) => RemoteWorld.ToServer(client);

        void Log(string s) => TestContext.Out.WriteLine($"[{_clock.Elapsed:mm\\:ss}] {s}");

        void Issue(string s)
        {
            _issues.Add(s);
            Log("VẤN ĐỀ: " + s);
        }

        void Until(Func<bool> done, string what, int seconds = 10) => NetKit.Until(_net, () =>
        {
            _walk.Idle();
            return done();
        }, what, seconds);

        bool TryUntil(Func<bool> done, int seconds)
        {
            DateTime until = DateTime.UtcNow.AddSeconds(seconds);
            bool ok = false;
            NetKit.Until(_net, () =>
            {
                _walk.Idle();
                ok = done();
                return ok || DateTime.UtcNow > until;
            }, "chờ", seconds + 5);
            return ok;
        }

        public void Run(int lastQuest)
        {
            var rec = NetKit.NewCharacterInGame(_net, _auth);
            Log($"Tạo nhân vật {rec.name}, cấp {rec.level}");
            Until(() => _world.MapPayload != null && _char.Info != null && _world.Quests.Count > 0, "Map, CharacterInfo, Quests");
            if (_walk.Body == null) _walk.Enter(MapPacket.Read(_world.MapPayload), Level);
            LogInfo();
            LogQuests();

            int stuck = 0;
            string lastKey = "";
            while (true)
            {
                QuestInfo quest = _world.Quests.Where(x => x.Id <= 62).OrderBy(x => x.Id).FirstOrDefault();
                if (quest == null || quest.Id > lastQuest) break;
                string key = $"{quest.Id}/{quest.Step}/{quest.Progress}/{Level}";
                stuck = key == lastKey ? stuck + 1 : 0;
                lastKey = key;
                if (stuck > 25)
                {
                    Issue($"Kẹt ở nhiệm vụ {quest.Id} bước {quest.Step}");
                    break;
                }
                EquipAll();
                if (!DoStep(quest)) break;
            }
            Log($"KẾT THÚC: cấp {Level}, EXP {_char.Info.Exp}/{_char.Info.ExpNext}, {_fights} trận ({_wins} thắng, {_losses} thua), nhiệm vụ xong: {string.Join(", ", _done.OrderBy(x => x))}");
            LogInfo();
            LogQuests();
            Log("Túi: " + string.Join(", ", _char.Bag.Select(b => $"{b.Name}×{b.Quantity}")));
            Log("Đang mặc: " + string.Join(", ", _char.Equipment.Select(b => b.Name)));
            Log($"Server kéo về {_walk.Corrections} lần");
            foreach (string s in _issues) TestContext.Out.WriteLine("VẤN ĐỀ: " + s);
            Assert.IsTrue(_done.Contains((uint)lastQuest), $"chưa xong nhiệm vụ {lastQuest}; vấn đề: {string.Join("; ", _issues)}");
            Assert.AreEqual(0, _walk.Corrections, "server kéo nhân vật về (xem các gói đã gửi ở log)");
        }

        void LogInfo()
        {
            CharacterInfo i = _char.Info;
            Log($"Nhân vật: cấp {i.Character.Level}, EXP {i.Exp}/{i.ExpNext}, HP {i.Hp}/{i.MaxHp}, Xu {i.Xu}, Xu khóa {i.XuLock}, tiềm năng {i.Potential}, điểm kỹ năng {i.SkillPoints}, " +
                $"chỉ số [{string.Join(",", i.Attributes)}], công {i.Attack} thủ {i.Defense}, bản đồ {i.Map} ({i.X}, {i.Y})");
        }

        void LogQuests()
        {
            foreach (QuestInfo x in _world.Quests)
                Log($"Nhiệm vụ {x.Id} {x.Name}: bước {x.Step}/{x.Steps.Count} tiến độ {x.Progress} — " +
                    string.Join(" › ", x.Steps.Select((s, k) => (k == x.Step ? "[" : "") + s.Text + (s.Need > 1 ? $" ({s.Need})" : "") + (k == x.Step ? "]" : ""))));
        }

        bool QuestMoved(QuestInfo before) => _done.Contains(before.Id) || !_world.Quests.Any(x => x.Id == before.Id && x.Step == before.Step && x.Progress == before.Progress);

        bool DoStep(QuestInfo quest)
        {
            if (quest.Step >= quest.Steps.Count)
            {
                Issue($"Nhiệm vụ {quest.Id} chờ nhận thưởng (túi đầy?)");
                return false;
            }
            string text = quest.Steps[quest.Step].Text;
            uint need = quest.Steps[quest.Step].Need;
            Log($"— Nhiệm vụ {quest.Id} bước {quest.Step}: {text} ({quest.Progress}/{need})");

            if (text.StartsWith("Mở bảng"))
            {
                int[] panels = { Panels.Guide, Panels.Character, Panels.Stats, Panels.Skills };
                _char.OpenPanel(panels[Math.Min(quest.Step, 3)]);
                if (!TryUntil(() => QuestMoved(quest), 5)) Issue($"OpenPanel {quest.Step} không làm nhiệm vụ đi tiếp");
                return true;
            }
            if (text.StartsWith("Nói chuyện với ") || text.StartsWith("Báo cáo với "))
            {
                string name = text.Substring(text.IndexOf(" với ", StringComparison.Ordinal) + 5);
                return Talk(name, quest);
            }
            if (text.StartsWith("Đạt cấp độ "))
            {
                int want = int.Parse(text.Substring("Đạt cấp độ ".Length));
                while (Level < want)
                {
                    if (!Fight(null)) return false;
                }
                TryUntil(() => QuestMoved(quest), 3);
                return true;
            }
            if (text.StartsWith("Nâng điểm tiềm năng"))
            {
                if (_char.Info.Potential == 0)
                {
                    Issue("Bước Nâng điểm tiềm năng mà không còn điểm");
                    return Fight(null);
                }
                _char.AddPoints(0, 1);
                if (!TryUntil(() => QuestMoved(quest), 5)) Issue("AddPoints không làm nhiệm vụ đi tiếp");
                _statDone = true;
                SpendPoints();
                return true;
            }
            if (text.StartsWith("Sử dụng điểm kỹ năng"))
            {
                SkillRow s = LearnableSkill();
                if (s == null)
                {
                    Issue($"Không có kỹ năng học được (điểm {_char.Info.SkillPoints}, {_char.Skills?.Count ?? 0} kỹ năng)");
                    return false;
                }
                Log($"Học kỹ năng {s.Id} {s.Name} (cần cấp {s.NextLevel}, {s.NextPoints} điểm)");
                _char.LearnSkill((int)s.Id);
                if (!TryUntil(() => QuestMoved(quest), 5)) Issue("LearnSkill không làm nhiệm vụ đi tiếp");
                _skillDone = true;
                return true;
            }
            if (text.StartsWith("Tiêu diệt ") || text.StartsWith("Đánh bại "))
            {
                string mob = text.Substring(text.IndexOf(' ', text.IndexOf(' ') + 1) + 1);
                return Fight(mob);
            }
            Issue($"Không biết làm bước \"{text}\"");
            return false;
        }

        readonly HashSet<string> _tried = new HashSet<string>();

        void EquipAll()
        {
            foreach (ItemRow it in _char.Bag.ToList())
            {
                string key = it.ItemId + "/" + it.Slot;
                if (!_tried.Add(key)) continue;
                int before = _char.Equipment.Count;
                var worn = string.Join(",", _char.Equipment.Select(e => e.ItemId));
                int n0 = _notices.Count;
                _char.Equip(it.Slot);
                bool ok = TryUntil(() => string.Join(",", _char.Equipment.Select(e => e.ItemId)) != worn || _notices.Count > n0, 2);
                bool wornNow = _char.Equipment.Any(e => e.ItemId == it.ItemId);
                Log(wornNow ? $"Mặc {it.Name}: công {_char.Info.Attack} thủ {_char.Info.Defense} HP {_char.Info.MaxHp}" : $"Không mặc được {it.Name}" + (_notices.Count > n0 ? $" ({_notices[_notices.Count - 1]})" : ""));
            }
        }

        SkillRow LearnableSkill() => _char.Skills?.Where(s => s.Level < s.MaxLevel && s.NextLevel <= Level && s.NextPoints <= _char.Info.SkillPoints && s.Requires == 0)
            .OrderBy(s => s.Id).FirstOrDefault();

        void SpendPoints()
        {
            if (_statDone && _char.Info.Potential > 0)
            {
                uint before = _char.Info.Attack;
                Log($"Cộng {_char.Info.Potential} điểm tiềm năng vào Cường Lực");
                _char.AddPoints(0, (int)_char.Info.Potential);
                TryUntil(() => _char.Info.Potential == 0, 3);
                Log($"Tấn công {before} → {_char.Info.Attack}");
            }
            if (_skillDone && _char.Info.SkillPoints > 0)
            {
                SkillRow s = _char.Skills?.Where(x => x.Level > 0 && x.Level < x.MaxLevel && x.NextLevel <= Level && x.NextPoints <= _char.Info.SkillPoints).FirstOrDefault()
                    ?? LearnableSkill();
                if (s != null)
                {
                    uint pts = _char.Info.SkillPoints;
                    _char.LearnSkill((int)s.Id);
                    TryUntil(() => _char.Info.SkillPoints != pts, 3);
                    Log($"Nâng kỹ năng {s.Name}: điểm kỹ năng {pts} → {_char.Info.SkillPoints}");
                }
            }
        }

        bool Talk(string name, QuestInfo quest)
        {
            MapPlace npc = _walk.Map.places.FirstOrDefault(p => p.type == MapPlace.Npc && p.name == name);
            if (npc == null)
            {
                Issue($"Không thấy NPC \"{name}\" trên bản đồ {_walk.Map.id}");
                return false;
            }
            if (!_walk.GoTo(npc.x, npc.y, 70, Log)) Issue($"Không đi tới được {name}");
            _world.TalkNpc(npc.id);
            if (!TryUntil(() => QuestMoved(quest), 5))
            {
                Issue($"Nói chuyện với {name} không làm nhiệm vụ đi tiếp (đứng ở {S(_walk.Body.X)},{S(_walk.Body.Y)}, NPC {npc.x},{npc.y})");
                return false;
            }
            return true;
        }

        readonly HashSet<uint> _badSpawns = new HashSet<uint>();

        /// <summary>Đánh một trận với quái tên <paramref name="name"/> (null: quái hợp cấp gần nhất).</summary>
        bool Fight(string name)
        {
            for (int attempt = 0; attempt < 8; attempt++)
            {
                Until(() => _world.Mobs.Count > 0, "Mobs");
                float bx = S(_walk.Body.X), by = S(_walk.Body.Y);
                IEnumerable<MobInfo> pool = _world.Mobs.Where(m => m.State == MobInfo.Ready && !_badSpawns.Contains(m.Spawn));
                pool = name != null ? pool.Where(m => m.Name == name) : pool.Where(m => m.Level <= Level + 1);
                MobInfo mob = pool.OrderBy(m => Math.Abs(m.X - bx) + 2 * Math.Abs(m.Y - by)).FirstOrDefault();
                if (mob == null)
                {
                    if (!TryUntil(() => _world.Mobs.Any(m => m.State == MobInfo.Ready && (name == null ? m.Level <= Level + 1 : m.Name == name)), 20))
                    {
                        Issue($"Không có quái {name ?? "hợp cấp"} sẵn sàng trên bản đồ {_walk.Map.id}: " + string.Join(", ", _world.Mobs.Select(m => $"{m.Name} lv{m.Level} st{m.State}").Distinct()));
                        return false;
                    }
                    continue;
                }
                if (!_walk.GoTo(mob.X, mob.Y, 60, Log))
                {
                    Log($"Không tới được {mob.Name} spawn {mob.Spawn} ({mob.X}, {mob.Y})");
                    _badSpawns.Add(mob.Spawn);
                    continue;
                }
                MobInfo now = _world.Mobs.FirstOrDefault(m => m.Spawn == mob.Spawn);
                if (now == null || now.State != MobInfo.Ready) continue;
                int r = Battle(now);
                if (r == 0) continue; // bị từ chối
                return true;
            }
            Issue($"Thách đấu {name ?? "quái hợp cấp"} không được sau 8 lần");
            return false;
        }

        static readonly MobAiWeights Greedy = new MobAiWeights { piece = new double[] { 3, 1.2, 0.6, 0.6, 0.4, 0.4, 0.3 }, cascade = 1, extraTurn = 5 };

        /// <summary>1 thắng, -1 thua/khác, 0 bị từ chối.</summary>
        int Battle(MobInfo mob)
        {
            BattleStart start = null;
            var rejected = new List<string>();
            BattleEndInfo end = null;
            Action<BattleStart, BattleStartInfo> onStart = (s, _) => start = s;
            Action<string> onReject = t => rejected.Add(t);
            _battle.Started += onStart;
            _battle.Rejected += onReject;
            IDisposable endSub = _net.Router.On(Opcodes.S2C.BattleEnd, f => end = BattleMessages.End(f.Payload));
            try
            {
                if (!_battle.Challenge(mob.Spawn)) { Issue("Challenge() trả false"); return 0; }
                Until(() =>
                {
                    _battle.Tick();
                    return start != null || rejected.Count > 0;
                }, "BattleStart");
                if (start == null)
                {
                    Log($"Thách đấu {mob.Name} spawn {mob.Spawn} bị từ chối: {string.Join("; ", rejected)} (đứng {S(_walk.Body.X)},{S(_walk.Body.Y)}, quái {mob.X},{mob.Y})");
                    _badSpawns.Add(mob.Spawn);
                    return 0;
                }
                _fights++;
                var stage = new JourneyStage(_battle);
                var flow = new BattleFlow(stage, start, new Random(_fights));
                var rng = new Random(_fights);
                Action<bool> onTurn = flow.OnTurn;
                Action<MoveResult> onMoved = flow.OnResult;
                Action<string> onRej = _ => flow.Reject();
                _battle.Turn += onTurn;
                _battle.Moved += onMoved;
                _battle.Rejected += onRej;
                try
                {
                    flow.Begin();
                    _battle.Join();
                    int moves = 0;
                    NetKit.Until(_net, () =>
                    {
                        _walk.Idle();
                        _battle.Tick();
                        flow.Tick();
                        if (flow.AcceptsInput)
                        {
                            List<MobOption> opts = MobAi.Options(flow.Board, Greedy);
                            Move m = opts.Count > 0 ? opts.OrderByDescending(o => o.Score).First().Move : Rules.LegalMoves(flow.Board)[0];
                            if (flow.TryMove(m)) moves++;
                        }
                        return flow.State == BattleFlow.Gone && flow.Ended;
                    }, $"hết trận với {mob.Name}", 300);
                    ulong expBefore = _char.Info.Exp;
                    int lvBefore = Level;
                    TryUntil(() => end != null && (_char.Info.Exp != expBefore || Level != lvBefore || end.Exp == 0 && end.Result != BattleEndInfo.Lost), 3);
                    bool won = flow.Won;
                    if (won) _wins++;
                    else _losses++;
                    Log($"Trận {_fights} với {start.Opponent.Name} lv{start.Opponent.Level}: {(won ? "THẮNG" : "THUA")} sau {moves} nước; +{end?.Exp} EXP +{end?.Xu} Xu, {end?.Drops.Count ?? 0} món rơi; " +
                        $"giờ cấp {Level} EXP {_char.Info.Exp}/{_char.Info.ExpNext} HP {_char.Info.Hp}/{_char.Info.MaxHp}");
                    if (end != null && flow.Reward != null && (int)end.Exp != flow.Reward.Exp) Issue($"EXP màn thưởng {flow.Reward.Exp} khác BattleEnd {end.Exp}");
                    if (Level > lvBefore) Log($"LÊN CẤP {lvBefore} → {Level}: tiềm năng {_char.Info.Potential}, điểm kỹ năng {_char.Info.SkillPoints}");
                    SpendPoints();
                    _walk.Enter(MapPacket.Read(_world.MapPayload), Level, keepPlace: true);
                    return won ? 1 : -1;
                }
                finally
                {
                    _battle.Turn -= onTurn;
                    _battle.Moved -= onMoved;
                    _battle.Rejected -= onRej;
                }
            }
            finally
            {
                _battle.Started -= onStart;
                _battle.Rejected -= onReject;
                endSub.Dispose();
            }
        }
    }

    sealed class JourneyStage : IBattleStage
    {
        readonly RemoteBattle _battle;
        public JourneyStage(RemoteBattle battle) => _battle = battle;
        public void FillBoard(Board board) { }
        public void ClearBoard(Board board) { }
        public void SwapPieces(Move move) { }
        public void SwapBack(Move move) { }
        public void ClearWave(Wave wave, int index, int side) { }
        public void DropWave(Wave wave) { }
        public void ShowTurn(int side, bool changed) { }
        public void ClockStarted(int startTick, int turnMs) { }
        public void ClockStopped() { }
        public void ShowHint(Move move) { }
        public void HideHint() { }
        public void ApplyUnits(MoveResult result) { }
        public bool FightersSettled => true;
        public void TakeEnd(bool won) { }
        public void ShowEnd(bool won) { }
        public void ShowNoMoves() { }
        public void Leave() { }
        public void MobGlide(Move move) { }
        public void MobCursor(Move move) { }
        public void Waiting(bool on) { }
        public void Sound(string key) { }
        public void SendSwap(Move move) => _battle.Swap(move);
        public void SendSkill(int skill) => _battle.UseSkill(skill);
        public void SendItem(int slot) => _battle.UseItem(slot);
        public int CastSkill(MoveResult result) => 0;
        public void RequestMobMove() => _battle.RequestMobMove();
    }

    /// <summary>Đi lại bằng vật lý client: tìm đường bằng cách thử các thao tác phím trên bản sao <see cref="PlatformBody"/>, rồi bấm thật theo nhịp 40 ms.</summary>
    sealed class Walker
    {
        readonly NetClient _net;
        readonly RemoteWorld _world;
        readonly Stopwatch _clock = Stopwatch.StartNew();
        long _next;
        public PlatformBody Body;
        public MapData Map;
        public int Corrections;

        public Walker(NetClient net, RemoteWorld world)
        {
            _net = net;
            _world = world;
            world.PositionCorrected += (x, y) =>
            {
                Corrections++;
                Body?.Place(x * MapSpec.ClientPerServer, y * MapSpec.ClientPerServer);
                Sent.Add($"<-Position ({x},{y})");
            };
        }

        public void Enter(MapData m, int level, bool keepPlace = false)
        {
            if (keepPlace && Body != null && Map != null && Map.id == m.id)
            {
                Body.SetLevel(level);
                return;
            }
            Map = m;
            // Như WorldScreen.ShowServerMap: chỗ chân của server đổi về góc trên-trái kiểu game gốc rồi MapSpawn.Feet.
            (int px, int py) = MapSpawn.FromServerFeet(m.x, m.y);
            (float fx, float fy) = MapSpawn.Feet(px, py);
            Body = PlatformBody.Spawn(m.layout, fx, fy, MapSpawn.StartState);
            Body.SetLevel(level);
            _next = _clock.ElapsedMilliseconds;
        }

        /// <summary>Đứng yên mà vẫn chạy vật lý (rơi xuống đất) và báo vị trí, như client đang mở bản đồ.</summary>
        public void Idle()
        {
            if (Body == null) return;
            while (_clock.ElapsedMilliseconds >= _next)
            {
                Body.Step(0, 0, false);
                _next += 40;
                Report();
            }
        }

        public readonly List<string> Sent = new List<string>();
        void Report()
        {
            long ms = _clock.ElapsedMilliseconds;
            if (_world.ReportMove(Body.X, Body.Y, (int)Body.State, Body.FacingRight, ms))
            {
                Sent.Add($"{ms}ms ({RemoteWorld.ToServer(Body.X)},{RemoteWorld.ToServer(Body.Y)}) {Body.State}");
                if (Sent.Count > 12) Sent.RemoveAt(0);
            }
        }

        public bool GoTo(int tx, int ty, int range, Action<string> log)
        {
            for (int attempt = 0; attempt < 4; attempt++)
            {
                if (!Body.OnLadder && Dist(Body, tx, ty) <= range) return true;
                List<Input> path = Plan(Body, tx * MapSpec.ClientPerServer, ty * MapSpec.ClientPerServer, range * MapSpec.ClientPerServer);
                if (path == null)
                {
                    log($"[{LastPlan}] Không tìm được đường từ ({RemoteWorld.ToServer(Body.X)}, {RemoteWorld.ToServer(Body.Y)}) tới ({tx}, {ty})");
                    return false;
                }
                int c0 = Corrections;
                _next = Math.Max(_next, _clock.ElapsedMilliseconds);
                int i = 0;
                NetKit.Until(_net, () =>
                {
                    while (_clock.ElapsedMilliseconds >= _next && i < path.Count && Corrections == c0)
                    {
                        Input k = path[i++];
                        Body.Step(k.Dir, k.Vertical, k.Jump);
                        _next += 40;
                        Report();
                    }
                    return i >= path.Count || Corrections != c0;
                }, "đi theo đường", path.Count / 20 + 20);
                // đứng lại hẳn rồi báo dừng
                float lx = float.NaN, ly = float.NaN;
                int still = 0;
                long lastStep = Body.Steps;
                NetKit.Until(_net, () =>
                {
                    Idle();
                    if (Body.Steps != lastStep)
                    {
                        lastStep = Body.Steps;
                        still = Body.X == lx && Body.Y == ly ? still + 1 : 0;
                        lx = Body.X;
                        ly = Body.Y;
                    }
                    return Body.State == MoveState.Stand || still >= 3 || Corrections != c0;
                }, "đứng lại", 10);
                if (_world.FlushMove(Body.X, Body.Y, (int)Body.State, Body.FacingRight, _clock.ElapsedMilliseconds))
                    Sent.Add($"flush ({RemoteWorld.ToServer(Body.X)},{RemoteWorld.ToServer(Body.Y)}) {Body.State}");
                DateTime t = DateTime.UtcNow.AddMilliseconds(250);
                NetKit.Until(_net, () =>
                {
                    Idle();
                    return DateTime.UtcNow > t;
                }, "chờ server", 5);
                if (Corrections != c0)
                {
                    log($"Bị kéo về khi đi tới ({tx}, {ty}), thử lại. Các gói Move cuối: {string.Join(" | ", Sent)}");
                    int cc = (int)(Body.X / MapSpec.ClientTile), rr = (int)(Body.Y / MapSpec.ClientTile);
                    for (int row = rr - 2; row <= rr + 1; row++)
                        log($"  hàng {row}: " + string.Join(" ", Enumerable.Range(cc - 3, 8).Select(col => $"{col}:{Map.layout.Type(row, col):x2}")));
                    continue;
                }
                if (Dist(Body, tx, ty) <= range) return true;
            }
            return false;
        }

        static double Dist(PlatformBody b, int tx, int ty) =>
            Math.Sqrt(Math.Pow(RemoteWorld.ToServer(b.X) - tx, 2) + Math.Pow(RemoteWorld.ToServer(b.Y) - ty, 2));

        public readonly struct Input
        {
            public readonly int Dir, Vertical;
            public readonly bool Jump;
            public Input(int d, int v, bool j) { Dir = d; Vertical = v; Jump = j; }
        }

        static readonly MethodInfo Mwc = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);
        static readonly FieldInfo[] Fields = typeof(PlatformBody).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);

        static PlatformBody Clone(PlatformBody b)
        {
            var c = (PlatformBody)Mwc.Invoke(b, null);
            foreach (FieldInfo f in Fields)
            {
                object v = f.GetValue(b);
                if (v is Array a) f.SetValue(c, a.Clone());
                else if (v is FrameTicks) f.SetValue(c, Mwc.Invoke(v, null));
                else if (v is Delegate) f.SetValue(c, null);
            }
            return c;
        }

        // Các thao tác thử từ một chỗ nghỉ: chạy ngắn/dài, nhảy chéo, nhảy thẳng, giữ lên (thang), giữ xuống (thang, xuống bục).
        static IEnumerable<List<Input>> Macros(PlatformBody b)
        {
            foreach (int d in new[] { -1, 1 })
            {
                foreach (int n in new[] { 3, 8, 24 }) yield return Enumerable.Repeat(new Input(d, 0, false), n).ToList();
                var jump = new List<Input> { new Input(d, 0, true) };
                jump.AddRange(Enumerable.Repeat(new Input(d, 0, false), 40));
                yield return jump;
                var hop = new List<Input> { new Input(0, 0, true) };
                hop.AddRange(Enumerable.Repeat(new Input(0, 0, false), 6));
                hop.AddRange(Enumerable.Repeat(new Input(d, 0, false), 34));
                yield return hop;
            }
            yield return new List<Input> { new Input(0, 0, true) };
            yield return Enumerable.Repeat(new Input(0, -1, false), b.OnLadder ? 40 : 1).ToList();
            yield return Enumerable.Repeat(new Input(0, 1, false), b.OnLadder ? 40 : 2).ToList();
        }

        static bool Rest(PlatformBody b, int still) => b.State == MoveState.Stand || still >= 3;

        /// <summary>Đường ngắn nhất (theo số tick) tới chỗ đứng cách đích (đơn vị client) tối đa <paramref name="range"/>.</summary>
        public static string LastPlan = "";

        static List<Input> Plan(PlatformBody start, float tx, float ty, float range)
        {
            var seen = new Dictionary<(int, int, bool), int>();
            var queue = new MinHeap<(PlatformBody body, List<Input> path)>();
            queue.Enqueue((Clone(start), new List<Input>()), 0);
            int expanded = 0;
            while (queue.TryDequeue(out var node, out int cost))
            {
                PlatformBody b = node.body;
                if (!b.OnLadder && Math.Sqrt((b.X - tx) * (b.X - tx) + (b.Y - ty) * (b.Y - ty)) <= range) return node.path;
                var key = ((int)(b.X / 10), (int)(b.Y / 10), b.OnLadder);
                if (seen.TryGetValue(key, out int c) && c <= cost) continue;
                seen[key] = cost;
                if (++expanded > 6000) { LastPlan = $"quá 6000 nút, start {start.State} ({start.X},{start.Y})"; return null; }
                foreach (List<Input> macro in Macros(b))
                {
                    PlatformBody t = Clone(b);
                    var path = new List<Input>(node.path);
                    foreach (Input k in macro)
                    {
                        t.Step(k.Dir, k.Vertical, k.Jump);
                        path.Add(k);
                    }
                    int still = 0;
                    for (int n = 0; n < 120 && !Rest(t, still); n++)
                    {
                        float x = t.X, y = t.Y;
                        t.Step(0, 0, false);
                        path.Add(new Input(0, 0, false));
                        still = t.X == x && t.Y == y ? still + 1 : 0;
                    }
                    if (!Rest(t, still)) continue;
                    // heuristic nhẹ: ưu tiên gần đích (A* không chặt)
                    int h = (int)(Math.Abs(t.X - tx) / 13);
                    queue.Enqueue((t, path), path.Count + h);
                }
            }
            LastPlan = $"hết nút sau {expanded}, {seen.Count} chỗ, start {start.State} ({start.X},{start.Y}); xa nhất: {string.Join(" ", seen.Keys.OrderBy(k => Math.Abs(k.Item1 * 10 - tx)).Take(5))}";
            return null;
        }
    }

    /// <summary>Hàng đợi ưu tiên nhỏ nhất trước; Unity (.NET Standard 2.1) không có PriorityQueue.</summary>
    sealed class MinHeap<T>
    {
        readonly List<(T item, int key)> _a = new List<(T, int)>();

        public void Enqueue(T item, int key)
        {
            _a.Add((item, key));
            for (int i = _a.Count - 1; i > 0;)
            {
                int p = (i - 1) / 2;
                if (_a[p].key <= _a[i].key) break;
                (_a[p], _a[i]) = (_a[i], _a[p]);
                i = p;
            }
        }

        public bool TryDequeue(out T item, out int key)
        {
            if (_a.Count == 0)
            {
                item = default;
                key = 0;
                return false;
            }
            (item, key) = _a[0];
            _a[0] = _a[_a.Count - 1];
            _a.RemoveAt(_a.Count - 1);
            for (int i = 0; ;)
            {
                int l = 2 * i + 1, r = l + 1, m = i;
                if (l < _a.Count && _a[l].key < _a[m].key) m = l;
                if (r < _a.Count && _a[r].key < _a[m].key) m = r;
                if (m == i) break;
                (_a[m], _a[i]) = (_a[i], _a[m]);
                i = m;
            }
            return true;
        }
    }
}
