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
        // docs/remake/portrait-mode.md#cụm-trên-phải: bố cục dọc của com.g.t.sqfq.a(w, h, true)
        readonly bool _p = StageMode.Portrait;
        bool _open;
        int _count = -1;
        GameObject[] _icons;
        readonly System.Collections.Generic.List<GameObject> _labels = new System.Collections.Generic.List<GameObject>();

        public GameObject Root { get; }

        public HudCluster(RectTransform parent, Actions a)
        {
            RectTransform root = UiKit.Stretch(UiKit.Node("Cluster", parent));
            Root = root.gameObject;

            Image nameBacking = Hu.Nine(root, "NameBacking", Spec.DimOverlay, Spec.DimSlice, Spec.NameBacking, Edge.TR);
            _mail = Round(root, "Mail", Spec.Round.Mail, Spec.Round.MailX, a.Mail).rectTransform;
            Image topup = Round(root, "Topup", Spec.Round.Topup, Spec.Round.TopupX, a.Topup);
            _topup = topup.gameObject;
            Image menu = Round(root, "Menu", Spec.Round.Menu, Spec.Round.MenuX, a.Menu);
            Image map = Round(root, "Map", Spec.Round.Map, Spec.Round.MapX, a.Map);
            _mailDot = Hu.Img(root, "MailDot", Spec.BadgeDot, Spec.Round.MailDot, Edge.TR).gameObject;

            _mapName = Hu.Txt(root, "MapName", "", _p ? Spec.Portrait.MapNameSize : Spec.MapNameSize, Color.white, false,
                TextAnchor.MiddleCenter, Spec.MapName, Edge.TR);
            Image mapTap = Hu.Hit(root, "MapTap", Spec.MapTap, Edge.TR);
            Hu.Down(mapTap, a.Map);

            RectTransform zone = Hu.Node(root, "Zone", Spec.Zone.Box, Edge.TR);
            Image top = Hu.Nine(zone, "Top", HudQuestSpec.TabActive, HudQuestSpec.TabSlice, Spec.Zone.Top);
            Image bottom = Hu.Nine(zone, "Bottom", HudQuestSpec.TabActive, HudQuestSpec.TabSlice, Spec.Zone.Bottom);
            bottom.rectTransform.localScale = new Vector3(1, -1, 1);
            _zoneText = Hu.Txt(zone, "Text", "", Spec.Zone.TextSize, Color.white, true, TextAnchor.MiddleCenter, Spec.Zone.Text, Edge.TL, HudFontSpec.Outline);
            _zoneArrow = Hu.Img(zone, "Arrow", Spec.Zone.Arrow, Spec.Zone.ArrowRect).gameObject;
            Image tap = Hu.Hit(zone, "Tap", Spec.Zone.Tap);
            Hu.Down(tap, a.Zone);

            _row = Hu.Node(root, "QuickRow", 0, 0, HudStageSpec.Width, Spec.Row.Height, Edge.TR);
            if (_p)
            {
                Hu.PutPortrait(nameBacking.rectTransform, Edge.TR, Spec.Portrait.NameBacking);
                Hu.PutPortrait(_mail, Edge.TR, Spec.Portrait.Mail);
                Hu.PutPortrait(topup.rectTransform, Edge.TR, Spec.Portrait.Topup);
                Hu.PutPortrait(menu.rectTransform, Edge.TR, Spec.Portrait.Menu);
                Hu.PutPortrait(map.rectTransform, Edge.TR, Spec.Portrait.Map);
                Hu.PutPortrait((RectTransform)_mailDot.transform, Edge.TR, Spec.Portrait.MailDot);
                Hu.PutPortrait(_mapName.rectTransform, Edge.TR, Spec.Portrait.MapName);
                Hu.PutPortrait(mapTap.rectTransform, Edge.TR, Spec.Portrait.MapTap);
                Hu.PutPortrait(zone, Edge.TR, Spec.Portrait.Zone.Box);
                Hu.Put(top.rectTransform, Spec.Portrait.Zone.Top);
                Hu.Put(bottom.rectTransform, Spec.Portrait.Zone.Bottom);
                Hu.Put(_zoneText.rectTransform, Spec.Portrait.Zone.Text);
                Hu.Put((RectTransform)_zoneArrow.transform, Spec.Portrait.Zone.ArrowRect);
                Hu.Put(tap.rectTransform, Spec.Portrait.Zone.Tap);
                Hu.PutPortrait(_row, Edge.TR, new Rect(0, 0, HudStageSpec.PortraitWidth, Spec.Row.Height));
            }
            _slide = _row.gameObject.AddComponent<HudSlide>();
            _slide.seconds = HudStageSpec.SlideSeconds;
            _rowOpen = _row.anchoredPosition;
            _slide.open = _rowOpen;
            _rowBacking = Hu.Nine(_row, "RowBacking", Spec.DimOverlay, Spec.DimSlice, Backing(Spec.Row.FullCount)).rectTransform;
            Image arrow = Hu.Img(_row, "Toggle", HudQuestSpec.Arrow, ToggleRect(Spec.Row.FullCount));
            _toggle = arrow.rectTransform;
            Hu.Down(arrow, Toggle);
            string[] names = { "Sự kiện", "Phúc lợi", "Bảo điển", "Bạch Hổ", "Tự động" };
            string[] icons = Spec.Row.Icons;
            Action[] taps = { a.Events, a.Welfare, a.BaoDien, a.BachHo, a.Auto };
            _icons = new GameObject[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                float x = IconX(names.Length, i);
                Image icon = Hu.Img(_row, names[i], icons[i], x, IconY, IconSize, IconSize);
                _icons[i] = icon.gameObject;
                Hu.Down(icon, taps[i]);
                {
                    Text label = Hu.Txt(_row, names[i] + " Label", names[i], Spec.Row.LabelSize, Color.white, true, TextAnchor.MiddleCenter, x - LabelDx, LabelY, Spec.Row.LabelW, Spec.Row.LabelH, Edge.TL);
                    Shadow shadow = label.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = HudColorSpec.TextShadow;
                    shadow.effectDistance = new Vector2(Spec.Row.ShadowOffset * HudStageSpec.Scale, -Spec.Row.ShadowOffset * HudStageSpec.Scale);
                    _labels.Add(label.gameObject);
                }
                if (i == Spec.Row.WelfareIndex) _welfareDot = Hu.Img(_row, "WelfareDot", Spec.BadgeDot, x + WelfareDotDx, WelfareDotY, Spec.BadgeSize, Spec.BadgeSize).gameObject;
            }
            _open = HudPrefs.QuickGridOpen;
            LayoutRow(Spec.Row.ShortCount);
        }

        void LayoutRow(int n)
        {
            if (n == _count) return;
            _count = n;
            Hu.Put(_rowBacking, Backing(n));
            Hu.Put(_toggle, ToggleRect(n));
            Hu.FlipX(_toggle);
            for (int i = 0; i < _icons.Length; i++)
            {
                float x = IconX(n, i);
                Hu.Put((RectTransform)_icons[i].transform, x, IconY, IconSize, IconSize);
                Hu.Put((RectTransform)_labels[i].transform, x - LabelDx, LabelY, Spec.Row.LabelW, Spec.Row.LabelH);
                if (i == Spec.Row.WelfareIndex) Hu.Put((RectTransform)_welfareDot.transform, x + WelfareDotDx, WelfareDotY, Spec.BadgeSize, Spec.BadgeSize);
            }
            _slide.closed = _rowOpen + new Vector2((_p ? Spec.Portrait.Row.Width(n) : Spec.Row.Width(n)) * HudStageSpec.Scale, 0);
            Place(true);
        }

        Rect Backing(int n) => _p ? Spec.Portrait.Row.Backing(n) : Spec.Row.Backing(n);
        Rect ToggleRect(int n) => _p ? Spec.Portrait.Row.Toggle(n) : Spec.Row.Toggle(n);
        float IconX(int n, int i) => _p ? Spec.Portrait.Row.IconX(n, i) : Spec.Row.IconX(n, i);
        float IconY => _p ? Spec.Portrait.Row.IconY : Spec.Row.IconY;
        float IconSize => _p ? Spec.Portrait.Row.IconSize : Spec.Row.IconSize;
        float LabelDx => _p ? Spec.Portrait.Row.LabelDx : Spec.Row.LabelDx;
        float LabelY => _p ? Spec.Portrait.Row.LabelY : Spec.Row.LabelY;
        float WelfareDotDx => _p ? Spec.Portrait.Row.WelfareDotDx : Spec.Row.WelfareDotDx;
        float WelfareDotY => _p ? Spec.Portrait.Row.WelfareDotY : Spec.Row.WelfareDotY;

        Image Round(RectTransform root, string name, string key, float x, Action tap)
        {
            Image img = Hu.Img(root, name, key, x, Spec.Round.Y, Spec.Round.Size, Spec.Round.Size, Edge.TR);
            Hu.Down(img, tap);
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
            _mapName.text = HudLogic.Ellipsize(map ?? "", t => HudInfo.Width(_mapName, t), _p ? Spec.Portrait.MapName.width : Spec.MapName.width, Spec.MapNameEllipsis);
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
            if (_p) Hu.Put(_zoneText.rectTransform, s.ZoneArrow ? Spec.Portrait.Zone.Text : Spec.Portrait.Zone.TextNoArrow);
            else Hu.Put(_zoneText.rectTransform, s.ZoneArrow ? Spec.Zone.Text : Spec.Zone.TextNoArrow);
            _topup.SetActive(s.TopUpButton);
            if (!_p)
            {
                Hu.Put(_mail, Edge.TR, HudLogic.MailX(s.TopUpButton), Spec.Round.Y, Spec.Round.Size, Spec.Round.Size);
                Hu.Put((RectTransform)_mailDot.transform, Edge.TR, HudLogic.MailDot(s.TopUpButton));
            }
            _mailDot.SetActive(s.MailDot);
            _welfareDot.SetActive(s.WelfareDot);
        }
    }
}
