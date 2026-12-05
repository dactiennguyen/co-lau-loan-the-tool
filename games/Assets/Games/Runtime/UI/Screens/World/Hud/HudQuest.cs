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
        /// <summary>Nền mờ của bảng (khung hướng dẫn tân thủ trỏ vào).</summary>
        readonly Image _backing;

        public event Action PathFind;
        public GameObject Root { get; }

        public HudQuest(RectTransform parent)
        {
            RectTransform root = UiKit.Node(parent, "Quest", Spec.Root);
            Root = root.gameObject;
            _body = UiKit.Node(root, "Body", P ? Spec.Portrait.Body : Spec.Body);
            _home = _body.anchoredPosition;
            _slide = _body.gameObject.AddComponent<HudSlide>();
            _slide.seconds = HudStageSpec.SlideSeconds;
            _backing = UiKit.Nine(_body, "Backing", HudClusterSpec.DimOverlay, HudClusterSpec.DimSlice, P ? Spec.Portrait.Backing : Spec.Backing);

            _mainTab = Tab(_body, L.T("quest.hud.tab_main"), Spec.MainTabX, () => Select(false));
            _sideTab = Tab(_body, L.T("quest.hud.tab_side"), Spec.SideTabX, () => Select(true));

            _title = UiKit.Txt(_body, "Title", "", TextStyle.Heading(Spec.TitleSize, UiColor.Of(Palette.Name.Gold), TextAnchor.MiddleLeft), P ? Spec.Portrait.Title : Spec.Title);
            _goal = UiKit.Txt(_body, "Goal", "", TextStyle.Heading(Spec.GoalSize, UiColor.Of(Palette.Gdx.Green), TextAnchor.MiddleLeft), P ? Spec.Portrait.Goal : Spec.Goal);
            _hint = UiKit.Txt(_body, "Hint", Spec.HintIdle, TextStyle.Heading(Spec.HintSize, UiColor.Of(HudColorSpec.QuestHint), TextAnchor.MiddleLeft), P ? Spec.Portrait.Hint : Spec.Hint);
            Image tap = UiKit.Hit(_body, "Tap", P ? Spec.Portrait.Tap : Spec.Tap);
            // docs/app/hud-windows.md#chạm-bảng-nhiệm-vụ
            UiKit.Click(tap, () =>
            {
                if (!_side) PathFind?.Invoke();
            });

            // docs/app/hud-windows.md#chạm-bảng-nhiệm-vụ
            _arrow = UiKit.Img(root, "Toggle", Spec.Arrow, Spec.ArrowRect);
            UiKit.Down(_arrow, Toggle);
            Image edge = UiKit.Hit(root, "ToggleEdge", Spec.ToggleEdge);
            UiKit.Down(edge, () =>
            {
                _edgeOpen = _open;
                Toggle();
            });
            UiKit.Click(edge, () =>
            {
                if (_edgeOpen && !_side) PathFind?.Invoke();
            });
            _open = HudPrefs.QuestPanelOpen;
            Place(true);
        }

        Image Tab(RectTransform parent, string label, float x, Action tap)
        {
            Image bg = UiKit.Nine(parent, label, Spec.TabActive, Spec.TabSlice, x, Spec.TabY, Spec.TabW, Spec.TabH);
            UiKit.Txt(bg.transform, "Label", label, TextStyle.Heading(Spec.TabLabelSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, Spec.TabW, Spec.TabH);
            UiKit.Click(bg, tap);
            return bg;
        }

        void SetTab(Image tab, bool active)
        {
            string key = active ? Spec.TabActive : Spec.TabInactive;
            tab.sprite = UiKit.Sliced(key, Spec.TabSlice);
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

        internal RectTransform Backing => _backing.rectTransform;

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
            UiKit.Put(_arrow.rectTransform, Spec.ArrowRect);
            UiKit.FlipX(_arrow.rectTransform, _open);
        }

        static bool P => StageMode.Portrait;

        static float LeftInset() => Screen.height > 0 ? Screen.safeArea.xMin * StageSize.Current().h / StageSize.AreaPixels() : 0;

        public void Show(HudState s)
        {
            _state = s;
            SetTab(_mainTab, !_side);
            SetTab(_sideTab, _side);
            string t = _side ? s.Quest.SideTitle : s.Quest.Title, g = _side ? s.Quest.SideGoal : s.Quest.Goal;
            bool has = !string.IsNullOrEmpty(t);
            _title.text = has ? t : L.T("quest.hud.none");
            _goal.text = has && !string.IsNullOrEmpty(g) ? "- " + g : "";
            _hint.gameObject.SetActive(has);
            _hint.text = s.Quest.PathFinding ? Spec.HintFinding : Spec.HintIdle;
            _hint.color = s.Quest.PathFinding ? UiColor.Of(Palette.Name.Gold) : UiColor.Of(HudColorSpec.QuestHint);
        }
    }
}
