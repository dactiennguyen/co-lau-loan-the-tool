using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class BaoDienWindow : HudWindowBase
    {
        public BaoDienWindow(HudWindows host) : base(host) { }

        public void Open()
        {
            RectTransform root = Begin("BaoDien", false);
            Image bg = UiKit.Img(root, "Background", HudFrameSpec.FullScreen.Background, 0, 0, 0, 0);
            UiKit.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            AspectRatioFitter fit = bg.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = HudFrameSpec.FullScreen.Aspect;
            Image plate = UiKit.Nine(root, "TitlePlate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, HudBaoDienSpec.PlateRect, Edge.T);
            UiKit.Txt(plate.transform, "Title", L.T("bao_dien.window.title"), TextStyle.Heading(HudBaoDienSpec.TitleSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline, UiColor.Of(Palette.Hud.TitleStroke)), HudBaoDienSpec.Title);
            RectTransform top = UiKit.Node(root, "Tabs", HudBaoDienSpec.Tabs, Edge.T);
            Image content = Panel(root, "Content", 0, 0, 0, 0);
            content.rectTransform.anchorMin = new Vector2(0, 0);
            content.rectTransform.anchorMax = new Vector2(1, 1);
            content.rectTransform.offsetMin = new Vector2(HudBaoDienSpec.ContentMin.x * HudStageSpec.Scale, HudBaoDienSpec.ContentMin.y * HudStageSpec.Scale);
            content.rectTransform.offsetMax = new Vector2(HudBaoDienSpec.ContentMax.x * HudStageSpec.Scale, HudBaoDienSpec.ContentMax.y * HudStageSpec.Scale);
            Text empty = UiKit.Txt(content.transform, "Empty", L.T("bao_dien.window.empty"), TextStyle.Body(HudBaoDienSpec.EmptySize, UiColor.Of(Palette.Gray), TextAnchor.MiddleCenter), 0, 0, 0, 0);
            UiKit.Stretch(empty.rectTransform);
            string[] names = { L.T("bao_dien.tab.season"), L.T("bao_dien.tab.quests") };
            new TabStrip(names.Length, (i, click) => Tab(top, names[i], i == 0, HudBaoDienSpec.TabX + HudBaoDienSpec.TabStep * i, HudBaoDienSpec.TabY,
                HudBaoDienSpec.TabW, HudBaoDienSpec.TabH, click), SetTab, k => empty.gameObject.SetActive(k == 0));
            // Dọc: sqr.h() đặt nút ở (W − 40, 4) (HudBaoDienSpec.Portrait); neo phải nên tính theo khung ngang.
            Rect closeRect = StageMode.Portrait ? HudBaoDienSpec.Portrait.Close(HudStageSpec.Width) : HudBaoDienSpec.CloseRect;
            Image close = UiKit.Img(root, "Close", HudFrameSpec.Dialog.Close, closeRect, Edge.TR);
            UiKit.Click(close, Close);
        }
    }
}
