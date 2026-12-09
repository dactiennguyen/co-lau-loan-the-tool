using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Map;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using TitlesSpec = Games.UI.Specs.HudTitlesSpec;
using TitlesPortrait = Games.UI.Specs.HudTitlesSpec.Portrait;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class TitlesWindow : HudWindowBase
    {
        const string Name = "Titles";

        /// <summary>Vẽ lại danh sách và khung chi tiết của sổ đang mở từ <see cref="HudState.Titles"/>, giữ tab và dòng đang chọn.</summary>
        System.Action _redraw;

        public TitlesWindow(HudWindows host) : base(host) { }

        /// <summary>Sổ vừa đổi (gói của server: dùng thẻ, Đeo, Tháo, hết hạn): vẽ lại tại chỗ nếu đang mở.</summary>
        public void ServerUpdated()
        {
            if (Current == Name) _redraw?.Invoke();
        }

        protected internal override void OnHide() => _redraw = null;

        /// <summary>Đeo (hay Tháo khi <paramref name="title"/> ≤ 0) qua nguồn dữ liệu của phiên; HUD dựng trần (mock, test) thì đổi tại chỗ.</summary>
        void Wear(HudState s, int title)
        {
            IWorldDataSource source = Hud.WorldSource;
            if (source == null)
            {
                s.Titles.Worn = title > 0 ? title : -1;
                return;
            }
            string error = source.WearTitle(s, title);
            HudToast(error);
        }

        public static string ExpiryText(long ms)
        {
            if (ms == 0) return L.T("titles.expiry.forever");
            if (ms < 0) return L.T("titles.expiry.expired");
            if (ms < CommonSpec.Time.MinuteMs) return L.T("titles.expiry.under_minute");
            long d = ms / DayNightSpec.DayMillis, h = ms % DayNightSpec.DayMillis / DayNightSpec.HourMillis, m = ms % DayNightSpec.HourMillis / CommonSpec.Time.MinuteMs;
            if (d > 0) return h > 0 ? L.F("titles.expiry.days_hours", ("days", d), ("hours", h)) : L.F("titles.expiry.days", ("days", d));
            if (h > 0) return m > 0 ? L.F("titles.expiry.hours_minutes", ("hours", h), ("minutes", m)) : L.F("titles.expiry.hours", ("hours", h));
            return L.F("titles.expiry.minutes", ("minutes", m));
        }

        static readonly Dictionary<int, Sprite> TitleArtCache = new Dictionary<int, Sprite>();

        static Sprite TitleArt(int graphic, out Vector2 size)
        {
            size = TitlesSpec.ArtSize.TryGetValue(graphic, out Vector2 v) ? v : Vector2.zero;
            if (TitleArtCache.TryGetValue(graphic, out Sprite s)) return s;
            Sprite src = HudArt.Current != null ? HudArt.Current.Get(TitlesSpec.ArtPrefix + graphic) : null;
            if (src == null || size == Vector2.zero) return null;
            Rect r = src.rect;
            s = Sprite.Create(src.texture, new Rect(r.x, r.y + r.height - size.y, size.x, size.y), new Vector2(0.5f, 0.5f), src.pixelsPerUnit);
            TitleArtCache[graphic] = s;
            return s;
        }

        /// <summary>Bố cục Danh hiệu theo hướng màn hình (<see cref="TitlesLayout"/>); dọc: khung theo rộng stage, tỉ lệ riêng.</summary>
        internal struct TitlesGeo
        {
            public bool Portrait;
            public Rect Box, List, Right, Empty;
            public float Scale, ContentW, RowW, ListMinH;
        }

        internal static TitlesGeo TitlesLayout()
        {
            if (!StageMode.Portrait)
                return new TitlesGeo
                {
                    Box = TitlesSpec.Box, List = TitlesSpec.List, Right = TitlesSpec.Right, Empty = TitlesSpec.Empty, Scale = TitlesSpec.Scale, ContentW = 0,
                    RowW = TitlesSpec.RowW, ListMinH = TitlesSpec.ListMinH,
                };
            (int sw, int sh) = StageSize.Current();
            float cw = TitlesPortrait.ContentW(sw), pw = TitlesPortrait.W(sw);
            return new TitlesGeo
            {
                Portrait = true, Box = FromStage(HudPortraitDialogSpec.Box(pw, TitlesPortrait.H, sw, sh)), List = TitlesPortrait.List(cw),
                Right = new Rect(0, 0, pw, TitlesPortrait.H), Empty = TitlesPortrait.Empty(cw), Scale = HudPortraitDialogSpec.Scale(pw, sw), ContentW = cw,
                RowW = TitlesPortrait.RowW(cw), ListMinH = TitlesPortrait.ListH,
            };
        }

        public void Open()
        {
            HudState s = Hud.State;
            Hud.WorldSource?.OpenTitles(s);
            TitlesGeo g = TitlesLayout();
            bool portrait = g.Portrait;
            float sc = g.Scale, cw = g.ContentW;
            Rect box = g.Box, listRect = g.List, rightRect = g.Right;
            float rowW = g.RowW, textGrow = rowW - TitlesSpec.RowW;
            Rect rowName = new Rect(TitlesSpec.RowName.x, TitlesSpec.RowName.y, TitlesSpec.RowName.width + textGrow, TitlesSpec.RowName.height);
            Rect rowState = new Rect(TitlesSpec.RowState.x, TitlesSpec.RowState.y, TitlesSpec.RowState.width + textGrow, TitlesSpec.RowState.height);
            float listMinH = g.ListMinH;
            Rect emptyRect = g.Empty;
            RectTransform f = Win(Name, L.T("titles.window.title"), box, sc);
            string[] groups = { L.T("titles.group.general"), L.T("titles.group.clan"), L.T("titles.group.event"), L.T("titles.group.season") };
            float[] tx = TitlesSpec.TabX, tw = TitlesSpec.TabW;
            TabStrip tabs = null;
            Panel(f, "List", listRect);
            RectTransform list = Scroll(f, "Rows", listRect, out _);
            RectTransform right = UiKit.Node(f, "Right", rightRect);
            int selected = -1, group = 0;
            var shown = new List<TitleState.TitleEntry>();

            // Dòng chọn sẵn: `keep` nếu còn trong nhóm, không thì danh hiệu đang đeo, không thì dòng đầu.
            void Collect(int keep)
            {
                shown.Clear();
                foreach (TitleState.TitleEntry e in s.Titles.Entries) if (e.Group == group) shown.Add(e);
                selected = shown.Count > 0 ? 0 : -1;
                for (int i = 0; i < shown.Count; i++) if (shown[i].ItemId == s.Titles.Worn) selected = i;
                for (int i = 0; i < shown.Count; i++) if (shown[i].ItemId == keep) selected = i;
            }

            void ShowGroup(int g)
            {
                group = g;
                tabs.Select(g);
                Collect(-1);
                DrawList();
                DrawDetail();
            }

            void DrawList()
            {
                list.ClearChildren(immediateOutsidePlay: true);
                if (shown.Count == 0)
                    UiKit.Txt(list, "Empty", L.T("titles.list.empty"), TextStyle.Body(HudFontSpec.Size14, Muted, TextAnchor.MiddleCenter), emptyRect);
                for (int i = 0; i < shown.Count; i++)
                {
                    TitleState.TitleEntry e = shown[i];
                    int k = i;
                    Image row = UiKit.Nine(list, "Row " + i, i == selected ? CommonSpec.RowCardSelected : CommonSpec.RowCardDim, CommonSpec.RowCardSlice,
                        TitlesSpec.RowX, TitlesSpec.RowTop + TitlesSpec.RowStep * i, rowW, TitlesSpec.RowH);
                    UiKit.Click(row, () => { selected = k; DrawList(); DrawDetail(); }).transition = Selectable.Transition.None;
                    (string name, string desc, int graphic, int icon) info = TitleInfo(e);
                    Image icon = ItemIcon(row.transform, "Icon", info.icon, TitlesSpec.IconX, TitlesSpec.IconY, TitlesSpec.IconSize);
                    if (!e.Owned) icon.color = TitlesSpec.LockedIcon;
                    UiKit.Txt(row.transform, "Name", info.name, TextStyle.Body(HudFontSpec.Size16, e.Owned ? SlateInk : Muted, TextAnchor.UpperLeft), rowName);
                    UiKit.Txt(row.transform, "State", TitleState(e, s.Titles.Worn), TextStyle.Body(HudFontSpec.Size14, TitleColor(e), TextAnchor.UpperLeft), rowState);
                }
                ContentHeight(list, Mathf.Max(listMinH, TitlesSpec.RowTop + TitlesSpec.RowStep * shown.Count + TitlesSpec.RowBottomPad));
            }

            void DrawDetail()
            {
                if (portrait)
                {
                    TitlesDetailPortrait(right, s, shown, selected, cw, () => { DrawList(); DrawDetail(); });
                    return;
                }
                right.ClearChildren(immediateOutsidePlay: true);
                Panel(right, "Detail", TitlesSpec.Detail);
                if (selected < 0) return;
                TitleState.TitleEntry e = shown[selected];
                (string name, string desc, int graphic, int icon) info = TitleInfo(e);
                if (TitleArt(info.graphic, out Vector2 size) is Sprite art)
                {
                    Image img = UiKit.Image("Art", right, Color.white, art);
                    img.raycastTarget = false;
                    float aw = size.x * TitlesSpec.ArtScale, ah = size.y * TitlesSpec.ArtScale;
                    UiKit.Put(img.rectTransform, TitlesSpec.ArtX + (TitlesSpec.ArtW - aw) / 2, TitlesSpec.ArtY + (TitlesSpec.ArtH - ah) / 2, aw, ah);
                }
                UiKit.Txt(right, "Name", info.name, TextStyle.Body(HudFontSpec.Size18, e.Owned ? SlateInk : Muted, TextAnchor.UpperCenter), TitlesSpec.Name);
                UiKit.Txt(right, "State", TitleState(e, s.Titles.Worn), TextStyle.Body(HudFontSpec.Size14, TitleColor(e), TextAnchor.UpperCenter), TitlesSpec.State);
                string body = (string.IsNullOrEmpty(info.desc) ? "" : info.desc + "\n") +
                    "<color=#" + ColorUtility.ToHtmlStringRGB(AmberInk) + ">" + L.F("titles.detail.source", ("source", e.Source)) + "</color>";
                Text desc = UiKit.Txt(right, "Desc", body, TextStyle.Body(HudFontSpec.Size14, SlateInk, TextAnchor.UpperLeft).Wrapped(), TitlesSpec.Desc);
                desc.lineSpacing = TitlesSpec.DescLineHeight / (HudFontSpec.Size14 * CommonSpec.LineFactor);
                bool worn = e.ItemId == s.Titles.Worn;
                if (e.Owned && e.ExpiresMs >= 0)
                    ColorBtn(right, worn ? L.T("titles.button.remove") : L.T("titles.button.wear"), worn ? CommonSpec.Button.Red : CommonSpec.Button.Yellow,
                        TitlesSpec.WearX + (TitlesSpec.WearBoxW - TitlesSpec.WearW) / 2, TitlesSpec.WearY, TitlesSpec.WearW, TitlesSpec.WearH, () =>
                    {
                        Wear(s, worn ? -1 : e.ItemId);
                        DrawList();
                        DrawDetail();
                    });
            }

            _redraw = () =>
            {
                Collect(selected >= 0 && selected < shown.Count ? shown[selected].ItemId : -1);
                DrawList();
                DrawDetail();
            };

            Transform tabParent = f;
            if (portrait)
            {
                float total = -TitlesPortrait.TabGap;
                for (int i = 0; i < tw.Length; i++) total += tw[i] + TitlesPortrait.TabGap;
                tabParent = HScroll(f, "Tabs", TitlesPortrait.Pad, TitlesPortrait.TabY, cw, TitlesPortrait.TabH, total);
            }
            float tabX = 0;
            tabs = new TabStrip(groups.Length, (i, click) =>
            {
                float px = portrait ? tabX : tx[i], py = portrait ? 0 : TitlesSpec.TabY;
                Image tab = Tab(tabParent, groups[i], i == 0, px, py, tw[i], TitlesSpec.TabH, click);
                tabX += tw[i] + TitlesPortrait.TabGap;
                return tab;
            }, SetTab, ShowGroup, selectOnClick: false);
            ShowGroup(0);
        }

        /// <summary>Khung phải khi dọc (<see cref="TitlesPortrait"/>): hình, khung chi tiết cuộn (tên, trạng thái, mô tả) và nút Đeo / Tháo.</summary>
        void TitlesDetailPortrait(RectTransform right, HudState s, List<TitleState.TitleEntry> shown, int selected, float cw, System.Action redraw)
        {
            right.ClearChildren(immediateOutsidePlay: true);
            Rect detail = TitlesPortrait.Detail(cw), art = TitlesPortrait.Art(cw);
            Panel(right, "Detail", detail);
            if (selected < 0) return;
            TitleState.TitleEntry e = shown[selected];
            (string name, string desc, int graphic, int icon) info = TitleInfo(e);
            if (TitleArt(info.graphic, out Vector2 size) is Sprite artSprite)
            {
                Image img = UiKit.Image("Art", right, Color.white, artSprite);
                img.raycastTarget = false;
                float aw = size.x * TitlesSpec.ArtScale, ah = size.y * TitlesSpec.ArtScale;
                UiKit.Put(img.rectTransform, art.x + (art.width - aw) / 2, art.y + (art.height - ah) / 2, aw, ah);
            }
            RectTransform body = Scroll(right, "DetailScroll", detail, out _);
            const float x = TitlesPortrait.TextInset;
            float w = cw - (TitlesSpec.Detail.width - TitlesSpec.Name.width);
            UiKit.Txt(body, "Name", info.name, TextStyle.Body(HudFontSpec.Size18, e.Owned ? SlateInk : Muted, TextAnchor.UpperCenter), x, TitlesPortrait.NameDy, w,
                TitlesSpec.Name.height);
            UiKit.Txt(body, "State", TitleState(e, s.Titles.Worn), TextStyle.Body(HudFontSpec.Size14, TitleColor(e), TextAnchor.UpperCenter), x, TitlesPortrait.StateDy, w,
                TitlesSpec.State.height);
            string text = (string.IsNullOrEmpty(info.desc) ? "" : info.desc + "\n") +
                "<color=#" + ColorUtility.ToHtmlStringRGB(AmberInk) + ">" + L.F("titles.detail.source", ("source", e.Source)) + "</color>";
            Text desc = UiKit.Txt(body, "Desc", text, TextStyle.Body(HudFontSpec.Size14, SlateInk, TextAnchor.UpperLeft).Wrapped(), x, TitlesPortrait.DescDy, w,
                detail.height - TitlesPortrait.DescDy - TitlesPortrait.DescBottom);
            desc.lineSpacing = TitlesSpec.DescLineHeight / (HudFontSpec.Size14 * CommonSpec.LineFactor);
            desc.verticalOverflow = VerticalWrapMode.Overflow;
            float dh = Mathf.Max(detail.height - TitlesPortrait.DescDy - TitlesPortrait.DescBottom, desc.preferredHeight / HudStageSpec.Scale);
            UiKit.Put(desc.rectTransform, x, TitlesPortrait.DescDy, w, dh);
            ContentHeight(body, Mathf.Max(detail.height, TitlesPortrait.DescDy + dh + TitlesPortrait.DescBottom));
            bool worn = e.ItemId == s.Titles.Worn;
            if (e.Owned && e.ExpiresMs >= 0)
                ColorBtn(right, worn ? L.T("titles.button.remove") : L.T("titles.button.wear"), worn ? CommonSpec.Button.Red : CommonSpec.Button.Yellow,
                    detail.x + (cw - TitlesSpec.WearW) / 2, TitlesPortrait.WearY(cw), TitlesSpec.WearW, TitlesSpec.WearH, () =>
                {
                    Wear(s, worn ? -1 : e.ItemId);
                    redraw();
                });
        }

        static (string name, string desc, int graphic, int icon) TitleInfo(TitleState.TitleEntry e)
        {
            Games.Core.Items.ItemDef d = string.IsNullOrEmpty(e.Name) || string.IsNullOrEmpty(e.Desc) || e.Graphic < 0 || e.Icon < 0
                ? ItemArt.Catalog.Get(e.ItemId) : null;
            string name = !string.IsNullOrEmpty(e.Name) ? e.Name : !string.IsNullOrEmpty(d?.name) ? d.name : L.F("titles.name.fallback", ("id", e.ItemId));
            return (name, !string.IsNullOrEmpty(e.Desc) ? e.Desc : d?.description ?? "", e.Graphic >= 0 ? e.Graphic : d?.graphic ?? -1,
                e.Icon >= 0 ? e.Icon : d?.icon ?? -1);
        }

        static string TitleState(TitleState.TitleEntry e, int worn)
        {
            if (!e.Owned) return L.T("titles.state.not_owned");
            string left = ExpiryText(e.ExpiresMs);
            return e.ItemId == worn ? L.F("titles.state.worn", ("left", left)) : left;
        }

        static Color TitleColor(TitleState.TitleEntry e) =>
            !e.Owned ? Muted : e.ExpiresMs < 0 ? Muted
            : e.ExpiresMs > 0 && e.ExpiresMs < TitlesSpec.ExpireWarnDays * DayNightSpec.DayMillis ? AmberInk : OwnedInk;

        /// <summary>Hàng cuộn ngang (ScrollPane của <c>sqat.a(Actor)</c> khi dọc): vùng (x, y, w, h), nội dung rộng max(total, w) từ trái.
        /// Trả về nội dung để đặt tab theo x trong hàng.</summary>
        static RectTransform HScroll(Transform parent, string name, float x, float y, float w, float h, float total)
        {
            RectTransform view = UiKit.Node(parent, name, x, y, w, h);
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node("Content", view);
            content.anchorMin = content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(Mathf.Max(total, w) * HudStageSpec.Scale, h * HudStageSpec.Scale);
            ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.vertical = false;
            scroll.horizontal = total > w;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return content;
        }
    }
}
