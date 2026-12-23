using System;
using Games.Core.Text;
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
            public Action Mail, Donate, Topup, Menu, Map, Zone, Events, Welfare, BaoDien, BachHo, Auto;
        }

        readonly Text _mapName, _zoneText;
        /// <summary>Cỡ chữ gốc của hộp khu (<see cref="FitZoneText"/> thu từ cỡ này).</summary>
        readonly int _zoneFontSize;
        readonly GameObject _mailDot, _welfareDot, _zoneArrow, _topup;
        readonly RectTransform _mail, _donate;
        readonly RectTransform _row, _rowBacking, _toggle;
        readonly HudSlide _slide;
        Vector2 _rowOpen;
        // Dọc: các node tầng dưới (dời lên khi ẩn nút Nạp, xem PlacePortrait) và độ dời hiện tại (NaN: chưa đặt).
        readonly RectTransform _nameBacking, _menu, _map, _mapTap, _zone;
        float _lift = float.NaN;
        // docs/remake/portrait-mode.md#cụm-trên-phải: bố cục dọc của com.g.t.sqfq.a(w, h, true)
        readonly bool _portrait = StageMode.Portrait;
        bool _open;
        int _count = -1;
        GameObject[] _icons;
        readonly System.Collections.Generic.List<GameObject> _labels = new System.Collections.Generic.List<GameObject>();

        public GameObject Root { get; }

        /// <summary>Nút tròn Chức năng (Menu).</summary>
        internal RectTransform MenuButton { get; }

        /// <summary>Các nút tròn góc phải: Donate, Thư, Nạp, Chức năng, Bản đồ (nút ẩn vẫn có trong danh sách).</summary>
        internal System.Collections.Generic.IReadOnlyList<RectTransform> RoundButtons { get; }

        public HudCluster(RectTransform parent, Actions a)
        {
            RectTransform root = UiKit.Stretch(UiKit.Node("Cluster", parent));
            Root = root.gameObject;

            Image nameBacking = UiKit.Nine(root, "NameBacking", Spec.DimOverlay, Spec.DimSlice, Spec.NameBacking, Edge.TR);
            _mail = Round(root, "Mail", Spec.Round.Mail, Spec.Round.MailX, a.Mail).rectTransform;
            // Nút project thêm: mở khi nhấc tay; các nút khác mở ngay khi chạm như game gốc.
            Image donate = UiKit.Img(root, "Donate", Spec.Round.Donate, HudLogic.DonateX(false), Spec.Round.Y, Spec.Round.Size, Spec.Round.Size, Edge.TR);
            UiKit.Click(donate, () => a.Donate?.Invoke()).transition = Selectable.Transition.None;
            _donate = donate.rectTransform;
            _donate.gameObject.SetActive(false);
            Image topup = Round(root, "Topup", Spec.Round.Topup, Spec.Round.TopupX, a.Topup);
            _topup = topup.gameObject;
            Image menu = Round(root, "Menu", Spec.Round.Menu, Spec.Round.MenuX, a.Menu);
            Image map = Round(root, "Map", Spec.Round.Map, Spec.Round.MapX, a.Map);
            MenuButton = menu.rectTransform;
            RoundButtons = new[] { _donate, _mail, topup.rectTransform, MenuButton, map.rectTransform };
            _mailDot = UiKit.Img(root, "MailDot", Spec.BadgeDot, Spec.Round.MailDot, Edge.TR).gameObject;

            _mapName = UiKit.Txt(root, "MapName", "", TextStyle.Body(_portrait ? Spec.Portrait.MapNameSize : Spec.MapNameSize, Color.white, TextAnchor.MiddleCenter), Spec.MapName, Edge.TR);
            Image mapTap = UiKit.Hit(root, "MapTap", Spec.MapTap, Edge.TR);
            UiKit.Down(mapTap, a.Map);

            RectTransform zone = UiKit.Node(root, "Zone", Spec.Zone.Box, Edge.TR);
            Image top = UiKit.Nine(zone, "Top", HudQuestSpec.TabActive, HudQuestSpec.TabSlice, Spec.Zone.Top);
            Image bottom = UiKit.Nine(zone, "Bottom", HudQuestSpec.TabActive, HudQuestSpec.TabSlice, Spec.Zone.Bottom);
            bottom.rectTransform.localScale = new Vector3(1, -1, 1);
            _zoneText = UiKit.Txt(zone, "Text", "", TextStyle.Heading(Spec.Zone.TextSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), Spec.Zone.Text);
            _zoneFontSize = _zoneText.fontSize;
            _zoneArrow = UiKit.Img(zone, "Arrow", Spec.Zone.Arrow, Spec.Zone.ArrowRect).gameObject;
            Image tap = UiKit.Hit(zone, "Tap", Spec.Zone.Tap);
            UiKit.Down(tap, a.Zone);

            _row = UiKit.Node(root, "QuickRow", 0, 0, HudStageSpec.Width, Spec.Row.Height, Edge.TR);
            _nameBacking = nameBacking.rectTransform;
            _menu = menu.rectTransform;
            _map = map.rectTransform;
            _mapTap = mapTap.rectTransform;
            _zone = zone;
            if (_portrait)
            {
                UiKit.PutPortrait(topup.rectTransform, Edge.TR, Spec.Portrait.Topup);
                PlacePortrait(0);
                UiKit.Put(top.rectTransform, Spec.Portrait.Zone.Top);
                UiKit.Put(bottom.rectTransform, Spec.Portrait.Zone.Bottom);
                UiKit.Put(_zoneText.rectTransform, Spec.Portrait.Zone.Text);
                UiKit.Put((RectTransform)_zoneArrow.transform, Spec.Portrait.Zone.ArrowRect);
                UiKit.Put(tap.rectTransform, Spec.Portrait.Zone.Tap);
            }
            _slide = _row.gameObject.AddComponent<HudSlide>();
            _slide.seconds = HudStageSpec.SlideSeconds;
            _rowOpen = _row.anchoredPosition;
            _slide.open = _rowOpen;
            _rowBacking = UiKit.Nine(_row, "RowBacking", Spec.DimOverlay, Spec.DimSlice, Backing(Spec.Row.FullCount)).rectTransform;
            Image arrow = UiKit.Img(_row, "Toggle", HudQuestSpec.Arrow, ToggleRect(Spec.Row.FullCount));
            _toggle = arrow.rectTransform;
            UiKit.Down(arrow, Toggle);
            string[] names = { L.T("hud.cluster.events"), L.T("hud.cluster.welfare"), L.T("hud.cluster.bao_dien"), L.T("hud.cluster.bach_ho"), L.T("hud.cluster.auto") };
            string[] icons = Spec.Row.Icons;
            Action[] taps = { a.Events, a.Welfare, a.BaoDien, a.BachHo, a.Auto };
            _icons = new GameObject[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                float x = IconX(names.Length, i);
                Image icon = UiKit.Img(_row, names[i], icons[i], x, IconY, IconSize, IconSize);
                _icons[i] = icon.gameObject;
                UiKit.Down(icon, taps[i]);
                {
                    Text label = UiKit.Txt(_row, names[i] + " Label", names[i], TextStyle.Heading(Spec.Row.LabelSize, Color.white, TextAnchor.MiddleCenter), x - LabelDx, LabelY, Spec.Row.LabelW, Spec.Row.LabelH);
                    Shadow shadow = label.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = HudColorSpec.TextShadow;
                    shadow.effectDistance = new Vector2(Spec.Row.ShadowOffset * HudStageSpec.Scale, -Spec.Row.ShadowOffset * HudStageSpec.Scale);
                    _labels.Add(label.gameObject);
                }
                if (i == Spec.Row.WelfareIndex) _welfareDot = UiKit.Img(_row, "WelfareDot", Spec.BadgeDot, x + WelfareDotDx, WelfareDotY, Spec.BadgeSize, Spec.BadgeSize).gameObject;
            }
            _open = HudPrefs.QuickGridOpen;
            LayoutRow(Spec.Row.ShortCount);
        }

        void LayoutRow(int n)
        {
            if (n == _count) return;
            _count = n;
            UiKit.Put(_rowBacking, Backing(n));
            UiKit.Put(_toggle, ToggleRect(n));
            UiKit.FlipX(_toggle);
            for (int i = 0; i < _icons.Length; i++)
            {
                float x = IconX(n, i);
                UiKit.Put((RectTransform)_icons[i].transform, x, IconY, IconSize, IconSize);
                UiKit.Put((RectTransform)_labels[i].transform, x - LabelDx, LabelY, Spec.Row.LabelW, Spec.Row.LabelH);
                if (i == Spec.Row.WelfareIndex) UiKit.Put((RectTransform)_welfareDot.transform, x + WelfareDotDx, WelfareDotY, Spec.BadgeSize, Spec.BadgeSize);
            }
            _slide.closed = _rowOpen + new Vector2((_portrait ? Spec.Portrait.Row.Width(n) : Spec.Row.Width(n)) * HudStageSpec.Scale, 0);
            Place(true);
        }

        /// <summary>
        /// Dọc: đặt tầng dưới của cụm (Thư, Chức năng, Bản đồ, tên bản đồ, ô Khu) và hàng icon, dời lên <paramref name="lift"/> đơn vị
        /// (hàng icon dời <see cref="Spec.Portrait.RowLift"/> khi có dời). Gọi lại khi nút Nạp hiện / ẩn.
        /// </summary>
        void PlacePortrait(float lift)
        {
            if (lift == _lift) return;
            _lift = lift;
            Rect Up(Rect r) => new Rect(r.x, r.y - lift, r.width, r.height);
            UiKit.PutPortrait(_nameBacking, Edge.TR, Up(Spec.Portrait.NameBacking));
            UiKit.PutPortrait(_mail, Edge.TR, Up(Spec.Portrait.Mail));
            UiKit.PutPortrait(_donate, Edge.TR, lift > 0 ? Spec.Portrait.Donate : Spec.Portrait.DonateWithTopup);
            UiKit.PutPortrait(_menu, Edge.TR, Up(Spec.Portrait.Menu));
            UiKit.PutPortrait(_map, Edge.TR, Up(Spec.Portrait.Map));
            UiKit.PutPortrait((RectTransform)_mailDot.transform, Edge.TR, Up(Spec.Portrait.MailDot));
            UiKit.PutPortrait(_mapName.rectTransform, Edge.TR, Up(Spec.Portrait.MapName));
            UiKit.PutPortrait(_mapTap, Edge.TR, Up(Spec.Portrait.MapTap));
            UiKit.PutPortrait(_zone, Edge.TR, Up(Spec.Portrait.Zone.Box));
            float rowLift = lift > 0 ? Spec.Portrait.RowLift : 0;
            UiKit.PutPortrait(_row, Edge.TR, new Rect(0, -rowLift, HudStageSpec.PortraitWidth, Spec.Row.Height));
            if (_slide == null) return;
            // Hàng đang mở hay đóng đều dời theo: chỗ mở / đóng tính lại từ chỗ mới.
            _rowOpen = _row.anchoredPosition;
            _slide.open = _rowOpen;
            if (_count >= 0) _slide.closed = _rowOpen + new Vector2(Spec.Portrait.Row.Width(_count) * HudStageSpec.Scale, 0);
            Place(true);
        }

        Rect Backing(int n) => _portrait ? Spec.Portrait.Row.Backing(n) : Spec.Row.Backing(n);
        Rect ToggleRect(int n) => _portrait ? Spec.Portrait.Row.Toggle(n) : Spec.Row.Toggle(n);
        float IconX(int n, int i) => _portrait ? Spec.Portrait.Row.IconX(n, i) : Spec.Row.IconX(n, i);
        float IconY => _portrait ? Spec.Portrait.Row.IconY : Spec.Row.IconY;
        float IconSize => _portrait ? Spec.Portrait.Row.IconSize : Spec.Row.IconSize;
        float LabelDx => _portrait ? Spec.Portrait.Row.LabelDx : Spec.Row.LabelDx;
        float LabelY => _portrait ? Spec.Portrait.Row.LabelY : Spec.Row.LabelY;
        float WelfareDotDx => _portrait ? Spec.Portrait.Row.WelfareDotDx : Spec.Row.WelfareDotDx;
        float WelfareDotY => _portrait ? Spec.Portrait.Row.WelfareDotY : Spec.Row.WelfareDotY;

        Image Round(RectTransform root, string name, string key, float x, Action tap)
        {
            Image img = UiKit.Img(root, name, key, x, Spec.Round.Y, Spec.Round.Size, Spec.Round.Size, Edge.TR);
            UiKit.Down(img, tap);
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

        /// <summary>Chữ hộp khu dài hơn hộp (hộp dọc hẹp hơn hộp ngang) thì thu cỡ từ cỡ gốc cho nằm gọn trong hộp, không đè viền bo tròn.</summary>
        void FitZoneText(bool arrow)
        {
            float box = _portrait ? Spec.Portrait.Zone.Box.width : Spec.Zone.Box.width;
            float room = box - (arrow ? Spec.Zone.ArrowRoom : 0) - 2 * Spec.Zone.TextPad;
            int min = Mathf.RoundToInt(Spec.Zone.MinTextSize * HudStageSpec.Scale);
            _zoneText.fontSize = _zoneFontSize;
            while (_zoneText.fontSize > min && UiKit.TextWidth(_zoneText) > room) _zoneText.fontSize--;
        }

        public void Show(string map, HudState s)
        {
            _mapName.text = HudLogic.Ellipsize(map ?? "", t => HudInfo.Width(_mapName, t), _portrait ? Spec.Portrait.MapName.width : Spec.MapName.width, Spec.MapNameEllipsis);
            int n = s.Frame.QuickRowFull ? Spec.Row.FullCount : Spec.Row.ShortCount;
            for (int i = 0; i < _icons.Length; i++)
            {
                bool on = i < n;
                _icons[i].SetActive(on);
                _labels[i].SetActive(on);
            }
            LayoutRow(n);
            _zoneText.text = s.Zone.Label ?? "Khu " + s.Zone.Current;
            _zoneArrow.SetActive(s.Zone.Arrow);
            if (_portrait) UiKit.Put(_zoneText.rectTransform, s.Zone.Arrow ? Spec.Portrait.Zone.Text : Spec.Portrait.Zone.TextNoArrow);
            else UiKit.Put(_zoneText.rectTransform, s.Zone.Arrow ? Spec.Zone.Text : Spec.Zone.TextNoArrow);
            FitZoneText(s.Zone.Arrow);
            bool topup = HudLogic.TopUpShown(s);
            _topup.SetActive(topup);
            if (_portrait) PlacePortrait(topup ? 0 : Spec.Portrait.NoTopupLift);
            else
            {
                bool slot = HudLogic.TopUpSlotTaken(s);
                UiKit.Put(_mail, Edge.TR, HudLogic.MailX(slot), Spec.Round.Y, Spec.Round.Size, Spec.Round.Size);
                UiKit.Put((RectTransform)_mailDot.transform, Edge.TR, HudLogic.MailDot(slot));
                UiKit.Put(_donate, Edge.TR, HudLogic.DonateX(topup), Spec.Round.Y, Spec.Round.Size, Spec.Round.Size);
            }
            _donate.gameObject.SetActive(s.DonateButton);
            _mailDot.SetActive(s.Mail.Dot);
            _welfareDot.SetActive(s.Welfare.Dot || s.Spend.Ready);
        }
    }
}
