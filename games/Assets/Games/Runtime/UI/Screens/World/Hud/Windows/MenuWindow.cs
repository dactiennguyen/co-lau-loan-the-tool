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
