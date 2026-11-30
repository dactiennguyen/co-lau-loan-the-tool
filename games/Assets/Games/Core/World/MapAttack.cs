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
            (w.A + (w.FacingRight ? AttackSpec.MobHitRight : AttackSpec.MobHitLeft), w.B + w.D - AttackSpec.MobHitHeight, w.HitboxWidth, AttackSpec.MobHitHeight);

        public static int Target((float left, float top, float width, float height) box, IReadOnlyList<MobWalker> mobs)
        {
            for (int i = 0; i < mobs.Count; i++)
                if (Overlaps(box, MobBox(mobs[i]))) return i;
            return -1;
        }

        public static int Target(float x, float y, bool facingRight, IReadOnlyList<MobWalker> mobs) => Target(Box(x, y, facingRight), mobs);

        public static int AutoSelect(float hitLeft, float hitTop, IReadOnlyList<MobWalker> mobs, int current)
        {
            if (current >= 0 && current < mobs.Count)
            {
                MobWalker c = mobs[current];
                if (Math.Abs(c.A - hitLeft) <= AttackSpec.DeselectAfter && Math.Abs(c.B - hitTop) <= AttackSpec.SelectRangeY) return current;
            }
            int best = -1;
            float bestD = float.MaxValue;
            for (int i = 0; i < mobs.Count; i++)
            {
                MobWalker m = mobs[i];
                float dx = Math.Abs(m.A - hitLeft), dy = Math.Abs(m.B - hitTop);
                if (dx >= AttackSpec.SelectRangeX || dy > AttackSpec.SelectRangeY) continue;
                float d = Math.Max(dx, dy);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        public static int NextTarget(IReadOnlyList<(float x, float y)> candidates, int selected, float cameraX, float cameraY, float viewWidth, float viewHeight)
        {
            float left = Math.Abs(cameraX) + AttackSpec.SwitchInset, top = Math.Abs(cameraY) + AttackSpec.SwitchInset;
            float right = left + viewWidth - 2 * AttackSpec.SwitchInset, bottom = top + viewHeight - 2 * AttackSpec.SwitchInset;
            var inView = new List<int>();
            for (int i = 0; i < candidates.Count; i++)
            {
                (float x, float y) = candidates[i];
                if (x < left || x > right || y < top || y > bottom) continue;
                inView.Add(i);
            }
            if (inView.Count == 0) return -1;
            int next = inView.IndexOf(selected) + 1;
            return inView[next >= inView.Count ? 0 : next];
        }

        public static (float x, float y) PlayerSwitchPoint(float feetX, float feetY) =>
            (feetX - PhysicsSpec.Width / 2, feetY - PhysicsSpec.Height + PhysicsSpec.HeadAi);

        public static string PlayerLabel(MapPlayer p) => p == null || p.Look == null ? "" :
            p.Look.name + AttackSpec.Player.Level + p.Look.level + AttackSpec.Player.Hp
            + GameText.Grouped(p.Hp, AttackSpec.Player.Thousands) + AttackSpec.Player.HpMax + GameText.Grouped(p.HpMax, AttackSpec.Player.Thousands);

        public static (float x, float y) NpcSwitchPoint(MapPlace p) =>
            ((float)Math.Ceiling((p.x - AttackSpec.NpcPointLeft) * (double)MapSpec.ClientPerServer), (float)Math.Ceiling((p.y - AttackSpec.NpcPointUp) * (double)MapSpec.ClientPerServer));
    }
}
