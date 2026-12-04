using System;
using Games.Core.Battle;
using Games.Core.Specs;
using L = Games.Core.Specs.BattleLayoutSpec;
using P = Games.UI.Specs.BattleViewSpec.Portrait;

namespace Games.UI.Screens
{
    // docs/remake/portrait-mode.md#trận-đánh
    public static class BattlePortrait
    {
        const int G = BattleBoardSpec.Grid;

        public static int CellAt100(int w, int h) => Math.Max(P.CellMin, Math.Min(P.CellMax, Math.Min((h - P.CellTrimH) / G, (w - P.CellTrimW) / G)));

        public static int MaxCell(int w, int h) =>
            Math.Max(Math.Max(1, Math.Min((int)Math.Floor((w - P.MaxTrimW) / G), (int)Math.Floor((h - P.MaxTrimH) / (double)G))), CellAt100(w, h));

        public static int MaxScale(int w, int h)
        {
            int pct = (int)Math.Floor(100.0 * MaxCell(w, h) / CellAt100(w, h) + 0.0001);
            return Math.Max(L.BoardScaleDefault, L.SliderRound * (pct / L.SliderRound));
        }

        public static int ClampScale(int percent, int w, int h) => Math.Min(BattleGeometry.ClampScale(percent), MaxScale(w, h));

        public static int Cell(int w, int h, int percent) =>
            Math.Max(1, Math.Min(MaxCell(w, h), BattleGeometry.Round(CellAt100(w, h) * ClampScale(percent, w, h) / 100.0)));

        public static int FramePad(int w, int h, int u)
        {
            float r = u / (float)CellAt100(w, h);
            r = Math.Max(L.Frame.RatioMin, Math.Min(L.Frame.RatioMax, r));
            return BattleGeometry.Round(L.Frame.Pad * r);
        }

        public static (int x, int y) Origin(int w, int h, int u) => ((w - G * u) / 2, h - G * u - P.BoardBottom);

        public static (int left, int right, int top) Panels(int w, int boardY) => (P.PanelLeft, w - P.PanelRightTrim, boardY - P.PanelRaise);

        public static (int x, int y) Spot(int index, int w, int boardY)
        {
            int baseX = index > 2 ? w - P.SpotRightTrim : w / P.SpotLeftDiv + P.SpotLeftAdd;
            return (L.Spots.X[index] + baseX, boardY - P.SpotRaise);
        }

        public static (int x, int y) Clock(int w, int boardY) => (w / 2, boardY - P.ClockRaise);

        public static (float x, float y, float size) Backdrop(int w, int boardY)
        {
            float ground = boardY - P.SpotRaise;
            float s = Math.Max(1f, Math.Max(ground / P.BackdropGround, w / P.BackdropSize));
            return ((w - P.BackdropSize * s) / 2, ground - P.BackdropGround * s, P.BackdropSize * s);
        }

        public static int PanelTop(int boardY) => boardY - P.PanelTopRaise;

        public static (int x, int y, int w, int h) Bar(bool right, bool power, int boardX, int boardY, int u)
        {
            int x = right ? boardX + G * u + (power ? P.PowerOutRight : P.ManaOutRight) : boardX - (power ? P.PowerOut : P.ManaOut);
            return (x, boardY - P.BarRise, P.BarW, G * u + P.BarExtra);
        }

        public static (int x, int y, int w, int h) Fill((int x, int y, int w, int h) bar) =>
            (bar.x + P.BarInset, bar.y + P.BarInset, P.FillW, bar.h - 2 * P.BarInset);

        public static int ManaPixels(int now, int max)
        {
            if (max <= 0) return 0;
            int f = BattleGeometry.Round(P.FillArt * (double)now / max);
            return Math.Max(0, Math.Min(P.FillArt, f));
        }

        public static int PowerPoints(int now, int max) => max <= 0 ? 0 : Math.Max(0, Math.Min(P.PowerSteps, (int)Math.Floor(P.PowerSteps * (double)now / max)));

        public static int PowerPixels(int points) => points > 0 ? P.PowerStep * points - P.PowerTrim : 0;

        public static int Drawn(int pixels, int fillH) => pixels <= 0 ? 0 : BattleGeometry.Round(Math.Min(pixels, P.FillArt) * (double)fillH / P.FillArt);

        public static int SlotX(int w, int position) => BattleGeometry.Round((w - P.ButtonSpan) / 2.0) + P.ButtonPitch * position;

        public static int ButtonX(int w, int button) => SlotX(w, P.Positions[button]);

        public static int ChatX(int w) => SlotX(w, P.ChatPosition);

        public static int ButtonTop(int h) => h - P.ButtonBottom - L.Buttons.Size;

        public static int LabelTop(int h) => h - P.ButtonBottom - L.Buttons.LabelLift;

        public static int SettingsX(int w) => w - P.SettingsRight;
    }
}
