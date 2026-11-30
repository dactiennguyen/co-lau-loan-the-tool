using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void WorldMap()
        {
            RectTransform root = Begin("WorldMap", false);
            Image bg = UiKit.Image("Sand", root, UiColor.Of(HudColorSpec.WorldSand));
            UiKit.Stretch(bg.rectTransform);
            bg.raycastTarget = true;
            RectTransform map = Hu.Node(root, "Map", 0, 0, HudStageSpec.Width, HudStageSpec.Height, Edge.C);
            Hu.Put(map, Edge.C, 0, 0, HudStageSpec.Width, HudStageSpec.Height);
            (string name, float x, float y, float lx, float ly, int level)[] towns = HudWorldMapSpec.Towns;
            int level = _hud.Character != null ? _hud.Character.level : 0;
            var names = new Text[towns.Length];
            Image hand = null;
            void Select(int k)
            {
                for (int j = 0; j < names.Length; j++) names[j].color = j == k ? Color.red : Color.white;
                Hu.Put(hand.rectTransform, towns[k].x - HudWorldMapSpec.HandDx, towns[k].y - HudWorldMapSpec.HandDy, HudWorldMapSpec.HandW,
                    HudWorldMapSpec.HandH);
            }
            for (int i = 0; i < towns.Length; i++)
            {
                (string name, float x, float y, float lx, float ly, int level) t = towns[i];
                int k = i;
                names[i] = Hu.Txt(map, t.name, t.name, HudWorldMapSpec.NameSize, Color.white, true, TextAnchor.MiddleCenter,
                    t.x - HudWorldMapSpec.NameW / 2, t.y - HudWorldMapSpec.NameH / 2, HudWorldMapSpec.NameW, HudWorldMapSpec.NameH, Edge.TL,
                    HudWorldMapSpec.NameOutline, Color.black);
                if (Hu.Art != null && Hu.Art.title != null) names[i].font = Hu.Art.title;
                Hu.Click(names[i], () => Select(k));
                if (t.level >= 0)
                    Hu.Txt(map, t.name + " Lv", $"(Lv.{t.level})", HudWorldMapSpec.LevelSize, level < t.level ? UiColor.Of(HudColorSpec.TownLocked) : Color.black, false,
                        TextAnchor.MiddleCenter, t.lx - HudWorldMapSpec.LevelW / 2, t.ly - HudWorldMapSpec.LevelH / 2, HudWorldMapSpec.LevelW,
                        HudWorldMapSpec.LevelH);
            }
            hand = Hu.Img(map, "Hand", HudWorldMapSpec.Hand, HudWorldMapSpec.HandRect);
            Select(HudWorldMapSpec.DefaultTown);
            Btn(root, "Vào thành", true, HudWorldMapSpec.Enter, Close).transform.SetAsLastSibling();
            Hu.Put((RectTransform)root.Find("Vào thành"), Edge.B, HudWorldMapSpec.Enter);
            Image close = Hu.Img(root, "Close", HudFrameSpec.Dialog.Close, HudWorldMapSpec.CloseRect, Edge.TR);
            Hu.Click(close, Close);
        }
    }
}
