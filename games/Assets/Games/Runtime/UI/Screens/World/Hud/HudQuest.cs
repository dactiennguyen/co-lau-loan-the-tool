using System;
using Games.Core.Arena;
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
        readonly Image[] _tabs = new Image[3];
        readonly Text[] _tabLabels = new Text[3];
        readonly Image _arrow;
        readonly Text _title, _goal, _hint;
        readonly RectTransform _body;
        readonly HudSlide _slide;
        readonly HudQuestArena _arena;
        /// <summary>ArenaStatus và giây (giờ máy) của lần vẽ tab "Đấu" gần nhất: <see cref="Tick"/> chỉ vẽ lại khi một trong hai đổi.</summary>
        ArenaStatus _arenaDrawn;
        long _arenaSecond = long.MinValue;
        Vector2 _home;
        QuestTab _tab;
        bool _open;
        HudState _state;

        bool _edgeOpen;
        /// <summary>Nền mờ của bảng (khung hướng dẫn tân thủ trỏ vào).</summary>
        readonly Image _backing;

        public event Action PathFind;
        /// <summary>Nút Báo danh của tab "Đấu".</summary>
        public event Action ArenaSignup;
        /// <summary>Nút Rời hàng của tab "Đấu".</summary>
        public event Action ArenaLeave;
        public GameObject Root { get; }

        /// <summary>Tab đang chọn (Chính, Phụ, Đấu).</summary>
        internal QuestTab Tab => _tab;

        public HudQuest(RectTransform parent)
        {
            RectTransform root = UiKit.Node(parent, "Quest", Spec.Root);
            Root = root.gameObject;
            _body = UiKit.Node(root, "Body", P ? Spec.Portrait.Body : Spec.Body);
            _home = _body.anchoredPosition;
            _slide = _body.gameObject.AddComponent<HudSlide>();
            _slide.seconds = HudStageSpec.SlideSeconds;
            _backing = UiKit.Nine(_body, "Backing", HudClusterSpec.DimOverlay, HudClusterSpec.DimSlice, P ? Spec.Portrait.Backing : Spec.Backing);

            string[] labels = { L.T("quest.hud.tab_main"), L.T("quest.hud.tab_side"), L.T("quest.hud.tab_arena") };
            for (int i = 0; i < _tabs.Length; i++)
            {
                var tab = (QuestTab)i;
                _tabs[i] = TabButton(_body, labels[i], out _tabLabels[i], () => Select(tab));
            }
            _tabs[(int)QuestTab.Arena].gameObject.SetActive(false);

            _title = UiKit.Txt(_body, "Title", "", TextStyle.Heading(Spec.TitleSize, UiColor.Of(Palette.Name.Gold), TextAnchor.MiddleLeft), P ? Spec.Portrait.Title : Spec.Title);
            _goal = UiKit.Txt(_body, "Goal", "", TextStyle.Heading(Spec.GoalSize, UiColor.Of(Palette.Gdx.Green), TextAnchor.MiddleLeft).Wrapped(), P ? Spec.Portrait.Goal : Spec.Goal);
            _hint = UiKit.Txt(_body, "Hint", Spec.HintIdle, TextStyle.Heading(Spec.HintSize, UiColor.Of(HudColorSpec.QuestHint), TextAnchor.MiddleLeft), P ? Spec.Portrait.Hint : Spec.Hint);
            Image tap = UiKit.Hit(_body, "Tap", P ? Spec.Portrait.Tap : Spec.Tap);
            // docs/app/hud-windows.md#chạm-bảng-nhiệm-vụ
            UiKit.Click(tap, () =>
            {
                if (_tab == QuestTab.Main) PathFind?.Invoke();
            });
            // Thân tab "Đấu" (sqei) nằm trên vùng chạm: nút Báo danh / Rời hàng nhận chạm trước (sqef chỉ gắn vào ô nút).
            _arena = new HudQuestArena(_body, P, () => ArenaSignup?.Invoke(), () => ArenaLeave?.Invoke());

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
                if (_edgeOpen && _tab == QuestTab.Main) PathFind?.Invoke();
            });
            _open = HudPrefs.QuestPanelOpen;
            Place(true);
        }

        static Image TabButton(RectTransform parent, string label, out Text text, Action tap)
        {
            Image bg = UiKit.Nine(parent, label, Spec.TabActive, Spec.TabSlice, 0, Spec.TabY, Spec.TabBar.WideMin, Spec.TabH);
            text = UiKit.Txt(bg.transform, "Label", label, TextStyle.Heading(Spec.TabLabelSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, Spec.TabBar.WideMin, Spec.TabH);
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = text.rectTransform.offsetMax = Vector2.zero;
            UiKit.Click(bg, tap);
            return bg;
        }

        static void SetTab(Image tab, bool active)
        {
            string key = active ? Spec.TabActive : Spec.TabInactive;
            tab.sprite = UiKit.Sliced(key, Spec.TabSlice);
        }

        void Select(QuestTab tab)
        {
            _tab = tab;
            if (_state != null) Show(_state);
        }

        /// <summary>
        /// Hàng tab 1.2.0 (<see cref="HudQuestSpec.TabBar"/>): 2 tab, ở M29 thêm "Đấu trường"; chữ đo bằng phông của nhãn (đơn vị sân khấu).
        /// </summary>
        void LayoutTabs(bool arena)
        {
            int n = arena ? 3 : 2;
            string full = L.T("quest.hud.tab_arena"), shortLabel = L.T("quest.hud.tab_arena_short");
            _tabLabels[(int)QuestTab.Arena].text = full;
            var widths = new float[n];
            for (int i = 0; i < n; i++) widths[i] = Measure(_tabLabels[i]);
            float shortW = arena ? Measure(_tabLabels[(int)QuestTab.Arena], shortLabel) : 0;
            (float[] x, float[] w, bool shortLast) = Spec.TabBar.Layout(widths, shortW, P ? Spec.TabBar.PortraitPanelWidth : Spec.TabBar.PanelWidth);
            if (arena && shortLast) _tabLabels[(int)QuestTab.Arena].text = shortLabel;
            for (int i = 0; i < _tabs.Length; i++)
            {
                bool shown = i < n;
                _tabs[i].gameObject.SetActive(shown);
                if (shown) UiKit.Put(_tabs[i].rectTransform, x[i], Spec.TabY, w[i], Spec.TabH);
            }
        }

        /// <summary>Bề rộng chữ (đơn vị sân khấu) của <paramref name="t"/>, hay của <paramref name="text"/> với phông của nó.</summary>
        internal static float Measure(Text t, string text = null)
        {
            if (text == null) return UiKit.TextWidth(t);
            string old = t.text;
            t.text = text;
            float w = UiKit.TextWidth(t);
            t.text = old;
            return w;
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
            bool arena = s.Arena.InArena;
            if (!arena && _tab == QuestTab.Arena) _tab = QuestTab.Main; // rời M29: về tab Chính
            LayoutTabs(arena);
            for (int i = 0; i < _tabs.Length; i++) SetTab(_tabs[i], (int)_tab == i);
            bool onArena = _tab == QuestTab.Arena;
            _title.gameObject.SetActive(!onArena);
            _goal.gameObject.SetActive(!onArena);
            _arena.Root.SetActive(onArena);
            if (onArena)
            {
                _hint.gameObject.SetActive(false);
                ShowArena(s.Arena);
                return;
            }
            bool side = _tab == QuestTab.Side;
            string t = side ? s.Quest.SideTitle : s.Quest.Title, g = side ? s.Quest.SideGoal : s.Quest.Goal;
            bool has = !string.IsNullOrEmpty(t);
            _title.text = has ? t : L.T("quest.hud.none");
            _goal.text = has && !string.IsNullOrEmpty(g) ? "- " + g : "";
            FitText();
            _hint.gameObject.SetActive(has);
            _hint.text = s.Quest.PathFinding ? Spec.HintFinding : Spec.HintIdle;
            _hint.color = s.Quest.PathFinding ? UiColor.Of(Palette.Name.Gold) : UiColor.Of(HudColorSpec.QuestHint);
        }

        /// <summary>
        /// Giữ chữ trong nền xám: tên dài thu chữ (nhỏ nhất <see cref="HudQuestSpec.TitleMinSize"/>), mục tiêu dài xuống tối đa
        /// <see cref="HudQuestSpec.GoalLines"/> dòng và đẩy dòng gợi ý xuống theo.
        /// </summary>
        void FitText()
        {
            Rect title = P ? Spec.Portrait.Title : Spec.Title, goal = P ? Spec.Portrait.Goal : Spec.Goal, hint = P ? Spec.Portrait.Hint : Spec.Hint;
            int full = Mathf.RoundToInt(Spec.TitleSize * HudStageSpec.Scale);
            _title.fontSize = full;
            float wide = UiKit.TextWidth(_title);
            // Làm tròn xuống theo cỡ điểm thật để chữ đã thu không lố mép.
            if (wide > title.width)
                _title.fontSize = Mathf.Max(Mathf.RoundToInt(Spec.TitleMinSize * HudStageSpec.Scale), Mathf.FloorToInt(full * title.width / wide));
            UiKit.Put(_goal.rectTransform, goal);
            int lines = Mathf.Clamp(Mathf.RoundToInt(UiKit.TextHeight(_goal) / Spec.GoalLine), 1, Spec.GoalLines);
            float extra = Spec.GoalLine * (lines - 1);
            UiKit.Put(_goal.rectTransform, goal.x, goal.y, goal.width, goal.height + extra);
            UiKit.Put(_hint.rectTransform, hint.x, hint.y + extra, hint.width, hint.height);
        }

        /// <summary>
        /// Mỗi khung: tab "Đấu" đang hiện thì vẽ lại đồng hồ ("còn", "Tìm đối thủ...") theo giờ máy như <c>sqei.draw</c>, nhưng chỉ
        /// khi giây đang hiện hay ArenaStatus đổi (gói mới là đối tượng mới).
        /// </summary>
        public void Tick(HudState s)
        {
            if (_tab != QuestTab.Arena || !s.Arena.InArena || !_arena.Root.activeInHierarchy) return;
            long second = Math.DivRem(s.Arena.Clock(), 1000, out long ms) - (ms < 0 ? 1 : 0);
            if (ReferenceEquals(s.Arena.Status, _arenaDrawn) && second == _arenaSecond) return;
            ShowArena(s.Arena, second);
        }

        void ShowArena(ArenaPanelState a, long? second = null)
        {
            _arenaDrawn = a.Status;
            _arenaSecond = second ?? long.MinValue;
            _arena.Show(a);
        }
    }

    /// <summary>Ba tab của bảng nhiệm vụ (<c>sqeb.s</c>: 0 "Chính", 1 "Phụ", 2 "Đấu trường" chỉ ở M29).</summary>
    enum QuestTab
    {
        Main,
        Side,
        Arena,
    }
}
