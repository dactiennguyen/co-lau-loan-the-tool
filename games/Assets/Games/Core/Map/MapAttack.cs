using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Common;
using Games.Core.Controls;

namespace Games.Core.Map
{
    public static class MapAttack
    {
        public static int Ticks => MotionSpec.AttackSteps.Count;

        public static int StepAt(int tick) => MotionSpec.AttackSteps[Math.Max(0, Math.Min(tick, MotionSpec.AttackSteps.Count - 1))];

        public static (float left, float top, float width, float height) Box(float x, float y, bool facingRight)
        {
            float ma = x - PhysicsSpec.Width / 2;
            return (facingRight ? ma + PhysicsSpec.Width : ma - AttackSpec.BoxWidth, y - AttackSpec.BoxHeight, AttackSpec.BoxWidth, AttackSpec.BoxHeight);
        }

        public static (float left, float top, float width, float height) Body(float x, float y) =>
            (x - PhysicsSpec.Width / 2, y - PhysicsSpec.Height, PhysicsSpec.Width, PhysicsSpec.Height);

        public static bool Overlaps((float left, float top, float width, float height) a, (float left, float top, float width, float height) b) =>
            a.width >= 1 && a.height >= 1 && b.width >= 1 && b.height >= 1 &&
            a.left < b.left + b.width && b.left < a.left + a.width && a.top < b.top + b.height && b.top < a.top + a.height;

        public static (float left, float top, float width, float height) MobBox(MobWalker w) =>
            (w.HitLeft, w.Y + w.Height - AttackSpec.MobHitHeight, w.HitboxWidth, AttackSpec.MobHitHeight);

        public static int Target((float left, float top, float width, float height) box, IReadOnlyList<MobWalker> mobs)
        {
            for (int i = 0; i < mobs.Count; i++)
                if (Overlaps(box, MobBox(mobs[i]))) return i;
            return -1;
        }

        /// <summary>
        /// Nhát chém của Tự động và nút chém (nút chém nhận mọi con): con đang nhắm <paramref name="prefer"/> chạm hộp thì lấy nó,
        /// không thì con đầu mảng chạm hộp mà <paramref name="accepts"/> nhận (loại đã chọn); con khác chạm hộp thì coi như chém trượt.
        /// </summary>
        // docs/app/auto-fight-original.md#nhát-chém-tự-động
        public static int Target((float left, float top, float width, float height) box, IReadOnlyList<MobWalker> mobs, int prefer, Func<int, bool> accepts)
        {
            if (prefer >= 0 && prefer < mobs.Count && accepts(prefer) && Overlaps(box, MobBox(mobs[prefer]))) return prefer;
            for (int i = 0; i < mobs.Count; i++)
                if (accepts(i) && Overlaps(box, MobBox(mobs[i]))) return i;
            return -1;
        }

        public static int Target(float x, float y, bool facingRight, IReadOnlyList<MobWalker> mobs) => Target(Box(x, y, facingRight), mobs);

        public static int AutoSelect(float hitLeft, float hitTop, IReadOnlyList<MobWalker> mobs, int current)
        {
            if (current >= 0 && current < mobs.Count && InSelectBox(mobs[current], hitLeft, hitTop)) return current;
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < mobs.Count; i++)
            {
                MobWalker m = mobs[i];
                if (!InSelectBox(m, hitLeft, hitTop)) continue;
                float dx = Math.Abs(m.X - hitLeft), dy = Math.Abs(m.Y - hitTop);
                float d = Math.Max(dx, dy);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        public static bool InSelectBox(MobWalker m, float hitLeft, float hitTop) =>
            Math.Abs(m.X - hitLeft) <= AttackSpec.SelectRangeX && Math.Abs(m.Y - hitTop) <= AttackSpec.SelectRangeY;

        public static int NextTarget(IReadOnlyList<(float x, float y)> candidates, int selected, float cameraX, float cameraY, float viewWidth, float viewHeight)
        {
            var inView = new List<int>();
            for (int i = 0; i < candidates.Count; i++)
                if (OnScreen(candidates[i], cameraX, cameraY, viewWidth, viewHeight)) inView.Add(i);
            if (inView.Count == 0) return -1;
            int next = inView.IndexOf(selected) + 1;
            return inView[next >= inView.Count ? 0 : next];
        }

        public static bool OnScreen((float x, float y) p, float cameraX, float cameraY, float viewWidth, float viewHeight)
        {
            float left = Math.Abs(cameraX) + AttackSpec.SwitchInset, top = Math.Abs(cameraY) + AttackSpec.SwitchInset;
            float right = left + viewWidth - 2 * AttackSpec.SwitchInset, bottom = top + viewHeight - 2 * AttackSpec.SwitchInset;
            return p.x >= left && p.x <= right && p.y >= top && p.y <= bottom;
        }

        public static bool SelectTick(long tick) => tick % AttackSpec.SelectEvery == 0;

        public static bool DropsManual(int key, bool walkingTo) => !walkingTo && AttackSpec.Key.DropManual.IndexOf(key) >= 0;

        public static int KeyCode(int stickBit) => stickBit switch
        {
            StickSpec.Right => AttackSpec.Key.Right,
            StickSpec.Left => AttackSpec.Key.Left,
            StickSpec.Down => AttackSpec.Key.Down,
            StickSpec.Up => AttackSpec.Key.Up,
            _ => -1,
        };

        public static (float x, float y) PlayerSwitchPoint(float feetX, float feetY) =>
            (feetX - PhysicsSpec.Width / 2, feetY - PhysicsSpec.Height + PhysicsSpec.HeadAi);

        /// <summary>Điểm chạm (toạ độ bản đồ phía client) trúng người chơi đứng ở chân (<paramref name="feetX"/>, <paramref name="feetY"/>):
        /// x ∈ [trái − 8, trái + 25], y ∈ [đỉnh − 16, đỉnh + 48], hai đầu đều tính.</summary>
        public static bool PlayerTapHits(float x, float y, float feetX, float feetY)
        {
            float left = feetX - PhysicsSpec.Width / 2, top = feetY - PhysicsSpec.Height;
            return x >= left - AttackSpec.Player.TapPadLeft && x <= left + PhysicsSpec.Width
                && y >= top - AttackSpec.Player.TapPadTop && y <= top + PhysicsSpec.Height;
        }

        /// <summary>Chạm trúng hộp bản ghi của NPC (<c>(jp.d, jp.e, jp.f, jp.g)</c>, không phải hộp hình), hai đầu đều tính.</summary>
        // docs/app/player-menu-ui.md#chạm-bản-đồ
        public static bool NpcTapHits(int x, int y, MapPlace p)
        {
            (int left, int top, int w, int h) = PortalPlacement.Record(p);
            return x >= left && x <= left + w && y >= top && y <= top + h;
        }

        /// <summary>Chạm trúng hòm đồ rơi góc trên trái (<paramref name="a"/>, <paramref name="b"/>), cỡ <paramref name="c"/> × <paramref name="d"/>:
        /// x ∈ [A − 15, A + C + 15], y ∈ [B − 8, B + D + 22], hai đầu đều tính.</summary>
        public static bool DropTapHits(int x, int y, int a, int b, int c, int d)
        {
            int top = b + AttackSpec.Drop.TapShift, pad = AttackSpec.Drop.TapPad;
            return x >= a - pad && x <= a + c + pad && y >= top - pad && y <= top + d + pad;
        }

        /// <summary>Chạm trúng quái: hộp hình (A, B, C, D) của nó, hai đầu đều tính.</summary>
        public static bool MobTapHits(int x, int y, MobWalker w) =>
            x >= w.X && x <= w.X + w.Width && y >= w.Y && y <= w.Y + w.Height;

        /// <summary>Quái dưới điểm chạm: duyệt hết mảng, con trúng <b>sau cùng</b> thắng (<c>sqis.g</c> gọi <c>sqlr.a</c> mỗi lần trúng);
        /// −1 khi không trúng con nào đang hiện.</summary>
        public static int MobAt(int x, int y, IReadOnlyList<MobWalker> mobs, Func<int, bool> shown)
        {
            int hit = -1;
            for (int i = 0; i < mobs.Count; i++)
                if (shown(i) && MobTapHits(x, y, mobs[i])) hit = i;
            return hit;
        }

        public enum DropReach { Pick, Walk, None }

        /// <summary>
        /// Chạm lại đồ rơi đang chọn (<c>sqis.a(sqhk)</c> 0x10113f4): hộp nhân vật 25 × 48 cắt hộp hòm (không tính chạm mép) thì hỏi nhặt;
        /// không cắt theo chiều ngang thì đi tới; cắt ngang mà không cắt dọc thì không làm gì.
        /// </summary>
        public static DropReach ReachDrop(int heroLeft, int heroTop, int a, int b, int c, int d)
        {
            bool xs = WalkReachedDrop(heroLeft, a, c);
            bool ys = heroTop < b + d && b < heroTop + (int)PhysicsSpec.Height;
            return xs && ys ? DropReach.Pick : xs ? DropReach.None : DropReach.Walk;
        }

        /// <summary>Tự đi tới hòm đã tới: hộp nhân vật cắt hộp hòm theo chiều ngang (<c>sqcp.a</c> 0x9ecc7c, cắt hẳn, không xét dọc).</summary>
        public static bool WalkReachedDrop(int heroLeft, int a, int c) => heroLeft < a + c && heroLeft + (int)PhysicsSpec.Width > a;

        public static int HeroLeft(float x) => (int)(x - PhysicsSpec.Width / 2);
        public static int HeroTop(float y) => (int)(y - PhysicsSpec.Height);

        // docs/app/events/06-map-mobs.md#nút-chém-khi-chọn-npc
        public static bool InActReach(int heroLeft, int heroTop, int left, int top) =>
            Math.Abs(heroLeft - left) < AttackSpec.ActReachX && Math.Abs(heroTop - top) < AttackSpec.ActReachY;

        public static int WalkKey(int heroLeft, int left) => heroLeft < left ? AttackSpec.Key.Right : AttackSpec.Key.Left;

        public static bool WalkArrived(int heroLeft, int left) => Math.Abs(heroLeft - left) < AttackSpec.ActReachX;

        public static (float x, float y) NpcSwitchPoint(MapPlace p) =>
            ((float)Math.Ceiling((p.x - AttackSpec.NpcPointLeft) * (double)MapSpec.ClientPerServer), (float)Math.Ceiling((p.y - AttackSpec.NpcPointUp) * (double)MapSpec.ClientPerServer));
    }
}
