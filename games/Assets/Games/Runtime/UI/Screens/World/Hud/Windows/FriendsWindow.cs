using System;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using FriendRowSpec = Games.UI.Specs.HudFriendsSpec.Row;
using PopupSpec = Games.UI.Specs.HudFriendsSpec.Popup;
using FriendsPortrait = Games.UI.Specs.HudFriendsSpec.Portrait;
using static Games.UI.Screens.HudChrome;

namespace Games.UI.Screens
{
    sealed class FriendsWindow : HudWindowBase
    {
        Action _refill;

        public FriendsWindow(HudWindows host) : base(host) { }

        /// <summary>Danh sách bạn vừa đổi (gói Friends, hay thêm trên máy): vẽ lại cửa sổ Bạn bè đang mở.</summary>
        public void Changed()
        {
            if (Current == "Friends") _refill?.Invoke();
        }

        /// <summary>Bố cục Bạn bè theo hướng màn hình (<see cref="FriendsLayout"/>): khung, danh sách, hàng rộng thêm khi dọc.</summary>
        internal struct FriendsGeo
        {
            public bool Portrait;
            public Rect Box, Empty;
            public float ListW, ListH, RowGrow;
        }

        internal static FriendsGeo FriendsLayout()
        {
            if (!StageMode.Portrait)
                return new FriendsGeo { Box = HudFriendsSpec.Box, Empty = HudFriendsSpec.Empty, ListW = HudFriendsSpec.ListW, ListH = HudFriendsSpec.ListH, RowGrow = 0 };
            (int sw, int sh) = StageSize.Current();
            return new FriendsGeo
            {
                Portrait = true, Box = FromStage(HudPortraitDialogSpec.Box(FriendsPortrait.W, FriendsPortrait.H, sw, sh)), Empty = FriendsPortrait.Empty,
                ListW = FriendsPortrait.ListW, ListH = FriendsPortrait.ListH, RowGrow = FriendsPortrait.RowGrow,
            };
        }

        public void Open()
        {
            HudState s = Hud.State;
            const float rowH = FriendRowSpec.Height;
            FriendsGeo g = FriendsLayout();
            float w = g.ListW, h = g.ListH;
            float grow = g.RowGrow;
            Rect box = g.Box, empty = g.Empty;
            RectTransform f = Win("Friends", L.T("friends.window.title"), box);
            Panel(f, "List", HudFriendsSpec.ListX, HudFriendsSpec.ListY, w, h);
            RectTransform rows = Scroll(f, "Rows", HudFriendsSpec.ListX, HudFriendsSpec.ListY, w, h, out _);
            RectTransform popup = null;
            void Draw()
            {
                if (popup != null) UnityEngine.Object.Destroy(popup.gameObject);
                popup = null;
                rows.ClearChildren();
                if (s.Friends.Count == 0)
                    UiKit.Txt(rows, "Empty", L.T("friends.list.empty"), TextStyle.Body(HudFontSpec.Size16, Ink, TextAnchor.MiddleCenter), empty);
                for (int i = 0; i < s.Friends.Count; i++)
                {
                    HudState.Friend fr = s.Friends[i];
                    float top = FriendRowSpec.Top + rowH * i;
                    Image row = UiKit.Hit(rows, "Row " + i, FriendRowSpec.X, top, FriendRowSpec.W + grow, rowH);
                    UiKit.Txt(rows, "Name " + i, fr.Name, TextStyle.Body(HudFontSpec.Size18, Ink, TextAnchor.UpperLeft), FriendRowSpec.TextX, top, FriendRowSpec.TextW + grow,
                        FriendRowSpec.NameH);
                    UiKit.Txt(rows, "Level " + i, fr.Online ? L.F("friends.row.online", ("level", fr.Level)) : L.F("friends.row.offline", ("level", fr.Level)),
                        TextStyle.Body(HudFontSpec.Size16, fr.Online ? ForestInk : LightGrayInk, TextAnchor.UpperLeft), FriendRowSpec.TextX, top + FriendRowSpec.LevelDy, FriendRowSpec.TextW + grow,
                        FriendRowSpec.LevelH);
                    UiKit.Img(rows, "Dot " + i, fr.Online ? CommonSpec.Online : CommonSpec.Offline, FriendRowSpec.DotX + grow, top + FriendRowSpec.DotDy,
                        FriendRowSpec.DotSize, FriendRowSpec.DotSize);
                    float rowY = top;
                    UiKit.Click(row, () => Popup(fr, rowY)).transition = Selectable.Transition.None;
                }
                ContentHeight(rows, Mathf.Max(h, FriendRowSpec.ContentPad + rowH * s.Friends.Count));
            }
            void Popup(HudState.Friend fr, float rowY)
            {
                if (popup != null) UnityEngine.Object.Destroy(popup.gameObject);
                popup = UiKit.Node(f, "Popup", box.width - PopupSpec.Right,
                    Mathf.Clamp(HudFriendsSpec.ListY + rowY + PopupSpec.Drop, PopupSpec.MinY, box.height - PopupSpec.BottomPad),
                    PopupSpec.W, PopupSpec.H);
                Image bg = UiKit.Nine(popup, "Panel", PopupSpec.Panel, PopupSpec.Slice, 0, 0, PopupSpec.W, PopupSpec.H);
                bg.raycastTarget = true;
                void Item(string text, float y, Action act)
                {
                    Image it = UiKit.Img(popup, text, PopupSpec.Item, PopupSpec.ItemX, y, PopupSpec.ItemW, PopupSpec.ItemH);
                    UiKit.Txt(it.transform, "Label", text, TextStyle.Body(PopupSpec.ItemSize, SlateInk, TextAnchor.MiddleCenter), 0, 0, PopupSpec.ItemW, PopupSpec.ItemH);
                    UiKit.Click(it, act);
                }
                Item(L.F("friends.popup.chat", ("name", fr.Name)), PopupSpec.ChatY, () => { UnityEngine.Object.Destroy(popup.gameObject); Host.WhisperBox(f, fr.Id, fr.Name); });
                Item(L.T("friends.popup.delete"), PopupSpec.DeleteY, () =>
                {
                    UnityEngine.Object.Destroy(popup.gameObject);
                    // docs/app/hud-windows.md#bạn-bè-comgesqbe
                    UiKit.Ask(f, L.F("friends.confirm.delete", ("name", fr.Name)), () =>
                    {
                        // Online: gửi FriendRemove, server trả Notice rồi Friends (vẽ lại qua FriendsChanged). Offline: xoá trên máy.
                        string error = Hud.RemoveFriend(fr);
                        if (!string.IsNullOrEmpty(error)) UiKit.Toast(f, error);
                        else if (Hud.FriendHandler == null) Draw();
                    }, null, L.T("friends.popup.delete"), L.T("common.button.cancel"));
                });
            }
            _refill = Draw;
            Draw();
            Hud.FriendsOpened(); // Online: xin danh sách (c2s/1196 của game gốc); cửa sổ vẽ lại khi server trả Friends
        }
    }
}
