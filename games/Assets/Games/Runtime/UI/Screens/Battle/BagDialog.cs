using System;
using System.Collections.Generic;
using Games.Core.Art;
using Games.Core.Battle.Rules;
using Games.Core.Items;
using Games.UI.Specs;
using UnityEngine;
using UnityEngine.UI;
using BagUi = Games.UI.Specs.BattleUiSpec.Bag;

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
            HudUi.Click(block, () => UnityEngine.Object.Destroy(go));

            BattleDialogLayout.Boxed box = BattleDialogLayout.Box(BagUi.PaneW, BagUi.PaneH);
            Shell(block.transform, BagUi.Title, box, () => UnityEngine.Object.Destroy(go));

            RectTransform view = HudUi.Node(block.transform, "Pane", box.Pane.x, box.Pane.y, BagUi.PaneW, BagUi.PaneH, Edge.C);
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
            int rows = (list.Count + BagUi.Columns - 1) / BagUi.Columns;
            float textY = rows * BagUi.Pitch + BagUi.NameGap;
            Text name = HudUi.Txt(pane, "Name", "", BagUi.NameFont, UiColor.Of(BagUi.NameColor), false, TextAnchor.UpperLeft, BagUi.NameX, textY, BagUi.PaneW - BagUi.NameX, BagUi.NameLine);
            Text info = HudUi.Para(pane, "Info", "", BagUi.InfoFont, Color.black, false, TextAnchor.UpperLeft, BagUi.NameX, textY + BagUi.NameLine, BagUi.PaneW - BagUi.NameX,
                BagUi.PaneH - textY - BagUi.NameLine);
            FocusCorners focus = FocusCorners.Make(pane);
            int selected = BagUi.FirstSelected;

            void Select(int i)
            {
                selected = i;
                ItemDef d = ItemArt.Catalog?.Get(list[i].ItemId);
                name.text = d?.name ?? "";
                info.text = d?.description ?? "";
                float infoH = Mathf.Max(BagUi.InfoLine, info.preferredHeight / HudStageSpec.Scale);
                info.rectTransform.sizeDelta = new Vector2(info.rectTransform.sizeDelta.x, infoH * HudStageSpec.Scale);
                pane.sizeDelta = new Vector2(0, Mathf.Max(BagUi.PaneH, textY + BagUi.NameLine + infoH) * HudStageSpec.Scale);
                focus.At(BagUi.Gap + i % BagUi.Columns * BagUi.Pitch, BagUi.Gap + i / BagUi.Columns * BagUi.Pitch);
            }

            for (int i = 0; i < list.Count; i++)
            {
                int k = i;
                BattleItem it = list[i];
                float cx = BagUi.Gap + i % BagUi.Columns * BagUi.Pitch, cy = BagUi.Gap + i / BagUi.Columns * BagUi.Pitch;
                Image slot = HudUi.Img(pane, "Slot " + it.Slot, HudListSpec.SlotEmpty, cx, cy, BagUi.Cell, BagUi.Cell);
                HudWindows.ItemSlot(pane, "Item " + it.Slot, new ItemStack { ItemId = it.ItemId, Quantity = it.Quantity }, cx, cy, BagUi.Cell, null);
                HudUi.Click(slot, () =>
                {
                    bool same = selected == k;
                    Select(k);
                    if (same) use?.Invoke(list[k].Slot);
                });
            }
            focus.transform.SetAsLastSibling();
            if (list.Count > selected) Select(selected);
            else
            {
                focus.gameObject.SetActive(false);
                pane.sizeDelta = new Vector2(0, BagUi.PaneH * HudStageSpec.Scale);
            }
            return go;
        }

        internal static void Shell(Transform parent, string title, BattleDialogLayout.Boxed box, Action close)
        {
            float x = box.Frame.x, y = box.Frame.y, w = box.Frame.width, h = box.Frame.height;
            Image frame = HudUi.Nine(parent, "Frame", HudFrameSpec.Dialog.Frame, HudFrameSpec.Dialog.FrameSlice, x, y, w, h, Edge.C);
            HudUi.Click(frame, () => { });
            float c = BagUi.CornerSize;
            HudUi.Img(parent, "TL", HudFrameSpec.Corner.TL, x, y, c, c, Edge.C);
            HudUi.Img(parent, "TR", HudFrameSpec.Corner.TR, x + w - c, y, c, c, Edge.C);
            HudUi.Img(parent, "BL", HudFrameSpec.Corner.BL, x, y + h - c, c, c, Edge.C);
            HudUi.Img(parent, "BR", HudFrameSpec.Corner.BR, x + w - c, y + h - c, c, c, Edge.C);
            HudUi.Nine(parent, "Plate", HudFrameSpec.Dialog.Plate, HudFrameSpec.Dialog.PlateSlice, box.Plate, Edge.C);
            HudUi.Txt(parent, "Title", title, HudFrameSpec.Dialog.TitleSize, Color.white, true, TextAnchor.MiddleCenter, box.Plate.x, box.Plate.y, box.Plate.width,
                box.Plate.height, Edge.C, 0.5f, Color.black);
            Image shut = HudUi.Img(parent, "Close", HudFrameSpec.Dialog.Close, x + w - BagUi.CloseSize, y, BagUi.CloseSize, BagUi.CloseSize, Edge.C);
            HudUi.Click(shut, close);
        }

        internal sealed class FocusCorners : MonoBehaviour
        {
            readonly Image[] _corners = new Image[4];
            float _x, _y;

            public static FocusCorners Make(Transform parent)
            {
                RectTransform root = HudUi.Node(parent, "Focus", 0, 0, BagUi.Cell, BagUi.Cell);
                FocusCorners f = root.gameObject.AddComponent<FocusCorners>();
                Vector2 size = BattleUi.Art != null ? BattleUi.Art.Size(BagUi.Focus) : Vector2.zero;
                float src = BagUi.FocusSrc * size.x / BagUi.FocusImage;
                for (int i = 0; i < 4; i++)
                {
                    float sx = i % 2 == 0 ? 0 : size.x - src, sy = i < 2 ? 0 : size.y - src;
                    f._corners[i] = HudUi.Img(root, "Corner " + i, "", 0, 0, BagUi.FocusSize, BagUi.FocusSize);
                    f._corners[i].sprite = BattleUi.Art != null ? BattleUi.Art.Region(BagUi.Focus, new Rect(sx, sy, src, src)) : null;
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
                long t = GameTicker.LogicTick;
                float off = (t / BagUi.FocusTicks) % 2 == 1 ? -BagUi.FocusBounce : 0;
                float left = off, right = BagUi.Cell - (BagUi.FocusSize + off);
                HudUi.Put((RectTransform)transform, _x, _y, BagUi.Cell, BagUi.Cell);
                for (int i = 0; i < 4; i++)
                    HudUi.Put(_corners[i].rectTransform, i % 2 == 0 ? left : right, i < 2 ? left : right, BagUi.FocusSize, BagUi.FocusSize);
            }
        }
    }
}
