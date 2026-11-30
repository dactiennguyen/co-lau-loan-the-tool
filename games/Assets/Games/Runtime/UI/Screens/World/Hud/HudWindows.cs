using System;
using Games.Core.Specs;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using MenuSpec = Games.UI.Specs.HudFrameSpec.Menu;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public static readonly Color Ink = UiColor.Of(Palette.Navy);
        public static readonly Color GroupInk = UiColor.Of(Palette.Blue);
        public static readonly Color Muted = UiColor.Of(Palette.Hud.Muted);

        readonly RectTransform hudRoot;
        readonly WorldHud hud;
        RectTransform layer;
        GameObject current;
        string currentName;

        public HudWindows(RectTransform hudRoot, WorldHud hud)
        {
            this.hudRoot = hudRoot;
            this.hud = hud;
        }

        RectTransform Layer
        {
            get
            {
                if (layer == null) layer = Hu.Fill(hudRoot, "Windows");
                layer.SetAsLastSibling();
                return layer;
            }
        }

        public string Current => current != null ? currentName : null;

        public void Close()
        {
            if (current != null) UnityEngine.Object.Destroy(current);
            current = null;
            currentName = null;
        }

        RectTransform Begin(string name, bool outsideCloses)
        {
            Close();
            Image block = UiKit.Image(name, Layer, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            if (outsideCloses) Hu.Click(block, Close).transition = Selectable.Transition.None;
            current = block.gameObject;
            currentName = name;
            return block.rectTransform;
        }

        RectTransform Dialog(string name, string title, float x, float y, float w, float h,
            float growL = 0, float growT = 0, float growR = 0, float growB = 0)
        {
            RectTransform root = Begin(name, false);
            float fw = w + growL + growR, fh = h + growT + growB;
            Image frame = Hu.Nine(root, "Frame", HudFrameSpec.Dialog.Frame, HudFrameSpec.Dialog.FrameSlice, x - growL, y - growT, fw, fh, Edge.C);
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            Corners(f, fw, fh);
            const float plateW = HudFrameSpec.Dialog.PlateW, plateH = HudFrameSpec.Dialog.PlateH;
            Image plate = Hu.Nine(f, "TitlePlate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, (fw - plateW) / 2,
                HudFrameSpec.Dialog.PlateTop, plateW, plateH);
            Hu.Txt(plate.transform, "Title", title, HudFrameSpec.Dialog.TitleSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, plateW, plateH,
                Edge.TL, HudFontSpec.Outline, Color.black);
            RectTransform content = Hu.Node(f, "Content", growL, growT, w, h);
            const float closeSize = HudFrameSpec.Dialog.CloseSize;
            Image close = Hu.Img(f, "Close", HudFrameSpec.Dialog.Close, fw - closeSize, 0, closeSize, closeSize);
            Hu.Click(close, Close);
            return content;
        }

        RectTransform Dialog(string name, string title, Rect box, Vector4 grow = default) =>
            Dialog(name, title, box.x, box.y, box.width, box.height, grow.x, grow.y, grow.z, grow.w);

        void Corners(RectTransform f, float w, float h)
        {
            const float c = HudFrameSpec.Corner.Size;
            Hu.Img(f, "CornerTL", HudFrameSpec.Corner.TL, 0, 0, c, c);
            Hu.Img(f, "CornerTR", HudFrameSpec.Corner.TR, w - c, 0, c, c);
            Hu.Img(f, "CornerBL", HudFrameSpec.Corner.BL, 0, h - c, c, c);
            Hu.Img(f, "CornerBR", HudFrameSpec.Corner.BR, w - c, h - c, c, c);
        }

        static Image Panel(Transform parent, string name, float x, float y, float w, float h) =>
            Hu.Nine(parent, name, HudFrameSpec.Panel.Key, HudFrameSpec.Panel.Slice, x, y, w, h);

        static Image Panel(Transform parent, string name, Rect r) => Panel(parent, name, r.x, r.y, r.width, r.height);

        static Image Card(Transform parent, string name, string key, float x, float y, float w, float h) =>
            Hu.Nine(parent, name, key, HudGroupASpec.RowCardSlice, x, y, w, h);

        static Image Card(Transform parent, string name, string key, Rect r) => Card(parent, name, key, r.x, r.y, r.width, r.height);

        static Text Label(Transform parent, string name, string text, float size, Color color, bool bold, TextAnchor align,
            float x, float y, float w, float h) => Hu.Txt(parent, name, text, size, color, bold, align, x, y, w, h);

        static Text Label(Transform parent, string name, string text, float size, Color color, bool bold, TextAnchor align,
            Rect r) => Hu.Txt(parent, name, text, size, color, bold, align, r.x, r.y, r.width, r.height);

        static Button Btn(Transform parent, string label, bool blue, float x, float y, float w, float h, Action click)
        {
            string key = blue ? HudFrameSpec.Button.Blue : HudFrameSpec.Button.Gray;
            Image bg = Hu.Nine(parent, label, key, HudFrameSpec.Button.Slice, x, y, w, h);
            Hu.Txt(bg.transform, "Label", label, HudFrameSpec.Button.FontSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, w, h, Edge.TL,
                HudFontSpec.Outline, Color.black);
            return Hu.Click(bg, click);
        }

        static Button Btn(Transform parent, string label, bool blue, Rect r, Action click) =>
            Btn(parent, label, blue, r.x, r.y, r.width, r.height, click);

        static Image Tab(Transform parent, string label, bool active, float x, float y, float w, float h, Action click)
        {
            Image bg = Hu.Nine(parent, label, active ? HudFrameSpec.Tab.Active : HudFrameSpec.Tab.Normal, HudFrameSpec.Tab.Slice, x, y, w, h);
            Hu.Txt(bg.transform, "Label", label, HudFrameSpec.Tab.FontSize, Color.white, true, TextAnchor.MiddleCenter, 0, 0, w, h, Edge.TL,
                HudFontSpec.Outline, Color.black);
            Hu.Click(bg, click);
            return bg;
        }

        static Image Tab(Transform parent, string label, bool active, Rect r, Action click) =>
            Tab(parent, label, active, r.x, r.y, r.width, r.height, click);

        static void SetTab(Image tab, bool active)
        {
            tab.sprite = Hu.Sliced(active ? HudFrameSpec.Tab.Active : HudFrameSpec.Tab.Normal, HudFrameSpec.Tab.Slice);
            var o = tab.GetComponentInChildren<Outline>();
            if (o != null) o.effectColor = Color.black;
        }

        static RectTransform Scroll(Transform parent, string name, float x, float y, float w, float h, out ScrollRect scroll)
        {
            RectTransform view = Hu.Node(parent, name, x, y, w, h);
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

        static RectTransform Scroll(Transform parent, string name, Rect r, out ScrollRect scroll) =>
            Scroll(parent, name, r.x, r.y, r.width, r.height, out scroll);

        static void ContentHeight(RectTransform content, float h) => content.sizeDelta = new Vector2(0, h * HudStageSpec.Scale);

        public void Todo(string title)
        {
            RectTransform f = Dialog("Todo", title, HudFrameSpec.Todo.Box);
            Label(f, "Text", "Chưa làm", HudFrameSpec.Todo.FontSize, Ink, false, TextAnchor.MiddleCenter, HudFrameSpec.Todo.Text);
        }

        public void Menu()
        {
            RectTransform root = Begin("Menu", true);
            Image frame = Hu.Nine(root, "Frame", HudFrameSpec.Panel.Plain, MenuSpec.FrameSlice, MenuSpec.Box, Edge.TR);
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            Corners(f, MenuSpec.Box.width, MenuSpec.Box.height);
            Label(f, "Title", "Menu", MenuSpec.TitleSize, Ink, false, TextAnchor.MiddleCenter, MenuSpec.Title);

            RectTransform content = Scroll(f, "Items", MenuSpec.Items, out _);
            var groups = new (string name, (string icon, string label, Action open)[] items)[]
            {
                ("Nhân vật", new (string, string, Action)[]
                {
                    (MenuSpec.Character, "Nhân vật", () => hud.OpenSelf(0)),
                    (MenuSpec.Titles, "Danh hiệu", Titles),
                    (MenuSpec.Quests, "Nhiệm vụ", () => Quests()),
                    (MenuSpec.BaoDien, "Bảo điển", BaoDien),
                }),
                ("Xã hội", new (string, string, Action)[]
                {
                    (MenuSpec.Friends, "Bạn bè", Friends),
                    (MenuSpec.Clan, "Sứ quân", () => Clan()),
                    (MenuSpec.World, "Thế Giới", World),
                    (MenuSpec.Community, "Cộng đồng", Community),
                }),
                ("Thương quán", new (string, string, Action)[]
                {
                    (MenuSpec.Market, "Bảo Các", Market),
                    (HudClusterSpec.Round.Topup, "Nạp Lượng", TopUp),
                    (MenuSpec.Ranking, "BXH", Ranking),
                }),
                ("Hệ thống", new (string, string, Action)[]
                {
                    (MenuSpec.Guide, "Cẩm nang", Guide),
                    (MenuSpec.Settings, "Cài đặt", Settings),
                    (MenuSpec.Logout, "Đăng xuất", hud.AskLogout),
                }),
            };
            for (int g = 0; g < groups.Length; g++)
            {
                float top = MenuSpec.GroupTop + MenuSpec.GroupStep * g;
                Label(content, groups[g].name, groups[g].name, MenuSpec.GroupSize, GroupInk, false, TextAnchor.MiddleLeft,
                    MenuSpec.GroupLabelX, top - MenuSpec.GroupLabelRise, MenuSpec.GroupLabelW, MenuSpec.GroupLabelH);
                for (int i = 0; i < groups[g].items.Length; i++)
                {
                    var item = groups[g].items[i];
                    float cx = MenuSpec.ColumnX + MenuSpec.ColumnStep * i - MenuSpec.OriginX;
                    Image icon = Hu.Img(content, item.label, item.icon, cx - MenuSpec.IconSize / 2, top + MenuSpec.IconDy - MenuSpec.IconSize / 2,
                        MenuSpec.IconSize, MenuSpec.IconSize);
                    Action open = item.open;
                    Hu.Click(icon, () => open());
                    Label(icon.transform, "Label", item.label, MenuSpec.ItemSize, Ink, false, TextAnchor.MiddleCenter, MenuSpec.ItemLabel);
                }
            }
            ContentHeight(content, MenuSpec.GroupStep * groups.Length + MenuSpec.GroupContentPad);
        }
    }
}
