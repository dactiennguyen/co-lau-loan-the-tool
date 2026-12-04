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
    sealed partial class HudWindows
    {
        public void AddPoint(int stat)
        {
            if (_current == null || stat < 0 || stat >= AttributeSpec.Names.Count) return;
            _addPointStat = stat;
            HudState s = _hud.State;
            CharacterRecord c = _hud.Character;
            int element = c != null ? c.element : AttributeSpec.None;
            (_, RectTransform f, RectTransform b, float w) = DetailShell("AddPoint", PointSpec.PaneH);
            float textW = w - InfoSpec.FrameW - InfoSpec.Inset;
            const float left = InfoSpec.Left, lineH = PointSpec.LineH, step = PointSpec.LineH + PointSpec.LineGap;
            int value = stat < s.Attributes.Length ? s.Attributes[stat] : 0;
            UiKit.Txt(b, "Points", AttributeSpec.PointsLine + s.Potential, TextStyle.Body(InfoSpec.LineSize, Ink, TextAnchor.MiddleLeft), left, left, textW, lineH);
            UiKit.Txt(b, "Stat", AttributeSpec.StatLine + AttributeSpec.Names[stat], TextStyle.Body(InfoSpec.LineSize, AttributeRules.IsMain(element, stat) ? GdxRed : TextInk, TextAnchor.MiddleLeft), left, left + step, textW, lineH);
            UiKit.Txt(b, "Now", AttributeSpec.NowLine + value, TextStyle.Body(InfoSpec.LineSize, TextInk, TextAnchor.MiddleLeft), left, left + step * 2, textW, lineH);
            UiKit.Txt(b, "Desc", AttributeRules.Description(element, stat), TextStyle.Body(InfoSpec.LineSize, StatInk, TextAnchor.UpperLeft).Wrapped(), left,
                left + step * PointSpec.DescLine, textW, PointSpec.PaneH - left - step * PointSpec.DescLine);

            void Added(string msg)
            {
                Self(1);
                AddPoint(stat);
                HudToast(msg);
            }

            void One()
            {
                if (!AttributeRules.CanAdd(s.Potential)) { HudToast(AttributeSpec.NoPoints); return; }
                Added(_hud.WorldSource?.AddPoints(s, stat, AttributeSpec.AddOneAmount));
            }

            void Many()
            {
                if (!AttributeRules.CanAdd(s.Potential)) { HudToast(AttributeSpec.NoPoints); return; }
                ChatDialog.Open(_current.transform, text =>
                {
                    AttributeError error = AttributeRules.ManyError(text, s.Potential, out int amount);
                    if (error != AttributeError.None) HudToast(AttributeErrorText.Of(error));
                    else Added(_hud.WorldSource?.AddPoints(s, stat, amount));
                }, AttributeSpec.AddManyAsk + AttributeSpec.Names[stat], true);
            }

            ButtonRow(f, w, InfoSpec.IY + PointSpec.PaneH + InfoSpec.ButtonsTop,
                new List<(string label, Action act)> { (AttributeSpec.AddOne, One), (AttributeSpec.AddMany, Many) });
        }
    }
}
