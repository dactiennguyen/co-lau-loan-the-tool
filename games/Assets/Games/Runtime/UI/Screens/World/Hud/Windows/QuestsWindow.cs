using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using QuestsPortrait = Games.UI.Specs.HudQuestsSpec.Portrait;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class QuestsWindow : HudWindowBase
    {
        public QuestsWindow(HudWindows host) : base(host) { }

        static readonly Color NameRedInk = UiColor.Of(Palette.Name.Red);

        public void Open(int tab = 0)
        {
            HudState s = Hud.State;
            bool portrait = StageMode.Portrait;
            (int sw, int sh) = StageSize.Current();
            Rect box = HudQuestsSpec.Box, detail = HudQuestsSpec.Detail, empty = HudQuestsSpec.Empty, nameRect = HudQuestsSpec.Name;
            Rect mainTab = HudQuestsSpec.MainTab, sideTab = HudQuestsSpec.SideTab;
            float textW = HudQuestsSpec.StepW, scale = 1;
            if (portrait)
            {
                float pw = QuestsPortrait.W(sw);
                box = FromStage(HudPortraitDialogSpec.Box(pw, QuestsPortrait.H, sw, sh));
                scale = HudPortraitDialogSpec.Scale(pw, sw);
                detail = QuestsPortrait.Detail(sw);
                empty = QuestsPortrait.Empty(sw);
                textW = QuestsPortrait.TextW(sw);
                nameRect = new Rect(nameRect.x, nameRect.y, textW, nameRect.height);
                mainTab = QuestsPortrait.MainTab(sw);
                sideTab = QuestsPortrait.SideTab(sw);
            }
            RectTransform f = Win("Quests", L.T("quest.window.title"), box, scale);
            TabStrip tabs = null;
            RectTransform page = UiKit.Node(f, "Page", 0, 0, box.width, box.height);
            void Show(int k)
            {
                tabs.Select(k);
                page.ClearChildren();
                Panel(page, "Detail", detail);
                if (k == 1 || s.Quest.Steps.Count == 0)
                {
                    UiKit.Txt(page, "Empty", L.T("quest.window.empty"), TextStyle.Body(HudFontSpec.Size16, Color.black, TextAnchor.MiddleCenter), empty);
                    return;
                }
                RectTransform body = Scroll(page, "Body", detail, out _);
                UiKit.Txt(body, "Name", s.Quest.Name, TextStyle.Body(HudFontSpec.Size18, NameRedInk, TextAnchor.UpperCenter), nameRect);
                float y = HudQuestsSpec.StepTop;
                for (int i = 0; i < s.Quest.Steps.Count; i++)
                {
                    QuestState.QuestStep st = s.Quest.Steps[i];
                    bool done = i < s.Quest.StepIndex, now = i == s.Quest.StepIndex;
                    string count = st.Required > 1 ? $" ({(done ? st.Required : now ? s.Quest.Progress : 0)}/{st.Required})" : "";
                    Color col = now ? ForestInk : done ? LightGrayInk : Color.black;
                    UiKit.Txt(body, "Step " + i, "- " + st.Text + count, TextStyle.Body(HudFontSpec.Size16, col, TextAnchor.UpperLeft), HudQuestsSpec.StepX, y,
                        textW, HudQuestsSpec.StepH);
                    y += HudQuestsSpec.StepH;
                }
                Text desc = UiKit.Txt(body, "Desc", s.Quest.Description, TextStyle.Body(HudFontSpec.Size16, Color.black, TextAnchor.UpperLeft).Wrapped(), HudQuestsSpec.StepX, y,
                    textW, HudQuestsSpec.DescH);
                desc.lineSpacing = HudQuestsSpec.DescLineHeight / (HudFontSpec.Size16 * CommonSpec.LineFactor);
                y += Mathf.Ceil(desc.preferredHeight / HudStageSpec.Scale) + HudQuestsSpec.BottomPad;
                ContentHeight(body, Mathf.Max(detail.height, y));
            }
            tabs = new TabStrip(2, (i, click) => i == 0 ? Tab(f, L.T("quest.tab.main"), tab == 0, mainTab, click) : Tab(f, L.T("quest.tab.side"), tab == 1, sideTab, click),
                SetTab, Show, selectOnClick: false);
            Show(tab);
        }
    }
}
