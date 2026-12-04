using System;
using Games.Core.Art;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using InfoSpec = Games.UI.Specs.HudItemInfoSpec;
using ListSpec = Games.UI.Specs.HudListSpec;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        static readonly Color SlateInk = UiColor.Of(Palette.Hud.Slate);
        static readonly Color AmberInk = UiColor.Of(Palette.Hud.Amber);
        static readonly Color OwnedInk = UiColor.Of(Palette.Hud.OwnedGreen);
        static readonly Color ForestInk = UiColor.Of(Palette.Gdx.Forest);
        static readonly Color LightGrayInk = UiColor.Of(Palette.Gdx.LightGray);
        static readonly Color NameRedInk = UiColor.Of(Palette.Name.Red);

        static string Offline => L.T("common.error.not_connected");

        static readonly Color SqbGray = UiColor.Of(Palette.Gray), SqbRed = UiColor.Of(Palette.Red), SqbOrange = UiColor.Of(Palette.Orange),
            SqbTeal = UiColor.Of(Palette.DarkGreen), SqbPale = UiColor.Of(Palette.PaleBlue);
        static readonly Color GdxRed = Color.red;

        static ItemCatalog Items => ItemArt.Catalog;

        static readonly Color[] QualityInk =
        {
            UiColor.Of(Palette.QualityCommon), UiColor.Of(Palette.QualityRare), UiColor.Of(Palette.QualityPrecious), UiColor.Of(Palette.QualityEpic),
        };
        static Color QualityOf(Quality q) => q >= Quality.Common && (int)q < QualityInk.Length ? QualityInk[(int)q] : Ink;
        static readonly Color StatInk = Color.blue, TextInk = Color.black;
        static readonly Color PlusInk = UiColor.Of(Palette.Name.Gold);

        RectTransform Win(string name, string title, float left, float top, float w, float h, float scale = 1)
        {
            RectTransform c = Dialog(name, title, left, top, w, h);
            if (scale != 1) c.parent.localScale = new Vector3(scale, scale, 1);
            return c;
        }

        RectTransform Win(string name, string title, Rect box, float scale = 1) => Win(name, title, box.x, box.y, box.width, box.height, scale);

        static Button ColorBtn(Transform parent, string label, string style, float x, float y, float w, float h, Action click, float size = CommonSpec.Button.FontSize,
            float labelDy = 0)
        {
            string key = CommonSpec.Button.Prefix + style;
            Image bg = HudUi.Nine(parent, label, key, HudFrameSpec.Button.Slice, x, y, w, h);
            Color stroke = Color.black;
            HudUi.Txt(bg.transform, "Label", label, size, Color.white, true, TextAnchor.MiddleCenter, 0, labelDy, w, h, Edge.TL, HudFontSpec.Outline, stroke);
            return HudUi.Click(bg, click);
        }

        static Button ColorBtn(Transform parent, string label, string style, Rect r, Action click, float size = CommonSpec.Button.FontSize,
            float labelDy = 0) =>
            ColorBtn(parent, label, style, r.x, r.y, r.width, r.height, click, size, labelDy);

        static Image CheckBox(Transform parent, string label, bool on, float x, float y, Action<bool> changed, float size = CommonSpec.Check.FontSize,
            float box = CommonSpec.Check.Box, bool bold = false, float labelH = CommonSpec.Check.LabelH, float labelDy = 0,
            string onArt = CommonSpec.Check.On, string offArt = CommonSpec.Check.Off)
        {
            Image b = HudUi.Img(parent, "Check " + label, on ? onArt : offArt, x, y, box, box);
            Text t = string.IsNullOrEmpty(label) ? null
                : HudUi.Txt(parent, "CheckLabel " + label, label, size, Ink, bold, TextAnchor.MiddleLeft, x + box + CommonSpec.Check.LabelGap,
                    y + box / 2 - labelH / 2 + labelDy, CommonSpec.Check.LabelW, labelH);
            bool state = on;
            void Toggle()
            {
                state = !state;
                HudUi.SetSprite(b, state ? onArt : offArt);
                changed?.Invoke(state);
            }
            HudUi.Click(b, Toggle);
            if (t != null) HudUi.Click(t, Toggle).transition = Selectable.Transition.None;
            return b;
        }

        /// <summary>Ô tích đọc giá trị từ ngoài (<see cref="Sync"/> sau khi giá trị đổi không qua ô, như <c>setChecked</c> của scene2d),
        /// tắt được như <c>Touchable.disabled</c> + alpha cả ô lẫn chữ.</summary>
        sealed class BoundCheck
        {
            public Image Box;
            public Text Label;
            public Func<bool> Get;
            public string On = CommonSpec.Check.On, Off = CommonSpec.Check.Off;

            public void Sync() => HudUi.SetSprite(Box, Get() ? On : Off);

            // docs/app/auto-fight-original.md#cửa-sổ-và-thanh-phần-giao-diện-còn-khác (U9): sql.b() 0x27cefd0. Chữ mờ hai lần
            // (0,35 · 0,35): ảnh window-3/4 cho chữ "Nón" đậm nhất 217 trên nền 245, đúng 0,1225 của mực 0b1b59; ô ảnh đúng 0,35.
            public void Enable(bool on)
            {
                float a = on ? 1 : HudColorSpec.DisabledAlpha;
                Box.color = new Color(Box.color.r, Box.color.g, Box.color.b, a);
                Box.raycastTarget = on;
                if (Label == null) return;
                Label.color = new Color(Label.color.r, Label.color.g, Label.color.b, a * a);
                Label.raycastTarget = on;
            }
        }

        static BoundCheck BoundCheckBox(Transform parent, string label, Func<bool> get, Action<bool> set, float x, float y,
            float size = CommonSpec.Check.FontSize, bool bold = false, float labelH = CommonSpec.Check.LabelH, float labelDy = 0,
            string onArt = CommonSpec.Check.On, string offArt = CommonSpec.Check.Off)
        {
            const float box = CommonSpec.Check.Box;
            var k = new BoundCheck { Get = get, On = onArt, Off = offArt };
            k.Box = HudUi.Img(parent, "Check " + label, get() ? onArt : offArt, x, y, box, box);
            k.Label = HudUi.Txt(parent, "CheckLabel " + label, label, size, Ink, bold, TextAnchor.MiddleLeft,
                x + box + CommonSpec.Check.LabelGap, y + box / 2 - labelH / 2 + labelDy, CommonSpec.Check.LabelW, labelH);
            void Toggle()
            {
                set(!get());
                k.Sync();
            }
            HudUi.Click(k.Box, Toggle);
            HudUi.Click(k.Label, Toggle).transition = Selectable.Transition.None;
            return k;
        }

        static InputField TextField(Transform parent, string name, string placeholder, int max, float x, float y, float w, float h)
        {
            const string bg = CommonSpec.Field.Background;
            var style = new InputStyle
            {
                Sprite = HudUi.Sliced(bg, Vector4.one * CommonSpec.Field.Slice),
                PixelsPerUnitMultiplier = HudArt.Density(bg) / HudStageSpec.Scale,
                Font = HudUi.Art != null ? HudUi.Art.body : null,
                FontSize = Mathf.RoundToInt(CommonSpec.Field.FontSize * HudStageSpec.Scale),
                Text = Ink,
                Placeholder = UiColor.Of(HudColorSpec.InputPlaceholder),
                Caret = Ink,
                Padding = new Vector2(CommonSpec.Field.PadX * HudStageSpec.Scale, CommonSpec.Field.PadY * HudStageSpec.Scale),
                Transition = Selectable.Transition.None,
            };
            InputField input = UiKit.Input(name, parent, placeholder, InputKind.Text, max, style);
            HudUi.Put((RectTransform)input.transform, x, y, w, h);
            return input;
        }

        static InputField TextField(Transform parent, string name, string placeholder, int max, Rect r) =>
            TextField(parent, name, placeholder, max, r.x, r.y, r.width, r.height);

        static void DestroyChildren(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.Destroy(t.GetChild(i).gameObject);
        }

        static float TextWidth(Text t) => t.preferredWidth / HudStageSpec.Scale;

        static InputField Field(Transform parent, string name, string placeholder, int max, float x, float y, float w, float h,
            string bgKey = HudCommonSpec.Field.Background, float slice = HudCommonSpec.Field.Slice)
        {
            var style = new InputStyle
            {
                Sprite = HudUi.Art != null ? HudUi.Art.Sliced(bgKey, slice, slice, slice, slice) : null,
                PixelsPerUnitMultiplier = HudArt.Density(bgKey) / HudStageSpec.Scale,
                Font = HudUi.Art != null ? HudUi.Art.body : null,
                FontSize = Mathf.RoundToInt(HudCommonSpec.Field.FontSize * HudStageSpec.Scale),
                Text = Ink,
                Placeholder = HudColorSpec.Gdx.DarkGray,
                Caret = Ink,
                Padding = new Vector2(HudCommonSpec.Field.PadX * HudStageSpec.Scale, HudCommonSpec.Field.PadY * HudStageSpec.Scale),
                Transition = Selectable.Transition.None,
            };
            InputField input = UiKit.Input(name, parent, placeholder, InputKind.Text, max, style);
            HudUi.Put((RectTransform)input.transform, x, y, w, h);
            return input;
        }

        static Image[] TabRow(Transform parent, string name, string[] labels, int active, float x, float y, float w, float h,
            float tabW, float gap, Action<int> pick)
        {
            RectTransform view = HudUi.Node(parent, name, x, y, w, h);
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node("Content", view);
            content.anchorMin = content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            float total = labels.Length * tabW + (labels.Length - 1) * gap;
            content.sizeDelta = new Vector2(Mathf.Max(total, w) * HudStageSpec.Scale, h * HudStageSpec.Scale);
            ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.vertical = false;
            scroll.horizontal = total > w;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var tabs = new Image[labels.Length];
            for (int i = 0; i < labels.Length; i++)
            {
                int k = i;
                tabs[i] = Tab(content, labels[i], i == active, (tabW + gap) * i, 0, tabW, h, () =>
                {
                    for (int j = 0; j < tabs.Length; j++) SetTab(tabs[j], j == k);
                    pick?.Invoke(k);
                });
            }
            return tabs;
        }

        static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                GameObject child = t.GetChild(i).gameObject;
                child.transform.SetParent(null, false);
                UnityEngine.Object.Destroy(child);
            }
        }

        static void VBar(ScrollRect scroll, float viewW, float viewH)
        {
            Transform view = scroll.transform;
            const float barW = ListSpec.VScroll.Width;
            Image track = HudUi.Nine(view, "VScroll", ListSpec.VScroll.Track, ListSpec.VScroll.Slice, viewW - barW, 0, barW, viewH);
            track.raycastTarget = true;
            Image knob = HudUi.Nine(track.transform, "Knob", ListSpec.VScroll.Knob, ListSpec.VScroll.Slice, 0, 0, barW, ListSpec.VScroll.KnobH);
            RectTransform rt = knob.rectTransform;
            rt.anchorMin = new Vector2(0, 0); rt.anchorMax = new Vector2(1, 1); rt.offsetMin = rt.offsetMax = Vector2.zero;
            Scrollbar bar = track.gameObject.AddComponent<Scrollbar>();
            bar.handleRect = rt;
            bar.targetGraphic = knob;
            bar.direction = Scrollbar.Direction.BottomToTop;
            bar.transition = Selectable.Transition.None;
            scroll.verticalScrollbar = bar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        }

        static Text Azuki(Text t)
        {
            if (HudUi.Art != null && HudUi.Art.title != null) t.font = HudUi.Art.title;
            return t;
        }

        static string NoTags(string s) => string.IsNullOrEmpty(s) ? "" : s.Replace("<", "<​");

        static void ItemCell(Transform parent, string name, int icon, string label, int quantity, bool stackable, bool locked, float x, float y, float size,
            int plus = 0, int phase = 0)
        {
            Image cell = HudUi.Img(parent, name, ListSpec.SlotEmpty, x, y, size, size);
            if (icon >= 0)
                ItemIcon(cell.transform, "Icon", icon, 0, 0, size);
            else
                HudUi.Para(cell.transform, "Name", label, ListSpec.ItemCell.NameSize, Muted, false, TextAnchor.MiddleCenter, ListSpec.ItemCell.NamePad,
                    ListSpec.ItemCell.NamePad, size - 2 * ListSpec.ItemCell.NamePad, size - 2 * ListSpec.ItemCell.NamePad);
            float k = size / InfoSpec.Slot.Base;
            ItemSlotFx.Attach(cell.rectTransform, plus, phase, k);
            if (ItemSlotRules.ShowPlus(plus)) Corner(cell.transform, "Plus", "+" + plus, PlusInk, size, k);
            if (ItemSlotRules.ShowQuantity(stackable ? ItemSlotRules.StackableMin : 1, quantity))
                Corner(cell.transform, "Qty", ItemSlotRules.Quantity(quantity), Color.white, size, k);
            if (locked) HudUi.Img(cell.transform, "Lock", ListSpec.ItemCell.Lock, ListSpec.ItemCell.LockRect);
        }

        static Image IconTab(Transform parent, string label, string icon, bool active, float x, float y, float w, float h, Action click,
            float iconSize = ListSpec.IconTab.IconSize)
        {
            Image tab = Tab(parent, label, active, x, y, w, h, click);
            Text t = tab.transform.Find("Label").GetComponent<Text>();
            float tw = t.preferredWidth / HudStageSpec.Scale, total = iconSize + ListSpec.IconTab.Gap + tw, x0 = (w - total) / 2;
            HudUi.Img(tab.transform, "Icon", icon, x0, (h - iconSize) / 2, iconSize, iconSize);
            HudUi.Put(t.rectTransform, x0 + iconSize + ListSpec.IconTab.Gap, 0, tw + ListSpec.IconTab.LabelPad, h);
            t.alignment = TextAnchor.MiddleLeft;
            return tab;
        }

        internal static Image ItemSlot(Transform parent, string name, ItemStack it, float x, float y, float size, Action click)
        {
            ItemDef d = Items.Get(it.ItemId);
            Sprite icon = d != null ? ItemArt.Icon(d.icon) : null;
            Image cell;
            if (icon != null)
            {
                cell = UiKit.Image(name, parent, Color.white, icon);
                HudUi.Put(cell.rectTransform, x, y, size, size);
            }
            else
            {
                cell = Card(parent, name, HudCommonSpec.RowCard, x, y, size, size);
                HudUi.Para(cell.transform, "Name", d?.name ?? it.ItemId.ToString(), HudListSpec.ItemCell.NameSize, Muted, false, TextAnchor.MiddleCenter,
                    HudListSpec.ItemCell.NamePad, HudListSpec.ItemCell.NamePad, size - HudListSpec.ItemCell.NamePad * 2, size - HudListSpec.ItemCell.NamePad * 2);
            }
            float k = size / InfoSpec.Slot.Base;
            ItemSlotFx.Attach(cell.rectTransform, it.Plus, SlotFx.Phase(it.Uid, it), k);
            if (ItemSlotRules.Broken(it.Durability, it.MaxDurabilityOf(d)))
                HudUi.Img(cell.transform, "Broken", InfoSpec.Slot.Broken, size - (InfoSpec.Slot.BrokenW + InfoSpec.Slot.BrokenInset) * k,
                    InfoSpec.Slot.BrokenInset * k, InfoSpec.Slot.BrokenW * k, InfoSpec.Slot.BrokenH * k);
            Rect lr = InfoSpec.Slot.LockRect;
            if (it.Locked) HudUi.Img(cell.transform, "Lock", HudListSpec.ItemCell.Lock, lr.x * k, lr.y * k, lr.width * k, lr.height * k);
            if (ItemSlotRules.ShowPlus(it.Plus)) Corner(cell.transform, "Plus", "+" + it.Plus, PlusInk, size, k);
            if (ItemSlotRules.ShowQuantity(d?.stack ?? 1, it.Quantity)) Corner(cell.transform, "Qty", ItemSlotRules.Quantity(it.Quantity), Color.white, size, k);
            if (click != null) HudUi.Click(cell, click);
            else cell.raycastTarget = false;
            return cell;
        }

        static Text Corner(Transform cell, string name, string text, Color color, float size, float k)
        {
            const float inset = InfoSpec.Slot.CornerInset, box = InfoSpec.Slot.CornerBoxH;
            return HudUi.Txt(cell, name, text, InfoSpec.Slot.CornerSize * k, color, true, TextAnchor.LowerRight, 0, size - (inset + box) * k,
                size - inset * k, box * k, Edge.TL, HudFontSpec.Outline, Color.black);
        }

        static Image ItemIcon(Transform parent, string name, int icon, float x, float y, float size)
        {
            Image img = HudUi.Img(parent, name, ItemArtSpec.KeyPrefix + icon, x, y, size, size);
            if (img.sprite == null && ItemArt.Icon(icon) is Sprite sp) { img.sprite = sp; img.color = Color.white; }
            return img;
        }

        public static string Dots(long v) =>
            v < HudCommonSpec.GroupFrom ? v.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : v.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.');

        void HudToast(string text)
        {
            if (!string.IsNullOrEmpty(text)) UiKit.Toast(_hudRoot, text);
        }
    }
}
