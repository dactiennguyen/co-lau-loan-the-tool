using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Shop;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using AskSpec = Games.UI.Specs.HudShopSpec.Ask;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>
    /// Mua ở cửa hàng NPC: (cửa hàng, dòng, số lượng) → null khi đã gửi server (cửa sổ hiện hộp chờ tới khi có Notice), hay
    /// lời để hiện (Offline: kết quả; Online: mất kết nối).
    /// </summary>
    public delegate string ShopBuy(ShopTab tab, ShopRow row, int quantity);

    /// <summary>
    /// Cửa sổ cửa hàng NPC theo <c>com.g.e.sqhr</c> (1.2.0 <c>com.g.e.sqhw</c>), hộp số lượng <c>com.g.e.sqhz</c>
    /// (captures/evidence-shop-0212/README.md). Một cửa sổ hiện một cửa hàng (một bảng <c>s2c/1190</c> của game gốc).
    /// </summary>
    sealed class ShopWindow : HudWindowBase
    {
        ShopList _shopList;
        int _shopTab = -1;
        ShopBuy _shopBuy;
        /// <summary>Hộp số lượng mua (<see cref="ShopAsk"/>) đang dựng trong gốc cửa hàng.</summary>
        readonly HudPopup _ask = new HudPopup();
        /// <summary>
        /// Ô cửa hàng của dòng đang chọn (null khi chưa chọn; ô 0 là ô thật của cửa hàng game gốc): gói Shop mới của cùng cửa hàng
        /// (sau khi mua) giữ dòng này.
        /// </summary>
        uint? _pickSlot;

        /// <summary>Dòng đang chọn của lần vẽ gần nhất, −1 khi chưa chọn (test).</summary>
        internal int Picked { get; private set; } = -1;

        public ShopWindow(HudWindows host) : base(host) { }

        /// <summary>Mã cửa hàng đang mở, −1 khi cửa sổ cửa hàng đóng.</summary>
        internal int ShopOpen => Current == "Shop" ? _shopTab : -1;

        /// <summary>Mã NPC của cửa hàng đang mở, 0 khi đóng.</summary>
        internal uint ShopNpc => Current == "Shop" && _shopList != null ? _shopList.Npc : 0;

        /// <summary>Mở (hay vẽ lại với gói mới) cửa hàng <paramref name="tabId"/> của <paramref name="list"/>; <paramref name="pick"/>: dòng chọn sẵn.</summary>
        public void Open(ShopList list, int tabId, ShopBuy buy, int pick = -1)
        {
            bool refresh = Current == "Shop" && _shopList != null && list != null && _shopList.Npc == list.Npc && _shopTab == tabId;
            if (!refresh) _pickSlot = null;
            _shopList = list;
            _shopTab = tabId;
            _shopBuy = buy;
            ShopTab tab = list?.Find(tabId) ?? (list != null && list.Shops.Count > 0 ? list.Shops[0] : null);
            if (tab != null) _shopTab = tab.Id;
            HudState s = Hud.State;
            (int sw, int sh) = StageSize.Current();
            ShopGeo g = ShopLayout(sw, sh);
            Rect fr = g.Frame;
            // Dialog() đặt khung theo Edge.C (khung thiết kế 1068 × 500 ở giữa màn): đổi từ toạ độ sân khấu thật.
            Rect design = new Rect(fr.x - (sw - HudStageSpec.Width) / 2f, fr.y - (sh - HudStageSpec.Height) / 2f, fr.width, fr.height);
            RectTransform c = Dialog("Shop", ShopRules.Title(tab), design);
            Transform block = c.parent.parent;
            Image dim = UiKit.Nine(block, "Dim", HudShopSpec.Dim, HudShopSpec.DimSlice, 0, 0, sw, sh);
            UiKit.Stretch(dim.rectTransform);
            dim.raycastTarget = false;
            dim.transform.SetAsFirstSibling();

            // Ngang: lưới và ô thông tin cùng hàng; dọc: hai ô rộng 360 chồng nhau (HudShopSpec.Portrait).
            float gw = g.GridW, paneH = g.PaneH;
            float infoX = g.InfoX, infoY = g.InfoY, infoW = g.InfoW;
            Panel(c, "GridPane", HudShopSpec.PadX, HudShopSpec.PadTop, gw, paneH);
            Panel(c, "InfoPane", infoX, infoY, infoW, paneH);
            float viewW = gw - 2 * HudShopSpec.PaneInset, viewH = paneH - 2 * HudShopSpec.PaneInset;
            RectTransform grid = Scroll(c, "Grid", HudShopSpec.PadX + HudShopSpec.PaneInset, HudShopSpec.PadTop + HudShopSpec.PaneInset, viewW, viewH, out _);
            RectTransform info = UiKit.Node(c, "Info", infoX + HudShopSpec.InfoInset, infoY + HudShopSpec.InfoInset, infoW - 2 * HudShopSpec.InfoInset, paneH - 2 * HudShopSpec.InfoInset);

            List<ShopRow> rows = tab != null ? tab.Rows : new List<ShopRow>();
            if (pick < 0 && _pickSlot.HasValue) pick = rows.FindIndex(r => r.Slot == _pickSlot.Value);
            int cols = g.Columns;
            float gx = HudShopSpec.GridPadX, gy = HudShopSpec.GridTop - HudShopSpec.PaneInset;
            ContentHeight(grid, Mathf.Max(viewH, gy + HudShopSpec.Step * ((rows.Count + cols - 1) / cols)));
            var focus = BagDialog.FocusCorners.Make(grid);
            focus.gameObject.SetActive(false);
            int picked = -1;
            Picked = -1;

            void Select(int i)
            {
                picked = i;
                Picked = i;
                _pickSlot = rows[i].Slot;
                focus.gameObject.SetActive(true);
                focus.transform.SetAsLastSibling();
                focus.At(gx + HudShopSpec.Step * (i % cols), gy + HudShopSpec.Step * (i / cols));
                ShopInfo(info, tab, rows[i], infoW);
            }

            for (int i = 0; i < rows.Count; i++)
            {
                ShopRow row = rows[i];
                Items?.Remember((int)row.ItemId, row.Name, false);
                int k = i;
                // Ô có giới hạn tuần vẽ "z/A" / "Hết" thay số lượng (com.mh.t.sqt.a 0x1f72660); món mua bằng Xu khóa hay vật phẩm về
                // túi bị khoá: ổ khoá lock2 góc trên-trái (ảnh máy shop5.png, cua-hang-loi-dai.png).
                var stack = new ItemStack { ItemId = (int)row.ItemId, Quantity = ShopRules.Weekly(row) ? 0 : 1, Locked = ShopRules.BuysLocked(row) };
                Image cell = ItemSlot(grid, "Row " + row.Slot, stack, gx + HudShopSpec.Step * (i % cols), gy + HudShopSpec.Step * (i / cols), HudShopSpec.Cell, () => Select(k));
                ShopWeekly(cell, row);
            }
            if (pick >= 0 && pick < rows.Count) Select(pick);
            else UiKit.Txt(info, "Placeholder", ShopSpec.Placeholder, TextStyle.Body(HudShopSpec.PlaceholderSize, Color.black, TextAnchor.MiddleCenter).Wrapped(), 0, 0,
                infoW - 2 * HudShopSpec.InfoInset, paneH - 2 * HudShopSpec.InfoInset);

            Btn(c, ShopSpec.Buy, true, fr.width - HudShopSpec.BuyRight - HudShopSpec.BuyW, fr.height - HudShopSpec.BuyBottom - HudShopSpec.BuyH, HudShopSpec.BuyW, HudShopSpec.BuyH, () =>
            {
                if (picked < 0 || picked >= rows.Count || tab == null) return;
                ShopRow row = rows[picked];
                // sqhw.i17 0x2dfffc4: dòng hết lượt tuần chỉ báo, không mua.
                if (ShopRules.SoldOut(row))
                {
                    HudToast(ShopSpec.WeeklyLimit);
                    return;
                }
                ItemDef d = Items?.Get((int)row.ItemId);
                int stack = d?.stack ?? 1;
                if (!ShopRules.AsksQuantity(stack)) ShopSend(tab, row, 1);
                else
                {
                    long money = ShopRules.Money(row.Currency, s.Money.Xu, s.Money.XuLock, s.Money.Luong, ShopRules.PayCount(s.Items.Bag, (int)tab.PayItem));
                    ShopAsk(tab, row, d?.name ?? row.Name, ShopRules.MaxQuantity(row, stack, money));
                }
            });

            var live = c.gameObject.AddComponent<ShopMoneyLive>();
            float moneyW = g.MoneyW, moneyStep = g.MoneyStep;
            float moneyY = g.MoneyY;
            if (tab != null && tab.PayItem != 0)
            {
                // Cửa hàng trả bằng vật phẩm: một ô ở chỗ ô Xu, rộng như ô ngang cả ở màn dọc (sqhw.draw 0x2df6960 → sqdr.a(Batch, sqh.bZ,
                // số trong túi, x, y), HudShopSpec.TokenItem).
                int pay = (int)tab.PayItem;
                live.Sources = new Func<long>[] { () => ShopRules.PayCount(s.Items.Bag, pay) };
                live.Values = new[] { ShopMoneyBox(c, 0, HudShopSpec.MoneyX, moneyY, HudShopSpec.MoneyW, tab, ShopCurrency.Item) };
            }
            else
            {
                live.Sources = new Func<long>[] { () => s.Money.Xu, () => s.Money.XuLock, () => s.Money.Luong };
                live.Values = new Text[3];
                ShopCurrency[] kinds = { ShopCurrency.Xu, ShopCurrency.XuLock, ShopCurrency.Luong };
                for (int i = 0; i < kinds.Length; i++)
                    live.Values[i] = ShopMoneyBox(c, i, HudShopSpec.MoneyX + moneyStep * i, moneyY, moneyW, tab, kinds[i]);
            }
            live.Refresh();
        }

        /// <summary>Một ô của hàng tiền (<c>com.g.v.sqdr</c>): nền box_money, icon ở x + 6 giữa theo chiều cao, số regular16 đen.</summary>
        static Text ShopMoneyBox(RectTransform c, int i, float x, float y, float w, ShopTab tab, ShopCurrency kind)
        {
            Image box = UiKit.Nine(c, "Money " + i, HudCommonSpec.MoneyBox, HudCommonSpec.MoneyBoxSlice, x, y, w, HudShopSpec.MoneyH);
            Vector2 sz = CoinSize(kind, tab);
            ShopCoinImage(box.transform, "Icon", kind, tab, HudShopSpec.MoneyIconX, (HudShopSpec.MoneyH - sz.y) / 2);
            float tx = HudShopSpec.MoneyIconX + sz.x + HudShopSpec.MoneyTextGap;
            return UiKit.Txt(box.transform, "Value", "", TextStyle.Body(HudShopSpec.MoneySize, Color.black, TextAnchor.MiddleLeft), tx, 0, w - tx, HudShopSpec.MoneyH);
        }

        /// <summary>
        /// Ô của dòng có giới hạn tuần (<c>com.mh.t.sqt.a(Batch, x, y)</c> 0x1f72660): "z/A" trắng hay "Hết" đỏ (<c>sqez.t</c> chelthmbd14
        /// viền đen, căn phải ở x + 45, như số lượng của ô); hết lượt thì hình món tối 0,45 (ổ khoá và chữ không tối).
        /// </summary>
        static void ShopWeekly(Image cell, ShopRow row)
        {
            string text = ShopRules.CellText(row);
            if (text == null) return;
            bool soldOut = ShopRules.SoldOut(row);
            if (soldOut)
            {
                const float k = HudShopSpec.SoldOutTint;
                cell.color = new Color(cell.color.r * k, cell.color.g * k, cell.color.b * k, cell.color.a);
            }
            Corner(cell.transform, "Weekly", text, soldOut ? GdxRed : Color.white, HudShopSpec.Cell, HudShopSpec.Cell / HudItemInfoSpec.Slot.Base);
        }

        void ShopInfo(RectTransform info, ShopTab tab, ShopRow row, float infoW)
        {
            info.ClearChildren();
            CharacterRecord c = Hud.Character;
            ItemDef d = Items?.Get((int)row.ItemId);
            float w = infoW - 2 * HudShopSpec.InfoInset, y = 0;
            foreach (ShopInfoLine line in ShopRules.Info(d, row, c != null ? c.level : 1))
            {
                if (line.Kind == ShopLine.Name)
                {
                    Text name = UiKit.Txt(info, "Name", line.Text, TextStyle.Body(HudShopSpec.NameSize, Ink, TextAnchor.UpperLeft).Wrapped(), 0, y, w, HudShopSpec.NameH);
                    name.verticalOverflow = VerticalWrapMode.Overflow;
                    y += Mathf.Max(HudShopSpec.NameH, Mathf.Ceil(name.preferredHeight / HudStageSpec.Scale));
                    continue;
                }
                Color ink = line.Red ? GdxRed : line.Kind switch
                {
                    ShopLine.Price => HudColorSpec.Gdx.DarkGray,
                    ShopLine.WeeklyLeft => SqbTeal,
                    ShopLine.WeeklyReset => SqbGray,
                    _ => TextInk,
                };
                Text t = UiKit.Txt(info, line.Kind.ToString(), line.Text, TextStyle.Body(HudShopSpec.LineSize, ink, TextAnchor.UpperLeft).Wrapped(), 0, y, w, HudShopSpec.LineH);
                t.verticalOverflow = VerticalWrapMode.Overflow;
                float tw = TextWidth(t);
                if (line.Kind == ShopLine.Element) ShopElement(info, c, tw, y);
                if (line.Kind == ShopLine.Price) ShopCoin(info, row.Currency, tab, tw + HudShopSpec.CoinGap, y);
                y += Mathf.Max(HudShopSpec.LineH, Mathf.Ceil(t.preferredHeight / HudStageSpec.Scale / HudShopSpec.LineH) * HudShopSpec.LineH);
            }
        }

        static void ShopElement(Transform info, CharacterRecord c, float x, float y)
        {
            IReadOnlyList<int> codes = CharacterOptionSpec.ElementIds;
            int element = c == null ? -1 : codes.IndexOf(c.element);
            if (element < 0) return;
            const float size = HudShopSpec.LineH - 4;
            Image icon = UiKit.Img(info, "ElementIcon", HudCommonSpec.Elements, x, y + (HudShopSpec.LineH - size) / 2, size, size);
            if (HudArt.Current != null && HudArt.Current.Cell(HudCommonSpec.Elements, HudCommonSpec.ElementCells, element) is Sprite cell) icon.sprite = cell;
        }

        /// <summary>Icon tiền sau chữ "Giá mua: N" (<c>com.g.t.sqdn.b(Batch, loại, x + rộng chữ, y)</c>; 1.2.0 + <see cref="HudShopSpec.CoinGap"/>).</summary>
        static void ShopCoin(Transform parent, ShopCurrency currency, ShopTab tab, float x, float y)
        {
            Vector2 sz = CoinSize(currency, tab);
            ShopCoinImage(parent, "Coin", currency, tab, x, y + (HudShopSpec.LineH - sz.y) / 2);
        }

        /// <summary>Cỡ icon của loại tiền; dòng trả vật phẩm: <see cref="HudShopSpec.TokenIconSize"/>.</summary>
        static Vector2 CoinSize(ShopCurrency currency, ShopTab tab) => currency switch
        {
            ShopCurrency.XuLock => HudShopSpec.XuLockIcon,
            ShopCurrency.Luong => HudShopSpec.GoldIcon,
            ShopCurrency.Item => HudShopSpec.TokenIconSize,
            _ => HudShopSpec.XuIcon,
        };

        /// <summary>
        /// Icon của loại tiền: m-xu, m-xu-lock, m-gold; trả vật phẩm thì <see cref="HudShopSpec.TokenIcon"/> với Lệnh bài Lôi Đài
        /// (<c>sqh.bZ</c>), icon của vật phẩm với vật phẩm khác [project đặt].
        /// </summary>
        static Image ShopCoinImage(Transform parent, string name, ShopCurrency currency, ShopTab tab, float x, float y)
        {
            Vector2 sz = CoinSize(currency, tab);
            if (currency == ShopCurrency.Item && tab != null && tab.PayItem != HudShopSpec.TokenItem && Items?.Get((int)tab.PayItem) is ItemDef pay)
                return ItemIcon(parent, name, pay.icon, x, y, sz.x);
            string key = currency switch
            {
                ShopCurrency.XuLock => HudCommonSpec.XuLock,
                ShopCurrency.Luong => HudCommonSpec.Gold,
                ShopCurrency.Item => HudShopSpec.TokenIcon,
                _ => HudCommonSpec.Xu,
            };
            return UiKit.Img(parent, name, key, x, y, sz.x, sz.y);
        }

        void ShopSend(ShopTab tab, ShopRow row, int quantity)
        {
            if (CurrentRoot == null) return;
            string msg = _shopBuy != null ? _shopBuy(tab, row, quantity) : Offline;
            if (msg == null)
            {
                UiWait.Show(CurrentRoot);
                ShopWaitTimer t = CurrentRoot.GetComponent<ShopWaitTimer>() ?? CurrentRoot.gameObject.AddComponent<ShopWaitTimer>();
                t.Left = ShopSpec.BuyWaitSeconds;
                return;
            }
            HudToast(msg);
        }

        /// <summary>Hộp số lượng <c>com.g.e.sqhz</c>: nền window_bg, "Mua " + tên, − [ô] +, "Tổng: N" + icon, Mua / Hủy.</summary>
        void ShopAsk(ShopTab tab, ShopRow row, string itemName, int max)
        {
            if (CurrentRoot == null) return;
            _ask.CloseIn(CurrentRoot);
            Image block = UiKit.Image("ShopAsk", CurrentRoot, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            _ask.Track(go);
            go.AddComponent<UiModal>();
            void CloseAsk() => UnityEngine.Object.Destroy(go);

            Text probe = UiKit.Txt(block.transform, "Probe", ShopSpec.AskPrefix + itemName, TextStyle.Body(AskSpec.LabelSize, Color.clear, TextAnchor.UpperLeft), 0, 0, 1, 1);
            float labelH = ShopAskLabelH(TextWidth(probe));
            UnityEngine.Object.Destroy(probe.gameObject);
            Rect r = ShopAskBox(labelH, StageSize.Current());
            const float inL = 21, cw = AskSpec.LabelW;
            Image frame = UiKit.Nine(block.transform, "Frame", DialogSpec.Notice.Frame, Vector4.one * DialogSpec.Notice.FrameBorder, r.x, r.y, r.width, r.height);
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            UiKit.Txt(f, "Label", ShopSpec.AskPrefix + itemName, TextStyle.Body(AskSpec.LabelSize, Color.black, TextAnchor.UpperCenter).Wrapped(), inL, inL, cw, labelH);

            float rowY = inL + labelH + AskSpec.ButtonTop, rowW = AskSpec.StepSize * 2 + AskSpec.FieldPad * 2 + AskSpec.FieldW, rowX = inL + (cw - rowW) / 2;
            Image minus = UiKit.Img(f, "Minus", AskSpec.Minus, rowX, rowY + (AskSpec.FieldH - AskSpec.StepSize) / 2, AskSpec.StepSize, AskSpec.StepSize);
            InputField field = Field(f, "Quantity", "", 9, rowX + AskSpec.StepSize + AskSpec.FieldPad, rowY, AskSpec.FieldW, AskSpec.FieldH);
            field.textComponent.alignment = TextAnchor.MiddleCenter;
            field.contentType = InputField.ContentType.IntegerNumber;
            Image plus = UiKit.Img(f, "Plus", AskSpec.Plus, rowX + AskSpec.StepSize + AskSpec.FieldPad * 2 + AskSpec.FieldW, rowY + (AskSpec.FieldH - AskSpec.StepSize) / 2, AskSpec.StepSize, AskSpec.StepSize);

            float totalY = rowY + AskSpec.FieldH + AskSpec.TotalTop;
            RectTransform totalRow = UiKit.Node(f, "TotalRow", inL, totalY, cw, AskSpec.TotalH);
            Text total = UiKit.Txt(totalRow, "Total", "", TextStyle.Body(AskSpec.LabelSize, HudColorSpec.Gdx.DarkGray, TextAnchor.MiddleLeft), 0, 0, cw, AskSpec.TotalH);
            Vector2 coin = CoinSize(row.Currency, tab);
            Image coinImg = ShopCoinImage(totalRow, "Coin", row.Currency, tab, 0, (AskSpec.TotalH - coin.y) / 2);

            void Update()
            {
                int? q = ShopRules.ParseQuantity(field.text, int.MaxValue);
                int n = q ?? 0;
                total.text = ShopSpec.Total + ShopRules.Dots(ShopRules.Total(row.Price, n));
                total.color = n > max ? UiColor.Of(Palette.Gdx.Orange) : HudColorSpec.Gdx.DarkGray;
                float tw = TextWidth(total), x0 = (cw - tw - coin.x) / 2;
                UiKit.Put(total.rectTransform, x0, 0, tw + 1, AskSpec.TotalH);
                UiKit.Put(coinImg.rectTransform, x0 + tw, (AskSpec.TotalH - coin.y) / 2, coin.x, coin.y);
            }
            void Set(int n)
            {
                field.text = Mathf.Clamp(n, 1, max).ToString();
                Update();
            }
            Set(ShopSpec.DefaultQuantity);
            field.onValueChanged.AddListener(_ => Update());
            UiKit.Click(minus, () => Set((ShopRules.ParseQuantity(field.text, int.MaxValue) ?? 1) - 1));
            UiKit.Click(plus, () => Set((ShopRules.ParseQuantity(field.text, int.MaxValue) ?? 0) + 1));

            float by = totalY + AskSpec.TotalH + AskSpec.ButtonTop, bw = AskSpec.ButtonW * 2 + AskSpec.ButtonPad * 2, bx = inL + (cw - bw) / 2;
            Button buy = SkinBtn(f, ShopSpec.Buy, HudFrameSpec.Button.Blue, bx, by, AskSpec.ButtonW, AskSpec.ButtonH, () =>
            {
                int? q = ShopRules.ParseQuantity(field.text, max);
                if (q == null)
                {
                    HudToast(ShopSpec.BadQuantity);
                    return;
                }
                CloseAsk();
                ShopSend(tab, row, q.Value);
            }, AskSpec.ButtonSize);
            UiKit.EnterSubmits(field, buy);
            SkinBtn(f, ShopSpec.Cancel, HudFrameSpec.Button.Gray, bx + AskSpec.ButtonW + AskSpec.ButtonPad * 2, by, AskSpec.ButtonW, AskSpec.ButtonH, CloseAsk, AskSpec.ButtonSize);
        }

        /// <summary>Cao nhãn "Mua " + tên (lb-regular-16, rộng 380): 17 một dòng, +16,67 mỗi dòng thêm, làm tròn lên (gdx_layout.py).</summary>
        internal static float ShopAskLabelH(float textW)
        {
            int lines = Mathf.Max(1, Mathf.CeilToInt(textW / AskSpec.LabelW));
            return Mathf.Ceil(17f + 16.666668f * (lines - 1));
        }

        /// <summary>
        /// Khung hộp số lượng: lề 21 trái/trên (Dialog.add vào hàng 1 cột 1: 6 + pad 10 + table 5), 15 phải/dưới; giữa sân
        /// khấu như <c>Dialog.show</c> (<c>Math.round((W − w)/2)</c>).
        /// </summary>
        internal static Rect ShopAskBox(float labelH, (int w, int h) stage)
        {
            float w = 21 + AskSpec.LabelW + 15;
            float h = 21 + labelH + AskSpec.ButtonTop + AskSpec.FieldH + AskSpec.TotalTop + AskSpec.TotalH + AskSpec.ButtonTop + AskSpec.ButtonH + 15;
            float x = Mathf.Round((stage.w - w) / 2), yUp = Mathf.Round((stage.h - h) / 2);
            return new Rect(x, stage.h - yUp - h, w, h);
        }

        /// <summary>
        /// Bố cục Cửa hàng theo hướng màn hình (<see cref="ShopLayout"/>): ngang lưới và ô thông tin cùng hàng; dọc hai ô rộng
        /// <see cref="HudShopSpec.Portrait.ContentW"/> chồng nhau.
        /// </summary>
        internal struct ShopGeo
        {
            public bool Portrait;
            public Rect Frame;
            public float GridW, PaneH, InfoX, InfoY, InfoW, MoneyW, MoneyStep, MoneyY;
            public int Columns;
        }

        internal static ShopGeo ShopLayout(int sw, int sh)
        {
            if (!StageMode.Portrait)
            {
                Rect fr = HudShopSpec.Frame(sw, sh);
                float gw = HudShopSpec.GridW(sw);
                return new ShopGeo
                {
                    Frame = fr, GridW = gw, PaneH = HudShopSpec.PaneH, InfoX = HudShopSpec.PadX + gw + HudShopSpec.PaneGap, InfoY = HudShopSpec.PadTop,
                    InfoW = HudShopSpec.InfoW, Columns = HudShopSpec.Columns(sw), MoneyW = HudShopSpec.MoneyW, MoneyStep = HudShopSpec.MoneyStep,
                    MoneyY = fr.height - HudShopSpec.MoneyBottom,
                };
            }
            float cw = HudShopSpec.Portrait.ContentW(sw);
            float moneyW = HudShopSpec.Portrait.MoneyW(cw);
            return new ShopGeo
            {
                Portrait = true, Frame = HudShopSpec.Portrait.Frame(sw, sh), GridW = cw, PaneH = HudShopSpec.Portrait.PaneH, InfoX = HudShopSpec.PadX,
                InfoY = HudShopSpec.Portrait.InfoY, InfoW = cw, Columns = HudShopSpec.Portrait.Columns(cw), MoneyW = moneyW,
                MoneyStep = moneyW + HudShopSpec.Portrait.MoneyGap, MoneyY = HudShopSpec.Portrait.MoneyTop,
            };
        }
    }

    /// <summary>
    /// Hàng tiền của cửa hàng vẽ theo <see cref="HudState"/> mỗi khung (game gốc đọc <c>sqin.k/l/m</c>, hay số vật phẩm trả trong túi
    /// <c>sqaa.a(Array, I)</c>, trong <c>draw</c>).
    /// </summary>
    sealed class ShopMoneyLive : MonoBehaviour
    {
        public Func<long>[] Sources;
        public Text[] Values;
        long[] _shown;

        void LateUpdate() => Refresh();

        public void Refresh()
        {
            if (Sources == null || Values == null) return;
            if (_shown == null || _shown.Length != Values.Length)
            {
                _shown = new long[Values.Length];
                for (int i = 0; i < _shown.Length; i++) _shown[i] = long.MinValue;
            }
            for (int i = 0; i < Values.Length && i < Sources.Length; i++)
            {
                long v = Sources[i]();
                if (_shown[i] == v || Values[i] == null) continue;
                _shown[i] = v;
                Values[i].text = HudChrome.Dots(v);
            }
        }
    }

    /// <summary>Hộp chờ của lần mua tắt sau <see cref="ShopSpec.BuyWaitSeconds"/> giây nếu server chưa trả lời.</summary>
    sealed class ShopWaitTimer : MonoBehaviour
    {
        public float Left;

        void Update()
        {
            if (Left <= 0) return;
            Left -= Time.unscaledDeltaTime;
            if (Left <= 0) UiWait.Hide();
        }
    }
}
