using System;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Smith;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using SellSpec = Games.UI.Specs.HudMarketSpec.SellDialog;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>Hộp chọn số lượng của một chồng (−, ô số, +, Tối đa; như hàng số lượng của Rao bán <c>com.g.e.sqee</c>): Gửi thư, Kho đồ.</summary>
    sealed class HudQuantityBox
    {
        readonly HudPopup _popup = new HudPopup();

        public bool OpenIn(Transform root) => _popup.OpenIn(root);

        /// <summary>Dựng hộp trong gốc cửa sổ <paramref name="root"/> (thay hộp đang mở); bấm <paramref name="ok"/> thì đóng rồi gọi
        /// <paramref name="done"/> với số đã chọn (1 tới cả chồng). Mở ra chọn sẵn <paramref name="start"/>, 0 là cả chồng.</summary>
        public void Open(Transform root, ItemStack it, string title, string ok, Action<int> done, int start = 0)
        {
            if (root == null || it == null) return;
            ItemDef d = Items.Get(it.ItemId);
            int stack = Mathf.Max(1, it.Quantity), quantity = stack;
            _popup.CloseIn(root);
            Image block = UiKit.Image("QuantityDialog", root, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            _popup.Track(go);
            go.AddComponent<UiModal>();
            void CloseDialog() => UnityEngine.Object.Destroy(go);

            float y1 = SellSpec.ItemTop, y2 = y1 + SellSpec.ItemSize + SellSpec.RowTop, y3 = y2 + SellSpec.RowH + SellSpec.ButtonsTop;
            float contentH = y3 + SellSpec.ButtonH;
            float w = SellSpec.ContentW + SellSpec.PadX * 2, h = SellSpec.PadTop + contentH + SellSpec.BottomRow + SellSpec.PadBottom;
            float fx = (HudStageSpec.Width - w) / 2, fy = (HudStageSpec.Height - h) / 2;
            Image frame = UiKit.Nine(block.transform, "Frame", HudFrameSpec.Dialog.Frame, HudFrameSpec.Dialog.FrameSlice, fx, fy, w, h, Edge.C);
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            Corners(f, w, h);
            const float plateW = HudFrameSpec.Dialog.PlateW, plateH = HudFrameSpec.Dialog.PlateH;
            Image plate = UiKit.Nine(f, "TitlePlate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, (w - plateW) / 2, HudFrameSpec.Dialog.PlateTop,
                plateW, plateH);
            UiKit.Txt(plate.transform, "Title", title, TextStyle.Heading(HudFrameSpec.Dialog.TitleSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, plateW, plateH);
            UiKit.Click(UiKit.Img(f, "Close", HudFrameSpec.Dialog.Close, w - HudFrameSpec.Dialog.CloseSize, 0, HudFrameSpec.Dialog.CloseSize,
                HudFrameSpec.Dialog.CloseSize), CloseDialog);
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
                quantity = MarketWindow.SellQuantity(n, stack);
                count.text = quantity.ToString();
            }
            SetQuantity(start > 0 ? start : stack);
            count.onEndEdit.AddListener(t => SetQuantity(int.TryParse(t, out int n) ? n : quantity));
            SkinBtn(row, SellSpec.Minus, HudFrameSpec.Button.Blue, labelW, 0, SellSpec.StepW, SellSpec.RowH, () => SetQuantity(quantity - 1), SellSpec.ButtonSize);
            float plusX = labelW + SellSpec.StepW + SellSpec.FieldPad * 2 + SellSpec.FieldW;
            SkinBtn(row, SellSpec.Plus, HudFrameSpec.Button.Blue, plusX, 0, SellSpec.StepW, SellSpec.RowH, () => SetQuantity(quantity + 1), SellSpec.ButtonSize);
            SkinBtn(row, SellSpec.Max, HudFrameSpec.Button.Blue, plusX + SellSpec.StepW + SellSpec.MaxPad, 0, SellSpec.MaxW, SellSpec.RowH, () => SetQuantity(stack),
                SellSpec.ButtonSize);

            float bx = (SellSpec.ContentW - SellSpec.ButtonW * 2 - SellSpec.ButtonGap) / 2;
            Button confirm = SkinBtn(c, ok, HudFrameSpec.Button.Yellow, bx, y3, SellSpec.ButtonW, SellSpec.ButtonH, () =>
            {
                SetQuantity(int.TryParse(count.text, out int n) ? n : quantity);
                CloseDialog();
                done?.Invoke(quantity);
            }, SellSpec.ButtonSize);
            UiKit.EnterSubmits(count, confirm);
            SkinBtn(c, SellSpec.Cancel, HudFrameSpec.Button.Gray, bx + SellSpec.ButtonW + SellSpec.ButtonGap, y3, SellSpec.ButtonW, SellSpec.ButtonH, CloseDialog,
                SellSpec.ButtonSize);
        }
    }
}
