using System;
using Games.Core.Text;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using CommonSpec = Games.UI.Specs.HudCommonSpec;
using FriendRowSpec = Games.UI.Specs.HudFriendsSpec.Row;
using PopupSpec = Games.UI.Specs.HudFriendsSpec.Popup;
using FriendsPortrait = Games.UI.Specs.HudFriendsSpec.Portrait;

namespace Games.UI.Screens
{
    sealed partial class HudWindows
    {
        Action _friendsRefill;

        /// <summary>Danh sách bạn vừa đổi (gói Friends, hay thêm trên máy): vẽ lại cửa sổ Bạn bè đang mở.</summary>
        public void FriendsChanged()
        {
            if (Current == "Friends") _friendsRefill?.Invoke();
        }

        public void Friends()
        {
            HudState s = _hud.State;
            const float rowH = FriendRowSpec.Height;
            bool portrait = StageMode.Portrait;
            float w = portrait ? FriendsPortrait.ListW : HudFriendsSpec.ListW, h = portrait ? FriendsPortrait.ListH : HudFriendsSpec.ListH;
            float grow = portrait ? FriendsPortrait.RowGrow : 0;
            Rect box = HudFriendsSpec.Box, empty = portrait ? FriendsPortrait.Empty : HudFriendsSpec.Empty;
            if (portrait)
            {
                (int sw, int sh) = StageSize.Current();
                box = FromStage(HudPortraitDialogSpec.Box(FriendsPortrait.W, FriendsPortrait.H, sw, sh));
            }
            RectTransform f = Win("Friends", L.T("friends.window.title"), box);
            Panel(f, "List", HudFriendsSpec.ListX, HudFriendsSpec.ListY, w, h);
            RectTransform rows = Scroll(f, "Rows", HudFriendsSpec.ListX, HudFriendsSpec.ListY, w, h, out _);
            RectTransform popup = null;
            void Draw()
            {
                if (popup != null) UnityEngine.Object.Destroy(popup.gameObject);
                popup = null;
                DestroyChildren(rows);
                if (s.Friends.Count == 0)
                    Label(rows, "Empty", L.T("friends.list.empty"), HudFontSpec.Size16, Ink, false, TextAnchor.MiddleCenter, empty);
                for (int i = 0; i < s.Friends.Count; i++)
                {
                    HudState.Friend fr = s.Friends[i];
                    float top = FriendRowSpec.Top + rowH * i;
                    Image row = HudUi.Hit(rows, "Row " + i, FriendRowSpec.X, top, FriendRowSpec.W + grow, rowH);
                    Label(rows, "Name " + i, fr.Name, HudFontSpec.Size18, Ink, false, TextAnchor.UpperLeft, FriendRowSpec.TextX, top, FriendRowSpec.TextW + grow,
                        FriendRowSpec.NameH);
                    Label(rows, "Level " + i, fr.Online ? L.F("friends.row.online", ("level", fr.Level)) : L.F("friends.row.offline", ("level", fr.Level)),
                        HudFontSpec.Size16,
                        fr.Online ? ForestInk : LightGrayInk, false, TextAnchor.UpperLeft, FriendRowSpec.TextX, top + FriendRowSpec.LevelDy, FriendRowSpec.TextW + grow,
                        FriendRowSpec.LevelH);
                    HudUi.Img(rows, "Dot " + i, fr.Online ? CommonSpec.Online : CommonSpec.Offline, FriendRowSpec.DotX + grow, top + FriendRowSpec.DotDy,
                        FriendRowSpec.DotSize, FriendRowSpec.DotSize);
                    float rowY = top;
                    HudUi.Click(row, () => Popup(fr, rowY)).transition = Selectable.Transition.None;
                }
                ContentHeight(rows, Mathf.Max(h, FriendRowSpec.ContentPad + rowH * s.Friends.Count));
            }
            void Popup(HudState.Friend fr, float rowY)
            {
                if (popup != null) UnityEngine.Object.Destroy(popup.gameObject);
                popup = HudUi.Node(f, "Popup", box.width - PopupSpec.Right,
                    Mathf.Clamp(HudFriendsSpec.ListY + rowY + PopupSpec.Drop, PopupSpec.MinY, box.height - PopupSpec.BottomPad),
                    PopupSpec.W, PopupSpec.H);
                Image bg = HudUi.Nine(popup, "Panel", PopupSpec.Panel, PopupSpec.Slice, 0, 0, PopupSpec.W, PopupSpec.H);
                bg.raycastTarget = true;
                void Item(string text, float y, Action act)
                {
                    Image it = HudUi.Img(popup, text, PopupSpec.Item, PopupSpec.ItemX, y, PopupSpec.ItemW, PopupSpec.ItemH);
                    Label(it.transform, "Label", text, PopupSpec.ItemSize, SlateInk, false, TextAnchor.MiddleCenter, 0, 0, PopupSpec.ItemW, PopupSpec.ItemH);
                    HudUi.Click(it, act);
                }
                Item(L.F("friends.popup.chat", ("name", fr.Name)), PopupSpec.ChatY, () => { UnityEngine.Object.Destroy(popup.gameObject); WhisperBox(f, fr.Id, fr.Name); });
                Item(L.T("friends.popup.delete"), PopupSpec.DeleteY, () =>
                {
                    UnityEngine.Object.Destroy(popup.gameObject);
                    UiKit.Confirm(f, L.T("friends.window.title"), L.F("friends.confirm.delete", ("name", fr.Name)), () =>
                    {
                        // Online: gửi FriendRemove, server trả Notice rồi Friends (vẽ lại qua FriendsChanged). Offline: xoá trên máy.
                        string error = _hud.RemoveFriend(fr);
                        if (!string.IsNullOrEmpty(error)) UiKit.Toast(f, error);
                        else if (_hud.FriendHandler == null) Draw();
                    }, null, L.T("friends.popup.delete"), L.T("common.button.cancel"));
                });
            }
            _friendsRefill = Draw;
            Draw();
            _hud.FriendsOpened(); // Online: xin danh sách (c2s/1196 của game gốc); cửa sổ vẽ lại khi server trả Friends
        }
    }
}
