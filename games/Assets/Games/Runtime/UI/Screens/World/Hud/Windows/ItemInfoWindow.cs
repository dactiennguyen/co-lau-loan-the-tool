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
            if (_current == null || it == null) return;
            HudState s = _hud.State;
            CharacterRecord c = _hud.Character;
            ItemDef d = Items.Get(it.ItemId) ?? new ItemDef { id = it.ItemId, name = "Vật phẩm " + it.ItemId };

            Transform old = _current.transform.Find("ItemInfo");
            if (old != null) UnityEngine.Object.Destroy(old.gameObject);
            Image block = UiKit.Image("ItemInfo", _current.transform, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject popup = block.gameObject;
            Hu.Click(block, () => UnityEngine.Object.Destroy(popup)).transition = Selectable.Transition.None;

            const float w = InfoSpec.W, h = InfoSpec.H, x = InfoSpec.X, y = InfoSpec.Y;
            const float ix = InfoSpec.IX, iy = InfoSpec.IY, iw = InfoSpec.IW, ih = InfoSpec.IH;
            const float left = InfoSpec.Left, width = InfoSpec.Width, nameTop = InfoSpec.NameTop, nameH = InfoSpec.NameH, step = InfoSpec.Step;
            Image frame = Hu.Nine(block.transform, "Frame", HudFrameSpec.Panel.Plain, InfoSpec.FrameSlice, x, y, w, h);
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            Corners(f, w, h);
            Image inner = Hu.Nine(f, "Detail", HudFrameSpec.Panel.Key, InfoSpec.InnerSlice, ix, iy, iw, ih);
            RectTransform b = inner.rectTransform;
            Image close = Hu.Img(f, "Close", HudFrameSpec.Dialog.Close, w - InfoSpec.CloseInset, InfoSpec.CloseY, InfoSpec.CloseSize, InfoSpec.CloseSize);
            Hu.Click(close, () => UnityEngine.Object.Destroy(popup));

            Hu.Img(b, "IconFrame", InfoSpec.IconFrame, (iw - InfoSpec.IconSize) / 2, InfoSpec.IconTop, InfoSpec.IconSize, InfoSpec.IconSize);
            ItemSlot(b, "Icon", it, (iw - InfoSpec.IconSize) / 2, InfoSpec.IconTop, InfoSpec.IconSize, null);
            float nx = left;
            if (it.Element > 0)
            {
                int ei = it.Element == 1 ? 0 : it.Element == 2 ? 1 : 2;
                Image el = Hu.Img(b, "Element", HudCommonSpec.Elements, left, nameTop + InfoSpec.ElementDy, InfoSpec.ElementSize, InfoSpec.ElementSize);
                if (Hu.Art != null && Hu.Art.Cell(HudCommonSpec.Elements, HudCommonSpec.ElementCells, ei) is Sprite cell) el.sprite = cell;
                nx = InfoSpec.ElementNameX;
            }
            bool quality = d.IsEquipment;
            string title = d.name + (it.Plus >= 1 ? " +" + it.Plus : "");
            Label(b, "Name", title, InfoSpec.NameSize, quality ? QualityOf(it.Quality) : QualityOf(0), false, TextAnchor.MiddleLeft, nx, nameTop, iw - nx - left, nameH);
            Image sep = UiKit.Image("Line", b, SqbPale);
            sep.raycastTarget = false;
            Hu.Put(sep.rectTransform, left, nameTop + nameH + InfoSpec.SepGap, width, InfoSpec.SepH);

            const float lineH = InfoSpec.LineH;
            float cy = nameTop + nameH + InfoSpec.LineGap + step / 2;
            void Line(string name, string text, Color color)
            {
                Label(b, name, text, InfoSpec.LineSize, color, false, TextAnchor.MiddleLeft, left, cy - lineH / 2, iw - left * 2, lineH);
                cy += step;
            }
            if (quality)
            {
                string label = "Phẩm chất: ";
                Text t = Label(b, "Quality", label, InfoSpec.LineSize, TextInk, false, TextAnchor.MiddleLeft, left, cy - lineH / 2, InfoSpec.QualityW, lineH);
                Label(b, "QualityName", ItemSpec.QualityNames[Mathf.Clamp(it.Quality, 0, InfoSpec.MaxQuality)], InfoSpec.LineSize, QualityOf(it.Quality), false,
                    TextAnchor.MiddleLeft, left + t.preferredWidth / HudStageSpec.Scale, cy - lineH / 2, InfoSpec.QualityW, lineH);
                cy += step;
            }
            Line("Level", "Yêu cầu cấp: " + d.level, c != null && c.level < d.level ? GdxRed : TextInk);
            if (d.durability > 0 && it.Durability >= 0)
                Line("Durability", $"Độ bền: {it.Durability}/{d.durability}", it.Durability * 100 / d.durability < InfoSpec.RepairWarnPercent ? GdxRed : TextInk);
            foreach (KeyValuePair<int, int> st in it.Stats) Line("Stat", Items.StatText(st.Key, st.Value), StatInk);
            if (!d.IsEquipment && d.description.Length > 0)
            {
                Text desc = Hu.Para(b, "Desc", d.description, InfoSpec.LineSize, TextInk, false, TextAnchor.UpperLeft, left, cy - lineH / 2, iw - left * 2,
                    InfoSpec.DescH);
                cy += step * Mathf.Max(1, Mathf.CeilToInt(desc.preferredHeight / HudStageSpec.Scale / lineH));
            }
            int myGender = c != null && c.appearance != null && c.appearance.gender == 1 ? 1 : 0;
            if (d.gender <= 1 && d.gender != myGender) Line("Gender", d.gender == 0 ? "Đồ giành cho NAM" : "Đồ giành cho NỮ", GdxRed);
            if (d.durability > 0) Line("Repair", "Cần 1 búa để sửa chữa", GdxRed);

            void Done(string msg)
            {
                UnityEngine.Object.Destroy(popup);
                _hud.OpenSelf(0);
                _hud.LookChanged();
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
                    UiKit.Confirm(_current.transform, "Vứt bỏ", $"Vứt bỏ {d.name}? Món sẽ mất hẳn.", () => Done(WorldData.Source?.Drop(s, bagSlot)))));
            }
            const float bh = InfoSpec.ButtonH, gap = InfoSpec.ButtonGap, by = iy + ih + InfoSpec.ButtonsTop;
            var widths = new List<float>();
            foreach ((string label, Action act) bt in buttons)
            {
                Text probe = Hu.Txt(f, "Probe", bt.label, InfoSpec.ProbeSize, Color.white, false, TextAnchor.MiddleCenter, 0, 0, InfoSpec.ProbeBox, InfoSpec.ProbeBox);
                widths.Add(probe.preferredWidth / HudStageSpec.Scale + InfoSpec.ButtonPad);
                UnityEngine.Object.DestroyImmediate(probe.gameObject);
            }
            float total = gap * Mathf.Max(0, buttons.Count - 1);
            foreach (float buttonW in widths) total += buttonW;
            float bx = (w - total) / 2;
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
