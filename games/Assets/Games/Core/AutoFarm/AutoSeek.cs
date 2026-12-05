using System.Collections.Generic;
using Games.Core.Map;
using FarmLoop = Games.Core.AutoFarm.AutoFarmSpec.Loop;

namespace Games.Core.AutoFarm
{
    // docs/app/auto-fight-original.md#khác-với-bản-làm-lại
    /// <summary>
    /// Đi tới quái mục tiêu của tự động: tìm chuỗi phím bằng <see cref="AutoSeekSearch"/> (bộ tìm đường cũ của remake) tới
    /// chỗ mà hộp chém của nhân vật (hướng đang quay) chạm hộp quái, bấm qua <see cref="KeyFeed"/> như cần ảo của người chơi.
    /// Quái tự đi nên tìm lại sau <see cref="AutoFarmSpec.Loop.ReplanTicks"/> tick. Cách game gốc đi tới quái (nhánh tick của
    /// <c>com.mh.a.sqb</c>) chưa đọc: đây là của bản làm lại.
    /// </summary>
    public sealed class AutoSeek
    {
        public enum Outcome { Walking, InRange, Lost }

        List<int>? _masks;
        int _next, _since, _failures;
        long _target = -1;
        AutoSeekSearch? _search;

        public int Failures => _failures;

        public void Reset()
        {
            _masks = null;
            _search = null;
            _next = _since = _failures = 0;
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
            if (_masks != null && _next < _masks.Count && _since < FarmLoop.ReplanTicks)
            {
                _since++;
                mask = _masks[_next++];
                return Outcome.Walking;
            }
            if (_search == null)
            {
                if (_masks != null && _next >= _masks.Count) _failures++;
                _masks = null;
                if (_failures >= FarmLoop.SeekFailures)
                {
                    Reset();
                    return Outcome.Lost;
                }
                if (feed != null && feed.Bits != 0) return Outcome.Walking;
                var box = MapAttack.MobBox(mob);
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
    }
}
