using System;
using System.Collections.Generic;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Mail;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using MailRowSpec = Games.UI.Specs.HudMailSpec.Row;
using SendSpec = Games.UI.Specs.HudMailSendSpec;
using SellSpec = Games.UI.Specs.HudMarketSpec.SellDialog;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>Tab Thư đã gửi và Gửi thư của Hòm thư (bước 6), dựng trong khung của <see cref="MailWindow"/>. Bố cục của game gốc
    /// chưa đo: xem <see cref="HudMailSendSpec"/>.</summary>
    sealed class MailSendWindow : HudWindowBase
    {
        public MailSendWindow(HudWindows host) : base(host) { }

        /// <summary>Hộp chọn số lượng món đính kèm đang dựng trong gốc Hòm thư.</summary>
        readonly HudPopup _quantity = new HudPopup();

        /// <summary>Hộp chọn số lượng đang mở (Hòm thư hoãn vẽ lại khi có gói mới).</summary>
        internal bool QuantityOpen => _quantity.OpenIn(CurrentRoot);

        public void SentTab(RectTransform f, HudState s)
        {
            if (s.Mail.SentSelected != null && !s.Mail.Sent.Contains(s.Mail.SentSelected)) s.Mail.SentSelected = null;
            RectTransform list = Scroll(f, "Rows", HudMailSpec.Layout.Now.List, out _);
            float g = HudMailSpec.Layout.Now.RowGrow;
            new ScrollList<MailState.SentMail>(list, HudMailSpec.RowTop, HudMailSpec.RowStep, HudMailSpec.RowTop, HudMailSpec.Layout.Now.List.height, (_, i, top, m) =>
            {
                Image row = Card(list, m.Title, HudCommonSpec.RowCardDim, HudMailSpec.RowX, top, MailRowSpec.W + g, MailRowSpec.H);
                UiKit.Img(row.transform, "Icon", MailRowSpec.IconOpen, MailRowSpec.Icon);
                UiKit.Txt(row.transform, "Title", m.Title, TextStyle.Heading(MailRowSpec.TitleSize, Ink, TextAnchor.MiddleLeft), MailWindow.Grow(MailRowSpec.Title, g, true));
                UiKit.Txt(row.transform, "To", SendSpec.SentTo + m.To, TextStyle.Body(MailRowSpec.SmallSize, Ink, TextAnchor.MiddleLeft), MailRowSpec.From);
                UiKit.Txt(row.transform, "Time", m.Time, TextStyle.Body(MailRowSpec.SmallSize, UiColor.Of(Palette.Gray), TextAnchor.MiddleRight),
                    (m.Received ? MailRowSpec.TimeClaimedX : MailRowSpec.TimeX) + g, MailRowSpec.TimeY, MailRowSpec.TimeW, MailRowSpec.TimeH);
                if (m.Received)
                {
                    Image stamp = UiKit.Img(row.transform, "Claimed", MailRowSpec.Stamp, MailWindow.Grow(MailRowSpec.StampRect, g));
                    stamp.rectTransform.localEulerAngles = new Vector3(0, 0, MailRowSpec.StampAngle);
                }
                else
                    UiKit.Txt(row.transform, "Waiting", SendSpec.Waiting, TextStyle.Body(MailRowSpec.SmallSize, UiColor.Of(Palette.Gdx.Orange), TextAnchor.MiddleRight),
                        MailWindow.Grow(MailRowSpec.Gift, g));
                UiKit.Click(row, () =>
                {
                    s.Mail.SentSelected = m;
                    Host.KeepScroll(Host.MailView);
                });
            }).Fill(s.Mail.Sent);
            if (s.Mail.Sent.Count == 0)
                UiKit.Txt(f, "Empty", SendSpec.NoSent, TextStyle.Body(HudMailSpec.HintSize, Ink, TextAnchor.MiddleCenter), HudMailSpec.Layout.Now.List);
            MailWindow.DetailHints hints = MailWindow.Hints(f);
            MailState.SentMail sel = s.Mail.SentSelected;
            if (sel != null)
                Host.MailDetail(f, hints, sel.Title, SendSpec.SentDetailTo + sel.To + "    " + sel.Time + (sel.Received ? "" : "    " + SendSpec.Waiting),
                    sel.Body, sel.Items, sel.Received, true);
        }

        /// <summary>Món đính kèm còn đúng với túi (ô còn món, số lượng không quá chồng): bỏ món đã đổi, giới hạn số lượng.</summary>
        internal static List<(int slot, int quantity)> Attachments(HudState s)
        {
            var keep = new List<(int slot, int quantity)>();
            foreach ((int slot, int quantity) in s.Mail.Attach)
            {
                ItemStack it = slot >= 0 && slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
                if (it == null || it.Locked || keep.Exists(a => a.slot == slot) || keep.Count >= MailMarketText.SendItemsMax) continue;
                if (s.Mail.AttachItem.TryGetValue(slot, out int id) && id != it.ItemId) continue; // ô đã thành món khác
                keep.Add((slot, Mathf.Clamp(quantity, 1, Mathf.Max(1, it.Quantity))));
            }
            s.Mail.Attach.Clear();
            s.Mail.Attach.AddRange(keep);
            var gone = new List<int>();
            foreach (int slot in s.Mail.AttachItem.Keys)
                if (!keep.Exists(a => a.slot == slot)) gone.Add(slot);
            foreach (int slot in gone) s.Mail.AttachItem.Remove(slot);
            return keep;
        }

        public void SendTab(RectTransform f, HudState s)
        {
            List<(int slot, int quantity)> attach = Attachments(s);
            SendSpec.Layout lay = SendSpec.Layout.Now;
            RectTransform form = UiKit.Node(f, "Form", lay.Form);
            void Label(string text, Rect r) => UiKit.Txt(form, text, text, TextStyle.Heading(SendSpec.LabelSize, Ink, TextAnchor.MiddleLeft), r);
            InputField Row(string label, Rect labelRect, string name, string hint, int max, Rect field, string value, Action<string> changed)
            {
                Label(label, labelRect);
                InputField input = TextField(form, name, hint, max, field);
                input.text = value ?? "";
                input.onValueChanged.AddListener(t => changed(t));
                return input;
            }
            InputField toField = Row(SendSpec.To, lay.ToLabel, "To", SendSpec.ToHint, SendSpec.ToMax, lay.To, s.Mail.To, t => s.Mail.To = t);
            InputField subjectField = Row(SendSpec.Subject, lay.SubjectLabel, "Subject", SendSpec.SubjectHint, SendSpec.SubjectMax, lay.Subject, s.Mail.Subject, t => s.Mail.Subject = t);
            Label(SendSpec.BodyLabel, lay.BodyLabel);
            InputField body = TextField(form, "Body", SendSpec.BodyHint, SendSpec.BodyMax, lay.Body);
            body.lineType = InputField.LineType.MultiLineNewline;
            body.textComponent.alignment = TextAnchor.UpperLeft;
            body.text = s.Mail.Body ?? "";
            body.onValueChanged.AddListener(t => s.Mail.Body = t);

            if (lay.AttachLabel.height > 0) Label(SendSpec.Attach, lay.AttachLabel);
            for (int i = 0; i < MailMarketText.SendItemsMax; i++)
            {
                float x = lay.AttachX + lay.AttachStep * i;
                EmptySlot(form, "Attach " + i, x, lay.AttachY, lay.AttachSize);
                if (i >= attach.Count) continue;
                (int slot, int quantity) = attach[i];
                ItemStack shown = s.Items.Bag[slot].Clone();
                shown.Quantity = quantity;
                ItemSlot(form, "Attached " + i, shown, x, lay.AttachY, lay.AttachSize, () => Host.ItemInfo(shown, -1, -1,
                    new List<(string label, Action act)> { (SendSpec.TakeOut, () => { s.Mail.Attach.RemoveAll(a => a.slot == slot); Host.KeepScroll(Host.MailView); }) }));
            }
            UiKit.Txt(form, "Fee", SendSpec.Fee1 + MailMarketText.Money(MailMarketText.SendFee) + SendSpec.Fee2, TextStyle.Heading(SendSpec.LabelSize, UiColor.Of(SellSpec.FeeInk), TextAnchor.MiddleLeft), lay.Fee);

            MailSendBag(f, s, attach, lay);

            Button send = Btn(f, SendSpec.Send, true, lay.Send, () =>
            {
                List<(int slot, int quantity)> items = Attachments(s);
                string to = (s.Mail.To ?? "").Trim(), title = (s.Mail.Subject ?? "").Trim();
                MailError bad = MailMarketText.CheckSend(to, title, items);
                if (bad != MailError.None)
                {
                    HudToast(MailErrorText.Of(bad));
                    return;
                }
                UiKit.Ask(CurrentRoot, MailMarketText.SendAsk(to, items.Count), () => MailAct(Hud.Mail.Send(s, to, title, s.Mail.Body ?? "", items)), null);
            });
            UiKit.EnterSubmits(toField, send);
            UiKit.EnterSubmits(subjectField, send);
        }

        /// <summary>Vẽ lại Hòm thư giữ chỗ cuộn, rồi báo câu trả lời của việc vừa làm (như <c>MailWindow.MailAct</c>).</summary>
        void MailAct(string msg)
        {
            Host.KeepScroll(Host.MailView);
            HudToast(msg);
        }

        /// <summary>Ô túi của các món gửi được (không khoá), theo thứ tự túi.</summary>
        internal static List<int> SendableSlots(HudState s)
        {
            var slots = new List<int>();
            for (int i = 0; i < s.Items.Bag.Count; i++)
                if (s.Items.Bag[i] != null && !s.Items.Bag[i].Locked) slots.Add(i);
            return slots;
        }

        /// <summary>Túi của tab Gửi thư (ngang: bên phải, dọc: bên dưới), chỉ hiện món không khoá, xếp liền nhau (khác game gốc, chủ game
        /// chọn 16/12; gốc hiện cả túi): chạm một món → "Chọn" (món xếp chồng hỏi số lượng); món đã đính mờ đi, chạm → "Bỏ ra".</summary>
        void MailSendBag(RectTransform f, HudState s, List<(int slot, int quantity)> attach, SendSpec.Layout lay)
        {
            float cell = lay.Cell, step = lay.Step;
            int cols = lay.Cols;
            RectTransform grid = Scroll(f, "BagGrid", lay.BagView, out _);
            List<int> sendable = SendableSlots(s);
            if (sendable.Count == 0)
            {
                UiKit.Txt(f, "BagEmpty", SendSpec.NoSendable, TextStyle.Body(HudMailSpec.HintSize, Ink, TextAnchor.MiddleCenter), lay.Bag);
                return;
            }
            int visibleRows = Mathf.FloorToInt((lay.BagView.height - lay.CellY) / step);
            int rows = Mathf.Max(visibleRows, (sendable.Count + cols - 1) / cols);
            ContentHeight(grid, Mathf.Max(lay.BagView.height, lay.CellY + step * rows));
            for (int i = 0; i < rows * cols; i++)
            {
                float x = lay.CellX + step * (i % cols), y = lay.CellY + step * (i / cols);
                EmptySlot(grid, "Cell " + i, x, y, cell);
                if (i >= sendable.Count) continue;
                int slot = sendable[i];
                ItemStack it = s.Items.Bag[slot];
                bool attached = attach.Exists(a => a.slot == slot);
                Image img = ItemSlot(grid, "Item " + slot, it, x, y, cell, () =>
                {
                    if (attached)
                    {
                        Host.ItemInfo(it, -1, -1, new List<(string label, Action act)>
                            { (SendSpec.TakeOut, () => { s.Mail.Attach.RemoveAll(a => a.slot == slot); Host.KeepScroll(Host.MailView); }) });
                        return;
                    }
                    Host.ItemInfo(it, -1, -1, new List<(string label, Action act)> { (SendSpec.Choose, () => ChooseAttachment(s, slot)) });
                });
                if (attached) Tint(img.transform, HudMailSpec.Content.ClaimedTint);
            }
        }

        /// <summary>Nút "Chọn" của món trong túi (game gốc <c>com.g.l.sqk</c>): món khoá báo "Vật phẩm không thể gửi!", món xếp chồng hỏi
        /// số lượng (tối đa cả chồng), rồi món vào ô đính kèm.</summary>
        void ChooseAttachment(HudState s, int slot)
        {
            Host.ClosePopupNamed(ItemInfoWindow.PopupName);
            ItemStack it = slot >= 0 && slot < s.Items.Bag.Count ? s.Items.Bag[slot] : null;
            if (it == null) return;
            if (it.Locked)
            {
                HudToast(MailMarketText.LockedItem);
                return;
            }
            if (Attachments(s).Count >= MailMarketText.SendItemsMax)
            {
                HudToast(MailMarketText.TooMany);
                return;
            }
            void Put(int quantity)
            {
                s.Mail.Attach.RemoveAll(a => a.slot == slot);
                s.Mail.Attach.Add((slot, quantity));
                s.Mail.AttachItem[slot] = it.ItemId;
                Host.KeepScroll(Host.MailView);
            }
            if (it.Quantity > 1) QuantityDialog(it, SendSpec.Choose, SendSpec.Set, Put);
            else Put(1);
        }

        /// <summary>Hộp chọn số lượng (−, ô số, +, Tối đa; như hàng số lượng của Rao bán <c>com.g.e.sqee</c>).</summary>
        void QuantityDialog(ItemStack it, string title, string ok, Action<int> done)
        {
            if (CurrentRoot == null || it == null) return;
            ItemDef d = Items.Get(it.ItemId);
            int stack = Mathf.Max(1, it.Quantity), quantity = stack;
            _quantity.CloseIn(CurrentRoot);
            Image block = UiKit.Image("QuantityDialog", CurrentRoot, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            _quantity.Track(go);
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
            UiKit.Txt(c, "Name", ItemSlotRules.Title(d?.name ?? it.ItemId.ToString(), it.Plus), TextStyle.Heading(SellSpec.LabelSize, Ink, TextAnchor.MiddleLeft),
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
            SetQuantity(stack);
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
