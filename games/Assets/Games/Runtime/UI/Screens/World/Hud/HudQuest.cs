using System;
using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudQuestSpec;

namespace Games.UI.Screens
{
    sealed class HudQuest
    {
        readonly Image _mainTab, _sideTab, _arrow;
        readonly Text _title, _goal, _hint;
        readonly RectTransform _body;
        readonly HudSlide _slide;
        Vector2 _home;
        bool _side, _open;
        HudState _state;

        bool _edgeOpen;

        public event Action PathFind;
        public GameObject Root { get; }

        public HudQuest(RectTransform parent)
        {
            RectTransform root = HudUi.Node(parent, "Quest", Spec.Root);
            Root = root.gameObject;
            _body = HudUi.Node(root, "Body", P ? Spec.Portrait.Body : Spec.Body);
            _home = _body.anchoredPosition;
            _slide = _body.gameObject.AddComponent<HudSlide>();
            _slide.seconds = HudStageSpec.SlideSeconds;
            HudUi.Nine(_body, "Backing", HudClusterSpec.DimOverlay, HudClusterSpec.DimSlice, P ? Spec.Portrait.Backing : Spec.Backing);

            _mainTab = Tab(_body, L.T("quest.hud.tab_main"), Spec.MainTabX, () => Select(false));
            _sideTab = Tab(_body, L.T("quest.hud.tab_side"), Spec.SideTabX, () => Select(true));

            _title = HudUi.Txt(_body, "Title", "", Spec.TitleSize, UiColor.Of(Palette.Name.Gold), true, TextAnchor.MiddleLeft, P ? Spec.Portrait.Title : Spec.Title);
            _goal = HudUi.Txt(_body, "Goal", "", Spec.GoalSize, UiColor.Of(Palette.Gdx.Green), true, TextAnchor.MiddleLeft, P ? Spec.Portrait.Goal : Spec.Goal);
            _hint = HudUi.Txt(_body, "Hint", Spec.HintIdle, Spec.HintSize, UiColor.Of(HudColorSpec.QuestHint), true, TextAnchor.MiddleLeft, P ? Spec.Portrait.Hint : Spec.Hint);
            Image tap = HudUi.Hit(_body, "Tap", P ? Spec.Portrait.Tap : Spec.Tap);
            // docs/app/hud-windows.md#chạm-bảng-nhiệm-vụ
            HudUi.Click(tap, () =>
            {
                if (!_side) PathFind?.Invoke();
            });

            // docs/app/hud-windows.md#chạm-bảng-nhiệm-vụ
            _arrow = HudUi.Img(root, "Toggle", Spec.Arrow, Spec.ArrowRect);
            HudUi.Down(_arrow, Toggle);
            Image edge = HudUi.Hit(root, "ToggleEdge", Spec.ToggleEdge);
            HudUi.Down(edge, () =>
            {
                _edgeOpen = _open;
                Toggle();
            });
            HudUi.Click(edge, () =>
            {
                if (_edgeOpen && !_side) PathFind?.Invoke();
            });
            _open = HudPrefs.QuestPanelOpen;
            Place(true);
        }

        Image Tab(RectTransform parent, string label, float x, Action tap)
        {
            Image bg = HudUi.Nine(parent, label, Spec.TabActive, Spec.TabSlice, x, Spec.TabY, Spec.TabW, Spec.TabH);
            HudUi.Txt(bg.transform, "Label", label, Spec.TabLabelSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, Spec.TabW, Spec.TabH, Edge.TL, HudFontSpec.Outline);
            HudUi.Click(bg, tap);
            return bg;
        }

        void SetTab(Image tab, bool active)
        {
            string key = active ? Spec.TabActive : Spec.TabInactive;
            tab.sprite = HudUi.Sliced(key, Spec.TabSlice);
        }

        void Select(bool sideQuest)
        {
            _side = sideQuest;
            if (_state != null) Show(_state);
        }

        /// <summary>Bảng đang thu thì mở ra (<c>sqef.a(true)</c> của hướng dẫn tân thủ).</summary>
        internal void Expand()
        {
            if (_open) return;
            _open = true;
            Place(false);
        }

        internal RectTransform Backing => (RectTransform)_body.Find("Backing");

        void Toggle()
        {
            _open = !_open;
            HudPrefs.QuestPanelOpen = _open;
            Place(false);
        }

        void Place(bool instant)
        {
            _slide.open = _home;
            _slide.closed = _home - new Vector2(((P ? Spec.Portrait.CollapseShift : Spec.CollapseShift) + LeftInset()) * HudStageSpec.Scale, 0);
            _slide.Go(_open, instant);
            HudUi.Put(_arrow.rectTransform, Spec.ArrowRect);
            HudUi.FlipX(_arrow.rectTransform, _open);
        }

        static bool P => StageMode.Portrait;

        static float LeftInset() => Screen.height > 0 ? Screen.safeArea.xMin * BattleUi.StageSize().h / Screen.height : 0;

        public void Show(HudState s)
        {
            _state = s;
            SetTab(_mainTab, !_side);
            SetTab(_sideTab, _side);
            string t = _side ? s.SideQuestTitle : s.QuestTitle, g = _side ? s.SideQuestGoal : s.QuestGoal;
            bool has = !string.IsNullOrEmpty(t);
            _title.text = has ? t : L.T("quest.hud.none");
            _goal.text = has && !string.IsNullOrEmpty(g) ? "- " + g : "";
            _hint.gameObject.SetActive(has);
            _hint.text = s.PathFinding ? Spec.HintFinding : Spec.HintIdle;
            _hint.color = s.PathFinding ? UiColor.Of(Palette.Name.Gold) : UiColor.Of(HudColorSpec.QuestHint);
        }
    }
}
