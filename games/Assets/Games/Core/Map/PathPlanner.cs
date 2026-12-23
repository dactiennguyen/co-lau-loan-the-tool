using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using Games.Core.Controls;

namespace Games.Core.Map
{
    /// <summary>Thao tác của một bước đường (<c>com.mh.b.sqt</c>); BAY là của bản làm lại (docs/app/quest-pathfind.md#bay-khi-đeo-cánh).</summary>
    public enum PathAction
    {
        Walk,
        Jump,
        Climb,
        Fly,
    }

    /// <summary>
    /// Một bước của đường (<c>com.mh.b.sqr</c>): thao tác, chỗ bắt đầu (giữa x lúc nhún <c>sqr.b</c>, đáy), chỗ chạm đất (giữa,
    /// đáy, khoá <c>sqr.f</c>) và chi phí. Toạ độ là đơn vị client (ô 48 px như tỉ lệ Android của game gốc).
    /// </summary>
    public sealed class PathStep
    {
        public PathAction Action;
        /// <summary>Hướng: −1 trái, 1 phải, 0 nhảy tại chỗ; LEO: −1 lên, 1 xuống.</summary>
        public int Dir;
        /// <summary>NHẢY: số tick giữ hướng sau tick nhún (<see cref="PathPlannerSpec.HoldUntilLanded"/> = tới khi chạm đất).</summary>
        public int Hold;
        /// <summary>ĐI: giữa x phải tới. BAY: giữa x của cột đích.</summary>
        public int TargetX;
        /// <summary>BAY: hướng dọc (−1 lên, 1 xuống, 0 không đổi hàng, <see cref="PathPlannerSpec.FlyLand"/> đáp) và hàng khoá đích.</summary>
        public int Rise, TargetRow;
        public int TakeoffX, StartBottom;
        public int EndX, EndBottom;
        public int LandKey;
        public int Cost;

        public override string ToString() => $"{Action}({Dir},{Hold}) {TakeoffX}→{EndX}/{EndBottom} c={Cost}";
    }

    /// <summary>Hộp đích của bước đi (<c>sqc</c> a, b, c, d): giữa x nhân vật trong ±<see cref="Dx"/> quanh <see cref="X"/>,
    /// đáy trong ±<see cref="Dy"/> quanh <see cref="Y"/>, so ≤ (<c>sqe.a(IIIIII)</c> 0x1a6b764).</summary>
    public readonly struct PathGoal : IEquatable<PathGoal>
    {
        public readonly int X, Y, Dx, Dy;

        public PathGoal(int x, int y, int dx, int dy)
        {
            X = x;
            Y = y;
            Dx = dx;
            Dy = dy;
        }

        public bool Contains(int centerX, int bottom) => Math.Abs(centerX - X) <= Dx && Math.Abs(bottom - Y) <= Dy;

        public bool Contains(PlatformBody b) => Contains(PathBody.CenterX(b), PathBody.Bottom(b));

        public bool Equals(PathGoal o) => X == o.X && Y == o.Y && Dx == o.Dx && Dy == o.Dy;
        public override bool Equals(object? o) => o is PathGoal g && Equals(g);
        public override int GetHashCode() => ((X * 397 ^ Y) * 397 ^ Dx) * 397 ^ Dy;
        public override string ToString() => $"({X},{Y})±({Dx},{Dy})";
    }

    /// <summary>Hộp nhân vật 25 × 48 theo cách bộ tìm đường đọc (<c>sqw</c>): giữa = trái + rộng/2, đáy = đỉnh + cao (số nguyên).</summary>
    public static class PathBody
    {
        public static int Left(PlatformBody b) => (int)(b.X - PhysicsSpec.Width / 2);
        public static int Top(PlatformBody b) => (int)(b.Y - PhysicsSpec.Height);
        public static int CenterX(PlatformBody b) => Left(b) + (int)PhysicsSpec.Width / 2;
        public static int Bottom(PlatformBody b) => Top(b) + (int)PhysicsSpec.Height;

        /// <summary>sql.a(sqw) 0x1a9cae8: hàng chân, cột giữa (game gốc: đeo cánh lấy đáy − 1; bản làm lại lấy đáy, xem dưới).</summary>
        // Game gốc lấy đáy − 1 khi đeo cánh; bản làm lại tự tìm đường bay (docs/app/quest-pathfind.md#bay-khi-đeo-cánh) nên lấy đáy
        // như đi bộ: đậu trên nền (chân ở mặt nền, hàng của nền) khác lơ lửng giữa ô ngay trên đó.
        public static int Key(PlatformBody b) => Key(CenterX(b), Bottom(b));

        public static int Key(int centerX, int bottom) =>
            (Math.Max(0, bottom) / (int)MapSpec.ClientTile << PathPlannerSpec.KeyRowShift) | Math.Max(0, centerX) / (int)MapSpec.ClientTile;

        public static int Row(int key) => key >> PathPlannerSpec.KeyRowShift;
        public static int Col(int key) => key & PathPlannerSpec.KeyColMask;

        /// <summary>sqy.a(II) 0x1b3f16c: cùng hàng và lệch cột không quá 1.</summary>
        public static bool LandMatches(int got, int want) => Row(got) == Row(want) && Math.Abs(Col(got) - Col(want)) <= PathPlannerSpec.LandColSlack;

        /// <summary>"Đứng" của bộ chạy bước (<c>squ.a(int)</c> 0x1ad45d0): trạng thái 0, 1, 7.</summary>
        public static bool Grounded(PlatformBody b) => b.State == MoveState.Stand || b.State == MoveState.Run || b.State == MoveState.Land;

        public static int DirBit(int dir) => dir < 0 ? StickSpec.Left : dir > 0 ? StickSpec.Right : 0;

        /// <summary>Chi phí ĐI (0x1abac74): ceil(|dx| / tốc độ chạy), không phải số tick.</summary>
        public static int WalkCost(int fromX, int toX, int runSpeed) => (Math.Abs(toX - fromX) + Math.Max(1, runSpeed) - 1) / Math.Max(1, runSpeed);
    }

    /// <summary>
    /// Bộ chạy một bước <c>squ</c> 0x1ace4d8, dùng chung cho thân thử khi tìm và thân thật khi đi theo: mỗi tick, trước khi thân
    /// bước, xét trạng thái sau tick trước rồi ra mặt nạ phím (bit cần ảo).
    /// </summary>
    public sealed class StepRunner
    {
        public enum Status { Running, Done, Failed }

        readonly PathAction _action;
        readonly int _target, _hold;
        int _rise, _row;
        int _dir;
        int _ticks, _still;
        float _lastX, _lastY;
        bool _grabbed, _glide, _airborne;

        StepRunner(PathAction action, int dir, int hold, int target)
        {
            _action = action;
            _dir = dir;
            _hold = hold;
            _target = target;
        }

        public static StepRunner Walk(int targetX) => new StepRunner(PathAction.Walk, 0, 0, targetX);

        /// <summary>ĐI lướt theo hướng <paramref name="dir"/> tới <paramref name="targetX"/>: xong ngay khi giữa thân qua x đích lúc
        /// đang chạy hay vừa chạm đất, không thả cần chờ đứng (bước kế tiếp nối liền, xem <see cref="PathFollower"/>).</summary>
        public static StepRunner WalkOn(int dir, int targetX) => new StepRunner(PathAction.Walk, dir, 0, targetX) { _glide = true };

        /// <param name="glide">xong ngay khi chạm đất, không chờ đứng (bước kế tiếp nối liền, xem <see cref="PathFollower"/>).</param>
        public static StepRunner Jump(int dir, int hold, bool glide = false) => new StepRunner(PathAction.Jump, dir, hold, 0) { _glide = glide };
        public static StepRunner Climb(int dir) => new StepRunner(PathAction.Climb, dir, 0, 0);

        /// <summary>BAY sang ô kế (<paramref name="dir"/> ngang, <paramref name="rise"/> dọc) tới cột của <paramref name="targetX"/>
        /// và hàng khoá <paramref name="targetRow"/>. <paramref name="glide"/>: xong ngay khi tới ô, không thả cần chờ đứng (bước BAY
        /// kế tiếp nối liền, xem <see cref="PathFollower"/>).</summary>
        public static StepRunner Fly(int dir, int rise, int targetX, int targetRow, bool glide = false) =>
            new StepRunner(PathAction.Fly, dir, 0, targetX) { _rise = rise, _row = targetRow, _glide = glide };

        public static StepRunner For(PathStep s) => s.Action switch
        {
            PathAction.Walk => Walk(s.TargetX),
            PathAction.Jump => Jump(s.Dir, s.Hold),
            PathAction.Fly => Fly(s.Dir, s.Rise, s.TargetX, s.TargetRow),
            _ => Climb(s.Dir),
        };

        /// <summary>Số tick đã chạy (số lần thân bước).</summary>
        public int Ticks => _ticks;

        public Status Tick(PlatformBody b, out int mask)
        {
            mask = 0;
            if (_ticks >= PathPlannerSpec.ActionMaxTicks) return Status.Failed;
            Status s = _action switch
            {
                PathAction.Walk => WalkTick(b, out mask),
                PathAction.Jump => JumpTick(b, out mask),
                PathAction.Fly => FlyTick(b, out mask),
                _ => ClimbTick(b, out mask),
            };
            if (s == Status.Running) _ticks++;
            else mask = 0;
            return s;
        }

        // ĐI: giữ trái/phải tới khi giữa tới x đích; xong khi trạng thái 0 (ĐI lướt: hay đang chạy, vừa chạm đất); hỏng khi 8 tick x, y không đổi.
        Status WalkTick(PlatformBody b, out int mask)
        {
            mask = 0;
            int cx = PathBody.CenterX(b);
            if (_ticks == 0)
            {
                if (!_glide) _dir = Math.Sign(_target - cx);
                _lastX = b.X;
                _lastY = b.Y;
            }
            else if (b.X == _lastX && b.Y == _lastY)
            {
                if (++_still >= PathPlannerSpec.WalkStillTicks) return Status.Failed;
            }
            else
            {
                _still = 0;
                _lastX = b.X;
                _lastY = b.Y;
            }
            bool reached = _dir > 0 ? cx >= _target : _dir < 0 ? cx <= _target : true;
            if (reached && (b.State == MoveState.Stand || (_glide && PathBody.Grounded(b)))) return Status.Done;
            mask = reached ? 0 : PathBody.DirBit(_dir);
            return Status.Running;
        }

        // NHẢY: tick 0 lên | hướng, rồi giữ hướng h tick (99: tới khi chạm đất); xong khi trạng thái 0 (lướt: ngay khi chạm đất); hỏng
        // khi lúc bắt đầu không đứng trên đất.
        Status JumpTick(PlatformBody b, out int mask)
        {
            mask = 0;
            if (_ticks == 0)
            {
                if (!PathBody.Grounded(b)) return Status.Failed;
                mask = StickSpec.Up | PathBody.DirBit(_dir);
                return Status.Running;
            }
            _airborne |= b.State == MoveState.Jump || b.State == MoveState.Fall;
            if (b.State == MoveState.Stand || (_glide && _airborne && PathBody.Grounded(b))) return Status.Done;
            bool hold = _hold == PathPlannerSpec.HoldUntilLanded ? b.State == MoveState.Jump || b.State == MoveState.Fall : _ticks <= _hold;
            mask = hold ? PathBody.DirBit(_dir) : 0;
            return Status.Running;
        }

        // docs/app/quest-pathfind.md#bay-khi-đeo-cánh
        // BAY: ngang thì giữ hướng tới khi giữa thân cách giữa cột đích dưới một bước chạy (không đổi độ cao; trên nền thì đi sát đất);
        // có lên/xuống thì cũng đưa chân về giữa hàng đích (lệch dưới một bước chạy, nên luôn ở đúng hàng). Xuống gặp nền thì giữ
        // xuống để xuyên như người chơi (đang bay thì xuyên ngay; đứng trên nền thì thêm PhysicsSpec.FlyPassHoldTicks tick). ĐÁP
        // (Rise = FlyLand): giữ xuống, tới nền ngay dưới chân thì nhả cần (đang bay giữ xuống là xuyên, docs/app/events/
        // 06-map-mobs.md#cánh-xuyên-nền), nên đứng trên nền đầu tiên, không xuyên. Xong khi tới và đứng (thả cần thì đứng giữa trời);
        // lướt (_glide) thì xong ngay khi tới. Hỏng khi x, y không đổi 8 tick.
        Status FlyTick(PlatformBody b, out int mask)
        {
            mask = 0;
            bool moved = _ticks == 0 || b.X != _lastX || b.Y != _lastY;
            if (moved)
            {
                _still = 0;
                _lastX = b.X;
                _lastY = b.Y;
            }
            if (_rise == PathPlannerSpec.FlyLand)
            {
                if (_ticks > 0 && b.State == MoveState.Stand && !moved) return Status.Done;
                if (!moved && ++_still >= PathPlannerSpec.WalkStillTicks) return Status.Failed;
                mask = b.GroundJustBelow ? 0 : StickSpec.Down;
                return Status.Running;
            }
            float step = Math.Max(1, b.RunSpeed), ty = _row * MapSpec.ClientTile + MapSpec.ClientTile / 2;
            int dx = Math.Abs(_target - b.X) < step ? 0 : Math.Sign(_target - b.X);
            int dy = _rise == 0 || Math.Abs(ty - b.Y) < step ? 0 : Math.Sign(ty - b.Y);
            if (dx == 0 && dy == 0) return _glide || (b.State == MoveState.Stand && _ticks > 0) ? Status.Done : Status.Running;
            if (!moved)
            {
                int limit = dx == 0 && dy > 0 ? PathPlannerSpec.WalkStillTicks + PhysicsSpec.FlyPassHoldTicks : PathPlannerSpec.WalkStillTicks;
                if (++_still >= limit) return Status.Failed;
            }
            mask = PathBody.DirBit(dx) | (dy < 0 ? StickSpec.Up : dy > 0 ? StickSpec.Down : 0);
            return Status.Running;
        }

        // LEO: giữ xuống (2) hay lên (1); 5 tick chưa bám thang là hỏng; rời thang (trạng thái 0) là xong.
        Status ClimbTick(PlatformBody b, out int mask)
        {
            mask = 0;
            if (b.OnLadder) _grabbed = true;
            else if (!_grabbed && _ticks >= PathPlannerSpec.ClimbGrabTicks) return Status.Failed;
            if (_grabbed && b.State == MoveState.Stand) return Status.Done;
            bool hold = !_grabbed || b.State == MoveState.Ladder || b.State == MoveState.GrabLadder;
            mask = hold ? (_dir < 0 ? StickSpec.Up : StickSpec.Down) : 0;
            return Status.Running;
        }
    }

    /// <summary>
    /// Bộ đi theo <c>sqy</c> (<c>sqy.a(sqw)</c> 0x1b45c4c, <c>sqy.a(IIIII)</c> 0x1b47280): vòng kín trên thân thật, mỗi tick chạy
    /// bước hiện tại bằng <see cref="StepRunner"/>; bước NHẢY thì trước hết đi tới chỗ nhún (<c>sqr.b</c>). Hết bước thì so khoá
    /// chạm đất, khớp thì bước kế bắt đầu ngay tick đó.
    /// </summary>
    public sealed class PathFollower
    {
        public enum Status { Running, Finished, Failed }

        readonly IReadOnlyList<PathStep> _steps;
        int _index = -1;
        StepRunner? _runner;
        bool _approach;

        public PathFollower(IReadOnlyList<PathStep> steps) { _steps = steps ?? throw new ArgumentNullException(nameof(steps)); }

        public IReadOnlyList<PathStep> Steps => _steps;

        /// <summary>Chỗ cuối của đường (giữa, đáy của bước cuối) nằm trong <paramref name="goal"/>.</summary>
        public bool EndsIn(PathGoal goal) => _steps.Count > 0 && goal.Contains(_steps[_steps.Count - 1].EndX, _steps[_steps.Count - 1].EndBottom);
        public int Index => _index;
        /// <summary>Lý do hỏng gần nhất (để log, test).</summary>
        public string Failure { get; private set; } = "";

        /// <param name="feed">Phím đang giữ của thân thật (để thử cú nhảy trên bản sao); null: không giữ phím nào.</param>
        public Status Tick(PlatformBody b, out int mask, KeyFeed? feed = null)
        {
            mask = 0;
            if (_runner == null && !Next(b)) return Status.Finished;
            for (int guard = 0; guard <= _steps.Count * 2 + 1; guard++)
            {
                // docs/app/quest-pathfind.md#nhún-có-thử-trước
                // Bản làm lại: đang tới chỗ nhún mà nhảy ngay từ đây cũng đáp đúng khoá của bước thì nhảy luôn. Chạy 13 px/tick nên
                // thân thật ít khi dừng đúng chỗ nhún; trượt qua vài px có khi đụng mép tường và rơi (M2, chỗ nhún 1602).
                if (_approach && PathBody.Grounded(b) && LandsFromHere(b, feed, _steps[_index]))
                {
                    _approach = false;
                    _runner = Runner(_index);
                }
                // docs/app/quest-pathfind.md#nối-bước-không-khựng
                // Đang ĐI mà bước kế là NHẢY: nhảy ngay từ đây đáp đúng khoá thì nhảy luôn, khỏi đi hết bước rồi dừng (có khi lùi lại chỗ
                // nhún ở mép sau của ô).
                else if (!_approach && _steps[_index].Action == PathAction.Walk && _index + 1 < _steps.Count &&
                    _steps[_index + 1].Action == PathAction.Jump && b.State == MoveState.Run && LandsFromHere(b, feed, _steps[_index + 1]))
                    _runner = Runner(++_index);
                // Vừa chạm đất mà chỗ nhún kế ở ngay đây: giữ hướng để sang chạy (tick chạm đất không dời thân), tick sau thử nhảy từ đang
                // chạy, khỏi đứng lại.
                if (_approach && b.State == MoveState.Land && Near(b, _steps[_index]))
                {
                    mask = PathBody.DirBit(_steps[_index].Dir);
                    return Status.Running;
                }
                StepRunner.Status s = _runner!.Tick(b, out mask);
                if (s == StepRunner.Status.Running) return Status.Running;
                if (s == StepRunner.Status.Failed)
                {
                    Failure = _approach ? $"tìm đường: bước {_index} hỏng lúc tới chỗ nhún" : $"tìm đường: bước {_index} {_steps[_index]} hỏng";
                    return Status.Failed;
                }
                if (_approach)
                {
                    _approach = false;
                    _runner = Runner(_index);
                    continue;
                }
                int key = PathBody.Key(b);
                if (!PathBody.LandMatches(key, _steps[_index].LandKey))
                {
                    Failure = $"tìm đường: bước {_index} chạm đất ở {PathBody.Row(key)},{PathBody.Col(key)}, muốn {PathBody.Row(_steps[_index].LandKey)},{PathBody.Col(_steps[_index].LandKey)}";
                    return Status.Failed;
                }
                if (!Next(b)) return Status.Finished;
            }
            return Status.Running;
        }

        static bool Near(PlatformBody b, PathStep jump) => Math.Abs(PathBody.CenterX(b) - jump.TakeoffX) < (int)MapSpec.ClientTile;

        static bool LandsFromHere(PlatformBody b, KeyFeed? feed, PathStep jump)
        {
            if (!Near(b, jump)) return false;
            PlatformBody? end = PathGraph.Simulate(b, feed, StepRunner.Jump(jump.Dir, jump.Hold), out _);
            return end != null && PathBody.Key(end) == jump.LandKey;
        }

        bool Next(PlatformBody b)
        {
            if (++_index >= _steps.Count)
            {
                _runner = null;
                return false;
            }
            PathStep s = _steps[_index];
            // Nối từ bước trước lúc còn đang chạy hay vừa chạm đất: cú nhún phải bắt đầu từ lúc đứng, trừ khi thử thấy nhảy ngay được.
            _approach = s.Action == PathAction.Jump && (PathBody.CenterX(b) != s.TakeoffX || b.State != MoveState.Stand);
            _runner = _approach ? StepRunner.Walk(s.TakeoffX) : Runner(_index);
            return true;
        }

        StepRunner Runner(int index)
        {
            PathStep s = _steps[index];
            if (!Glides(index)) return StepRunner.For(s);
            return s.Action switch
            {
                PathAction.Walk => StepRunner.WalkOn(s.Dir, s.TargetX),
                PathAction.Jump => StepRunner.Jump(s.Dir, s.Hold, true),
                _ => StepRunner.Fly(s.Dir, s.Rise, s.TargetX, s.TargetRow, true),
            };
        }

        // docs/app/quest-pathfind.md#bay-liền-không-khựng
        // Bản làm lại: bước BAY (không phải ĐÁP) mà bước kế là BAY hay ĐI thẳng tới đích thì không thả cần chờ đứng ở mỗi ô. Thả một
        // tick để về đứng rồi bấm lại một tick mới dời làm thân khựng 2 tick mỗi ô 48 px. Tick thả và tick bấm lại không dời thân,
        // nên lướt qua vẫn tới đúng chỗ thân thử đã tới.
        // docs/app/quest-pathfind.md#đi-dốc-không-khựng
        // Bước ĐI mà bước kế cũng là ĐI cùng hướng (dốc, nền gồ ghề: đáy đổi theo từng ô nên không gộp được) cũng chạy liền.
        // docs/app/quest-pathfind.md#nối-bước-không-khựng
        // ĐI rồi NHẢY cùng hướng, NHẢY rồi ĐI hay NHẢY tiếp cũng nối liền.
        bool Glides(int index)
        {
            if (index + 1 >= _steps.Count) return false;
            PathStep s = _steps[index], next = _steps[index + 1];
            switch (s.Action)
            {
                case PathAction.Walk:
                    if (s.Dir == 0) return false;
                    return next.Action == PathAction.Walk ? Math.Sign(next.TargetX - s.TargetX) == s.Dir : next.Action == PathAction.Jump && next.Dir == s.Dir;
                case PathAction.Jump:
                    return next.Action == PathAction.Walk || next.Action == PathAction.Jump;
                case PathAction.Fly:
                    return s.Rise != PathPlannerSpec.FlyLand && (next.Action == PathAction.Fly || next.Action == PathAction.Walk);
                default:
                    return false;
            }
        }
    }

    /// <summary>
    /// Đồ thị đã thử của một bản đồ và một bộ thông số thân (<c>sql</c> giữ trong <c>sql.d</c> theo "mã map|tốc độ/nhảy/cánh/
    /// rộng×cao", 0x1a9a518): thân đầu tiên tới một khoá được giữ, nút kế của khoá đó sinh từ thân này một lần rồi dùng lại.
    /// Một <see cref="PathGraphs"/> thuộc một <c>QuestPath</c> (không phải bảng tĩnh).
    /// </summary>
    public sealed class PathGraphs
    {
        readonly Dictionary<(int speed, int jump, bool fly), PathGraph> _graphs = new Dictionary<(int, int, bool), PathGraph>();
        MapLayout? _layout;

        internal PathGraph For(PlatformBody b)
        {
            if (!ReferenceEquals(_layout, b.Layout))
            {
                _graphs.Clear();
                _layout = b.Layout;
            }
            var key = (b.RunSpeed, b.JumpStrength, b.Flying);
            if (!_graphs.TryGetValue(key, out PathGraph g)) _graphs[key] = g = new PathGraph(b.Layout);
            return g;
        }

        /// <summary>Số khoá đã có thân (để đo).</summary>
        public int Nodes
        {
            get
            {
                int n = 0;
                foreach (PathGraph g in _graphs.Values) n += g.Nodes;
                return n;
            }
        }

        public void Clear()
        {
            _graphs.Clear();
            _layout = null;
        }

        /// <summary>Nút kế của <paramref name="from"/> như <c>sql.b12</c> (test, đo): các bước đã lọc, mỗi khoá chạm đất một bước.</summary>
        public List<PathStep> Successors(PlatformBody from) => For(from).Successors(from, null).ConvertAll(e => e.Step);

        /// <summary>Thân đã giữ của mọi khoá trong đồ thị của thân <paramref name="hero"/> (test, đo).</summary>
        public IEnumerable<PlatformBody> Bodies(PlatformBody hero) => For(hero).Bodies;
    }

    internal sealed class PathEdge
    {
        public PathStep Step = null!;
        public PlatformBody End = null!;
    }

    internal sealed class PathGraph
    {
        readonly MapLayout _layout;
        readonly Dictionary<int, PlatformBody> _bodies = new Dictionary<int, PlatformBody>();
        readonly Dictionary<int, List<PathEdge>> _edges = new Dictionary<int, List<PathEdge>>();

        public PathGraph(MapLayout layout) { _layout = layout; }

        public int Nodes => _bodies.Count;
        public IEnumerable<PlatformBody> Bodies => _bodies.Values;
        public long Simulated;

        public PlatformBody BodyAt(int key, PlatformBody candidate)
        {
            if (!_bodies.TryGetValue(key, out PlatformBody b)) _bodies[key] = b = candidate;
            return b;
        }

        public List<PathEdge> Edges(int key, PlatformBody body)
        {
            bool cached = _bodies.TryGetValue(key, out PlatformBody c) && ReferenceEquals(c, body);
            if (cached && _edges.TryGetValue(key, out List<PathEdge> list)) return list;
            list = Successors(body, null);
            if (cached) _edges[key] = list;
            return list;
        }

        /// <summary>
        /// sql.b12 0x1ab9c08: ĐI tới giữa cột bên cạnh; NHẢY(0, 0) và NHẢY(±1, h); cùng các cú nhảy sau đoạn chạy lấy đà; LEO khi
        /// có thang. Bỏ nút kế rơi về khoá của nút cha; nhiều nút kế cùng khoá thì giữ cái rẻ nhất.
        /// </summary>
        public List<PathEdge> Successors(PlatformBody from, KeyFeed? feed)
        {
            int parent = PathBody.Key(from), cx = PathBody.CenterX(from), bottom = PathBody.Bottom(from);
            int tile = (int)MapSpec.ClientTile, col = Math.Max(0, cx) / tile;
            var list = new List<PathEdge>();
            var at = new Dictionary<int, int>();

            void Offer(PathStep step, PlatformBody end)
            {
                int key = PathBody.Key(end);
                if (key == parent) return;
                step.LandKey = key;
                step.EndX = PathBody.CenterX(end);
                step.EndBottom = PathBody.Bottom(end);
                if (at.TryGetValue(key, out int i))
                {
                    if (list[i].Step.Cost <= step.Cost) return;
                    list[i] = new PathEdge { Step = step, End = end };
                    return;
                }
                at[key] = list.Count;
                list.Add(new PathEdge { Step = step, End = end });
            }

            if (from.Flying)
            {
                FlightsFrom(from, feed, Offer);
                return list;
            }

            for (int d = -1; d <= 1; d += 2)
            {
                int nc = col + d;
                if (nc < 0 || nc >= _layout.cols) continue;
                int tx = nc * tile + tile / 2;
                PlatformBody? end = Run(from, feed, StepRunner.Walk(tx), out _);
                if (end != null)
                    Offer(new PathStep { Action = PathAction.Walk, Dir = d, TargetX = tx, TakeoffX = cx, StartBottom = bottom, Cost = PathBody.WalkCost(cx, tx, from.RunSpeed) }, end);
            }

            JumpsFrom(from, feed, 0, Offer);

            for (int d = 1; d >= -1; d -= 2)
            {
                int takeoff = d > 0 ? col * tile + PathPlannerSpec.TakeoffInset : col * tile + tile - 1 - PathPlannerSpec.TakeoffInset;
                if (d > 0 ? cx <= takeoff : cx >= takeoff) continue;
                // Chi phí đoạn chạy lấy đà = sql.a(sqw, sqt) 0x1aab6ac = số tick bộ chạy bước chạy (kể cả tick nhả), không phải
                // ceil(|dx| / 13) như nút kế ĐI (costs_78_480.out: đi tới 72 = 4 tick "4440"; từ 90 về 51 = 5 tick, + NHẢY 35 = 40).
                PlatformBody? walked = Run(from, feed, StepRunner.Walk(takeoff), out int runUpTicks);
                if (walked == null || PathBody.Key(walked) != parent) continue;
                JumpsFrom(walked, null, runUpTicks, Offer, d);
            }

            int bodyCol = (int)Math.Floor(from.X / MapSpec.ClientTile);
            if (from.Is((int)Math.Floor((from.Y - PhysicsSpec.Height / 2) / MapSpec.ClientTile), bodyCol, TileSpec.Ladder)) Climb(from, feed, -1, Offer);
            if (from.Is((int)Math.Floor((from.Y + PlatformBody.Server(PhysicsSpec.BelowProbe)) / MapSpec.ClientTile), bodyCol, TileSpec.Ladder)) Climb(from, feed, 1, Offer);
            return list;
        }

        // docs/app/quest-pathfind.md#bay-khi-đeo-cánh
        /// <summary>
        /// Thân đeo cánh (bản làm lại, game gốc chưa đọc): không rơi, nên đi/nhảy/leo của game gốc không xuống được chỗ thấp hơn. Nút
        /// kế là BAY sang 8 ô quanh khoá (ngang, dọc, chéo) và ĐÁP xuống nền ngay dưới, chi phí = số tick; xuống gặp nền thì giữ
        /// xuống để xuyên như người chơi.
        /// </summary>
        void FlightsFrom(PlatformBody from, KeyFeed? feed, Action<PathStep, PlatformBody> offer)
        {
            int key = PathBody.Key(from), col = PathBody.Col(key), row = PathBody.Row(key), tile = (int)MapSpec.ClientTile;
            int cx = PathBody.CenterX(from), bottom = PathBody.Bottom(from);
            for (int rise = -1; rise <= 1; rise++)
                for (int d = -1; d <= 1; d++)
                {
                    if (d == 0 && rise == 0) continue;
                    int nc = col + d, nr = row + rise;
                    if (nc < 0 || nc >= _layout.cols || nr < 0 || nr >= _layout.rows) continue;
                    int tx = nc * tile + tile / 2;
                    PlatformBody? end = Run(from, feed, StepRunner.Fly(d, rise, tx, nr), out int ticks);
                    if (end == null) continue;
                    offer(new PathStep
                    {
                        Action = PathAction.Fly, Dir = d, Rise = rise, TargetX = tx, TargetRow = nr, TakeoffX = cx, StartBottom = bottom,
                        Cost = Math.Max(1, ticks) + (rise != 0 ? PathPlannerSpec.FlyRiseExtraCost : 0),
                    }, end);
                }
            PlatformBody? landed = Run(from, feed, StepRunner.Fly(0, PathPlannerSpec.FlyLand, cx, row), out int landTicks);
            if (landed != null)
                offer(new PathStep
                {
                    Action = PathAction.Fly, Rise = PathPlannerSpec.FlyLand, TargetX = cx, TargetRow = row, TakeoffX = cx, StartBottom = bottom,
                    Cost = Math.Max(1, landTicks),
                }, landed);
        }

        void JumpsFrom(PlatformBody from, KeyFeed? feed, int extra, Action<PathStep, PlatformBody> offer, int onlyDir = 0)
        {
            int cx = PathBody.CenterX(from), bottom = PathBody.Bottom(from);
            if (onlyDir == 0) Jump(from, feed, 0, 0, cx, bottom, extra, offer);
            for (int d = -1; d <= 1; d += 2)
            {
                if (onlyDir != 0 && d != onlyDir) continue;
                foreach (int h in PathPlannerSpec.JumpHolds) Jump(from, feed, d, h, cx, bottom, extra, offer);
            }
        }

        void Jump(PlatformBody from, KeyFeed? feed, int dir, int hold, int cx, int bottom, int extra, Action<PathStep, PlatformBody> offer)
        {
            PlatformBody? end = Run(from, feed, StepRunner.Jump(dir, hold), out int ticks);
            if (end == null) return;
            offer(new PathStep
            {
                Action = PathAction.Jump, Dir = dir, Hold = hold, TakeoffX = cx, StartBottom = bottom,
                Cost = extra + ticks + PathPlannerSpec.JumpExtraCost,
            }, end);
        }

        // Chi phí LEO chưa đọc được (algo REPORT mục 3.1): lấy như NHẢY, số tick + 10.
        void Climb(PlatformBody from, KeyFeed? feed, int dir, Action<PathStep, PlatformBody> offer)
        {
            PlatformBody? end = Run(from, feed, StepRunner.Climb(dir), out int ticks);
            if (end == null) return;
            offer(new PathStep
            {
                Action = PathAction.Climb, Dir = dir, TakeoffX = PathBody.CenterX(from), StartBottom = PathBody.Bottom(from),
                Cost = ticks + PathPlannerSpec.JumpExtraCost,
            }, end);
        }

        /// <summary>Chạy <paramref name="runner"/> trên bản sao của <paramref name="from"/> tới khi xong; hỏng thì null.</summary>
        public PlatformBody? Run(PlatformBody from, KeyFeed? feed, StepRunner runner, out int ticks)
        {
            PlatformBody? end = Simulate(from, feed, runner, out ticks, out long steps);
            Simulated += steps;
            return end;
        }

        internal static PlatformBody? Simulate(PlatformBody from, KeyFeed? feed, StepRunner runner, out int ticks) =>
            Simulate(from, feed, runner, out ticks, out _);

        static PlatformBody? Simulate(PlatformBody from, KeyFeed? feed, StepRunner runner, out int ticks, out long steps)
        {
            steps = 0;
            PlatformBody c = from.Clone();
            KeyFeed f = Bind(c, feed);
            StepRunner.Status s;
            while ((s = runner.Tick(c, out int mask)) == StepRunner.Status.Running)
            {
                f.Stick(mask);
                c.Step();
                steps++;
            }
            f.Stick(0);
            ticks = runner.Ticks;
            return s == StepRunner.Status.Done ? c : null;
        }

        static KeyFeed Bind(PlatformBody c, KeyFeed? feed)
        {
            Func<int, bool> down = code =>
            {
                c.KeyDown(code);
                return false;
            };
            KeyFeed f = feed != null ? feed.Copy(down, c.KeyUp) : new KeyFeed { Down = down, Up = c.KeyUp };
            c.KeyTableCleared = f.Clear;
            return f;
        }
    }

    /// <summary>Kết quả đo của một lần tìm.</summary>
    public sealed class PathSearchInfo
    {
        public int Expanded;
        public long Simulated;
        public string Failure = "";
    }

    // docs/app/quest-pathfind.md#thuật-toán-tìm-đường
    /// <summary>
    /// Tìm đường như <c>sql.a(sqw, IIII)</c> 0x1a9dabc: Dijkstra theo tổng chi phí (không hàm ước lượng) trên khoá ô 48 px, trọn
    /// trong một lần gọi. Mỗi nút lấy ra: thân trong hộp đích là xong; gần đích thì thử ĐI thẳng tới đích; rồi mới so bộ đếm với
    /// <see cref="PathPlannerSpec.MaxNodes"/>. Kết quả là các bước <see cref="PathStep"/>, các bước ĐI liền nhau gộp làm một.
    /// </summary>
    public static class PathPlanner
    {
        public const int Up = StickSpec.Up, Down = StickSpec.Down, Left = StickSpec.Left, Right = StickSpec.Right;

        sealed class Node
        {
            public int Key;
            public PlatformBody Body = null!;
            public Node? Parent;
            public PathStep? Step;
        }

        /// <summary>
        /// Đường từ <paramref name="hero"/> (đang đứng) tới <paramref name="goal"/>; null khi không có (hết nút hay quá giới hạn).
        /// <paramref name="feed"/> là bảng phím ảo đang giữ của thân thật (bản sao bắt đầu như bản thật).
        /// </summary>
        public static List<PathStep>? Find(PathGraphs graphs, PlatformBody hero, KeyFeed? feed, PathGoal goal, PathSearchInfo? info = null,
            int maxNodes = PathPlannerSpec.MaxNodes)
        {
            info ??= new PathSearchInfo();
            PathGraph graph = graphs.For(hero);
            long simulatedBefore = graph.Simulated;
            try
            {
                return Search(graph, hero, feed, goal, info, maxNodes);
            }
            finally
            {
                info.Simulated = graph.Simulated - simulatedBefore;
            }
        }

        static List<PathStep>? Search(PathGraph graph, PlatformBody hero, KeyFeed? feed, PathGoal goal, PathSearchInfo info, int maxNodes)
        {
            // Nút đầu dùng chính thân nhân vật (còn mở: game có lấy thân đã giữ của khoá này không); khoá chưa có thân thì giữ
            // một bản đã nhả phím.
            int startKey = PathBody.Key(hero);
            PlatformBody cache = hero.Clone();
            cache.ReleaseKeys();
            graph.BodyAt(startKey, cache);
            var start = new Node { Key = startKey, Body = hero };
            var best = new Dictionary<int, int> { [startKey] = 0 };
            var closed = new HashSet<int>();
            var open = new MinHeap<Node>();
            open.Enqueue(start, 0);
            while (open.TryDequeue(out Node? node, out int g))
            {
                if (!closed.Add(node.Key)) continue;
                PlatformBody b = node.Body;
                if (goal.Contains(b)) return Build(node, null);
                int cx = PathBody.CenterX(b), bottom = PathBody.Bottom(b);
                if (Math.Abs(goal.X - cx) <= PathPlannerSpec.NearGoal + goal.Dx && Math.Abs(goal.Y - bottom) <= PathPlannerSpec.NearGoal + goal.Dy)
                {
                    PlatformBody? end = graph.Run(b, node == start ? feed : null, StepRunner.Walk(goal.X), out _);
                    if (end != null && goal.Contains(end))
                        return Build(node, new PathStep
                        {
                            Action = PathAction.Walk, Dir = Math.Sign(goal.X - cx), TargetX = goal.X, TakeoffX = cx, StartBottom = bottom,
                            EndX = PathBody.CenterX(end), EndBottom = PathBody.Bottom(end), LandKey = PathBody.Key(end),
                            Cost = PathBody.WalkCost(cx, goal.X, b.RunSpeed),
                        });
                }
                if (++info.Expanded > maxNodes)
                {
                    info.Failure = $"tìm đường: quá {maxNodes} nút";
                    return null;
                }
                List<PathEdge> edges = node == start ? graph.Successors(b, feed) : graph.Edges(node.Key, b);
                foreach (PathEdge e in edges)
                {
                    // docs/app/quest-pathfind.md#bay-khi-đeo-cánh: đeo cánh thì xét đích ngay ở thân cuối của bước (ĐÁP xuống nền trùng
                    // khoá với chỗ lơ lửng ngay dưới mặt nền, thân giữ của khoá có thể là chỗ lơ lửng, không phải chỗ đã đáp).
                    if (b.Flying && goal.Contains(e.End)) return Build(new Node { Key = e.Step.LandKey, Body = e.End, Parent = node, Step = e.Step }, null);
                    int key = e.Step.LandKey, ng = g + e.Step.Cost;
                    if (closed.Contains(key) || (best.TryGetValue(key, out int old) && old <= ng)) continue;
                    best[key] = ng;
                    open.Enqueue(new Node { Key = key, Body = graph.BodyAt(key, e.End), Parent = node, Step = e.Step }, ng);
                }
            }
            info.Failure = $"tìm đường: hết nút sau {info.Expanded} nút";
            return null;
        }

        /// <summary>sql.a10 0x1aad6b0: đường từ nút đầu tới <paramref name="last"/>, các bước ĐI liền nhau gộp làm một.</summary>
        static List<PathStep> Build(Node last, PathStep? tail)
        {
            var steps = new List<PathStep>();
            if (tail != null) steps.Add(tail);
            for (Node? n = last; n?.Step != null; n = n.Parent) steps.Add(n.Step);
            steps.Reverse();
            return Merge(steps);
        }

        /// <summary>Gộp các bước ĐI liền nhau trên cùng một mặt nền (sql.a10 gộp mọi bước ĐI liền nhau).</summary>
        public static List<PathStep> Merge(List<PathStep> steps)
        {
            var merged = new List<PathStep>(steps.Count);
            foreach (PathStep s in steps)
            {
                PathStep? prev = merged.Count > 0 ? merged[merged.Count - 1] : null;
                // Bản làm lại: chỉ gộp hai bước ĐI trên cùng một mặt nền. Gộp cả bước rơi xuống tầng dưới thì thân thật đi một mạch
                // tới đích gộp, bỏ qua chỗ rơi/quay lại đã thử (đo 06/12: 17/90 đường mặt đất hỏng ở bước gộp).
                if (prev != null && prev.Action == PathAction.Walk && s.Action == PathAction.Walk &&
                    prev.StartBottom == prev.EndBottom && s.StartBottom == s.EndBottom && prev.EndBottom == s.StartBottom)
                {
                    merged[merged.Count - 1] = new PathStep
                    {
                        Action = PathAction.Walk, Dir = Math.Sign(s.TargetX - prev.TakeoffX), TargetX = s.TargetX, TakeoffX = prev.TakeoffX,
                        StartBottom = prev.StartBottom, EndX = s.EndX, EndBottom = s.EndBottom, LandKey = s.LandKey, Cost = prev.Cost + s.Cost,
                    };
                }
                else merged.Add(s);
            }
            return merged;
        }
    }

    /// <summary>Hàng đợi ưu tiên nhỏ nhất trước; bằng nhau thì con trái thắng (<c>sqo</c>, so chặt). Unity (.NET Standard 2.1)
    /// không có PriorityQueue.</summary>
    public sealed class MinHeap<T>
    {
        readonly List<(T item, int key)> _heap = new List<(T, int)>();

        public int Count => _heap.Count;

        public void Enqueue(T item, int key)
        {
            _heap.Add((item, key));
            for (int i = _heap.Count - 1; i > 0;)
            {
                int p = (i - 1) / 2;
                if (_heap[p].key <= _heap[i].key) break;
                (_heap[p], _heap[i]) = (_heap[i], _heap[p]);
                i = p;
            }
        }

        public bool TryDequeue([MaybeNullWhen(false)] out T item, out int key)
        {
            if (_heap.Count == 0)
            {
                item = default;
                key = 0;
                return false;
            }
            (item, key) = _heap[0];
            _heap[0] = _heap[_heap.Count - 1];
            _heap.RemoveAt(_heap.Count - 1);
            for (int i = 0; ;)
            {
                int l = 2 * i + 1, r = l + 1, m = i;
                if (l < _heap.Count && _heap[l].key < _heap[m].key) m = l;
                if (r < _heap.Count && _heap[r].key < _heap[m].key) m = r;
                if (m == i) break;
                (_heap[m], _heap[i]) = (_heap[i], _heap[m]);
                i = m;
            }
            return true;
        }
    }
}
