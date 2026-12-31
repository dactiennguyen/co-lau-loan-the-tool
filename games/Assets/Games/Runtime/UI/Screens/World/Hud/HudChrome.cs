using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Common;
using Games.Core.Items;
using Games.Core.Map;
using Games.Core.Smith;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using InfoSpec = Games.UI.Specs.HudItemInfoSpec;
using ListSpec = Games.UI.Specs.HudListSpec;
using WelfareSpec = Games.UI.Specs.HudWelfareSpec;

namespace Games.UI.Screens
{
    /// <summary>
    /// Hàm dựng và màu dùng chung của các cửa sổ HUD (khung, nút, tab, cuộn, ô đồ, ô quà). Không giữ trạng thái. Cửa sổ dùng qua
    /// <c>using static Games.UI.Screens.HudChrome;</c> nên thân hàm gọi thẳng <c>Panel(…)</c>, <c>Btn(…)</c> như trước khi tách.
    /// Phần cần trạng thái của cửa sổ đang mở (<c>Begin</c>, <c>Dialog</c>, <c>Win</c>, <c>Close</c>) nằm ở <see cref="HudWindows"/>,
    /// cửa sổ gọi qua <see cref="HudWindowBase"/>.
    /// </summary>
    static class HudChrome
    {
        internal static readonly Color Ink = UiColor.Of(Palette.Navy);
        internal static readonly Color GroupInk = UiColor.Of(Palette.Blue);
        internal static readonly Color Muted = UiColor.Of(Palette.Hud.Muted);

        internal static readonly Color SlateInk = UiColor.Of(Palette.Hud.Slate);
        internal static readonly Color AmberInk = UiColor.Of(Palette.Hud.Amber);
        internal static readonly Color OwnedInk = UiColor.Of(Palette.Hud.OwnedGreen);
        internal static readonly Color ForestInk = UiColor.Of(Palette.Gdx.Forest);
        internal static readonly Color LightGrayInk = UiColor.Of(Palette.Gdx.LightGray);

        internal static string Offline => L.T("common.error.not_connected");

        internal static readonly Color SqbGray = UiColor.Of(Palette.Gray), SqbOrange = UiColor.Of(Palette.Orange),
            SqbTeal = UiColor.Of(Palette.DarkGreen), SqbPale = UiColor.Of(Palette.PaleBlue);
        internal static readonly Color GdxRed = Color.red;

        internal static ItemCatalog Items => ItemArt.Catalog;

        static readonly Color[] QualityInk =
        {
            UiColor.Of(Palette.QualityCommon), UiColor.Of(Palette.QualityRare), UiColor.Of(Palette.QualityPrecious), UiColor.Of(Palette.QualityEpic),
        };
        internal static Color QualityOf(Quality q) => q >= Quality.Common && (int)q < QualityInk.Length ? QualityInk[(int)q] : Ink;
        internal static readonly Color StatInk = Color.blue, TextInk = Color.black;
        static readonly Color PlusInk = UiColor.Of(Palette.Name.Gold);

        // Màu chữ của các trang quà (Phúc lợi, Nạp đầu, Nạp Kim).
        internal static readonly Color GiftInk = UiColor.Of(Palette.Gift.Ink), GiftAccent = UiColor.Of(Palette.Gift.Accent);

        /// <summary>Đổi ô viết theo stage dọc thật (x, y từ góc trên trái) sang toạ độ <see cref="HudWindows.Dialog(string, string, Rect, Vector4)"/>
        /// (neo giữa, khung thiết kế ngang 1068×500).</summary>
        internal static Rect FromStage(Rect r)
        {
            (int sw, int sh) = StageSize.Current();
            return new Rect(r.x + (HudStageSpec.Width - sw) / 2f, r.y + (HudStageSpec.Height - sh) / 2f, r.width, r.height);
        }

        /// <summary>Bốn ảnh góc của khung (<see cref="Corners"/>).</summary>
        internal readonly struct FrameCorners
        {
            public readonly Image TopLeft, TopRight, BottomLeft, BottomRight;

            public FrameCorners(Image topLeft, Image topRight, Image bottomLeft, Image bottomRight)
            {
                TopLeft = topLeft;
                TopRight = topRight;
                BottomLeft = bottomLeft;
                BottomRight = bottomRight;
            }
        }

        internal static FrameCorners Corners(RectTransform f, float w, float h)
        {
            const float c = HudFrameSpec.Corner.Size;
            Image tl = UiKit.Img(f, "CornerTL", HudFrameSpec.Corner.TL, 0, 0, c, c);
            Image tr = UiKit.Img(f, "CornerTR", HudFrameSpec.Corner.TR, w - c, 0, c, c);
            Image bl = UiKit.Img(f, "CornerBL", HudFrameSpec.Corner.BL, 0, h - c, c, c);
            Image br = UiKit.Img(f, "CornerBR", HudFrameSpec.Corner.BR, w - c, h - c, c, c);
            return new FrameCorners(tl, tr, bl, br);
        }

        /// <summary>Tấm tên và nút đóng của <see cref="DialogFrame"/>.</summary>
        internal readonly struct DialogChrome
        {
            public readonly Image Frame, Close;
            public readonly Text Title;

            public DialogChrome(Image frame, Text title, Image close)
            {
                Frame = frame;
                Title = title;
                Close = close;
            }
        }

        /// <summary>
        /// Khung xanh <c>ui/x1</c> ở ô <paramref name="r"/> của <paramref name="parent"/>, dựng như khung Pháp sư / Chế tạo /
        /// <see cref="HudWindows.Dialog(string, string, float, float, float, float, float, float, float, float)"/>: khung 9 mảnh + 4 góc,
        /// tấm tên giữa trên, nút đóng góc trên phải. Nội dung dựng sau nằm trên nút đóng: đừng phủ góc đó.
        /// </summary>
        internal static DialogChrome DialogFrame(Transform parent, Rect r, string title, Action close)
        {
            float w = r.width, h = r.height;
            Image frame = UiKit.Nine(parent, "Frame", HudFrameSpec.Dialog.Frame, HudFrameSpec.Dialog.FrameSlice, r);
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            Corners(f, w, h);
            const float plateW = HudFrameSpec.Dialog.PlateW, plateH = HudFrameSpec.Dialog.PlateH, closeSize = HudFrameSpec.Dialog.CloseSize;
            Image plate = UiKit.Nine(f, "TitlePlate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, (w - plateW) / 2, HudFrameSpec.Dialog.PlateTop, plateW,
                plateH);
            Text t = UiKit.Txt(plate.transform, "Title", title, TextStyle.Heading(HudFrameSpec.Dialog.TitleSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline),
                0, 0, plateW, plateH);
            Image x = UiKit.Img(f, "Close", HudFrameSpec.Dialog.Close, w - closeSize, 0, closeSize, closeSize);
            UiKit.Click(x, close);
            return new DialogChrome(frame, t, x);
        }

        internal static Image Panel(Transform parent, string name, float x, float y, float w, float h) =>
            UiKit.Nine(parent, name, HudFrameSpec.Panel.Key, HudFrameSpec.Panel.Slice, x, y, w, h);

        internal static Image Panel(Transform parent, string name, Rect r) => Panel(parent, name, r.x, r.y, r.width, r.height);

        internal static Image Card(Transform parent, string name, string key, float x, float y, float w, float h) =>
            UiKit.Nine(parent, name, key, HudCommonSpec.RowCardSlice, x, y, w, h);

        internal static Image Card(Transform parent, string name, string key, Rect r) => Card(parent, name, key, r.x, r.y, r.width, r.height);

        internal static Button Btn(Transform parent, string label, bool blue, float x, float y, float w, float h, Action click)
        {
            string key = blue ? HudFrameSpec.Button.Blue : HudFrameSpec.Button.Gray;
            Image bg = UiKit.Nine(parent, label, key, HudFrameSpec.Button.Slice, x, y, w, h);
            UiKit.Txt(bg.transform, "Label", label, TextStyle.Heading(HudFrameSpec.Button.FontSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, w, h);
            return UiKit.Click(bg, click);
        }

        internal static Button Btn(Transform parent, string label, bool blue, Rect r, Action click) =>
            Btn(parent, label, blue, r.x, r.y, r.width, r.height, click);

        internal static Image Tab(Transform parent, string label, bool active, float x, float y, float w, float h, Action click) =>
            Tab(parent, label, active, x, y, w, h, click, out _);

        /// <param name="text">chữ của tab (con <c>Label</c>).</param>
        internal static Image Tab(Transform parent, string label, bool active, float x, float y, float w, float h, Action click, out Text text)
        {
            Image bg = UiKit.Nine(parent, label, active ? HudFrameSpec.Tab.Active : HudFrameSpec.Tab.Normal, HudFrameSpec.Tab.Slice, x, y, w, h);
            text = UiKit.Txt(bg.transform, "Label", label, TextStyle.Heading(HudFrameSpec.Tab.FontSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, w, h);
            UiKit.Click(bg, click);
            return bg;
        }

        internal static Image Tab(Transform parent, string label, bool active, Rect r, Action click) =>
            Tab(parent, label, active, r.x, r.y, r.width, r.height, click);

        internal static void SetTab(Image tab, bool active)
        {
            tab.sprite = UiKit.Sliced(active ? HudFrameSpec.Tab.Active : HudFrameSpec.Tab.Normal, HudFrameSpec.Tab.Slice);
            Outline o = tab.GetComponentInChildren<Outline>();
            if (o != null) o.effectColor = Color.black;
        }

        internal static RectTransform Scroll(Transform parent, string name, float x, float y, float w, float h, out ScrollRect scroll)
        {
            RectTransform view = UiKit.Node(parent, name, x, y, w, h);
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node("Content", view);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0, h * HudStageSpec.Scale);
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = UiKitSpec.Scroll.Sensitivity;
            return content;
        }

        internal static RectTransform Scroll(Transform parent, string name, Rect r, out ScrollRect scroll) =>
            Scroll(parent, name, r.x, r.y, r.width, r.height, out scroll);

        /// <summary>
        /// Khung cuộn của lưới ô món: vùng cắt nới ra <see cref="InfoSpec.Fx.MaskBleed"/> mỗi bên (phần lề trống của bảng) để lửa và sét
        /// của viền +17…+20 ở hàng, cột ngoài cùng không bị xén phẳng.
        /// </summary>
        internal static RectTransform SlotScroll(Transform parent, string name, float x, float y, float w, float h)
        {
            RectTransform content = Scroll(parent, name, x, y, w, h, out ScrollRect scroll);
            scroll.GetComponent<RectMask2D>().padding = -InfoSpec.Fx.MaskBleed * HudStageSpec.Scale * Vector4.one;
            return content;
        }

        internal static RectTransform SlotScroll(Transform parent, string name, Rect r) => SlotScroll(parent, name, r.x, r.y, r.width, r.height);

        internal static void ContentHeight(RectTransform content, float h) => content.sizeDelta = new Vector2(0, h * HudStageSpec.Scale);

        internal static Button ColorBtn(Transform parent, string label, string style, float x, float y, float w, float h, Action click, float size = CommonSpec.Button.FontSize,
            float labelDy = 0)
        {
            string key = CommonSpec.Button.Prefix + style;
            Image bg = UiKit.Nine(parent, label, key, HudFrameSpec.Button.Slice, x, y, w, h);
            Color stroke = Color.black;
            UiKit.Txt(bg.transform, "Label", label, TextStyle.Heading(size, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline, stroke), 0, labelDy, w, h);
            return UiKit.Click(bg, click);
        }

        internal static Button ColorBtn(Transform parent, string label, string style, Rect r, Action click, float size = CommonSpec.Button.FontSize,
            float labelDy = 0) =>
            ColorBtn(parent, label, style, r.x, r.y, r.width, r.height, click, size, labelDy);

        internal static Image CheckBox(Transform parent, string label, bool on, float x, float y, Action<bool> changed, float size = CommonSpec.Check.FontSize,
            float box = CommonSpec.Check.Box, bool bold = false, float labelH = CommonSpec.Check.LabelH, float labelDy = 0,
            string onArt = CommonSpec.Check.On, string offArt = CommonSpec.Check.Off)
        {
            Image b = UiKit.Img(parent, "Check " + label, on ? onArt : offArt, x, y, box, box);
            Text t = string.IsNullOrEmpty(label) ? null
                : UiKit.Txt(parent, "CheckLabel " + label, label, new TextStyle(size, Ink, bold, TextAnchor.MiddleLeft), x + box + CommonSpec.Check.LabelGap,
                    y + box / 2 - labelH / 2 + labelDy, CommonSpec.Check.LabelW, labelH);
            bool state = on;
            void Toggle()
            {
                state = !state;
                UiKit.SetSprite(b, state ? onArt : offArt);
                changed?.Invoke(state);
            }
            UiKit.Click(b, Toggle);
            if (t != null) UiKit.Click(t, Toggle).transition = Selectable.Transition.None;
            return b;
        }

        internal static InputField TextField(Transform parent, string name, string placeholder, int max, float x, float y, float w, float h)
        {
            const string bg = CommonSpec.Field.Background;
            var style = new InputStyle
            {
                Sprite = UiKit.Sliced(bg, Vector4.one * CommonSpec.Field.Slice),
                PixelsPerUnitMultiplier = HudArt.Density(bg) / HudStageSpec.Scale,
                Font = HudArt.Current != null ? HudArt.Current.body : null,
                FontSize = Mathf.RoundToInt(CommonSpec.Field.FontSize * HudStageSpec.Scale),
                Text = Ink,
                Placeholder = UiColor.Of(HudColorSpec.InputPlaceholder),
                Caret = Ink,
                Padding = new Vector2(CommonSpec.Field.PadX * HudStageSpec.Scale, CommonSpec.Field.PadY * HudStageSpec.Scale),
                Transition = Selectable.Transition.None,
            };
            InputField input = UiKit.Input(name, parent, placeholder, InputKind.Text, max, style);
            UiKit.Put((RectTransform)input.transform, x, y, w, h);
            return input;
        }

        internal static InputField TextField(Transform parent, string name, string placeholder, int max, Rect r) =>
            TextField(parent, name, placeholder, max, r.x, r.y, r.width, r.height);

        /// <summary>Bề rộng chữ theo đơn vị sân khấu, không lệch theo tỉ lệ canvas lúc dựng (<see cref="UiKit.TextWidth"/>).</summary>
        internal static float TextWidth(Text t) => UiKit.TextWidth(t);

        /// <summary>Đặt chữ xuống dòng ở (x, y) rộng w, trả chiều cao theo số dòng (Cẩm nang, Chat thế giới).</summary>
        internal static float WrapHeight(Text t, float x, float y, float w)
        {
            t.verticalOverflow = VerticalWrapMode.Overflow;
            UiKit.Put(t.rectTransform, x, y, w * HudGuideSpec.Body.WrapRatio, HudGuideSpec.Body.LineH);
            float h = Mathf.Max(HudGuideSpec.Body.LineH, t.preferredHeight / HudStageSpec.Scale + HudGuideSpec.Body.WrapPad);
            UiKit.Put(t.rectTransform, x, y, w, h);
            return h;
        }

        internal static InputField Field(Transform parent, string name, string placeholder, int max, float x, float y, float w, float h,
            string bgKey = HudCommonSpec.Field.Background, float slice = HudCommonSpec.Field.Slice)
        {
            var style = new InputStyle
            {
                Sprite = HudArt.Current != null ? HudArt.Current.Sliced(bgKey, slice, slice, slice, slice) : null,
                PixelsPerUnitMultiplier = HudArt.Density(bgKey) / HudStageSpec.Scale,
                Font = HudArt.Current != null ? HudArt.Current.body : null,
                FontSize = Mathf.RoundToInt(HudCommonSpec.Field.FontSize * HudStageSpec.Scale),
                Text = Ink,
                Placeholder = HudColorSpec.Gdx.DarkGray,
                Caret = Ink,
                Padding = new Vector2(HudCommonSpec.Field.PadX * HudStageSpec.Scale, HudCommonSpec.Field.PadY * HudStageSpec.Scale),
                Transition = Selectable.Transition.None,
            };
            InputField input = UiKit.Input(name, parent, placeholder, InputKind.Text, max, style);
            UiKit.Put((RectTransform)input.transform, x, y, w, h);
            return input;
        }

        internal static TabStrip TabRow(Transform parent, string name, string[] labels, int active, float x, float y, float w, float h,
            float tabW, float gap, Action<int> pick)
        {
            RectTransform view = UiKit.Node(parent, name, x, y, w, h);
            view.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0);
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node("Content", view);
            content.anchorMin = content.anchorMax = new Vector2(0, 1);
            content.pivot = new Vector2(0, 1);
            float total = labels.Length * tabW + (labels.Length - 1) * gap;
            content.anchoredPosition = new Vector2(-TabScroll(labels.Length, active, tabW, gap, w) * HudStageSpec.Scale, 0);
            content.sizeDelta = new Vector2(Mathf.Max(total, w) * HudStageSpec.Scale, h * HudStageSpec.Scale);
            ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.vertical = false;
            scroll.horizontal = total > w;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            return new TabStrip(labels.Length, (i, click) => Tab(content, labels[i], i == active, (tabW + gap) * i, 0, tabW, h, click), SetTab, pick);
        }

        /// <summary>
        /// Độ cuộn (đơn vị stage) để tab <paramref name="active"/> nằm trọn trong hàng rộng <paramref name="viewW"/> lúc mở: 0 khi đã thấy,
        /// không thì đẩy mép phải tab về mép phải hàng (như BXH Đấu Trường của ảnh DT5 <c>p52</c>, tab "Đấu 151+" sát phải) [Suy luận].
        /// </summary>
        internal static float TabScroll(int count, int active, float tabW, float gap, float viewW)
        {
            float total = count * tabW + Mathf.Max(0, count - 1) * gap;
            if (total <= viewW || active <= 0) return 0;
            float right = Mathf.Min(active, count - 1) * (tabW + gap) + tabW;
            return Mathf.Clamp(right - viewW, 0, total - viewW);
        }

        internal static void VBar(ScrollRect scroll, float viewW, float viewH)
        {
            Transform view = scroll.transform;
            const float barW = ListSpec.VScroll.Width;
            Image track = UiKit.Nine(view, "VScroll", ListSpec.VScroll.Track, ListSpec.VScroll.Slice, viewW - barW, 0, barW, viewH);
            track.raycastTarget = true;
            Image knob = UiKit.Nine(track.transform, "Knob", ListSpec.VScroll.Knob, ListSpec.VScroll.Slice, 0, 0, barW, ListSpec.VScroll.KnobH);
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

        /// <summary>Hình quái: bước đầu của động tác 0 tấm đi (<c>sprite + 1</c>; thiếu thì tấm cục theo hệ, như hộp VS), thu vừa ô
        /// <paramref name="bw"/> × <paramref name="bh"/> theo khung bao các mảnh (giữ tỉ lệ), giữa ngang và giữa dọc;
        /// <paramref name="standing"/>: chân sát đáy ô.</summary>
        internal static void MobImage(Transform parent, int sprite, int element, float x, float y, float bw, float bh, bool standing = false)
        {
            Image holder = UiKit.Image("MobImage", parent, new Color(1, 1, 1, 0));
            holder.raycastTarget = false;
            UiKit.Put(holder.rectTransform, x, y, bw, bh);
            MapEntityArt art = MapEntityArt.Load();
            if (art == null || sprite <= 0 && element < 0) return;
            int sheet = sprite + MapEntityViewSpec.Mob.WalkSheetOffset;
            FxSheet fx = sprite > 0 ? art.Fx(sheet) : null;
            if (fx == null) fx = art.Fx(sheet = MobLabel.BlobSheet(element));
            FxAction a = fx?.Action(0);
            Texture2D tex = art.Picture(sheet);
            if (a == null || tex == null || a.Steps.Length == 0) return;
            int step = Math.Max(0, a.StepAt(0));
            float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
            foreach (FxPiece p in a.Steps[step])
            {
                FxFrame fr = fx.Frames[p.Frame];
                if (fr.Width == 0 || fr.Height == 0) continue;
                x0 = Mathf.Min(x0, p.Dx); y0 = Mathf.Min(y0, p.Dy);
                x1 = Mathf.Max(x1, p.Dx + fr.Width); y1 = Mathf.Max(y1, p.Dy + fr.Height);
            }
            if (x1 <= x0 || y1 <= y0) return;
            // FxView vẽ mảnh ở (Dx, −Dy) · PixelScale · unit (điểm canvas); chọn unit để khung bao vừa ô (đơn vị stage).
            float k = Mathf.Min(bw / (x1 - x0), bh / (y1 - y0)) / FxViewSpec.PixelScale;
            float unit = k * HudStageSpec.Scale, px = FxViewSpec.PixelScale * k;
            var view = new FxView("Mob", holder.rectTransform, fx, tex, unit);
            view.Show(a, step, false);
            float left = (bw - (x1 - x0) * px) / 2 - x0 * px, top = (bh - (y1 - y0) * px) / (standing ? 1 : 2) - y0 * px;
            view.Root.anchoredPosition = new Vector2(left, -top) * HudStageSpec.Scale;
        }

        internal static Text Azuki(Text t)
        {
            if (HudArt.Current != null && HudArt.Current.title != null) t.font = HudArt.Current.title;
            return t;
        }

        internal static string NoTags(string s) => string.IsNullOrEmpty(s) ? "" : s.Replace("<", "<​");

        internal static void ItemCell(Transform parent, string name, int icon, string label, int quantity, bool stackable, bool locked, float x, float y, float size,
            int plus = 0, int phase = 0)
        {
            Image cell = UiKit.Img(parent, name, ListSpec.SlotEmpty, x, y, size, size);
            if (icon >= 0)
                ItemIcon(cell.transform, "Icon", icon, 0, 0, size);
            else
                UiKit.Txt(cell.transform, "Name", label, TextStyle.Body(ListSpec.ItemCell.NameSize, Muted, TextAnchor.MiddleCenter).Wrapped(), ListSpec.ItemCell.NamePad,
                    ListSpec.ItemCell.NamePad, size - 2 * ListSpec.ItemCell.NamePad, size - 2 * ListSpec.ItemCell.NamePad);
            float k = size / InfoSpec.Slot.Base;
            ItemSlotFx.Attach(cell.rectTransform, plus, phase, k);
            if (ItemSlotRules.ShowPlus(plus)) PlusCorner(cell.transform, plus, size, k);
            if (ItemSlotRules.ShowQuantity(stackable ? ItemSlotRules.StackableMin : 1, quantity))
                Corner(cell.transform, "Qty", ItemSlotRules.Quantity(quantity), Color.white, size, k);
            if (locked) UiKit.Img(cell.transform, "Lock", ListSpec.ItemCell.Lock, ListSpec.ItemCell.LockRect);
        }

        internal static Image IconTab(Transform parent, string label, string icon, bool active, float x, float y, float w, float h, Action click,
            float iconSize = ListSpec.IconTab.IconSize)
        {
            Image tab = Tab(parent, label, active, x, y, w, h, click, out Text t);
            float tw = TextWidth(t), total = iconSize + ListSpec.IconTab.Gap + tw, x0 = (w - total) / 2;
            UiKit.Img(tab.transform, "Icon", icon, x0, (h - iconSize) / 2, iconSize, iconSize);
            UiKit.Put(t.rectTransform, x0 + iconSize + ListSpec.IconTab.Gap, 0, tw + ListSpec.IconTab.LabelPad, h);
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
                UiKit.Put(cell.rectTransform, x, y, size, size);
            }
            else
            {
                cell = Card(parent, name, HudCommonSpec.RowCard, x, y, size, size);
                UiKit.Txt(cell.transform, "Name", d?.name ?? it.ItemId.ToString(), TextStyle.Body(HudListSpec.ItemCell.NameSize, Muted, TextAnchor.MiddleCenter).Wrapped(),
                    HudListSpec.ItemCell.NamePad, HudListSpec.ItemCell.NamePad, size - HudListSpec.ItemCell.NamePad * 2, size - HudListSpec.ItemCell.NamePad * 2);
            }
            float k = size / InfoSpec.Slot.Base;
            bool gem = GemSpec.IsGem(it.ItemId); // bảo thạch: Plus là cấp đá, không phải cấp cường hoá
            if (!gem) ItemSlotFx.Attach(cell.rectTransform, it.Plus, SlotFx.Phase(it.Uid, it), k);
            // Cải trang hết hạn dùng chung dấu với đồ hỏng (chủ game chọn 16/12).
            bool broken = it.Term.Ended || ItemSlotRules.Broken(it.Durability, it.MaxDurabilityOf(d));
            if (broken)
                UiKit.Img(cell.transform, "Broken", InfoSpec.Slot.Broken, size - (InfoSpec.Slot.BrokenW + InfoSpec.Slot.BrokenInset) * k,
                    InfoSpec.Slot.BrokenInset * k, InfoSpec.Slot.BrokenW * k, InfoSpec.Slot.BrokenH * k);
            Rect lr = InfoSpec.Slot.LockRect;
            if (it.Locked) UiKit.Img(cell.transform, "Lock", HudListSpec.ItemCell.Lock, lr.x * k, lr.y * k, lr.width * k, lr.height * k);
            if (gem) GemLevelCorner(cell.transform, it.Plus, size, k);
            else if (ItemSlotRules.ShowPlus(it.Plus)) PlusCorner(cell.transform, it.Plus, size, k);
            // Dấu hỏng cũng ở góc trên phải: sao xuống ngay dưới để không che dấu đó.
            if (it.Stars > 0) StarCorner(cell.transform, it.Stars, size, k, broken ? (InfoSpec.Slot.BrokenInset + InfoSpec.Slot.BrokenH) * k : 0);
            if (ItemSlotRules.ShowQuantity(d?.stack ?? 1, it.Quantity)) Corner(cell.transform, "Qty", ItemSlotRules.Quantity(it.Quantity), Color.white, size, k);
            if (click != null) UiKit.Click(cell, click);
            else cell.raycastTarget = false;
            return cell;
        }

        /// <summary>
        /// Khoá của những gì <see cref="ItemSlot"/> vẽ cho <paramref name="it"/> (ảnh, số lượng, +, khoá, hỏng, pha lấp lánh); null khi ô
        /// trống. Cùng khoá thì ô giữ nguyên khi cập nhật tại chỗ (<see cref="HudRun"/>).
        /// </summary>
        internal static object ItemSlotKey(ItemStack it)
        {
            if (it == null) return null;
            ItemDef d = Items.Get(it.ItemId);
            // Không có Uid (gói Online dựng ItemStack mới mỗi lần) thì pha lấp lánh theo đối tượng: để ngoài khoá, ô giữ pha cũ.
            int phase = string.IsNullOrEmpty(it.Uid) ? -1 : SlotFx.Phase(it.Uid, it);
            return (it.ItemId, it.Quantity, it.Plus, it.Locked, it.Durability, it.MaxDurabilityOf(d), it.Term.Ended, phase, it.Stars);
        }

        /// <summary>Cấp bảo thạch: số vàng ở góc trên phải (cùng món khác cấp chỉ khác con số, như số ngày của bùa).</summary>
        static void GemLevelCorner(Transform cell, int level, float size, float k)
        {
            if (level <= 0) return;
            const float inset = HudGemSpec.Slot.LevelInset, box = HudGemSpec.Slot.LevelBoxH;
            Color top = UiColor.Of(Palette.Plus.GoldTop), foot = UiColor.Of(Palette.Plus.GoldFoot), stroke = UiColor.Of(Palette.Plus.GoldStroke);
            UiKit.Txt(cell, "Level", level.ToString(), TextStyle.Heading(HudGemSpec.Slot.LevelSize * k, top, TextAnchor.UpperRight).Graded(foot).Outlined(HudFontSpec.Outline, stroke),
                0, inset * k, size - inset * k, box * k).raycastTarget = false;
        }

        /// <summary>
        /// Số sao của trang bị trong lòng ngôi sao ở góc trên phải, màu sao theo bậc (<see cref="HudGemSpec.Badge"/>). Góc dưới phải là +N, góc
        /// trên trái là khoá. Đồ hỏng / hết hạn: sao nhỏ lại, lùi xuống <paramref name="dy"/> dưới dấu hỏng.
        /// </summary>
        static void StarCorner(Transform cell, int stars, float size, float k, float dy)
        {
            const float inset = HudGemSpec.Slot.StarInset;
            if (dy > 0) k *= HudGemSpec.Slot.BrokenScale;
            float star = HudGemSpec.Slot.StarSize * k, x = size - star - inset * k, y = dy > 0 ? dy : inset * k;
            UiKit.Img(cell, "Star", HudGemSpec.Badge(stars), x, y, star, star).raycastTarget = false;
            Text t = UiKit.Txt(cell, "Stars", stars.ToString(), TextStyle.Heading((stars > 9 ? HudGemSpec.Slot.StarText10 : HudGemSpec.Slot.StarText) * k, Color.white,
                TextAnchor.MiddleCenter).Outlined(HudGemSpec.Slot.StarOutline, HudGemSpec.BadgeInk(stars)), x, y + HudGemSpec.Slot.StarTextDrop * k, star, star);
            t.raycastTarget = false;
        }

        internal static Text Corner(Transform cell, string name, string text, Color color, float size, float k) =>
            Corner(cell, name, text, TextStyle.Heading(InfoSpec.Slot.CornerSize * k, color, TextAnchor.LowerRight).Outlined(HudFontSpec.Outline), size, k);

        static Text Corner(Transform cell, string name, string text, TextStyle style, float size, float k)
        {
            const float inset = InfoSpec.Slot.CornerInset, box = InfoSpec.Slot.CornerBoxH;
            return UiKit.Txt(cell, name, text, style, 0, size - (inset + box) * k, size - inset * k, box * k);
        }

        static void PlusCorner(Transform cell, int plus, float size, float k)
        {
            string text = "+" + plus;
            if (SlotFx.Blaze(plus) == 0)
            {
                Corner(cell, "Plus", text, PlusInk, size, k);
                return;
            }
            bool gold = plus >= SlotFxSpec.BlazeGoldFrom;
            Color top = UiColor.Of(gold ? Palette.Plus.GoldTop : Palette.Plus.FireTop), foot = UiColor.Of(gold ? Palette.Plus.GoldFoot : Palette.Plus.FireFoot),
                stroke = UiColor.Of(gold ? Palette.Plus.GoldStroke : Palette.Plus.FireStroke);
            Corner(cell, "Plus", text, TextStyle.Heading(InfoSpec.Slot.CornerSize * k, top, TextAnchor.LowerRight).Graded(foot).Outlined(HudFontSpec.Outline, stroke), size, k);
        }

        internal static Image ItemIcon(Transform parent, string name, int icon, float x, float y, float size)
        {
            Image img = UiKit.Img(parent, name, ItemArtSpec.KeyPrefix + icon, x, y, size, size);
            if (img.sprite == null && ItemArt.Icon(icon) is Sprite sp) { img.sprite = sp; img.color = Color.white; }
            return img;
        }

        /// <summary>Nhân màu mọi ảnh trong nút (trừ chữ) với <paramref name="k"/>: ô quà đã nhận.</summary>
        internal static void Tint(Transform node, float k)
        {
            foreach (Graphic g in node.GetComponentsInChildren<Graphic>(true))
                if (!(g is Text)) g.color = new Color(g.color.r * k, g.color.g * k, g.color.b * k, g.color.a);
        }

        internal static string Dots(long v) =>
            v < HudCommonSpec.GroupFrom ? v.ToString(System.Globalization.CultureInfo.InvariantCulture)
                : v.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture).Replace(',', '.');

        internal static Button GiftBtn(Transform parent, string label, string key, bool dim, float x, float y, float w, float h, Action click)
        {
            Image bg = UiKit.Nine(parent, label, key, WelfareSpec.Button.Slice, x, y, w, h);
            if (dim) bg.color = HudColorSpec.Gdx.Gray;
            UiKit.Txt(bg.transform, "Label", label, TextStyle.Heading(WelfareSpec.Button.FontSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, w, h);
            return UiKit.Click(bg, click);
        }

        internal static Button GiftBtn(Transform parent, string label, bool enabled, float x, float y, float w, float h, Action click) =>
            GiftBtn(parent, label, WelfareSpec.Button.Yellow, !enabled, x, y, w, h, click);

        internal static Button GiftBtn(Transform parent, string label, bool enabled, Rect r, Action click) =>
            GiftBtn(parent, label, WelfareSpec.Button.Yellow, !enabled, r.x, r.y, r.width, r.height, click);

        // docs/app/hud-windows.md#phúc-lợi-bản-làm-lại: project đặt 05/12: khung ui/x1 thay gift_* (người dùng chọn); ảnh từng vai ở
        // HudWelfareSpec.Frames.

        /// <summary>Ảnh 9 mảnh của một vai khung quà, nhân màu của vai; khoá null thì không vẽ (trả null).</summary>
        internal static Image GiftFrame(Transform parent, string name, GiftArt art, float x, float y, float w, float h)
        {
            if (art.Key == null) return null;
            Image img = UiKit.Nine(parent, name, art.Key, art.Slice, x, y, w, h);
            if (img.sprite != null) img.color = UiColor.Of(art.Tint);
            return img;
        }

        internal static Image GiftFrame(Transform parent, string name, GiftArt art, Rect r) => GiftFrame(parent, name, art, r.x, r.y, r.width, r.height);

        /// <summary>Vòng vàng <paramref name="ring"/> lùi ra <paramref name="pad"/> quanh ô (x, y, w, h); dựng trước thân để nằm sau.</summary>
        internal static Image GiftRing(Transform parent, string name, GiftArt ring, float pad, float x, float y, float w, float h) =>
            GiftFrame(parent, name, ring, x - pad, y - pad, w + 2 * pad, h + 2 * pad);

        /// <summary>Chữ giữa tấm xanh/vàng: trắng viền đen như tab <c>ui/x1</c>.</summary>
        internal static Text PlateText(Transform plate, string name, string text, float size, float x, float y, float w, float h) =>
            UiKit.Txt(plate, name, text, TextStyle.Heading(size, WelfareSpec.Frames.PlateInk, TextAnchor.MiddleCenter).Outlined(WelfareSpec.Frames.PlateOutline), x, y, w, h);

        /// <summary>Nhãn đầu mục (vàng <see cref="WelfareSpec.Frames.HeaderGold"/>, xanh <see cref="WelfareSpec.Frames.HeaderBlue"/>) có chữ giữa.</summary>
        internal static Image GiftHeader(Transform parent, string name, string label, bool gold, float size, float x, float y, float w, float h)
        {
            Image plate = GiftFrame(parent, name, gold ? WelfareSpec.Frames.HeaderGold : WelfareSpec.Frames.HeaderBlue, x, y, w, h);
            PlateText(plate.transform, "Text", label, size, 0, 0, w, h);
            return plate;
        }

        internal static Image GiftHeader(Transform parent, string name, string label, bool gold, float size, Rect r) =>
            GiftHeader(parent, name, label, gold, size, r.x, r.y, r.width, r.height);

        /// <summary>Trạng thái thẻ mốc (<c>WelfareState.Milestone.State</c>: 0 chưa đạt, 1 nhận được, 2 đã nhận).</summary>
        internal enum GiftCardState
        {
            Locked = 0,
            Claimable = 1,
            Claimed = 2,
        }

        internal static GiftCardState CardState(int state) => state == 2 ? GiftCardState.Claimed : state == 1 ? GiftCardState.Claimable : GiftCardState.Locked;

        /// <summary>
        /// Thẻ mốc (Online, thăng cấp, "Ngày N"): một node <paramref name="name"/> ở ô thẻ (số node không đổi theo trạng thái, để
        /// <see cref="HudRun"/> dựng lại đúng chỗ) chứa vòng vàng khi nhận được (đứng trước, nằm sau thân), thân theo trạng thái, tấm nhãn
        /// giữa dọc ở <paramref name="labelMid"/> có chữ <paramref name="label"/> (null: chỉ tấm, chữ vẽ ngoài), dấu tích góc dưới phải khi
        /// đã nhận. Ô quà dựng sau làm con của node này.
        /// </summary>
        internal static RectTransform GiftCardFrame(Transform parent, string name, GiftCardState state, string label, float labelSize, float x, float y, float w,
            float h, float labelMid)
        {
            RectTransform card = UiKit.Node(parent, name, x, y, w, h);
            if (state == GiftCardState.Claimable)
                GiftRing(card, "Ring", WelfareSpec.Frames.CardClaimableRing, WelfareSpec.Frames.RingPad, 0, 0, w, h);
            GiftArt body = state == GiftCardState.Claimed ? WelfareSpec.Frames.CardDone
                : state == GiftCardState.Claimable ? WelfareSpec.Frames.CardClaimable : WelfareSpec.Frames.CardBody;
            GiftFrame(card, "Body", body, 0, 0, w, h);
            const float inset = WelfareSpec.Frames.LabelInset, lh = WelfareSpec.Frames.LabelH;
            GiftArt plateArt = state == GiftCardState.Claimed ? WelfareSpec.Frames.CardLabelDone
                : state == GiftCardState.Claimable ? WelfareSpec.Frames.CardLabelClaimable : WelfareSpec.Frames.CardLabel;
            GiftFrame(card, "Plate", plateArt, inset, labelMid - lh / 2, w - 2 * inset, lh);
            if (label != null) PlateText(card, "Label", label, labelSize, inset, labelMid - lh / 2, w - 2 * inset, lh);
            if (state == GiftCardState.Claimed)
            {
                const float size = WelfareSpec.Frames.DoneCheckSize, pad = WelfareSpec.Frames.DoneCheckInset;
                UiKit.Img(card, "Done", WelfareSpec.Frames.DoneCheck, w - pad - size, h - pad - size, size, size);
            }
            return card;
        }

        internal static string ShortQty(int q) =>
            q >= WelfareSpec.Million
                ? (q / (float)WelfareSpec.Million).ToString(WelfareSpec.MillionFormat, System.Globalization.CultureInfo.InvariantCulture) + WelfareSpec.MillionSuffix
                : q >= WelfareSpec.KiloFrom ? (q / WelfareSpec.Kilo) + WelfareSpec.KiloSuffix : q.ToString();

        internal static void GiftCell(Transform parent, string name, WelfareState.Reward r, bool dim, float x, float y, float size = WelfareSpec.Cell.Size, string qty = null)
        {
            Image cell = UiKit.Img(parent, name, WelfareSpec.Cell.Frame, x, y, size, size);
            Image icon = null;
            if (r.Icon >= 0)
                icon = UiKit.Img(cell.transform, "Icon", ItemArtSpec.KeyPrefix + r.Icon, size * WelfareSpec.Cell.IconInset,
                    size * WelfareSpec.Cell.IconInset, size * WelfareSpec.Cell.IconScale, size * WelfareSpec.Cell.IconScale);
            else
                UiKit.Txt(cell.transform, "Name", r.Name, TextStyle.Body(HudListSpec.ItemCell.NameSize, Muted, TextAnchor.MiddleCenter).Wrapped(), HudListSpec.ItemCell.NamePad,
                    HudListSpec.ItemCell.NamePad, size - 2 * HudListSpec.ItemCell.NamePad, size - 2 * HudListSpec.ItemCell.NamePad);
            if (dim)
            {
                cell.color = UiColor.Of(HudColorSpec.GiftLockedCell);
                if (icon != null) icon.color = WelfareSpec.Colors.DimIcon;
            }
            UiKit.Txt(cell.transform, "Qty", qty ?? ShortQty(r.Quantity), TextStyle.Heading(HudListSpec.ItemCell.QuantitySize, dim ? UiColor.Of(HudColorSpec.GiftDimQuantity) : Color.white, TextAnchor.LowerRight).Outlined(HudFontSpec.Outline), 0, 0, size - WelfareSpec.Cell.QuantityInsetX, size);
            if (r.Locked) UiKit.Img(cell.transform, "Lock", HudListSpec.ItemCell.Lock, HudListSpec.ItemCell.LockRect);
        }

        /// <summary>Hàng nút giữa, dưới bảng chi tiết (Chi tiết món, Cộng điểm, Chi tiết Chợ trời); mỗi nút rộng theo chữ.</summary>
        /// <returns>các nút theo thứ tự của <paramref name="buttons"/>.</returns>
        internal static List<Image> ButtonRow(RectTransform f, float w, float by, List<(string label, Action act)> buttons)
        {
            var made = new List<Image>(buttons.Count);
            const float bh = InfoSpec.ButtonH, gap = InfoSpec.ButtonGap;
            var widths = new List<float>();
            foreach ((string label, Action act) bt in buttons)
            {
                Text probe = UiKit.Txt(f, "Probe", bt.label, TextStyle.Body(InfoSpec.ProbeSize, Color.white, TextAnchor.MiddleCenter), 0, 0, InfoSpec.ProbeBox, InfoSpec.ProbeBox);
                widths.Add(TextWidth(probe) + InfoSpec.ButtonPad);
                UnityEngine.Object.DestroyImmediate(probe.gameObject);
            }
            float total = gap * Mathf.Max(0, buttons.Count - 1);
            foreach (float buttonW in widths) total += buttonW;
            float bx = (w - total) / 2;
            for (int i = 0; i < buttons.Count; i++)
            {
                Image bg = UiKit.Nine(f, buttons[i].label, HudFrameSpec.Button.Blue, InfoSpec.ButtonSlice, bx, by, widths[i], bh);
                UiKit.Txt(bg.transform, "Label", buttons[i].label, TextStyle.Heading(InfoSpec.ButtonSize, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline, UiColor.Of(Palette.Hud.TitleStroke)), 0, 0, widths[i], bh);
                UiKit.Click(bg, buttons[i].act);
                made.Add(bg);
                bx += widths[i] + gap;
            }
            // docs/app/hud-windows.md#phím-enter-ở-bảng-chi-tiết: Enter bấm nút đầu (một nút thì chính nút đó).
            if (made.Count > 0) made[0].gameObject.AddComponent<UiEnterPress>();
            return made;
        }

        /// <summary>Dời mọi con của ô trong bảng chi tiết vào một khung cuộn dọc (nội dung cao <paramref name="contentH"/>).</summary>
        internal static void ScrollBody(RectTransform body, float contentH, float viewH)
        {
            RectTransform view = UiKit.Node("Scroll", body);
            UiKit.Stretch(view);
            view.gameObject.AddComponent<Image>().color = Color.clear;
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform content = UiKit.Node("Content", view);
            content.anchorMin = new Vector2(0, 1);
            content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0, 1);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0, Mathf.Max(viewH, contentH) * HudStageSpec.Scale);
            var kids = new List<Transform>();
            for (int i = 0; i < body.childCount; i++)
                if (body.GetChild(i) != view) kids.Add(body.GetChild(i));
            foreach (Transform t in kids) t.SetParent(content, false);
            ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = content;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = UiKitSpec.Scroll.Sensitivity;
        }

        internal static void EmptySlot(Transform parent, string name, float x, float y, float size) => UiKit.Img(parent, name, HudListSpec.SlotEmpty, x, y, size, size);

        internal static int WrappedLines(Text t, float width)
        {
            TextGenerationSettings settings = t.GetGenerationSettings(new Vector2(width * HudStageSpec.Scale, 0));
            settings.verticalOverflow = VerticalWrapMode.Overflow;
            TextGenerator gen = t.cachedTextGeneratorForLayout;
            gen.Populate(t.text, settings);
            return Mathf.Max(1, gen.lineCount);
        }

        /// <summary>Nút nền da có chữ viền (Chợ trời).</summary>
        internal static Button SkinBtn(Transform parent, string label, string key, float x, float y, float w, float h, Action click, float size)
        {
            Image bg = UiKit.Nine(parent, label, key, HudFrameSpec.Button.Slice, x, y, w, h);
            UiKit.Txt(bg.transform, "Label", label, TextStyle.Heading(size, Color.white, TextAnchor.MiddleCenter).Outlined(HudFontSpec.Outline), 0, 0, w, h);
            return UiKit.Click(bg, click);
        }
    }
}
