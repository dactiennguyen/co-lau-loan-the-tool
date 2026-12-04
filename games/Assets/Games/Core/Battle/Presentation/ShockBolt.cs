using System;
using System.Collections.Generic;
using ShockFx = Games.Core.Battle.Presentation.SkillFxSpec.Shock;

namespace Games.Core.Battle.Presentation
{
    public readonly struct ShockPiece
    {
        public readonly int Frame, X, Y, Clip;

        public ShockPiece(int frame, int x, int y, int clip)
        {
            Frame = frame; X = x; Y = y; Clip = clip;
        }
    }

    // docs/app/battle-skills.md#sqoa-2004-chấn-lôi-ma-công
    public static class ShockBolt
    {
        public static int[] Reach(int x1, int x2)
        {
            var h = new int[ShockFx.ReachLength];
            h[ShockFx.ReachHold] = x1 + (x2 - x1) / ShockFx.ReachThird;
            for (int i = ShockFx.ReachHold + 1; i < h.Length; i++) h[i] = x2;
            return h;
        }

        public static void Build(int step, int a, int b, int reach, bool flip, List<ShockPiece> into)
        {
            if (step < 0) return;
            if (step != ShockFx.BoltStep)
            {
                into.Add(new ShockPiece(step, a, b, 0));
                return;
            }
            int dir = flip ? -1 : 1;
            int tail = a + dir * Math.Max(ShockFx.HeadLength, Math.Abs(reach - a) - ShockFx.TailWidth);
            into.Add(new ShockPiece(ShockFx.HeadFrame, a, b, 0));
            for (int x = a + dir * ShockFx.HeadLength; dir * (tail - x) > 0; x += dir * ShockFx.MiddleStep)
                into.Add(new ShockPiece(ShockFx.MiddleFrame, x, b + ShockFx.MiddleDrop, Math.Min(ShockFx.MiddleWidth, dir * (tail - x) + ShockFx.MiddleWidth - ShockFx.MiddleStep)));
            into.Add(new ShockPiece(ShockFx.TailFrame, tail, b + ShockFx.TailDrop, 0));
        }
    }
}
