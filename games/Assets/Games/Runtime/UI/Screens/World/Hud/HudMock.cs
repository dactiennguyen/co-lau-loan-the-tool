using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Items;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using InfoSpec = Games.UI.Specs.HudItemInfoSpec;
using MailContentSpec = Games.UI.Specs.HudMailSpec.Content;

namespace Games.UI.Screens
{
    public sealed partial class HudState
    {
        public List<ItemStack> bagItems = new List<ItemStack>();
        public ItemStack[] equipped = new ItemStack[10];

        public sealed class MailExtra
        {
            public string body = "";
            public List<ItemStack> items = new List<ItemStack>();
        }

        public Dictionary<Mail, MailExtra> mailExtras = new Dictionary<Mail, MailExtra>();
        public bool mockFilled;
    }

    sealed partial class HudWindows
    {
        static ItemCatalog Items => ItemArt.Catalog;

        static readonly Color[] QualityInk =
        {
            UiColor.Of(Palette.QualityCommon), UiColor.Of(Palette.QualityRare), UiColor.Of(Palette.QualityPrecious), UiColor.Of(Palette.QualityEpic),
        };
        static Color QualityOf(int q) => QualityInk[q >= 0 && q < QualityInk.Length ? q : 0];
        static readonly Color StatInk = Color.blue, TextInk = Color.black;
        static readonly Color PlusInk = UiColor.Of(Palette.Name.Gold);

        static Image ItemSlot(Transform parent, string name, ItemStack it, float x, float y, float size, Action click)
        {
            ItemDef d = Items.Get(it.itemId);
            Sprite icon = d != null ? ItemArt.Icon(d.icon) : null;
            Image cell;
            if (icon != null)
            {
                cell = UiKit.Image(name, parent, Color.white, icon);
                Hu.Put(cell.rectTransform, x, y, size, size);
            }
            else
            {
                cell = Card(parent, name, HudGroupASpec.RowCard, x, y, size, size);
                Hu.Para(cell.transform, "Name", d?.name ?? it.itemId.ToString(), HudGroupBSpec.ItemCell.NameSize, Muted, false, TextAnchor.MiddleCenter,
                    HudGroupBSpec.ItemCell.NamePad, HudGroupBSpec.ItemCell.NamePad, size - HudGroupBSpec.ItemCell.NamePad * 2, size - HudGroupBSpec.ItemCell.NamePad * 2);
            }
            float k = size / InfoSpec.Slot.Base;
            Rect lr = InfoSpec.Slot.LockRect;
            if (it.locked) Hu.Img(cell.transform, "Lock", HudGroupBSpec.ItemCell.Lock, lr.x * k, lr.y * k, lr.width * k, lr.height * k);
            bool plus = d != null && d.IsEquipment && it.plus >= 1;
            string corner = plus ? "+" + it.plus : d != null && d.Stackable ? Dots(it.quantity) : "";
            if (corner.Length > 0)
                Hu.Txt(cell.transform, "Qty", corner, HudGroupBSpec.ItemCell.QuantitySize * k, plus ? PlusInk : Color.white, true, TextAnchor.LowerRight, 0, 0,
                    size - HudGroupBSpec.ItemCell.QuantityInsetX * k, size - HudGroupBSpec.ItemCell.QuantityInsetY * k, Edge.TL, HudFontSpec.Outline, Color.black);
            if (click != null) Hu.Click(cell, click);
            else cell.raycastTarget = false;
            return cell;
        }

        void HudToast(string text)
        {
            if (!string.IsNullOrEmpty(text)) UiKit.Toast(hudRoot, text);
        }

        void MockEquipment(RectTransform f, HudState s)
        {
            for (int i = 0; i < HudSelfSpec.Equip.Left.Length; i++)
            {
                foreach (var (kind, x) in new[] { (HudSelfSpec.Equip.Left[i], HudSelfSpec.Equip.LeftX), (HudSelfSpec.Equip.Right[i], HudSelfSpec.Equip.RightX) })
                {
                    ItemStack it = s.equipped[kind];
                    if (it == null) continue;
                    int k = kind;
                    ItemSlot(f, "Worn " + kind, it, x, HudSelfSpec.Equip.Top + HudSelfSpec.Equip.Step * i, HudSelfSpec.Equip.Size, () => ItemInfo(it, k, -1));
                }
            }
        }

        void MockBag(RectTransform page, HudState s)
        {
            for (int i = 0; i < s.bagItems.Count && i < s.bagOpen && i < HudSelfSpec.Bag.Rows * HudSelfSpec.Bag.Cols; i++)
            {
                ItemStack it = s.bagItems[i];
                if (it == null) continue;
                int slot = i;
                ItemSlot(page, "Item " + i, it, HudSelfSpec.Bag.X + HudSelfSpec.Bag.Step * (i % HudSelfSpec.Bag.Cols),
                    HudSelfSpec.Bag.Y + HudSelfSpec.Bag.Step * (i / HudSelfSpec.Bag.Cols), HudSelfSpec.Bag.Cell, () => ItemInfo(it, -1, slot));
            }
            Transform sort = page.Find("Sắp xếp");
            if (sort != null && sort.GetComponent<Button>() is Button b)
                b.onClick.AddListener(() => { MockWorld.Sort(s); hud.OpenSelf(0); });
        }

        public void ItemInfo(ItemStack it, int wornKind, int bagSlot)
        {
            if (current == null || it == null) return;
            HudState s = hud.State;
            CharacterRecord c = hud.Character;
            ItemDef d = Items.Get(it.itemId) ?? new ItemDef { id = it.itemId, name = "Vật phẩm " + it.itemId };

            Transform old = current.transform.Find("ItemInfo");
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);
            Image block = UiKit.Image("ItemInfo", current.transform, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject popup = block.gameObject;
            Hu.Click(block, () => UnityEngine.Object.Destroy(popup)).transition = Selectable.Transition.None;

            const float W = InfoSpec.W, H = InfoSpec.H, X = InfoSpec.X, Y = InfoSpec.Y;
            const float IX = InfoSpec.IX, IY = InfoSpec.IY, IW = InfoSpec.IW, IH = InfoSpec.IH;
            const float Left = InfoSpec.Left, Width = InfoSpec.Width, NameTop = InfoSpec.NameTop, NameH = InfoSpec.NameH, Step = InfoSpec.Step;
            Image frame = Hu.Nine(block.transform, "Frame", HudFrameSpec.Panel.Plain, InfoSpec.FrameSlice, X, Y, W, H);
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            Corners(f, W, H);
            Image inner = Hu.Nine(f, "Detail", HudFrameSpec.Panel.Key, InfoSpec.InnerSlice, IX, IY, IW, IH);
            RectTransform b = inner.rectTransform;
            Image close = Hu.Img(f, "Close", HudFrameSpec.Dialog.Close, W - InfoSpec.CloseInset, InfoSpec.CloseY, InfoSpec.CloseSize, InfoSpec.CloseSize);
            Hu.Click(close, () => UnityEngine.Object.Destroy(popup));

            Hu.Img(b, "IconFrame", InfoSpec.IconFrame, (IW - InfoSpec.IconSize) / 2, InfoSpec.IconTop, InfoSpec.IconSize, InfoSpec.IconSize);
            ItemSlot(b, "Icon", it, (IW - InfoSpec.IconSize) / 2, InfoSpec.IconTop, InfoSpec.IconSize, null);
            float nx = Left;
            if (it.element > 0)
            {
                int ei = it.element == 1 ? 0 : it.element == 2 ? 1 : 2;
                Image el = Hu.Img(b, "Element", HudGroupASpec.Elements, Left, NameTop + InfoSpec.ElementDy, InfoSpec.ElementSize, InfoSpec.ElementSize);
                if (Hu.Art != null && Hu.Art.Cell(HudGroupASpec.Elements, HudGroupASpec.ElementCells, ei) is Sprite cell) el.sprite = cell;
                nx = InfoSpec.ElementNameX;
            }
            bool quality = d.IsEquipment;
            string title = d.name + (it.plus >= 1 ? " +" + it.plus : "");
            Label(b, "Name", title, InfoSpec.NameSize, quality ? QualityOf(it.quality) : QualityOf(0), false, TextAnchor.MiddleLeft, nx, NameTop, IW - nx - Left, NameH);
            Image sep = UiKit.Image("Line", b, SqbPale);
            sep.raycastTarget = false;
            Hu.Put(sep.rectTransform, Left, NameTop + NameH + InfoSpec.SepGap, Width, InfoSpec.SepH);

            const float lineH = InfoSpec.LineH;
            float cy = NameTop + NameH + InfoSpec.LineGap + Step / 2;
            void Line(string name, string text, Color color)
            {
                Label(b, name, text, InfoSpec.LineSize, color, false, TextAnchor.MiddleLeft, Left, cy - lineH / 2, IW - Left * 2, lineH);
                cy += Step;
            }
            if (quality)
            {
                string label = "Phẩm chất: ";
                Text t = Label(b, "Quality", label, InfoSpec.LineSize, TextInk, false, TextAnchor.MiddleLeft, Left, cy - lineH / 2, InfoSpec.QualityW, lineH);
                Label(b, "QualityName", ItemSpec.QualityNames[Mathf.Clamp(it.quality, 0, InfoSpec.MaxQuality)], InfoSpec.LineSize, QualityOf(it.quality), false,
                    TextAnchor.MiddleLeft, Left + t.preferredWidth / HudStageSpec.Scale, cy - lineH / 2, InfoSpec.QualityW, lineH);
                cy += Step;
            }
            Line("Level", "Yêu cầu cấp: " + d.level, c != null && c.level < d.level ? GdxRed : TextInk);
            if (d.durability > 0 && it.durability >= 0)
                Line("Durability", $"Độ bền: {it.durability}/{d.durability}", it.durability * 100 / d.durability < InfoSpec.RepairWarnPercent ? GdxRed : TextInk);
            foreach (var st in it.stats) Line("Stat", Items.StatText(st.Key, st.Value), StatInk);
            if (!d.IsEquipment && d.description.Length > 0)
            {
                Text desc = Hu.Para(b, "Desc", d.description, InfoSpec.LineSize, TextInk, false, TextAnchor.UpperLeft, Left, cy - lineH / 2, IW - Left * 2,
                    InfoSpec.DescH);
                cy += Step * Mathf.Max(1, Mathf.CeilToInt(desc.preferredHeight / HudStageSpec.Scale / lineH));
            }
            int myGender = c != null && c.appearance != null && c.appearance.gender == 1 ? 1 : 0;
            if (d.gender <= 1 && d.gender != myGender) Line("Gender", d.gender == 0 ? "Đồ giành cho NAM" : "Đồ giành cho NỮ", GdxRed);
            if (d.durability > 0) Line("Repair", "Cần 1 búa để sửa chữa", GdxRed);

            void Done(string msg)
            {
                UnityEngine.Object.Destroy(popup);
                hud.OpenSelf(0);
                hud.LookChanged();
                HudToast(msg);
            }

            var buttons = new List<(string label, Action act)>();
            if (wornKind >= 0)
            {
                buttons.Add(("Cởi ra", () => Done(MockWorld.Unequip(s, c, wornKind))));
                if (d.durability > 0) buttons.Add(("Sửa chữa", () => Done(MockWorld.Repair(s, wornKind))));
            }
            else if (bagSlot >= 0)
            {
                if (d.IsEquipment) buttons.Add(("Trang bị", () => Done(MockWorld.Equip(s, c, bagSlot))));
                else if (Array.IndexOf(InfoSpec.UsableTypes, d.type) >= 0)
                    buttons.Add(("Sử dụng", () => Done(MockWorld.Use(s, bagSlot))));
                buttons.Add(("Vứt bỏ", () =>
                    UiKit.Confirm(current.transform, "Vứt bỏ", $"Vứt bỏ {d.name}? Món sẽ mất hẳn.", () => Done(MockWorld.Drop(s, bagSlot)))));
            }
            const float bh = InfoSpec.ButtonH, gap = InfoSpec.ButtonGap, by = IY + IH + InfoSpec.ButtonsTop;
            var widths = new List<float>();
            foreach (var bt in buttons)
            {
                Text probe = Hu.Txt(f, "Probe", bt.label, InfoSpec.ProbeSize, Color.white, false, TextAnchor.MiddleCenter, 0, 0, InfoSpec.ProbeBox, InfoSpec.ProbeBox);
                widths.Add(probe.preferredWidth / HudStageSpec.Scale + InfoSpec.ButtonPad);
                UnityEngine.Object.DestroyImmediate(probe.gameObject);
            }
            float total = gap * Mathf.Max(0, buttons.Count - 1);
            foreach (float w in widths) total += w;
            float bx = (W - total) / 2;
            for (int i = 0; i < buttons.Count; i++)
            {
                Image bg = Hu.Nine(f, buttons[i].label, HudFrameSpec.Button.Blue, InfoSpec.ButtonSlice, bx, by, widths[i], bh);
                Hu.Txt(bg.transform, "Label", buttons[i].label, InfoSpec.ButtonSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, widths[i], bh, Edge.TL,
                    HudFontSpec.Outline, UiColor.Of(Palette.Hud.TitleStroke));
                Hu.Click(bg, buttons[i].act);
                bx += widths[i] + gap;
            }
        }

        void MockMail(RectTransform f, RectTransform list, HudState s)
        {
            if (s.mailExtras.Count == 0) return;
            Transform pick = f.Find("Pick"), none = f.Find("NoItem");
            RectTransform detail = Hu.Node(f, "MailDetail", HudMailSpec.Detail);
            HudState.Mail selected = null;

            void Show(HudState.Mail m)
            {
                selected = m;
                m.read = true;
                for (int i = detail.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(detail.GetChild(i).gameObject);
                if (pick != null) pick.gameObject.SetActive(false);
                s.mailExtras.TryGetValue(m, out HudState.MailExtra extra);
                Label(detail, "Title", m.title, MailContentSpec.TitleSize, QualityOf(0), true, TextAnchor.MiddleLeft, MailContentSpec.Title);
                Label(detail, "From", "Người gửi: " + m.sender + "    " + m.time, MailContentSpec.TextSize, SqbGray, false, TextAnchor.MiddleLeft,
                    MailContentSpec.From);
                Hu.Para(detail, "Body", extra?.body ?? "", MailContentSpec.TextSize, TextInk, false, TextAnchor.UpperLeft, MailContentSpec.Body);
                if (f.Find("Line") is Transform ln && ln.GetComponent<Image>() is Image li) li.color = SqbPale;
                bool hasItems = extra != null && extra.items.Count > 0;
                if (none != null) none.gameObject.SetActive(!hasItems);
                if (hasItems)
                    for (int i = 0; i < extra.items.Count && i < MailContentSpec.MaxGifts; i++)
                    {
                        ItemStack it = extra.items[i];
                        Image cell = ItemSlot(detail, "Gift " + i, it, MailContentSpec.GiftX + MailContentSpec.GiftStep * i, MailContentSpec.GiftY,
                            MailContentSpec.GiftSize, () => ItemInfo(it, -1, -1));
                        if (m.claimed)
                            foreach (Graphic g in cell.GetComponentsInChildren<Graphic>())
                                g.color = new Color(g.color.r, g.color.g, g.color.b, MailContentSpec.ClaimedAlpha);
                    }
                if (m.claimed && hasItems)
                    Label(detail, "Claimed", "Đã nhận", MailContentSpec.TextSize, SqbGray, false, TextAnchor.MiddleRight, MailContentSpec.Claimed);
            }

            for (int i = 0; i < list.childCount && i < s.mails.Count; i++)
            {
                HudState.Mail m = s.mails[i];
                if (list.GetChild(i).GetComponent<Image>() is Image row) Hu.Click(row, () => Show(m));
            }
            void Claim(bool all)
            {
                string msg = "";
                foreach (HudState.Mail m in all ? new List<HudState.Mail>(s.mails) : new List<HudState.Mail> { selected })
                    if (m != null && !m.claimed && s.mailExtras.TryGetValue(m, out var e) && e.items.Count > 0) msg = MockWorld.ClaimMail(s, m);
                s.mailDot = s.mails.Exists(m => !m.read);
                Mail();
                HudToast(msg);
            }
            foreach (var (label, all) in new[] { ("Nhận", false), ("Nhận hết", true) })
                if (f.Find(label)?.GetComponent<Button>() is Button b)
                {
                    b.onClick.RemoveAllListeners();
                    bool a = all;
                    b.onClick.AddListener(() => Claim(a));
                }
        }
    }
}
