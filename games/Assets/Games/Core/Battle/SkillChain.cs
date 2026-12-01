using System;
using System.Collections.Generic;
using C = Games.Core.Specs.SkillFxSpec.Chain;

namespace Games.Core.Battle
{
    public readonly struct ChainPiece
    {
        public readonly bool Diagonal;
        public readonly int Transform, X, Y, Anchor;

        public ChainPiece(bool diagonal, int transform, int x, int y, int anchor)
        {
            Diagonal = diagonal; Transform = transform; X = x; Y = y; Anchor = anchor;
        }
    }

    public sealed class ChainClock
    {
        public int Shown = 1, Life, Wait = C.Reveal, Blink, Phase, Tick;
        public bool Running = true;
        readonly int _points;

        public int SparkTick => Tick - 1;

        public ChainClock(int points, int life)
        {
            _points = points;
            Life = life;
        }

        public void Step()
        {
            if (!Running) return;
            if (Wait > 0) Wait--;
            else
            {
                if (Shown < _points) Shown++;
                Wait = C.Reveal;
            }
            if (Life >= 1 && --Life == 0) Running = false;
            if (Blink >= 1) Blink--;
            else
            {
                Blink = C.Flicker;
                Phase = 1 - Phase;
            }
            Tick++;
        }
    }

    public static class SkillChain
    {
        public static void Walk(int x, int y, int nx, int ny, List<ChainPiece> into)
        {
            for (int guard = 0; guard < 1000; guard++)
            {
                bool l = x > nx, u = y > ny;
                int x2 = x + (l ? -C.Step : C.Step), y2 = y + (u ? -C.Step : C.Step);
                if (l != x2 > nx) x2 = nx;
                if (u != y2 > ny) y2 = ny;
                int dx = Math.Sign(x2 - x), dy = Math.Sign(y2 - y);
                if (dx > 0 && dy > 0) into.Add(new ChainPiece(true, 0, x, y, C.AnchorLeftTop));
                else if (dx < 0 && dy < 0) into.Add(new ChainPiece(true, 0, x2, y2, C.AnchorLeftTop));
                else if (dx < 0 && dy > 0) into.Add(new ChainPiece(true, C.TransMirror, x2, y, C.AnchorLeftTop));
                else if (dx > 0 && dy < 0) into.Add(new ChainPiece(true, C.TransMirror, x, y2, C.AnchorLeftTop));
                else if (dx > 0) into.Add(new ChainPiece(false, 0, x, y, C.AnchorLeftMiddle));
                else if (dx < 0) into.Add(new ChainPiece(false, 0, x2, y2, C.AnchorLeftMiddle));
                else if (dy > 0) into.Add(new ChainPiece(false, C.TransRot90, x, y, C.AnchorCenterTop));
                else if (dy < 0) into.Add(new ChainPiece(false, C.TransRot90, x2, y2, C.AnchorCenterTop));
                x = x2;
                y = y2;
                if (x == nx && y == ny) return;
            }
        }
    }
}
