using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Items;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using ListSpec = Games.UI.Specs.HudListSpec;
using MarketSpec = Games.UI.Specs.HudMarketSpec;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void Market()
        {
            HudState s = _hud.State;
            RectTransform f = Dialog("Market", "Chợ trời", MarketSpec.Box);
            RectTransform page = Hu.Node(f, "Page", 0, 0, MarketSpec.Box.width, MarketSpec.Box.height);

            void Show(int tab)
            {
                Clear(page);
                if (tab == 0) MarketBuy(page, s);
                else if (tab == 1) MarketSell(page, s);
                else MarketSelling(page, s);
                Money(page, HudCommonSpec.Xu, Dots(s.Xu), MarketSpec.Money.XuX);
                Money(page, HudCommonSpec.XuLock, Dots(s.XuLock), MarketSpec.Money.XuLockX);
                Money(page, HudCommonSpec.Gold, Dots(s.Luong), MarketSpec.Money.GoldX);
            }

            string[] names = { "Mua", "Bán", "Đang bán" };
            var tabs = new Image[names.Length];
            string[] icons = MarketSpec.TabIcons;
            float[] tw = MarketSpec.TabW;
            for (int i = 0; i < names.Length; i++)
            {
                int k = i;
                tabs[i] = IconTab(f, names[i], icons[i], i == 0, MarketSpec.TabX + MarketSpec.TabStep * i, MarketSpec.TabY, tw[i], MarketSpec.TabH,
                    () => { for (int j = 0; j < names.Length; j++) SetTab(tabs[j], j == k); Show(k); }, MarketSpec.TabIconSize);
            }
            Show(0);
        }

        static void Money(Transform parent, string icon, string value, float x)
        {
            Image pill = Hu.Nine(parent, "Money " + icon, HudCommonSpec.MoneyBox, HudCommonSpec.MoneyBoxSlice, x, MarketSpec.Money.Y, MarketSpec.Money.W,
                MarketSpec.Money.H);
            Hu.Img(pill.transform, "Icon", icon, MarketSpec.Money.Icon);
            Hu.Txt(pill.transform, "Value", value, MarketSpec.Money.ValueSize, Color.black, false, TextAnchor.MiddleLeft, MarketSpec.Money.Value);
        }

        static void ChipRow(Transform parent, string[] labels, int active, float x, float y, float w, float h, float chipW, float step, Action<int> pick)
        {
            RectTransform view = Hu.Node(parent, "Categories", x, y, w, h);
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node("Content", view);
            content.anchorMin = content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            float total = step * (labels.Length - 1) + chipW;
            content.sizeDelta = new Vector2(Mathf.Max(total, w) * HudStageSpec.Scale, h * HudStageSpec.Scale);
            ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.vertical = false;
            scroll.horizontal = total > w;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var chips = new Image[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                int k = i;
                chips[i] = Hu.Nine(content, labels[i], i == active ? HudFrameSpec.Button.Yellow : HudFrameSpec.Button.Gray, HudFrameSpec.Button.Slice, step * i, 0, chipW, h);
                Hu.Txt(chips[i].transform, "Label", labels[i], MarketSpec.Chips.FontSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, chipW, h,
                    Edge.TL, HudFontSpec.Outline, Color.black);
                Hu.Click(chips[i], () =>
                {
                    for (int j = 0; j < chips.Length; j++)
                        chips[j].sprite = Hu.Sliced(j == k ? HudFrameSpec.Button.Yellow : HudFrameSpec.Button.Gray, HudFrameSpec.Button.Slice);
                    pick?.Invoke(k);
                });
            }
        }

        void MarketBuy(RectTransform page, HudState s)
        {
            string[] cats = new string[s.MarketCategories.Count];
            for (int i = 0; i < cats.Length; i++) cats[i] = s.MarketCategories[i].Name;
            if (cats.Length > 0)
            {
                Rect r = MarketSpec.Chips.Row;
                ChipRow(page, cats, Mathf.Clamp(s.MarketCategoryIndex, 0, cats.Length - 1), r.x, r.y, r.width, r.height, MarketSpec.Chips.ChipW,
                    MarketSpec.Chips.Step, k => { s.MarketCategoryIndex = k; UiKit.Toast(page, Offline); });
            }
            MarketList(page, s.MarketItems, MarketSpec.BuyTop, MarketSpec.BuyH, "Chưa có vật phẩm nào.");
            PageRow(page, s);
        }

        void PageRow(RectTransform page, HudState s)
        {
            Label(page, "PageNo", $"Trang {s.MarketPage}/{Mathf.Max(1, s.MarketPages)}", MarketSpec.Pages.NumberSize, GdxRed, false,
                TextAnchor.MiddleCenter, MarketSpec.Pages.Number);
            if (s.MarketPage > 1)
            {
                Image prev = Hu.Img(page, "Prev", MarketSpec.Pages.Arrow, MarketSpec.Pages.Prev);
                Hu.FlipX(prev.rectTransform);
                Hu.Click(prev, () => UiKit.Toast(page, Offline));
            }
            if (s.MarketPage < s.MarketPages)
                Hu.Click(Hu.Img(page, "Next", MarketSpec.Pages.Arrow, MarketSpec.Pages.Next), () => UiKit.Toast(page, Offline));
            Btn(page, "Làm mới", true, MarketSpec.Pages.Refresh, () => UiKit.Toast(page, Offline));
        }

        void MarketSell(RectTransform page, HudState s)
        {
            Label(page, "Prompt", "Chọn vật phẩm trong hành trang để rao bán", MarketSpec.Sell.PromptSize, GroupInk, false, TextAnchor.MiddleLeft,
                MarketSpec.Sell.Prompt);
            Panel(page, "Bag", MarketSpec.Sell.Bag);
            const float cell = MarketSpec.Sell.Cell, step = MarketSpec.Sell.Step;
            int cols = (int)((MarketSpec.Sell.GridW - 2 * MarketSpec.Sell.GridPad + MarketSpec.Sell.CellGap) / step);
            int slots = Mathf.Max(s.BagOpen, MarketSpec.Sell.MinSlots);
            for (int i = 0; i < slots; i++)
            {
                float x = MarketSpec.Sell.GridX + MarketSpec.Sell.GridPad + step * (i % cols),
                    y = MarketSpec.Sell.GridY + MarketSpec.Sell.GridTopPad + step * (i / cols);
                if (i < s.BagOpen) Card(page, "Slot " + i, HudCommonSpec.RowCard, x, y, cell, cell);
                else Hu.Img(page, "Slot " + i, ListSpec.SlotLocked, x, y, cell, cell);
            }
        }

        void MarketSelling(RectTransform page, HudState s)
        {
            MarketList(page, s.MarketSelling, MarketSpec.SellingTop, MarketSpec.SellingH, "Bạn chưa ký gửi vật phẩm nào.", true);
            PageRow(page, s);
        }

        void MarketList(RectTransform page, List<HudState.MarketItem> items, float top, float h, string emptyText, bool mine = false)
        {
            const float x = MarketSpec.List.X, w = MarketSpec.List.W;
            const int cols = MarketSpec.List.Columns;
            Panel(page, "List", x, top, w, h);
            RectTransform rows = Scroll(page, "Rows", x, top, w, h, out ScrollRect listScroll);
            VBar(listScroll, w, h);
            listScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            if (items.Count == 0) Label(page, "Empty", emptyText, MarketSpec.List.EmptySize, Color.black, false, TextAnchor.MiddleCenter, x, top, w, h);
            for (int i = 0; i < items.Count; i++)
            {
                HudState.MarketItem it = items[i];
                Image row = Card(rows, "Item " + i, HudCommonSpec.RowCard, i % cols == 0 ? MarketSpec.List.LeftX : MarketSpec.List.RightX,
                    MarketSpec.List.Top + MarketSpec.List.Step * (i / cols), MarketSpec.List.CardW, MarketSpec.List.CardH);
                ItemCell(row.transform, "Cell", it.Icon, it.Name, it.Quantity, false, MarketSpec.List.CellX, MarketSpec.List.CellY, MarketSpec.List.CellSize,
                    it.Plus, SlotFx.Phase(it.Uuid, it));
                Label(row.transform, "Name", ItemSlotRules.Title(it.Name, it.Plus), MarketSpec.List.TextSize, Ink, false, TextAnchor.MiddleLeft, MarketSpec.List.Name);
                Text price = Label(row.transform, "Price", "Giá: " + Dots(it.Price), MarketSpec.List.TextSize, GdxRed, false, TextAnchor.MiddleLeft,
                    MarketSpec.List.Price);
                Hu.Img(row.transform, "Xu", HudCommonSpec.Xu, MarketSpec.List.Price.x + price.preferredWidth / HudStageSpec.Scale + MarketSpec.List.XuGap,
                    MarketSpec.List.XuY, MarketSpec.List.XuW, MarketSpec.List.XuH);
                string time = mine && string.IsNullOrEmpty(it.TimeLeft) ? "Hết hạn, sẽ về hộp thư" : it.TimeLeft;
                Label(row.transform, "Time", time, MarketSpec.List.TextSize, SqbOrange, false, TextAnchor.MiddleRight, MarketSpec.List.Time);
                if (mine) Btn(row.transform, "Rút về", false, MarketSpec.List.Withdraw, () => UiKit.Toast(page, Offline));
            }
            ContentHeight(rows, Mathf.Max(h, MarketSpec.List.ContentPad + MarketSpec.List.Step * ((items.Count + cols - 1) / cols)));
        }
    }
}
