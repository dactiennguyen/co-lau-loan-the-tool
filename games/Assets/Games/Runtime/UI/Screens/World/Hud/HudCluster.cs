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
            public Action Mail, Topup, Menu, Map, Zone, Events, Welfare, BaoDien, BachHo, Auto;
        }

        readonly Text _mapName, _zoneText;
        readonly GameObject _mailDot, _welfareDot, _zoneArrow, _topup;
        readonly RectTransform _mail;
        readonly RectTransform _row, _rowBacking, _toggle;
        readonly HudSlide _slide;
        readonly Vector2 _rowOpen;
        bool _open;
        int _count = -1;
        GameObject[] _icons;
        readonly System.Collections.Generic.List<GameObject> _labels = new System.Collections.Generic.List<GameObject>();

        public GameObject Root { get; }

        public HudCluster(RectTransform parent, Actions a)
        {
            RectTransform root = UiKit.Stretch(UiKit.Node("Cluster", parent));
            Root = root.gameObject;

            Hu.Nine(root, "NameBacking", Spec.DimOverlay, Spec.DimSlice, Spec.NameBacking, Edge.TR);
            _mail = Round(root, "Mail", Spec.Round.Mail, Spec.Round.MailX, a.Mail).rectTransform;
            _topup = Round(root, "Topup", Spec.Round.Topup, Spec.Round.TopupX, a.Topup).gameObject;
            Round(root, "Menu", Spec.Round.Menu, Spec.Round.MenuX, a.Menu);
            Round(root, "Map", Spec.Round.Map, Spec.Round.MapX, a.Map);
            _mailDot = Hu.Img(root, "MailDot", Spec.BadgeDot, Spec.Round.MailDot, Edge.TR).gameObject;

            _mapName = Hu.Txt(root, "MapName", "", Spec.MapNameSize, Color.white, false,
                TextAnchor.MiddleCenter, Spec.MapName, Edge.TR);

            RectTransform zone = Hu.Node(root, "Zone", Spec.Zone.Box, Edge.TR);
            Hu.Nine(zone, "Top", HudQuestSpec.TabActive, HudQuestSpec.TabSlice, Spec.Zone.Top);
            Image bottom = Hu.Nine(zone, "Bottom", HudQuestSpec.TabActive, HudQuestSpec.TabSlice, Spec.Zone.Bottom);
            bottom.rectTransform.localScale = new Vector3(1, -1, 1);
            _zoneText = Hu.Txt(zone, "Text", "", Spec.Zone.TextSize, Color.white, true, TextAnchor.MiddleCenter, Spec.Zone.Text, Edge.TL, HudFontSpec.Outline);
            _zoneArrow = Hu.Img(zone, "Arrow", Spec.Zone.Arrow, Spec.Zone.ArrowRect).gameObject;
            Hu.Click(Hu.Hit(zone, "Tap", Spec.Zone.Tap), a.Zone);

            _row = Hu.Node(root, "QuickRow", 0, 0, HudStageSpec.Width, Spec.Row.Height, Edge.TR);
            _slide = _row.gameObject.AddComponent<HudSlide>();
            _slide.seconds = HudStageSpec.SlideSeconds;
            _rowOpen = _row.anchoredPosition;
            _slide.open = _rowOpen;
            _rowBacking = Hu.Nine(_row, "RowBacking", Spec.DimOverlay, Spec.DimSlice, Spec.Row.Backing(Spec.Row.FullCount)).rectTransform;
            Image arrow = Hu.Img(_row, "Toggle", HudQuestSpec.Arrow, Spec.Row.Toggle(Spec.Row.FullCount));
            _toggle = arrow.rectTransform;
            Hu.Click(arrow, Toggle);
            string[] names = { "Sự kiện", "Phúc lợi", "Bảo điển", "Bạch Hổ", "Tự động" };
            string[] icons = Spec.Row.Icons;
            Action[] taps = { a.Events, a.Welfare, a.BaoDien, a.BachHo, a.Auto };
            _icons = new GameObject[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                float x = Spec.Row.IconX(names.Length, i);
                Image icon = Hu.Img(_row, names[i], icons[i], x, Spec.Row.IconY, Spec.Row.IconSize, Spec.Row.IconSize);
                _icons[i] = icon.gameObject;
                Hu.Click(icon, taps[i]);
                {
                    Text label = Hu.Txt(_row, names[i] + " Label", names[i], Spec.Row.LabelSize, Color.white, true, TextAnchor.MiddleCenter, x - Spec.Row.LabelDx, Spec.Row.LabelY, Spec.Row.LabelW, Spec.Row.LabelH, Edge.TL);
                    Shadow shadow = label.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = HudColorSpec.TextShadow;
                    shadow.effectDistance = new Vector2(Spec.Row.ShadowOffset * HudStageSpec.Scale, -Spec.Row.ShadowOffset * HudStageSpec.Scale);
                    _labels.Add(label.gameObject);
                }
                if (i == Spec.Row.WelfareIndex) _welfareDot = Hu.Img(_row, "WelfareDot", Spec.BadgeDot, x + Spec.Row.WelfareDotDx, Spec.Row.WelfareDotY, Spec.BadgeSize, Spec.BadgeSize).gameObject;
            }
            _open = HudPrefs.QuickGridOpen;
            LayoutRow(Spec.Row.ShortCount);
        }

        void LayoutRow(int n)
        {
            if (n == _count) return;
            _count = n;
            Hu.Put(_rowBacking, Spec.Row.Backing(n));
            Hu.Put(_toggle, Spec.Row.Toggle(n));
            Hu.FlipX(_toggle);
            for (int i = 0; i < _icons.Length; i++)
            {
                float x = Spec.Row.IconX(n, i);
                Hu.Put((RectTransform)_icons[i].transform, x, Spec.Row.IconY, Spec.Row.IconSize, Spec.Row.IconSize);
                Hu.Put((RectTransform)_labels[i].transform, x - Spec.Row.LabelDx, Spec.Row.LabelY, Spec.Row.LabelW, Spec.Row.LabelH);
                if (i == Spec.Row.WelfareIndex) Hu.Put((RectTransform)_welfareDot.transform, x + Spec.Row.WelfareDotDx, Spec.Row.WelfareDotY, Spec.BadgeSize, Spec.BadgeSize);
            }
            _slide.closed = _rowOpen + new Vector2(Spec.Row.Width(n) * HudStageSpec.Scale, 0);
            Place(true);
        }

        Image Round(RectTransform root, string name, string key, float x, Action tap)
        {
            Image img = Hu.Img(root, name, key, x, Spec.Round.Y, Spec.Round.Size, Spec.Round.Size, Edge.TR);
            Hu.Click(img, tap);
            return img;
        }

        public bool Open => _open;

        internal RectTransform QuickRow => _row;

        public void Toggle()
        {
            _open = !_open;
            HudPrefs.QuickGridOpen = _open;
            Place(false);
        }

        void Place(bool instant) => _slide.Go(_open, instant);

        public void SetOpen(bool value, bool instant)
        {
            _open = value;
            Place(instant);
        }

        public void Show(string map, HudState s)
        {
            _mapName.text = HudLogic.Ellipsize(map ?? "", t => HudInfo.Width(_mapName, t), Spec.MapName.width, Spec.MapNameEllipsis);
            int n = s.QuickRowFull ? Spec.Row.FullCount : Spec.Row.ShortCount;
            for (int i = 0; i < _icons.Length; i++)
            {
                bool on = i < n;
                _icons[i].SetActive(on);
                _labels[i].SetActive(on);
            }
            LayoutRow(n);
            _zoneText.text = "Khu " + s.Zone;
            _zoneArrow.SetActive(s.ZoneArrow);
            Hu.Put(_zoneText.rectTransform, s.ZoneArrow ? Spec.Zone.Text : Spec.Zone.TextNoArrow);
            _topup.SetActive(s.TopUpButton);
            Hu.Put(_mail, Edge.TR, HudLogic.MailX(s.TopUpButton), Spec.Round.Y, Spec.Round.Size, Spec.Round.Size);
            Hu.Put((RectTransform)_mailDot.transform, Edge.TR, HudLogic.MailDot(s.TopUpButton));
            _mailDot.SetActive(s.MailDot);
            _welfareDot.SetActive(s.WelfareDot);
        }
    }
}
