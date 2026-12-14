using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using InfoSpec = Games.UI.Specs.HudItemInfoSpec;
using PointSpec = Games.UI.Specs.HudItemInfoSpec.AddPoint;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Bảng "Cộng điểm tiềm năng" (ô <c>AddPoint</c> nằm trong gốc của Bản thân, dựng bằng <see cref="HudWindows.DetailShell"/>).
    /// Giữ chỉ số đang hiện; Bản thân đọc qua host (<c>Host.AddPointStat</c>) để mở lại bảng sau khi dựng lại vì dữ liệu server đổi.
    /// </summary>
    sealed class AddPointWindow : HudWindowBase
    {
        const string Name = "AddPoint";

        /// <summary>Chỉ số của bảng mở gần nhất; chỉ có nghĩa khi bảng còn trong cửa sổ (<see cref="IsOpen"/>).</summary>
        int _stat = -1;

        public AddPointWindow(HudWindows host) : base(host) { }

        /// <summary>Bảng đang mở trong cửa sổ Bản thân.</summary>
        internal bool IsOpen => Current == "Self" && Host.PopupOpen(Name);

        /// <summary>Nút "Cộng +1" của bảng đang mở, null khi đóng.</summary>
        internal RectTransform AddOne => IsOpen && _addOne != null ? _addOne.rectTransform : null;

        /// <summary>Nút đóng của bảng đang mở, null khi đóng.</summary>
        internal RectTransform CloseButton => IsOpen && _close != null ? _close.rectTransform : null;

        Image _addOne, _close;
        Text _points, _statName, _now, _desc;

        /// <summary>Chỉ số của bảng đang mở, −1 khi đóng.</summary>
        internal int Stat => IsOpen ? _stat : -1;

        static string PointsText(HudState s) => AttributeSpec.PointsLine + s.Character.Potential;

        static string NowText(HudState s, int stat) => AttributeSpec.NowLine + (stat < s.Character.Attributes.Length ? s.Character.Attributes[stat] : 0);

        static Color StatNameInk(int element, int stat) => AttributeRules.IsMain(element, stat) ? GdxRed : TextInk;

        /// <summary>Bảng đang mở: chữ theo <see cref="HudState"/> mới (Bản thân cập nhật tại chỗ), giữ bảng và nút.</summary>
        protected internal override void Bind()
        {
            if (!IsOpen || _points == null) return;
            HudState s = Hud.State;
            int element = Hud.Character != null ? Hud.Character.element : AttributeSpec.None;
            _points.text = PointsText(s);
            _statName.color = StatNameInk(element, _stat);
            _now.text = NowText(s, _stat);
            _desc.text = AttributeRules.Description(element, _stat);
        }

        public void Open(int stat)
        {
            if (CurrentRoot == null || stat < 0 || stat >= AttributeSpec.Names.Count) return;
            _stat = stat;
            HudState s = Hud.State;
            CharacterRecord c = Hud.Character;
            int element = c != null ? c.element : AttributeSpec.None;
            (_, RectTransform f, RectTransform b, float w) = Host.DetailShell(Name, PointSpec.PaneH, out _close);
            float textW = w - InfoSpec.FrameW - InfoSpec.Inset;
            const float left = InfoSpec.Left, lineH = PointSpec.LineH, step = PointSpec.LineH + PointSpec.LineGap;
            _points = UiKit.Txt(b, "Points", PointsText(s), TextStyle.Body(InfoSpec.LineSize, Ink, TextAnchor.MiddleLeft), left, left, textW, lineH);
            _statName = UiKit.Txt(b, "Stat", AttributeSpec.StatLine + AttributeSpec.Names[stat], TextStyle.Body(InfoSpec.LineSize, StatNameInk(element, stat), TextAnchor.MiddleLeft), left, left + step, textW, lineH);
            _now = UiKit.Txt(b, "Now", NowText(s, stat), TextStyle.Body(InfoSpec.LineSize, TextInk, TextAnchor.MiddleLeft), left, left + step * 2, textW, lineH);
            _desc = UiKit.Txt(b, "Desc", AttributeRules.Description(element, stat), TextStyle.Body(InfoSpec.LineSize, StatInk, TextAnchor.UpperLeft).Wrapped(), left,
                left + step * PointSpec.DescLine, textW, PointSpec.PaneH - left - step * PointSpec.DescLine);

            void Added(string msg)
            {
                Host.Self(1);
                Open(stat);
                HudToast(msg);
            }

            void One()
            {
                if (!AttributeRules.CanAdd(s.Character.Potential)) { HudToast(AttributeSpec.NoPoints); return; }
                Added(Hud.WorldSource?.AddPoints(s, stat, AttributeSpec.AddOneAmount));
            }

            void Many()
            {
                if (!AttributeRules.CanAdd(s.Character.Potential)) { HudToast(AttributeSpec.NoPoints); return; }
                ChatDialog.Open(CurrentRoot, text =>
                {
                    AttributeError error = AttributeRules.ManyError(text, s.Character.Potential, out int amount);
                    if (error != AttributeError.None) HudToast(AttributeErrorText.Of(error));
                    else Added(Hud.WorldSource?.AddPoints(s, stat, amount));
                }, AttributeSpec.AddManyAsk + AttributeSpec.Names[stat], true, AttributeSpec.AddAll,
                    () => s.Character.Potential.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }

            _addOne = ButtonRow(f, w, InfoSpec.IY + PointSpec.PaneH + InfoSpec.ButtonsTop,
                new List<(string label, Action act)> { (AttributeSpec.AddOne, One), (AttributeSpec.AddMany, Many) })[0];
        }
    }
}
