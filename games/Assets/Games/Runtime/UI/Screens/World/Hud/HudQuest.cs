using System;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudQuestSpec;

namespace Games.UI.Screens
{
    sealed class HudQuest
    {
        readonly Image mainTab, sideTab, arrow;
        readonly Text title, goal, hint;
        readonly RectTransform body;
        readonly HudSlide slide;
        Vector2 home;
        bool side, open;
        HudState state;

        public event Action PathFind;

        public HudQuest(RectTransform parent)
        {
            RectTransform root = Hu.Node(parent, "Quest", Spec.Root);
            body = Hu.Node(root, "Body", Spec.Body);
            home = body.anchoredPosition;
            slide = body.gameObject.AddComponent<HudSlide>();
            slide.seconds = HudStageSpec.SlideSeconds;

            mainTab = Tab(body, "Chính", Spec.MainTabX, () => Select(false));
            sideTab = Tab(body, "Phụ", Spec.SideTabX, () => Select(true));

            title = Hu.Txt(body, "Title", "", Spec.TitleSize, UiColor.Of(Palette.Name.Gold), true, TextAnchor.MiddleLeft, Spec.Title);
            goal = Hu.Txt(body, "Goal", "", Spec.GoalSize, UiColor.Of(Palette.Gdx.Green), true, TextAnchor.MiddleLeft, Spec.Goal);
            hint = Hu.Txt(body, "Hint", "Ấn để tìm đường", Spec.HintSize, UiColor.Of(HudColorSpec.QuestHint), true, TextAnchor.MiddleLeft, Spec.Hint);
            Image tap = Hu.Hit(body, "Tap", Spec.Tap);
            Hu.Click(tap, () => PathFind?.Invoke());

            arrow = Hu.Img(root, "Toggle", Spec.Arrow, Spec.ArrowRect);
            Hu.Click(arrow, Toggle);
            open = HudPrefs.QuestPanelOpen;
            Place(true);
        }

        Image Tab(RectTransform parent, string label, float x, Action tap)
        {
            Image bg = Hu.Nine(parent, label, Spec.TabActive, Spec.TabSlice, x, Spec.TabY, Spec.TabW, Spec.TabH);
            Hu.Txt(bg.transform, "Label", label, Spec.TabLabelSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, Spec.TabW, Spec.TabH, Edge.TL, HudFontSpec.Outline);
            Hu.Click(bg, tap);
            return bg;
        }

        void SetTab(Image tab, bool active)
        {
            string key = active ? Spec.TabActive : Spec.TabInactive;
            tab.sprite = Hu.Sliced(key, Spec.TabSlice);
        }

        void Select(bool sideQuest)
        {
            side = sideQuest;
            if (state != null) Show(state);
        }

        void Toggle()
        {
            open = !open;
            HudPrefs.QuestPanelOpen = open;
            Place(false);
        }

        void Place(bool instant)
        {
            slide.Go(home + new Vector2(open ? 0 : -Spec.CollapseShift * HudStageSpec.Scale, 0), instant);
            Hu.Put(arrow.rectTransform, Spec.ArrowRect);
            Hu.FlipX(arrow.rectTransform, open);
        }

        public void Show(HudState s)
        {
            state = s;
            SetTab(mainTab, !side);
            SetTab(sideTab, side);
            string t = side ? s.sideQuestTitle : s.questTitle, g = side ? s.sideQuestGoal : s.questGoal;
            bool has = !string.IsNullOrEmpty(t);
            title.text = has ? t : "Chưa có nhiệm vụ";
            goal.text = has && !string.IsNullOrEmpty(g) ? "- " + g : "";
            hint.gameObject.SetActive(has);
        }
    }
}
