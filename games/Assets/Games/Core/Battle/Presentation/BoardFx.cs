using System;
using System.Collections.Generic;
using Games.Core.Battle.Rules;
using Games.Core.Match3;

namespace Games.Core.Battle.Presentation
{
    // docs/app/battle-screen.md#ánh-chớp-khung
    public sealed class BoardFlash
    {
        public int Side { get; private set; }
        public int Tick { get; private set; }

        public bool Restart(int side)
        {
            if (side == Side) return false;
            Side = side;
            Tick = 0;
            return true;
        }

        public void Step()
        {
            if (Tick < BattleBoardSpec.Flash.Alpha.Length) Tick++;
        }

        public float Alpha => Tick < BattleBoardSpec.Flash.Alpha.Length ? BattleBoardSpec.Flash.Alpha[Tick] : 0;
    }

    // docs/app/battle-screen.md#chạm-chọn-gợi-ý
    public static class DrawRegion
    {
        public const int HCenter = 1, VCenter = 2, Left = 4, Right = 8, Top = 16, Bottom = 32;

        public static (float x, float y, float angle) Place(float x, float y, float w, float h, int transform, int anchor)
        {
            float x0 = transform == BattleBoardSpec.Region.Rot180 || transform == BattleBoardSpec.Region.Rot90 ? x + w : x;
            float up = transform == BattleBoardSpec.Region.Rot180 || transform == BattleBoardSpec.Region.Rot270 ? -(y + 2 * h) : -(y + h);
            if ((anchor & HCenter) != 0) x0 -= w / 2;
            else if ((anchor & Right) != 0) x0 -= w;
            if ((anchor & VCenter) != 0) up += h / 2;
            else if ((anchor & Bottom) != 0) up += h;
            float angle = transform switch
            {
                BattleBoardSpec.Region.Rot180 => BattleBoardSpec.Region.Angle180,
                BattleBoardSpec.Region.Rot90 => BattleBoardSpec.Region.Angle90,
                BattleBoardSpec.Region.Rot270 => BattleBoardSpec.Region.Angle270,
                _ => BattleBoardSpec.Region.Upright,
            };
            return (x0, -up - h, angle);
        }
    }

    // docs/app/battle-screen.md#biển-báo-lượt-commhosqd
    public static class BannerBand
    {
        public static List<(int x, int w, float alpha)> Columns(int x, int side, float alpha)
        {
            int e = BattleGeometry.BandEdge(side);
            float full = BattleLayoutSpec.Banner.BandAlpha * alpha;
            var list = new List<(int, int, float)> { (x + e, side - 2 * e, full) };
            for (int i = 0; i < e; i += BattleLayoutSpec.Banner.BandStep)
            {
                int s = Math.Min(BattleLayoutSpec.Banner.BandStep, e - i);
                float a = full * (i + s / 2f) / e;
                list.Add((x + i, s, a));
                list.Add((x + side - i - s, s, a));
            }
            return list;
        }
    }

    // docs/app/battle-ui.md#bong-bóng-chat-commhsqch
    public sealed class BattleBubble
    {
        public string Text { get; private set; }
        public int Side { get; private set; }
        public int Left { get; private set; }

        public void Say(string text, int side)
        {
            Text = text;
            Side = side;
            Left = BattleLayoutSpec.Bubble.Life;
        }

        public void Clear()
        {
            Text = null;
            Left = 0;
        }

        public void Step()
        {
            if (Text == null) return;
            if (--Left <= 0) Clear();
        }

        public bool Visible => Text != null;

        public static int Width(int playerX, int opponentX, int opponentW) => (opponentX + opponentW - playerX) / 2;

        public static int Height(int lines) => lines * BattleLayoutSpec.Bubble.LineH + BattleLayoutSpec.Bubble.Pad;

        public static int Wrap(int width) => width - BattleLayoutSpec.Bubble.WrapTrim;

        public static int Center(int playerX, int width, int side) =>
            side == 0 ? playerX - BattleLayoutSpec.Bubble.Outside : playerX + 2 * width + BattleLayoutSpec.Bubble.Outside;

        public static (int x, int y, int tailX, int tailY) Place(int playerX, int playerTop, int width, int height, int side, int stageWidth)
        {
            int a = Center(playerX, width, side);
            int x = Math.Max(BattleLayoutSpec.Bubble.Margin, Math.Min(stageWidth - width - BattleLayoutSpec.Bubble.Margin, a - width / 2));
            int tail = a + (side == 0 ? BattleLayoutSpec.Bubble.TailMine : BattleLayoutSpec.Bubble.TailTheirs);
            return (x, playerTop - height, tail, playerTop - BattleLayoutSpec.Bubble.TailLift);
        }
    }

    // docs/app/battle-screen.md#hạt-bay-sau-khi-ăn
    public static class ComboStars
    {
        public static int Radius(int age) => BattleParticleSpec.StarStart + BattleParticleSpec.StarGrow * age;

        public static int End(int combo) => BattleParticleSpec.StarEndBase + BattleParticleSpec.StarEndStep * (combo - 1);

        public static bool Alive(int age, int combo) => Radius(age) < End(combo);

        public static bool LabelShown(int age, int combo) => Alive(age, combo) && age <= BattleParticleSpec.ComboLife;

        public static int LabelTop(int y, int age) => y + BattleParticleSpec.ComboLabelDrop - age * BattleParticleSpec.ComboLabelRise;
    }

    public readonly struct ComboRun
    {
        public readonly int Kind, Row, Col, Down, Across;

        public ComboRun(int kind, int row, int col, int down, int across)
        {
            Kind = kind;
            Row = row;
            Col = col;
            Down = down;
            Across = across;
        }
    }

    // docs/app/battle-screen.md#combo-xn
    public sealed class ComboCounter
    {
        readonly int[] _waves = new int[BattleParticleSpec.ComboKinds];

        public void Reset() => Array.Clear(_waves, 0, _waves.Length);

        public int Count(int kind) => kind >= 0 && kind < _waves.Length ? _waves[kind] : 0;

        public List<(ComboRun run, int n)> Wave(IReadOnlyList<ComboRun> runs)
        {
            var seen = new bool[_waves.Length];
            var shown = new List<(ComboRun, int)>();
            foreach (ComboRun r in runs)
            {
                if (r.Kind < 0 || r.Kind >= _waves.Length) continue;
                if (!seen[r.Kind])
                {
                    seen[r.Kind] = true;
                    _waves[r.Kind]++;
                }
                if (_waves[r.Kind] >= BattleParticleSpec.ComboFirst) shown.Add((r, _waves[r.Kind]));
            }
            return shown;
        }

        public static List<ComboRun> Runs(IReadOnlyList<(int cell, int kind)> cleared, int size)
        {
            var grid = new int[size * size];
            for (int i = 0; i < grid.Length; i++) grid[i] = -1;
            foreach ((int cell, int kind) in cleared)
                if (cell >= 0 && cell < grid.Length) grid[cell] = kind;
            var runs = new List<ComboRun>();
            for (int r = 0; r < size; r++)
                for (int c = 0; c < size;)
                {
                    int k = grid[r * size + c], end = c + 1;
                    if (k >= 0)
                        while (end < size && grid[r * size + end] == k) end++;
                    if (k >= 0 && end - c >= Match3Spec.MinRun) runs.Add(new ComboRun(k, r, c, 1, end - c));
                    c = end;
                }
            for (int c = 0; c < size; c++)
                for (int r = 0; r < size;)
                {
                    int k = grid[r * size + c], end = r + 1;
                    if (k >= 0)
                        while (end < size && grid[end * size + c] == k) end++;
                    if (k >= 0 && end - r >= Match3Spec.MinRun) runs.Add(new ComboRun(k, r, c, end - r, 1));
                    r = end;
                }
            return runs;
        }

        public static (int x, int y) Place(ComboRun r) =>
            ((r.Col + r.Across / 2) * BattleBoardSpec.Cell - (r.Across % 2 == 1 ? BattleParticleSpec.ComboOddX : BattleParticleSpec.ComboEvenX),
             (r.Row + r.Down / 2) * BattleBoardSpec.Cell - (r.Down % 2 == 1 ? BattleParticleSpec.ComboOddY : BattleParticleSpec.ComboEvenY));
    }
}
