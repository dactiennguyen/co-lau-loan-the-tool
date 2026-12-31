using System;
using Games.Core.Battle.Rules;

namespace Games.Core.Battle.Presentation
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
            return Math.Max(1, Math.Min(MaxCell(w, h, safeInset), Round(d * s / 100.0)));
        }

        public static int MaxScale(int w, int h, int safeInset = 0)
        {
            int d = Math.Max(1, CellAt100(w, h));
            int e = MaxCell(w, h, safeInset);
            int pct = (int)Math.Floor(100.0 * e / d + 0.0001);
            return Math.Max(100, 5 * (pct / 5));
        }

        public static bool Fits(int h, int u) => u <= (h - BattleLayoutSpec.LandscapeTrim) / (float)G;

        public static (int x, int y) Origin(int w, int h, int u)
        {
            int x = (w - G * u) / 2;
            int y = Fits(h, u)
                ? Round((h - G * u - BattleLayoutSpec.TopFitTrim) / 2.0 + BattleLayoutSpec.TopFitBase)
                : Round((h - G * u - BattleLayoutSpec.TopTrim) / 2.0 + BattleLayoutSpec.TopBase);
            return (x, y);
        }

        public static float FighterScale(int percent) =>
            Math.Max(BattleLayoutSpec.CharacterScaleMin, Math.Min(BattleLayoutSpec.CharacterScaleMax, percent)) / 100f;

        // docs/app/battle-fighters.md#bóng-dưới-chân-commhsqcg
        public static (int w, int h, int shift) Shadow(int fileW, int fileH, int side)
        {
            int w = fileW / BattleFighterSpec.Shadow.Tier, h = fileH / BattleFighterSpec.Shadow.Tier;
            int shift = (int)Math.Floor(BattleFighterSpec.Shadow.Shift * w / (double)BattleFighterSpec.Shadow.Basis + 0.5);
            return (w, h, side == 0 ? -shift : shift);
        }

        // docs/app/hud-windows.md#bóng-dưới-chân-trong-hồ-sơ: com.g.e.sqci.run (0x29dc514) gọi sqcg.a(sql, sqci, Q + A, R + 5 + B + D − 2)
        // với khung vẽ ở (Q, R + 5), A = B = 0; sqcg.a1 (0x9477d4) vẽ ảnh neo 17 (giữa ngang, đỉnh) ở x + C/2 ∓ lệch.
        /// <summary>Bóng dưới chân của một khung nhân vật C × D đứng ở (0, 0): góc trên-trái và cỡ của bóng, y xuống.</summary>
        public static (int x, int y, int w, int h) FrameShadow(int fileW, int fileH, int frameW, int frameH, bool mirrored)
        {
            (int w, int h, int shift) = Shadow(fileW, fileH, mirrored ? 0 : 1);
            return (frameW / 2 + shift - w / 2, frameH - BattleFighterSpec.Shadow.Drop, w, h);
        }

        public static float Zoom(int u) => u / (float)BattleBoardSpec.Cell;

        public static int FramePad(int w, int h, int u)
        {
            float r = u / (float)Math.Max(1, CellAt100(w, h));
            r = Math.Max(BattleLayoutSpec.Frame.RatioMin, Math.Min(BattleLayoutSpec.Frame.RatioMax, r));
            return Round(BattleLayoutSpec.Frame.Pad * r);
        }

        public static float CheckerAlpha(int row, int col, bool tower = false)
        {
            bool even = (row + col) % 2 == 0;
            if (tower) return (even ? BattleLayoutSpec.Frame.TowerEvenAlpha : BattleLayoutSpec.Frame.TowerOddAlpha) / 255f;
            return (even ? BattleLayoutSpec.Frame.EvenAlpha : BattleLayoutSpec.Frame.OddAlpha) / 255f;
        }

        public static int PanelTop(int boardY) => Math.Max(boardY - BattleLayoutSpec.Side.Raise, BattleLayoutSpec.Side.MinTop);

        public static (int left, int right, int top) Panels(int boardX, int boardY, int u) =>
            (boardX - BattleLayoutSpec.Side.LeftGap, boardX + G * u + BattleLayoutSpec.Side.RightGap, PanelTop(boardY));

        public static (int x, int y) Clock(int h, int boardX, int boardY, int u)
        {
            if (Fits(h, u)) return (boardX + G * u / 2, Round(boardY - BattleLayoutSpec.Clock.Drop - BattleLayoutSpec.Clock.Half));
            return (boardX - BattleLayoutSpec.Clock.Aside + BattleLayoutSpec.Clock.HalfW - BattleLayoutSpec.Clock.ArtShift,
                PanelTop(boardY) + BattleLayoutSpec.Clock.Aside + BattleLayoutSpec.Clock.HalfW + BattleLayoutSpec.Clock.ArtDrop);
        }

        public static int ButtonLeft(float safeInset = 0) => Round(BattleLayoutSpec.Buttons.Left + safeInset);

        // withAssist: cột bốn ô, ô 0 là nút Đánh hộ.
        static int ButtonBottom(int slot, bool withAssist) => (withAssist ? BattleLayoutSpec.Buttons.BottomWithAssist : BattleLayoutSpec.Buttons.Bottom)[slot];

        public static int ButtonTop(int h, int slot, bool withAssist = false) => h - ButtonBottom(slot, withAssist) - BattleLayoutSpec.Buttons.Size;

        public static int LabelTop(int h, int slot, bool withAssist = false) => h - ButtonBottom(slot, withAssist) - BattleLayoutSpec.Buttons.LabelLift;

        // docs/app/battle-screen.md#chữ-máu-khung-bên
        public static string HpText(long hp, long max) => Math.Max(0, hp) + "/" + Math.Max(0, max);

        public static int ChatX(int w) => w - BattleLayoutSpec.Buttons.ChatRight - BattleLayoutSpec.Buttons.Small;

        public static int SettingsX(int w) => ChatX(w) + BattleLayoutSpec.Buttons.Pitch;

        public static float BannerScale(int u) =>
            Math.Max(BattleLayoutSpec.Banner.Min, Math.Min(BattleLayoutSpec.Banner.Max, u / BattleLayoutSpec.Banner.Cell));

        public static float NoticeScale(int percent) =>
            Math.Max(BattleLayoutSpec.NoticeScaleMin, Math.Min(BattleLayoutSpec.NoticeScaleMax, percent)) / 100f;

        public static int BandEdge(int boardSide) => Math.Max(BattleLayoutSpec.Banner.BandEdgeMin, Round(BattleLayoutSpec.Banner.BandEdge * boardSide));

        public static (float x, float y, float w, float h) Cover(float w, float h, float tw, float th)
        {
            float s = Math.Max(w / tw, h / th);
            return ((w - tw * s) / 2, (h - th * s) / 2, tw * s, th * s);
        }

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

        // docs/app/battle-screen.md#banner-thắngthua
        public static (int x, int y) BannerTopLeft(int cx, int cy, int w, int h) => (cx - (w >> 1), cy - (h >> 1));

        public static (int x, int y) BoardCenter(int boardX, int boardY, int u) => (boardX + G * u / 2, boardY + G * u / 2);

        public static int Round(double v) => (int)Math.Floor(v + 0.5);

        public static float ShiftScale(int u) =>
            Math.Max(BattleLayoutSpec.Banner.ShiftMin, Math.Min(BattleLayoutSpec.Banner.Max, u / BattleLayoutSpec.Banner.Cell));

        public static float BannerFactor(int kind, int u) => BattleBanners.PopStyle(kind) ? BannerScale(u) : ShiftScale(u);

        public static int HpWidth(int hp, int max)
        {
            if (hp <= 0 || max <= 0) return 0;
            int w = (int)((long)BattleLayoutSpec.Side.HpW * Math.Min(hp, max) / max);
            return Math.Max(BattleLayoutSpec.Side.HpMinW, Math.Min(BattleLayoutSpec.Side.HpW, w));
        }

        // docs/app/battle-screen.md#thanh-máu-và-lớp-thưởng
        public static (int layer, int width)[] HpLayers(int bonus, int width)
        {
            int top = Math.Min(BattleLayoutSpec.Side.HpBonusTop, bonus);
            (int, int) under = (top - 1, BattleLayoutSpec.Side.HpW), fill = (bonus >= 1 ? top : 0, width);
            if (bonus < 1) return width > 0 ? new[] { fill } : new (int, int)[0];
            return width > 0 ? new[] { under, fill } : new[] { under };
        }

        public static int SliderValue(int min, int max, float t)
        {
            int step = BattleLayoutSpec.SliderRound;
            int v = Round(min + (max - min) * t);
            v = (int)Math.Floor(v / (double)step + 0.5) * step;
            return Math.Max(min, Math.Min(max, v));
        }

        public static int ChatWidth(int stageWidth) =>
            Math.Max(BattleLayoutSpec.ChatBox.Min, Math.Min(BattleLayoutSpec.ChatBox.Max, stageWidth - BattleLayoutSpec.ChatBox.Trim));
    }
}
