using System;
using System.Collections.Generic;
using S = Games.Core.Specs.SkillFxSpec.Shock;

namespace Games.Core.Battle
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
            var h = new int[S.ReachLength];
            h[S.ReachHold] = x1 + (x2 - x1) / S.ReachThird;
            for (int i = S.ReachHold + 1; i < h.Length; i++) h[i] = x2;
            return h;
        }

        public static void Build(int step, int a, int b, int reach, bool flip, List<ShockPiece> into)
        {
            if (step < 0) return;
            if (step != S.BoltStep)
            {
                into.Add(new ShockPiece(step, a, b, 0));
                return;
            }
            int dir = flip ? -1 : 1;
            int tail = a + dir * Math.Max(S.HeadLength, Math.Abs(reach - a) - S.TailWidth);
            into.Add(new ShockPiece(S.HeadFrame, a, b, 0));
            for (int x = a + dir * S.HeadLength; dir * (tail - x) > 0; x += dir * S.MiddleStep)
                into.Add(new ShockPiece(S.MiddleFrame, x, b + S.MiddleDrop, Math.Min(S.MiddleWidth, dir * (tail - x) + S.MiddleWidth - S.MiddleStep)));
            into.Add(new ShockPiece(S.TailFrame, tail, b + S.TailDrop, 0));
        }
    }
}
