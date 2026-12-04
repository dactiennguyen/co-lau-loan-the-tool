using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void BaoDien()
        {
            RectTransform root = Begin("BaoDien", false);
            Image bg = HudUi.Img(root, "Background", HudFrameSpec.FullScreen.Background, 0, 0, 0, 0);
            UiKit.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            AspectRatioFitter fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = HudFrameSpec.FullScreen.Aspect;
            Image plate = HudUi.Nine(root, "TitlePlate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, HudBaoDienSpec.PlateRect, Edge.T);
            HudUi.Txt(plate.transform, "Title", L.T("bao_dien.window.title"), HudBaoDienSpec.TitleSize, Color.white, true, TextAnchor.MiddleCenter, HudBaoDienSpec.Title,
                Edge.TL, HudFontSpec.Outline, UiColor.Of(Palette.Hud.TitleStroke));
            RectTransform top = HudUi.Node(root, "Tabs", HudBaoDienSpec.Tabs, Edge.T);
            Image content = Panel(root, "Content", 0, 0, 0, 0);
            content.rectTransform.anchorMin = new Vector2(0, 0);
            content.rectTransform.anchorMax = new Vector2(1, 1);
            content.rectTransform.offsetMin = new Vector2(HudBaoDienSpec.ContentMin.x * HudStageSpec.Scale, HudBaoDienSpec.ContentMin.y * HudStageSpec.Scale);
            content.rectTransform.offsetMax = new Vector2(HudBaoDienSpec.ContentMax.x * HudStageSpec.Scale, HudBaoDienSpec.ContentMax.y * HudStageSpec.Scale);
            Text empty = HudUi.Txt(content.transform, "Empty", L.T("bao_dien.window.empty"), HudBaoDienSpec.EmptySize, UiColor.Of(Palette.Gray), false,
                TextAnchor.MiddleCenter, 0, 0, 0, 0);
            UiKit.Stretch(empty.rectTransform);
            string[] names = { L.T("bao_dien.tab.season"), L.T("bao_dien.tab.quests") };
            var tabs = new Image[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                tabs[i] = Tab(top, names[i], i == 0, HudBaoDienSpec.TabX + HudBaoDienSpec.TabStep * i, HudBaoDienSpec.TabY, HudBaoDienSpec.TabW,
                    HudBaoDienSpec.TabH, () =>
                {
                    for (int j = 0; j < names.Length; j++) SetTab(tabs[j], j == k);
                    empty.gameObject.SetActive(k == 0);
                });
            }
            // Dọc: sqr.h() đặt nút ở (W − 40, 4) (HudBaoDienSpec.Portrait); neo phải nên tính theo khung ngang.
            Rect closeRect = StageMode.Portrait ? HudBaoDienSpec.Portrait.Close(HudStageSpec.Width) : HudBaoDienSpec.CloseRect;
            Image close = HudUi.Img(root, "Close", HudFrameSpec.Dialog.Close, closeRect, Edge.TR);
            HudUi.Click(close, Close);
        }
    }
}
