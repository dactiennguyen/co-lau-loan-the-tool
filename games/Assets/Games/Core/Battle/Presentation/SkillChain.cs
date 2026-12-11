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
        public int Shown = 1, Life, Wait, Blink, Phase, Tick;
        public bool Running = true;
        readonly int _points, _reveal;

        public int SparkTick => Tick - 1;

        public ChainClock(int points, int life)
        {
            _points = points;
            _reveal = SkillChain.RevealWait(points);
            Wait = _reveal;
            Life = life;
        }

        public void Step()
        {
            if (!Running) return;
            if (Wait > 0) Wait--;
            else
            {
                if (Shown < _points) Shown++;
                Wait = _reveal;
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
        /// <summary>Số bước chờ giữa hai tia. Tới <see cref="SkillScriptSpec.ChainPacedPoints"/> điểm như gốc (<c>u = 5</c>, 6 bước một
        /// tia); nhiều điểm hơn thì chia đều khoảng của 4 điểm (18 bước) cho mọi tia, ít nhất 1 bước một tia (chủ game đặt 11/12).</summary>
        public static int RevealWait(int points)
        {
            if (points <= SkillScriptSpec.ChainPacedPoints) return ChainFx.Reveal;
            int span = (ChainFx.Reveal + 1) * (SkillScriptSpec.ChainPacedPoints - 1);
            return Math.Max(1, span / (points - 1)) - 1;
        }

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
