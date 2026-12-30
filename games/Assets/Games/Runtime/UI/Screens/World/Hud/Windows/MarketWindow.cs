using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Mail;
using Games.Core.Market;
using Games.Core.Smith;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using MarketSpec = Games.UI.Specs.HudMarketSpec;
using SellSpec = Games.UI.Specs.HudMarketSpec.SellDialog;
using MkPortrait = Games.UI.Specs.HudMarketSpec.Portrait;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class MarketWindow : HudWindowBase
    {
        public MarketWindow(HudWindows host) : base(host) { }

        /// <summary>Tên bảng chi tiết món đang rao (<see cref="HudWindows.DetailShell"/>).</summary>
        internal const string InfoPopupName = "MarketInfo";

        /// <summary>Hộp Rao bán đang dựng trong gốc Chợ trời.</summary>
        readonly HudPopup _sell = new HudPopup();

        /// <summary>Hộp Rao bán đang mở (Chợ trời hoãn vẽ lại khi có gói mới).</summary>
        internal bool SellOpen => _sell.OpenIn(CurrentRoot);

        /// <summary>Người chơi mở Chợ trời ở tab <paramref name="tab"/> (Online: MarketOpen rồi xin trang của tab).</summary>
        public void Open(int tab)
        {
            HudState s = Hud.State;
            s.Market.Tab = tab;
            Hud.Market.Opened(s, tab, true);
            View(tab);
        }

        /// <summary>Dựng cửa sổ ở tab <paramref name="tab"/> (mở, bấm, gói server về).</summary>
        public void View(int tab)
        {
            HudState s = Hud.State;
            s.Market.Tab = tab;
            _marketGeo = MarketLayout();
            RectTransform f = Dialog("Market", L.T("market.window.title"), _marketGeo.Box);
            RectTransform page = UiKit.Node(f, "Page", 0, 0, _marketGeo.Box.width, _marketGeo.Box.height);

            void Show(int tab)
            {
                page.ClearChildren(detach: true);
                if (tab == 0) MarketBuy(page, s);
                else if (tab == 1) MarketSell(page, s);
                else MarketSelling(page, s);
                Money(page, HudCommonSpec.Xu, Dots(s.Money.Xu), _marketGeo.MoneyRect(0));
                Money(page, HudCommonSpec.Gold, Dots(s.Money.Kim), _marketGeo.MoneyRect(1));
            }

            string[] names = { L.T("market.tab.buy"), L.T("market.tab.sell"), L.T("market.tab.selling") };
            string[] icons = MarketSpec.TabIcons;
            float[] tw = MarketSpec.TabW;
            new TabStrip(names.Length, (i, click) => IconTab(f, names[i], icons[i], i == tab, MarketSpec.TabX + MarketSpec.TabStep * i, MarketSpec.TabY, tw[i],
                MarketSpec.TabH, click, MarketSpec.TabIconSize), SetTab, k =>
            {
                s.Market.Tab = k;
                Hud.Market.Opened(s, k, false);
                Show(k);
            });
            Show(tab);
        }

        /// <summary>Vẽ lại Chợ trời ở tab đang mở, giữ chỗ cuộn, rồi báo câu trả lời của việc vừa làm.</summary>
        void MarketAct(string msg)
        {
            Host.KeepScroll(() => View(Hud.State.Market.Tab));
            HudToast(msg);
        }

        static void Money(Transform parent, string icon, string value, Rect r)
        {
            Image pill = UiKit.Nine(parent, "Money " + icon, HudCommonSpec.MoneyBox, HudCommonSpec.MoneyBoxSlice, r);
            float dy = (r.height - MarketSpec.Money.H) / 2;
            Rect ic = MarketSpec.Money.Icon, val = MarketSpec.Money.Value;
            UiKit.Img(pill.transform, "Icon", icon, ic.x, ic.y + dy, ic.width, ic.height);
            UiKit.Txt(pill.transform, "Value", value, TextStyle.Body(MarketSpec.Money.ValueSize, Color.black, TextAnchor.MiddleLeft), val.x, val.y + dy, val.width, val.height);
        }

        /// <summary>Bố cục Chợ trời theo hướng màn hình (ngang: số cũ; dọc: <see cref="MarketSpec.Portrait"/>).</summary>
        struct MarketGeo
        {
            public Rect Box, Chips, Number, Prev, Next, Refresh, Bag, SearchField, SearchFind, SearchCurrency, SearchSort;
            public float W, BuyTop, BuyH, SellingH, LeftX, RightX, CardW, Shift, GridW, GridH;
            public float MoneyX, MoneyStep, MoneyY, MoneyW, MoneyH;
            public float[] MoneyXs;
            public int Columns, Cols;

            public Rect MoneyRect(int i) => new Rect(MoneyXs != null ? MoneyXs[i] : MoneyX + MoneyStep * i, MoneyY, MoneyW, MoneyH);
        }

        MarketGeo _marketGeo;

        static MarketGeo MarketLayout()
        {
            var g = new MarketGeo
            {
                Box = MarketSpec.Box, W = MarketSpec.List.W, BuyTop = MarketSpec.BuyTop, BuyH = MarketSpec.BuyH, SellingH = MarketSpec.SellingH,
                Chips = MarketSpec.Chips.Row, Number = MarketSpec.Pages.Number, Prev = MarketSpec.Pages.Prev, Next = MarketSpec.Pages.Next,
                Refresh = MarketSpec.Pages.Refresh, MoneyXs = new[] { MarketSpec.Money.XuX, MarketSpec.Money.GoldX },
                MoneyY = MarketSpec.Money.Y, MoneyW = MarketSpec.Money.W, MoneyH = MarketSpec.Money.H, Columns = MarketSpec.List.Columns,
                LeftX = MarketSpec.List.LeftX, RightX = MarketSpec.List.RightX, CardW = MarketSpec.List.CardW, Bag = MarketSpec.Sell.Bag,
                GridW = MarketSpec.Sell.GridW, GridH = MarketSpec.Sell.GridH, Cols = MarketSpec.Sell.Cols, SearchField = MarketSpec.Search.Field,
                SearchFind = MarketSpec.Search.Find, SearchCurrency = MarketSpec.Search.Currency, SearchSort = MarketSpec.Search.Sort,
            };
            if (!StageMode.Portrait) return g;
            (int sw, int sh) = StageSize.Current();
            g.Box = FromStage(HudPortraitDialogSpec.Box(MkPortrait.W, MkPortrait.H, sw, sh));
            g.W = MkPortrait.ContentW;
            g.BuyTop = MarketSpec.BuyTop + MkPortrait.SearchRow;
            g.BuyH = MkPortrait.BuyH - MkPortrait.SearchRow;
            g.SellingH = MkPortrait.SellingH;
            g.Chips = new Rect(g.Chips.x, g.Chips.y, MkPortrait.ContentW, g.Chips.height);
            Vector2 d = MkPortrait.Number.position - MarketSpec.Pages.Number.position;
            g.Number = MkPortrait.Number;
            g.Prev = new Rect(g.Prev.position + d, g.Prev.size);
            g.Next = new Rect(g.Next.position + d, g.Next.size);
            g.Refresh = MkPortrait.Refresh;
            g.MoneyXs = null;
            g.MoneyX = MkPortrait.MoneyX;
            g.MoneyStep = MkPortrait.MoneyStep;
            g.MoneyY = MkPortrait.MoneyY;
            g.MoneyW = MkPortrait.MoneyW;
            g.MoneyH = MkPortrait.MoneyH;
            g.Columns = MkPortrait.Columns;
            g.LeftX = g.RightX = MkPortrait.CardX;
            g.CardW = MkPortrait.CardW;
            g.Shift = MkPortrait.CardW - MarketSpec.List.CardW;
            g.Bag = MkPortrait.Bag;
            g.GridW = MkPortrait.GridW;
            g.GridH = MkPortrait.GridH;
            g.Cols = MkPortrait.Cols;
            g.SearchField = MkPortrait.SearchField;
            g.SearchFind = MkPortrait.SearchFind;
            g.SearchCurrency = MkPortrait.SearchCurrency;
            g.SearchSort = MkPortrait.SearchSort;
            return g;
        }

        static void ChipRow(Transform parent, string[] labels, int active, float x, float y, float w, float h, float chipW, float step, Action<int> pick)
        {
            RectTransform view = UiKit.Node(parent, "Categories", x, y, w, h);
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
                chips[i] = UiKit.Nine(content, labels[i], i == active ? HudFrameSpec.Button.Yellow : HudFrameSpec.Button.Gray, HudFrameSpec.Button.Slice, step * i, 0, chipW, h);
                UiKit.Txt(chips[i].transform, "Label", labels[i], TextStyle.Heading(MarketSpec.Chips.FontSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, chipW, h);
                UiKit.Click(chips[i], () =>
                {
                    for (int j = 0; j < chips.Length; j++)
                        chips[j].sprite = UiKit.Sliced(j == k ? HudFrameSpec.Button.Yellow : HudFrameSpec.Button.Gray, HudFrameSpec.Button.Slice);
                    pick?.Invoke(k);
                });
            }
        }

        void MarketBuy(RectTransform page, HudState s)
        {
            string[] cats = new string[s.Market.Categories.Count];
            for (int i = 0; i < cats.Length; i++) cats[i] = s.Market.Categories[i].Name;
            if (cats.Length > 0)
            {
                Rect r = _marketGeo.Chips;
                ChipRow(page, cats, Mathf.Clamp(s.Market.CategoryIndex, 0, cats.Length - 1), r.x, r.y, r.width, r.height, MarketSpec.Chips.ChipW,
                    MarketSpec.Chips.Step, k => MarketAct(Hud.Market.Page(s, k, 1)));
            }
            MarketSearchRow(page, s);
            MarketList(page, s.Market.Items, _marketGeo.BuyTop, _marketGeo.BuyH, s.Market.Filtered ? MailMarketText.NoMatch : L.T("market.list.empty"));
            PageRow(page, s, false);
        }

        /// <summary>Ô tìm theo tên, nút "Tìm", nút lọc tiền xoay vòng Xu + Kim → Chỉ Xu → Chỉ Kim (chủ game bảo 18/12) và nút xếp xoay
        /// vòng Mới nhất → Giá tăng → Giá giảm (giá mỗi cái) của tab Mua. Game gốc không có (yêu cầu người dùng 03/12;
        /// docs/app/hud-windows.md#tìm-và-xếp-khác-game-gốc). Cả ba nút xin lại trang 1 của mục đang chọn; luật lọc, xếp ở server
        /// (game-server/docs/rules/market.md#tìm-và-xếp).</summary>
        void MarketSearchRow(RectTransform page, HudState s)
        {
            Rect fr = _marketGeo.SearchField;
            InputField query = Field(page, "SearchField", MailMarketText.SearchHint, Games.Core.Market.MarketMessages.QueryMax, fr.x, fr.y, fr.width, fr.height);
            query.text = s.Market.Draft ?? "";
            query.onValueChanged.AddListener(t => s.Market.Draft = t ?? ""); // chỉ Tìm, nút lọc tiền, nút xếp mới áp từ khoá: trang, mục, Làm mới giữ lọc đã áp
            void Go() => MarketAct(Hud.Market.Page(s, s.Market.CategoryIndex, 1));
            Rect b = _marketGeo.SearchFind;
            Button find = SkinBtn(page, MailMarketText.SearchButton, HudFrameSpec.Button.Blue, b.x, b.y, b.width, b.height, () =>
            {
                s.Market.Query = s.Market.Draft = query.text ?? "";
                Go();
            }, MarketSpec.Search.ButtonSize);
            find.gameObject.name = "SearchFind";
            UiKit.EnterSubmits(query, find);
            Rect c = _marketGeo.SearchCurrency;
            int currency = s.Market.CurrencyFilter;
            SkinBtn(page, MailMarketText.CurrencyFilter(currency), MarketCurrency.Valid(currency) ? HudFrameSpec.Button.Yellow : HudFrameSpec.Button.Gray,
                c.x, c.y, c.width, c.height, () =>
                {
                    s.Market.Query = s.Market.Draft = query.text ?? "";
                    s.Market.CurrencyFilter = MailMarketText.NextCurrencyFilter(currency);
                    Go();
                }, MarketSpec.Search.ButtonSize).gameObject.name = "SearchCurrency";
            Rect o = _marketGeo.SearchSort;
            int sort = Mathf.Clamp(s.Market.Sort, 0, MailMarketText.SortLabels.Count - 1);
            SkinBtn(page, MailMarketText.SortLabels[sort], sort == 0 ? HudFrameSpec.Button.Gray : HudFrameSpec.Button.Yellow, o.x, o.y, o.width, o.height, () =>
            {
                s.Market.Query = s.Market.Draft = query.text ?? "";
                s.Market.Sort = (sort + 1) % MailMarketText.SortLabels.Count;
                Go();
            }, MarketSpec.Search.ButtonSize).gameObject.name = "SearchSort";
        }

        /// <summary>"Trang p/N", mũi tên trang trước / sau và "Làm mới" (xin lại trang đang xem) của tab Mua hay Đang bán.</summary>
        void PageRow(RectTransform page, HudState s, bool selling)
        {
            int at = selling ? s.Market.SellingPage : s.Market.Page, pages = Mathf.Max(1, selling ? s.Market.SellingPages : s.Market.Pages);
            void Go(int p) => MarketAct(selling ? Hud.Market.SellingPage(s, p) : Hud.Market.Page(s, s.Market.CategoryIndex, p));
            UiKit.Txt(page, "PageNo", L.F("market.page.number", ("page", at), ("pages", pages)), TextStyle.Body(MarketSpec.Pages.NumberSize, GdxRed, TextAnchor.MiddleCenter), _marketGeo.Number);
            if (at > 1)
            {
                Image prev = UiKit.Img(page, "Prev", MarketSpec.Pages.Arrow, _marketGeo.Prev);
                UiKit.FlipX(prev.rectTransform);
                UiKit.Click(prev, () => Go(at - 1));
            }
            if (at < pages)
                UiKit.Click(UiKit.Img(page, "Next", MarketSpec.Pages.Arrow, _marketGeo.Next), () => Go(at + 1));
            Btn(page, L.T("common.button.refresh"), true, _marketGeo.Refresh, () => Go(at));
        }

        void MarketSell(RectTransform page, HudState s)
        {
            UiKit.Txt(page, "Prompt", L.T("market.sell.pick_prompt"), TextStyle.Body(MarketSpec.Sell.PromptSize, GroupInk, TextAnchor.MiddleLeft),
                MarketSpec.Sell.Prompt);
            Panel(page, "Bag", _marketGeo.Bag);
            const float cell = MarketSpec.Sell.Cell, step = MarketSpec.Sell.Step;
            int cols = _marketGeo.Cols;
            List<int> sellable = SellableSlots(s);
            if (sellable.Count == 0)
            {
                UiKit.Txt(page, "BagEmpty", L.T("market.sell.no_sellable"), TextStyle.Body(MarketSpec.List.EmptySize, Color.black, TextAnchor.MiddleCenter), _marketGeo.Bag);
                return;
            }
            RectTransform grid = SlotScroll(page, "BagGrid", MarketSpec.Sell.GridX, MarketSpec.Sell.GridY, _marketGeo.GridW, _marketGeo.GridH);
            int cells = SellCells(sellable.Count, cols, _marketGeo.GridH);
            ContentHeight(grid, Mathf.Max(_marketGeo.GridH, MarketSpec.Sell.GridTopPad + step * (cells / cols)));
            for (int i = 0; i < cells; i++)
            {
                float x = MarketSpec.Sell.GridPad + step * (i % cols), y = MarketSpec.Sell.GridTopPad + step * (i / cols);
                EmptySlot(grid, "Cell " + i, x, y, cell);
                if (i >= sellable.Count) continue;
                int slot = sellable[i];
                ItemSlot(grid, "Item " + slot, s.Items.Bag[slot], x, y, cell, () => SellInfo(s, slot));
            }
        }

        /// <summary>
        /// Chạm món ở tab Bán: bảng chi tiết món (chỉ số, dòng kích hệ) với nút Chọn mở hộp Rao bán, như game gốc
        /// (docs/app/events/14-npc.md CT1: "Chạm một món trong túi mở bảng chi tiết với nút Chọn").
        /// </summary>
        void SellInfo(HudState s, int slot)
        {
            ItemStack it = slot >= 0 && slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
            if (it == null) return;
            var buttons = new List<(string, Action)>
            {
                (L.T("common.button.choose"), () => { Host.ClosePopupNamed(ItemInfoWindow.PopupName); SellDialog(s, slot); }),
            };
            Host.ItemInfo(it, -1, slot, buttons);
        }

        /// <summary>
        /// Ô túi của các món rao bán được (không khoá), theo thứ tự túi. Khác game gốc (hiện cả túi, món khoá báo "Vật phẩm không thể rao
        /// bán!"): chủ game chọn 18/12, như túi của tab Gửi thư (<see cref="MailSendWindow.SendableSlots"/>).
        /// </summary>
        internal static List<int> SellableSlots(HudState s) => MailSendWindow.SendableSlots(s);

        /// <summary>Số ô vẽ ở tab Bán: đủ hàng cho mọi món, ô trống lấp kín khung cao <paramref name="height"/>.</summary>
        internal static int SellCells(int items, int cols, float height) =>
            cols * Mathf.Max(Mathf.FloorToInt((height - MarketSpec.Sell.GridTopPad) / MarketSpec.Sell.Step), (items + cols - 1) / cols);

        internal static int SellQuantity(int wanted, int stack) => Mathf.Max(1, Mathf.Min(Mathf.Max(1, stack), wanted));

        /// <summary>
        /// Ô túi lúc bấm Rao bán (<paramref name="now"/>) còn là món đã chọn lúc mở hộp (<paramref name="chosen"/>) và còn đủ số muốn bán.
        /// Online mỗi gói túi dựng lại ItemStack nên không so tham chiếu (như SmithPut) mà so món: mã, cấp cộng, phẩm, hệ, khoá, chỉ số,
        /// lỗ, sao và đá đã khảm.
        /// </summary>
        internal static bool SameSellItem(ItemStack chosen, ItemStack now, int quantity)
        {
            if (chosen == null || now == null) return false;
            if (now.ItemId != chosen.ItemId || now.Plus != chosen.Plus || now.Quality != chosen.Quality || now.Element != chosen.Element
                || now.Locked != chosen.Locked || now.Quantity < quantity || now.Stats.Count != chosen.Stats.Count) return false;
            for (int i = 0; i < now.Stats.Count; i++)
                if (now.Stats[i].Key != chosen.Stats[i].Key || now.Stats[i].Value != chosen.Stats[i].Value) return false;
            return GemSpec.SameGems(now, chosen);
        }

        /// <summary>Khoảng giá của tiền <paramref name="currency"/> theo luật server (<see cref="MarketState"/>); max 0 = chưa biết.</summary>
        internal static (long min, long max) SellRange(MarketState m, int currency) =>
            currency == MarketCurrency.Kim ? (m.KimMinPrice, m.KimMaxPrice) : (m.MinPrice, m.MaxPrice);

        /// <summary>Tiền dùng ở hộp Đăng bán: Kim chỉ khi server bật bán bằng Kim và người chơi đã chọn, còn lại Xu.</summary>
        internal static int SellCurrencyOf(MarketState m) =>
            m.KimEnabled && m.SellCurrency == MarketCurrency.Kim ? MarketCurrency.Kim : MarketCurrency.Xu;

        /// <summary>Kiểm giá trên máy trước khi gửi (server kiểm lại): "" khi được, không thì câu báo như MarketError::BadPrice.</summary>
        internal static string CheckSellPrice(MarketState m, int currency, long price)
        {
            (long min, long max) = SellRange(m, currency);
            return MarketCurrency.InRange(price, min, max) ? "" : MailMarketText.BadPrice(Math.Max(1, min), max, currency);
        }

        void SellDialog(HudState s, int slot, int keepQuantity = 1, string keepPrice = "")
        {
            ItemStack it = slot >= 0 && slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
            if (CurrentRoot == null || it == null) return;
            ItemDef d = Items.Get(it.ItemId);
            int stack = it.Quantity, quantity = 1;
            // Chép món lúc mở hộp: lúc bấm Rao bán so lại với ô túi (chợ không vẽ lại khi hộp mở, túi vẫn đổi theo server).
            ItemStack chosen = it.Clone();
            _sell.CloseIn(CurrentRoot);
            Image block = UiKit.Image("SellDialog", CurrentRoot, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            _sell.Track(go);
            go.AddComponent<UiModal>();
            void CloseDialog() => UnityEngine.Object.Destroy(go);

            // Bán bằng Kim (khác game gốc, chủ game chọn 13/12): hàng chọn Xu/Kim chỉ khi server bật; đổi tiền thì dựng lại hộp, giữ số lượng, giá.
            bool choose = s.Market.KimEnabled;
            int currency = SellCurrencyOf(s.Market);
            (long minPrice, long maxPrice) = SellRange(s.Market, currency);
            float lh = SellSpec.LabelSize * SellSpec.LineScale;
            string fee = s.Market.ListFee >= 0 ? SellSpec.Fee + Dots(s.Market.ListFee) + SellSpec.FeeMid + s.Market.ListHours + SellSpec.FeeEnd : "";
            float feeTop = fee.Length > 0 ? SellSpec.FeeTop : 0, feeH = fee.Length > 0 ? lh : 0;
            float noteH = string.IsNullOrEmpty(s.Market.SellNote) ? 0 : SellSpec.NoteSize * SellSpec.LineScale;
            string kimNote = currency == MarketCurrency.Kim ? MailMarketText.KimFeeLine(s.Market.KimFeePercent, Math.Max(1, minPrice), maxPrice) : "";
            float kimH = kimNote.Length > 0 ? SellSpec.KimNoteTop + SellSpec.NoteSize * SellSpec.LineScale : 0;
            // Chồng 1 cái: hàng Số lượng ẩn (vẫn giữ chỗ như trước), hàng chọn tiền nằm vào chỗ đó; chồng nhiều: thêm một hàng dưới Số lượng.
            float curH = choose && stack > 1 ? SellSpec.RowH + SellSpec.CurrencyTop : 0;
            float y1 = SellSpec.ItemTop, y2 = y1 + SellSpec.ItemSize + SellSpec.RowTop, yc = y2 + SellSpec.RowH + SellSpec.CurrencyTop;
            float y3 = y2 + SellSpec.RowH + curH + SellSpec.PriceLabelTop;
            float y4 = y3 + lh + SellSpec.PriceTop, y5 = y4 + SellSpec.PriceH + feeTop, y6 = y5 + feeH + SellSpec.NoteTop;
            float y7 = y6 + noteH + kimH + SellSpec.ButtonsTop, contentH = y7 + SellSpec.ButtonH;
            float w = SellSpec.ContentW + SellSpec.PadX * 2, h = SellSpec.PadTop + contentH + SellSpec.BottomRow + SellSpec.PadBottom;
            float fx = (HudStageSpec.Width - w) / 2, fy = (HudStageSpec.Height - h) / 2;
            if (StageMode.Portrait)
            {
                // Khi dọc toạ độ Edge.TL là stage dọc thật: cùng cách đặt giữa như ngang, theo stage thật (com.g.e.sqee dọc chưa có ảnh máy).
                (int sw, int sh) = StageSize.Current();
                fx = (sw - w) / 2;
                fy = (sh - h) / 2;
            }
            Image frame = UiKit.Nine(block.transform, "Frame", HudFrameSpec.Dialog.Frame, HudFrameSpec.Dialog.FrameSlice, fx, fy, w, h);
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            Corners(f, w, h);
            const float plateW = HudFrameSpec.Dialog.PlateW, plateH = HudFrameSpec.Dialog.PlateH;
            Image plate = UiKit.Nine(f, "TitlePlate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, (w - plateW) / 2, HudFrameSpec.Dialog.PlateTop, plateW, plateH);
            UiKit.Txt(plate.transform, "Title", SellSpec.Title, TextStyle.Heading(HudFrameSpec.Dialog.TitleSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, plateW, plateH);
            UiKit.Click(UiKit.Img(f, "Close", HudFrameSpec.Dialog.Close, w - HudFrameSpec.Dialog.CloseSize, 0, HudFrameSpec.Dialog.CloseSize, HudFrameSpec.Dialog.CloseSize),
                CloseDialog);
            RectTransform c = UiKit.Node(f, "Content", SellSpec.PadX, SellSpec.PadTop, SellSpec.ContentW, contentH);

            EmptySlot(c, "Slot", 0, y1, SellSpec.ItemSize);
            ItemSlot(c, "Item", it, 0, y1, SellSpec.ItemSize, null);
            UiKit.Txt(c, "Name", GemSpec.Title(it.ItemId, d?.name ?? it.ItemId.ToString(), it.Plus), TextStyle.Heading(SellSpec.LabelSize, Ink, TextAnchor.MiddleLeft),
                SellSpec.ItemSize + SellSpec.ItemGap, y1, SellSpec.NameW, SellSpec.ItemSize);

            RectTransform row = UiKit.Node(c, "QuantityRow", 0, y2, SellSpec.ContentW, SellSpec.RowH);
            float fixedW = SellSpec.StepW * 2 + SellSpec.FieldPad * 2 + SellSpec.FieldW + SellSpec.MaxPad + SellSpec.MaxW;
            float labelW = SellSpec.ContentW - fixedW;
            UiKit.Txt(row, "QuantityLabel", SellSpec.Quantity, TextStyle.Heading(SellSpec.LabelSize, Ink, TextAnchor.MiddleLeft), 0, 0, labelW, SellSpec.RowH);
            InputField count = Field(row, "Quantity", "", stack.ToString().Length, labelW + SellSpec.StepW + SellSpec.FieldPad, 0, SellSpec.FieldW, SellSpec.RowH);
            count.textComponent.alignment = TextAnchor.MiddleCenter;
            count.textComponent.fontSize = Mathf.RoundToInt(SellSpec.FieldSize * HudStageSpec.Scale);
            count.contentType = InputField.ContentType.IntegerNumber;
            void SetQuantity(int n)
            {
                quantity = SellQuantity(n, stack);
                count.text = quantity.ToString();
            }
            SetQuantity(keepQuantity);
            count.onEndEdit.AddListener(t => SetQuantity(int.TryParse(t, out int n) ? n : quantity));
            SkinBtn(row, SellSpec.Minus, HudFrameSpec.Button.Blue, labelW, 0, SellSpec.StepW, SellSpec.RowH, () => SetQuantity(quantity - 1), SellSpec.ButtonSize);
            float plusX = labelW + SellSpec.StepW + SellSpec.FieldPad * 2 + SellSpec.FieldW;
            SkinBtn(row, SellSpec.Plus, HudFrameSpec.Button.Blue, plusX, 0, SellSpec.StepW, SellSpec.RowH, () => SetQuantity(quantity + 1), SellSpec.ButtonSize);
            SkinBtn(row, SellSpec.Max, HudFrameSpec.Button.Blue, plusX + SellSpec.StepW + SellSpec.MaxPad, 0, SellSpec.MaxW, SellSpec.RowH, () => SetQuantity(stack),
                SellSpec.ButtonSize);
            row.gameObject.SetActive(stack > 1);

            InputField price = null;
            if (choose)
            {
                RectTransform cur = UiKit.Node(c, "CurrencyRow", 0, stack > 1 ? yc : y2, SellSpec.ContentW, SellSpec.RowH);
                UiKit.Txt(cur, "CurrencyLabel", SellSpec.Currency, TextStyle.Heading(SellSpec.LabelSize, Ink, TextAnchor.MiddleLeft), 0, 0, labelW, SellSpec.RowH);
                void Pick(int next)
                {
                    if (next == currency) return;
                    s.Market.SellCurrency = next;
                    SellDialog(s, slot, quantity, price != null ? price.text : "");
                }
                float cx = labelW;
                foreach (int option in new[] { MarketCurrency.Xu, MarketCurrency.Kim })
                {
                    SkinBtn(cur, MailMarketText.CurrencyName(option), option == currency ? HudFrameSpec.Button.Yellow : HudFrameSpec.Button.Gray, cx, 0,
                        SellSpec.CurrencyW, SellSpec.RowH, () => Pick(option), SellSpec.ButtonSize);
                    cx += SellSpec.CurrencyW + SellSpec.CurrencyGap;
                }
            }
            UiKit.Txt(c, "PriceLabel", SellSpec.Price(MailMarketText.CurrencyName(currency)), TextStyle.Heading(SellSpec.LabelSize, Ink, TextAnchor.MiddleLeft), 0, y3, SellSpec.ContentW, lh);
            price = Field(c, "Price", SellSpec.PriceHint, maxPrice > 0 ? MarketCurrency.Digits(maxPrice) : SellSpec.PriceMaxLength, 0, y4, SellSpec.ContentW, SellSpec.PriceH);
            price.textComponent.fontSize = Mathf.RoundToInt(SellSpec.FieldSize * HudStageSpec.Scale);
            price.contentType = InputField.ContentType.IntegerNumber;
            if (!string.IsNullOrEmpty(keepPrice)) price.text = keepPrice.Length > price.characterLimit && price.characterLimit > 0 ? keepPrice.Substring(0, price.characterLimit) : keepPrice;
            if (fee.Length > 0) UiKit.Txt(c, "Fee", fee, TextStyle.Heading(SellSpec.LabelSize, UiColor.Of(SellSpec.FeeInk), TextAnchor.MiddleLeft).Wrapped(), 0, y5, SellSpec.ContentW, feeH);
            if (noteH > 0)
                UiKit.Txt(c, "Note", s.Market.SellNote, TextStyle.Body(SellSpec.NoteSize, UiColor.Of(SellSpec.NoteInk), TextAnchor.MiddleLeft).Wrapped(), 0, y6, SellSpec.ContentW, noteH);
            if (kimH > 0)
                UiKit.Txt(c, "KimNote", kimNote, TextStyle.Body(SellSpec.NoteSize, UiColor.Of(SellSpec.FeeInk), TextAnchor.MiddleLeft).Wrapped(), 0,
                    y6 + noteH + SellSpec.KimNoteTop, SellSpec.ContentW, kimH - SellSpec.KimNoteTop);

            float bx = (SellSpec.ContentW - SellSpec.ButtonW * 2 - SellSpec.ButtonGap) / 2;
            Button sell = SkinBtn(c, SellSpec.Sell, HudFrameSpec.Button.Yellow, bx, y7, SellSpec.ButtonW, SellSpec.ButtonH, () =>
            {
                if (!long.TryParse(price.text, out long value) || value < 1) return;
                string bad = CheckSellPrice(s.Market, currency, value);
                if (bad.Length > 0)
                {
                    HudToast(bad);
                    return;
                }
                ItemStack now = slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
                if (!SameSellItem(chosen, now, quantity))
                {
                    CloseDialog();
                    HudToast(L.T("craft.error.item_changed")); // "Vật phẩm đã thay đổi, vui lòng chọn lại."
                    return;
                }
                string msg = Hud.Market.Sell(s, slot, quantity, value, currency);
                CloseDialog();
                MarketAct(msg);
            }, SellSpec.ButtonSize);
            UiKit.EnterSubmits(count, sell);
            UiKit.EnterSubmits(price, sell);
            SkinBtn(c, SellSpec.Cancel, HudFrameSpec.Button.Gray, bx + SellSpec.ButtonW + SellSpec.ButtonGap, y7, SellSpec.ButtonW, SellSpec.ButtonH, CloseDialog,
                SellSpec.ButtonSize);
        }

        void MarketSelling(RectTransform page, HudState s)
        {
            MarketList(page, s.Market.Selling, MarketSpec.SellingTop, _marketGeo.SellingH, L.T("market.selling.empty"), true);
            PageRow(page, s, true);
        }

        /// <summary>Chạm một món: bảng chi tiết với nút Mua (tab Mua) hay Gia hạn, Thu hồi (Đang bán), hỏi lại như game gốc
        /// (docs/app/events/14-npc.md: Mua, Thu hồi; câu Gia hạn là của project).</summary>
        void MarketDetail(MarketState.MarketItem it, bool mine)
        {
            HudState s = Hud.State;
            var buttons = new List<(string label, Action act)>();
            if (mine)
            {
                buttons.Add((L.T("market.button.extend"), () => UiKit.Ask(CurrentRoot,
                    MailMarketText.ExtendAsk(it.Name, Math.Max(0, s.Market.ListFee), s.Market.ListHours > 0 ? s.Market.ListHours : 24),
                    () => MarketAct(Hud.Market.Extend(s, it)), null)));
                buttons.Add((L.T("market.button.cancel"), () => AskCancel(it)));
            }
            else
                buttons.Add((L.T("market.button.buy"), () => UiKit.Ask(CurrentRoot, MailMarketText.BuyAsk(it.Name, it.Price, it.Currency), () => MarketAct(Hud.Market.Buy(s, it)), null)));
            MarketInfo(it, buttons);
        }

        // docs/app/hud-windows.md#bảng-chi-tiết-món-chợ-trời-comgasqb
        void MarketInfo(MarketState.MarketItem it, List<(string label, Action act)> buttons)
        {
            if (CurrentRoot == null || it == null) return;
            CharacterRecord c = Hud.Character;
            ItemStack stack = OfflineMailMarket.Stack(it);
            ItemDef d = Items.Get(it.ItemId) ?? new ItemDef { id = it.ItemId, name = it.Name };
            const float ih = HudItemInfoSpec.IH, left = HudItemInfoSpec.Left;
            (GameObject popup, RectTransform f, RectTransform b, float w) = Host.DetailShell(InfoPopupName, ih);
            float cw = w - HudItemInfoSpec.FrameW - 2 * left;
            const float cell = MarketSpec.Detail.Cell;
            EmptySlot(b, "IconFrame", left, left, cell);
            ItemSlot(b, "Icon", stack, left, left, cell, null);
            float nx = cell + MarketSpec.Detail.NameGap;
            int element = ItemSlotRules.Element(it.Element, d.elementBits);
            if (element >= 1)
            {
                const float es = MarketSpec.Detail.ElementSize;
                Image el = UiKit.Img(b, "Element", HudCommonSpec.Elements, left + nx, left + (int)(cell - es) / 2, es, es);
                if (HudArt.Current != null && HudArt.Current.Cell(HudCommonSpec.Elements, HudCommonSpec.ElementCells, ItemSlotRules.ElementCell(element)) is Sprite cellSprite)
                    el.sprite = cellSprite;
                nx += es;
            }
            bool quality = ItemSlotRules.HasQuality(d.type, it.Quality);
            Text name = UiKit.Txt(b, "Name", GemSpec.Title(it.ItemId, string.IsNullOrEmpty(it.Name) ? d.name : it.Name, it.Plus), TextStyle.Body(MarketSpec.Detail.NameSize, quality ? QualityOf(it.Quality) : Ink, TextAnchor.UpperLeft).Wrapped(), left + nx, left, cw - nx, cell);
            int nameLines = WrappedLines(name, cw - nx);
            float nameH = nameLines * MarketSpec.Detail.NameLine;
            UiKit.Put(name.rectTransform, left + nx, left + (int)(cell - nameH) / 2, cw - nx, nameH);
            name.lineSpacing = MarketSpec.Detail.NameLine / (MarketSpec.Detail.NameSize * HudCommonSpec.LineFactor);
            float sepY = left + cell + MarketSpec.Detail.SepGap;
            Image sep = UiKit.Image("Line", b, SqbPale);
            sep.raycastTarget = false;
            UiKit.Put(sep.rectTransform, left, sepY, cw, MarketSpec.Detail.SepH);

            bool seller = !string.IsNullOrEmpty(it.Seller?.Trim());
            int rows = seller ? 3 : 2;
            const float step = MarketSpec.Detail.Line + MarketSpec.Detail.LineGap, pad = MarketSpec.Detail.BoxPad;
            float boxTop = sepY + MarketSpec.Detail.SepH + MarketSpec.Detail.BoxGap;
            float boxH = rows * step + pad + MarketSpec.Detail.BoxBottom;
            Card(b, "MarketBox", HudCommonSpec.RowCard, left, boxTop, cw, boxH);
            float vx = left + pad + MarketSpec.Detail.LabelW;
            void Row(int n, string value, Color color, float valueW)
            {
                float y = boxTop + pad + step * n;
                UiKit.Txt(b, "Label " + n, MarketSpec.Detail.Labels[n], TextStyle.Body(MarketSpec.Detail.LineSize, SqbGray, TextAnchor.MiddleLeft), left + pad, y, cw,
                    MarketSpec.Detail.Line);
                Text v = UiKit.Txt(b, "Value " + n, value, TextStyle.Body(MarketSpec.Detail.LineSize, color, TextAnchor.MiddleLeft), vx, y, valueW, MarketSpec.Detail.Line);
                if (n != 0) return;
                Vector2 coin = MarketSpec.Detail.Coin;
                float top = y + (int)((MarketSpec.Detail.Line + coin.y) / 2) - coin.y;
                UiKit.Img(b, "Coin", CoinOf(it.Currency), vx + TextWidth(v) + MarketSpec.Detail.CoinGap, top, coin.x, coin.y);
            }
            Row(0, Dots(it.Price), GdxRed, cw);
            bool expired = string.IsNullOrEmpty(it.TimeLeft);
            Row(1, expired ? MarketSpec.Detail.Expired : it.TimeLeft, expired ? GdxRed : SqbOrange, cw);
            if (seller)
                Row(2, it.Seller, c != null && it.Seller == c.name ? SqbTeal : GroupInk, cw - 2 * pad - MarketSpec.Detail.LabelW);

            float cy = boxTop + boxH + MarketSpec.Detail.BoxAfter;
            const float lh = MarketSpec.Detail.Line;
            void Line(string nm, string text, Color color)
            {
                UiKit.Txt(b, nm, text, TextStyle.Body(MarketSpec.Detail.LineSize, color, TextAnchor.MiddleLeft), left, cy, cw, lh);
                cy += lh;
            }
            if (quality)
            {
                Text t = UiKit.Txt(b, "Quality", L.T("item.info.quality"), TextStyle.Body(MarketSpec.Detail.LineSize, TextInk, TextAnchor.MiddleLeft), left, cy, HudItemInfoSpec.QualityW, lh);
                UiKit.Txt(b, "QualityName", ItemSpec.Quality.Names[(int)it.Quality], TextStyle.Body(MarketSpec.Detail.LineSize, QualityOf(it.Quality), TextAnchor.MiddleLeft), left + TextWidth(t), cy, HudItemInfoSpec.QualityW, lh);
                cy += lh;
            }
            Line("Level", L.F("item.info.level", ("level", d.level)), c != null && c.level < d.level ? GdxRed : TextInk);
            int maxDurability = stack.MaxDurabilityOf(d);
            if (maxDurability >= 1)
                Line("Durability", L.F("item.info.durability", ("now", stack.Durability), ("max", maxDurability)),
                    stack.Durability * 100 / maxDurability < HudItemInfoSpec.RepairWarnPercent ? GdxRed : TextInk);
            foreach (KeyValuePair<int, int> st in stack.Stats) Line("Stat", Items.StatText(st.Key, st.Value), StatInk);
            if (d.description.Length > 0)
            {
                Text desc = UiKit.Txt(b, "Desc", d.description, TextStyle.Body(MarketSpec.Detail.LineSize, TextInk, TextAnchor.UpperLeft).Wrapped(), left, cy, cw, HudItemInfoSpec.DescH);
                cy += lh * Mathf.Max(1, WrappedLines(desc, cw));
            }
            int myGender = c != null && c.appearance != null && c.appearance.gender == 1 ? 1 : 0;
            if (d.gender <= 1 && d.gender != myGender) Line("Gender", d.gender == 0 ? L.T("item.info.gender_male") : L.T("item.info.gender_female"), GdxRed);
            // "Cần N búa để sửa chữa" chỉ khi món đã mòn; món không sửa được thì luôn báo.
            if (maxDurability > 0 && (d.hammers < 1 || stack.Durability < maxDurability)) Line("Repair", ItemSlotRules.RepairLine(d.hammers), GdxRed);
            ScrollBody(b, cy, ih);
            ButtonRow(f, w, HudItemInfoSpec.IY + ih + HudItemInfoSpec.ButtonsTop, buttons);
        }

        /// <summary>Icon tiền của giá: đồng Kim (<see cref="HudCommonSpec.Gold"/>) cho tin bán bằng Kim, còn lại đồng Xu.</summary>
        internal static string CoinOf(int currency) => currency == MarketCurrency.Kim ? HudCommonSpec.Gold : HudCommonSpec.Xu;

        void AskCancel(MarketState.MarketItem it) =>
            UiKit.Ask(CurrentRoot, MailMarketText.CancelAsk(it.Name), () => MarketAct(Hud.Market.Cancel(Hud.State, it)), null);

        /// <summary>Tên người bán ở góc dưới phải thẻ, từ <paramref name="left"/> tới <paramref name="right"/>; tên mình màu như khung chi tiết.</summary>
        void SellerName(Transform row, string seller, float left, float right)
        {
            if (string.IsNullOrWhiteSpace(seller) || right - left <= 0) return;
            CharacterRecord c = Hud.Character;
            Color ink = c != null && seller == c.name ? SqbTeal : GroupInk;
            Text t = UiKit.Txt(row, "Seller", "", TextStyle.Body(MarketSpec.List.SellerSize, ink, TextAnchor.MiddleRight), left, MarketSpec.List.SellerY, right - left,
                MarketSpec.List.SellerH);
            t.text = HudLogic.Ellipsize(seller, s => UiKit.TextWidth(t, s), right - left, MarketSpec.List.SellerEllipsis);
        }

        void MarketList(RectTransform page, List<MarketState.MarketItem> items, float top, float h, string emptyText, bool mine = false)
        {
            const float x = MarketSpec.List.X;
            float w = _marketGeo.W;
            int cols = _marketGeo.Columns;
            Panel(page, "List", x, top, w, h);
            RectTransform rows = Scroll(page, "Rows", x, top, w, h, out ScrollRect listScroll);
            VBar(listScroll, w, h);
            listScroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
            if (items.Count == 0) UiKit.Txt(page, "Empty", emptyText, TextStyle.Body(MarketSpec.List.EmptySize, Color.black, TextAnchor.MiddleCenter), x, top, w, h);
            for (int i = 0; i < items.Count; i++)
            {
                MarketState.MarketItem it = items[i];
                Image row = Card(rows, "Item " + i, HudCommonSpec.RowCard, i % cols == 0 ? _marketGeo.LeftX : _marketGeo.RightX,
                    MarketSpec.List.Top + MarketSpec.List.Step * (i / cols), _marketGeo.CardW, MarketSpec.List.CardH);
                ItemCell(row.transform, "Cell", it.Icon, it.Name, it.Quantity, Items.Get(it.ItemId)?.Stackable ?? false, false, MarketSpec.List.CellX,
                    MarketSpec.List.CellY, MarketSpec.List.CellSize, GemSpec.UpgradePlus(it.ItemId, it.Plus), SlotFx.Phase(it.Uuid, it));
                UiKit.Txt(row.transform, "Name", GemSpec.Title(it.ItemId, it.Name, it.Plus), TextStyle.Body(MarketSpec.List.TextSize, Ink, TextAnchor.MiddleLeft), MarketSpec.List.Name);
                Text price = UiKit.Txt(row.transform, "Price", L.F("market.list.price", ("price", Dots(it.Price))), TextStyle.Body(MarketSpec.List.TextSize, GdxRed, TextAnchor.MiddleLeft),
                    MarketSpec.List.Price);
                float coinX = MarketSpec.List.Price.x + TextWidth(price) + MarketSpec.List.XuGap;
                UiKit.Img(row.transform, it.Currency == MarketCurrency.Kim ? "Kim" : "Xu", CoinOf(it.Currency), coinX,
                    MarketSpec.List.XuY, MarketSpec.List.XuW, MarketSpec.List.XuH);
                string time = mine && string.IsNullOrEmpty(it.TimeLeft) ? L.T("market.list.expired") : it.TimeLeft;
                Rect tr = MarketSpec.List.Time, wr = MarketSpec.List.Withdraw;
                // Tab Đang bán: món nào cũng của mình và góc đó là nút Rút về, nên chỉ ghi tên người bán ở tab Mua.
                if (!mine) SellerName(row.transform, it.Seller, coinX + MarketSpec.List.XuW + MarketSpec.List.SellerGap, tr.x + _marketGeo.Shift + tr.width);
                UiKit.Txt(row.transform, "Time", time, TextStyle.Body(MarketSpec.List.TextSize, SqbOrange, TextAnchor.MiddleRight), tr.x + _marketGeo.Shift, tr.y, tr.width, tr.height);
                if (mine) Btn(row.transform, L.T("market.button.withdraw"), false, wr.x + _marketGeo.Shift, wr.y, wr.width, wr.height, () => AskCancel(it));
                UiKit.Click(row, () => MarketDetail(it, mine));
            }
            ContentHeight(rows, Mathf.Max(h, MarketSpec.List.ContentPad + MarketSpec.List.Step * ((items.Count + cols - 1) / cols)));
        }
    }
}
