using System;
using System.Collections.Generic;
using Games.Core.Specs;

namespace Games.Core.Battle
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
    }
}
