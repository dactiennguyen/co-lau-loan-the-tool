using System;
using Games.Core.Battle.Presentation;
using Games.Core.Battle.Rules;
using PortraitView = Games.UI.Specs.BattleViewSpec.Portrait;

namespace Games.UI.Screens
{
    // docs/remake/portrait-mode.md#trận-đánh
    public static class BattlePortrait
    {
        const int G = BattleBoardSpec.Grid;

        // sqll.c(Z) 0x11cd274: N = !(board width / 8 ≤ (W − 84) / 8). N false: mana and power are vertical bars beside the board
        // (sqll.a([IIII) 0x11d348c); N true (board scale above 100 %): sqll.a28 0x11df098 draws them as rows in the tall side panel, as in landscape.
        public static bool BarsBesideBoard(int w, int u) => u <= (w - PortraitView.CellTrimW) / G;

        public static int CellAt100(int w, int h) => Math.Max(PortraitView.CellMin, Math.Min(PortraitView.CellMax, Math.Min((h - PortraitView.CellTrimH) / G, (w - PortraitView.CellTrimW) / G)));

        public static int MaxCell(int w, int h) =>
            Math.Max(Math.Max(1, Math.Min((int)Math.Floor((w - PortraitView.MaxTrimW) / G), (int)Math.Floor((h - PortraitView.MaxTrimH) / (double)G))), CellAt100(w, h));

        public static int MaxScale(int w, int h)
        {
            int pct = (int)Math.Floor(100.0 * MaxCell(w, h) / CellAt100(w, h) + 0.0001);
            return Math.Max(BattleLayoutSpec.BoardScaleDefault, BattleLayoutSpec.SliderRound * (pct / BattleLayoutSpec.SliderRound));
        }

        public static int ClampScale(int percent, int w, int h) => Math.Min(BattleGeometry.ClampScale(percent), MaxScale(w, h));

        public static int Cell(int w, int h, int percent) =>
            Math.Max(1, Math.Min(MaxCell(w, h), BattleGeometry.Round(CellAt100(w, h) * ClampScale(percent, w, h) / 100.0)));

        public static int FramePad(int w, int h, int u)
        {
            float r = u / (float)CellAt100(w, h);
            r = Math.Max(BattleLayoutSpec.Frame.RatioMin, Math.Min(BattleLayoutSpec.Frame.RatioMax, r));
            return BattleGeometry.Round(BattleLayoutSpec.Frame.Pad * r);
        }

        public static (int x, int y) Origin(int w, int h, int u) => ((w - G * u) / 2, h - G * u - PortraitView.BoardBottom);

        public static (int left, int right, int top) Panels(int w, int boardY) => (PortraitView.PanelLeft, w - PortraitView.PanelRightTrim, boardY - PortraitView.PanelRaise);

        public static (int x, int y) Spot(int index, int w, int boardY)
        {
            int baseX = index > 2 ? w - PortraitView.SpotRightTrim : w / PortraitView.SpotLeftDiv + PortraitView.SpotLeftAdd;
            return (BattleLayoutSpec.Spots.X[index] + baseX, boardY - PortraitView.SpotRaise);
        }

        public static (int x, int y) Clock(int w, int boardY) => (w / 2, boardY - PortraitView.ClockRaise);

        public static (float x, float y, float size) Backdrop(int w, int boardY)
        {
            float ground = boardY - PortraitView.SpotRaise;
            float s = Math.Max(1f, Math.Max(ground / PortraitView.BackdropGround, w / PortraitView.BackdropSize));
            return ((w - PortraitView.BackdropSize * s) / 2, ground - PortraitView.BackdropGround * s, PortraitView.BackdropSize * s);
        }

        public static int PanelTop(int boardY) => boardY - PortraitView.PanelTopRaise;

        public static (int x, int y, int w, int h) Bar(bool right, bool power, int boardX, int boardY, int u)
        {
            int x = right ? boardX + G * u + (power ? PortraitView.PowerOutRight : PortraitView.ManaOutRight) : boardX - (power ? PortraitView.PowerOut : PortraitView.ManaOut);
            return (x, boardY - PortraitView.BarRise, PortraitView.BarW, G * u + PortraitView.BarExtra);
        }

        public static (int x, int y, int w, int h) Fill((int x, int y, int w, int h) bar) =>
            (bar.x + PortraitView.BarInset, bar.y + PortraitView.BarInset, PortraitView.FillW, bar.h - 2 * PortraitView.BarInset);

        public static int ManaPixels(int now, int max)
        {
            if (max <= 0) return 0;
            int f = BattleGeometry.Round(PortraitView.FillArt * (double)now / max);
            return Math.Max(0, Math.Min(PortraitView.FillArt, f));
        }

        public static int PowerPoints(int now, int max) => max <= 0 ? 0 : Math.Max(0, Math.Min(PortraitView.PowerSteps, (int)Math.Floor(PortraitView.PowerSteps * (double)now / max)));

        public static int PowerPixels(int points) => points > 0 ? PortraitView.PowerStep * points - PortraitView.PowerTrim : 0;

        public static int Drawn(int pixels, int fillH) => pixels <= 0 ? 0 : BattleGeometry.Round(Math.Min(pixels, PortraitView.FillArt) * (double)fillH / PortraitView.FillArt);

        public static int SlotX(int w, int position) => BattleGeometry.Round((w - PortraitView.ButtonSpan) / 2.0) + PortraitView.ButtonPitch * position;

        public static int ButtonX(int w, int button) => SlotX(w, PortraitView.Positions[button]);

        public static int ChatX(int w) => SlotX(w, PortraitView.ChatPosition);

        public static int ButtonTop(int h) => h - PortraitView.ButtonBottom - BattleLayoutSpec.Buttons.Size;

        public static int LabelTop(int h) => h - PortraitView.ButtonBottom - BattleLayoutSpec.Buttons.LabelLift;

        public static int SettingsX(int w) => w - PortraitView.SettingsRight;

        /// <summary>Đỉnh nút cài đặt so với đỉnh vùng game: âm là lên phần chừa <paramref name="inset"/> cạnh tai thỏ; không chừa thì 0 như gốc.</summary>
        public static int SettingsTop(float inset) => Math.Min(0, PortraitView.SettingsScreenTop - BattleGeometry.Round(inset));
    }
}
