using System;
using System.Collections.Generic;
using Games.Core.Specs;

namespace Games.Core.World
{
    public static class MapAttack
    {
        public static int Ticks => MotionSpec.AttackSteps.Length;

        public static int StepAt(int tick) => MotionSpec.AttackSteps[Math.Max(0, Math.Min(tick, MotionSpec.AttackSteps.Length - 1))];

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

        public static int Frame { get; private set; }

        public static void AdvanceFrame()
        {
            Frame++;
            if (Frame >= AttackSpec.TickWrap) Frame = 0;
        }

        public static void ResetFrame() => Frame = 0;

        public static bool DropsManual(int key, bool walkingTo) => !walkingTo && Array.IndexOf(AttackSpec.Key.DropManual, key) >= 0;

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

        public static string PlayerLabel(MapPlayer p) => p == null || p.Look == null ? "" :
            p.Look.name + AttackSpec.Player.Level + p.Look.level + AttackSpec.Player.Hp
            + GameText.Grouped(p.Hp, AttackSpec.Player.Thousands) + AttackSpec.Player.HpMax + GameText.Grouped(p.HpMax, AttackSpec.Player.Thousands);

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
