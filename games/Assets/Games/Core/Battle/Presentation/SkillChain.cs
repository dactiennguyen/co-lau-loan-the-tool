using System;
using System.Collections.Generic;
using ChainFx = Games.Core.Battle.Presentation.SkillFxSpec.Chain;

namespace Games.Core.Battle.Presentation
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
        public int Shown = 1, Life, Wait = ChainFx.Reveal, Blink, Phase, Tick;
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
                Wait = ChainFx.Reveal;
            }
            if (Life >= 1 && --Life == 0) Running = false;
            if (Blink >= 1) Blink--;
            else
            {
                Blink = ChainFx.Flicker;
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
                int x2 = x + (l ? -ChainFx.Step : ChainFx.Step), y2 = y + (u ? -ChainFx.Step : ChainFx.Step);
                if (l != x2 > nx) x2 = nx;
                if (u != y2 > ny) y2 = ny;
                int dx = Math.Sign(x2 - x), dy = Math.Sign(y2 - y);
                if (dx > 0 && dy > 0) into.Add(new ChainPiece(true, 0, x, y, ChainFx.AnchorLeftTop));
                else if (dx < 0 && dy < 0) into.Add(new ChainPiece(true, 0, x2, y2, ChainFx.AnchorLeftTop));
                else if (dx < 0 && dy > 0) into.Add(new ChainPiece(true, ChainFx.TransMirror, x2, y, ChainFx.AnchorLeftTop));
                else if (dx > 0 && dy < 0) into.Add(new ChainPiece(true, ChainFx.TransMirror, x, y2, ChainFx.AnchorLeftTop));
                else if (dx > 0) into.Add(new ChainPiece(false, 0, x, y, ChainFx.AnchorLeftMiddle));
                else if (dx < 0) into.Add(new ChainPiece(false, 0, x2, y2, ChainFx.AnchorLeftMiddle));
                else if (dy > 0) into.Add(new ChainPiece(false, ChainFx.TransRot90, x, y, ChainFx.AnchorCenterTop));
                else if (dy < 0) into.Add(new ChainPiece(false, ChainFx.TransRot90, x2, y2, ChainFx.AnchorCenterTop));
                x = x2;
                y = y2;
                if (x == nx && y == ny) return;
            }
        }
    }
}
