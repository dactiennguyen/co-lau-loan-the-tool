using System;
using Games.Core.Arena;
using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudQuestSpec;
using ArenaSpec = Games.UI.Specs.HudQuestSpec.Arena;

namespace Games.UI.Screens
{
    /// <summary>
    /// Thân tab "Đấu" của bảng nhiệm vụ (<c>com.g.v.sqei.draw</c> 1.2.0; docs/app/hud-windows.md#tab-đấu): 4 dòng theo ArenaStatus và giờ
    /// máy. Luật chữ, đồng hồ ở <see cref="ArenaTab"/>; chọn bản dài/ngắn theo bề rộng chữ đo bằng phông của remake.
    /// </summary>
    sealed class HudQuestArena
    {
        readonly float _right, _width;
        readonly Text _title, _rightText, _note, _note2, _bracket, _points, _today, _week, _bottom, _buttonLabel;
        readonly Image[] _shields = new Image[ArenaRankedSpec.BracketRanges.Count];
        readonly Image[] _pipsOn = new Image[ArenaRankedSpec.MaxPips], _pipsOff = new Image[ArenaRankedSpec.MaxPips];
        readonly Image _button;
        ArenaTabState _state;
        Signature _drawn;
        bool _hasDrawn;

        public GameObject Root { get; }

        /// <param name="body">thân bảng nhiệm vụ (toạ độ của <see cref="HudQuestSpec.Body"/>).</param>
        public HudQuestArena(RectTransform body, bool portrait, Action signup, Action leave)
        {
            RectTransform root = UiKit.Node(body, "Arena", portrait ? Spec.Portrait.Body : Spec.Body);
            Root = root.gameObject;
            _right = portrait ? ArenaSpec.PortraitRight : ArenaSpec.Right;
            // Bề rộng thân sqei (rộng bảng − mũi tên 26): 234, dọc 214; mép phải chữ = 26 + rộng − 6.
            _width = _right - Spec.Backing.x + 6;

            Color gold = UiColor.Of(Palette.Name.Gold), white = Color.white;
            _title = Line("Title", ArenaSpec.Left, 0, ArenaSpec.TitleSize, gold, TextAnchor.MiddleLeft);
            _rightText = Line("Right", ArenaSpec.Left, 0, ArenaSpec.TextSize, ArenaSpec.Grey, TextAnchor.MiddleRight);
            for (int i = 0; i < _shields.Length; i++)
                _shields[i] = UiKit.Img(root, "Shield " + (i + 1), ArenaSpec.ShieldPrefix + (i + 1), ArenaSpec.Shield);
            _note = Line("Note", ArenaSpec.Left, 1, ArenaSpec.TextSize, ArenaSpec.Grey, TextAnchor.MiddleLeft);
            _note2 = Line("Note 2", ArenaSpec.Left, 2, ArenaSpec.TextSize, Color.white, TextAnchor.MiddleLeft);
            _bracket = Line("Bracket", ArenaSpec.BracketX, 1, ArenaSpec.TextSize, white, TextAnchor.MiddleLeft);
            _points = Line("Points", ArenaSpec.Left, 1, ArenaSpec.TextSize, gold, TextAnchor.MiddleRight);
            _today = Line("Today", ArenaSpec.Left, 2, ArenaSpec.TextSize, white, TextAnchor.MiddleLeft);
            _today.text = L.T("arena.ranked.tab.today_label");
            for (int i = 0; i < ArenaRankedSpec.MaxPips; i++)
            {
                _pipsOn[i] = UiKit.Img(root, "Pip " + i + " On", ArenaSpec.PipOn, 0, ArenaSpec.PipY, ArenaRankedSpec.PipSize, ArenaRankedSpec.PipSize);
                _pipsOff[i] = UiKit.Img(root, "Pip " + i + " Off", ArenaSpec.PipOff, 0, ArenaSpec.PipY, ArenaRankedSpec.PipSize, ArenaRankedSpec.PipSize);
            }
            _week = Line("Week", ArenaSpec.Left, 2, ArenaSpec.TextSize, white, TextAnchor.MiddleRight);
            _bottom = Line("Bottom", ArenaSpec.Left, 3, ArenaSpec.TextSize, ArenaSpec.Grey, TextAnchor.MiddleLeft);

            _button = UiKit.Nine(root, "Button", Spec.TabActive, Spec.TabSlice,
                _right - ArenaSpec.ButtonW, ArenaSpec.ButtonY, ArenaSpec.ButtonW, ArenaSpec.ButtonH);
            _buttonLabel = UiKit.Txt(_button.transform, "Label", "",
                TextStyle.Heading(ArenaSpec.ButtonLabelSize, white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline),
                0, 0, ArenaSpec.ButtonW, ArenaSpec.ButtonH);
            _buttonLabel.raycastTarget = false;
            UiKit.Click(_button, () =>
            {
                if (_state == ArenaTabState.Queued) leave();
                else if (_state == ArenaTabState.Open) signup();
            });
            Root.SetActive(false);
        }

        /// <summary>Chữ dòng <paramref name="row"/> (tâm <see cref="ArenaSpec.Rows"/>), từ <paramref name="x"/> tới mép phải.</summary>
        Text Line(string name, float x, int row, float size, Color color, TextAnchor align)
        {
            Text t = UiKit.Txt(Root.transform, name, "", TextStyle.Heading(size, color, align),
                x, ArenaSpec.Rows[row] - ArenaSpec.LineH / 2, _right - x, ArenaSpec.LineH);
            t.raycastTarget = false;
            return t;
        }

        /// <summary>Trạng thái vừa vẽ (test, mock).</summary>
        internal ArenaTabState State => _state;

        public void Show(ArenaPanelState panel)
        {
            long now = panel.Clock();
            ArenaStatus s = panel.Status;
            _state = ArenaTab.StateOf(s, now);
            var sig = new Signature(s, now);
            if (_hasDrawn && sig.Equals(_drawn)) return;
            _drawn = sig;
            _hasDrawn = true;

            bool loading = _state == ArenaTabState.Loading, under = _state == ArenaTabState.UnderLevel;
            bool full = !loading && !under;
            if (loading)
            {
                // Chưa có ArenaStatus: "Đấu Trường" GOLD, dòng 1 "Đang tải..." xám (32, 78).
                _title.text = L.T("arena.ranked.tab.loading_title");
                _note.text = L.T("common.text.loading");
                _note.color = ArenaSpec.Grey;
            }
            else
            {
                bool open = ArenaTab.IsOpen(s, now);
                _rightText.text = ArenaTab.RightText(s, now);
                _rightText.color = open ? ArenaSpec.Green : ArenaSpec.Grey;
                string longTitle = ArenaTab.Title(s, now, true);
                _title.text = ArenaTab.TitleFits(HudQuest.Measure(_title, longTitle), HudQuest.Measure(_rightText), _width) ? longTitle : ArenaTab.Title(s, now, false);
                _bottom.text = ArenaTab.BottomText(s, now);
                _bottom.color = _state == ArenaTabState.Queued ? ArenaSpec.Green : ArenaSpec.Grey;
            }
            if (under)
            {
                (string first, string rest) = ArenaTab.Wrap(L.F("arena.ranked.tab.under_level", ("level", ArenaRankedSpec.Level)),
                    t => HudQuest.Measure(_note, t), _right - ArenaSpec.Left);
                _note.text = first;
                _note.color = Color.white;
                _note2.text = rest;
            }
            _rightText.gameObject.SetActive(!loading);
            _bottom.gameObject.SetActive(!loading);
            _note.gameObject.SetActive(loading || under);
            _note2.gameObject.SetActive(under && _note2.text.Length > 0);
            _bracket.gameObject.SetActive(full);
            _points.gameObject.SetActive(full);
            _today.gameObject.SetActive(full);
            _week.gameObject.SetActive(full);
            int shield = full ? ArenaTab.ShieldIndex(s.Bracket) : -1;
            for (int i = 0; i < _shields.Length; i++) _shields[i].gameObject.SetActive(i == shield);
            int on = full ? ArenaTab.PipsOn(s) : 0, pips = full ? ArenaTab.Pips(s) : 0;
            float todayW = full ? HudQuest.Measure(_today) : 0;
            for (int i = 0; i < ArenaRankedSpec.MaxPips; i++)
            {
                float x = ArenaSpec.Left + todayW + ArenaRankedSpec.PipGap + i * ArenaRankedSpec.PipStep;
                UiKit.At(_pipsOn[i].rectTransform, x, ArenaSpec.PipY);
                UiKit.At(_pipsOff[i].rectTransform, x, ArenaSpec.PipY);
                _pipsOn[i].gameObject.SetActive(full && i < on);
                _pipsOff[i].gameObject.SetActive(full && i >= on && i < pips);
            }
            if (full)
            {
                _points.text = ArenaTab.PointsText(s.Points);
                string longBracket = ArenaTab.BracketText(s, true);
                _bracket.text = ArenaTab.BracketFits(HudQuest.Measure(_bracket, longBracket), HudQuest.Measure(_points), _width)
                    ? longBracket : ArenaTab.BracketText(s, false);
                string longWeek = ArenaTab.WeekText(s, true);
                _week.text = ArenaTab.WeekFits(todayW, HudQuest.Measure(_week, longWeek), _width, pips) ? longWeek : ArenaTab.WeekText(s, false);
                _week.color = ArenaTab.WeekDone(s) ? ArenaSpec.Green : Color.white;
            }

            bool button = ArenaTab.HasButton(_state);
            _button.gameObject.SetActive(button);
            if (button)
            {
                bool queued = _state == ArenaTabState.Queued;
                _button.sprite = UiKit.Sliced(queued ? Spec.TabInactive : Spec.TabActive, Spec.TabSlice);
                _buttonLabel.text = L.T(queued ? "arena.ranked.tab.leave" : "arena.ranked.tab.signup");
            }
        }

        /// <summary>
        /// Những gì chữ của tab phụ thuộc: chỉ vẽ lại khi trạng thái hay số giây hiện đổi. So từng số, không tạo chuỗi mỗi khung.
        /// </summary>
        internal readonly struct Signature : System.IEquatable<Signature>
        {
            readonly bool _loaded, _inQueue, _open;
            readonly ArenaBracket _bracket;
            readonly int _today, _daily, _week, _weekly;
            readonly uint _points, _rank;
            readonly long _openMs, _closeMs, _left, _queued, _day;

            public Signature(ArenaStatus s, long now)
            {
                _loaded = s != null;
                _open = s != null && ArenaTab.IsOpen(s, now);
                _inQueue = s != null && s.InQueue;
                _bracket = s?.Bracket ?? ArenaBracket.None;
                _today = s?.Today ?? 0;
                _daily = s?.DailyNeeded ?? 0;
                _week = s?.Week ?? 0;
                _weekly = s?.WeeklyNeeded ?? 0;
                _points = s?.Points ?? 0;
                _rank = s?.Rank ?? 0;
                _openMs = s?.OpenMs ?? 0;
                _closeMs = s?.CloseMs ?? 0;
                _left = _open ? ArenaTab.LeftSeconds(s, now) : 0;
                _queued = _inQueue ? ArenaTab.QueuedSeconds(s, now) : 0;
                _day = _loaded && !_open ? (now + ArenaRankedSpec.ClockOffsetMs) / ArenaRankedSpec.DayMs : 0;
            }

            public bool Equals(Signature o) =>
                _loaded == o._loaded && _inQueue == o._inQueue && _open == o._open && _bracket == o._bracket && _today == o._today
                && _daily == o._daily && _week == o._week && _weekly == o._weekly && _points == o._points && _rank == o._rank
                && _openMs == o._openMs && _closeMs == o._closeMs && _left == o._left && _queued == o._queued && _day == o._day;

            public override bool Equals(object obj) => obj is Signature o && Equals(o);

            public override int GetHashCode() => (int)(_left ^ _queued ^ _points ^ (uint)_today);
        }
    }
}
