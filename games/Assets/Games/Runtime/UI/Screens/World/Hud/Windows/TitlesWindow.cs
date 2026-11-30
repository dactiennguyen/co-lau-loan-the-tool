using System.Collections.Generic;
using Games.Core.Items;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using TitlesSpec = Games.UI.Specs.HudTitlesSpec;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public static string ExpiryText(long ms)
        {
            if (ms == 0) return "Vĩnh viễn";
            if (ms < 0) return "Đã hết hạn";
            if (ms < CommonSpec.Time.MinuteMs) return "Còn dưới 1 phút";
            long d = ms / DayNightSpec.DayMillis, h = ms % DayNightSpec.DayMillis / DayNightSpec.HourMillis, m = ms % DayNightSpec.HourMillis / CommonSpec.Time.MinuteMs;
            if (d > 0) return h > 0 ? $"Còn {d} ngày {h} giờ" : $"Còn {d} ngày";
            if (h > 0) return m > 0 ? $"Còn {h} giờ {m} phút" : $"Còn {h} giờ";
            return $"Còn {m} phút";
        }

        static readonly Dictionary<int, Sprite> TitleArtCache = new Dictionary<int, Sprite>();

        static Sprite TitleArt(int graphic, out Vector2 size)
        {
            size = TitlesSpec.ArtSize.TryGetValue(graphic, out Vector2 v) ? v : Vector2.zero;
            if (TitleArtCache.TryGetValue(graphic, out Sprite s)) return s;
            Sprite src = Hu.Art != null ? Hu.Art.Get(TitlesSpec.ArtPrefix + graphic) : null;
            if (src == null || size == Vector2.zero) return null;
            Rect r = src.rect;
            s = Sprite.Create(src.texture, new Rect(r.x, r.y + r.height - size.y, size.x, size.y), new Vector2(0.5f, 0.5f), src.pixelsPerUnit);
            TitleArtCache[graphic] = s;
            return s;
        }

        public void Titles()
        {
            HudState s = _hud.State;
            const float sc = TitlesSpec.Scale;
            RectTransform f = Win("Titles", "Sổ danh hiệu", TitlesSpec.Box, sc);
            string[] groups = { "Chung", "Sứ quân / Châu", "Sự kiện", "Mùa" };
            float[] tx = TitlesSpec.TabX, tw = TitlesSpec.TabW;
            var tabs = new Image[groups.Length];
            Panel(f, "List", TitlesSpec.List);
            RectTransform list = Scroll(f, "Rows", TitlesSpec.List, out _);
            RectTransform right = Hu.Node(f, "Right", TitlesSpec.Right);
            int selected = -1;
            var shown = new List<HudState.TitleEntry>();

            void ShowGroup(int g)
            {
                for (int j = 0; j < tabs.Length; j++) SetTab(tabs[j], j == g);
                shown.Clear();
                foreach (HudState.TitleEntry e in s.Titles) if (e.Group == g) shown.Add(e);
                selected = shown.Count > 0 ? 0 : -1;
                for (int i = 0; i < shown.Count; i++) if (shown[i].ItemId == s.TitleWorn) selected = i;
                DrawList();
                DrawDetail();
            }

            void DrawList()
            {
                DestroyChildren(list);
                if (shown.Count == 0)
                    Label(list, "Empty", "Chưa có danh hiệu nào trong nhóm này.", HudFontSpec.Size14, Muted, false, TextAnchor.MiddleCenter, TitlesSpec.Empty);
                for (int i = 0; i < shown.Count; i++)
                {
                    HudState.TitleEntry e = shown[i];
                    int k = i;
                    Image row = Hu.Nine(list, "Row " + i, i == selected ? CommonSpec.RowCardSelected : CommonSpec.RowCardDim, CommonSpec.RowCardSlice,
                        TitlesSpec.RowX, TitlesSpec.RowTop + TitlesSpec.RowStep * i, TitlesSpec.RowW, TitlesSpec.RowH);
                    Hu.Click(row, () => { selected = k; DrawList(); DrawDetail(); }).transition = Selectable.Transition.None;
                    (string name, string desc, int graphic, int icon) info = TitleInfo(e);
                    Image icon = ItemIcon(row.transform, "Icon", info.icon, TitlesSpec.IconX, TitlesSpec.IconY, TitlesSpec.IconSize);
                    if (!e.Owned) icon.color = TitlesSpec.LockedIcon;
                    Label(row.transform, "Name", info.name, HudFontSpec.Size16, e.Owned ? SlateInk : Muted, false, TextAnchor.UpperLeft, TitlesSpec.RowName);
                    Label(row.transform, "State", TitleState(e, s.TitleWorn), HudFontSpec.Size14, TitleColor(e), false, TextAnchor.UpperLeft, TitlesSpec.RowState);
                }
                ContentHeight(list, Mathf.Max(TitlesSpec.ListMinH, TitlesSpec.RowTop + TitlesSpec.RowStep * shown.Count + TitlesSpec.RowBottomPad));
            }

            void DrawDetail()
            {
                DestroyChildren(right);
                Panel(right, "Detail", TitlesSpec.Detail);
                if (selected < 0) return;
                HudState.TitleEntry e = shown[selected];
                (string name, string desc, int graphic, int icon) info = TitleInfo(e);
                if (TitleArt(info.graphic, out Vector2 size) is Sprite art)
                {
                    Image img = UiKit.Image("Art", right, Color.white, art);
                    img.raycastTarget = false;
                    float aw = size.x * TitlesSpec.ArtScale, ah = size.y * TitlesSpec.ArtScale;
                    Hu.Put(img.rectTransform, TitlesSpec.ArtX + (TitlesSpec.ArtW - aw) / 2, TitlesSpec.ArtY + (TitlesSpec.ArtH - ah) / 2, aw, ah);
                }
                Label(right, "Name", info.name, HudFontSpec.Size18, e.Owned ? SlateInk : Muted, false, TextAnchor.UpperCenter, TitlesSpec.Name);
                Label(right, "State", TitleState(e, s.TitleWorn), HudFontSpec.Size14, TitleColor(e), false, TextAnchor.UpperCenter, TitlesSpec.State);
                string body = (string.IsNullOrEmpty(info.desc) ? "" : info.desc + "\n") +
                    "<color=#" + ColorUtility.ToHtmlStringRGB(AmberInk) + ">Cách lấy: " + e.Source + "</color>";
                Text desc = Hu.Para(right, "Desc", body, HudFontSpec.Size14, SlateInk, false, TextAnchor.UpperLeft, TitlesSpec.Desc);
                desc.lineSpacing = TitlesSpec.DescLineHeight / (HudFontSpec.Size14 * CommonSpec.LineFactor);
                bool worn = e.ItemId == s.TitleWorn;
                if (e.Owned && e.ExpiresMs >= 0)
                    ColorBtn(right, worn ? "Tháo" : "Đeo", worn ? CommonSpec.Button.Red : CommonSpec.Button.Yellow,
                        TitlesSpec.WearX + (TitlesSpec.WearBoxW - TitlesSpec.WearW) / 2, TitlesSpec.WearY, TitlesSpec.WearW, TitlesSpec.WearH, () =>
                    {
                        s.TitleWorn = worn ? -1 : e.ItemId;
                        DrawList();
                        DrawDetail();
                    });
            }

            for (int i = 0; i < groups.Length; i++)
            {
                int k = i;
                tabs[i] = Tab(f, groups[i], i == 0, tx[i], TitlesSpec.TabY, tw[i], TitlesSpec.TabH, () => ShowGroup(k));
            }
            ShowGroup(0);
        }

        static (string name, string desc, int graphic, int icon) TitleInfo(HudState.TitleEntry e)
        {
            Games.Core.Items.ItemDef d = string.IsNullOrEmpty(e.Name) || string.IsNullOrEmpty(e.Desc) || e.Graphic < 0 || e.Icon < 0
                ? ItemArt.Catalog.Get(e.ItemId) : null;
            string name = !string.IsNullOrEmpty(e.Name) ? e.Name : !string.IsNullOrEmpty(d?.name) ? d.name : "Danh hiệu #" + e.ItemId;
            return (name, !string.IsNullOrEmpty(e.Desc) ? e.Desc : d?.description ?? "", e.Graphic >= 0 ? e.Graphic : d?.graphic ?? -1,
                e.Icon >= 0 ? e.Icon : d?.icon ?? -1);
        }

        static string TitleState(HudState.TitleEntry e, int worn)
        {
            if (!e.Owned) return "Chưa có";
            string left = ExpiryText(e.ExpiresMs);
            return e.ItemId == worn ? "Đang đeo · " + left : left;
        }

        static Color TitleColor(HudState.TitleEntry e) =>
            !e.Owned ? Muted : e.ExpiresMs < 0 ? Muted
            : e.ExpiresMs > 0 && e.ExpiresMs < TitlesSpec.ExpireWarnDays * DayNightSpec.DayMillis ? AmberInk : OwnedInk;
    }
}
