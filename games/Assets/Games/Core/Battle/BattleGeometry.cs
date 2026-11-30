using System;
using Games.Core.Specs;

namespace Games.Core.Battle
{
    public static class BattleGeometry
    {
        const int G = BattleBoardSpec.Grid;

        public static int ClampScale(int percent) =>
            Math.Max(BattleLayoutSpec.BoardScaleMin, Math.Min(BattleLayoutSpec.BoardScaleMax, percent));

        public static int CellAt100(int w, int h) => Math.Min(BattleLayoutSpec.CellAt100Max, (h - BattleLayoutSpec.LandscapeTrim) / G);

        public static int MaxCell(int w, int h, int safeInset = 0) =>
            Math.Max(1, Math.Min((int)Math.Floor((h - BattleLayoutSpec.MaxCellTrimH) / G),
                (int)Math.Floor((w - 2.0 * safeInset - BattleLayoutSpec.MaxCellTrimW) / G)));

        public static int Cell(int w, int h, int percent, int safeInset = 0)
        {
            int d = CellAt100(w, h);
            int s = ClampScale(percent);
            return Math.Max(1, Math.Min(MaxCell(w, h, safeInset), (int)Math.Round(d * s / 100.0, MidpointRounding.AwayFromZero)));
        }

        public static int MaxScale(int w, int h, int safeInset = 0)
        {
            int d = Math.Max(1, CellAt100(w, h));
            int e = MaxCell(w, h, safeInset);
            int pct = (int)Math.Floor(100.0 * e / d + 0.0001);
            return Math.Max(100, 5 * (pct / 5));
        }

        public static (int x, int y) Origin(int w, int h, int u)
        {
            int x = (w - G * u) / 2;
            int y = u <= (h - BattleLayoutSpec.LandscapeTrim) / (float)G
                ? Round((h - G * u - BattleLayoutSpec.TopFitTrim) / 2.0 + BattleLayoutSpec.TopFitBase)
                : Round((h - G * u - BattleLayoutSpec.TopTrim) / 2.0 + BattleLayoutSpec.TopBase);
            return (x, y);
        }

        public static float Zoom(int u) => u / (float)BattleBoardSpec.Cell;

        public static (int left, int right, int top) Panels(int boardX, int boardY, int u) =>
            (boardX - BattleLayoutSpec.Side.LeftGap, boardX + G * u + BattleLayoutSpec.Side.RightGap,
                Math.Max(boardY - BattleLayoutSpec.Side.Raise, BattleLayoutSpec.Side.MinTop));

        public static int Inner(int n) => (G * n - BattleLayoutSpec.Spots.Arena) / 2;

        public static (int x, int y) Spot(int index, int w, int h, int u, int tier = BattleLayoutSpec.Spots.Tier, bool phone = true)
        {
            bool right = index > 2;
            int off = tier == 1 || tier == 2 || tier == 4 ? (right ? BattleLayoutSpec.Spots.TierRight : BattleLayoutSpec.Spots.TierLeft) : 0;
            int arena = BattleLayoutSpec.Spots.Arena;
            int x = BattleLayoutSpec.Spots.X[index] + off + (right ? Inner(u) + BattleLayoutSpec.Spots.RightGap : -Inner(u)) + (w - arena) / 2;
            int y = (phone ? BattleLayoutSpec.Spots.PhoneY : BattleLayoutSpec.Spots.DesktopY) + (h - arena) / 2;
            return (x, y);
        }

        public static (int x, int y) BannerCenter(int w, int h) => (w / 2, h / 2 - BattleLayoutSpec.BannerRaise);

        public static int Round(double v) => (int)Math.Floor(v + 0.5);
    }
}
