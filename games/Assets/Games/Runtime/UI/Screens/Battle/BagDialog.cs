using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Battle;
using Games.Core.Items;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using B = Games.UI.Specs.BattleUiSpec.Bag;
using O = Games.UI.Specs.BattleUiSpec.Open;

namespace Games.UI.Screens
{
    static class BagDialog
    {
        public static GameObject Open(Transform parent, IList<BattleItem> items, Func<int, bool> use)
        {
            var list = new List<BattleItem>(items);
            Transform overlay = UiKit.Overlay(parent);
            Image block = UiKit.Image("Bag Dialog", overlay, new Color(0, 0, 0, 0));
            UiKit.Stretch(block.rectTransform);
            GameObject go = block.gameObject;
            go.AddComponent<UiModal>();
            Hu.Click(block, () => UnityEngine.Object.Destroy(go));

            float w = B.PaneW + 2 * O.BagPad, h = B.PaneH + O.BagTop + O.BagPad;
            float x = (HudStageSpec.Width - w) / 2, y = (HudStageSpec.Height - h) / 2;
            Shell(block.transform, B.Title, x, y, w, h, () => UnityEngine.Object.Destroy(go));

            RectTransform view = Hu.Node(block.transform, "Pane", x + O.BagPad, y + O.BagTop, B.PaneW, B.PaneH, Edge.C);
            view.gameObject.AddComponent<Image>().color = Color.clear;
            view.gameObject.AddComponent<RectMask2D>();
            RectTransform pane = UiKit.Node("Content", view);
            pane.anchorMin = new Vector2(0, 1);
            pane.anchorMax = new Vector2(1, 1);
            pane.pivot = new Vector2(0, 1);
            pane.anchoredPosition = Vector2.zero;
            ScrollRect scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.content = pane;
            scroll.viewport = view;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = UiKitSpec.Scroll.Sensitivity;
            int rows = (list.Count + B.Columns - 1) / B.Columns;
            float textY = rows * B.Pitch + B.NameGap;
            Text name = Hu.Txt(pane, "Name", "", B.NameFont, UiColor.Of(B.NameColor), false, TextAnchor.UpperLeft, O.NameX, textY, B.PaneW - O.NameX, B.NameLine);
            Text info = Hu.Para(pane, "Info", "", B.InfoFont, Color.black, false, TextAnchor.UpperLeft, O.NameX, textY + B.NameLine, B.PaneW - O.NameX,
                B.PaneH - textY - B.NameLine);
            FocusCorners focus = FocusCorners.Make(pane);
            int selected = B.FirstSelected;

            void Select(int i)
            {
                selected = i;
                ItemDef d = ItemArt.Catalog?.Get(list[i].ItemId);
                name.text = d?.name ?? "";
                info.text = d?.description ?? "";
                float infoH = Mathf.Max(B.InfoLine, info.preferredHeight / HudStageSpec.Scale);
                info.rectTransform.sizeDelta = new Vector2(info.rectTransform.sizeDelta.x, infoH * HudStageSpec.Scale);
                pane.sizeDelta = new Vector2(0, Mathf.Max(B.PaneH, textY + B.NameLine + infoH) * HudStageSpec.Scale);
                focus.At(B.Gap + i % B.Columns * B.Pitch, B.Gap + i / B.Columns * B.Pitch);
            }

            for (int i = 0; i < list.Count; i++)
            {
                int k = i;
                BattleItem it = list[i];
                float cx = B.Gap + i % B.Columns * B.Pitch, cy = B.Gap + i / B.Columns * B.Pitch;
                Image slot = Hu.Img(pane, "Slot " + it.Slot, HudListSpec.SlotEmpty, cx, cy, B.Cell, B.Cell);
                HudWindows.ItemSlot(pane, "Item " + it.Slot, new ItemStack { ItemId = it.ItemId, Quantity = it.Quantity }, cx, cy, B.Cell, null);
                Hu.Click(slot, () =>
                {
                    bool same = selected == k;
                    Select(k);
                    if (same && use != null && use(list[k].Slot)) UnityEngine.Object.Destroy(go);
                });
            }
            focus.transform.SetAsLastSibling();
            if (list.Count > selected) Select(selected);
            else
            {
                focus.gameObject.SetActive(false);
                pane.sizeDelta = new Vector2(0, B.PaneH * HudStageSpec.Scale);
            }
            return go;
        }

        internal static void Shell(Transform parent, string title, float x, float y, float w, float h, Action close)
        {
            Image frame = Hu.Nine(parent, "Frame", HudFrameSpec.Dialog.Frame, HudFrameSpec.Dialog.FrameSlice, x, y, w, h, Edge.C);
            Hu.Click(frame, () => { });
            float c = B.CornerSize;
            Hu.Img(parent, "TL", HudFrameSpec.Corner.TL, x, y, c, c, Edge.C);
            Hu.Img(parent, "TR", HudFrameSpec.Corner.TR, x + w - c, y, c, c, Edge.C);
            Hu.Img(parent, "BL", HudFrameSpec.Corner.BL, x, y + h - c, c, c, Edge.C);
            Hu.Img(parent, "BR", HudFrameSpec.Corner.BR, x + w - c, y + h - c, c, c, Edge.C);
            float plateX = x + (w - HudFrameSpec.Dialog.PlateW) / 2, plateY = y + HudFrameSpec.Dialog.PlateTop;
            Hu.Nine(parent, "Plate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, plateX, plateY, HudFrameSpec.Dialog.PlateW, HudFrameSpec.Dialog.PlateH, Edge.C);
            Hu.Txt(parent, "Title", title, HudFrameSpec.Dialog.TitleSize, Color.white, true, TextAnchor.MiddleCenter, plateX, plateY, HudFrameSpec.Dialog.PlateW,
                HudFrameSpec.Dialog.PlateH, Edge.C, 0.5f, Color.black);
            Image shut = Hu.Img(parent, "Close", HudFrameSpec.Dialog.Close, x + w - B.CloseSize, y, B.CloseSize, B.CloseSize, Edge.C);
            Hu.Click(shut, close);
        }

        sealed class FocusCorners : MonoBehaviour
        {
            readonly Image[] _corners = new Image[4];
            float _x, _y;

            public static FocusCorners Make(Transform parent)
            {
                RectTransform root = Hu.Node(parent, "Focus", 0, 0, B.Cell, B.Cell);
                FocusCorners f = root.gameObject.AddComponent<FocusCorners>();
                Vector2 size = Bu.Art != null ? Bu.Art.Size(B.Focus) : Vector2.zero;
                for (int i = 0; i < 4; i++)
                {
                    float sx = i % 2 == 0 ? 0 : size.x - B.FocusSrc, sy = i < 2 ? 0 : size.y - B.FocusSrc;
                    f._corners[i] = Hu.Img(root, "Corner " + i, "", 0, 0, B.FocusSize, B.FocusSize);
                    f._corners[i].sprite = Bu.Art != null ? Bu.Art.Region(B.Focus, new Rect(sx, sy, B.FocusSrc, B.FocusSrc)) : null;
                    f._corners[i].color = f._corners[i].sprite != null ? Color.white : HudColorSpec.MissingSprite;
                    f._corners[i].raycastTarget = false;
                }
                return f;
            }

            public void At(float x, float y)
            {
                _x = x;
                _y = y;
                Place();
            }

            void Update() => Place();

            void Place()
            {
                long t = Math.Max(0, GameTicker.Main.Tick);
                float off = (t / B.FocusTicks) % 2 == 1 ? -B.FocusBounce : 0;
                float left = off, right = B.Cell - (B.FocusSize + off);
                Hu.Put((RectTransform)transform, _x, _y, B.Cell, B.Cell);
                for (int i = 0; i < 4; i++)
                    Hu.Put(_corners[i].rectTransform, i % 2 == 0 ? left : right, i < 2 ? left : right, B.FocusSize, B.FocusSize);
            }
        }
    }
}
