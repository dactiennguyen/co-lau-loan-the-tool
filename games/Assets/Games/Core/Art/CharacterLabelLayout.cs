using System;
using Games.Core.Common;
using Games.Core.Text;

namespace Games.Core.Art
{
    public static class CharacterLabelLayout
    {
        public static int CenterX(int frameLeft, int frameWidth = LabelSpec.FrameWidth) => frameLeft + frameWidth / 2;

        public static int NameTop(int frameTop, int lineHeight) => frameTop - lineHeight - LabelSpec.NameGap;

        public static int RowHeight(int lineHeight) => Math.Max(LabelSpec.IconSize, lineHeight);

        public static int RowTop(int nameTop, int lineHeight) => nameTop - RowHeight(lineHeight);

        public static int IconLeft(int centerX, int textWidth) => centerX - (textWidth + LabelSpec.IconSize + LabelSpec.IconGap) / 2;

        public static int TextLeft(int centerX, int textWidth) => IconLeft(centerX, textWidth) + LabelSpec.IconSize + LabelSpec.IconGap;

        public static int IconTop(int rowTop, int lineHeight) => rowTop + (RowHeight(lineHeight) - LabelSpec.IconSize) / 2;

        public static int TextTop(int rowTop, int lineHeight) => rowTop + (RowHeight(lineHeight) - lineHeight) / 2;

        /// <summary>Điểm đặt danh hiệu (y hướng xuống): trên đỉnh hàng thẻ sứ quân <paramref name="rowTop"/>, không có thẻ thì trên đỉnh
        /// tên <paramref name="nameTop"/>, cách <see cref="LabelSpec.TitleGap"/> (<c>sqls.a(g, x, e, cx, y3)</c> với y3 của <c>sqlp.c</c>).</summary>
        public static int TitleBase(int nameTop, int rowTop, bool clan) => (clan ? rowTop : nameTop) - LabelSpec.TitleGap;

        /// <summary>Bước của hình danh hiệu ở tick 40 ms <paramref name="tick"/>: <c>Ticks[(tick / hold + seed) % số bước]</c>, hold ít nhất 1;
        /// <paramref name="seed"/> là mã nhân vật để hai người cùng danh hiệu không nhấp nháy cùng nhịp. −1 khi động tác không có bước.</summary>
        public static int TitleStep(FxAction action, long tick, long seed)
        {
            if (action == null || action.Ticks.Length == 0) return -1;
            long i = (Math.Max(0, tick) / Math.Max(1, action.Hold) + Math.Max(0, seed)) % action.Ticks.Length;
            int step = action.Ticks[i];
            return step >= 0 && step < action.Steps.Length ? step : -1;
        }

        public static uint NameColor(bool self) => self ? LabelSpec.SelfNameColor : LabelSpec.OtherNameColor;

        /// <summary>Màu tên sứ quân: <c>sqlp.af</c> (FFD660), sứ quân có Uy danh thì GOLD (chỉ có ở remake).</summary>
        public static uint TagColor(ClanTag tag) => tag.honor ? LabelSpec.HonorColor : LabelSpec.TagColor;

        /// <summary>Chữ cạnh cờ: tên sứ quân; Chủ soái của sứ quân có Uy danh thêm "· Danh tướng" (chỉ có ở remake).</summary>
        public static string TagText(ClanTag tag) => tag.HonoredLeader ? L.F("clan.tag.honored_leader", ("clan", tag.name)) : tag.name;
    }
}
