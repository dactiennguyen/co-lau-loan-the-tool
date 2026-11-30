using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void Events()
        {
            HudState s = _hud.State;
            RectTransform f = Dialog("Events", "Lật hình may mắn", HudEventsSpec.Box, HudEventsSpec.Grow);
            Panel(f, "Cards", HudEventsSpec.Cards);
            Panel(f, "Info", HudEventsSpec.Info);
            Hu.Para(f, "Text", "Chọn vật phẩm để xem thông tin.", HudEventsSpec.TextSize, Color.black, false,
                TextAnchor.MiddleCenter, HudEventsSpec.Text);
            for (int r = 0; r < HudEventsSpec.Rows; r++)
                for (int c = 0; c < HudEventsSpec.Columns; c++)
                {
                    Image card = Card(f, $"Card {r}{c}", HudCommonSpec.RowCard, HudEventsSpec.CardX + HudEventsSpec.CardStepX * c,
                        HudEventsSpec.CardY + HudEventsSpec.CardStepY * r, HudEventsSpec.CardSize, HudEventsSpec.CardSize);
                    card.color = UiColor.Of(HudColorSpec.LuckyCard);
                    Hu.Img(card.transform, "Mark", HudEventsSpec.Mark, HudEventsSpec.MarkRect);
                    Hu.Click(card, null);
                }
            Label(f, "Flips", "Số lượt lật còn lại của bạn là: " + s.LuckyFlips, HudEventsSpec.TextSize, Color.black, false, TextAnchor.MiddleCenter,
                HudEventsSpec.Flips);
            Btn(f, "Chọn", true, HudEventsSpec.Choose, () => UiKit.Toast(f, "Chưa nối máy chủ"));
            Btn(f, "Lật x10", true, HudEventsSpec.Flip10, () => UiKit.Toast(f, "Chưa nối máy chủ"));
        }
    }
}
