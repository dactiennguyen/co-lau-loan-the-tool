using System;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using Spec = Games.UI.Specs.HudClusterSpec;

namespace Games.UI.Screens
{
    sealed class HudCluster
    {
        public sealed class Actions
        {
            public Action mail, topup, menu, map, zone, events, welfare, baoDien, bachHo, auto;
        }

        readonly Text mapName, zoneText;
        readonly GameObject mailDot, welfareDot;
        readonly RectTransform row;
        readonly HudSlide slide;
        bool open;
        Vector2 rowHome;

        public HudCluster(RectTransform parent, Actions a)
        {
            RectTransform root = UiKit.Stretch(UiKit.Node("Cluster", parent));

            Hu.Img(root, "NameBacking", Spec.DimOverlay, Spec.NameBacking, Edge.TR);
            Round(root, "Mail", Spec.Round.Mail, Spec.Round.MailX, a.mail);
            Round(root, "Topup", Spec.Round.Topup, Spec.Round.TopupX, a.topup);
            Round(root, "Menu", Spec.Round.Menu, Spec.Round.MenuX, a.menu);
            Round(root, "Map", Spec.Round.Map, Spec.Round.MapX, a.map);
            mailDot = Hu.Img(root, "MailDot", Spec.BadgeDot, Spec.Round.MailDot, Edge.TR).gameObject;

            mapName = Hu.Txt(root, "MapName", "", Spec.MapNameSize, Color.white, false,
                TextAnchor.MiddleCenter, Spec.MapName, Edge.TR);

            RectTransform zone = Hu.Node(root, "Zone", Spec.Zone.Box, Edge.TR);
            Hu.Nine(zone, "Top", HudQuestSpec.TabActive, HudQuestSpec.TabSlice, Spec.Zone.Top);
            Image bottom = Hu.Nine(zone, "Bottom", HudQuestSpec.TabActive, HudQuestSpec.TabSlice, Spec.Zone.Bottom);
            bottom.rectTransform.localScale = new Vector3(1, -1, 1);
            zoneText = Hu.Txt(zone, "Text", "", Spec.Zone.TextSize, Color.white, true, TextAnchor.MiddleCenter, Spec.Zone.Text, Edge.TL, HudFontSpec.Outline);
            Hu.Img(zone, "Arrow", Spec.Zone.Arrow, Spec.Zone.ArrowRect);
            Hu.Click(Hu.Hit(zone, "Tap", Spec.Zone.Tap), a.zone);

            row = Hu.Node(root, "QuickRow", 0, 0, HudStageSpec.Width, Spec.Row.Height, Edge.TR);
            rowHome = row.anchoredPosition;
            slide = row.gameObject.AddComponent<HudSlide>();
            slide.seconds = HudStageSpec.SlideSeconds;
            Hu.Img(row, "RowBacking", Spec.DimOverlay, Spec.Row.Backing);
            Image arrow = Hu.Img(row, "Toggle", HudQuestSpec.Arrow, Spec.Row.ToggleRect);
            Hu.FlipX(arrow.rectTransform);
            Hu.Click(arrow, Toggle);
            string[] names = { "Sự kiện", "Phúc lợi", "Bảo điển", "Bạch Hổ", "Tự động" };
            string[] icons = Spec.Row.Icons;
            Action[] taps = { a.events, a.welfare, a.baoDien, a.bachHo, a.auto };
            for (int i = 0; i < names.Length; i++)
            {
                float x = Spec.Row.RightIconX - (names.Length - 1 - i) * Spec.Row.IconStep;
                Image icon = Hu.Img(row, names[i], icons[i], x, Spec.Row.IconY, Spec.Row.IconSize, Spec.Row.IconSize);
                Hu.Click(icon, taps[i]);
                {
                    Text label = Hu.Txt(row, names[i] + " Label", names[i], Spec.Row.LabelSize, Color.white, true, TextAnchor.MiddleCenter, x - Spec.Row.LabelDx, Spec.Row.LabelY, Spec.Row.LabelW, Spec.Row.LabelH, Edge.TL);
                    var shadow = label.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = HudColorSpec.TextShadow;
                    shadow.effectDistance = new Vector2(Spec.Row.ShadowOffset * HudStageSpec.Scale, -Spec.Row.ShadowOffset * HudStageSpec.Scale);
                }
                if (i == Spec.Row.WelfareIndex) welfareDot = Hu.Img(row, "WelfareDot", Spec.BadgeDot, x + Spec.Row.WelfareDotDx, Spec.Row.WelfareDotY, Spec.Row.WelfareDotSize, Spec.Row.WelfareDotSize).gameObject;
            }
            open = HudPrefs.QuickGridOpen;
            Place(true);
        }

        void Round(RectTransform root, string name, string key, float x, Action tap)
        {
            Image img = Hu.Img(root, name, key, x, Spec.Round.Y, Spec.Round.Size, Spec.Round.Size, Edge.TR);
            Hu.Click(img, tap);
        }

        public bool Open => open;

        public void Toggle()
        {
            open = !open;
            HudPrefs.QuickGridOpen = open;
            Place(false);
        }

        void Place(bool instant) => slide.Go(rowHome + new Vector2(open ? 0 : Spec.Row.CollapseShift * HudStageSpec.Scale, 0), instant);

        public void SetOpen(bool value, bool instant)
        {
            open = value;
            Place(instant);
        }

        public void Show(string map, HudState s)
        {
            mapName.text = map ?? "";
            zoneText.text = "Khu " + s.zone;
            mailDot.SetActive(s.mailDot);
            welfareDot.SetActive(s.welfareDot);
        }
    }
}
