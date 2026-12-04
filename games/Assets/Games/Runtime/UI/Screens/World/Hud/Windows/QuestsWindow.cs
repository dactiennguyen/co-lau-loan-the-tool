using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using QuestsPortrait = Games.UI.Specs.HudQuestsSpec.Portrait;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void Quests(int tab = 0)
        {
            HudState s = _hud.State;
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
            var tabs = new Image[2];
            RectTransform page = HudUi.Node(f, "Page", 0, 0, box.width, box.height);
            void Show(int k)
            {
                for (int j = 0; j < 2; j++) SetTab(tabs[j], j == k);
                DestroyChildren(page);
                Panel(page, "Detail", detail);
                if (k == 1 || s.QuestSteps.Count == 0)
                {
                    Label(page, "Empty", L.T("quest.window.empty"), HudFontSpec.Size16, Color.black, false, TextAnchor.MiddleCenter, empty);
                    return;
                }
                RectTransform body = Scroll(page, "Body", detail, out _);
                Label(body, "Name", s.QuestName, HudFontSpec.Size18, NameRedInk, false, TextAnchor.UpperCenter, nameRect);
                float y = HudQuestsSpec.StepTop;
                for (int i = 0; i < s.QuestSteps.Count; i++)
                {
                    HudState.QuestStep st = s.QuestSteps[i];
                    bool done = i < s.QuestStepIndex, now = i == s.QuestStepIndex;
                    string count = st.Required > 1 ? $" ({(done ? st.Required : now ? s.QuestProgress : 0)}/{st.Required})" : "";
                    Color col = now ? ForestInk : done ? LightGrayInk : Color.black;
                    Label(body, "Step " + i, "- " + st.Text + count, HudFontSpec.Size16, col, false, TextAnchor.UpperLeft, HudQuestsSpec.StepX, y,
                        textW, HudQuestsSpec.StepH);
                    y += HudQuestsSpec.StepH;
                }
                Text desc = HudUi.Para(body, "Desc", s.QuestDescription, HudFontSpec.Size16, Color.black, false, TextAnchor.UpperLeft, HudQuestsSpec.StepX, y,
                    textW, HudQuestsSpec.DescH);
                desc.lineSpacing = HudQuestsSpec.DescLineHeight / (HudFontSpec.Size16 * CommonSpec.LineFactor);
                y += Mathf.Ceil(desc.preferredHeight / HudStageSpec.Scale) + HudQuestsSpec.BottomPad;
                ContentHeight(body, Mathf.Max(detail.height, y));
            }
            tabs[0] = Tab(f, L.T("quest.tab.main"), tab == 0, mainTab, () => Show(0));
            tabs[1] = Tab(f, L.T("quest.tab.side"), tab == 1, sideTab, () => Show(1));
            Show(tab);
        }
    }
}
