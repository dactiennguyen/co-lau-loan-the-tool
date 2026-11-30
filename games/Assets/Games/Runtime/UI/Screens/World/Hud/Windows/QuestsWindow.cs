using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void Quests(int tab = 0)
        {
            HudState s = hud.State;
            RectTransform f = Win("Quests", "Nhiệm vụ", HudQuestsSpec.Box);
            var tabs = new Image[2];
            RectTransform page = Hu.Node(f, "Page", HudQuestsSpec.Page);
            void Show(int k)
            {
                for (int j = 0; j < 2; j++) SetTab(tabs[j], j == k);
                DestroyChildren(page);
                Panel(page, "Detail", HudQuestsSpec.Detail);
                if (k == 1 || s.questSteps.Count == 0)
                {
                    Label(page, "Empty", "Chưa có thông tin nhiệm vụ.", HudFontSpec.Size16, Color.black, false, TextAnchor.MiddleCenter, HudQuestsSpec.Empty);
                    return;
                }
                RectTransform body = Scroll(page, "Body", HudQuestsSpec.Detail, out _);
                Label(body, "Name", s.questName, HudFontSpec.Size18, NameRedInk, false, TextAnchor.UpperCenter, HudQuestsSpec.Name);
                float y = HudQuestsSpec.StepTop;
                for (int i = 0; i < s.questSteps.Count; i++)
                {
                    HudState.QuestStep st = s.questSteps[i];
                    bool done = i < s.questStep, now = i == s.questStep;
                    string count = st.required > 1 ? $" ({(done ? st.required : now ? s.questProgress : 0)}/{st.required})" : "";
                    Color col = now ? ForestInk : done ? LightGrayInk : Color.black;
                    Label(body, "Step " + i, "- " + st.text + count, HudFontSpec.Size16, col, false, TextAnchor.UpperLeft, HudQuestsSpec.StepX, y,
                        HudQuestsSpec.StepW, HudQuestsSpec.StepH);
                    y += HudQuestsSpec.StepH;
                }
                Text desc = Hu.Para(body, "Desc", s.questDescription, HudFontSpec.Size16, Color.black, false, TextAnchor.UpperLeft, HudQuestsSpec.StepX, y,
                    HudQuestsSpec.StepW, HudQuestsSpec.DescH);
                desc.lineSpacing = HudQuestsSpec.DescLineHeight / (HudFontSpec.Size16 * CommonSpec.LineFactor);
                y += Mathf.Ceil(desc.preferredHeight / HudStageSpec.Scale) + HudQuestsSpec.BottomPad;
                ContentHeight(body, Mathf.Max(HudQuestsSpec.Detail.height, y));
            }
            tabs[0] = Tab(f, "Chính", tab == 0, HudQuestsSpec.MainTab, () => Show(0));
            tabs[1] = Tab(f, "Phụ", tab == 1, HudQuestsSpec.SideTab, () => Show(1));
            Show(tab);
        }
    }
}
