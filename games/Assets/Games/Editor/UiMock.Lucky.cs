using Games.Core.Lucky;
using Games.Dev;
using Games.UI.Screens;

namespace Games.EditorTools
{
    public static partial class UiMock
    {
        /// <summary>
        /// Lật hình may mắn (cửa sổ Sự kiện, game-server/docs/rules/lucky.md): <c>hud-events-pick</c> đã chọn ô 4 (thẻ úp, dấu chọn),
        /// <c>hud-events-result</c> sau Chọn ô 4 (lưới, một quà, chữ kết quả), <c>hud-events-x10</c> sau Lật x10 (hai hàng quà, cửa sổ
        /// lớn thêm). Lưới bốc bằng nguồn giả <see cref="MockLuckyFlip"/> với hạt cố định.
        /// </summary>
        static void LuckyAt(WorldHud hud, string part)
        {
            HudState s = hud.State;
            s.Welfare.LuckyFlips = 11;
            s.Lucky.Reset();
            s.Lucky.Select(4);
            if (part != "events-pick")
            {
                MockLuckyFlip.Seed(1189);
                int mode = part == "events-x10" ? LuckyMessages.Batch : LuckyMessages.Single;
                LuckyOutcome o = MockLuckyFlip.Flip(s, mode, 4, out string error);
                if (o == null) throw new System.InvalidOperationException(error);
                s.Lucky.Result(true, o.Cell, o.Board, o.Rewards, o.Text);
            }
            hud.RefreshLucky();
        }
    }
}
