using Games.Core.Common;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        /// <summary>Danh sách khu vừa đổi (<see cref="WorldHud.ZonesUpdated"/>): vẽ lại cửa sổ Khu vực đang mở.</summary>
        public void ZonesChanged()
        {
            if (Current == "Zone") Zone(false);
        }

        public void Zone() => Zone(true);

        /// <param name="ask">mở bởi người chơi: xin danh sách khu mới (Online).</param>
        void Zone(bool ask)
        {
            HudState s = _hud.State;
            RectTransform f = Dialog("Zone", L.T("zone.window.title"), HudZoneSpec.Box, HudZoneSpec.Grow);
            UiKit.Txt(f, "Map", _hud.MapName, TextStyle.Body(HudZoneSpec.LabelSize, Ink, TextAnchor.MiddleLeft), HudZoneSpec.Map);
            UiKit.Txt(f, "Current", L.F("zone.window.current", ("zone", s.Zone)), TextStyle.Body(HudZoneSpec.LabelSize, UiColor.Of(Palette.Gdx.Orange), TextAnchor.MiddleRight), HudZoneSpec.Current);
            Panel(f, "Inner", HudZoneSpec.Inner);
            RectTransform list = Scroll(f, "Zones", HudZoneSpec.Inner, out _);
            int rows = (s.ZoneCount + 1) / HudZoneSpec.Columns;
            for (int i = 0; i < s.ZoneCount; i++)
            {
                int zone = i;
                float x = i % HudZoneSpec.Columns == 0 ? HudZoneSpec.CellXEven : HudZoneSpec.CellXOdd, y = HudZoneSpec.CellTop + HudZoneSpec.CellStep * (i / HudZoneSpec.Columns);
                Image cell = Card(list, "Zone " + i, HudCommonSpec.RowCard, x, y, HudZoneSpec.CellW, HudZoneSpec.CellH);
                Image box = UiKit.Img(cell.transform, "Number", HudZoneSpec.NumberBox, HudZoneSpec.Number);
                int popN = i < s.ZonePopulation.Length ? s.ZonePopulation[i] : 0;
                bool full = (i < s.ZoneStatus.Length ? s.ZoneStatus[i] : 0) == HudZoneSpec.FullStatus;
                UiKit.Txt(box.transform, "N", i.ToString(), TextStyle.Heading(HudZoneSpec.NumberSize, full ? Color.red : Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline),
                    HudZoneSpec.Number);
                int pop = i < s.ZonePopulation.Length ? s.ZonePopulation[i] : 0;
                UiKit.Txt(cell.transform, "Population",
                    L.F("zone.cell.population", ("open", full ? HudZoneSpec.FullOpen : ""), ("population", pop), ("capacity", s.ZoneCapacity),
                        ("close", full ? HudZoneSpec.FullClose : "")),
                    TextStyle.Body(HudZoneSpec.LabelSize, Color.black, TextAnchor.MiddleLeft), HudZoneSpec.Population);
                UiKit.Click(cell, () => { Close(); _hud.SelectZone(zone); });
            }
            ContentHeight(list, Mathf.Max(HudZoneSpec.Inner.height, HudZoneSpec.CellTop + HudZoneSpec.CellStep * rows));
            if (ask) _hud.WantZones();
        }
    }
}
