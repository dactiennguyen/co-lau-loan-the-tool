using System;
using System.Collections.Generic;
using Games.Core.Map;
using FarmLoop = Games.Core.AutoFarm.AutoFarmSpec.Loop;

namespace Games.Core.AutoFarm
{
    // docs/app/auto-fight-original.md#khác-với-bản-làm-lại
    /// <summary>
    /// Đi tới quái mục tiêu của tự động, bấm qua <see cref="KeyFeed"/> như cần ảo của người chơi. Cùng nền với quái (giữ trái/phải
    /// là tới, không rơi, không vướng) thì giữ thẳng hướng về quái mỗi tick (<see cref="ChaseStep"/>), quái đi đâu theo đó. Khác nền
    /// thì tìm chuỗi phím bằng <see cref="AutoSeekSearch"/> (bộ tìm đường cũ của remake) tới chỗ mà hộp chém của nhân vật (hướng đang
    /// quay) chạm hộp quái; đi đủ <see cref="AutoFarmSpec.Loop.ReplanTicks"/> tick thì tìm lại ở chỗ đứng kế tiếp (không nhả phím
    /// giữa đường). Cách game gốc đi tới quái (nhánh tick của <c>com.mh.a.sqb</c>) chưa đọc: đây là của bản làm lại.
    /// </summary>
    public sealed class AutoSeek
    {
        public enum Outcome { Walking, InRange, Lost }

        List<int>? _masks;
        int _next, _since, _failures, _ticks;
        long _target = -1;
        AutoSeekSearch? _search;
        (float left, float top, float width, float height) _goalBox;

        public int Failures => _failures;

        public void Reset()
        {
            _masks = null;
            _search = null;
            _next = _since = _failures = _ticks = 0;
            _target = -1;
        }

        /// <summary>Hộp chém của <paramref name="b"/> (hướng đang quay) chạm hộp quái: chém lúc này là trúng.</summary>
        public static bool InRange(PlatformBody b, MobWalker mob) =>
            mob != null && MapAttack.Overlaps(MapAttack.Box(b.X, b.Y, b.FacingRight), MapAttack.MobBox(mob));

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
            if (_search == null && feed != null && ChaseStep(body, feed, box) is int chase)
            {
                // Đang đi theo đường tìm sẵn mà tới được nền của quái thì bỏ đường đó, đi thẳng.
                _masks = null;
                _failures = 0;
                mask = chase;
                return Outcome.Walking;
            }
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
