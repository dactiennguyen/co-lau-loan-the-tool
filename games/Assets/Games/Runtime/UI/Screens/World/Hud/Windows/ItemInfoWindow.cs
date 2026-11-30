using System;
using System.Collections.Generic;
using Games.Core.Auth;
using Games.Core.Items;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using InfoSpec = Games.UI.Specs.HudItemInfoSpec;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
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
                Image el = Hu.Img(b, "Element", HudCommonSpec.Elements, Left, NameTop + InfoSpec.ElementDy, InfoSpec.ElementSize, InfoSpec.ElementSize);
                if (Hu.Art != null && Hu.Art.Cell(HudCommonSpec.Elements, HudCommonSpec.ElementCells, ei) is Sprite cell) el.sprite = cell;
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
                buttons.Add(("Cởi ra", () => Done(WorldData.Source?.Unequip(s, c, wornKind))));
                if (d.durability > 0) buttons.Add(("Sửa chữa", () => Done(WorldData.Source?.Repair(s, wornKind))));
            }
            else if (bagSlot >= 0)
            {
                if (d.IsEquipment) buttons.Add(("Trang bị", () => Done(WorldData.Source?.Equip(s, c, bagSlot))));
                else if (Array.IndexOf(InfoSpec.UsableTypes, d.type) >= 0)
                    buttons.Add(("Sử dụng", () => Done(WorldData.Source?.Use(s, bagSlot))));
                buttons.Add(("Vứt bỏ", () =>
                    UiKit.Confirm(current.transform, "Vứt bỏ", $"Vứt bỏ {d.name}? Món sẽ mất hẳn.", () => Done(WorldData.Source?.Drop(s, bagSlot)))));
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
    }
}
