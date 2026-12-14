using System;
using System.Collections.Generic;
using Games.Core.Map;
using Games.Core.Quest;
using FarmLoop = Games.Core.AutoFarm.AutoFarmSpec.Loop;

namespace Games.Core.AutoFarm
{
    // docs/app/auto-fight-original.md#khác-với-bản-làm-lại
    /// <summary>
    /// Đi tới quái mục tiêu của tự động, bấm qua <see cref="KeyFeed"/> như cần ảo của người chơi. Cùng nền với quái (giữ trái/phải
    /// là tới, không rơi, không vướng) thì giữ thẳng hướng về quái mỗi tick (<see cref="ChaseStep"/>), quái đi đâu theo đó. Khác nền
    /// thì tìm chuỗi phím bằng <see cref="AutoSeekSearch"/> (bộ tìm đường cũ của remake) tới chỗ mà hộp chém của nhân vật (hướng đang
    /// quay) chạm hộp quái; đi đủ <see cref="AutoFarmSpec.Loop.ReplanTicks"/> tick thì tìm lại ở chỗ đứng kế tiếp (không nhả phím
    /// giữa đường). Đeo cánh (không rơi) thì bay thẳng tới quái (<see cref="FlyChaseStep"/>), vướng thì theo đường BAY của
    /// <see cref="PathPlanner"/> (docs/app/auto-fight-original.md#đeo-cánh). Cách game gốc đi tới quái (nhánh tick của
    /// <c>com.mh.a.sqb</c>) chưa đọc: đây là của bản làm lại.
    /// </summary>
    public sealed class AutoSeek
    {
        public enum Outcome { Walking, InRange, Lost }

        List<int>? _masks;
        int _next, _since, _failures, _ticks;
        /// <summary>Số tick đã tới tầm mà chém không được (<see cref="SwingFailed"/>), đếm riêng với giờ đi tới.</summary>
        int _swingFails;
        long _target = -1;
        AutoSeekSearch? _search;
        (float left, float top, float width, float height) _goalBox;
        readonly PathGraphs _graphs = new PathGraphs();
        PathFollower? _flight;

        public int Failures => _failures;

        public void Reset()
        {
            _masks = null;
            _search = null;
            _flight = null;
            _next = _since = _failures = _ticks = _swingFails = 0;
            _target = -1;
        }

        /// <summary>Hộp chém của <paramref name="b"/> (hướng đang quay) chạm hộp quái: chém lúc này là trúng.</summary>
        public static bool InRange(PlatformBody b, MobWalker mob) =>
            mob != null && MapAttack.Overlaps(MapAttack.Box(b.X, b.Y, b.FacingRight), MapAttack.MobBox(mob));

        /// <summary>
        /// Đã tới tầm (<see cref="Outcome.InRange"/>) mà chém chưa được (nhân vật đang nhảy, đang chém dở…): đếm tick này, tối đa
        /// <see cref="AutoFarmSpec.Loop.SeekTicksMax"/>, để tự động không đứng mãi trước một con. Đếm riêng với giờ đi tới: đuổi lâu rồi
        /// mới tới tầm thì một lần chém hỏng (vừa đáp xuống) không làm bỏ con đang ở ngay trước mặt. Trả true khi đã hết giờ (đã
        /// <see cref="Reset"/>): bỏ con này như <see cref="Outcome.Lost"/>.
        /// </summary>
        public bool SwingFailed()
        {
            if (++_swingFails <= FarmLoop.SeekTicksMax) return false;
            Reset();
            return true;
        }

        /// <summary>Một tick. <paramref name="target"/> là mã con đang nhắm (đổi con thì quên đường cũ). <paramref name="mask"/> là
        /// bit cần ảo cho tick này.</summary>
        public Outcome Tick(PlatformBody body, KeyFeed feed, MobWalker mob, long target, out int mask)
        {
            mask = 0;
            if (body == null || mob == null) return Outcome.Lost;
            if (target != _target)
            {
                Reset();
                _target = target;
            }
            if (!body.OnLadder && InRange(body, mob))
            {
                _masks = null;
                _search = null;
                return Outcome.InRange;
            }
            if (++_ticks > FarmLoop.SeekTicksMax)
            {
                Reset();
                return Outcome.Lost;
            }
            var box = MapAttack.MobBox(mob);
            if (body.Flying) return FlyTick(body, feed, mob, box, out mask);
            if (_search == null && feed != null && ChaseStep(body, feed, box) is int chase)
            {
                // Đang đi theo đường tìm sẵn mà tới được nền của quái thì bỏ đường đó, đi thẳng.
                _masks = null;
                _flight = null;
                _failures = 0;
                mask = chase;
                return Outcome.Walking;
            }
            if (_flight != null || (_failures > 0 && _masks == null && _search == null)) return PlannedTick(body, feed, mob, box, out mask);
            if (_masks != null && _next < _masks.Count && (_since < FarmLoop.ReplanTicks || !AtRest(body, feed)))
            {
                _since++;
                mask = _masks[_next++];
                return Outcome.Walking;
            }
            if (_search == null)
            {
                // Đi hết đường mà chưa tới tầm: chỉ tính hỏng khi chưa tới chỗ quái đứng lúc tìm (quái đi chỗ khác thì tìm lại).
                if (_masks != null && _next >= _masks.Count && !MapAttack.Overlaps(MapAttack.Box(body.X, body.Y, body.FacingRight), _goalBox))
                    _failures++;
                _masks = null;
                if (_failures >= FarmLoop.SeekFailures)
                {
                    Reset();
                    return Outcome.Lost;
                }
                if (_failures > 0) return PlannedTick(body, feed, mob, box, out mask); // bộ tìm cũ đã hỏng: dùng PathPlanner
                if (feed != null && feed.Bits != 0) return Outcome.Walking;
                _goalBox = box;
                _search = new AutoSeekSearch(body, feed, b => MapAttack.Overlaps(MapAttack.Box(b.X, b.Y, b.FacingRight), box), box.left + box.width / 2);
            }
            AutoSeekSearch.State st = _search.Step(AutoSeekSearchSpec.SearchBudgetMs);
            if (st == AutoSeekSearch.State.Running) return Outcome.Walking;
            if (st == AutoSeekSearch.State.Failed)
            {
                _search = null;
                if (++_failures >= FarmLoop.SeekFailures)
                {
                    Reset();
                    return Outcome.Lost;
                }
                return Outcome.Walking;
            }
            bool same = _search.StartsAt(body);
            List<int>? found = _search.Result;
            _search = null;
            if (!same) return Outcome.Walking;
            _masks = found;
            _next = _since = 0;
            if (_masks!.Count == 0) _masks = null;
            return Outcome.Walking;
        }

        // docs/app/auto-fight-original.md#đeo-cánh
        /// <summary>
        /// Đeo cánh: bay thẳng được tới tầm chém thì bay thẳng (mỗi tick thử lại, quái đi đâu theo đó); không thì theo đường BAY của
        /// <see cref="PathPlanner"/> tới hộp quái (như tìm đường nhiệm vụ), hết đường hay hỏng thì tìm lại; hỏng
        /// <see cref="AutoFarmSpec.Loop.SeekFailures"/> lần thì bỏ con này.
        /// </summary>
        Outcome FlyTick(PlatformBody body, KeyFeed? feed, MobWalker mob, (float left, float top, float width, float height) box, out int mask)
        {
            mask = 0;
            if (feed != null && FlyChaseStep(body, feed, box) is int chase)
            {
                _flight = null;
                _failures = 0;
                mask = chase;
                return Outcome.Walking;
            }
            return PlannedTick(body, feed, mob, box, out mask);
        }

        /// <summary>
        /// Đi theo đường của <see cref="PathPlanner"/> (bộ tìm đường của "Ấn để tìm đường", có bước BAY khi đeo cánh) tới hộp quái
        /// như tìm đường nhiệm vụ; hết đường hay hỏng thì tìm lại ở chỗ đứng; hỏng <see cref="AutoFarmSpec.Loop.SeekFailures"/> lần
        /// thì bỏ con này. Đeo cánh dùng khi không bay thẳng được; đi bộ dùng sau lần đầu bộ tìm cũ (<see cref="AutoSeekSearch"/>)
        /// hỏng (đo 06/12: bộ tìm cũ bỏ 9/90 con ở xa khác nền, bộ này tới 90/90).
        /// </summary>
        Outcome PlannedTick(PlatformBody body, KeyFeed? feed, MobWalker mob, (float left, float top, float width, float height) box, out int mask)
        {
            mask = 0;
            if (_flight != null)
            {
                PathFollower.Status s = _flight.Tick(body, out mask, feed);
                if (s == PathFollower.Status.Running) return Outcome.Walking;
                _flight = null;
                mask = 0;
                if (s == PathFollower.Status.Failed)
                {
                    _failures++;
                    // Thân bay đi hỏng thì tìm lại từ thân thật, không dùng thân giữ sẵn của đồ thị (quest-pathfind.md#thử-mọi-bước-nhiệm-vụ).
                    if (body.Flying) _graphs.Clear();
                }
            }
            if (_failures >= FarmLoop.SeekFailures)
            {
                Reset();
                return Outcome.Lost;
            }
            if (body.State != MoveState.Stand || (feed != null && feed.Bits != 0)) return Outcome.Walking; // nhả cần, đứng yên rồi mới tìm
            PathGoal goal = QuestPath.MobBox((int)box.left, (int)(mob.Y), (int)box.width, mob.Height);
            List<PathStep>? path = PathPlanner.Find(_graphs, body, feed, goal);
            if (path == null)
            {
                _failures++;
                return Outcome.Walking;
            }
            if (path.Count == 0)
            {
                // Đã trong hộp quái mà chưa trúng (quay lưng): bước về phía quái.
                mask = PathBody.DirBit(box.left + box.width / 2 >= body.X ? 1 : -1);
                return Outcome.Walking;
            }
            _flight = new PathFollower(path);
            PathFollower.Status first = _flight.Tick(body, out mask, feed);
            if (first != PathFollower.Status.Running) _flight = null;
            return Outcome.Walking;
        }

        /// <summary>
        /// Đeo cánh: thử trên bản sao bay thẳng về quái (ngang tới khi hộp chém chạm quái theo chiều ngang, dọc tới khi chạm theo chiều
        /// dọc; chỉ giữ xuống trên nền thì xuyên nền như người chơi) tới khi hộp chém chạm hộp quái. Được thì trả bit của tick đầu, không
        /// (tường chặn, nền đáy) thì null.
        /// </summary>
        static int? FlyChaseStep(PlatformBody body, KeyFeed feed, (float left, float top, float width, float height) box)
        {
            if (body.State != MoveState.Stand && body.State != MoveState.Run) return null;
            (PlatformBody b, KeyFeed f) = AutoSeekSearch.Copy(body, feed);
            float far = Math.Abs(box.left + box.width / 2 - body.X) + Math.Abs(box.top + box.height - body.Y);
            int limit = (int)(far / Math.Max(1, body.RunSpeed)) + AutoSeekSearchSpec.ChaseSlackTicks + PhysicsSpec.FlyPassHoldTicks;
            int first = -1, stuck = 0;
            for (int i = 0; i < limit; i++)
            {
                int m = FlyMask(b, box);
                if (m == 0) return null;
                if (first < 0) first = m;
                float x = b.X, y = b.Y;
                f.Stick(m);
                b.Step();
                stuck = b.X == x && b.Y == y ? stuck + 1 : 0;
                if (stuck > PhysicsSpec.FlyPassHoldTicks + 1) return null;
                if (MapAttack.Overlaps(MapAttack.Box(b.X, b.Y, b.FacingRight), box)) return first;
            }
            return null;
        }

        /// <summary>Bit cần ảo đưa hộp chém của thân đang bay về phía hộp quái: trục nào đã chồng thì thôi giữ trục đó.</summary>
        public static int FlyMask(PlatformBody b, (float left, float top, float width, float height) box)
        {
            var swing = MapAttack.Box(b.X, b.Y, b.FacingRight);
            bool rows = swing.top < box.top + box.height && box.top < swing.top + swing.height;
            bool cols = swing.left < box.left + box.width && box.left < swing.left + swing.width;
            float mid = box.left + box.width / 2;
            int dx = cols ? 0 : mid > b.X ? 1 : -1;
            if (cols && rows) dx = mid > b.X ? 1 : -1; // chồng cả hai mà chưa trúng (không xảy ra) thì quay về phía quái
            int dy = rows ? 0 : box.top + box.height > b.Y ? 1 : -1;
            return PathBody.DirBit(dx) | (dy < 0 ? AutoSeekPlanner.Up : dy > 0 ? AutoSeekPlanner.Down : 0);
        }

        /// <summary>Đứng yên, không giữ phím: chỗ tìm lại đường mà không phải nhả phím giữa chừng.</summary>
        static bool AtRest(PlatformBody b, KeyFeed? feed) => b.State == MoveState.Stand && (feed == null || feed.Bits == 0);

        /// <summary>
        /// Cùng nền với quái: thử trên bản sao giữ trái hay phải (về phía giữa hộp quái) tới khi hộp chém chạm <paramref name="box"/>;
        /// suốt đường chỉ đứng hay chạy (không rơi, không nhảy, không bị tường chặn). Được thì trả bit hướng đó cho tick này, không thì
        /// null (dùng bộ tìm đường).
        /// </summary>
        static int? ChaseStep(PlatformBody body, KeyFeed feed, (float left, float top, float width, float height) box)
        {
            if (body.State != MoveState.Stand && body.State != MoveState.Run) return null;
            int dir = box.left + box.width / 2 >= body.X ? AutoSeekPlanner.Right : AutoSeekPlanner.Left;
            (PlatformBody b, KeyFeed f) = AutoSeekSearch.Copy(body, feed);
            int limit = (int)(Math.Abs(box.left + box.width / 2 - body.X) / Math.Max(1, body.RunSpeed)) + AutoSeekSearchSpec.ChaseSlackTicks;
            int stuck = 0;
            for (int i = 0; i < limit; i++)
            {
                float x = b.X;
                f.Stick(dir);
                b.Step();
                if (b.State != MoveState.Stand && b.State != MoveState.Run) return null;
                stuck = b.X == x ? stuck + 1 : 0;
                if (stuck >= 2) return null;
                if (MapAttack.Overlaps(MapAttack.Box(b.X, b.Y, b.FacingRight), box)) return dir;
            }
            return null;
        }
    }
}
