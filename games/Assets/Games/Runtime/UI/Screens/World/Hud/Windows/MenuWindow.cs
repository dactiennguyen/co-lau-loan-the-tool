using System;
using System.Collections.Generic;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using MenuSpec = Games.UI.Specs.HudFrameSpec.Menu;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    /// <summary>Hộp "chưa làm" của remake cho nút chưa có cửa sổ riêng.</summary>
    sealed class TodoWindow : HudWindowBase
    {
        public TodoWindow(HudWindows host) : base(host) { }

        public void Open(string title)
        {
            Rect box = HudFrameSpec.Todo.Box;
            if (StageMode.Portrait)
            {
                // Hộp riêng của remake: đặt như khung Dialog dọc dùng chung (giữa phần trên hàng nút rỗng 6).
                (int sw, int sh) = StageSize.Current();
                box = FromStage(HudPortraitDialogSpec.Box(box.width, box.height, sw, sh));
            }
            RectTransform f = Dialog("Todo", title, box);
            UiKit.Txt(f, "Text", L.T("menu.todo.text"), TextStyle.Body(HudFrameSpec.Todo.FontSize, Ink, TextAnchor.MiddleCenter), HudFrameSpec.Todo.Text);
        }
    }

    sealed class MenuWindow : HudWindowBase
    {
        public MenuWindow(HudWindows host) : base(host) { }

        /// <summary>Ô của lần dựng gần nhất theo nhãn: ảnh và nhãn dưới ảnh (khung hướng dẫn tân thủ trỏ vào ô Cẩm nang).</summary>
        readonly Dictionary<string, (Image icon, Text label)> _tiles = new Dictionary<string, (Image icon, Text label)>();

        /// <summary>Ô nhãn <paramref name="label"/> của bảng Menu đang mở: ảnh và nhãn dưới nó.</summary>
        internal bool Tile(string label, out RectTransform icon, out RectTransform text)
        {
            icon = text = null;
            if (Current != "Menu" || !_tiles.TryGetValue(label, out (Image icon, Text label) tile) || tile.icon == null) return false;
            if (!tile.icon.gameObject.activeInHierarchy) return false;
            icon = tile.icon.rectTransform;
            text = tile.label.rectTransform;
            return true;
        }

        /// <summary>Nhóm Thương quán: Nạp Kim bằng mã QR (docs/app/hud-windows.md#nút-nạp-kim) khi server bật; không thì Nạp Kim
        /// trong ứng dụng khi bật. Hai mục cùng tên nên chỉ có một.</summary>
        (string icon, string label, Action open)[] ShopItems()
        {
            var items = new List<(string, string, Action)> { (MenuSpec.Market, L.T("menu.item.market"), Host.Market) };
            if (Hud.State.DonateButton) items.Add((MenuSpec.Donate, L.T("menu.item.donate"), Host.Donate));
            else if (Hud.State.TopUp.Enabled) items.Add((HudClusterSpec.Round.Topup, L.T("menu.item.topup"), Host.TopUp));
            items.Add((MenuSpec.Ranking, L.T("menu.item.ranking"), Host.Ranking));
            return items.ToArray();
        }

        /// <summary>Nhóm Hệ thống: Bảo mật chỉ có mặt khi server có (docs/app/hud-windows.md#bảo-mật).</summary>
        (string icon, string label, Action open)[] SystemItems()
        {
            var items = new List<(string, string, Action)>
            {
                (MenuSpec.Guide, L.T("menu.item.guide"), Host.Guide), (MenuSpec.Settings, L.T("menu.item.settings"), Host.Settings),
            };
            if (Hud.State.Security != null) items.Add((MenuSpec.Security, L.T("menu.item.security"), Host.Security));
            items.Add((MenuSpec.Logout, L.T("menu.item.logout"), Hud.AskLogout));
            return items.ToArray();
        }

        /// <summary>Đặc quyền khi server bật (cửa sổ có tab mở Bảo điển), không thì Bảo điển: HUD không còn nút Bảo điển nên đây là lối vào
        /// duy nhất của cả hai (docs/app/hud-windows.md#đặc-quyền-comgesqfn).</summary>
        void OpenBaoDien()
        {
            if (Hud.State.Privilege.Enabled) Host.Privilege();
            else Host.BaoDien();
        }

        /// <summary>Bốn nhóm của menu theo thứ tự hiện. Nhóm Nhân vật như game gốc 1.2.1 (<c>com.g.f.sqbi</c>): Đổi tên, Ngoại hình ngay sau Nhiệm
        /// vụ, luôn có mặt (chỉ hỏi server lúc mở mới biết tính năng có bật không).</summary>
        (string name, (string icon, string label, Action open)[] items)[] Groups() => new (string, (string, string, Action)[])[]
        {
            (L.T("menu.group.character"), new (string, string, Action)[]
            {
                (MenuSpec.Character, L.T("menu.item.character"), () => Hud.OpenSelf(0)),
                (MenuSpec.Titles, L.T("menu.item.titles"), Host.Titles),
                (MenuSpec.Quests, L.T("menu.item.quests"), () => Host.Quests()),
                (MenuSpec.Rename, L.T("menu.item.rename"), Host.Rename),
                (MenuSpec.Look, L.T("menu.item.look"), Host.Look),
                (MenuSpec.BaoDien, L.T("menu.item.bao_dien"), OpenBaoDien),
            }),
            (L.T("menu.group.social"), new (string, string, Action)[]
            {
                (MenuSpec.Friends, L.T("menu.item.friends"), Host.Friends),
                (MenuSpec.Clan, L.T("menu.item.clan"), () => Host.Clan()),
                (MenuSpec.World, L.T("menu.item.world"), Host.World),
                (MenuSpec.Community, L.T("menu.item.community"), Host.Community),
            }),
            (L.T("menu.group.shop"), ShopItems()),
            (L.T("menu.group.system"), SystemItems()),
        };

        /// <summary>Số hàng ô của nhóm có <paramref name="items"/> mục (lưới <see cref="MenuSpec.Columns"/> cột).</summary>
        internal static int RowsOf(int items) => Math.Max(1, (items + MenuSpec.Columns - 1) / MenuSpec.Columns);

        public void Open()
        {
            _tiles.Clear();
            var groups = Groups();
            int rows = 0;
            foreach (var g in groups) rows += RowsOf(g.items.Length);
            RectTransform root = Begin("Menu", true);
            Rect box = MenuSpec.Box, items = MenuSpec.Items;
            bool portrait = StageMode.Portrait;
            float portraitContent = MenuSpec.Portrait.ContentOf(groups.Length, rows);
            if (portrait)
            {
                // Đỉnh = đáy hàng sự kiện + 4; hàng dời lên khi nút Nạp ẩn (HudCluster.PlacePortrait).
                float top = MenuSpec.Portrait.Top - (HudLogic.TopUpShown(Hud.State) ? 0 : HudClusterSpec.Portrait.RowLift);
                float h = MenuSpec.Portrait.Height(StageSize.Current().h, top, portraitContent);
                box = new Rect(box.x, top, box.width, h);
                items = new Rect(items.x, items.y, items.width, h - items.y - MenuSpec.Portrait.ItemsBottom);
            }
            Image frame = UiKit.Nine(root, "Frame", HudFrameSpec.Panel.Plain, MenuSpec.FrameSlice, box, Edge.TR);
            frame.raycastTarget = true;
            RectTransform f = frame.rectTransform;
            Corners(f, box.width, box.height);
            UiKit.Txt(f, "Title", L.T("menu.title"), TextStyle.Body(MenuSpec.TitleSize, Ink, TextAnchor.MiddleCenter), MenuSpec.Title);

            RectTransform content = Scroll(f, "Items", items, out _);
            float top0 = MenuSpec.GroupTop;
            for (int g = 0; g < groups.Length; g++)
            {
                float top = top0;
                UiKit.Txt(content, groups[g].name, groups[g].name, TextStyle.Body(MenuSpec.GroupSize, GroupInk, TextAnchor.MiddleLeft),
                    MenuSpec.GroupLabelX, top - MenuSpec.GroupLabelRise, MenuSpec.GroupLabelW, MenuSpec.GroupLabelH);
                for (int i = 0; i < groups[g].items.Length; i++)
                {
                    (string icon, string label, Action open) item = groups[g].items[i];
                    float cx = MenuSpec.ColumnX + MenuSpec.ColumnStep * (i % MenuSpec.Columns) - MenuSpec.OriginX;
                    float cy = top + MenuSpec.IconDy + MenuSpec.RowStep * (i / MenuSpec.Columns);
                    Image icon = UiKit.Img(content, item.label, item.icon, cx - MenuSpec.IconSize / 2, cy - MenuSpec.IconSize / 2,
                        MenuSpec.IconSize, MenuSpec.IconSize);
                    Action open = item.open;
                    UiKit.Click(icon, () => open());
                    Text text = UiKit.Txt(icon.transform, "Label", item.label, TextStyle.Body(MenuSpec.ItemSize, Ink, TextAnchor.MiddleCenter), MenuSpec.ItemLabel);
                    _tiles.TryAdd(item.label, (icon, text));
                }
                top0 += MenuSpec.GroupStep + MenuSpec.RowStep * (RowsOf(groups[g].items.Length) - 1);
            }
            float contentH = top0 - MenuSpec.GroupTop + MenuSpec.GroupContentPad;
            // Khung dọc đủ chỗ cho cả nội dung thì không cuộn (Frida P-menu: "đủ mục, không cuộn").
            ContentHeight(content, portrait && items.height >= portraitContent ? items.height : contentH);
        }
    }
}
