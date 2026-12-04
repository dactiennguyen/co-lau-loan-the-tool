using System;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using MenuSpec = Games.UI.Specs.HudFrameSpec.Menu;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void Todo(string title)
        {
            Rect box = HudFrameSpec.Todo.Box;
            if (StageMode.Portrait)
            {
                // Hộp riêng của remake: đặt như khung Dialog dọc dùng chung (giữa phần trên hàng nút rỗng 6).
                (int sw, int sh) = StageSize.Current();
                box = FromStage(HudPortraitDialogSpec.Box(box.width, box.height, sw, sh));
            }
            RectTransform f = Dialog("Todo", title, box);
            Label(f, "Text", "Chưa làm", HudFrameSpec.Todo.FontSize, Ink, false, TextAnchor.MiddleCenter, HudFrameSpec.Todo.Text);
        }

        public void Menu()
        {
            RectTransform root = Begin("Menu", true);
            Rect box = MenuSpec.Box, items = MenuSpec.Items;
            bool portrait = StageMode.Portrait;
            if (portrait)
            {
                float h = MenuSpec.Portrait.Height(StageSize.Current().h);
                box = new Rect(box.x, MenuSpec.Portrait.Top, box.width, h);
                items = new Rect(items.x, items.y, items.width, h - items.y - MenuSpec.Portrait.ItemsBottom);
            }
            Image frame = HudUi.Nine(root, "Frame", HudFrameSpec.Panel.Plain, MenuSpec.FrameSlice, box, Edge.TR);
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            Corners(f, box.width, box.height);
            Label(f, "Title", "Menu", MenuSpec.TitleSize, Ink, false, TextAnchor.MiddleCenter, MenuSpec.Title);

            RectTransform content = Scroll(f, "Items", items, out _);
            var groups = new (string name, (string icon, string label, Action open)[] items)[]
            {
                ("Nhân vật", new (string, string, Action)[]
                {
                    (MenuSpec.Character, "Nhân vật", () => _hud.OpenSelf(0)),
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
                ("Thương quán", _hud.State.TopUpEnabled
                    ? new (string, string, Action)[]
                    {
                        (MenuSpec.Market, "Bảo Các", Market),
                        (HudClusterSpec.Round.Topup, "Nạp Lượng", TopUp),
                        (MenuSpec.Ranking, "BXH", Ranking),
                    }
                    : new (string, string, Action)[]
                    {
                        (MenuSpec.Market, "Bảo Các", Market),
                        (MenuSpec.Ranking, "BXH", Ranking),
                    }),
                ("Hệ thống", new (string, string, Action)[]
                {
                    (MenuSpec.Guide, "Cẩm nang", Guide),
                    (MenuSpec.Settings, "Cài đặt", Settings),
                    (MenuSpec.Logout, "Đăng xuất", _hud.AskLogout),
                }),
            };
            for (int g = 0; g < groups.Length; g++)
            {
                float top = MenuSpec.GroupTop + MenuSpec.GroupStep * g;
                Label(content, groups[g].name, groups[g].name, MenuSpec.GroupSize, GroupInk, false, TextAnchor.MiddleLeft,
                    MenuSpec.GroupLabelX, top - MenuSpec.GroupLabelRise, MenuSpec.GroupLabelW, MenuSpec.GroupLabelH);
                for (int i = 0; i < groups[g].items.Length; i++)
                {
                    (string icon, string label, Action open) item = groups[g].items[i];
                    float cx = MenuSpec.ColumnX + MenuSpec.ColumnStep * i - MenuSpec.OriginX;
                    Image icon = HudUi.Img(content, item.label, item.icon, cx - MenuSpec.IconSize / 2, top + MenuSpec.IconDy - MenuSpec.IconSize / 2,
                        MenuSpec.IconSize, MenuSpec.IconSize);
                    Action open = item.open;
                    HudUi.Click(icon, () => open());
                    Label(icon.transform, "Label", item.label, MenuSpec.ItemSize, Ink, false, TextAnchor.MiddleCenter, MenuSpec.ItemLabel);
                }
            }
            float contentH = MenuSpec.GroupStep * groups.Length + MenuSpec.GroupContentPad;
            // Khung dọc đủ chỗ cho cả nội dung thì không cuộn (Frida P-menu: "đủ mục, không cuộn").
            ContentHeight(content, portrait && items.height >= MenuSpec.Portrait.Content ? items.height : contentH);
        }
    }
}
