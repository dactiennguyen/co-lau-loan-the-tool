using System;
using System.Collections.Generic;
using Games.Core.Controls;
using Games.Core.Map;

namespace Games.Core.Quest
{
    /// <summary>Một con quái trên bản đồ theo cách tìm đường đọc (<c>sqkf</c>): chỉ số trong danh sách quái, mã spawn, loại
    /// (<c>sqkf.k.j</c>, mã loại quái của server) và hộp <c>j</c> (trái, đỉnh, rộng, cao; đơn vị client).</summary>
    public readonly struct PathMob
    {
        public readonly int Index;
        public readonly uint Spawn;
        public readonly int Type;
        public readonly int Left, Top, Width, Height;

        public PathMob(int index, uint spawn, int type, int left, int top, int width, int height)
        {
            Index = index;
            Spawn = spawn;
            Type = type;
            Left = left;
            Top = top;
            Width = width;
            Height = height;
        }

        /// <summary>Khoá của danh sách đen <c>sqa.A</c>: mã spawn, Offline (không có mã) thì chỉ số.</summary>
        public long Key => Spawn != 0 ? Spawn : -(Index + 1L);
    }

    /// <summary>Một cổng đang vẽ trên bản đồ (<c>sqii</c>): mã bản ghi, loại theo hình (0 biển, 1 vòng xoáy), hướng biển
    /// (<c>sqii.d</c>) và hộp bản ghi <c>jn</c> (d, e, f, g).</summary>
    public readonly struct PathGate
    {
        public readonly uint Id;
        public readonly int Type;
        public readonly int Dir;
        public readonly (int left, int top, int width, int height) Record;

        public PathGate(uint id, int type, int dir, (int left, int top, int width, int height) record)
        {
            Id = id;
            Type = type;
            Dir = dir;
            Record = record;
        }
    }

    /// <summary>Những gì <see cref="QuestPath"/> đọc ở mỗi tick (và lúc bắt đầu); màn bản đồ dựng lại mỗi tick.</summary>
    public sealed class QuestPathInput
    {
        public PlatformBody? Body;
        public KeyFeed? Feed;
        public IReadOnlyList<MapPlace> Places = Array.Empty<MapPlace>();
        public IReadOnlyList<PathMob> Mobs = Array.Empty<PathMob>();
        public IReadOnlyList<PathGate> Gates = Array.Empty<PathGate>();
        /// <summary>Cổng nhân vật đang chạm (<c>sqir.N</c>, <c>MapView.GateNear</c>); null khi không chạm.</summary>
        public uint? NearGate;
        public int MapId;
        /// <summary>Cấp nhân vật (<c>sqa.k()</c> = <c>sqin.f.M</c>).</summary>
        public int Level;
        public MapGraph Graph = MapGraph.None;
        /// <summary>Nhiệm vụ, bước đang làm và đích của bước (<c>sqin.r</c>, <c>sqpo</c>).</summary>
        public int QuestId = -1, StepIndex = -1, Kind;
        public long Target = -1;
        public IReadOnlyList<int> Maps = Array.Empty<int>();
        /// <summary>Số lần mở bản đồ (cảnh); đổi là cảnh mới.</summary>
        public int Scene;
        /// <summary><c>sqir.d()</c> (= P &amp;&amp; !O): cảnh đã sẵn sàng; remake: có bản đồ và không có hộp VS.</summary>
        public bool SceneReady = true;
        /// <summary><c>sqir.e()</c> (= aa): hộp "Vui lòng chờ..." của cổng đang mở.</summary>
        public bool GateWaiting;
        /// <summary><c>com.g.e.sqex.a(Stage)</c>: có cửa sổ modal (remake: cửa sổ HUD hay hộp thoại NPC).</summary>
        public bool Modal;
    }

    // docs/app/quest-pathfind.md
    /// <summary>
    /// "Ấn để tìm đường" như <c>com.mh.b.sqa</c> của game gốc: bắt đầu từ bước nhiệm vụ đang làm (<c>sqa.a(sqpo)</c> 0x1a2c978),
    /// mỗi tick (<c>sqa.a(sqir)</c> 0x1a393fc) tìm chặng qua bản đồ (<see cref="MapRoute"/>) rồi đích trên bản đồ này (NPC, quái
    /// gần nhất, cổng của chặng), tìm đường trong một tick (<see cref="PathPlanner"/>) và đi theo vòng kín (<see cref="PathFollower"/>),
    /// tới nơi thì nói chuyện, chọn quái hay bấm "Vào".
    /// </summary>
    public sealed class QuestPath
    {
        public bool Active { get; private set; }
        public int Kind { get; private set; }
        public long Target { get; private set; } = -1;
        public int QuestId { get; private set; } = -1;
        public int StepIndex { get; private set; } = -1;
        /// <summary><c>sqa.q</c>: số lần đi hỏng.</summary>
        public int Failures { get; private set; }

        /// <summary>Đồ thị đã thử của bộ tìm đường (<c>sql.d</c>), giữ qua các lần tìm.</summary>
        public readonly PathGraphs Graphs = new PathGraphs();
        /// <summary>Lần tìm gần nhất (để đo, log).</summary>
        public PathSearchInfo LastSearch { get; private set; } = new PathSearchInfo();

        IReadOnlyList<int> _maps = Array.Empty<int>();
        PathFollower? _follower; // sqa.n
        int _goalX = int.MinValue, _goalY = int.MinValue; // sqa.o, sqa.p
        readonly HashSet<long> _blacklist = new HashSet<long>(); // sqa.A
        bool _pressed; // sqa.s: đã bấm "Vào" / đang chờ cổng
        bool _crossing; // sqa.t: đã qua cổng của chặng, chờ cảnh mới
        int _crossTicks; // sqa.x
        int _crossScene; // sqa.v
        int _nextMap = -1; // sqa.u
        int _gateTicks; // sqa.w
        int _finishedKey = -1; // bản làm lại: khoá nơi đường hết lần trước mà chưa tới đích
        PathGoal _finishedGoal; // và đích lúc đó

        /// <summary>Bản đồ kế của chặng đang đi (<c>sqa.u</c>), −1 khi không đi chặng nào.</summary>
        public int NextMap => _nextMap;
        /// <summary>Đã qua cổng của chặng và đang chờ cảnh mới (<c>sqa.t</c>).</summary>
        public bool Crossing => _crossing;
        /// <summary>Có đường đang đi (<c>sqa.n</c> khác null).</summary>
        public bool HasPath => _follower != null;

        public enum Outcome
        {
            /// <summary>Không đụng phím (chờ cảnh, chờ cổng).</summary>
            Idle,
            /// <summary>Đưa <see cref="QuestPathTick.Mask"/> vào cần ảo.</summary>
            Walking,
            /// <summary>Tới NPC: nhả phím, chọn và nói chuyện (<see cref="QuestPathTick.Npc"/>).</summary>
            ArrivedNpc,
            /// <summary>Tới quái: nhả phím, chọn và quay mặt (<see cref="QuestPathTick.Mob"/>, <see cref="QuestPathTick.FaceRight"/>).</summary>
            ArrivedMob,
            /// <summary>Đứng ở cổng của chặng: nhả phím, bấm "Vào" như nút HUD (<c>sqir.g()</c> 0xf089a8).</summary>
            EnterGate,
            /// <summary>Đã dừng; <see cref="QuestPathTick.Error"/> là lý do (None: dừng im).</summary>
            Stopped,
        }

        /// <summary>
        /// Bắt đầu (<c>sqa.a(sqpo)</c> 0x1a2c978 rồi <c>sqe.a(ZZ, sqj)</c> 0x1a6a83c): chưa có đồ thị → <see cref="QuestPathError.NotReady"/>;
        /// bước không tự tìm đường được (<c>sqz.a</c>: loại 1–4 và có ít nhất một bản đồ) → <see cref="QuestPathError.NotRoutable"/>;
        /// không có chặng → <see cref="QuestPathError.NoRoute"/> hay <see cref="QuestPathError.LevelTooLow"/>; được thì <c>j()</c>, ghi
        /// nhiệm vụ, bước, q = 0.
        /// </summary>
        public QuestPathError Start(QuestPathInput input)
        {
            Stop();
            bool ready = !input.Graph.Empty;
            bool ok = input.Kind >= QuestPathSpec.KindNpc && input.Kind <= QuestPathSpec.KindMap && input.Maps != null && input.Maps.Count >= 1;
            MapRouteResult? route = ready && input.Body != null ? MapRoute.Find(input.Graph, input.MapId, input.Maps!, input.Level) : (MapRouteResult?)null;
            if (!ready) return QuestPathError.NotReady;
            if (!ok) return QuestPathError.NotRoutable;
            if (route == null || route.Value.Leg == null) return route != null && route.Value.LevelBlocked ? QuestPathError.LevelTooLow : QuestPathError.NoRoute;
            Active = true;
            Kind = input.Kind;
            Target = input.Target;
            _maps = input.Maps!;
            QuestId = input.QuestId;
            StepIndex = input.StepIndex;
            Failures = 0;
            return QuestPathError.None;
        }

        /// <summary><c>sqa.e()</c> / <c>sqa.g()</c> / <c>j()</c>: dừng, quên đường, chặng, danh sách đen.</summary>
        public void Stop()
        {
            Active = false;
            Target = -1;
            Kind = QuestPathSpec.KindNone;
            _maps = Array.Empty<int>();
            Reset();
            _crossing = false;
            _pressed = false;
            _nextMap = -1;
        }

        void Reset()
        {
            _follower = null;
            _goalX = _goalY = int.MinValue;
            _blacklist.Clear();
            _gateTicks = 0;
            _finishedKey = -1;
        }

        /// <summary><c>sqa.f()</c> 0x251ea2c (server kéo nhân vật về): chỉ bỏ đường (n = null) để tìm lại, không tính lần hỏng.</summary>
        public void Corrected()
        {
            if (Active) _follower = null;
        }

        /// <summary>
        /// <c>sqa.h()</c> 0x1a37aa4 khi có bản đồ mới (s2c/13): đang bấm "Vào" của chặng (<c>s</c>) hay hộp chờ cổng đang mở
        /// (<c>aa</c>) thì t = 1, x = 0, s = 0, v = cảnh cũ; không thì bản đồ đổi vì lý do khác: dừng im.
        /// </summary>
        public void MapLoaded(bool gateWaiting, int oldScene)
        {
            if (!Active) return;
            if (_pressed || gateWaiting)
            {
                _crossing = true;
                _crossTicks = 0;
                _pressed = false;
                _crossScene = oldScene;
            }
            else Stop();
        }

        /// <summary><c>sqir.z()</c> → <c>sqa.i()</c> 0x1a38914: cổng bị từ chối hay hết 10 s mà đang bấm "Vào" thì dừng im.</summary>
        public bool GateRefused()
        {
            if (!Active || !_pressed) return false;
            Stop();
            return true;
        }

        /// <summary>Một tick 40 ms (<c>sqa.a(sqir)</c> 0x1a393fc), trước khi nhân vật bước.</summary>
        public QuestPathTick Tick(QuestPathInput input)
        {
            if (!Active) return QuestPathTick.Stop(QuestPathError.None, false);
            if (input.Body == null) return QuestPathTick.Idle;
            // t: đã bấm "Vào" của chặng. Cùng cảnh thì đếm tới 375; cảnh mới chưa sẵn sàng thì đếm; cảnh mới đúng bản đồ kế thì
            // bắt đầu lại chặng ngay trong tick này; sai bản đồ thì dừng im.
            if (_crossing)
            {
                if (input.Scene == _crossScene)
                {
                    if (++_crossTicks > QuestPathSpec.GateWaitTicks) return StopNow(QuestPathError.None);
                    return QuestPathTick.Idle;
                }
                if (!input.SceneReady)
                {
                    _crossTicks++;
                    return QuestPathTick.Idle;
                }
                if (input.MapId != _nextMap) return StopNow(QuestPathError.None);
                _crossing = false;
                Failures = 0;
                Reset();
            }
            if (!input.SceneReady) return QuestPathTick.Idle;
            if (input.GateWaiting)
            {
                _pressed = true;
                return QuestPathTick.Idle;
            }
            if (input.Modal) return StopNow(QuestPathError.None);
            // sqe.a(l, m, sqmj.a, sqmj.h) 0x1a6aee0: nhiệm vụ hay bước đổi thì sqa.e(), không nhắn.
            if (input.QuestId != QuestId || input.StepIndex != StepIndex) return StopNow(QuestPathError.None);

            MapRouteResult route = MapRoute.Find(input.Graph, input.MapId, _maps, input.Level);
            if (route.Leg == null) return StopNow(route.LevelBlocked ? QuestPathError.LevelTooLow : QuestPathError.NoRoute);
            Goal goal;
            if (!route.Leg.Value.IsOnMap)
            {
                _nextMap = route.Leg.Value.Next;
                if (!LegGoal(input, route.Leg.Value.Portal, out goal)) return StopNow(QuestPathError.NoRoute);
            }
            else
            {
                switch (Kind)
                {
                    case QuestPathSpec.KindNpc:
                        MapPlace? npc = FindNpc(input.Places, Target);
                        if (npc == null) return StopNow(QuestPathError.NoRoute);
                        goal = NpcGoal(npc);
                        break;
                    case QuestPathSpec.KindMob:
                    case QuestPathSpec.KindBoss:
                        int m = Nearest(input.Mobs, (int)Target, PathBody.CenterX(input.Body), PathBody.Bottom(input.Body), _blacklist);
                        if (m < 0) return StopNow(Kind == QuestPathSpec.KindBoss ? QuestPathError.NoBoss : QuestPathError.NoRoute);
                        goal = MobGoal(input.Mobs[m]);
                        break;
                    case QuestPathSpec.KindMap:
                        // sqc.a() (f = 1): đã ở bản đồ đích, sqa.e() im.
                        return StopNow(QuestPathError.None);
                    default:
                        return StopNow(QuestPathError.NotRoutable);
                }
            }
            return Walk(input, goal);
        }

        enum GoalKind { Npc, Mob, Gate }

        readonly struct Goal
        {
            public readonly GoalKind Kind;
            public readonly PathGoal Box;
            public readonly MapPlace? Npc;
            public readonly PathMob Mob;
            public readonly PathGate Gate;

            public Goal(GoalKind kind, PathGoal box, MapPlace? npc, PathMob mob, PathGate gate)
            {
                Kind = kind;
                Box = box;
                Npc = npc;
                Mob = mob;
                Gate = gate;
            }
        }

        // Bộ đi sqa.a(sqir, sqlp, sqs, sqc) 0x1a50424.
        QuestPathTick Walk(QuestPathInput input, Goal goal)
        {
            PlatformBody body = input.Body!;
            if (goal.Box.Contains(body))
            {
                _follower = null;
                return Arrive(input, goal);
            }
            // Chỉ khi nhân vật đứng (trạng thái 0) mới xét đích và tìm; phím đang giữ không xét (t18_gate.py). Đang chạy, nhảy,
            // rơi thì đi tiếp đường cũ dù đích dời, o/p giữ nguyên (giả lập 0x1a50424 với sqlp.j = 1 và 6, quest-pathfind.md
            // #đích-dời-khi-đang-chạy): nên đuổi quái đang đi không bấm/nhả phím mỗi tick.
            bool retarget = false;
            if (body.State == MoveState.Stand)
            {
                // sqe.a(o, p, a, b, 0) 0x1a6b074: có đường mà đích dời dù 1 px thì bỏ đường, tìm lại ngay tick này. Bản làm lại
                // (quest-pathfind.md#đích-dời-khi-đang-chạy): giữ đường khi chỗ cuối của nó vẫn trong hộp đích mới. Đi bộ thân đứng
                // một tick giữa hai bước, nên đuổi quái đang đi thì tìm lại ở mỗi bước, có chỗ lật qua lại giữa hai đường bằng chi phí
                // (M2, chạy lấy đà trái hay phải). Đeo cánh thì bay liền các ô, không đứng giữa đường (#bay-liền-không-khựng).
                if (_follower != null && (goal.Box.X != _goalX || goal.Box.Y != _goalY) && !_follower.EndsIn(goal.Box))
                {
                    _follower = null;
                    retarget = true;
                }
            }
            else if (_follower == null)
            {
                // Bản làm lại: treo yên giữa thang (trạng thái 2) không bao giờ về đứng, game gốc thì chờ mãi không nhắn; giữ xuống
                // leo hết thang cho tới khi đứng rồi tìm.
                return QuestPathTick.Walk(body.State == MoveState.Ladder ? StickSpec.Down : 0);
            }
            if (_follower == null)
            {
                // Bản làm lại, đeo cánh: thân giữ sẵn của một khoá có thể ở chỗ khác thân thật trong cùng ô (lơ lửng hay sát đất vài
                // px quyết định có ĐÁP, vào hộp quái được không), nên mỗi lần tìm dựng đồ thị mới từ thân thật
                // (quest-pathfind.md#bay-khi-đeo-cánh). Tìm lại vì quái dời chỗ (đuổi quái đang đi, mỗi bước một lần) thì giữ đồ thị:
                // dựng mới tốn tới ~120 ms mỗi lần (quest-pathfind.md#thời-gian), đường đó hỏng thì lần tìm sau mới dựng lại.
                if (body.Flying && !retarget) Graphs.Clear();
                var info = new PathSearchInfo();
                List<PathStep>? path = PathPlanner.Find(Graphs, body, input.Feed, goal.Box, info);
                LastSearch = info;
                if (path == null)
                {
                    // Quái: thêm vào danh sách đen, tick sau chọn con khác, không nhắn. Đích khác: "Không tìm được đường tới đích".
                    if (goal.Kind == GoalKind.Mob)
                    {
                        _blacklist.Add(goal.Mob.Key);
                        return QuestPathTick.Walk(0);
                    }
                    return StopNow(QuestPathError.NoRoute);
                }
                _follower = new PathFollower(path);
                // o, p chỉ ghi lúc tìm được đường.
                _goalX = goal.Box.X;
                _goalY = goal.Box.Y;
            }
            PathFollower.Status s = _follower.Tick(body, out int mask, input.Feed);
            if (s == PathFollower.Status.Running) return QuestPathTick.Walk(mask);
            _follower = null;
            // Hết đường mà chưa tới hộp đích: tìm lại ở tick sau, q giữ nguyên (t17 nextbN). Bản làm lại: hết đường lần thứ hai
            // liền ở cùng khoá với cùng đích thì đường tìm ra không đưa tới được (thân giữ sẵn khác thân thật), tính là đi hỏng thay
            // vì đi đi lại lại mãi không nhắn (quest-pathfind.md#hết-đường-hai-lần).
            if (s == PathFollower.Status.Finished)
            {
                int key = PathBody.Key(body);
                if (key != _finishedKey || !goal.Box.Equals(_finishedGoal))
                {
                    _finishedKey = key;
                    _finishedGoal = goal.Box;
                    return QuestPathTick.Walk(0);
                }
                _finishedKey = -1;
            }
            return Failed();
        }

        // q++; lần thứ tư (q > 3) thì "Bị kẹt, đã dừng tìm đường".
        QuestPathTick Failed()
        {
            _follower = null;
            if (++Failures > QuestPathSpec.StuckAfter) return StopNow(QuestPathError.Stuck);
            return QuestPathTick.Walk(0);
        }

        // sqa.a(sqir, sqlp, sqc) 0x1a5a9a4.
        QuestPathTick Arrive(QuestPathInput input, Goal goal)
        {
            PlatformBody body = input.Body!;
            switch (goal.Kind)
            {
                case GoalKind.Npc:
                    int left = NpcPlacement.RecordLeft(goal.Npc!.x), top = NpcPlacement.RecordTop(goal.Npc.y);
                    if (!Arrived(body, left, top)) return Failed();
                    Stop();
                    return new QuestPathTick(Outcome.ArrivedNpc, 0, goal.Npc, default, false, QuestPathError.None);
                case GoalKind.Mob:
                    // Nhả phím, chọn quái (sqlp.a(mob)), quay mặt sqlp.g(cx > a ? 4 : 8), sqa.e().
                    bool right = !(PathBody.CenterX(body) > goal.Box.X);
                    Stop();
                    return new QuestPathTick(Outcome.ArrivedMob, 0, null, goal.Mob, right, QuestPathError.None);
                default:
                    if (input.NearGate == goal.Gate.Id)
                    {
                        // Đúng bản ghi: nhả phím, s = 1, sqir.g() (lệnh 101 như nút "Vào"), không phải bấm phím.
                        _pressed = true;
                        return new QuestPathTick(Outcome.EnterGate, 0, null, default, false, QuestPathError.None);
                    }
                    _gateTicks++;
                    if (_gateTicks <= QuestPathSpec.GateNudgeTicks) return QuestPathTick.Walk(GateNudge(body, goal));
                    // w lên 51: n = null, q++. Game gốc đưa w về 0 ở đâu còn mở (docs/app/quest-pathfind.md#còn-mở mục 4); project đặt
                    // 05/12: bắt đầu lại lượt đẩy, để quá 3 lần thì "Bị kẹt" thay vì đứng im mãi trong hộp cổng.
                    _gateTicks = 0;
                    return Failed();
            }
        }

        // Biển (sqfu): sqe.b(sqii.d) 0x1a6c914, d = 0 → 4 (trái), khác → 8 (phải). Vòng xoáy: 8 khi trái + 12 < a, không thì 4.
        static int GateNudge(PlatformBody body, Goal goal)
        {
            if (goal.Gate.Type == MapPlace.Vortex)
                return PathBody.Left(body) + QuestPathSpec.VortexNudgeInset < goal.Box.X ? StickSpec.Right : StickSpec.Left;
            return goal.Gate.Dir == MapEntitySpec.Portal.FacesLeft ? StickSpec.Left : StickSpec.Right;
        }

        QuestPathTick StopNow(QuestPathError error)
        {
            Stop();
            return QuestPathTick.Stop(error, true);
        }

        /// <summary>
        /// Hộp chặng cổng <c>sqa.a(sqi, sqlp)</c> 0x1a40cbc: chỗ đầu có mã cổng (<c>sqa.a(sqi.b)</c>); là NPC thì hộp NPC; không thì
        /// (d + f/2, e + g/2 + cao/2) ± (max(1, (f + rộng)/2 − 6), max(1, (g + cao)/2 − 6)).
        /// </summary>
        bool LegGoal(QuestPathInput input, uint portal, out Goal goal)
        {
            goal = default;
            MapPlace? place = null;
            foreach (MapPlace p in input.Places)
                if (p.id == portal)
                {
                    place = p;
                    break;
                }
            if (place == null) return false;
            if (place.type == MapPlace.Npc)
            {
                goal = NpcGoal(place);
                return true;
            }
            foreach (PathGate g in input.Gates)
                if (g.Id == portal)
                {
                    goal = new Goal(GoalKind.Gate, GateBox(g.Record), null, default, g);
                    return true;
                }
            return false;
        }

        public static PathGoal GateBox((int left, int top, int width, int height) r)
        {
            int w = (int)PhysicsSpec.Width, h = (int)PhysicsSpec.Height;
            return new PathGoal(r.left + r.width / 2, r.top + r.height / 2 + h / 2,
                Math.Max(1, (r.width + w) / 2 - QuestPathSpec.GateBoxInset), Math.Max(1, (r.height + h) / 2 - QuestPathSpec.GateBoxInset));
        }

        /// <summary>Hộp NPC <c>sqa.a(sqkv, sqlp)</c> 0x1a4470c: (jn.d + rộng/2, jn.e + cao) ± (48, 34).</summary>
        public static PathGoal NpcBox(int recordLeft, int recordTop) =>
            new PathGoal(recordLeft + (int)PhysicsSpec.Width / 2, recordTop + (int)PhysicsSpec.Height, QuestPathSpec.GoalDx, QuestPathSpec.GoalDy);

        static Goal NpcGoal(MapPlace npc) =>
            new Goal(GoalKind.Npc, NpcBox(NpcPlacement.RecordLeft(npc.x), NpcPlacement.RecordTop(npc.y)), npc, default, default);

        /// <summary>Hộp quái <c>sqa.a22</c> 0x1a48c0c: (j.a + j.c/2, j.b + j.d) ± (max(1, 39 + rộng/2 + w/2 − 12), 24).</summary>
        public static PathGoal MobBox(int left, int top, int width, int height) =>
            new PathGoal(left + width / 2, top + height,
                Math.Max(1, QuestPathSpec.MobReach + (int)PhysicsSpec.Width / 2 + width / 2 - QuestPathSpec.MobBoxInset), QuestPathSpec.MobBoxDy);

        static Goal MobGoal(PathMob m) => new Goal(GoalKind.Mob, MobBox(m.Left, m.Top, m.Width, m.Height), null, m, default);

        /// <summary>
        /// Quái gần nhất <c>sqa.a25</c> 0x1a4cfa0 + <c>sqe.a([I[IIII)I</c> 0x1a6c59c: cùng loại, không trong danh sách đen; điểm quái
        /// (giữa, đáy), điểm nhân vật (giữa, đáy); nhỏ nhất dx² + 4·dy² (long), bằng nhau giữ con trước; không có thì −1.
        /// </summary>
        public static int Nearest(IReadOnlyList<PathMob> mobs, int type, int heroX, int heroBottom, ICollection<long>? blacklist = null)
        {
            int best = -1;
            long bestD = 0;
            for (int i = 0; i < mobs.Count; i++)
            {
                PathMob m = mobs[i];
                if (m.Type != type || (blacklist != null && blacklist.Contains(m.Key))) continue;
                long dx = m.Left + m.Width / 2 - heroX, dy = m.Top + m.Height - heroBottom;
                long d = dx * dx + 4 * dy * dy;
                if (best < 0 || d < bestD)
                {
                    best = i;
                    bestD = d;
                }
            }
            return best;
        }

        static MapPlace? FindNpc(IReadOnlyList<MapPlace> places, long id)
        {
            if (places == null) return null;
            foreach (MapPlace p in places)
                if (p.type == MapPlace.Npc && p.id == id) return p;
            return null;
        }

        /// <summary>sqe.a(IIIIII) 0x1a6b764 với hộp sqa.a(sqkv, sqlp) 0x1a4470c.</summary>
        public static bool InGoal(PlatformBody b, int recordLeft, int recordTop) => NpcBox(recordLeft, recordTop).Contains(b);

        /// <summary>sqe.b(IIII) 0x1a6bf20 trong sqa.a(sqir, sqlp, sqc) 0x1a5a9a4.</summary>
        public static bool Arrived(PlatformBody b, int recordLeft, int recordTop) =>
            Math.Abs(PathBody.Left(b) - recordLeft) < QuestPathSpec.ArriveDx && Math.Abs(PathBody.Top(b) - recordTop) < QuestPathSpec.ArriveDy;
    }

    /// <summary>Kết quả một tick của <see cref="QuestPath"/>.</summary>
    public readonly struct QuestPathTick
    {
        public readonly QuestPath.Outcome Outcome;
        public readonly int Mask;
        public readonly MapPlace? Npc;
        public readonly PathMob Mob;
        public readonly bool FaceRight;
        public readonly QuestPathError Error;
        /// <summary>Dừng ngay trong tick này (không phải đã dừng từ trước).</summary>
        public readonly bool JustStopped;

        public QuestPathTick(QuestPath.Outcome outcome, int mask, MapPlace? npc, PathMob mob, bool faceRight, QuestPathError error, bool justStopped = false)
        {
            Outcome = outcome;
            Mask = mask;
            Npc = npc;
            Mob = mob;
            FaceRight = faceRight;
            Error = error;
            JustStopped = justStopped;
        }

        public static readonly QuestPathTick Idle = new QuestPathTick(QuestPath.Outcome.Idle, 0, null, default, false, QuestPathError.None);
        public static QuestPathTick Walk(int mask) => new QuestPathTick(QuestPath.Outcome.Walking, mask, null, default, false, QuestPathError.None);
        public static QuestPathTick Stop(QuestPathError error, bool now) => new QuestPathTick(QuestPath.Outcome.Stopped, 0, null, default, false, error, now);
    }
}
