using Games.Core.Common;
using UnityEngine;

namespace Games.UI.Specs
{
    /// <summary>
    /// Khung Tranh Bá trên bản đồ (docs/remake/clan-war-plan.md mục 9; bản làm lại, game gốc không có). Neo góc trên phải, ngay dưới hàng icon
    /// nhanh: giữa trên là khung người đang chọn, bên trái là bảng nhiệm vụ, dưới là nút nhảy (ngang) hay khung người đang chọn (dọc, y 290).
    /// Toạ độ trong khung thiết kế ngang 1068 × 500, neo phải (<c>Edge.TR</c>) nên đúng cả khi dọc.
    /// </summary>
    public static class HudClanWarSpec
    {
        public const float W = 240, H = 92, RightGap = 6;
        /// <summary>Đỉnh khung: dưới đáy chữ hàng icon nhanh (ngang 82 + 64), dọc dưới đáy hàng khi có nút Nạp (115 + 60).</summary>
        public const float Top = 152, PortraitTop = 180;

        public static Rect Box(bool portrait) => new Rect(HudStageSpec.Width - RightGap - W, portrait ? PortraitTop : Top, W, H);

        /// <summary>Lề trái, phải của chữ trong khung; bốn dòng, dòng i có tâm ở <see cref="Rows"/>[i].</summary>
        public const float PadX = 9, LineH = 20;
        public static readonly float[] Rows = { 13, 34, 53, 75 };
        public const float TitleSize = 16, TextSize = 14;

        /// <summary>Nút Xếp hạng góc dưới phải (cùng ảnh nút với tab "Đấu" của bảng nhiệm vụ).</summary>
        public const float ButtonW = 78, ButtonH = 22, ButtonBottom = 4, ButtonLabelSize = 14;

        public static readonly Color Phase = UiColor.Of(Palette.Name.Gold);
        public static readonly Color Label = HudQuestSpec.Arena.Grey, Value = Color.white;
        public static readonly Color Clock = HudQuestSpec.Arena.Green, ClockEnded = HudQuestSpec.Arena.Grey;
        /// <summary>Chuỗi thắng đang có (cam), tới mức Liên Trảm có điểm (đỏ cam đậm hơn).</summary>
        public static readonly Color Streak = UiColor.Of(0xFFC040), StreakPaying = UiColor.Of(Palette.Orange);
        public static readonly Color Protected = HudQuestSpec.Arena.Green;

        /// <summary>Cửa sổ xếp hạng: khung, cột như BXH (<see cref="HudRankingSpec"/>), hai tab rộng hơn tab BXH cho chữ "Sát Thương Boss".</summary>
        public static class Ranking
        {
            public const float TabW = 150;
        }
    }
}
