using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Items;
using Games.Core.Net;
using Games.Core.Specs;
using Games.Core.World;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using S = Games.UI.Specs.HudShopSpec;
using A = Games.UI.Specs.HudShopSpec.Ask;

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
    sealed partial class HudWindows
    {
        ShopList _shopList;
        int _shopTab = -1;
        ShopBuy _shopBuy;

        /// <summary>Mã cửa hàng đang mở, −1 khi cửa sổ cửa hàng đóng.</summary>
        internal int ShopOpen => Current == "Shop" ? _shopTab : -1;

        /// <summary>Mã NPC của cửa hàng đang mở, 0 khi đóng.</summary>
        internal uint ShopNpc => Current == "Shop" && _shopList != null ? _shopList.Npc : 0;

        /// <summary>Mở (hay vẽ lại với gói mới) cửa hàng <paramref name="tabId"/> của <paramref name="list"/>; <paramref name="pick"/>: dòng chọn sẵn.</summary>
        public void Shop(ShopList list, int tabId, ShopBuy buy, int pick = -1)
        {
            _shopList = list;
            _shopTab = tabId;
            _shopBuy = buy;
            ShopTab tab = list?.Find(tabId) ?? (list != null && list.Shops.Count > 0 ? list.Shops[0] : null);
            if (tab != null) _shopTab = tab.Id;
            HudState s = _hud.State;
            (int sw, int sh) = Bu.StageSize();
            bool portrait = StageMode.Portrait;
            Rect fr = portrait ? S.Portrait.Frame(sw, sh) : S.Frame(sw, sh);
            // Dialog() đặt khung theo Edge.C (khung thiết kế 1068 × 500 ở giữa màn): đổi từ toạ độ sân khấu thật.
            Rect design = new Rect(fr.x - (sw - HudStageSpec.Width) / 2f, fr.y - (sh - HudStageSpec.Height) / 2f, fr.width, fr.height);
            RectTransform c = Dialog("Shop", ShopRules.Title(tab), design);
            _currentName = "Shop";
            Transform block = c.parent.parent;
            Image dim = Hu.Nine(block, "Dim", S.Dim, S.DimSlice, 0, 0, sw, sh);
            UiKit.Stretch(dim.rectTransform);
            dim.raycastTarget = false;
            dim.transform.SetAsFirstSibling();

            // Ngang: lưới và ô thông tin cùng hàng; dọc: hai ô rộng 360 chồng nhau (HudShopSpec.Portrait).
            float cw = S.Portrait.ContentW(sw);
            float gw = portrait ? cw : S.GridW(sw), paneH = portrait ? S.Portrait.PaneH : S.PaneH;
            float infoX = portrait ? S.PadX : S.PadX + gw + S.PaneGap, infoY = portrait ? S.Portrait.InfoY : S.PadTop, infoW = portrait ? cw : S.InfoW;
            Panel(c, "GridPane", S.PadX, S.PadTop, gw, paneH);
            Panel(c, "InfoPane", infoX, infoY, infoW, paneH);
            float viewW = gw - 2 * S.PaneInset, viewH = paneH - 2 * S.PaneInset;
            RectTransform grid = Scroll(c, "Grid", S.PadX + S.PaneInset, S.PadTop + S.PaneInset, viewW, viewH, out _);
            RectTransform info = Hu.Node(c, "Info", infoX + S.InfoInset, infoY + S.InfoInset, infoW - 2 * S.InfoInset, paneH - 2 * S.InfoInset);

            List<ShopRow> rows = tab != null ? tab.Rows : new List<ShopRow>();
            int cols = portrait ? S.Portrait.Columns(cw) : S.Columns(sw);
            float gx = S.GridPadX, gy = S.GridTop - S.PaneInset;
            ContentHeight(grid, Mathf.Max(viewH, gy + S.Step * ((rows.Count + cols - 1) / cols)));
            var focus = BagDialog.FocusCorners.Make(grid);
            focus.gameObject.SetActive(false);
            int picked = -1;

            void Select(int i)
            {
                picked = i;
                focus.gameObject.SetActive(true);
                focus.transform.SetAsLastSibling();
                focus.At(gx + S.Step * (i % cols), gy + S.Step * (i / cols));
                ShopInfo(info, rows[i], infoW);
            }

            for (int i = 0; i < rows.Count; i++)
            {
                ShopRow row = rows[i];
                Items?.Remember((int)row.ItemId, row.Name, false);
                int k = i;
                ItemSlot(grid, "Row " + row.Slot, new ItemStack { ItemId = (int)row.ItemId, Quantity = 1 }, gx + S.Step * (i % cols), gy + S.Step * (i / cols),
                    S.Cell, () => Select(k));
            }
            if (pick >= 0 && pick < rows.Count) Select(pick);
            else Hu.Para(info, "Placeholder", ShopSpec.Placeholder, S.PlaceholderSize, Color.black, false, TextAnchor.MiddleCenter, 0, 0,
                infoW - 2 * S.InfoInset, paneH - 2 * S.InfoInset);

            Btn(c, ShopSpec.Buy, true, fr.width - S.BuyRight - S.BuyW, fr.height - S.BuyBottom - S.BuyH, S.BuyW, S.BuyH, () =>
            {
                if (picked < 0 || picked >= rows.Count || tab == null) return;
                ShopRow row = rows[picked];
                ItemDef d = Items?.Get((int)row.ItemId);
                int stack = d?.stack ?? 1;
                if (!ShopRules.AsksQuantity(stack)) ShopSend(tab, row, 1);
                else
                {
                    long money = ShopRules.Money(row.Currency, s.Xu, s.XuLock, s.Luong);
                    ShopAsk(tab, row, d?.name ?? row.Name, ShopRules.MaxQuantity(stack, row.Price, money));
                }
            });

            var live = c.gameObject.AddComponent<ShopMoneyLive>();
            live.State = s;
            live.Values = new Text[3];
            string[] icons = { HudCommonSpec.Xu, HudCommonSpec.XuLock, HudCommonSpec.Gold };
            Vector2[] sizes = { S.XuIcon, S.XuLockIcon, S.GoldIcon };
            float moneyW = portrait ? S.Portrait.MoneyW(cw) : S.MoneyW, moneyStep = portrait ? moneyW + S.Portrait.MoneyGap : S.MoneyStep;
            float moneyY = portrait ? S.Portrait.MoneyTop : fr.height - S.MoneyBottom;
            for (int i = 0; i < 3; i++)
            {
                float x = S.MoneyX + moneyStep * i, y = moneyY;
                Image box = Hu.Nine(c, "Money " + i, HudCommonSpec.MoneyBox, HudCommonSpec.MoneyBoxSlice, x, y, moneyW, S.MoneyH);
                Vector2 sz = sizes[i];
                Hu.Img(box.transform, "Icon", icons[i], S.MoneyIconX, (S.MoneyH - sz.y) / 2, sz.x, sz.y);
                float tx = S.MoneyIconX + sz.x + S.MoneyTextGap;
                live.Values[i] = Hu.Txt(box.transform, "Value", "", S.MoneySize, Color.black, false, TextAnchor.MiddleLeft, tx, 0, moneyW - tx, S.MoneyH);
            }
            live.Refresh();
        }

        void ShopInfo(RectTransform info, ShopRow row, float infoW)
        {
            DestroyChildren(info);
            CharacterRecord c = _hud.Character;
            ItemDef d = Items?.Get((int)row.ItemId);
            float w = infoW - 2 * S.InfoInset, y = 0;
            foreach (ShopInfoLine line in ShopRules.Info(d, row, c != null ? c.level : 1))
            {
                if (line.Kind == ShopLine.Name)
                {
                    Text name = Hu.Para(info, "Name", line.Text, S.NameSize, Ink, false, TextAnchor.UpperLeft, 0, y, w, S.NameH);
                    name.verticalOverflow = VerticalWrapMode.Overflow;
                    y += Mathf.Max(S.NameH, Mathf.Ceil(name.preferredHeight / HudStageSpec.Scale));
                    continue;
                }
                Color ink = line.Red ? GdxRed : line.Kind == ShopLine.Price ? HudColorSpec.Gdx.DarkGray : TextInk;
                Text t = Hu.Para(info, line.Kind.ToString(), line.Text, S.LineSize, ink, false, TextAnchor.UpperLeft, 0, y, w, S.LineH);
                t.verticalOverflow = VerticalWrapMode.Overflow;
                float tw = TextWidth(t);
                if (line.Kind == ShopLine.Element) ShopElement(info, c, tw, y);
                if (line.Kind == ShopLine.Price) ShopCoin(info, row.Currency, tw, y);
                y += Mathf.Max(S.LineH, Mathf.Ceil(t.preferredHeight / HudStageSpec.Scale / S.LineH) * S.LineH);
            }
        }

        static void ShopElement(Transform info, CharacterRecord c, float x, float y)
        {
            int[] codes = CharacterOptionSpec.ElementIds;
            int element = c == null ? -1 : Array.IndexOf(codes, c.element);
            if (element < 0) return;
            const float size = S.LineH - 4;
            Image icon = Hu.Img(info, "ElementIcon", HudCommonSpec.Elements, x, y + (S.LineH - size) / 2, size, size);
            if (Hu.Art != null && Hu.Art.Cell(HudCommonSpec.Elements, HudCommonSpec.ElementCells, element) is Sprite cell) icon.sprite = cell;
        }

        /// <summary>Icon tiền sau chữ "Giá mua: N" (<c>com.g.t.sqdn.b(Batch, loại, x + rộng chữ, y)</c>).</summary>
        static void ShopCoin(Transform parent, int currency, float x, float y)
        {
            string key = currency == 1 ? HudCommonSpec.XuLock : currency == 2 ? HudCommonSpec.Gold : HudCommonSpec.Xu;
            Vector2 sz = currency == 1 ? S.XuLockIcon : currency == 2 ? S.GoldIcon : S.XuIcon;
            Hu.Img(parent, "Coin", key, x, y + (S.LineH - sz.y) / 2, sz.x, sz.y);
        }

        void ShopSend(ShopTab tab, ShopRow row, int quantity)
        {
            if (_current == null) return;
            string msg = _shopBuy != null ? _shopBuy(tab, row, quantity) : Offline;
            if (msg == null)
            {
                UiWait.Show(_current.transform);
                ShopWaitTimer t = _current.GetComponent<ShopWaitTimer>() ?? _current.AddComponent<ShopWaitTimer>();
                t.Left = ShopSpec.BuyWaitSeconds;
                return;
            }
            HudToast(msg);
        }

        /// <summary>Hộp số lượng <c>com.g.e.sqhz</c>: nền window_bg, "Mua " + tên, − [ô] +, "Tổng: N" + icon, Mua / Hủy.</summary>
        void ShopAsk(ShopTab tab, ShopRow row, string itemName, int max)
        {
            if (_current == null) return;
            Transform old = _current.transform.Find("ShopAsk");
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);
            Image block = UiKit.Image("ShopAsk", _current.transform, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            go.AddComponent<UiModal>();
            void CloseAsk() => UnityEngine.Object.Destroy(go);

            Text probe = Hu.Txt(block.transform, "Probe", ShopSpec.AskPrefix + itemName, A.LabelSize, Color.clear, false, TextAnchor.UpperLeft, 0, 0, 1, 1);
            float labelH = ShopAskLabelH(TextWidth(probe));
            UnityEngine.Object.Destroy(probe.gameObject);
            Rect r = ShopAskBox(labelH, Bu.StageSize());
            const float inL = 21, cw = A.LabelW;
            Image frame = Hu.Nine(block.transform, "Frame", DialogSpec.Notice.Frame, Vector4.one * DialogSpec.Notice.FrameBorder, r.x, r.y, r.width, r.height);
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            Hu.Para(f, "Label", ShopSpec.AskPrefix + itemName, A.LabelSize, Color.black, false, TextAnchor.UpperCenter, inL, inL, cw, labelH);

            float rowY = inL + labelH + A.ButtonTop, rowW = A.StepSize * 2 + A.FieldPad * 2 + A.FieldW, rowX = inL + (cw - rowW) / 2;
            Image minus = Hu.Img(f, "Minus", A.Minus, rowX, rowY + (A.FieldH - A.StepSize) / 2, A.StepSize, A.StepSize);
            InputField field = Field(f, "Quantity", "", 9, rowX + A.StepSize + A.FieldPad, rowY, A.FieldW, A.FieldH);
            field.textComponent.alignment = TextAnchor.MiddleCenter;
            field.contentType = InputField.ContentType.IntegerNumber;
            Image plus = Hu.Img(f, "Plus", A.Plus, rowX + A.StepSize + A.FieldPad * 2 + A.FieldW, rowY + (A.FieldH - A.StepSize) / 2, A.StepSize, A.StepSize);

            float totalY = rowY + A.FieldH + A.TotalTop;
            RectTransform totalRow = Hu.Node(f, "TotalRow", inL, totalY, cw, A.TotalH);
            Text total = Hu.Txt(totalRow, "Total", "", A.LabelSize, HudColorSpec.Gdx.DarkGray, false, TextAnchor.MiddleLeft, 0, 0, cw, A.TotalH);
            string coinKey = row.Currency == 1 ? HudCommonSpec.XuLock : row.Currency == 2 ? HudCommonSpec.Gold : HudCommonSpec.Xu;
            Vector2 coin = row.Currency == 1 ? S.XuLockIcon : row.Currency == 2 ? S.GoldIcon : S.XuIcon;
            Image coinImg = Hu.Img(totalRow, "Coin", coinKey, 0, (A.TotalH - coin.y) / 2, coin.x, coin.y);

            void Update()
            {
                int? q = ShopRules.ParseQuantity(field.text, int.MaxValue);
                int n = q ?? 0;
                total.text = ShopSpec.Total + ShopRules.Dots(ShopRules.Total(row.Price, n));
                total.color = n > max ? UiColor.Of(Palette.Gdx.Orange) : HudColorSpec.Gdx.DarkGray;
                float tw = TextWidth(total), x0 = (cw - tw - coin.x) / 2;
                Hu.Put(total.rectTransform, x0, 0, tw + 1, A.TotalH);
                Hu.Put(coinImg.rectTransform, x0 + tw, (A.TotalH - coin.y) / 2, coin.x, coin.y);
            }
            void Set(int n)
            {
                field.text = Mathf.Clamp(n, 1, max).ToString();
                Update();
            }
            Set(ShopSpec.DefaultQuantity);
            field.onValueChanged.AddListener(_ => Update());
            Hu.Click(minus, () => Set((ShopRules.ParseQuantity(field.text, int.MaxValue) ?? 1) - 1));
            Hu.Click(plus, () => Set((ShopRules.ParseQuantity(field.text, int.MaxValue) ?? 0) + 1));

            float by = totalY + A.TotalH + A.ButtonTop, bw = A.ButtonW * 2 + A.ButtonPad * 2, bx = inL + (cw - bw) / 2;
            SkinBtn(f, ShopSpec.Buy, HudFrameSpec.Button.Blue, bx, by, A.ButtonW, A.ButtonH, () =>
            {
                int? q = ShopRules.ParseQuantity(field.text, max);
                if (q == null)
                {
                    HudToast(ShopSpec.BadQuantity);
                    return;
                }
                CloseAsk();
                ShopSend(tab, row, q.Value);
            }, A.ButtonSize);
            SkinBtn(f, ShopSpec.Cancel, HudFrameSpec.Button.Gray, bx + A.ButtonW + A.ButtonPad * 2, by, A.ButtonW, A.ButtonH, CloseAsk, A.ButtonSize);
        }

        /// <summary>Cao nhãn "Mua " + tên (lb-regular-16, rộng 380): 17 một dòng, +16,67 mỗi dòng thêm, làm tròn lên (gdx_layout.py).</summary>
        internal static float ShopAskLabelH(float textW)
        {
            int lines = Mathf.Max(1, Mathf.CeilToInt(textW / A.LabelW));
            return Mathf.Ceil(17f + 16.666668f * (lines - 1));
        }

        /// <summary>
        /// Khung hộp số lượng: lề 21 trái/trên (Dialog.add vào hàng 1 cột 1: 6 + pad 10 + table 5), 15 phải/dưới; giữa sân
        /// khấu như <c>Dialog.show</c> (<c>Math.round((W − w)/2)</c>).
        /// </summary>
        internal static Rect ShopAskBox(float labelH, (int w, int h) stage)
        {
            float w = 21 + A.LabelW + 15;
            float h = 21 + labelH + A.ButtonTop + A.FieldH + A.TotalTop + A.TotalH + A.ButtonTop + A.ButtonH + 15;
            float x = Mathf.Round((stage.w - w) / 2), yUp = Mathf.Round((stage.h - h) / 2);
            return new Rect(x, stage.h - yUp - h, w, h);
        }
    }

    /// <summary>Hàng tiền của cửa hàng vẽ theo <see cref="HudState"/> mỗi khung (game gốc đọc <c>sqin.k/l/m</c> trong <c>draw</c>).</summary>
    sealed class ShopMoneyLive : MonoBehaviour
    {
        public HudState State;
        public Text[] Values;
        readonly long[] _shown = { long.MinValue, long.MinValue, long.MinValue };

        void LateUpdate() => Refresh();

        public void Refresh()
        {
            if (State == null || Values == null) return;
            long[] v = { State.Xu, State.XuLock, State.Luong };
            for (int i = 0; i < Values.Length && i < v.Length; i++)
            {
                if (_shown[i] == v[i] || Values[i] == null) continue;
                _shown[i] = v[i];
                Values[i].text = HudWindows.Dots(v[i]);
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
