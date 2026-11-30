using System;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using FriendRowSpec = Games.UI.Specs.HudFriendsSpec.Row;
using PopupSpec = Games.UI.Specs.HudFriendsSpec.Popup;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        public void Friends()
        {
            HudState s = hud.State;
            const float W = HudFriendsSpec.ListW, H = HudFriendsSpec.ListH, RowH = FriendRowSpec.Height;
            RectTransform f = Win("Friends", "Bạn bè", HudFriendsSpec.Box);
            Panel(f, "List", HudFriendsSpec.ListX, HudFriendsSpec.ListY, W, H);
            RectTransform rows = Scroll(f, "Rows", HudFriendsSpec.ListX, HudFriendsSpec.ListY, W, H, out _);
            RectTransform popup = null;
            void Draw()
            {
                DestroyChildren(rows);
                if (s.friends.Count == 0)
                    Label(rows, "Empty", "Chưa có bạn bè.", HudFontSpec.Size16, Ink, false, TextAnchor.MiddleCenter, HudFriendsSpec.Empty);
                for (int i = 0; i < s.friends.Count; i++)
                {
                    HudState.Friend fr = s.friends[i];
                    float top = FriendRowSpec.Top + RowH * i;
                    Image row = Hu.Hit(rows, "Row " + i, FriendRowSpec.X, top, FriendRowSpec.W, RowH);
                    Label(rows, "Name " + i, fr.name, HudFontSpec.Size18, Ink, false, TextAnchor.UpperLeft, FriendRowSpec.TextX, top, FriendRowSpec.TextW,
                        FriendRowSpec.NameH);
                    Label(rows, "Level " + i, "Lv " + fr.level + (fr.online ? " - Đang online" : " - Đang offline"), HudFontSpec.Size16,
                        fr.online ? ForestInk : LightGrayInk, false, TextAnchor.UpperLeft, FriendRowSpec.TextX, top + FriendRowSpec.LevelDy, FriendRowSpec.TextW,
                        FriendRowSpec.LevelH);
                    Hu.Img(rows, "Dot " + i, fr.online ? CommonSpec.Online : CommonSpec.Offline, FriendRowSpec.DotX, top + FriendRowSpec.DotDy,
                        FriendRowSpec.DotSize, FriendRowSpec.DotSize);
                    float rowY = top;
                    Hu.Click(row, () => Popup(fr, rowY)).transition = Selectable.Transition.None;
                }
                ContentHeight(rows, Mathf.Max(H, FriendRowSpec.ContentPad + RowH * s.friends.Count));
            }
            void Popup(HudState.Friend fr, float rowY)
            {
                if (popup != null) UnityEngine.Object.Destroy(popup.gameObject);
                popup = Hu.Node(f, "Popup", HudFriendsSpec.Box.width - PopupSpec.Right,
                    Mathf.Clamp(HudFriendsSpec.ListY + rowY + PopupSpec.Drop, PopupSpec.MinY, HudFriendsSpec.Box.height - PopupSpec.BottomPad),
                    PopupSpec.W, PopupSpec.H);
                Image bg = Hu.Nine(popup, "Panel", PopupSpec.Panel, PopupSpec.Slice, 0, 0, PopupSpec.W, PopupSpec.H);
                bg.raycastTarget = true;
                void Item(string text, float y, Action act)
                {
                    Image it = Hu.Img(popup, text, PopupSpec.Item, PopupSpec.ItemX, y, PopupSpec.ItemW, PopupSpec.ItemH);
                    Label(it.transform, "Label", text, PopupSpec.ItemSize, SlateInk, false, TextAnchor.MiddleCenter, 0, 0, PopupSpec.ItemW, PopupSpec.ItemH);
                    Hu.Click(it, act);
                }
                Item("Chat với " + fr.name, PopupSpec.ChatY, () => { UnityEngine.Object.Destroy(popup.gameObject); UiKit.Toast(f, "Chưa nối máy chủ"); });
                Item("Xóa", PopupSpec.DeleteY, () =>
                {
                    UnityEngine.Object.Destroy(popup.gameObject);
                    UiKit.Confirm(f, "Bạn bè", "Xóa " + fr.name + " khỏi danh sách bạn bè?", () => { s.friends.Remove(fr); Draw(); }, null, "Xóa", "Hủy");
                });
            }
            Draw();
        }
    }
}
