using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void Zone()
        {
            HudState s = hud.State;
            RectTransform f = Dialog("Zone", "Khu vực", HudZoneSpec.Box, HudZoneSpec.Grow);
            Label(f, "Map", hud.MapName, HudZoneSpec.LabelSize, Ink, false, TextAnchor.MiddleLeft, HudZoneSpec.Map);
            Label(f, "Current", "Khu vực: " + s.zone, HudZoneSpec.LabelSize, UiColor.Of(Palette.Gdx.Orange), false, TextAnchor.MiddleRight, HudZoneSpec.Current);
            Panel(f, "Inner", HudZoneSpec.Inner);
            RectTransform list = Scroll(f, "Zones", HudZoneSpec.Inner, out _);
            int rows = (s.zoneCount + 1) / HudZoneSpec.Columns;
            for (int i = 0; i < s.zoneCount; i++)
            {
                int zone = i;
                float x = i % HudZoneSpec.Columns == 0 ? HudZoneSpec.CellXEven : HudZoneSpec.CellXOdd, y = HudZoneSpec.CellTop + HudZoneSpec.CellStep * (i / HudZoneSpec.Columns);
                Image cell = Card(list, "Zone " + i, HudCommonSpec.RowCard, x, y, HudZoneSpec.CellW, HudZoneSpec.CellH);
                Image box = Hu.Img(cell.transform, "Number", HudZoneSpec.NumberBox, HudZoneSpec.Number);
                int popN = i < s.zonePopulation.Length ? s.zonePopulation[i] : 0;
                bool full = (i < s.zoneStatus.Length ? s.zoneStatus[i] : 0) == HudZoneSpec.FullStatus;
                Hu.Txt(box.transform, "N", i.ToString(), HudZoneSpec.NumberSize, full ? Color.red : Color.white, true, TextAnchor.MiddleCenter,
                    HudZoneSpec.Number, Edge.TL, HudFontSpec.Outline, Color.black);
                int pop = i < s.zonePopulation.Length ? s.zonePopulation[i] : 0;
                Label(cell.transform, "Population",
                    full ? $"Dân số: {HudZoneSpec.FullOpen}{pop}/{s.zoneCapacity}{HudZoneSpec.FullClose}" : $"Dân số: {pop}/{s.zoneCapacity}",
                    HudZoneSpec.LabelSize, Color.black, false, TextAnchor.MiddleLeft, HudZoneSpec.Population);
                Hu.Click(cell, () => { Close(); hud.SelectZone(zone); });
            }
            ContentHeight(list, Mathf.Max(HudZoneSpec.Inner.height, HudZoneSpec.CellTop + HudZoneSpec.CellStep * rows));
        }
    }
}
